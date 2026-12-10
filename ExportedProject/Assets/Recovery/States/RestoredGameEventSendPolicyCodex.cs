using Core.GameEvents;using Core.Networking;
namespace GGT.Recovery.States {public static class RestoredGameEventSendPolicyCodex {
 [Restores("Core.GameEvents.GameEventCollection/Data","get_SendToClients")]
 public static bool Send(GameEventCollection.Data self){if(GameEventCollection.Data.__f_m_eventType(self)==GameEventCollection.Data.EEventType.LocalOnly)return false;return NetworkState.CurrentState==NetworkState.ENetworkState.Host;}
}}
