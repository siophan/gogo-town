using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Types;
namespace GGT.Recovery.States {
 public static class RestoredPriorityQueueRemovalCodex {
  const string Q="Core.Types.PriorityQueue`2";
  [Restores(Q,"FindIndex")]
  public static int Find<E,P>(PriorityQueue<E,P> self,E element,IEqualityComparer<E> comparer){
   comparer=comparer??EqualityComparer<E>.Default;
   var nodes=new ReadOnlySpan<(E,P)>(PriorityQueue<E,P>.__f__nodes(self),0,PriorityQueue<E,P>.__f__size(self));
   for(int i=0;i<nodes.Length;i++)if(comparer.Equals(element,nodes[i].Item1))return i;
   return -1;
  }
  [Restores(Q,"Remove")]
  public static bool Remove<E,P>(PriorityQueue<E,P> self,E element,out E removed,out P priority,IEqualityComparer<E> comparer){
   int index=self.FindIndex(element,comparer);
   if(index<0){removed=default;priority=default;return false;}
   var nodes=PriorityQueue<E,P>.__f__nodes(self);var node=nodes[index];removed=node.Item1;priority=node.Item2;
   int last=--PriorityQueue<E,P>.__f__size(self);
   // Native only moves down, even when the replacement priority is smaller than its new parent.
   if(index<last){if(PriorityQueue<E,P>.__f__comparer(self)==null)self.MoveDownDefaultComparer(nodes[last],index);else self.MoveDownCustomComparer(nodes[last],index);}
   nodes[last]=default; // Shared generic Remove clears unconditionally, unlike RemoveRootNode.
   PriorityQueue<E,P>.__f__version(self)++;
   return true;
  }
 }
}
