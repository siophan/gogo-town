// Inventory of placeholder methods vs native ISIL size.
// usage: StubInventory <baseline DWC.Core.dll> <patched DWC.Core.dll> <IsilDump/DWC.Core dir> <namespace regex> <out.tsv>
using Mono.Cecil;
using System.Text.RegularExpressions;

var baseline = AssemblyDefinition.ReadAssembly(args[0]);
var patched = AssemblyDefinition.ReadAssembly(args[1]);
var isilRoot = args[2];
var nsFilter = new Regex(args[3]);
var outPath = args[4];

// Index native ISIL: type full name -> (method signature line -> ISIL instruction count)
var native = new Dictionary<string, List<(string sig, int isil)>>();
foreach (var file in Directory.EnumerateFiles(isilRoot, "*.txt", SearchOption.AllDirectories)) {
    string? type = null; string? sig = null; bool inIsil = false; int count = 0;
    void Flush() { if (type != null && sig != null) { if (!native.TryGetValue(type, out var l)) native[type] = l = new(); l.Add((sig, count)); } sig = null; count = 0; inIsil = false; }
    foreach (var line in File.ReadLines(file)) {
        if (line.StartsWith("Type: ")) { Flush(); type = line.Substring(6).Trim(); continue; }
        if (line.StartsWith("Method: ")) { Flush(); sig = line.Substring(8).Trim(); continue; }
        if (line.StartsWith("ISIL:")) { inIsil = true; continue; }
        if (line.StartsWith("Disassembly:")) { inIsil = false; continue; }
        if (inIsil && line.StartsWith("\t") && line.Trim().Length > 0) count++;
    }
    Flush();
}

static bool IsStub(MethodDefinition m) {
    if (!m.HasBody) return false;
    var ops = m.Body.Instructions.Select(i => i.OpCode.Code).ToArray();
    if (ops.Length == 0) return false;
    if (ops[^1] != Mono.Cecil.Cil.Code.Ret && ops[^1] != Mono.Cecil.Cil.Code.Throw) return false;
    // placeholder bodies: no calls except base ctor, only constants/default/out-param init
    foreach (var i in m.Body.Instructions) {
        var c = i.OpCode.Code;
        if (c is Mono.Cecil.Cil.Code.Call or Mono.Cecil.Cil.Code.Callvirt or Mono.Cecil.Cil.Code.Newobj) return false;
        if (c is Mono.Cecil.Cil.Code.Ldfld or Mono.Cecil.Cil.Code.Stfld or Mono.Cecil.Cil.Code.Ldsfld or Mono.Cecil.Cil.Code.Stsfld) return false;
    }
    return true;
}
static bool IsForwarded(MethodDefinition m) => m.HasBody && m.Body.Instructions.Any(i => i.Operand is MethodReference r && r.DeclaringType.Namespace == "GGT.Recovery");

string NativeName(TypeDefinition t) {
    // ISIL dump uses dotted nested names; Cecil uses '/'
    return t.FullName.Replace('/', '.');
}
int NativeSize(MethodDefinition m) {
    var t = m.DeclaringType;
    if (!native.TryGetValue(NativeName(t), out var list) && !native.TryGetValue(t.FullName, out list)) return -1;
    var name = m.Name; var pc = m.Parameters.Count;
    var candidates = list.Where(x => {
        var s = x.sig; var p = s.IndexOf('(');
        if (p < 0) return false;
        var head = s.Substring(0, p); var nm = head.Substring(head.LastIndexOf(' ') + 1);
        if (nm != name && !nm.EndsWith("." + name)) return false;
        var args = s.Substring(p + 1, s.LastIndexOf(')') - p - 1).Trim();
        int n = args.Length == 0 ? 0 : SplitArgs(args);
        return n == pc;
    }).ToList();
    if (candidates.Count == 0) return -1;
    // if overloads ambiguous, try match parameter type names
    if (candidates.Count > 1) {
        var typed = candidates.Where(x => m.Parameters.All(p => x.sig.Contains(p.ParameterType.Name.Split('`')[0]))).ToList();
        if (typed.Count > 0) candidates = typed;
    }
    return candidates.Max(x => x.isil);
}
static int SplitArgs(string s) { int depth = 0, n = 1; foreach (var c in s) { if (c == '<' || c == '[') depth++; else if (c == '>' || c == ']') depth--; else if (c == ',' && depth == 0) n++; } return n; }

var patchedTypes = patched.MainModule.GetTypes().ToDictionary(t => t.FullName);
var rows = new List<string> { "type\tmethod\tparams\tnativeIsil\tstatus" };
int total = 0, stub = 0, fwd = 0, trivialNative = 0, todo = 0, unknown = 0;
var perType = new Dictionary<string, (int todo, int isil)>();
foreach (var t in baseline.MainModule.GetTypes()) {
    var ns = t.FullName;
    if (!nsFilter.IsMatch(ns)) continue;
    patchedTypes.TryGetValue(t.FullName, out var pt);
    foreach (var m in t.Methods) {
        if (!m.HasBody) continue;
        total++;
        if (!IsStub(m)) continue;
        stub++;
        var pm = pt?.Methods.FirstOrDefault(x => x.FullName == m.FullName);
        string status;
        int size = NativeSize(m);
        if (pm != null && IsForwarded(pm)) { status = "FORWARDED"; fwd++; }
        else if (size < 0) { status = "NO_NATIVE"; unknown++; }
        else if (size <= 3) { status = "NATIVE_TRIVIAL"; trivialNative++; }
        else { status = "TODO"; todo++; var k = t.FullName; perType.TryGetValue(k, out var v); perType[k] = (v.todo + 1, v.isil + size); }
        rows.Add($"{t.FullName}\t{m.Name}\t{m.Parameters.Count}\t{size}\t{status}");
    }
}
File.WriteAllLines(outPath, rows);
Console.WriteLine($"methods={total} stubs={stub} forwarded={fwd} nativeTrivial={trivialNative} noNative={unknown} todo={todo}");
foreach (var kv in perType.OrderByDescending(k => k.Value.isil).Take(int.Parse(Environment.GetEnvironmentVariable("TOP") ?? "40")))
    Console.WriteLine($"  {kv.Value.todo,4} todo  {kv.Value.isil,6} isil  {kv.Key}");
