// Print field offsets (from Cpp2IL native metadata attributes) and vtable slots for types.
// usage: FieldOffsets <native-metadata DWC.Core.dll> <type regex>
using Mono.Cecil;
using System.Text.RegularExpressions;
var a = AssemblyDefinition.ReadAssembly(args[0]);
var rx = new Regex(args[1]);
foreach (var t in a.MainModule.GetTypes().Where(t => rx.IsMatch(t.FullName))) {
    Console.WriteLine($"TYPE {t.FullName} : {t.BaseType?.FullName}");
    foreach (var f in t.Fields) {
        var off = f.CustomAttributes.FirstOrDefault(c => c.AttributeType.Name.Contains("FieldOffset"));
        string o = off == null ? "" : string.Join(",", off.Fields.Select(x => x.Argument.Value).Concat(off.ConstructorArguments.Select(x => x.Value)));
        Console.WriteLine($"  {(f.IsStatic ? "static " : "")}{o,-8} {f.FieldType.FullName} {f.Name}{(f.HasConstant ? " = " + f.Constant : "")}");
    }
    foreach (var m in t.Methods) {
        string s = string.Join(" | ", m.CustomAttributes.Where(c => c.AttributeType.Namespace == "Cpp2ILInjected" || c.AttributeType.Name.Contains("Address") || c.AttributeType.Name.Contains("Token")).Select(c => c.AttributeType.Name + ":" + string.Join(" ", c.Fields.Select(x => x.Name + "=" + x.Argument.Value).Concat(c.Properties.Select(x => x.Name + "=" + x.Argument.Value)))));
        Console.WriteLine($"  M {(m.IsVirtual ? "virt " : "")}{m.ReturnType.Name} {m.Name}({string.Join(",", m.Parameters.Select(p => p.ParameterType.Name))}) {s}");
    }
}
