using Core.Networking;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredCinematicNetworkInitializationCodex {
 [Restores("Core.Networking.NetworkState",".cctor",IsStatic=true)]
 public static void Init(){NetworkState.OnNetworkStateChanged=new Callback<NetworkState.ENetworkState,NetworkState.ENetworkState>();}
}}
