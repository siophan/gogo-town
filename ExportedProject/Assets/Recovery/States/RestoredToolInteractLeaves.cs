using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;

namespace GGT.Recovery.States {
    // Leaves outside the ToolInteractorModule area that its pick-up / dock / use flow depends on:
    // ToolModule.Component and ToolStationModule.Component state changes (they belong to no area of this pass).
    // Translated from objdump of GameAssembly.dll (addresses per method).
    public static class RestoredToolInteractLeaves {
        const string TC = "Core.Actors.Modules.ToolModule/Component";
        const string SC = "Core.Actors.Modules.ToolStationModule/Component";

        // ---------------- ToolModule.Component ----------------

        [Restores(TC, "BeginInteract")]
        public static bool Tool_BeginInteract(ref ToolModule.Component self) {
            if (self.BatteryProgress > 0f) {
                self.State = ToolModule.ToolState.INTERACTING;
                return true;
            }
            return false;
        }

        [Restores(TC, "EndInteract")]
        public static void Tool_EndInteract(ref ToolModule.Component self) => self.State = ToolModule.ToolState.HELD;

        // 0x180e22b90. Marks the tool as held and frees the station it was docked at (remembered as the last
        // station). The caller commits the tool component.
        [Restores(TC, "PickUp")]
        public static void Tool_PickUp(ref ToolModule.Component self, int a_interactorId) {
            bool wasDocked = self.ToolStationId != 0;
            self.State = ToolModule.ToolState.HELD;
            self.InteractorId = a_interactorId;
            if (!wasDocked) return;
            ToolStationModule.Component station = ToolStationModule.Components.Get(self.ToolStationId);
            station.ToolId = 0; // ToolStationModule.Component.PickUp inlined
            ToolStationModule.Components.Commit(station, true);
            self.LastToolStationId = self.ToolStationId;
            self.ToolStationId = 0;
        }

        [Restores(TC, "SetDockedState")]
        public static void Tool_SetDockedState(ref ToolModule.Component self, int a_toolStationId) {
            self.State = ToolModule.ToolState.DOCKED;
            self.ToolStationId = a_toolStationId;
            self.LastToolStationId = a_toolStationId;
            self.InteractorId = 0;
        }

        // 0x180e22ce0. Snaps the tool onto its station: fixed local offset, station's world rotation.
        [Restores(TC, "SetDockedVisual")]
        public static void Tool_SetDockedVisual(ref ToolModule.Component self) {
            PositionModule.Component.SetLocalPosition(self.ActorId, ToolModule.DockCellOffset, false);
            RotationModule.Component stationRotation = RotationModule.Component.Components.Get(self.ToolStationId);
            RotationModule.Component.SetRotation(self.ActorId, stationRotation.WorldRotation);
        }

        // ---------------- ToolStationModule.Component ----------------

        [Restores(SC, "PickUp")]
        public static void Station_PickUp(ref ToolStationModule.Component self, int a_toolId) => self.ToolId = 0;

        [Restores(SC, "Dock")]
        public static void Station_Dock(ref ToolStationModule.Component self, int a_toolId) {
            if (a_toolId <= 0) return;
            self.ToolId = a_toolId;
            if (ToolStationModule.__f_m_lockTool(self.Source)) self.LockedToolId = a_toolId;
        }

        // 0x180e24640. Parents the tool to the station, records it on the station (Dock inlined), puts the tool
        // in the docked state (SetDockedState inlined) and returns the tool's module. If another tool still
        // remembers this station as its last one, that tool inherits the docked tool's previous last station.
        [Restores(SC, "DockTool")]
        public static ToolModule Station_DockTool(int a_stationId, int a_toolActorId) {
            Actor.AddChild(a_stationId, a_toolActorId, true, false, false);
            ToolStationModule.Component station = ToolStationModule.Component.Components.Get(a_stationId);
            if (a_toolActorId > 0) {
                station.ToolId = a_toolActorId;
                if (ToolStationModule.__f_m_lockTool(station.Source)) station.LockedToolId = a_toolActorId;
            }
            ToolStationModule.Component.Components.Commit(station, true);

            ToolModule.Component tool = ToolModule.Component.Components.Get(a_toolActorId);
            ToolModule result = tool.Source;
            int previousLastStation = tool.LastToolStationId;
            tool.State = ToolModule.ToolState.DOCKED;
            tool.ToolStationId = a_stationId;
            tool.LastToolStationId = a_stationId;
            tool.InteractorId = 0;

            using (ThreadSafeListPool<int>.Get(out List<int> tools)) {
                ToolModule.Component.Components.GetActors(tools);
                foreach (int otherId in tools) {
                    ToolModule.Component other = default;
                    if (!ToolModule.Component.Components.TryGet(otherId, out other)) continue;
                    if (other.ActorId == a_toolActorId) continue;
                    if (other.LastToolStationId != a_stationId) continue;
                    other.LastToolStationId = previousLastStation;
                    other.Commit(true);
                    break;
                }
                PipeTechModule.Component pipeTech = default;
                if (!PipeTechModule.Components.TryGet(a_toolActorId, out pipeTech)) tool.SetDockedVisual();
                ToolModule.Components.Commit(tool, true);
            }
            return result;
        }
    }
}
