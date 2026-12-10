using Mono.Cecil;using Mono.Cecil.Cil;using System.Text.Json;using System.Security.Cryptography;
// Post-process an isolated full-patch DLL. Never writes the original/compat inputs or recovery counts.
// args: original.dll compat.dll recovered.dll helper.dll progress.json output.dll report.json [comma-separated exact interface allowlist]
if(args.Length<7||args.Length>8)throw new ArgumentException("original compat recovered helper progress output report [interfaceAllowlist]");
var allowlist=(args.Length==8?args[7]:"Core.GameEvents.IGameEvent").Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);if(allowlist.Count==0)throw new ArgumentException("An empty allowlist is not permitted");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
var resolver=new DefaultAssemblyResolver();foreach(var path in args.Take(4))resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));resolver.AddSearchDirectory("/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/Resources/Scripting/Managed/UnityEngine");var rp=new ReaderParameters{AssemblyResolver=resolver};using var original=AssemblyDefinition.ReadAssembly(args[0],rp);using var compat=AssemblyDefinition.ReadAssembly(args[1],rp);using var final=AssemblyDefinition.ReadAssembly(args[2],rp);using var helper=AssemblyDefinition.ReadAssembly(args[3],rp);using var progress=JsonDocument.Parse(File.ReadAllText(args[4]));
var originals=original.MainModule.GetTypes().SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);if(originals.Count!=33043)throw new Exception("Original table is not pristine DWC.Core (expected 33043)");
var cm=compat.MainModule.GetTypes().SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);var fm=final.MainModule.GetTypes().SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);var ct=compat.MainModule.GetTypes().ToDictionary(t=>t.FullName);var hm=helper.MainModule.GetTypes().SelectMany(t=>t.Methods).ToDictionary(m=>m.FullName);var recovered=progress.RootElement.GetProperty("methods").EnumerateObject().ToDictionary(p=>p.Name,p=>p.Value.GetString());
TypeDefinition Def(TypeReference r)=>r!=null&&ct.TryGetValue(r.GetElementType().FullName,out var t)?t:null;
IEnumerable<TypeDefinition> Bases(TypeDefinition t){for(var c=t;c!=null;c=Def(c.BaseType))yield return c;}
List<TypeDefinition> Interfaces(TypeDefinition t){var result=new List<TypeDefinition>();void Add(TypeDefinition c){foreach(var i in c.Interfaces){var d=Def(i.InterfaceType);if(d!=null&&!d.HasGenericParameters&&!result.Contains(d)){result.Add(d);Add(d);}}}foreach(var b in Bases(t))Add(b);return result;}
bool Signature(MethodReference a,MethodReference b)=>a.HasThis==b.HasThis&&a.GenericParameters.Count==b.GenericParameters.Count&&a.ReturnType.FullName==b.ReturnType.FullName&&a.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(b.Parameters.Select(p=>p.ParameterType.FullName));
string Operand(object o)=>o switch {null=>"",MethodReference m=>m.FullName,FieldReference f=>f.FullName,TypeReference t=>t.FullName,ParameterDefinition p=>"arg:"+p.Index,VariableDefinition v=>"local:"+v.Index,Instruction i=>"instruction:"+i.Offset,Instruction[] a=>string.Join(",",a.Select(i=>i.Offset)),_=>o.ToString()};
string Body(MethodDefinition m)=>!m.HasBody?"NO_BODY":string.Join("\n",m.Body.Instructions.Select(i=>i.OpCode.Code+" "+Operand(i.Operand)));
string[] OverrideNames(MethodDefinition m)=>m.Overrides.Select(x=>x.FullName).OrderBy(x=>x).ToArray();
int LoadIndex(Instruction i)=>i.OpCode.Code switch {Code.Ldarg_0=>0,Code.Ldarg_1=>1,Code.Ldarg_2=>2,Code.Ldarg_3=>3,Code.Ldarg or Code.Ldarg_S=>((ParameterDefinition)i.Operand).Index+1,_=>-1};
var rows=new List<object>();var skipped=new List<object>();var beforeOriginals=fm.Values.Where(m=>originals.ContainsKey(m.FullName)).ToDictionary(m=>m.FullName,Body);
foreach(var bridge in fm.Values){
 if(originals.ContainsKey(bridge.FullName)||!cm.TryGetValue(bridge.FullName,out var cb)||cb.Overrides.Count!=1||!cb.HasBody||cb.IsStatic||cb.HasGenericParameters||!cb.IsFinal||!cb.IsVirtual||!cb.IsNewSlot)continue;
 var reqRef=cb.Overrides[0];if(!ct.TryGetValue(reqRef.DeclaringType.FullName,out var iface)||!iface.IsInterface)continue;
 if(!allowlist.Contains(iface.FullName))continue;
 var req=iface.Methods.SingleOrDefault(m=>m.FullName==reqRef.FullName);if(req==null||!originals.ContainsKey(req.FullName)||cb.Name!=iface.FullName.Replace('/','.')+"."+req.Name||!Signature(cb,req)||!Signature(bridge,cb)||!OverrideNames(bridge).SequenceEqual(OverrideNames(cb)))continue;
 var ints=Interfaces(cb.DeclaringType);if(!ints.Contains(iface))continue;
 // Reproduce CompatibilityPatch's exact default source selection, including inherited interface defaults.
 var source=ints.SelectMany(i=>i.Methods).FirstOrDefault(m=>m.HasBody&&(m.Overrides.Any(o=>o.FullName==req.FullName)||(m.Name==iface.FullName.Replace('/','.')+"."+req.Name&&Signature(m,req))))??(req.HasBody?req:null);
 if(source==null||!allowlist.Contains(source.DeclaringType.FullName)||!originals.ContainsKey(source.FullName)||!recovered.TryGetValue(source.FullName,out var mapped)||!fm.TryGetValue(source.FullName,out var restored))continue;
 void Skip(string reason)=>skipped.Add(new{bridge=bridge.FullName,source=source.FullName,reason});
 if(!cb.DeclaringType.IsValueType||cb.DeclaringType.HasGenericParameters){Skip("Only concrete event value bridges are proved here");continue;}
 if(Body(cb)!=Body(source)){Skip("compat body is not exact materialized source body");continue;}
 if(Body(bridge)!=Body(cb)){Skip("bridge was independently modified after compat; preserve it");continue;}
 if(!restored.HasBody||restored.Body.HasExceptionHandlers||restored.Body.HasVariables){Skip("restored interface is not a simple typed thunk");continue;}
 var ins=restored.Body.Instructions.Where(i=>i.OpCode!=OpCodes.Nop).ToArray();int n=restored.Parameters.Count+1;
 if(ins.Length!=n+2||!ins.Take(n).Select(LoadIndex).SequenceEqual(Enumerable.Range(0,n))||ins[n].OpCode!=OpCodes.Call||ins[n+1].OpCode!=OpCodes.Ret||ins[n].Operand is not MethodReference call){Skip("restored interface body does not exactly forward all arguments to a static helper");continue;}
 if(call.DeclaringType.Scope.Name!="GGT.Recovery"||!hm.TryGetValue(call.FullName,out var target)||!target.IsStatic||target.HasGenericParameters||target.Parameters.Count!=n||target.Parameters[0].ParameterType.FullName!=restored.DeclaringType.FullName||target.ReturnType.FullName!=restored.ReturnType.FullName||!target.Parameters.Skip(1).Select(p=>p.ParameterType.FullName).SequenceEqual(restored.Parameters.Select(p=>p.ParameterType.FullName))||mapped!=target.FullName){Skip("helper signature/scope/progress mapping mismatch");continue;}
 if(target.HasBody&&target.Body.Instructions.Any(i=>i.Operand is MethodReference called&&(called.FullName==restored.FullName||called.FullName==bridge.FullName))){Skip("helper directly calls this same interface entry; recursion guard");continue;}
 // Forward directly to the already-restored interface's exact static helper. Avoid callvirt to the
 // interface slot (which would dispatch straight back into this bridge and recurse).
 if(iface.FullName!="Core.GameEvents.IGameEvent"||!new[]{"GetNetworkTarget","TryGetActor","TryGetQuantity"}.Contains(req.Name))throw new Exception("Unproved event bridge");
 bridge.Body=new MethodBody(bridge){InitLocals=true};var il=bridge.Body.GetILProcessor();var box=new VariableDefinition(final.MainModule.ImportReference(restored.DeclaringType));bridge.Body.Variables.Add(box);var result=new VariableDefinition(final.MainModule.ImportReference(bridge.ReturnType));bridge.Body.Variables.Add(result);
 il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Ldobj,bridge.DeclaringType);il.Emit(OpCodes.Box,bridge.DeclaringType);il.Emit(OpCodes.Stloc,box);il.Emit(OpCodes.Ldloc,box);foreach(var parameter in bridge.Parameters)il.Emit(OpCodes.Ldarg,parameter);il.Emit(OpCodes.Call,final.MainModule.ImportReference(call));il.Emit(OpCodes.Stloc,result);
 il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Ldloc,box);il.Emit(OpCodes.Unbox_Any,bridge.DeclaringType);il.Emit(OpCodes.Stobj,bridge.DeclaringType);il.Emit(OpCodes.Ldloc,result);il.Emit(OpCodes.Ret);
 rows.Add(new{bridge=bridge.FullName,interfaceEntry=req.FullName,source=source.FullName,helper=target.FullName,originalMethod=false});
}
foreach(var pair in beforeOriginals)if(Body(fm[pair.Key])!=pair.Value)throw new Exception("Original method changed: "+pair.Key);
if(Path.GetFullPath(args[5])==Path.GetFullPath(args[0])||Path.GetFullPath(args[5])==Path.GetFullPath(args[1])||Path.GetFullPath(args[5])==Path.GetFullPath(args[2]))throw new Exception("Output must be a separate file");
final.Write(args[5]);var report=new{interfaceAllowlist=allowlist.OrderBy(x=>x).ToArray(),originalTableMethods=originals.Count,originalMethodsChanged=0,newRecoveredOriginalMethods=0,compatibilityBridgesSynchronized=rows.Count,inputSha256=Hash(args[2]),outputSha256=Hash(args[5]),originalSha256=Hash(args[0]),compatSha256=Hash(args[1]),helperSha256=Hash(args[3]),bridges=rows,skipped};File.WriteAllText(args[6],JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true})+"\n");Console.WriteLine($"PASS compatibility bridge sync={rows.Count}; originalMethodsChanged=0; newOriginalMethods=0; skipped={skipped.Count}");
