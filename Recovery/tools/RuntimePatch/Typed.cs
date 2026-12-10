using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.RegularExpressions;

// Typed recovery support (added for the UI/input restoration pass).
//
// 1. Publicize: make DWC.Core methods/types public, and fields public inside the
//    namespaces being restored, so GGT.Recovery can be ordinary type-checked C#.
//    Serialization layout is preserved: a field that was non-public and not marked
//    [SerializeField]/[SerializeReference] gets [NonSerialized] when it becomes public.
// 2. BindAttributed: every GGT.Recovery method tagged [Restores("Type","Method")] replaces
//    the body of the exactly matching DWC.Core method with a direct forwarding call.
//    Signatures must match exactly (instance methods take the declaring type as first
//    parameter; structs take it by ref). Mismatches abort the patch instead of emitting bad IL.
static class Typed {
    public static readonly Regex FieldScope = new(@"^Core\.(UI|Input|UISelection)(\.|$)");
    static readonly HashSet<string> SerializedMarkers = new() { "SerializeField", "SerializeReference", "SerializeReferenceAttribute", "SerializeFieldAttribute" };

    static bool IsUnityObject(TypeDefinition t) {
        for (TypeReference? b = t.BaseType; b != null; ) {
            if (b.FullName == "UnityEngine.Object") return true;
            TypeDefinition? d; try { d = b.Resolve(); } catch { return false; }
            if (d == null) return false; b = d.BaseType;
        }
        return false;
    }

    static string TopNamespace(TypeDefinition t) { while (t.DeclaringType != null) t = t.DeclaringType; return t.Namespace; }

    static bool OverridesExternal(MethodDefinition m, ModuleDefinition mod) {
        if (!m.IsVirtual || m.IsNewSlot) return false;
        for (var bt = m.DeclaringType.BaseType; bt != null; ) {
            TypeDefinition? def; try { def = bt.Resolve(); } catch { return true; }
            if (def == null) return true;
            var match = def.Methods.FirstOrDefault(x => x.Name == m.Name && x.IsVirtual && x.Parameters.Count == m.Parameters.Count);
            if (match != null) return def.Module != mod || OverridesExternal(match, mod);
            bt = def.BaseType;
        }
        return false;
    }

    public static (int types, int methods, int fields, int nonSerialized) Publicize(ModuleDefinition mod) {
        var corlib = mod.TypeSystem.CoreLibrary;
        var nsType = new TypeReference("System", "NonSerializedAttribute", mod, corlib);
        var nsCtor = new MethodReference(".ctor", mod.TypeSystem.Void, nsType) { HasThis = true };
        int types = 0, methods = 0, fields = 0, nonSer = 0;
        foreach (var t in mod.GetTypes()) {
            if (t.Name == "<Module>") continue;
            if (t.IsNested) { if (!t.IsNestedPublic) { t.Attributes = (t.Attributes & ~TypeAttributes.VisibilityMask) | TypeAttributes.NestedPublic; types++; } }
            else if (!t.IsPublic) { t.Attributes = (t.Attributes & ~TypeAttributes.VisibilityMask) | TypeAttributes.Public; types++; }
            foreach (var m in t.Methods) {
                if (m.IsPublic || m.IsConstructor && m.IsStatic) continue;
                if (OverridesExternal(m, mod)) continue;
                m.Attributes = (m.Attributes & ~MethodAttributes.MemberAccessMask) | MethodAttributes.Public; methods++;
            }
            // Fields: UI/input namespaces, plus any UnityEngine.Object-derived type (only Unity's
            // serializer sees those, and [NonSerialized] keeps its layout). Plain data classes
            // elsewhere stay private because save/network serializers may rely on visibility.
            if (!FieldScope.IsMatch(TopNamespace(t)) && !IsUnityObject(t)) continue;
            foreach (var f in t.Fields) {
                // readonly fields are assigned by restored .ctor/.cctor helpers living outside the type
                if (f.IsInitOnly && !f.IsLiteral) f.IsInitOnly = false;
                if (f.IsPublic || f.Name.Contains('<')) continue;
                bool serialized = f.CustomAttributes.Any(c => SerializedMarkers.Contains(c.AttributeType.Name));
                f.Attributes = (f.Attributes & ~FieldAttributes.FieldAccessMask) | FieldAttributes.Public; fields++;
                if (!f.IsStatic && !serialized && !f.IsNotSerialized) { f.IsNotSerialized = true; nonSer++; }
            }
        }
        return (types, methods, fields, nonSer);
    }

