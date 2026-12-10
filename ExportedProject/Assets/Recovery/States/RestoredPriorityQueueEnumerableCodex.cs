using System;
using System.Collections.Generic;
using Core.Types;
namespace GGT.Recovery.States {
 public static class RestoredPriorityQueueEnumerableCodex {
  [Restores("Core.Types.EnumerableHelpers","ToArray")]
  public static T[] ToArray<T>(IEnumerable<T> source,out int length){
   if(source is ICollection<T> collection){int count=collection.Count;if(count!=0){var result=new T[count];collection.CopyTo(result,0);length=count;return result;}length=0;return Array.Empty<T>();}
   using(var iterator=source.GetEnumerator()){
    if(iterator.MoveNext()){
     var result=new T[4];result[0]=iterator.Current;int count=1;
     while(iterator.MoveNext()){
      if(count==result.Length){int capacity=unchecked(count*2);if((uint)capacity>int.MaxValue)capacity=count<int.MaxValue?int.MaxValue:unchecked(count+1);Array.Resize(ref result,capacity);}
      result[count++]=iterator.Current;
     }
     length=count;return result; // Native writes out length before disposing nonempty iterator.
    }
   }
   length=0;return Array.Empty<T>(); // Empty iterator is disposed before this write.
  }
  [Restores("Core.Types.PriorityQueue`2",".ctor")]
  public static void Ctor<E,P>(PriorityQueue<E,P> self,IEnumerable<(E,P)> items)=>CtorComparer(self,items,null);
  [Restores("Core.Types.PriorityQueue`2",".ctor")]
  public static void CtorComparer<E,P>(PriorityQueue<E,P> self,IEnumerable<(E,P)> items,IComparer<P> comparer){
   if(items==null)throw new System.ArgumentNullException();
   PriorityQueue<E,P>.__f__nodes(self)=EnumerableHelpers.ToArray(items,out PriorityQueue<E,P>.__f__size(self));
   PriorityQueue<E,P>.__f__comparer(self)=PriorityQueue<E,P>.InitializeComparer(comparer);
   if(PriorityQueue<E,P>.__f__size(self)>1)self.Heapify();
  }
 }
}
