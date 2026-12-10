using System.Collections.Generic;using Core.Achievements;using Core.GameData;using Core.Level;using Core.Managers.Common;using U=UnityEngine.Object;
namespace GGT.Recovery.States {public static class RestoredAchievementManagerQueriesCodex {
 const string T="Core.Achievements.AchievementManager";
 [Restores(T,"TryGetAchievementStat")]
 public static bool Find(AchievementManager self,AchievementStatUnlock.ECode code,out List<AchievementSO> definitions){return self.m_statUnlocks.TryGetValue(code,out definitions);}
 [Restores(T,"CurrentWorldSupportsAchievements",IsStatic=true)]
 public static bool Current(){if(GameManager.Instance.SKU.DisableAchievements)return false;if((U)GameDataManager.Instance.m_worldInstanceData.ActiveWorldData==null)return true;return GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.SupportsAchievements;}
 [Restores(T,"SupportsAchievements",IsStatic=true)]
 public static bool Supports(WorldData world){if(GameManager.Instance.SKU.DisableAchievements)return false;return world.SupportsAchievements;}
}}