    // Auto-property backing fields cannot be named from C#. For each `<X>k__BackingField`, add
    // `public static ref T __bf_X(Owner self)` (or no parameter for statics) returning a reference
    // to the field. Purely additive: no existing method, field or layout changes.
    public static int AddBackingFieldAccessors(ModuleDefinition mod) {
        int n = 0;
        foreach (var t in mod.GetTypes().ToList()) {
            if (t.IsInterface || t.Name == "<Module>") continue;
            foreach (var f in t.Fields.ToList()) {
                string name;
                if (f.Name.StartsWith("<") && f.Name.EndsWith(">k__BackingField")) {
                    var prop = f.Name.Substring(1, f.Name.Length - "<>k__BackingField".Length);
                    name = "__bf_" + new string(prop.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
                } else if (!f.IsPublic && !f.Name.Contains('<') && !f.HasConstant) {
                    // any other field left non-public (plain data types outside the publicize scope)
                    name = "__f_" + new string(f.Name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
                } else continue;
                if (t.Methods.Any(m => m.Name == name)) continue;
                var m = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.Static | MethodAttributes.HideBySig, new ByReferenceType(f.FieldType));
                FieldReference fr = f;
                if (t.HasGenericParameters) { var gi = new GenericInstanceType(t); foreach (var gp in t.GenericParameters) gi.GenericArguments.Add(gp); fr = new FieldReference(f.Name, f.FieldType, gi); }
                var il = m.Body.GetILProcessor();
                if (f.IsStatic) il.Emit(OpCodes.Ldsflda, fr);
                else {
                    TypeReference self = t;
                    if (t.HasGenericParameters) { var gi = new GenericInstanceType(t); foreach (var gp in t.GenericParameters) gi.GenericArguments.Add(gp); self = gi; }
                    m.Parameters.Add(new ParameterDefinition("self", ParameterAttributes.None, t.IsValueType ? new ByReferenceType(self) : self));
                    il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldflda, fr);
                }
                il.Emit(OpCodes.Ret);
                t.Methods.Add(m); n++;
            }
        }
        return n;
    }

    // `base.X(...)` cannot be written from a helper living outside the type. For every override
    // whose base implementation is concrete, add a public non-virtual `__base_X(...)` instance
    // method that calls the base implementation non-virtually. Purely additive.
    static TypeReference Subst(TypeReference t, GenericInstanceType? ctx) {
        if (ctx == null) return t;
        if (t is GenericParameter gp) return gp.Type == GenericParameterType.Type ? ctx.GenericArguments[gp.Position] : t;
        if (t is GenericInstanceType gi) { var r = new GenericInstanceType(gi.ElementType); foreach (var a in gi.GenericArguments) r.GenericArguments.Add(Subst(a, ctx)); return r; }
        if (t is ArrayType at) return new ArrayType(Subst(at.ElementType, ctx), at.Rank);
        if (t is ByReferenceType br) return new ByReferenceType(Subst(br.ElementType, ctx));
        return t;
    }

    public static int AddBaseCallThunks(ModuleDefinition mod) {
        int n = 0;
        foreach (var t in mod.GetTypes().ToList()) {
            if (t.IsInterface || t.IsValueType || t.Name == "<Module>" || t.BaseType == null) continue;
            foreach (var m in t.Methods.ToList()) {
                if (!m.IsVirtual || m.IsNewSlot || m.IsStatic || m.HasGenericParameters || m.IsConstructor) continue;
                var name = "__base_" + m.Name;
                if (t.Methods.Any(x => x.Name == name && x.Parameters.Count == m.Parameters.Count && x.Parameters.Select(p => Elem(p.ParameterType)).SequenceEqual(m.Parameters.Select(p => Elem(p.ParameterType))))) continue;
                // walk the base chain, keeping the base type reference instantiated in t's generic context
                TypeReference cur = t.BaseType; MethodDefinition? target = null;
                while (cur != null) {
                    TypeDefinition? def; try { def = cur.Resolve(); } catch { def = null; }
                    if (def == null) break;
                    var ctx = cur as GenericInstanceType;
                    target = def.Methods.FirstOrDefault(x => x.Name == m.Name && x.IsVirtual && !x.HasGenericParameters && x.Parameters.Count == m.Parameters.Count
                        && x.Parameters.Select(p => Elem(Subst(p.ParameterType, ctx))).SequenceEqual(m.Parameters.Select(p => Elem(p.ParameterType))));
                    if (target != null) break;
                    if (def.BaseType == null) { cur = null!; break; }
                    cur = Subst(def.BaseType, ctx);
                    if (def.Module != mod) { try { cur = mod.ImportReference(cur, t); } catch { cur = null!; break; } }
                }
                if (target == null || target.IsAbstract || cur == null) continue;
                MethodReference call;
                if (target.Module == mod) {
                    call = new MethodReference(target.Name, target.ReturnType, cur) { HasThis = true };
                    foreach (var p in target.Parameters) call.Parameters.Add(new ParameterDefinition(p.ParameterType));
                } else {
                    try { call = mod.ImportReference(target); if (cur is GenericInstanceType) call.DeclaringType = cur; } catch { continue; }
                }
                var thunk = new MethodDefinition(name, MethodAttributes.Public | MethodAttributes.HideBySig, m.ReturnType);
                foreach (var p in m.Parameters) thunk.Parameters.Add(new ParameterDefinition(p.Name, ParameterAttributes.None, p.ParameterType));
                var il = thunk.Body.GetILProcessor();
                il.Emit(OpCodes.Ldarg_0);
                for (int i = 0; i < m.Parameters.Count; i++) il.Emit(OpCodes.Ldarg, thunk.Parameters[i]);
                il.Emit(OpCodes.Call, call); il.Emit(OpCodes.Ret);
                t.Methods.Add(thunk); n++;
            }
        }
        return n;
    }

