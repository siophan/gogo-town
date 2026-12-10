"""Restore omitted serialized assets, resolving pointers by original CAB/path ID evidence."""
import json,re,struct,pathlib
import UnityPy
root=pathlib.Path(__file__).resolve().parent.parent
assets=root/'ExportedProject/Assets';bundles=root/'AuxiliaryFiles/StreamingAssets_raw/aa/StandaloneWindows64'
lookup={x['Name'].lower():{a['PathID']:a for a in x['Assets']} for x in json.load(open(root/'AuxiliaryFiles/path_id_map.json'))['Files']}
files={}
for p in assets.rglob('*'):
 if p.is_file() and p.suffix!='.meta': files.setdefault(p.stem,[]).append(p)
cabBundles=json.load(open(root/"Recovery/raw-cab-bundles.json"))
report=[]
extra=UnityPy.load(str(bundles/'57503db156e42243815985a60a46b8dd.bundle'))
for obj in extra.objects:
 if obj.path_id not in lookup.setdefault(obj.assets_file.name.lower(),{}):
  try:
   d=obj.read_typetree();lookup[obj.assets_file.name.lower()][obj.path_id]={'Name':d.get('m_Name',''),'Type':obj.type.name}
  except Exception:pass
def scalar(v):return json.dumps(v,ensure_ascii=False) if isinstance(v,str) else ('null' if v is None else str(v))
def yaml(v,n=0):
 pad=' '*n
 if isinstance(v,dict):
  if not v:return '{}'
  return '\n'.join(pad+str(k)+':'+(('\n'+yaml(x,n+2)) if isinstance(x,(dict,list)) and x else ' '+yaml(x,0)) for k,x in v.items())
 if isinstance(v,list):
  if not v:return '[]'
  return '\n'.join(pad+'- '+yaml(x,n+2).lstrip() for x in v)
 return scalar(v)
for bn,name,template,folder in [('a587096c0638791b496a06acd55861bb','WorldData_GGTSandbox','WorldData_GGT','Worlds'),('cfd6c4e0a2aa349da1b4b5c215c58a10','LevelData_Anthony_DairyMaker','LevelData_GGT','Levels')]:
 env=UnityPy.load(str(bundles/(bn+'.bundle')));ptr=next(v for k,v in env.container.items() if pathlib.Path(k).stem==name);o=ptr.deref();tree=o.read_typetree();resolved=[]
 def convert(v,key=''):
  if isinstance(v,dict):
   if set(v)=={'m_FileID','m_PathID'}:
    if not v['m_PathID']:return {'fileID':0}
    cab=o.assets_file.name if not v['m_FileID'] else o.assets_file.externals[v['m_FileID']-1].path.split('/')[-1]
    data=lookup.get(cab.lower(),{}).get(v['m_PathID'])
    if data is None:
     bundle=cabBundles.get(cab.lower())
     if bundle:
      original=UnityPy.load(str(bundles/bundle))
      target=next((x for x in original.objects if x.assets_file.name.lower()==cab.lower() and x.path_id==v['m_PathID']),None)
      if target:data={'Name':target.read_typetree().get('m_Name',''),'Type':target.type.name}
     if data is None:raise ValueError((name,cab,v))
    candidates=files.get(data['Name'],[])
    ext={'Texture2D':['.png','.jpg','.tga'],'Sprite':['.asset'],'MonoBehaviour':['.asset'],'GameObject':['.prefab']}.get(data['Type'],['.asset'])
    candidates=[p for p in candidates if p.suffix in ext]
    if len(candidates)!=1:raise ValueError((data,[str(p) for p in candidates]))
    p=candidates[0];meta=pathlib.Path(str(p)+'.meta').read_text();guid=re.search(r'^guid: (\w+)',meta,re.M)[1]
    fid=2800000 if data['Type']=='Texture2D' else int(re.search(r'^--- !u!\d+ &(-?\d+)',p.read_text(),re.M)[1])
    resolved.append({'cab':cab,'pathId':v['m_PathID'],'asset':str(p.relative_to(root/'ExportedProject'))})
    return {'fileID':fid,'guid':guid,'type':3 if data['Type']=='Texture2D' else 2}
   return {k:convert(x,k) for k,x in v.items()}
  if isinstance(v,list):
   if key=='m_data':return ''.join(struct.pack('<q',x).hex() for x in v)
   return [convert(x) for x in v]
  return v
 # Script reference is the same exact serialized class as an existing asset.
 t=(assets/f'Content/Data/{folder}/{template}.asset').read_text();script=re.search(r'  m_Script: (.*)',t)[1]
 tree.pop('m_Script');converted=convert(tree);converted={'m_ObjectHideFlags':0,**converted}
 out='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n  m_Script: '+script+'\n'+yaml(converted,2)+'\n'
 path=assets/f'Content/Data/{folder}/{name}.asset'
 if path.exists() and not path.read_text().startswith('%YAML 1.1'):raise FileExistsError(path)
 path.write_text(out);report.append({'path':str(path),'references':resolved});print(name,len(resolved),'resolved pointers')
json.dump(report,open(root/'Recovery/catalog-assets-restoration.json','w'),indent=2)
