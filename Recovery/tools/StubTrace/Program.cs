// Probe only: injects a first-hit logger into every still-placeholder method of DWC.Core.
// usage: StubTrace <in DWC.Core.dll> <out DWC.Core.dll> <log path>
using Mono.Cecil;
using Mono.Cecil.Cil;
var resolver = new DefaultAssemblyResolver(); resolver.AddSearchDirectory("/Users/ezreal/Documents/game/gogotown_project/AuxiliaryFiles/GameAssemblies"); resolver.AddSearchDirectory("/Users/ezreal/Documents/game/gogotown_project/ExportedProject/Library/ScriptAssemblies");
var asm = AssemblyDefinition.ReadAssembly(args[0], new ReaderParameters { AssemblyResolver = resolver });
var mod = asm.MainModule;
var core = mod.TypeSystem.CoreLibrary;
TypeReference T(string ns, string n) => new TypeReference(ns, n, mod, core);
var tObj = mod.TypeSystem.Object; var tStr = mod.TypeSystem.String; var tVoid = mod.TypeSystem.Void; var tBool = mod.TypeSystem.Boolean;
var hashtable = T("System.Collections", "Hashtable");
MethodReference M(TypeReference decl, string name, TypeReference ret, bool inst, params TypeReference[] ps) {
    var m = new MethodReference(name, ret, decl) { HasThis = inst };
    foreach (var p in ps) m.Parameters.Add(new ParameterDefinition(p));
    return m;
}
var htCtor = M(hashtable, ".ctor", tVoid, true);
var htContains = M(hashtable, "ContainsKey", tBool, true, tObj);
var htAdd = M(hashtable, "Add", tVoid, true, tObj, tObj);
var monEnter = M(T("System.Threading", "Monitor"), "Enter", tVoid, false, tObj);
var monExit = M(T("System.Threading", "Monitor"), "Exit", tVoid, false, tObj);
var append = M(T("System.IO", "File"), "AppendAllText", tVoid, false, tStr, tStr);
var concat = M(tStr, "Concat", tStr, false, tStr, tStr);
var objCtor = M(tObj, ".ctor", tVoid, true);

var tr = new TypeDefinition("", "__StubTrace", TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit, tObj);
var fLock = new FieldDefinition("s_lock", FieldAttributes.Static | FieldAttributes.Public, tObj);
var fSeen = new FieldDefinition("s_seen", FieldAttributes.Static | FieldAttributes.Public, hashtable);
tr.Fields.Add(fLock); tr.Fields.Add(fSeen); mod.Types.Add(tr);
var cctor = new MethodDefinition(".cctor", MethodAttributes.Static | MethodAttributes.Private | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, tVoid);
var il = cctor.Body.GetILProcessor();
il.Emit(OpCodes.Newobj, objCtor); il.Emit(OpCodes.Stsfld, fLock);
il.Emit(OpCodes.Newobj, htCtor); il.Emit(OpCodes.Stsfld, fSeen); il.Emit(OpCodes.Ret);
tr.Methods.Add(cctor);
var hit = new MethodDefinition("Hit", MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig, tVoid);
hit.Parameters.Add(new ParameterDefinition(tStr));
il = hit.Body.GetILProcessor();
var exit = Instruction.Create(OpCodes.Ldsfld, fLock);
il.Emit(OpCodes.Ldsfld, fLock); il.Emit(OpCodes.Call, monEnter);
il.Emit(OpCodes.Ldsfld, fSeen); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Callvirt, htContains); il.Emit(OpCodes.Brtrue, exit);
il.Emit(OpCodes.Ldsfld, fSeen); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Callvirt, htAdd);
il.Emit(OpCodes.Ldstr, args[2]); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldstr, "\n"); il.Emit(OpCodes.Call, concat); il.Emit(OpCodes.Call, append);
il.Append(exit); il.Emit(OpCodes.Call, monExit); il.Emit(OpCodes.Ret);
tr.Methods.Add(hit);

static bool IsStub(MethodDefinition m) {
    if (!m.HasBody || m.Body.Instructions.Count == 0) return false;
    var last = m.Body.Instructions[^1].OpCode.Code;
    if (last != Code.Ret && last != Code.Throw) return false;
    foreach (var i in m.Body.Instructions) {
        var c = i.OpCode.Code;
        if (c is Code.Call or Code.Callvirt or Code.Newobj or Code.Ldfld or Code.Stfld or Code.Ldsfld or Code.Stsfld or Code.Ldflda or Code.Ldsflda) return false;
    }
    return true;
}
int n = 0;
foreach (var t in mod.GetTypes().ToList()) {
    if (t == tr) continue;
    foreach (var m in t.Methods) {
        if (!IsStub(m)) continue;
        var p = m.Body.GetILProcessor(); var first = m.Body.Instructions[0];
        p.InsertBefore(first, p.Create(OpCodes.Ldstr, m.FullName));
        p.InsertBefore(first, p.Create(OpCodes.Call, hit));
        n++;
    }
}
asm.Write(args[1]);
Console.WriteLine($"traced {n} placeholder methods");
