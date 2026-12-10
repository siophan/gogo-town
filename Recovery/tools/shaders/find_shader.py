import UnityPy, sys, os, glob, pickle
root = "/Users/ezreal/Documents/game/gogotown/GGT_Data"
want = sys.argv[1:]
files = [os.path.join(root, f) for f in ["globalgamemanagers.assets", "resources.assets", "sharedassets0.assets", "sharedassets1.assets"]]
files += glob.glob(root + "/StreamingAssets/aa/**/*.bundle", recursive=True)
found = {}
for f in files:
    try:
        env = UnityPy.load(f)
    except Exception as e:
        continue
    for o in env.objects:
        if o.type.name != "Shader": continue
        try:
            name = o.peek_name() if hasattr(o, "peek_name") else None
        except Exception:
            name = None
        if name is None or name == "":
            try:
                d = o.read(); name = d.m_ParsedForm.m_Name
            except Exception as e:
                name = "?"
        found.setdefault(name, []).append((os.path.relpath(f, root), o.path_id))
for n in sorted(found):
    if not want or any(w in n for w in want):
        print(n, found[n][:2], len(found[n]))
