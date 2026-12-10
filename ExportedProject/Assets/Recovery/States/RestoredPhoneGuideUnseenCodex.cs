using System.Collections.Generic;using Core.Guide;using Core.Utils;using Core.Sandbox;
namespace GGT.Recovery.States {public static class RestoredPhoneGuideUnseenCodex {
 const string T="Core.Guide.GuideCollection",I=T+"/Instance";
 [Restores(I,".ctor")]public static void Constructor(GuideCollection.Instance self,GuideCollection a_source){GuideCollection.Instance.__f_m_unseen(self)=new List<UID>();GuideCollection.Instance.__f_m_unlockedList(self)=new List<UID>();GuideCollection.Instance.__bf_Source(self)=a_source;}
 [Restores(I,"GetUnseenList")]public static void Unseen(GuideCollection.Instance self,ref List<UID> a_list){if(SandboxModeHelper.IsSandboxMode)return;a_list.AddRange(GuideCollection.Instance.__f_m_unseen(self));}
 [Restores(T+"/GuideEntry","get_ID")]public static UID Id(ref GuideCollection.GuideEntry self)=>GuideCollection.GuideEntry.__f_m_id(ref self);
 [Restores(T,"GetUnseenCount")]public static int Count(GuideCollection self,ref GuideCollection.Instance a_guideInstance,GuideCategory a_category){int result=0;using(ThreadSafeListPool<UID>.Get(out var ids)){a_guideInstance.GetUnseenList(ref ids);foreach(var id in ids)if(self.TryGetValue(id,out var entry)&&(!a_category||entry.Category==a_category))result++;}return result;}
}}
