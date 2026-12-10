using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery {
    // Editor reconstruction of the serialized starting town's visuals. Simulation is tracked separately.
    public sealed class RecoveryTown : MonoBehaviour {
        public static RecoveryTown Instance;
        public bool Loaded;
        public int TerrainInstances,ActorInstances,SourceActors,SourceCells,SubActorInstances,FlatTerrainInstances,RimTerrainInstances;
        public string WorldName,LevelName;
        public readonly List<string> Missing=new List<string>();
        public Camera View;
        public readonly List<RecoveryTownActor> ActorVisualRecords=new List<RecoveryTownActor>();
        public int NonVisualSourceActors,HiddenVisualActors;
        readonly Dictionary<Vector2Int,UnityEngine.Object> cells=new Dictionary<Vector2Int,UnityEngine.Object>();
        readonly HashSet<Vector2Int> flatCells=new HashSet<Vector2Int>();
        sealed class ReferenceComparer:IEqualityComparer<UnityEngine.Object> {public bool Equals(UnityEngine.Object a,UnityEngine.Object b)=>ReferenceEquals(a,b);public int GetHashCode(UnityEngine.Object o)=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);}
        static readonly ReferenceComparer refs=new ReferenceComparer();
        readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>();
        static readonly float[] angles={0,90,180,180,-90,-90,-90,180,0,90,0,90,0,0,-90,0}; // Native TileVisGroupSO .cctor.
        static IEnumerable<object> Items(object x)=>x is IEnumerable e?e.Cast<object>():Enumerable.Empty<object>();
        static int Num(object x,string f)=>Convert.ToInt32(R.Get(x,f));
        static float F(object x,string f)=>Convert.ToSingle(R.Get(x,f));
        public static IEnumerator Enter(object state) {
            if(Instance!=null)throw new InvalidOperationException("Town already exists");
            var sku=R.Get(BootFlow.Manager("Core.Managers.Common.GameManager"),"m_sku");
            var world=Items(R.Get(R.Get(sku,"AvailableGameModes"),"m_availableWorlds")).FirstOrDefault() as UnityEngine.Object;
            if(world==null)throw new InvalidOperationException("No world in the selected SKU");
            var level=R.Get(world,"m_startingLevel") as UnityEngine.Object;if(level==null)throw new InvalidOperationException("World starting level is missing");
            var mode=Activator.CreateInstance(R.Type("Core.Level.GameModeData+Instance"));R.Set(mode,"m_activeWorldData",world);R.Set(mode,"m_primaryLevelData",level);R.Set(state,"<ActiveGameMode>k__BackingField",mode);
            var go=new GameObject("Recovered Town - "+world.name);Instance=go.AddComponent<RecoveryTown>();Instance.WorldName=world.name;Instance.LevelName=level.name;
            yield return Instance.Build(level);
        }
        public static void RunIn(object state,object previous)=>((MonoBehaviour)state).StartCoroutine(Enter(state));
        GameObject Prefab(AssetReference reference) {
            if(reference==null||string.IsNullOrEmpty(reference.AssetGUID))return null;
            if(!prefabs.TryGetValue(reference.AssetGUID,out var p))prefabs[reference.AssetGUID]=p=(GameObject)ExportedAssets.Load(reference.AssetGUID,typeof(GameObject));return p;
        }
        static UnityEngine.Object Base(UnityEngine.Object terrain)=>R.Get(terrain,"m_visualSubTypeOf") as UnityEngine.Object??terrain;
        bool Matches(UnityEngine.Object terrain,UnityEngine.Object reference)=>terrain!=null&&(Base(terrain)==Base(reference)||R.Flag(reference,"m_expandUnderNeighbourTiles")&&Num(terrain,"m_sortingIndex")>Num(reference,"m_sortingIndex"));
        IEnumerator Build(UnityEngine.Object level) {
            var world=R.Get(level,"m_world");
            foreach(var cell in Items(R.Get(world,"m_cells")))if(R.Flag(cell,"Filled")&&R.Get(cell,"Data") is UnityEngine.Object data)cells[(Vector2Int)R.Get(cell,"Coords")]=data;
            SourceCells=cells.Count;SourceActors=Items(R.Get(level,"m_actorData")).Count();if(SourceCells==0)throw new InvalidOperationException("Serialized town grid is empty");
            int minX=cells.Keys.Min(p=>p.x),maxX=cells.Keys.Max(p=>p.x),minY=cells.Keys.Min(p=>p.y),maxY=cells.Keys.Max(p=>p.y);
            var terrainRoot=new GameObject("Terrain").transform;terrainRoot.SetParent(transform,false);
            foreach(var actor in Items(R.Get(level,"m_actorData")))CollectFlatCells(actor);
            int work=0;
            for(int y=minY-1;y<=maxY;y++)for(int x=minX-1;x<=maxX;x++) {
                var around=new[]{At(x,y),At(x,y+1),At(x+1,y+1),At(x+1,y)};
                foreach(var type in around.Where(t=>t!=null).Distinct(refs)) {
                    int mask=0;for(int i=0;i<4;i++)if(Matches(around[i],type))mask|=1<<i;
                    if(mask==0)continue;
                    var group=R.Get(type,"m_TileVisGroupRef");if(group==null){Missing.Add("Terrain group: "+type.name);continue;}
                    var material=R.Get(group,"m_materialOverride") as AssetReference;var baseGroup=R.Get(group,"m_baseTileType");if(baseGroup!=null)group=baseGroup;
                    int hash=x>=minX&&x<=maxX&&y>=minY&&y<=maxY?(x-minX)+(y-minY)*(maxX-minX+1):unchecked(x*73856093^y*19349663);
                    int visualMask=mask;
                    if(mask==15) {if(flatCells.Contains(new Vector2Int(x,y))||flatCells.Contains(new Vector2Int(x,y+1))||flatCells.Contains(new Vector2Int(x+1,y+1))||flatCells.Contains(new Vector2Int(x+1,y)))visualMask=16;else if(HasHigherCardinalNearQuad(x,y,type))visualMask=17;}
                    var reference=Tile(group,visualMask,hash,out float rotation);var prefab=Prefab(reference);
                    if(prefab==null){Missing.Add("Terrain prefab: "+((UnityEngine.Object)group).name+" mask="+mask);continue;}
                    // Native grid cells use a one-unit half-step offset at the four-cell corner.
                    var obj=Instantiate(prefab,new Vector3(x+1,F(type,"m_heightOffset"),y+1),Quaternion.Euler(0,rotation,0),terrainRoot);
                    obj.name=type.name+" "+x+","+y+" mask="+visualMask;TerrainInstances++;if(visualMask==16)FlatTerrainInstances++;else if(visualMask==17)RimTerrainInstances++;
                    if(material!=null&&!string.IsNullOrEmpty(material.AssetGUID)){var mat=(Material)ExportedAssets.Load(material.AssetGUID,typeof(Material));foreach(var renderer in obj.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=mat;}
                }
                if(++work%96==0)yield return null;
            }
            var actors=new GameObject("Actors").transform;actors.SetParent(transform,false);
            foreach(var actor in Items(R.Get(level,"m_actorData"))) {
                var type=R.Get(actor,"Data") as UnityEngine.Object;if(type==null){Missing.Add("Null serialized actor");continue;}
                var position=(Vector2Int)R.Get(actor,"Position");var heading=Convert.ToInt32(R.Get(actor,"Heading"));
                SpawnActor(type,new Vector3(position.x+.5f,At(position.x,position.y) is UnityEngine.Object ground?F(ground,"m_heightBasis"):0,position.y+.5f),heading,actors,ActorInstances,R.Get(actor,"InitialComponentData"),actor,0);
                if(++work%24==0)yield return null;
            }
            if(Missing.Count!=0)Debug.LogWarning("[Recovery] Town unresolved visual references: "+string.Join("; ",Missing.Distinct()));
            View=new GameObject("Town Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();View.transform.SetParent(transform,false);View.tag="MainCamera";View.nearClipPlane=.1f;View.farClipPlane=300;View.orthographic=true;View.orthographicSize=18;
            var target=new Vector3((minX+maxX)*.5f,0,(minY+maxY)*.5f);View.transform.rotation=Quaternion.Euler(48,0,0);View.transform.position=target-View.transform.forward*65;
            var light=new GameObject("Town Sun",typeof(Light)).GetComponent<Light>();light.transform.SetParent(transform,false);light.type=LightType.Directional;light.intensity=1.2f;light.transform.rotation=Quaternion.Euler(55,-35,0);light.shadows=LightShadows.Soft;RenderSettings.ambientLight=new Color(.65f,.7f,.8f);
            View.gameObject.AddComponent<RecoveryTownCamera>();
            Loaded=Missing.Count==0&&TerrainInstances>0&&ActorInstances>0;
            Debug.Log("[Recovery] Town instantiated: "+WorldName+" / "+LevelName+", cells="+SourceCells+", terrain="+TerrainInstances+", actor visuals="+ActorInstances+", unresolved="+Missing.Count+". Simulation is not yet restored.");
        }
        UnityEngine.Object At(int x,int y)=>cells.TryGetValue(new Vector2Int(x,y),out var type)?type:null;
        bool HasHigherCardinalNearQuad(int x,int y,UnityEngine.Object type) {
            var quad=new[]{new Vector2Int(x,y),new Vector2Int(x,y+1),new Vector2Int(x+1,y+1),new Vector2Int(x+1,y)};
            var offsets=new[]{Vector2Int.left,Vector2Int.up,Vector2Int.right,Vector2Int.down};
            foreach(var cell in quad)foreach(var offset in offsets){var neighbour=At(cell.x+offset.x,cell.y+offset.y);if(neighbour!=null&&Num(neighbour,"m_sortingIndex")>Num(type,"m_sortingIndex"))return true;}
            return false;
        }
        void CollectFlatCells(object actor) {
            var type=R.Get(actor,"Data");if(type==null)return;
            var source=Items(R.Get(type,"m_modules")).FirstOrDefault(x=>x?.GetType().FullName=="Core.Actors.Modules.FootprintModule");
            if(source==null)return;bool flatten=R.Flag(source,"FlattensTerrain");
            var initial=Items(R.Get(actor,"InitialComponentData")).FirstOrDefault(x=>x?.GetType().FullName=="Core.Actors.Modules.FootprintModule+Component");
            if(initial!=null)flatten=R.Flag(initial,"m_flattenTerrain");if(!flatten)return;
            var position=(Vector2Int)R.Get(actor,"Position");int degrees=Num(actor,"Heading");var rotation=Quaternion.Euler(0,degrees,0);
            var footprint=initial!=null&&R.Flag(initial,"m_hasCustomFootprint")?R.Get(initial,"m_customFootprint"):R.Get(source,"GridFootprint");
            foreach(var item in Items(footprint)){var p=(Vector2Int)item;var v=rotation*new Vector3(p.x,0,p.y);flatCells.Add(position+new Vector2Int(Mathf.RoundToInt(v.x),Mathf.RoundToInt(v.z)));}
        }
        static AssetReference Tile(object group,int mask,int hash,out float rotation) {
            rotation=TownNativeTiles.Rotation(group,hash,mask).eulerAngles.y;
            return TownNativeTiles.Select(group,hash,mask);
        }
        void SpawnActor(UnityEngine.Object type,Vector3 position,int heading,Transform parent,int seed,object overrides,object sourceData,int depth) {
            if(depth>12){Missing.Add("Subactor cycle/depth: "+type.name);return;}
            var modules=Items(R.Get(type,"m_modules")).ToList();
            var visual=modules.FirstOrDefault(m=>m?.GetType().FullName=="Core.Actors.Modules.VisualModule");
            var component=Items(overrides).FirstOrDefault(m=>m?.GetType().FullName=="Core.Actors.Modules.VisualModule+Component");
            bool hidden=component!=null&&(R.Flag(component,"ShouldHide")||R.Flag(component,"ShouldHideSelf"));
            GameObject obj=null;
            if(visual!=null&&!hidden) {
                var mode=R.Get(visual,"VisualModeType");
                if(mode==null)Missing.Add("Visual mode: "+type.name);
                else if(mode.GetType().Name!="VisualModeNone") {
                    var reference=component!=null?R.Get(component,"Override") as AssetReference:null;
                    if(reference==null||string.IsNullOrEmpty(reference.AssetGUID))reference=VisualReference(mode,seed);
                    var prefab=Prefab(reference);
                    if(prefab==null)Missing.Add("Actor prefab: "+type.name+" / "+mode.GetType().Name);
                    else {obj=Instantiate(prefab,position,Quaternion.Euler(0,heading,0),parent);obj.name=type.name;ActorInstances++;if(depth>0)SubActorInstances++;}
                }
            } else if(depth==0) {if(hidden)HiddenVisualActors++;else NonVisualSourceActors++;}
            // Non-visual actors still own subactors, so retain their transform without pretending it is a rendered object.
            if(obj==null){obj=new GameObject(type.name+" (data)");obj.transform.SetParent(parent,false);obj.transform.SetPositionAndRotation(position,Quaternion.Euler(0,heading,0));}
            var record=obj.AddComponent<RecoveryTownActor>();record.SourceType=type;record.SourceData=sourceData;record.InitialComponentData=overrides;record.IsSubActor=depth>0;ActorVisualRecords.Add(record);
            foreach(var sub in Items(R.Get(type,"m_subActors"))) {
                var childType=R.Get(sub,"Type") as UnityEngine.Object;if(childType==null){Missing.Add("Null subactor type: "+type.name);continue;}
                var local=(Vector2)R.Get(sub,"LocalPosition");var childPosition=position+Quaternion.Euler(0,heading,0)*new Vector3(local.x,0,local.y);
                var childParent=R.Flag(sub,"DontAddAsChild")?parent:obj.transform;
                SpawnActor(childType,childPosition,heading,childParent,unchecked(seed*31+SubActorInstances+1),R.Get(sub,"ComponentData"),sub,depth+1);
            }
        }
        AssetReference VisualReference(object mode,int seed) {
            if(R.Get(mode,"Visual") is AssetReference single)return single;
            var choices=Items(R.Get(mode,"RandomVisuals")??R.Get(mode,"Visuals")).ToList();if(choices.Count==0)return null;
            if(mode.GetType().Name=="VisualModeSelectable")return R.Get(choices[0],"Visual") as AssetReference;
            if(mode.GetType().Name=="VisualModeRandomWeighted") {
                // Original consumes the global shuffle-bag RNG; Editor restoration uses a reproducible seed until that global state is restored.
                float total=choices.Sum(x=>Math.Max(0,F(x,"weight")));if(total<=0)return null;
                double pick=TownDataSemantics.SeededNext(0,int.MaxValue,seed)/(double)int.MaxValue*total;
                foreach(var choice in choices){pick-=Math.Max(0,F(choice,"weight"));if(pick<0)return R.Get(choice,"item") as AssetReference;}
                return R.Get(choices[choices.Count-1],"item") as AssetReference;
            }
            return choices[TownDataSemantics.SeededNext(0,choices.Count,seed)] as AssetReference;
        }

    }
    public sealed class RecoveryTownActor:MonoBehaviour {
        public UnityEngine.Object SourceType;
        [NonSerialized] public object SourceData,InitialComponentData;
        public bool IsSubActor;
    }
    public sealed class RecoveryTownCamera:MonoBehaviour {
        void Update(){var keyboard=UnityEngine.InputSystem.Keyboard.current;var mouse=UnityEngine.InputSystem.Mouse.current;if(keyboard==null)return;float x=(keyboard.dKey.isPressed?1:0)-(keyboard.aKey.isPressed?1:0),z=(keyboard.wKey.isPressed?1:0)-(keyboard.sKey.isPressed?1:0);transform.position+=new Vector3(x,0,z)*Time.unscaledDeltaTime*16;if(mouse!=null){var c=GetComponent<Camera>();c.orthographicSize=Mathf.Clamp(c.orthographicSize-mouse.scroll.ReadValue().y*.02f,5,60);}}
    }
}
