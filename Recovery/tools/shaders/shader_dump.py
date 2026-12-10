# usage: shader_dump.py <shader name> <pass name> <outdir> [+KW ...] [-KW ...]
# writes <outdir>/<shader>_<pass>_{frag,vert}.txt : keywords, decoded parameter blob, disassembly
import UnityPy, sys, os, struct, lz4.block, subprocess, re
root = "/Users/ezreal/Documents/game/gogotown/GGT_Data"
bundle = root + "/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle"
name, passname, out = sys.argv[1:4]
must = [a[1:] for a in sys.argv[4:] if a[0] == "+"]
mustnot = [a[1:] for a in sys.argv[4:] if a[0] == "-"]
here = os.path.dirname(os.path.abspath(__file__))
def pdecode(e):
    lines = []; i = 24; cur = None; ints = []
    def flush():
        if cur is not None: lines.append("  %-28s %s" % (cur, " ".join(str(x) for x in ints)))
    while i + 4 <= len(e):
        L = struct.unpack_from("<i", e, i)[0]
        s = e[i+4:i+4+L] if 0 < L <= 64 else b""
        if len(s) == L and L > 1 and re.fullmatch(rb"[$A-Za-z_][A-Za-z0-9_$\[\]\.]*", s):
            flush(); cur = s.decode(); ints = []; i += 4 + (L + 3) // 4 * 4
        else:
            ints.append(L); i += 4
    flush(); return lines
src = sys.argv[1]
env = UnityPy.load(bundle if not os.environ.get("SHADER_FILE") else os.environ["SHADER_FILE"])
for o in env.objects:
    if o.type.name != "Shader": continue
    d = o.read(); pf = d.m_ParsedForm
    if pf.m_Name != name: continue
    kwn = list(pf.m_KeywordNames)
    data = bytes(d.compressedBlob)
    segs = [lz4.block.decompress(data[o_:o_+c_], uncompressed_size=u_) for o_, c_, u_ in zip(d.offsets[0], d.compressedLengths[0], d.decompressedLengths[0])]
    blob = segs[0]
    n = struct.unpack_from("<i", blob, 0)[0]
    ents = [struct.unpack_from("<iii", blob, 4 + 12*i) for i in range(n)]
    for ss in pf.m_SubShaders:
        for p in ss.m_Passes:
            if p.m_State.m_Name != passname: continue
            for stage in ("frag", "vert"):
                prog = p.progFragment if stage == "frag" else p.progVertex
                cands = []
                for ti, tier in enumerate(prog.m_PlayerSubPrograms):
                    for si, sp in enumerate(tier):
                        kws = [kwn[i] for i in sp.m_KeywordIndices]
                        if all(m in kws for m in must) and not any(m in kws for m in mustnot):
                            cands.append((len(kws), kws, sp.m_BlobIndex, prog.m_ParameterBlobIndices[ti][si]))
                cands.sort()
                if not cands: print(stage, "no candidates"); continue
                _, kws, bi, pbi = cands[0]
                off, ln, seg = ents[bi]; e = segs[seg][off:off+ln]
                k = e.find(b"DXBC"); total = struct.unpack_from("<I", e, k + 24)[0]
                base = os.path.join(out, "%s_%s_%s" % (name.split("/")[-1], passname.replace(" ", ""), stage))
                open(base + ".dxbc", "wb").write(e[k:k+total])
                off, ln, seg = ents[pbi]; pe = segs[seg][off:off+ln]
                txt = ["// %s / %s / %s  keywords: %s  (%d candidates)" % (name, passname, stage, " ".join(kws), len(cands)), "// params (name, then: type rows cols isMatrix array offset | bindings):"]
                txt += ["//" + l for l in pdecode(pe)]
                dis = subprocess.run([sys.executable, os.path.join(here, "dxbc_dis.py"), base + ".dxbc"], capture_output=True, text=True).stdout
                open(base + ".txt", "w").write("\n".join(txt) + "\n" + dis)
                print("wrote", base + ".txt", len(dis.splitlines()), "lines")
    break
