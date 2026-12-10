# usage: params.py <shader name> <pass name>   -> constant buffer layouts + texture bindings for fragment+vertex
import UnityPy, sys
root = "/Users/ezreal/Documents/game/gogotown/GGT_Data"
import os
bundle = os.environ.get("SHADER_FILE", root + "/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle")
name, passname = sys.argv[1:3]
env = UnityPy.load(bundle)
for o in env.objects:
    if o.type.name != "Shader": continue
    d = o.read(); pf = d.m_ParsedForm
    if pf.m_Name != name: continue
    for ss in pf.m_SubShaders:
        for p in ss.m_Passes:
            if p.m_State.m_Name != passname: continue
            names = {v: k for k, v in p.m_NameIndices}
            for st in ("progVertex", "progFragment"):
                cp = getattr(p, st).m_CommonParameters
                print("==", st, [a for a in dir(cp) if not a.startswith("_")])
                for cb in cp.m_ConstantBuffers:
                    print(" CB", names.get(cb.m_NameIndex), "size", cb.m_Size)
                    for v in sorted(cb.m_VectorParams, key=lambda v: v.m_Index):
                        print("    +%d (c%d.%s) %s dim=%d arr=%d" % (v.m_Index, v.m_Index // 16, "xyzw"[(v.m_Index % 16) // 4], names.get(v.m_NameIndex), v.m_Dim, v.m_ArraySize))
                    for v in sorted(cb.m_MatrixParams, key=lambda v: v.m_Index):
                        print("    +%d (c%d) MAT %s arr=%d" % (v.m_Index, v.m_Index // 16, names.get(v.m_NameIndex), v.m_ArraySize))
                for b in cp.m_ConstantBufferBindings: print(" bind cb", names.get(b.m_NameIndex), b.m_Index)
                for t in cp.m_TextureParams: print(" tex", names.get(t.m_NameIndex), t.m_Index, "sampler", t.m_SamplerIndex)
    break
