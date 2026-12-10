using System.Collections.Generic;using Core.Guide;using Core.Debugging;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGuideKnownQueriesCodex {
 const string T="Core.Guide.GuideCollection";
 [Restores(T,"GetKnownCategories")]
 public static List<GuideCategory> Categories(GuideCollection self,ref GuideCollection.Instance instance){
  var result=new List<GuideCategory>();
  if(DebugOptions.UnlockEverything){foreach(var entry in self.m_values)if(!result.Contains(entry.Category))result.Add(entry.Category);}
  else {
   foreach(var reference in self.m_defaultUnlocks)if(self.TryGetValue(reference.ItemId,out var entry)&&!result.Contains(entry.Category))result.Add(entry.Category);
   using(ThreadSafeListPool<UID>.Get(out var ids)){instance.GetUnlockedList(ref ids);foreach(var id in ids)if(self.TryGetValue(id,out var entry)&&!result.Contains(entry.Category))result.Add(entry.Category);}
  }
  return result;
 }
 [Restores(T,"GetKnownEntries")]
 public static List<GuideCollection.GuideEntry> Entries(GuideCollection self,UID category,ref GuideCollection.Instance instance){
  var result=new List<GuideCollection.GuideEntry>();
  if(DebugOptions.UnlockEverything){foreach(var entry in self.m_values)if(!result.Contains(entry)&&entry.Category.ID==category)result.Add(entry);}
  else {
   // Native default-ref pass deliberately preserves duplicate references.
   foreach(var reference in self.m_defaultUnlocks)if(self.TryGetValue(reference.ItemId,out var entry)&&entry.Category.ID==category)result.Add(entry);
   foreach(var entry in self.m_values)if(entry.Category.ID==category&&instance.IsUnlocked(entry.ID)&&!result.Contains(entry))result.Add(entry);
  }
  return result;
 }
}}
