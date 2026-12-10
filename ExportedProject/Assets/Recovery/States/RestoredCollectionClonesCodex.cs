using System;
using System.Collections.Generic;
using System.Linq;
namespace GGT.Recovery.States {
 public static class RestoredCollectionClonesCodex {
  [Restores("Core.Tools.Extensions.HashSetExtensions","Clone")]
  public static HashSet<T> Set<T>(HashSet<T> source){var result=new HashSet<T>();foreach(var value in source)result.Add(value);return result;}
  [Restores("Core.Utils.BaseExtensions","ShallowClone")]
  public static List<T> Shallow<T>(List<T> source)=>new List<T>(source);
  [Restores("Core.Utils.BaseExtensions","DeepClone")]
  public static IList<T> Deep<T>(IList<T> source)where T:ICloneable=>source.Select(item=>(T)item.Clone()).ToList();
 }
}
