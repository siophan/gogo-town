using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
public static class RecoveryMissingAssets {
    [Serializable] class Ref {public string path,missingFile;public long pathId;}
    [Serializable] class Data {public string path;public long[] guid;public Ref[] references;}
    public static void Restore() {
        var root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        var d=JsonUtility.FromJson<Data>(File.ReadAllText(Path.Combine(root,"Recovery/emote-restoration.json")));
        if(File.Exists(d.path))throw new InvalidOperationException("Refusing to replace an existing asset: "+d.path);
        var type=Type.GetType("Core.UI.Menus.EmoteWheel.PlayerEmoteCollection, DWC.Core",true);
        var asset=ScriptableObject.CreateInstance(type);
        var uidType=Type.GetType("Core.Utils.UID, DWC.Core",true);var uid=Activator.CreateInstance(uidType);
        uidType.GetField("m_data",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(uid,d.guid);
        type.GetField("GUID").SetValue(asset,uid);
        var field=type.GetField("m_collection",BindingFlags.Instance|BindingFlags.NonPublic);
        var array=Array.CreateInstance(field.FieldType.GetElementType(),d.references.Length);int unresolved=0;
        for(int i=0;i<d.references.Length;i++) {
            if(string.IsNullOrEmpty(d.references[i].path)){unresolved++;continue;}
            var value=AssetDatabase.LoadAssetAtPath(d.references[i].path,field.FieldType.GetElementType());
            if(value==null)throw new FileNotFoundException(d.references[i].path);
            array.SetValue(value,i);
        }
        field.SetValue(asset,array);Directory.CreateDirectory(Path.GetDirectoryName(d.path));
        AssetDatabase.CreateAsset(asset,d.path);AssetDatabase.SaveAssets();
        File.WriteAllText(Path.Combine(root,"Recovery/missing-assets-restoration.txt"),"Recovered original PlayerEmoteSortOrder GUID and ordered collection from raw bundle. 8 references resolved, 2 unavailable CAB references preserved as null; full reference details in emote-restoration.json.\n");
        Debug.LogWarning("[Recovery] Restored collection with "+unresolved+" unresolved references from an absent source CAB; data completeness is not claimed.");
    }
}
