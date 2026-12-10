using System;using System.Collections.Generic;using Core.Tools.Extensions;using UnityEngine;using UnityEngine.AddressableAssets;using UnityEngine.ResourceManagement.AsyncOperations;
namespace GGT.Recovery.States {
 // Compatibility only: the exported Editor project has no original Windows Addressables catalog.
 // Reuse the established exported-asset provider; do not create a second key/path mapping.
 public static class CinematicExportResourceAdapterCodex {
  static readonly Dictionary<GameObject,AsyncOperationHandle<GameObject>> instances=new Dictionary<GameObject,AsyncOperationHandle<GameObject>>();
  public static int TrackedInstances=>instances.Count;
  public static AsyncOperationHandle<GameObject> Instantiate(AssetReference reference,Vector3 position){
#if UNITY_EDITOR
   if(reference==null)throw new NullReferenceException();
   try{var prefab=GGT.Recovery.ExportedAssets.Load<GameObject>(reference);var go=UnityEngine.Object.Instantiate(prefab,position,Quaternion.identity);var operation=Addressables.ResourceManager.CreateCompletedOperationWithException(go,null);instances.Add(go,operation);return operation;}
   catch(Exception error){return Addressables.ResourceManager.CreateCompletedOperationWithException<GameObject>(null,error);}
#else
   return reference.InstantiateAsync(position,Quaternion.identity,null);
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
