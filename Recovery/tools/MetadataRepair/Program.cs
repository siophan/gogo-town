using Mono.Cecil;
using System.Text.Json;
var old=AssemblyDefinition.ReadAssembly(args[0]);
var fresh=AssemblyDefinition.ReadAssembly(args[1]);
var ts=fresh.MainModule.GetTypes().ToDictionary(t=>t.FullName);
var changes=new List<string>();
foreach(var t in old.MainModule.GetTypes()) {
 if(!ts.TryGetValue(t.FullName,out var n)) continue;
 if(t.Attributes!=n.Attributes) changes.Add($"TYPE {t.FullName} {t.Attributes} => {n.Attributes}");
 if(t.BaseType?.FullName!=n.BaseType?.FullName) changes.Add($"BASE {t.FullName} {t.BaseType} => {n.BaseType}");
 foreach(var f in t.Fields) {
  var nf=n.Fields.FirstOrDefault(x=>x.Name==f.Name); if(nf==null) continue;
  if(f.FieldType.FullName!=nf.FieldType.FullName) changes.Add($"FIELD {f.FullName} => {nf.FieldType}");
 }
 var m1=t.Methods.Where(m=>m.HasOverrides).SelectMany(m=>m.Overrides.Select(o=>m.FullName+"="+o.FullName));
 var m2=n.Methods.Where(m=>m.HasOverrides).SelectMany(m=>m.Overrides.Select(o=>m.FullName+"="+o.FullName));
 foreach(var m in m2.Except(m1)) changes.Add("OVERRIDE "+m);
}
Console.WriteLine(string.Join("\n",changes));
foreach(var t in old.MainModule.GetTypes().Where(t=>t.FullName=="Core.Colours.WallpaperSO" || t.FullName=="Core.Mascot.MascotElementSO")) {
 Console.WriteLine("TYPE "+t.FullName);
 foreach(var i in t.Interfaces) {
 Console.WriteLine("INTERFACE "+i.InterfaceType);
 var def=old.MainModule.GetTypes().FirstOrDefault(x=>x.FullName==i.InterfaceType.FullName);
 if(def!=null) foreach(var m in def.Methods) Console.WriteLine(" REQUIRED "+m.FullName);
 }
 foreach(var m in t.Methods) Console.WriteLine("METHOD "+m.FullName+" ["+m.Attributes+"] overrides="+string.Join(",",m.Overrides));
}

