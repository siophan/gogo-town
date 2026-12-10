using Core.Networking;
using Core.Saving;

namespace GGT.Recovery.States
{
    public static class RestoredRunOutDirectDependenciesCodex
    {
        [Restores("Core.Networking.ClientNetworking", "Disconnect")]
        public static void Disconnect(ClientNetworking self)
        {
            self.m_connectionState = ConnectionState.DISCONNECT_WAIT_FOR_ACK;
            self.m_disconnectTimeout = 2f;
            self.m_messages.Clear();
            var messages = self.m_messages;
            var bytes = self.m_disconnectMsg.Serialize();
            messages.AddMessage((NetworkMessage.MessageType)3, bytes, -1);
        }

        [Restores("Core.Networking.ServerManager", "DisconnectAllPlayers")]
        public static void DisconnectAll(ServerManager self)
        {
            for (int index = self.m_connections.Count - 1; index >= 0; index--)
            {
                if (self.m_connections[index] != null && self.m_connections[index].Connection != null)
                {
                    self.RemovePlayers(self.m_connections[index], true, 0);
                    return;
                }
            }
        }

        [Restores("Core.Saving.LoadSaveManager", "RemoveActiveProfileIfPending")]
        public static void RemovePendingProfile(LoadSaveManager self)
        {
            if (self.ActiveTownProfile == null || !self.ActiveTownProfile.IsPendingProfile)
                return;
            self.m_townProfiles.Remove(self.ActiveTownProfile);
            self.ActiveTownProfile = null;
            if (self.m_townProfiles.Count > 0)
                self.SetActiveTownProfile(self.m_townProfiles[0], null, null);
        }
    }
}
