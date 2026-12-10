using System.Collections.Generic;using Core.Guide;using Core.Sandbox;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGuideSeenStateCodex {
 const string T="Core.Guide.GuideCollection/Instance";
 [Restores(T,"GetUnlockedList")]public static void GetUnlocked(GuideCollection.Instance self,ref List<UID> a_list){if(SandboxModeHelper.IsSandboxMode){foreach(var entry in self.Source.m_values)a_list.Add(entry.ID);}else a_list.AddRange(GuideCollection.Instance.__f_m_unlockedList(self));}
 [Restores(T,"RemoveUnlock")]public static bool Remove(GuideCollection.Instance self,UID a_uid){var list=GuideCollection.Instance.__f_m_unlockedList(self);int index=list.IndexOf(a_uid);if(index<0)return false;list.RemoveAt(index);return true;}
 [Restores(T,"MarkAsSeen")]public static void Seen(GuideCollection.Instance self,UID a_uid){var list=GuideCollection.Instance.__f_m_unseen(self);int index=list.IndexOf(a_uid);if(index>=0)list.RemoveAt(index);}
 [Restores(T,"IsUnseen")]public static bool IsUnseen(GuideCollection.Instance self,UID a_uid)=>!SandboxModeHelper.IsSandboxMode&&GuideCollection.Instance.__f_m_unseen(self).Contains(a_uid);
}}
