from pathlib import Path
import json,UnityPy,gc
r=Path(__file__).resolve().parent.parent;out={}
for n,p in enumerate((r/'AuxiliaryFiles/StreamingAssets_raw/aa/StandaloneWindows64').glob('*.bundle')):
 env=UnityPy.load(str(p))
 for f in env.files.values():
  for name,sub in getattr(f,'files',{}).items():
   if hasattr(sub,'objects'):out[name.lower()]=p.name
 if n%100==0:print(n,flush=True);gc.collect()
json.dump(out,open(r/'Recovery/raw-cab-bundles.json','w'),indent=2);print('CAB',len(out),flush=True)
