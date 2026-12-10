using Mono.Cecil;
using System.Text.Json;
using System.Text.RegularExpressions;
var folder=args[0];
var details=new List<object>();
foreach(var f in Directory.GetFiles(folder,"*.dll")) {
 try {
 using var a=AssemblyDefinition.ReadAssembly(f);
 var ts=a.MainModule.GetTypes().ToArray(); var ms=ts.SelectMany(t=>t.Methods).ToArray();
 var bodies=ms.Where(m=>m.HasBody).ToArray();
 var patterns=bodies.GroupBy(m=>string.Join(";",m.Body.Instructions.Select(i=>i.OpCode.ToString()))).OrderByDescending(g=>g.Count()).Take(8).Select(g=>new { il=g.Key,count=g.Count() }).ToArray();
 details.Add(new {file=Path.GetFileName(f), types=ts.Length, methods=ms.Length,bodies=bodies.Length,recoveryForwarded=bodies.Count(m=>m.Body.Instructions.Any(i=>i.Operand is MethodReference r && r.DeclaringType.Namespace=="GGT.Recovery")),retOnly=bodies.Count(m=>m.Body.Instructions.Count==1 && m.Body.Instructions[0].OpCode.ToString()=="ret"),unresolved=bodies.Count(m=>m.Body.Instructions.Any(i=>i.Operand is MethodReference r && r.Name=="NoteDecompilerIssue")),patterns});
 if(args.Length>1) foreach(var t in ts.Where(t=>Regex.IsMatch(t.FullName,args[1],RegexOptions.IgnoreCase))) {
 Console.WriteLine("TYPE "+t.FullName+" : "+t.BaseType);
 foreach(var field in t.Fields) Console.WriteLine(" FIELD "+field.FullName+(field.HasConstant?" = "+field.Constant:""));
 foreach(var m in t.Methods) { Console.WriteLine(" METHOD "+m.FullName); foreach(var ca in m.CustomAttributes) Console.WriteLine(" ATTR "+ca.AttributeType+" "+string.Join(",",ca.Fields.Select(x=>x.Name+"="+x.Argument.Value))); if(m.HasBody) foreach(var i in m.Body.Instructions) Console.WriteLine("  "+i); }
 }
 }catch(Exception e){ Console.Error.WriteLine(f+": "+e.Message); }
}
File.WriteAllText(args.Length>2?args[2]:"assembly-audit.json",JsonSerializer.Serialize(details,new JsonSerializerOptions { WriteIndented=true }));
