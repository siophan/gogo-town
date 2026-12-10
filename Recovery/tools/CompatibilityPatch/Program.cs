using Mono.Cecil;
using Mono.Cecil.Cil;
var resolver=new DefaultAssemblyResolver();
resolver.AddSearchDirectory("AuxiliaryFiles/GameAssemblies");
resolver.AddSearchDirectory("/Applications/Unity/Hub/Editor/6000.6.9f1/Unity.app/Contents/Resources/Scripting/Managed/UnityEngine");
var a=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters { AssemblyResolver=resolver }); var mod=a.MainModule;
var types=mod.GetTypes().ToDictionary(t=>t.FullName);
TypeDefinition? Def(TypeReference? r)=>r!=null&&types.TryGetValue(r.GetElementType().FullName,out var t)?t:null;
IEnumerable<TypeDefinition> Bases(TypeDefinition t){for(var c=t;c!=null;c=Def(c.BaseType))yield return c;}
List<TypeDefinition> Interfaces(TypeDefinition t){var list=new List<TypeDefinition>();void Add(TypeDefinition x){foreach(var i in x.Interfaces){var d=Def(i.InterfaceType);if(d!=null&&!d.HasGenericParameters&&!list.Contains(d)){list.Add(d);Add(d);}}}foreach(var b in Bases(t))Add(b);return list;}
bool Signature(MethodReference x,MethodReference y)=>x.ReturnType.FullName==y.ReturnType.FullName&&x.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(y.Parameters.Select(p=>p.ParameterType.FullName));
int count=0;
foreach(var t in types.Values.Where(t=>!t.IsInterface&&!t.IsAbstract&&!t.HasGenericParameters)) {
 var ints=Interfaces(t);
 foreach(var iface in ints) foreach(var req in iface.Methods.Where(m=>!m.IsStatic&&!m.IsPrivate&&!m.HasGenericParameters)) {
  var exists=Bases(t).SelectMany(b=>b.Methods).Any(m=>m.Overrides.Any(o=>o.FullName==req.FullName)||(m.IsPublic&&m.Name==req.Name&&Signature(m,req)));
  if(exists) continue;
  var source=ints.SelectMany(i=>i.Methods).FirstOrDefault(m=>m.HasBody&&(m.Overrides.Any(o=>o.FullName==req.FullName)||(m.Name==iface.FullName.Replace('/','.')+"."+req.Name&&Signature(m,req)))) ?? (req.HasBody?req:null);
  if(source==null){Console.WriteLine("UNRESOLVED "+t.FullName+" => "+req.FullName);continue;}
  var m=new MethodDefinition(iface.FullName.Replace('/','.')+"."+req.Name,MethodAttributes.Private|MethodAttributes.Final|MethodAttributes.Virtual|MethodAttributes.HideBySig|MethodAttributes.NewSlot,mod.ImportReference(req.ReturnType));
  foreach(var p in req.Parameters)m.Parameters.Add(new ParameterDefinition(p.Name,p.Attributes,mod.ImportReference(p.ParameterType)));
  m.Overrides.Add(req); t.Methods.Add(m); m.Body.InitLocals=source.Body.InitLocals;
  foreach(var v in source.Body.Variables)m.Body.Variables.Add(new VariableDefinition(mod.ImportReference(v.VariableType)));
  var map=new Dictionary<Instruction,Instruction>();
  foreach(var i in source.Body.Instructions){var ni=Instruction.Create(OpCodes.Nop);ni.OpCode=i.OpCode;ni.Operand=i.Operand;m.Body.Instructions.Add(ni);map[i]=ni;}
  foreach(var i in source.Body.Instructions){var ni=map[i];ni.Operand=i.Operand switch { Instruction q=>map[q],Instruction[] qs=>qs.Select(q=>map[q]).ToArray(),ParameterDefinition p=>m.Parameters[p.Index],VariableDefinition v=>m.Body.Variables[v.Index],_=>i.Operand };}
  foreach(var e in source.Body.ExceptionHandlers)m.Body.ExceptionHandlers.Add(new ExceptionHandler(e.HandlerType){TryStart=map[e.TryStart],TryEnd=e.TryEnd==null?null:map[e.TryEnd],HandlerStart=map[e.HandlerStart],HandlerEnd=e.HandlerEnd==null?null:map[e.HandlerEnd],FilterStart=e.FilterStart==null?null:map[e.FilterStart],CatchType=e.CatchType});
  Console.WriteLine("MATERIALIZED "+t.FullName+" => "+req.FullName+" via "+source.FullName);count++;
 }
}
a.Write(args[1]);Console.WriteLine("TOTAL "+count);
