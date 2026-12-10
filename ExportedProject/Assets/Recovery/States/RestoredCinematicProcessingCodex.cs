using Core.GFX.Cinematics;using Core.Managers.Common;using Core.Networking;using Core.States;using Core.UI;
namespace GGT.Recovery.States { public static class RestoredCinematicProcessingCodex {
 [Restores("Core.GFX.Cinematics.CinematicState","CLIENT_RequestMapSetup")]
 public static void RequestMap(CinematicState self){self.SetState((CinematicState.ENetworkCinematicState)3);NetworkMessage.SendMessage((NetworkMessage.MessageType)64,null,false);}
 [Restores("Core.GFX.Cinematics.CinematicState","AbandonCinematic")]
 public static void Abandon(CinematicState self){NetworkMessage.SendMessage((NetworkMessage.MessageType)65,null,false);self.SetState(CinematicState.ENetworkCinematicState.None);CinematicState.__f_m_manager(self).DropQueuedCinematic();if(GameManager.Instance.StateMachine.CurrentState is GameState_Cinematic)GameManager.Instance.StateMachine.SetState<GameState_Run>();}
 [Restores("Core.GFX.Cinematics.CinematicState","TickWatchdog")]
 public static void Watchdog(CinematicState self){if(NetworkState.CurrentState!=NetworkState.ENetworkState.Client)return;if((int)CinematicState.__f_m_cinematicNetworkState(self)==6)return;float elapsed=NetworkMessage.NowSec-CinematicState.__f_m_stateEnteredAtSec(self);if(20f>elapsed)return;Core.Debugging.Log.Error((object)string.Format("#CinematicState# Watchdog: stuck in {0} for >={1:F0}s, abandoning cinematic",CinematicState.__f_m_cinematicNetworkState(self),20f),(UnityEngine.Object)null);self.AbandonCinematic();}
 [Restores("Core.GFX.Cinematics.CinematicState","ProcessClientNetworkState")]
 public static void Process(CinematicState self){if(!CinematicState.__f_m_manager(self).CanPlayCinematic)return;switch((int)CinematicState.__f_m_cinematicNetworkState(self)){case 2:UIManager.Instance.CloseMenusForCinematic();GameManager.Instance.StateMachine.SetState<GameState_Cinematic>();self.CLIENT_RequestMapSetup();break;case 4:self.SetState((CinematicState.ENetworkCinematicState)5);break;case 5:self.SetState((CinematicState.ENetworkCinematicState)6);CinematicState.__f_m_manager(self).DequeueNextCinematic();break;}}
 [Restores("Core.GFX.Cinematics.CinematicState","TryProcess")]
 public static bool TryProcess(CinematicState self){if((int)CinematicState.__f_m_cinematicNetworkState(self)==0)return false;self.TickWatchdog();if((int)CinematicState.__f_m_cinematicNetworkState(self)==0)return false;self.ProcessClientNetworkState();return true;}
}}
