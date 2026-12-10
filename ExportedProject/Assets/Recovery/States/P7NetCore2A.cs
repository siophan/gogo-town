using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // par7 area "netcore2": NetworkComponents LOD helpers (multiplayer server only). Read from objdis.
    public static class P7NetCore2A {
        const string NC = "Core.Networking.NetworkComponents";

        // inlined LevelPosition.get_WorldPosition: rotation 0 -> raw, else rotated
        static Vector3 World(ref LevelPosition a_pos) =>
            LevelPosition.__f_m_localOffsetRotation(ref a_pos) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref a_pos)
                : LevelPosition.__bf_RotatedWorldPosition(ref a_pos);

        // 0x184808594 = float.MaxValue
        [Restores(NC, "GetDistanceSq")]
        public static float GetDistanceSq(List<PositionModule.Component> a_playerPositions, ServerManager.ConnectionInfo a_connectionInfo, LevelPosition a_pos) {
            Vector3 world = World(ref a_pos);
            int level = LevelPosition.__f_m_level(ref a_pos).LevelIndex;
            float minDistSq = float.MaxValue;
            foreach (PositionModule.Component player in a_playerPositions) {
                PositionModule.Component p = player;
                LevelPosition playerPos = PositionModule.Component.__f_m_levelPosition(ref p);
                if (LevelPosition.__f_m_level(ref playerPos).LevelIndex != level) continue;
                Vector3 playerWorld = World(ref playerPos);
                float dx = playerWorld.x - world.x;
                float dz = playerWorld.z - world.z;
                float distSq = dx * dx + dz * dz;
                if (minDistSq > distSq) minDistSq = distSq;
                if (a_connectionInfo.PlayerCameraPositions.TryGetValue(p.ActorId, out Vector2 camera)) {
                    float cx = camera.x - world.x;
                    float cz = camera.y - world.z;
                    float camDistSq = cx * cx + cz * cz;
                    if (minDistSq > camDistSq) minDistSq = camDistSq;
                }
            }
            return minDistSq;
        }

        [Restores(NC, "GetNetworkLODState")]
        public static NetworkComponents.NetworkLODState GetNetworkLODState(NetworkComponents self, int a_actorId, List<PositionModule.Component> a_playerPositions,
            ServerManager.ConnectionInfo a_connectionInfo, NetworkComponents.NetworkLODState a_ackedLodState, LevelPosition a_ackedPos) {
            if (a_connectionInfo.SendEverything) return NetworkComponents.NetworkLODState.LOD_0;
            if (a_actorId >= 1 && a_actorId <= 4) return NetworkComponents.NetworkLODState.LOD_0;
            if (Core.UserIcons.UserIconModule.Component.Components.Has(a_actorId)) return NetworkComponents.NetworkLODState.LOD_0;
            if (Core.Trader.TraderAreaModule.Component.Components.Has(a_actorId)) return NetworkComponents.NetworkLODState.LOD_0;
            if (Core.Trader.TraderStallModule.Component.Components.Has(a_actorId)) return NetworkComponents.NetworkLODState.LOD_0;
            if (Core.Trader.TraderModule.Component.Components.Has(a_actorId)) return NetworkComponents.NetworkLODState.LOD_0;
            if (Core.Stock.StockDisplayModule.Component.Components.Has(a_actorId)) return NetworkComponents.NetworkLODState.LOD_0;
            PositionModule.Component pos = PositionModule.Component.Components.Get(a_actorId);
            float distSq = NetworkComponents.GetDistanceSq(a_playerPositions, a_connectionInfo, PositionModule.Component.__f_m_levelPosition(ref pos));
            if (a_ackedLodState != NetworkComponents.NetworkLODState.NONE)
                distSq = Mathf.Min(NetworkComponents.GetDistanceSq(a_playerPositions, a_connectionInfo, a_ackedPos), distSq);
            float[] distances = NetworkComponents.__f_s_LOD_Distances();
            if (!(distances[0] < distSq)) return NetworkComponents.NetworkLODState.LOD_0;
            if (!(distances[1] < distSq)) return NetworkComponents.NetworkLODState.LOD_1;
            return distances[2] < distSq ? NetworkComponents.NetworkLODState.LOD_3 : NetworkComponents.NetworkLODState.LOD_2;
        }
            // 0x184808520 = 625f (25 squared). Same position / camera test as NetworkComponents.GetDistanceSq.
        [Restores("NetworkMessage", "IsInRange")]
        public static bool IsInRange(NetworkMessage self, int a_targetId, Dictionary<int, Vector2> a_playerCameraPositions, List<PositionModule.Component> a_playerPositions) {
            if (!PositionModule.Component.Components.TryGet(a_targetId, out PositionModule.Component target)) return false;
            LevelPosition targetPos = PositionModule.Component.__f_m_levelPosition(ref target);
            Vector3 world = World(ref targetPos);
            int level = LevelPosition.__f_m_level(ref targetPos).LevelIndex;
            foreach (PositionModule.Component player in a_playerPositions) {
                PositionModule.Component p = player;
                LevelPosition playerPos = PositionModule.Component.__f_m_levelPosition(ref p);
                if (LevelPosition.__f_m_level(ref playerPos).LevelIndex != level) continue;
                Vector3 playerWorld = World(ref playerPos);
                float dx = playerWorld.x - world.x;
                float dz = playerWorld.z - world.z;
                if (625f >= dx * dx + dz * dz) return true;
                if (a_playerCameraPositions.TryGetValue(p.ActorId, out Vector2 camera)) {
                    float cx = camera.x - world.x;
                    float cz = camera.y - world.z;
                    if (625f >= cx * cx + cz * cz) return true;
                }
            }
            return false;
        }
    }
}
