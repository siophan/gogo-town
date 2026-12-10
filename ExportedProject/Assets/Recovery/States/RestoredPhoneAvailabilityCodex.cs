using System;
using Core.Actors.Modules.PlayerModules;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Phone;
using Core.Player;

namespace GGT.Recovery.States {
    public static class RestoredPhoneAvailabilityCodex {
        [Restores("Core.Player.PlayerManager", "get_HostPlayerWrapper")]
        public static PlayerWrapperBase Host(PlayerManager self) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                Core.Debugging.Log.Error("Do not use this value unless RuntimeManager is ready");
            return self.m_hostPlayerWrapper;
        }
        [Restores("Core.Phone.PhoneAppDef", "IsAvailableForPlayer")]
        public static bool Available(PhoneAppDef self, int a_playerId) {
            switch (self.m_availability) {
                case PhoneAppDef.EAvailability.HostOnly:
                    return SingletonManager<PlayerManager>.Instance.HostPlayerWrapper.ActorId == a_playerId;
                case PhoneAppDef.EAvailability.PrimaryOnly:
                    return SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.ActorId == a_playerId;
                case PhoneAppDef.EAvailability.LocalOnly:
                    return NetworkState.CurrentState != NetworkState.ENetworkState.Client;
                case PhoneAppDef.EAvailability.RemoteOnly:
                    return NetworkState.CurrentState == NetworkState.ENetworkState.Client;
                case PhoneAppDef.EAvailability.All: return true;
                default: throw new ArgumentOutOfRangeException();
            }
        }
        [Restores("Core.GameData.Data.GameData_Inventory_Apps", "IsInstalled")]
        public static bool Installed(GameData_Inventory_Apps self, int a_playerId, PhoneAppDef a_app) {
            return SeenDataModule.Component.IsSeen(a_playerId, a_app);
        }
        [Restores("Core.GameData.Data.GameData_Inventory_Apps", "IsReadyToInstall")]
        public static bool Ready(GameData_Inventory_Apps self, int a_playerId, PhoneAppDef a_app) {
            return a_app.IsAvailableForPlayer(a_playerId) && self.IsDiscovered(a_app) && !SeenDataModule.Component.IsSeen(a_playerId, a_app);
        }
    }
}
