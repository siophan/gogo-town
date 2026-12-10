using Core.GFX.Cinematics;using Core.Managers.Common;using Core.Networking;using Core.States;using Core.UI;
namespace GGT.Recovery.States {public static class RestoredCinematicStateTransitionsCodex {
 [Restores("Core.GFX.Cinematics.CinematicState","SetState")]
 public static void State(CinematicState self,CinematicState.ENetworkCinematicState state){CinematicState.__f_m_cinematicNetworkState(self)=state;CinematicState.__f_m_stateEnteredAtSec(self)=NetworkMessage.NowSec;}
 [Restores("Core.GFX.Cinematics.CinematicState","CLIENT_RequestEnterCinematic")]
 public static void RequestEnter(CinematicState self){self.SetState((CinematicState.ENetworkCinematicState)1);NetworkMessage.SendMessage((NetworkMessage.MessageType)63,null,false);}
 [Restores("Core.GFX.Cinematics.CinematicState","CLIENT_RequestEndCinematic")]
 public static void RequestExit(CinematicState self){self.SetState((CinematicState.ENetworkCinematicState)7);NetworkMessage.SendMessage((NetworkMessage.MessageType)65,null,false);}
 [Restores("Core.GFX.Cinematics.CinematicState","TryEnterCinematicState")]
 public static bool Enter(CinematicState self){if(NetworkState.CurrentState!=NetworkState.ENetworkState.Client){UIManager.Instance.CloseMenusForCinematic();return false;}if((int)CinematicState.__f_m_cinematicNetworkState(self)==0)self.CLIENT_RequestEnterCinematic();return true;}
 [Restores("Core.GFX.Cinematics.CinematicState","TryExitCinematicState")]
 public static void Exit(CinematicState self){if(NetworkState.CurrentState!=NetworkState.ENetworkState.Client)GameManager.Instance.StateMachine.SetState<GameState_Run>();else self.CLIENT_RequestEndCinematic();}
}}