    static string Elem(TypeReference t) {
        // compare types by element name, ignoring generic instantiation argument naming
        if (t is ByReferenceType br) return Elem(br.ElementType) + "&";
        if (t is ArrayType at) return Elem(at.ElementType) + "[]";
        if (t is GenericInstanceType gi) return gi.ElementType.FullName + "<" + string.Join(",", gi.GenericArguments.Select(Elem)) + ">";
        if (t is GenericParameter gp) return "!" + gp.Position + (gp.Type == GenericParameterType.Method ? "m" : "t");
        return t.FullName;
    }

    // Roslyn iterator names cannot be expressed as C# types. Emit the corresponding CLR
    // instructions directly for the original entries listed in the native evidence manifest.
    static int RestoreVerifiedIterators(ModuleDefinition mod, ModuleDefinition helper,
        Dictionary<string, string> patched, TextWriter log, string manifestName) {
        var manifest = helper.GetType(manifestName);
        if (manifest == null) return 0;
        var count = 0;
        foreach (var declaration in manifest.CustomAttributes.Where(a =>
                     a.AttributeType.FullName == "GGT.Recovery.States.NativeIteratorBodyAttribute")) {
            var args = declaration.ConstructorArguments.Select(a => (string)a.Value).ToArray();
            var owner = mod.GetType(args[0]) ?? throw new InvalidOperationException("Missing iterator " + args[0]);
            if (!owner.IsNested || !owner.Name.Contains(">d__") || owner.HasGenericParameters || owner.IsValueType ||
                !owner.Interfaces.Any(i => i.InterfaceType.FullName == "System.Collections.IEnumerator"))
                throw new InvalidOperationException("Unexpected iterator type " + owner.FullName);
            var declarationType = args[2] == "CreateImmediateEnumerator" || args[2] == "CreateCapturedEnumerator" ? owner.DeclaringType : owner;
            var method = declarationType.Methods.Single(m => m.Name == args[1] && m.HasThis && m.HasBody);
            if (patched.ContainsKey(method.FullName)) throw new InvalidOperationException("Duplicate iterator mapping " + method.FullName);
            var old = method.Body.Instructions;
            var op = args[2];
            Exception Unexpected() => new InvalidOperationException("Unexpected iterator shell for " + op + " in " + method.FullName);
            if (op == "SetState" || op == "SetStateAndThread") {
                if (!method.IsConstructor || method.Parameters.Count != 1 ||
                    method.Parameters[0].ParameterType.MetadataType != MetadataType.Int32 ||
                    old.Count != 3 || old[0].OpCode != OpCodes.Ldarg_0 || old[1].OpCode != OpCodes.Call ||
                    !(old[1].Operand is MethodReference baseCtor) || baseCtor.FullName != "System.Void System.Object::.ctor()" ||
                    old[2].OpCode != OpCodes.Ret) throw Unexpected();
                var state = owner.Fields.Single(f => f.Name == "<>1__state" && f.FieldType.MetadataType == MetadataType.Int32 && !f.IsStatic);
                var il = method.Body.GetILProcessor();
                var end = old[2];
                il.InsertBefore(end, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(end, il.Create(OpCodes.Ldarg_1));
                il.InsertBefore(end, il.Create(OpCodes.Stfld, state));
                if (op == "SetStateAndThread") {
                    var thread = owner.Fields.Single(f => f.Name == "<>l__initialThreadId" && f.FieldType.MetadataType == MetadataType.Int32 && !f.IsStatic);
                    var environment = new TypeReference("System", "Environment", mod, mod.TypeSystem.CoreLibrary);
                    il.InsertBefore(end, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(end, il.Create(OpCodes.Call, new MethodReference("get_CurrentManagedThreadId", mod.TypeSystem.Int32, environment)));
                    il.InsertBefore(end, il.Create(OpCodes.Stfld, thread));
                }
            } else if (op == "CreateImmediateEnumerator" || op == "CreateCapturedEnumerator") {
                bool captureOwner = op == "CreateCapturedEnumerator";
                if ((!captureOwner && method.Name != "DoPreload") || method.Parameters.Count != 0 ||
                    method.ReturnType.FullName != "System.Collections.IEnumerator" ||
                    old.Count != 2 || old[0].OpCode != OpCodes.Ldnull || old[1].OpCode != OpCodes.Ret)
                    throw Unexpected();
                var ctor = owner.Methods.Single(m => m.IsConstructor && m.Parameters.Count == 1);
                if (!patched.TryGetValue(ctor.FullName,out var origin) || !origin.EndsWith("::SetState"))
                    throw Unexpected();
                method.Body = new MethodBody(method);
                var il = method.Body.GetILProcessor();
                il.Emit(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Newobj,ctor);
                if (captureOwner) {
                    var captured = owner.Fields.Single(f => f.Name == "<>4__this" && !f.IsStatic && f.FieldType.FullName == declarationType.FullName);
                    il.Emit(OpCodes.Dup);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Stfld,captured);
                }
                il.Emit(OpCodes.Ret);
            } else if (op == "AdvanceCapturedEnumerator") {
                if (method.Name != "MoveNext" || method.Parameters.Count != 0 || method.ReturnType.MetadataType != MetadataType.Boolean ||
                    old.Count != 2 || old[0].OpCode != OpCodes.Ldc_I4_0 || old[1].OpCode != OpCodes.Ret) throw Unexpected();
                var state = owner.Fields.Single(f => f.Name == "<>1__state" && !f.IsStatic && f.FieldType.MetadataType == MetadataType.Int32);
                var current = owner.Fields.Single(f => f.Name == "<>2__current" && !f.IsStatic && f.FieldType.MetadataType == MetadataType.Object);
                var captured = owner.Fields.Single(f => f.Name == "<>4__this" && !f.IsStatic && f.FieldType.FullName == owner.DeclaringType.FullName);
                var signature = new [] {"System.Int32&", "System.Object&", captured.FieldType.FullName};
                var advance = manifest.Methods.Single(m => m.Name == "Advance" && m.IsPublic && m.IsStatic &&
                    m.ReturnType.MetadataType == MetadataType.Boolean && m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(signature));
                method.Body = new MethodBody(method);
                var il = method.Body.GetILProcessor();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldflda,state);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldflda,current);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld,captured);
                il.Emit(OpCodes.Call,mod.ImportReference(advance));
                il.Emit(OpCodes.Ret);
            } else if (op == "CompleteWithoutYield") {
                if (method.Name != "MoveNext" || method.Parameters.Count != 0 ||
                    method.ReturnType.MetadataType != MetadataType.Boolean || old.Count != 2 ||
                    old[0].OpCode != OpCodes.Ldc_I4_0 || old[1].OpCode != OpCodes.Ret) throw Unexpected();
                var state = owner.Fields.Single(f => f.Name == "<>1__state" && f.FieldType.MetadataType == MetadataType.Int32);
                method.Body = new MethodBody(method);
                var il = method.Body.GetILProcessor();
                var done = il.Create(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld,state);
                il.Emit(OpCodes.Brtrue,done);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4_M1);
                il.Emit(OpCodes.Stfld,state);
                il.Append(done);
                il.Emit(OpCodes.Ret);
            } else if (op == "ReturnCurrent") {
                if (method.Parameters.Count != 0 || !method.Name.EndsWith(".get_Current", StringComparison.Ordinal) ||
                    old.Count != 2 || old[1].OpCode != OpCodes.Ret ||
                    (old[0].OpCode != OpCodes.Ldnull && old[0].OpCode != OpCodes.Ldc_I4_0)) throw Unexpected();
                var field = owner.Fields.Single(f => f.Name == "<>2__current" && !f.IsStatic);
                if (method.ReturnType.FullName != field.FieldType.FullName &&
                    (method.ReturnType.MetadataType != MetadataType.Object || field.FieldType.IsValueType)) throw Unexpected();
                method.Body = new MethodBody(method);
                var il = method.Body.GetILProcessor();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, field);
                il.Emit(OpCodes.Ret);
            } else if (op == "ThrowOnReset") {
                if (method.Name != "System.Collections.IEnumerator.Reset" || method.Parameters.Count != 0 ||
                    method.ReturnType.MetadataType != MetadataType.Void || old.Count != 1 || old[0].OpCode != OpCodes.Ret)
                    throw Unexpected();
                method.Body = new MethodBody(method);
                var exception = new TypeReference("System", "NotSupportedException", mod, mod.TypeSystem.CoreLibrary);
                var ctor = new MethodReference(".ctor", mod.TypeSystem.Void, exception) { HasThis = true };
                var il = method.Body.GetILProcessor();
                il.Emit(OpCodes.Newobj, ctor);
                il.Emit(OpCodes.Throw);
            } else throw Unexpected();
            patched.Add(method.FullName, "Native IL " + manifestName + "::" + op);
            log.WriteLine("TYPED " + method.FullName + " => " + manifest.Name + "." + op);
            count++;
        }
        return count;
    }

    static int BindFinalPostProcessCallbacks(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string,string> patched, TextWriter log) {
        return BindRenderCallbacks(mod, helper, patched, log, "FinalCustomPostProcessFeature/FinalCustomPostProcessPass", "GGT.Recovery.States.RestoredFinalPostProcessCallbacksCodex", new[] {
            (original: "<RecordRenderGraph>b__16_0", helperName: "Composite", data: "CompositePassData", context: "UnsafeGraphContext"),
            (original: "<RecordUIBlurAccumCombinedPass>b__37_0", helperName: "AccumulateBlur", data: "UIBlurAccumPassData", context: "UnsafeGraphContext"),
            (original: "<RecordUIBlurClearPass>b__38_0", helperName: "ClearBlur", data: "UIBlurClearPassData", context: "UnsafeGraphContext"),
            (original: "<SetupBloomComposite>b__40_0", helperName: "SetupBloom", data: "SetupBloomPassData", context: "RasterGraphContext"),
            (original: "<RenderBloomTexture>b__43_0", helperName: "Bloom", data: "BloomPassData", context: "UnsafeGraphContext")
        });
    }

    static int BindTAACallback(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string,string> patched, TextWriter log) {
        return BindRenderCallbacks(mod, helper, patched, log, "TAARenderPass/CustomRenderPass", "GGT.Recovery.States.RestoredTAANativeGraph", new[] {
            (original: "<ResolveTAA>b__29_0", helperName: "ResolvePixels", data: "PassData_TAA1", context: "UnsafeGraphContext")
        });
    }

    static int BindRenderCallbacks(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string,string> patched, TextWriter log,
        string passName, string helperName, (string original, string helperName, string data, string context)[] entries) {
        var callbacks = helper.GetType(helperName);
        if (callbacks == null) return 0;
        var closure = mod.GetType(passName + "/<>c") ?? throw new InvalidOperationException("Missing render closure: " + passName);
        if (!closure.IsNested || closure.HasGenericParameters || closure.BaseType.FullName != "System.Object" || closure.Fields.Any(f => !f.IsStatic))
            throw new InvalidOperationException("Unexpected stateful render closure: " + passName);
        foreach (var entry in entries) {
            var method = closure.Methods.Single(m => m.Name == entry.original);
            var target = callbacks.Methods.Single(m => m.Name == entry.helperName);
            var signature = new[] { passName + "/" + entry.data, "UnityEngine.Rendering.RenderGraphModule." + entry.context };
            if (!method.HasThis || method.HasGenericParameters || method.ReturnType.MetadataType != MetadataType.Void ||
                !method.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(signature) ||
                !method.HasBody || method.Body.HasExceptionHandlers || method.Body.Instructions.Count != 1 || method.Body.Instructions[0].OpCode != OpCodes.Ret ||
                !target.IsPublic || !target.IsStatic || target.HasGenericParameters || target.ReturnType.MetadataType != MetadataType.Void ||
                !target.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(signature) || patched.ContainsKey(method.FullName))
                throw new InvalidOperationException("Unexpected render callback signature or body: " + method.FullName);
            method.Body = new MethodBody(method);
            var il = method.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Call, mod.ImportReference(target));
            il.Emit(OpCodes.Ret);
            patched.Add(method.FullName, target.FullName);
            log.WriteLine("TYPED " + method.FullName + " => " + target.FullName);
        }
        return entries.Length;
    }

    static int BindSaveCommitCallbacks(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string,string> patched, TextWriter log) {
        var callbacks = helper.GetType("GGT.Recovery.States.RestoredSaveCommitCallbacksCodex");
        if (callbacks == null) return 0;

        const string ownerName = "Core.Saving.LoadSaveManager";
        var closure = mod.GetType(ownerName + "/<>c__DisplayClass114_0") ?? throw new InvalidOperationException("Missing save commit callback closure");
        var owner = closure.Fields.Single(f => !f.IsStatic && f.Name == "<>4__this" && f.FieldType.FullName == ownerName);
        var commit = closure.Fields.Single(f => !f.IsStatic && f.Name == "commit" && f.FieldType.FullName == ownerName + "/PendingSaveCommit");
        foreach (var entry in new[] { (ordinal: 0, helperName: "Failed"), (ordinal: 1, helperName: "Succeeded") }) {
            bool hasArgument = entry.ordinal == 0;
            var method = closure.Methods.Single(m => m.Name == "<TryDispatchPendingSaveCommit>b__" + entry.ordinal);
            var target = callbacks.Methods.Single(m => m.Name == entry.helperName);
            var types = new List<string> { owner.FieldType.FullName, commit.FieldType.FullName };
            if (hasArgument) types.Add("System.Boolean");
            if (!method.HasThis || method.HasGenericParameters || method.ReturnType.MetadataType != MetadataType.Void ||
                method.Parameters.Count != (hasArgument ? 1 : 0) || (hasArgument && method.Parameters[0].ParameterType.MetadataType != MetadataType.Boolean) ||
                !method.HasBody || method.Body.Instructions.Count != 1 || method.Body.Instructions[0].OpCode != OpCodes.Ret ||
                !target.IsPublic || !target.IsStatic || target.HasGenericParameters || target.ReturnType.MetadataType != MetadataType.Void ||
                !target.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(types))
                throw new InvalidOperationException("Unexpected save commit callback signature or body: " + method.FullName);
            method.Body = new MethodBody(method);
            var il = method.Body.GetILProcessor();
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, owner);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, commit);
            if (hasArgument) il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Call, mod.ImportReference(target));
            il.Emit(OpCodes.Ret);
            patched.Add(method.FullName, target.FullName);
            log.WriteLine("TYPED " + method.FullName + " => " + target.FullName);
        }
        return 2;
    }

    static int RestoreClosureSingletons(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string,string> patched, TextWriter log) {
        const string manifestName = "GGT.Recovery.States.RestoredClosureSingletonsCodex";
        var manifest = helper.GetType(manifestName);
        if (manifest == null) return 0;
        int count = 0;
        foreach (var entry in manifest.CustomAttributes.Where(a => a.AttributeType.FullName == "GGT.Recovery.States.ClosureSingletonAttribute")) {
            var name = (string)entry.ConstructorArguments.Single().Value;
            var type = mod.GetType(name) ?? throw new InvalidOperationException("Missing closure " + name);
            var init = type.Methods.Single(m => m.IsConstructor && m.IsStatic);
            var ctor = type.Methods.Single(m => m.IsConstructor && !m.IsStatic && m.Parameters.Count == 0);
            var singleton = type.Fields.Single(f => f.Name == "<>9" && f.IsStatic && f.FieldType.FullName == name);
            if (!type.IsNested || type.HasGenericParameters || type.Name != "<>c" || type.BaseType.FullName != "System.Object" ||
                !init.HasBody || init.Body.Instructions.Count != 1 || init.Body.Instructions[0].OpCode != OpCodes.Ret ||
                !ctor.HasBody || ctor.Body.Instructions.Count != 3 || ctor.Body.Instructions[0].OpCode != OpCodes.Ldarg_0 ||
                ctor.Body.Instructions[1].OpCode != OpCodes.Call || !(ctor.Body.Instructions[1].Operand is MethodReference baseCall) ||
                baseCall.FullName != "System.Void System.Object::.ctor()" || ctor.Body.Instructions[2].OpCode != OpCodes.Ret)
                throw new InvalidOperationException("Unexpected compiler-generated closure initializer " + name);
            init.Body = new MethodBody(init);
            var il = init.Body.GetILProcessor();
            il.Emit(OpCodes.Newobj,ctor);
            il.Emit(OpCodes.Stsfld,singleton);
            il.Emit(OpCodes.Ret);
            patched.Add(init.FullName, "Native IL " + manifestName + "::InitializeSingleton");
            log.WriteLine("TYPED " + init.FullName + " => " + manifest.Name + ".InitializeSingleton");
            count++;
        }
        return count;
    }

    static int RestoreVariableIterators(ModuleDefinition mod, ModuleDefinition helper,
        Dictionary<string, string> patched, TextWriter log, string manifestName) {
        var manifest = helper.GetType(manifestName);
        if (manifest == null) return 0;
        var restored = 0;
        foreach (var declaration in manifest.CustomAttributes.Where(a => a.AttributeType.FullName ==
                     "GGT.Recovery.States.SingleVariableIteratorAttribute")) {
            var args = declaration.ConstructorArguments.Select(a => (string)a.Value).ToArray();
            var owner = mod.GetType(args[0]);
            var iterator = mod.GetType(args[1]);
            if (owner == null || iterator?.DeclaringType != owner || iterator.HasGenericParameters)
                throw new InvalidOperationException("Unexpected logic iterator " + args[1]);
            var sources = args[2].Split('|').Select(name => owner.Fields.Single(f => !f.IsStatic && f.Name == name)).ToArray();
            if (sources.Length < 1 || sources.Length > 3) throw new InvalidOperationException("Unexpected variable count");
            var captured = iterator.Fields.Single(f => !f.IsStatic && f.Name == "<>4__this" && f.FieldType.FullName == owner.FullName);
            var current = iterator.Fields.Single(f => f.Name == "<>2__current" && f.FieldType.FullName == "Core.GameLogic.Variables.VariableRef");
            var state = iterator.Fields.Single(f => f.Name == "<>1__state" && f.FieldType.MetadataType == MetadataType.Int32);
            var thread = iterator.Fields.Single(f => f.Name == "<>l__initialThreadId" && f.FieldType.MetadataType == MetadataType.Int32);
            var ctor = iterator.Methods.Single(m => m.IsConstructor && m.Parameters.Count == 1);
            if (!patched.TryGetValue(ctor.FullName, out var ctorOrigin) || !ctorOrigin.EndsWith("::SetStateAndThread"))
                throw new InvalidOperationException("Missing verified state constructor " + ctor.FullName);
            var factory = owner.Methods.Single(m => m.Name == "get_ExposedVariables" && m.Parameters.Count == 0);
            var advance = iterator.Methods.Single(m => m.Name == "MoveNext");
            var generic = iterator.Methods.Single(m => m.Name.StartsWith("System.Collections.Generic.IEnumerable<") && m.Name.EndsWith(".GetEnumerator"));
            var untyped = iterator.Methods.Single(m => m.Name == "System.Collections.IEnumerable.GetEnumerator");
            ILProcessor Fresh(MethodDefinition m, OpCode expected, string operation) {
                if (m.IsStatic || m.Parameters.Count != 0 || !m.HasBody || patched.ContainsKey(m.FullName) ||
                    m.Body.Instructions.Count != 2 || m.Body.Instructions[0].OpCode != expected ||
                    m.Body.Instructions[1].OpCode != OpCodes.Ret) throw new InvalidOperationException("Unexpected shell " + m.FullName);
                m.Body = new MethodBody(m);
                patched.Add(m.FullName, "Native IL " + manifestName + "::" + operation);
                log.WriteLine("TYPED " + m.FullName + " => " + manifest.Name + "." + operation);
                restored++;
                return m.Body.GetILProcessor();
            }
            var il = Fresh(factory, OpCodes.Ldnull, "CreateEnumerable");
            il.Emit(OpCodes.Ldc_I4, -2);
            il.Emit(OpCodes.Newobj, ctor);
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Stfld, captured);
            il.Emit(OpCodes.Ret);

            il = Fresh(generic, OpCodes.Ldnull, "GetEnumerator");
            var allocate = il.Create(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, state);
            il.Emit(OpCodes.Ldc_I4, -2);
            il.Emit(OpCodes.Bne_Un, allocate);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, thread);
            var env = new TypeReference("System","Environment",mod,mod.TypeSystem.CoreLibrary);
            il.Emit(OpCodes.Call,new MethodReference("get_CurrentManagedThreadId",mod.TypeSystem.Int32,env));
            il.Emit(OpCodes.Bne_Un, allocate);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Stfld,state);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ret);
            il.Append(allocate);
            il.Emit(OpCodes.Newobj,ctor);
            il.Emit(OpCodes.Dup);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld,captured);
            il.Emit(OpCodes.Stfld,captured);
            il.Emit(OpCodes.Ret);
            il = Fresh(untyped, OpCodes.Ldnull, "GetUntypedEnumerator");
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Call,generic);
            il.Emit(OpCodes.Ret);

            if (sources.Length > 1) {
                il = Fresh(advance, OpCodes.Ldc_I4_0, "YieldVariableSequence");
                var states = sources.Select(_ => il.Create(OpCodes.Ldarg_0)).Append(il.Create(OpCodes.Ldarg_0)).ToArray();
                var finished = il.Create(OpCodes.Ldc_I4_0);
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldfld, state);
                il.Emit(OpCodes.Switch, states);
                il.Emit(OpCodes.Br, finished);
                for (int i = 0; i < states.Length; i++) {
                    il.Append(states[i]);
                    il.Emit(OpCodes.Ldc_I4_M1);
                    il.Emit(OpCodes.Stfld, state);
                    if (i == sources.Length) break;
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldfld, captured);
                    il.Emit(OpCodes.Ldfld, sources[i]);
                    il.Emit(OpCodes.Stfld, current);
                    il.Emit(OpCodes.Ldarg_0);
                    il.Emit(OpCodes.Ldc_I4, i + 1);
                    il.Emit(OpCodes.Stfld, state);
                    il.Emit(OpCodes.Ldc_I4_1);
                    il.Emit(OpCodes.Ret);
                }
                il.Append(finished);
                il.Emit(OpCodes.Ret);
                continue;
            }
            il = Fresh(advance, OpCodes.Ldc_I4_0, "YieldOneVariable");
            var resume = il.Create(OpCodes.Ldarg_0);
            var done = il.Create(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld,state);
            il.Emit(OpCodes.Brtrue,resume);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4_M1);
            il.Emit(OpCodes.Stfld,state);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld,captured);
            il.Emit(OpCodes.Ldfld,sources[0]);
            il.Emit(OpCodes.Stfld,current);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stfld,state);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);
            il.Append(resume);
            il.Emit(OpCodes.Ldfld,state);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Bne_Un,done);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_I4_M1);
            il.Emit(OpCodes.Stfld,state);
            il.Append(done);
            il.Emit(OpCodes.Ret);
        }
        return restored;
    }

    public static int BindAttributed(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string, string> patched, TextWriter log) {
        int n = RestoreVerifiedIterators(mod, helper, patched, log,"GGT.Recovery.States.RestoredNativeIteratorsCodex");
        n += RestoreVerifiedIterators(mod, helper, patched, log,"GGT.Recovery.States.RestoredManagerPreloadsCodex");
        n += RestoreVerifiedIterators(mod, helper, patched, log,"GGT.Recovery.States.RestoredAudioWaitIteratorsCodex");
        n += RestoreVerifiedIterators(mod, helper, patched, log,"GGT.Recovery.States.RestoredAudioPreloadIteratorsCodex");
        n += RestoreVariableIterators(mod, helper, patched, log, "GGT.Recovery.States.RestoredLogicVariableIteratorsCodex");
        n += RestoreVariableIterators(mod, helper, patched, log, "GGT.Recovery.States.RestoredVariableSequencesCodex");
        n += RestoreClosureSingletons(mod,helper,patched,log);
        n += BindSaveCommitCallbacks(mod,helper,patched,log);
        n += BindFinalPostProcessCallbacks(mod,helper,patched,log);
        n += BindTAACallback(mod,helper,patched,log);
        var errors = new List<string>();
        foreach (var ht in helper.GetTypes())
        foreach (var h in ht.Methods) {
            var attr = h.CustomAttributes.FirstOrDefault(c => c.AttributeType.FullName == "GGT.Recovery.RestoresAttribute");
            if (attr == null) continue;
            var typeName = (string)attr.ConstructorArguments[0].Value; var methodName = (string)attr.ConstructorArguments[1].Value;
            var target = mod.GetType(typeName);
            if (target == null) { errors.Add($"{h.FullName}: type {typeName} not found"); continue; }
            // The named selector is optional: absence retains signature-only binding.
            var staticSelector = attr.Properties.Where(p => p.Name == "IsStatic").ToList();
            if (staticSelector.Count > 1 || staticSelector.Any(p => p.Argument.Type.MetadataType != MetadataType.Boolean || p.Argument.Value is not bool)) {
                errors.Add($"{h.FullName}: IsStatic selector must be a single Boolean"); continue;
            }
            bool? isStatic = staticSelector.Count == 0 ? null : (bool)staticSelector[0].Argument.Value;
            var candidates = target.Methods.Where(m => m.Name == methodName && m.HasBody && (!isStatic.HasValue || m.IsStatic == isStatic.Value)).ToList();
            var matches = new List<MethodDefinition>();
            foreach (var m in candidates) {
                var expected = new List<string>();
                // helper generic params: class generic params first, then method generic params
                int classGp = target.GenericParameters.Count;
                if (h.GenericParameters.Count != classGp + m.GenericParameters.Count) continue;
                if (m.HasThis) {
                    var self = target.FullName + (classGp > 0 ? "<" + string.Join(",", Enumerable.Range(0, classGp).Select(i => "!" + i + "m")) + ">" : "");
                    expected.Add(target.IsValueType ? self + "&" : self);
                }
                foreach (var p in m.Parameters) expected.Add(Normalize(p.ParameterType, classGp));
                var actual = h.Parameters.Select(p => Elem(p.ParameterType)).ToList();
                if (expected.SequenceEqual(actual) && Normalize(m.ReturnType, classGp) == Elem(h.ReturnType)) { matches.Add(m); }
            }
            if (matches.Count > 1) {
                errors.Add($"{h.FullName}: ambiguous exact signature match on {typeName}::{methodName}; specify IsStatic (matches: {string.Join(" ; ", matches.Select(m => (m.IsStatic ? "static " : "instance ") + m.FullName))})"); continue;
            }
            var found = matches.SingleOrDefault();
            if (found == null) {
                errors.Add($"{h.FullName}: no exact signature match on {typeName}::{methodName} ({candidates.Count} candidates: {string.Join(" ; ", candidates.Select(c => c.FullName))})");
                continue;
            }
            if (!h.IsStatic || !h.IsPublic) { errors.Add($"{h.FullName}: must be public static"); continue; }
            // Instance constructors keep their body (base constructor call) and run the helper before returning,
            // so a helper restores the native field initialisers / constructor body.
            bool isCtor = found.IsConstructor && !found.IsStatic;
            Instruction? tail = null; ILProcessor il;
            if (isCtor) {
                // SpatialCells' generated value-type shell zeroes four fields before this helper.
                // Native construction writes Indexes first and can throw before Cells/dimensions change.
                // Only this exact audited shell is replaced; real class/base constructors remain intact.
                if (found.DeclaringType.FullName == "Core.SpawnZoning.SpatialCells"
                    && found.FullName == "System.Void Core.SpawnZoning.SpatialCells::.ctor(System.Collections.Generic.HashSet`1<System.Int32>,System.Int32,System.Int32,Core.Grids.GridManager/Grid)") {
                    var expectedFields = new[] { "Cells", "Indexes", "TotalWidth", "TotalHeight" };
                    var instructions = found.Body.Instructions;
                    bool shell = found.DeclaringType.IsValueType && instructions.Count == 13
                        && instructions[12].OpCode == OpCodes.Ret && !found.Body.HasExceptionHandlers;
                    for (int fieldIndex = 0; shell && fieldIndex < expectedFields.Length; fieldIndex++) {
                        int offset = fieldIndex * 3;
                        shell = instructions[offset].OpCode == OpCodes.Ldarg_0
                            && instructions[offset + 1].OpCode == (fieldIndex < 2 ? OpCodes.Ldnull : OpCodes.Ldc_I4_0)
                            && instructions[offset + 2].OpCode == OpCodes.Stfld
                            && instructions[offset + 2].Operand is FieldReference field
                            && field.DeclaringType.FullName == found.DeclaringType.FullName
                            && field.Name == expectedFields[fieldIndex];
                    }
                    if (!shell) throw new InvalidOperationException("SpatialCells constructor no longer matches the audited default-field shell");
                    found.Body = new MethodBody(found);
                    found.Body.GetILProcessor().Emit(OpCodes.Ret);
                }
                il = found.Body.GetILProcessor(); tail = found.Body.Instructions.Last();
                if (tail.OpCode != OpCodes.Ret || found.Body.Instructions.Count(x => x.OpCode == OpCodes.Ret) != 1) { errors.Add($"{h.FullName}: constructor {found.FullName} has an unexpected body"); continue; }
            } else { found.Body = new MethodBody(found); il = found.Body.GetILProcessor(); }
            void Put(Instruction ins) { if (tail != null) il.InsertBefore(tail, ins); else il.Append(ins); }
            int argc = (found.HasThis ? 1 : 0) + found.Parameters.Count;
            for (int i = 0; i < argc; i++) Put(il.Create(OpCodes.Ldarg, i < (found.HasThis ? 1 : 0) ? found.Body.ThisParameter : found.Parameters[i - (found.HasThis ? 1 : 0)]));
            MethodReference call = mod.ImportReference(h);
            if (h.HasGenericParameters) {
                var g = new GenericInstanceMethod(call);
                foreach (var gp in target.GenericParameters) g.GenericArguments.Add(gp);
                foreach (var gp in found.GenericParameters) g.GenericArguments.Add(gp);
                call = g;
            }
            Put(il.Create(OpCodes.Call, call)); if (!isCtor) il.Emit(OpCodes.Ret);
            patched[found.FullName] = h.FullName; n++;
            log.WriteLine("TYPED " + found.FullName + " => " + h.DeclaringType.Name + "." + h.Name);
        }
        if (errors.Count > 0) { foreach (var e in errors) Console.Error.WriteLine("RESTORES ERROR " + e); throw new InvalidOperationException(errors.Count + " [Restores] bindings failed"); }
        return n;
    }

    // Map class generic parameters (!0) to helper method generic parameters (!!0) and method generic params (!!k) to (!!(classGp+k)).
    static string Normalize(TypeReference t, int classGp) {
        if (t is GenericParameter gp) return "!" + (gp.Type == GenericParameterType.Type ? gp.Position : gp.Position + classGp) + "m";
        if (t is ByReferenceType br) return Normalize(br.ElementType, classGp) + "&";
        if (t is ArrayType at) return Normalize(at.ElementType, classGp) + "[]";
        if (t is GenericInstanceType gi) return gi.ElementType.FullName + "<" + string.Join(",", gi.GenericArguments.Select(a => Normalize(a, classGp))) + ">";
        if (t.HasGenericParameters && t is TypeDefinition) return t.FullName; // open generic used as-is
        return t.FullName;
    }
}
