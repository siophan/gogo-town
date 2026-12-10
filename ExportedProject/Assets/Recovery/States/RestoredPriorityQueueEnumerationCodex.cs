using System;
using System.Collections;
using System.Collections.Generic;
using Core.Types;
namespace GGT.Recovery.States {
 public static class RestoredPriorityQueueEnumerationCodex {
  const string Q="Core.Types.PriorityQueue`2", C=Q+"/UnorderedItemsCollection", R=C+"/Enumerator";
  [Restores(Q,"get_UnorderedItems")]
  public static PriorityQueue<E,P>.UnorderedItemsCollection Items<E,P>(PriorityQueue<E,P> self){ref var value=ref PriorityQueue<E,P>.__f__unorderedItems(self);if(value==null)value=new PriorityQueue<E,P>.UnorderedItemsCollection(self);return value;}
  [Restores(C,".ctor")]
  public static void CollectionCtor<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self,PriorityQueue<E,P> queue){PriorityQueue<E,P>.UnorderedItemsCollection.__f__queue(self)=queue;}
  [Restores(C,"GetEnumerator")]
  public static PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator Enumerator<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self)=>new PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator(PriorityQueue<E,P>.UnorderedItemsCollection.__f__queue(self));
  [Restores(C,"System.Collections.ICollection.get_SyncRoot")]
  public static object SyncRoot<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self)=>self;
  [Restores(C,"get_Count")]
  public static int Count<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self)=>PriorityQueue<E,P>.__f__size(PriorityQueue<E,P>.UnorderedItemsCollection.__f__queue(self));
  [Restores(C,"System.Collections.ICollection.CopyTo")]
  public static void CopyTo<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self,Array array,int index){
   if(array==null)throw new System.ArgumentNullException();
   if(array.Rank!=1)throw new ArgumentException("Multi-dimensional arrays not supported.","array");
   if(array.GetLowerBound(0)!=0)throw new ArgumentException("Non-zero lower bound required.","array");
   if(index<0||index>array.Length)throw new ArgumentOutOfRangeException("index",index,"Index must be less or equal");
   var queue=PriorityQueue<E,P>.UnorderedItemsCollection.__f__queue(self);
   if(array.Length-index<PriorityQueue<E,P>.__f__size(queue))throw new ArgumentException("Invalid offset or length.");
   try{Array.Copy(PriorityQueue<E,P>.__f__nodes(queue),0,array,index,PriorityQueue<E,P>.__f__size(queue));}
   catch(ArrayTypeMismatchException){throw new ArgumentException("Invalid array type.","array");}
  }
  [Restores(C,"System.Collections.Generic.IEnumerable<(TElementElement,TPriorityPriority)>.GetEnumerator")]
  public static IEnumerator<(E,P)> GenericEnumerator<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self)=>self.GetEnumerator();
  [Restores(C,"System.Collections.IEnumerable.GetEnumerator")]
  public static IEnumerator ObjectEnumerator<E,P>(PriorityQueue<E,P>.UnorderedItemsCollection self)=>self.GetEnumerator();
  [Restores(R,".ctor")]
  public static void EnumeratorCtor<E,P>(ref PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator self,PriorityQueue<E,P> queue){
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__queue(ref self)=queue;
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__index(ref self)=0;
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__version(ref self)=PriorityQueue<E,P>.__f__version(queue);
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__bf_Current(ref self)=default;
  }
  [Restores(R,"MoveNext")]
  public static bool MoveNext<E,P>(ref PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator self){
   var queue=PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__queue(ref self);
   ref int index=ref PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__index(ref self);
   if(PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__version(ref self)==PriorityQueue<E,P>.__f__version(queue)&&(uint)index<(uint)PriorityQueue<E,P>.__f__size(queue)){
    PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__bf_Current(ref self)=PriorityQueue<E,P>.__f__nodes(queue)[index];index++;return true;
   }
   return self.MoveNextRare();
  }
  [Restores(R,"MoveNextRare")]
  public static bool Rare<E,P>(ref PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator self){
   var queue=PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__queue(ref self);
   if(PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__version(ref self)!=PriorityQueue<E,P>.__f__version(queue))throw new InvalidOperationException("Collection modified while iterating over it.");
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__index(ref self)=unchecked(PriorityQueue<E,P>.__f__size(queue)+1);
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__bf_Current(ref self)=default;return false;
  }
  [Restores(R,"System.Collections.IEnumerator.get_Current")]
  public static object Current<E,P>(ref PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator self)=>PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__bf_Current(ref self);
  [Restores(R,"System.Collections.IEnumerator.Reset")]
  public static void Reset<E,P>(ref PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator self){
   var queue=PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__queue(ref self);
   if(PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__version(ref self)!=PriorityQueue<E,P>.__f__version(queue))throw new InvalidOperationException("Collection modified while iterating over it.");
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__f__index(ref self)=0;
   PriorityQueue<E,P>.UnorderedItemsCollection.Enumerator.__bf_Current(ref self)=default;
  }
 }
}
