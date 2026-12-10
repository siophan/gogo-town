using System;
using System.Collections.Generic;
using Core.Types;
namespace GGT.Recovery.States {
 public static class RestoredPriorityQueueBulkCodex {
  const string Q="Core.Types.PriorityQueue`2";
  [Restores(Q,"EnqueueRange")]
  public static void Pairs<E,P>(PriorityQueue<E,P> self,IEnumerable<(E,P)> items){
   if(items==null)throw new System.ArgumentNullException();
   var collection=items as ICollection<(E,P)>;int count=0;
   if(collection!=null){count=collection.Count;if(count>PriorityQueue<E,P>.__f__nodes(self).Length-PriorityQueue<E,P>.__f__size(self))self.Grow(unchecked(PriorityQueue<E,P>.__f__size(self)+count));}
   if(PriorityQueue<E,P>.__f__size(self)!=0){foreach(var item in items)self.Enqueue(item.Item1,item.Item2);return;}
   var nodes=PriorityQueue<E,P>.__f__nodes(self);
   if(collection!=null)collection.CopyTo(nodes,0);
   else{count=0;foreach(var item in items){if(nodes.Length==count){self.Grow(count+1);nodes=PriorityQueue<E,P>.__f__nodes(self);}nodes[count++]=item;}}
   PriorityQueue<E,P>.__f__size(self)=count;PriorityQueue<E,P>.__f__version(self)++;
   if(count>1)self.Heapify();
  }
  [Restores(Q,"EnqueueRange")]
  public static void Elements<E,P>(PriorityQueue<E,P> self,IEnumerable<E> elements,P priority){
   if(elements==null)throw new System.ArgumentNullException();
   // Native RGCTX slot31 is ICollection<ValueTuple<E,P>>, even for this elements overload.
   // Preserve the original preallocation cast instead of substituting ICollection<E>.
   var collection=elements as ICollection<(E,P)>;
   if(collection!=null){int count=collection.Count;if(count>PriorityQueue<E,P>.__f__nodes(self).Length-PriorityQueue<E,P>.__f__size(self))self.Grow(unchecked(PriorityQueue<E,P>.__f__size(self)+count));}
   if(PriorityQueue<E,P>.__f__size(self)!=0){foreach(var element in elements)self.Enqueue(element,priority);return;}
   var nodes=PriorityQueue<E,P>.__f__nodes(self);int size=0;
   foreach(var element in elements){if(nodes.Length==size){self.Grow(size+1);nodes=PriorityQueue<E,P>.__f__nodes(self);}nodes[size++]=(element,priority);}
   PriorityQueue<E,P>.__f__size(self)=size;PriorityQueue<E,P>.__f__version(self)++;
   if(size>1)self.Heapify();
  }
 }
}
