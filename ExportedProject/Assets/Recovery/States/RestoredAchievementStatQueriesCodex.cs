using System;using System.Collections.Generic;using Core.Achievements;using Core.Common;using U=UnityEngine.Object;
namespace GGT.Recovery.States {public static class RestoredAchievementStatQueriesCodex {
 const string T="Core.Achievements.AchievementStatUnlock";
 [Restores(T,"IsValidTarget")]
 public static bool Target(ref AchievementStatUnlock self,ScriptableObjectWithGUID target){switch(AchievementStatUnlock.__f_m_mode(ref self)){
 case AchievementStatUnlock.EMode.AnyTarget:return true;
 case AchievementStatUnlock.EMode.SpecificTarget:return (U)AchievementStatUnlock.__f_TargetActorType(ref self)==(U)target;
 case AchievementStatUnlock.EMode.TargetGroup:foreach(var item in AchievementStatUnlock.__f_m_targetGroup(ref self))if((U)item==(U)target)return true;return false;
 default:throw new ArgumentOutOfRangeException();}}
 [Restores(T,"GetCount")]
 public static int Count(ref AchievementStatUnlock self){if(!AchievementStats.Instance.Stats.TryGetValue(self.Code,out var values))return 0;switch(AchievementStatUnlock.__f_m_mode(ref self)){
 case AchievementStatUnlock.EMode.AnyTarget:int sum=0;foreach(var pair in values)sum=unchecked(sum+pair.Value);return sum;
 case AchievementStatUnlock.EMode.SpecificTarget:var target=AchievementStatUnlock.__f_TargetActorType(ref self);return (U)target!=null?values.GetValueOrDefault(target,0):0;
 case AchievementStatUnlock.EMode.TargetGroup:var group=AchievementStatUnlock.__f_m_targetGroup(ref self);if(group==null)return 0;int count=0;foreach(var item in group)if((U)item!=null)count=unchecked(count+values.GetValueOrDefault(item,0));return count;
 default:throw new ArgumentOutOfRangeException();}}
 [Restores(T,"IsMet")]
 public static bool Met(ref AchievementStatUnlock self){return self.GetCount()>=self.Count;}
 [Restores(T,"FromTarget",IsStatic=true)]
 public static AchievementStatUnlock From(AchievementStatUnlock.ECode code,int count,ScriptableObjectWithGUID target){var result=new AchievementStatUnlock{Code=code,Count=count};AchievementStatUnlock.__f_TargetActorType(ref result)=target;AchievementStatUnlock.__f_m_mode(ref result)=(U)target!=null?AchievementStatUnlock.EMode.SpecificTarget:AchievementStatUnlock.EMode.AnyTarget;return result;}
}}
