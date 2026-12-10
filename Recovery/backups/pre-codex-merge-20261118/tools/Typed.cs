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

    public static int BindAttributed(ModuleDefinition mod, ModuleDefinition helper, Dictionary<string, string> patched, TextWriter log) {
        int n = 0; var errors = new List<string>();
        foreach (var ht in helper.GetTypes())
        foreach (var h in ht.Methods) {
            var attr = h.CustomAttributes.FirstOrDefault(c => c.AttributeType.FullName == "GGT.Recovery.RestoresAttribute");
            if (attr == null) continue;
            var typeName = (string)attr.ConstructorArguments[0].Value; var methodName = (string)attr.ConstructorArguments[1].Value;
            var target = mod.GetType(typeName);
            if (target == null) { errors.Add($"{h.FullName}: type {typeName} not found"); continue; }
            var candidates = target.Methods.Where(m => m.Name == methodName && m.HasBody).ToList();
            MethodDefinition? found = null;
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
                if (expected.SequenceEqual(actual) && Normalize(m.ReturnType, classGp) == Elem(h.ReturnType)) { found = m; break; }
            }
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
