# usage: find_param.py <param name> ...   -> shaders/passes whose programs reference the parameter
import UnityPy, sys, os, glob
root = "/Users/ezreal/Documents/game/gogotown/GGT_Data"
files = [root + "/globalgamemanagers.assets", root + "/resources.assets", root + "/sharedassets0.assets"] + glob.glob(root + "/StreamingAssets/aa/**/*.bundle", recursive=True)
want = set(sys.argv[1:])
for f in files:
    try: env = UnityPy.load(f)
    except Exception: continue
    for o in env.objects:
        if o.type.name != "Shader": continue
        try: pf = o.read().m_ParsedForm
        except Exception: continue
        for ss in pf.m_SubShaders:
            for p in ss.m_Passes:
                names = {k for k, v in p.m_NameIndices}
                hit = want & names
                if hit: print(os.path.basename(f)[:12], "|", pf.m_Name, "|", p.m_State.m_Name, "|", sorted(hit))
