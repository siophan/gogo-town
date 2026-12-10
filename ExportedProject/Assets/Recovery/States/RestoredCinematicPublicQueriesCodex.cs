using Core.Assets;using Core.Cinematics;using Core.GameData;using Core.GameData.Data;using Core.GFX.Cinematics;using Core.Localization;using Core.Managers.Common;using Core.Player;using Core.States;
namespace GGT.Recovery.States { public static class RestoredCinematicPublicQueriesCodex {
 [Restores("Core.Managers.Common.CinematicManager","PostInitInternal")]
 public static void Post(CinematicManager self){self.CacheCinematicSOs();}
 [Restores("Core.Managers.Common.CinematicManager","CacheCinematicSOs")]
 public static void Cache(CinematicManager self){self.m_allCinematicSO=AssetManager.Instance.GetAssetsOfType<CinematicSO>().ToArray();}
 [Restores("Core.Managers.Common.CinematicManager","QueueAndPlayIfUnseen")]
 public static void Unseen(CinematicManager self,DialogueSO dialogue){if(GameDataManager.Instance.TryGetData<GameData_ConversationHistory>(out var history)&&history.IsCinematicDialogueSeen(dialogue))return;if(!CinematicManager.Instance.IsQueued(dialogue))CinematicManager.Instance.QueuePlayCinematic(dialogue,null);}
 [Restores("Core.Managers.Common.CinematicManager","Network_OnCinematic")]
 public static void Received(CinematicManager self,NetworkMessage_Cinematic message){self.QueuePlayCinematic(message.Sequence,message.Data);}
 [Restores("Core.GFX.Cinematics.CinematicState","IsInCinematic")]
 public static bool IsInCinematic(CinematicState self,int actor){if(PlayerManager.Instance.IsRemotePlayer(actor))return CinematicState.__f_m_remotePlayersInCinematics(self).Contains(actor);return GameManager.Instance.StateMachine.CurrentState is GameState_Cinematic;}
}}
