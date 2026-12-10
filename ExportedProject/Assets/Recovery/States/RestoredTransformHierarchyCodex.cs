using System.Collections.Generic;
using UnityEngine;
using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredTransformHierarchyCodex {
  [Restores("Core.Utils.BaseExtensions","GetAllChildren")]
  public static List<Transform> Children(Transform parent,bool recursive){var result=new List<Transform>();for(int i=0;i<parent.childCount;i++){var child=parent.GetChild(i);result.Add(child);if(recursive)result.AddRange(BaseExtensions.GetAllChildren(child,recursive));}return result;}
 }
}
