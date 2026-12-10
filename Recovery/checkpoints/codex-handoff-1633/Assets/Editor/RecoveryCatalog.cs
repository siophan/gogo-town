using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.AddressableAssets.ResourceLocators;
public static class RecoveryCatalog
{
    [Serializable] public class Entry { public string key,path,type; public string[] dependencies; }
    [Serializable] public class Data { public List<Entry> entries=new List<Entry>(); }
    public static void Export() {
        var root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        var type=typeof(ContentCatalogData);
        var method=type.GetMethod("LoadFromFile",BindingFlags.Static|BindingFlags.NonPublic);
        var args=new object[]{Path.Combine(root,"AuxiliaryFiles/StreamingAssets_raw/aa/catalog.bin"),method.GetParameters()[1].ParameterType==typeof(bool)?(object)false:1024};
        var catalog=method.Invoke(null,args);
        var make=type.GetMethod("CreateCustomLocator",BindingFlags.Instance|BindingFlags.NonPublic);
        var locator=(IResourceLocator)make.Invoke(catalog,new object[]{"Recovery",null});
        var data=new Data();
        foreach(var key in locator.Keys) if(locator.Locate(key,null,out var locations))foreach(var location in locations)
            if(location.InternalId.StartsWith("Assets/",StringComparison.OrdinalIgnoreCase))data.entries.Add(new Entry{key=key.ToString(),path=location.InternalId,type=location.ResourceType?.FullName,dependencies=location.Dependencies?.Take(1).Select(d=>d.InternalId).ToArray()});
        File.WriteAllText(Path.Combine(root,"Recovery/catalog-map.json"),JsonUtility.ToJson(data,true));
        Debug.Log("[Recovery] Catalog entries="+data.entries.Count);
    }
}
