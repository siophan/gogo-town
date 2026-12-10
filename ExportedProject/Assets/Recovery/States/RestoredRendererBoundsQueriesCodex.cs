using System.Collections.Generic;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredRendererBoundsQueriesCodex {
  const string T="Core.Utils.BaseExtensions";
  [Restores(T,"GatherVisualBounds")]
  public static bool All(GameObject root,bool includeInactive,out Bounds bounds){var renderers=root.GetComponentsInChildren<Renderer>(includeInactive);if(renderers.Length==0){bounds=default;return false;}bounds=renderers[0].bounds;for(int i=1;i<renderers.Length;i++){Bounds next=renderers[i].bounds;bounds.Encapsulate(next.min);bounds.Encapsulate(next.max);}return true;}
  [Restores(T,"GatherVisualBoundsMeshRendererOnly")]
  public static bool MeshWorld(GameObject root,bool includeInactive,out Bounds bounds){var renderers=new List<Renderer>();renderers.AddRange(root.GetComponentsInChildren<MeshRenderer>(includeInactive));renderers.AddRange(root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive));return Aggregate(renderers,false,out bounds);}
  [Restores(T,"GatherVisualLocalBoundsMeshRendererOnly")]
  public static bool MeshLocal(GameObject root,bool includeInactive,out Bounds bounds){var renderers=new List<Renderer>();renderers.AddRange(root.GetComponentsInChildren<MeshRenderer>(includeInactive));renderers.AddRange(root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive));return Aggregate(renderers,true,out bounds);}
  static bool Aggregate(List<Renderer> renderers,bool local,out Bounds bounds){if(renderers.Count==0){bounds=default;return false;}bounds=local?renderers[0].localBounds:renderers[0].bounds;for(int i=1;i<renderers.Count;i++){Bounds next=local?renderers[i].localBounds:renderers[i].bounds;bounds.Encapsulate(next.min);bounds.Encapsulate(next.max);}return true;}
 }
}
