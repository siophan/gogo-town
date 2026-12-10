using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredHierarchyNamesCodex {
  [Restores("Core.Tools.Extensions.GameObjectExtensions","GetFullName")]
  public static string FullName(GameObject gameObject){string result=gameObject.name;while(gameObject.transform.parent){gameObject=gameObject.transform.parent.gameObject;result=string.Concat(gameObject.name,"/",result);}return result;}
 }
}
