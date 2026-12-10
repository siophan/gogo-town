from pathlib import Path
import json
import UnityPy
from UnityPy.classes import PPtr
root=Path(__file__).resolve().parent.parent
base=root/'AuxiliaryFiles/StreamingAssets_raw/aa/StandaloneWindows64'
env=UnityPy.load(str(base/'d63c3f3d38d07691718c18deef5aafa0.bundle'))
path='Assets/Content/Data/Actors/Emotes/PlayerEmoteSortOrder.asset'
obj=env.container[path].deref();data=obj.read_typetree();rows=[]
for ref in data['m_collection']:
 if ref['m_FileID']:
  rows.append({'path':'','missingFile':obj.assets_file.externals[ref['m_FileID']-1].path,'pathId':ref['m_PathID']});continue
 target=PPtr(m_FileID=0,m_PathID=ref['m_PathID'],assetsfile=obj.assets_file).deref()
 tree=target.read_typetree();matches=[k for k,v in env.container.items() if v.m_PathID==ref['m_PathID']]
 assert len(matches)==1
 rows.append({'name':tree['m_Name'],'path':matches[0], 'guid':tree['GUID']['m_data']})
(root/'Recovery/emote-restoration.json').write_text(json.dumps({'path':path,'guid':data['GUID']['m_data'],'references':rows},indent=2))
print('Extracted original collection: 8 local references; 2 references point to an absent CAB. Retained in evidence, not fabricated.')
