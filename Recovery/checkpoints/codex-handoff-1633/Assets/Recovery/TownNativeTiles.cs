using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery {
    // Native switch tables and deterministic selection for all four shipped TileVisGroup implementations.
    public static class TownNativeTiles {
        static readonly float[] angles={0,90,180,180,-90,-90,-90,180,0,90,0,90,0,0,-90,0};
        static readonly string[] cardinalFields={"","ConvexLL","ConvexUL","StraightL","ConvexUR","DualCornerLLUR","StraightT","ConcaveUL","ConvexLR","StraightB","DualCornerULLR","ConcaveLL","StraightR","ConcaveLR","ConcaveUR"};
        static object BaseGroup(object owner) {
            for(int i=0;i<16;i++){var next=R.Get(owner,"m_baseTileType");if(next==null)return owner;owner=next;}
            throw new InvalidOperationException("Cyclic tile material override group");
        }
        static AssetReferenceGameObject[] Choices(object owner,string name)=>R.Get(owner,name) is IEnumerable e?e.Cast<object>().Cast<AssetReferenceGameObject>().ToArray():Array.Empty<AssetReferenceGameObject>();
        public static AssetReferenceGameObject Select(object owner,int hash,int mask) {
            owner=BaseGroup(owner);bool cardinal=owner.GetType().Name=="TileVisGroupCardinalSO";string field;int bias=0;
            if(mask<1||mask>17)throw new ArgumentOutOfRangeException(nameof(mask),"No prefab group for TileVisDef");
            if(mask==16)field="m_tileFloorFlatPrefab";
            else if(mask==17){field=Choices(owner,"m_tileFloorEdgeRimPrefab").Length>0?"m_tileFloorEdgeRimPrefab":"m_tileFloorFlatPrefab";if(field=="m_tileFloorEdgeRimPrefab")bias=Convert.ToInt32(R.Get(owner,"m_tileFloorEdgeRimRandBiasOffset"));}
            else if(mask==15){field="m_tileFloorPrefab";if(!cardinal)bias=Convert.ToInt32(R.Get(owner,"m_tileFloorRandBiasOffset"));}
            else if(cardinal)field="m_tile"+cardinalFields[mask]+"Prefab";
            else field="m_tile"+(mask==1||mask==2||mask==4||mask==8?"Convex":mask==5||mask==10?"DualCorner":mask==7||mask==11||mask==13||mask==14?"Concave":"Straight")+"Prefab";
            var choices=Choices(owner,field);if(choices.Length==0)throw new InvalidOperationException("Empty tile prefab group "+((UnityEngine.Object)owner).name+"."+field);
            return choices[Math.Max(0,TownDataSemantics.SeededNext(-bias,choices.Length,hash))];
        }
        public static Quaternion Rotation(object owner,int hash,int mask) {
            owner=BaseGroup(owner);bool cardinal=owner.GetType().Name=="TileVisGroupCardinalSO";
            if(mask>=15&&mask<=17)return !cardinal||R.Flag(owner,"m_allowFloorRandomRotation")?Quaternion.Euler(0,TownDataSemantics.SeededNext(0,4,hash)*90,0):Quaternion.identity;
            return !cardinal&&mask>=1&&mask<=14?Quaternion.Euler(0,angles[mask],0):Quaternion.identity;
        }
        public static object GetPrefab(object owner,object hash,object definition)=>Select(owner,Convert.ToInt32(hash),Convert.ToInt32(definition));
        public static object GetRotation(object owner,object hash,object definition)=>Rotation(owner,Convert.ToInt32(hash),Convert.ToInt32(definition));
    }
}
