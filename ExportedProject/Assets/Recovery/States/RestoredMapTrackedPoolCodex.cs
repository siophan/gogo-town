using System;
using System.Collections.Generic;
using Core.Pooling;
using Thunderlib.Pooling;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapTrackedPoolCodex {
  const string T="Thunderlib.Pooling.TrackedPrefabPool`1";
  [Restores(T,".ctor")]
  public static void Constructor<TItem>(TrackedPrefabPool<TItem> self,TItem a_prefab,Transform a_poolTransform)where TItem:MonoBehaviour,IPoolItem{
   // The retained dummy base constructor receives nulls. Reapply its original three
   // field initializers with the real arguments before the native subclass list allocation.
   self.DisableOnReturn=true;PrefabPool<TItem>.__f_m_prefab(self)=a_prefab;PrefabPool<TItem>.__f_m_poolTransform(self)=a_poolTransform;
   TrackedPrefabPool<TItem>.__f_m_trackedItems(self)=new List<TItem>();
  }
  [Restores(T,"set_OnReturnAction")]
  public static void ReturnAction<TItem>(TrackedPrefabPool<TItem> self,Action<TItem> value)where TItem:MonoBehaviour,IPoolItem=>TrackedPrefabPool<TItem>.__f_m_onReturnAction(self)=value;
  [Restores(T,"set_OnTakenAction")]
  public static void TakenAction<TItem>(TrackedPrefabPool<TItem> self,Action<TItem> value)where TItem:MonoBehaviour,IPoolItem=>TrackedPrefabPool<TItem>.__f_m_onTakenAction(self)=value;
  [Restores(T,"get_TrackedItems")]
  public static List<TItem> Items<TItem>(TrackedPrefabPool<TItem> self)where TItem:MonoBehaviour,IPoolItem=>TrackedPrefabPool<TItem>.__f_m_trackedItems(self);
  [Restores(T,"OnItemTaken")]
  public static void Taken<TItem>(TrackedPrefabPool<TItem> self,TItem a_item)where TItem:MonoBehaviour,IPoolItem{
   TrackedPrefabPool<TItem>.__f_m_trackedItems(self).Add(a_item);TrackedPrefabPool<TItem>.__f_m_onTakenAction(self)?.Invoke(a_item);
  }
  [Restores(T,"OnItemReturned")]
  public static void Returned<TItem>(TrackedPrefabPool<TItem> self,TItem a_item)where TItem:MonoBehaviour,IPoolItem{
   TrackedPrefabPool<TItem>.__f_m_trackedItems(self).Remove(a_item);TrackedPrefabPool<TItem>.__f_m_onReturnAction(self)?.Invoke(a_item);
  }
  [Restores(T,"ReturnAll")]
  public static void ReturnAll<TItem>(TrackedPrefabPool<TItem> self)where TItem:MonoBehaviour,IPoolItem{
   for(int i=TrackedPrefabPool<TItem>.__f_m_trackedItems(self).Count-1;i>=0;i--)self.Return(TrackedPrefabPool<TItem>.__f_m_trackedItems(self)[i]);
   TrackedPrefabPool<TItem>.__f_m_trackedItems(self).Clear();
  }
 }
}
