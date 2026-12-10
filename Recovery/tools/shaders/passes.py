import UnityPy, sys, os
f, name = sys.argv[1], sys.argv[2]
env = UnityPy.load(f)
for o in env.objects:
    if o.type.name != "Shader": continue
    d = o.read(); pf = d.m_ParsedForm
    if pf.m_Name != name: continue
    kwn = list(pf.m_KeywordNames)
    print("keywords:", kwn)
    for ss in pf.m_SubShaders:
        for p in ss.m_Passes:
            fr = p.progFragment
            kws = set()
            for tier in fr.m_PlayerSubPrograms:
                for sp in tier: kws.update(kwn[i] for i in sp.m_KeywordIndices)
            print("pass", repr(p.m_State.m_Name), "variants", sum(len(t) for t in fr.m_PlayerSubPrograms), sorted(kws))
