using Core.GFX.Cinematics;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.States;
namespace GGT.Recovery.States {
 public static class RestoredCinematicLifecycleCodex {
  [Restores("Core.GFX.Cinematics.CinematicState","OnGameStart")]
  public static void Start(CinematicState self,CinematicManager manager) {
   CinematicState.__f_m_manager(self)=manager;
   PlayerManager.Instance.OnPlayerLeft.AddListener(self.EVENT_OnPlayerLeft);
   NetworkState.OnNetworkStateChanged.AddListener(self.EVENT_OnNetworkStateChange);
   self.EVENT_OnNetworkStateChange(NetworkState.CurrentState,NetworkState.CurrentState);
  }
  [Restores("Core.GFX.Cinematics.CinematicState","OnGameExit")]
  public static void Exit(CinematicState self) {
   NetworkState.OnNetworkStateChanged.RemoveListener(self.EVENT_OnNetworkStateChange);
   PlayerManager.Instance.OnPlayerLeft.RemoveListener(self.EVENT_OnPlayerLeft);
   CinematicState.__f_m_remotePlayersInCinematics(self).Clear();
   self.SetState(CinematicState.ENetworkCinematicState.None);
  }
  [Restores("Core.GFX.Cinematics.CinematicState","EVENT_OnPlayerLeft")]
  public static void PlayerLeft(CinematicState self,int player) { CinematicState.__f_m_remotePlayersInCinematics(self).Remove(player); }
  [Restores("Core.GFX.Cinematics.CinematicState","EVENT_OnNetworkStateChange")]
  public static void NetworkChanged(CinematicState self,NetworkState.ENetworkState oldState,NetworkState.ENetworkState state) {
   if(state==NetworkState.ENetworkState.Client) {
    if(!CinematicState.__f_m_clientListener(self)) {
     ClientNetworking.Instance.OnMessageReceived.AddListener(self.EVENT_OnCinematicRequestProcessed);
     CinematicState.__f_m_clientListener(self)=true;
    }
   } else if(CinematicState.__f_m_clientListener(self)) {
    ClientNetworking.Instance.OnMessageReceived.RemoveListener(self.EVENT_OnCinematicRequestProcessed);
    CinematicState.__f_m_clientListener(self)=false;
   }
  }
  [Restores("Core.GFX.Cinematics.CinematicState","EVENT_OnCinematicRequestProcessed")]
  public static void Processed(CinematicState self,IConnection connection,NetworkMessage.MessageInfo message) {
   var state=CinematicState.__f_m_cinematicNetworkState(self);
   if((int)message.Type==63 && (int)state==1) self.SetState((CinematicState.ENetworkCinematicState)2);
   else if((int)message.Type==64 && (int)state==3) self.SetState((CinematicState.ENetworkCinematicState)4);
   else if((int)message.Type==65 && (int)state==7) { self.SetState(CinematicState.ENetworkCinematicState.None);GameManager.Instance.StateMachine.SetState<GameState_Run>(); }
  }
  [Restores("Core.Managers.Common.CinematicManager","OnGameStart")]
  public static void ManagerStart(CinematicManager self,bool isNewGame) {
   GGT.Recovery.Common.RestoredGameLoop.OnGameStart(self,isNewGame);
   self.CinematicState.OnGameStart(self);
  }
  [Restores("Core.Managers.Common.CinematicManager","OnGameExitInternal")]
  public static void ManagerExit(CinematicManager self) {
   self.ClearAllActiveControllers();self.m_queuedCinematics.Clear();self.CinematicState.OnGameExit();
  }
 }
}
