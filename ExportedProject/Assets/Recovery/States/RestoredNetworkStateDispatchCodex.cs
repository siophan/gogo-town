using Core.Networking;using UnityEngine;using UnityEngine.CrashReportHandler;
namespace GGT.Recovery.States {public static class RestoredNetworkStateDispatchCodex {
 [Restores("Core.Networking.NetworkState","SetNetworkState",IsStatic=true)]
 public static void Set(NetworkState.ENetworkState state){if(NetworkState.CurrentState==state)return;var previous=NetworkState.CurrentState;NetworkState.CurrentState=state;var callback=NetworkState.OnNetworkStateChanged;if(callback!=null)callback.Invoke(previous,NetworkState.CurrentState);CrashReportHandler.SetUserMetadata("network_state",NetworkState.CurrentState.ToString());}
 [Restores("Core.Networking.NetworkState","EndOnlineCoop",IsStatic=true)]
 public static void End(){var previous=NetworkState.CurrentState;NetworkState.SetNetworkState(NetworkState.ENetworkState.None);if(previous==NetworkState.ENetworkState.Client)NetworkState.CurrentState=NetworkState.ENetworkState.Client;}
 [Restores("Core.Networking.NetworkState","ResetOnlineClientState",IsStatic=true)]
 public static void Reset(){if(NetworkState.CurrentState==NetworkState.ENetworkState.Client)NetworkState.CurrentState=NetworkState.ENetworkState.None;}
 [Restores("Core.Networking.NetworkState","get_NetworkingVersion",IsStatic=true)]
 public static string Version()=>Application.version;
 [Restores("Core.Networking.NetworkState","get_SkuTag",IsStatic=true)]
 public static string Sku()=>"demo";
}}
