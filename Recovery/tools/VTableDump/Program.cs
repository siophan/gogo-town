// il2cpp metadata helpers for reading Cpp2IL ISIL dumps.
//  vtable   <GameAssembly.dll> <global-metadata.dat> <unityVersion> <imageName> <out.tsv>
//  addr     <GameAssembly.dll> <global-metadata.dat> <unityVersion> <hex>...
//  annotate <GameAssembly.dll> <global-metadata.dat> <unityVersion> <outDir> <isil.txt>...
// annotate: names direct call targets and metadata globals, and prints field offsets + vtable
// of each type found in the dump (vtable offsets are 0x138 + 16*slot for this Unity version).
using System.Text.RegularExpressions;
using LibCpp2IL;
using LibCpp2IL.Metadata;
using LibCpp2IL.Reflection;
using AssetRipper.Primitives;

var mode = args[0];
LibCpp2IlMain.LoadFromFile(args[1], args[2], UnityVersion.Parse(args[3]));
var md = LibCpp2IlMain.TheMetadata;

static string M(Il2CppMethodDefinition d) => d.DeclaringType!.FullName + "::" + d.Name + "(" + string.Join(",", d.Parameters!.Select(p => p.Type.ToString())) + ")";

if (mode == "vtable") {
    var outLines = new List<string>();
    foreach (var image in md.imageDefinitions) {
        if (image.Name != args[4]) continue;
        foreach (var t in image.Types!) {
            var vt = t.VTable;
            for (int i = 0; i < vt.Length; i++) {
                string m;
                try { var u = vt[i]; m = u == null ? "null" : u.Value is Il2CppMethodDefinition d ? M(d) : u.Value?.ToString() ?? "null"; }
                catch (Exception e) { m = "ERR " + e.GetType().Name; }
                outLines.Add($"{t.FullName}\t{i}\t{0x138 + 16 * i}\t{m}");
            }
        }
    }
    File.WriteAllLines(args[5], outLines);
    Console.WriteLine("rows=" + outLines.Count);
    return;
}

// annotate
var byPtr = new Dictionary<ulong, string>();
foreach (var kv in LibCpp2IlMain.MethodsByPtr) byPtr[kv.Key] = string.Join(" | ", kv.Value.Take(3).Select(M));
foreach (var kv in LibCpp2IlMain.Binary.ConcreteGenericImplementationsByAddress)
    if (!byPtr.ContainsKey(kv.Key)) byPtr[kv.Key] = string.Join(" | ", kv.Value.Take(3).Select(r => r.ToString()));
if (mode == "addr") { foreach (var a in args.Skip(4)) { var v = Convert.ToUInt64(a.Replace("0x",""), 16); Console.WriteLine(a + " = " + (byPtr.TryGetValue(v, out var n) ? n : "?")); } return; }
// range <dll> <metadata> <ver> <substring>...: print "start end name" for methods whose name contains a substring.
if (mode == "range") {
    var starts = byPtr.Keys.OrderBy(k => k).ToArray();
    foreach (var kv in byPtr) foreach (var q in args.Skip(4)) if (kv.Value.Contains(q)) {
        int i = Array.BinarySearch(starts, kv.Key); var end = i + 1 < starts.Length ? starts[i + 1] : kv.Key + 0x1000;
        Console.WriteLine($"0x{kv.Key:x} 0x{end:x} {kv.Value}");
    }
    return;
}
// objdump <dll> <metadata> <ver> <in.txt> <out.txt>: annotate llvm-objdump output (calls, jumps, globals).
if (mode == "objdump") {
    var hexRx = new Regex(@"0x(18[0-9a-f]{7})\b");
    var ob = new System.Text.StringBuilder();
    foreach (var line in File.ReadLines(args[4])) {
        var o = line; var seen = new HashSet<ulong>();
        foreach (Match h in hexRx.Matches(line)) {
            var a = Convert.ToUInt64(h.Groups[1].Value, 16);
            if (!seen.Add(a)) continue;
            if (byPtr.TryGetValue(a, out var n)) { o += "    ; " + n; continue; }
            try { var u = LibCpp2IlMain.GetAnyGlobalByAddress(a); if (u != null) o += $"    ; {u.Type}:{(u.Value is Il2CppMethodDefinition d ? M(d) : u.Value)}"; } catch { }
        }
        ob.AppendLine(o);
    }
    File.WriteAllText(args[5], ob.ToString());
    return;
}
var typesByName = new Dictionary<string, Il2CppTypeDefinition>();
foreach (var t in md.typeDefs) typesByName.TryAdd(t.FullName!, t);

