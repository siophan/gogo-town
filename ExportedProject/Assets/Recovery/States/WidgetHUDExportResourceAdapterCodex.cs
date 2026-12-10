using System;using System.Collections.Generic;using Core.Tools.Extensions;using UnityEngine;using UnityEngine.AddressableAssets;using UnityEngine.ResourceManagement.AsyncOperations;
namespace GGT.Recovery.States {
 // Editor compatibility only: use the existing GUID catalog provider. Native requests are
 // Addressables.InstantiateAsync(reference, parent, false, true); no alternate resource map.
 public static class WidgetHUDExportResourceAdapterCodex {
  static readonly Dictionary<GameObject,AsyncOperationHandle<GameObject>> instances=new Dictionary<GameObject,AsyncOperationHandle<GameObject>>();
  public static int TrackedInstances=>instances.Count;
  public static AsyncOperationHandle<GameObject> Instantiate(AssetReference reference,Transform parent){
#if UNITY_EDITOR
   try{var prefab=GGT.Recovery.ExportedAssets.Load<GameObject>(reference);var go=UnityEngine.Object.Instantiate(prefab,parent,false);var operation=Addressables.ResourceManager.CreateCompletedOperationWithException(go,null);instances.Add(go,operation);return operation;}
   catch(Exception error){return Addressables.ResourceManager.CreateCompletedOperationWithException<GameObject>(null,error);}
#else
   return Addressables.InstantiateAsync(reference,parent,false,true);
#endif
  }
  public static void Destroy(GameObject go){
#if UNITY_EDITOR
   if(instances.TryGetValue(go,out var operation)){instances.Remove(go);if(operation.IsValid())Addressables.Release(operation);if(Application.isPlaying)UnityEngine.Object.Destroy(go);else UnityEngine.Object.DestroyImmediate(go);return;}
#endif
   go.SafeDestroy();
  }
 }
}
