using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace GGT.Recovery {
    // Editor-only resource provider: original catalog key -> exported asset. Never reads a Windows bundle.
    public static class ExportedAssets {
        [Serializable] class Row { public string key,path,type; }
        [Serializable] class Catalog {public List<Row> entries;}
        static Dictionary<string,List<Row>> entries;
        static Dictionary<string,string> files;
        static readonly Dictionary<string,UnityEngine.Object> loaded=new Dictionary<string,UnityEngine.Object>();
        public static int LoadedCount=>loaded.Count;
        public static void Initialize() {
#if UNITY_EDITOR
            if(entries!=null)return;
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Recovery/catalog-map.json"));
            var data=JsonUtility.FromJson<Catalog>(File.ReadAllText(path));
            entries=data.entries.GroupBy(x=>x.key).ToDictionary(g=>g.Key,g=>g.ToList());
            files=AssetDatabase.GetAllAssetPaths().GroupBy(x=>x.ToLowerInvariant()).ToDictionary(g=>g.Key,g=>g.First());
            Debug.Log("[Recovery] Exported asset provider ready: "+entries.Count+" catalog keys.");
#else
            throw new PlatformNotSupportedException("ExportedAssets requires Unity Editor; player bundles have not been rebuilt.");
#endif
        }
        public static UnityEngine.Object Load(string key,Type type,string subObject=null) {
#if UNITY_EDITOR
            Initialize();string cacheKey=key+"|"+type.FullName+"|"+subObject;
            if(loaded.TryGetValue(cacheKey,out var cached)&&cached!=null)return cached;
            if(!entries.TryGetValue(key,out var rows)) {
                if(!key.StartsWith("Assets/"))throw new KeyNotFoundException("Catalog key not found: "+key);
                rows=new List<Row>{new Row{path=key}};
            }
            foreach(var row in rows)foreach(var candidate in Candidates(row.path,type))if(files.TryGetValue(candidate.ToLowerInvariant(),out var path)) {
                var obj=string.IsNullOrEmpty(subObject)?AssetDatabase.LoadAssetAtPath(path,type):AssetDatabase.LoadAllAssetsAtPath(path).FirstOrDefault(x=>type.IsInstanceOfType(x)&&x.name==subObject);
                if(obj==null)continue;
                loaded[cacheKey]=obj;return obj;
            }
            throw new FileNotFoundException("Exported asset missing or wrong type: "+key+" ("+type.Name+"); original "+string.Join(",",rows.Select(x=>x.path).Distinct()));
#else
            throw new PlatformNotSupportedException();
#endif
        }
        public static IEnumerable<string> Paths(string key,Type type) {
            Initialize();
            if(!entries.TryGetValue(key,out var rows))throw new KeyNotFoundException("Catalog label not found: "+key);
            foreach(var path in rows.Where(r=> {
                var t=System.Type.GetType(r.type+", DWC.Core",false)??System.Type.GetType(r.type+", UnityEngine.CoreModule",false);
                return t!=null&&type.IsAssignableFrom(t);
            }).Select(r=>r.path).Distinct())yield return path;
        }
        public static T Load<T>(AssetReference reference) where T:UnityEngine.Object=> (T)Load(reference.AssetGUID,typeof(T),reference.SubObjectName);
        static IEnumerable<string> Candidates(string path,Type type) {
            yield return path;
            if(typeof(GameObject).IsAssignableFrom(type))yield return Path.ChangeExtension(path,".prefab");
            if(typeof(Texture).IsAssignableFrom(type))yield return Path.ChangeExtension(path,".png");
            if(typeof(AudioClip).IsAssignableFrom(type)) {yield return Path.ChangeExtension(path,".wav");yield return Path.ChangeExtension(path,".ogg");}
            yield return Path.ChangeExtension(path,".asset");
        }
    }
}