var callRx = new Regex(@"Call(NoReturn)? 0x([0-9A-F]+)");
var jmpRx = new Regex(@"jmp near ptr 0*([0-9A-F]+)h");
var globRx = new Regex(@"\[0x(18[0-9A-F]{7})\]");
var outDir = args[4];
Directory.CreateDirectory(outDir);
foreach (var file in args.Skip(5)) {
    var sb = new System.Text.StringBuilder();
    void TypeHeader(string name) {
        typesByName.TryGetValue(name, out var t);
        if (t == null) {
            var parts = name.Split('.');
            for (int i = parts.Length - 1; i > 0 && t == null; i--) { var cand = string.Join(".", parts.Take(i)) + "+" + string.Join("+", parts.Skip(i)); typesByName.TryGetValue(cand, out t); }
        }
        if (t == null) { sb.AppendLine("  (type not found in metadata)"); return; }
        var chain = new List<Il2CppTypeDefinition>();
        for (var c = t; c != null; ) {
            chain.Add(c); if (chain.Count > 12) break;
            var bt = c.BaseType; if (bt == null) break;
            c = bt.baseType;
        }
        foreach (var c in chain.AsEnumerable().Reverse()) {
            Il2CppFieldReflectionData[]? infos = null; try { infos = c.FieldInfos; } catch { }
            if (infos == null) continue;
            foreach (var f in infos) sb.AppendLine($"  FIELD {(f.Attributes.HasFlag(System.Reflection.FieldAttributes.Static) ? "static " : "")}+0x{f.FieldOffset:X} ({f.FieldOffset}) {c.Name}.{f.Field.Name} : {f.Field.RawFieldType}");
        }
        var vt = t.VTable;
        for (int i = 4; i < vt.Length; i++) {
            string m; try { var u = vt[i]; m = u == null ? "null" : u.Value is Il2CppMethodDefinition d ? M(d) : u.Value?.ToString() ?? "null"; } catch { m = "?"; }
            sb.AppendLine($"  VSLOT {i} @{0x138 + 16 * i} {m}");
        }
    }
    foreach (var line in File.ReadLines(file)) {
        var outLine = line;
        if (line.StartsWith("Type: ")) { sb.AppendLine(line); TypeHeader(line.Substring(6).Trim()); continue; }
        if (line.StartsWith("Disassembly:")) { /* keep */ }
        var cm = callRx.Match(line);
        if (cm.Success) {
            var addr = Convert.ToUInt64(cm.Groups[2].Value, 16);
            if (byPtr.TryGetValue(addr, out var name)) outLine += "    ; " + name;
        }
        var jm = jmpRx.Match(line);
        if (jm.Success && byPtr.TryGetValue(Convert.ToUInt64(jm.Groups[1].Value, 16), out var jn)) outLine += "    ; TAILCALL " + jn;
        foreach (Match g in globRx.Matches(line)) {
            var addr = Convert.ToUInt64(g.Groups[1].Value, 16);
            try { var u = LibCpp2IlMain.GetAnyGlobalByAddress(addr); if (u != null) outLine += $"    ; [{g.Groups[1].Value}]={u.Type}:{(u.Value is Il2CppMethodDefinition d ? M(d) : u.Value)}"; } catch { }
        }
        sb.AppendLine(outLine);
    }
    File.WriteAllText(Path.Combine(outDir, Path.GetFileName(file)), sb.ToString());
}
Console.WriteLine("annotated " + (args.Length - 5) + " files");
