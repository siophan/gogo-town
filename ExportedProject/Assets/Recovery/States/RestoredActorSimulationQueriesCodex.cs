namespace GGT.Recovery.States
{
    public static class RestoredActorSimulationQueriesCodex
    {
        [Restores("Core.SpawnZoning.SpatialCells", "get_TotalCells")]
        public static global::System.Int32 ReadTotalCells(ref global::Core.SpawnZoning.SpatialCells self) =>
            unchecked(self.TotalWidth * self.TotalHeight);

        [Restores("Core.Actors.Dockable.DockGrid", "get_GridWidth")]
        public static global::System.Int32 ReadGridWidth(global::Core.Actors.Dockable.DockGrid self) =>
            unchecked(global::Core.Actors.Dockable.DockGrid.__f_m_realWidth(self) * 2);

        [Restores("Core.Actors.Dockable.DockGrid", "get_GridHeight")]
        public static global::System.Int32 ReadGridHeight(global::Core.Actors.Dockable.DockGrid self) =>
            unchecked(global::Core.Actors.Dockable.DockGrid.__f_m_realHeight(self) * 2);

        [Restores("Core.Actors.Types.ConstructionActorType/Component", "IsRibbonVisible")]
        public static global::System.Boolean IsRibbonVisible(ref global::Core.Actors.Types.ConstructionActorType.Component self) =>
            (int)self.State == 7;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "get_IsDriverOrPassenger")]
        public static global::System.Boolean ReadIsDriverOrPassenger(ref global::Core.Actors.Modules.VehicleDriverModule.Component self) =>
            global::Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isDriving(ref self) || global::Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isPassenger(ref self);

        [Restores("Core.Actors.Modules.VehicleModule/Component", "get_HasDriver")]
        public static global::System.Boolean ReadHasDriver(ref global::Core.Actors.Modules.VehicleModule.Component self) =>
            self.DriverActorId != 0;

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_IsDead")]
        public static global::System.Boolean ReadIsDead(ref global::Core.Actors.Modules.GrowModule.Component self) =>
            (int)self.State == 6;

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_HasHarvestableItems")]
        public static global::System.Boolean ReadHasHarvestableItems(ref global::Core.Actors.Modules.GrowModule.Component self) =>
            unchecked(self.NumSpawned - self.NumHarvested) > 0;

        [Restores("Core.Actors.Modules.ForageModule/Component", "get_RemainingForageAttempts")]
        public static global::System.Int32 ReadRemainingForageAttempts(ref global::Core.Actors.Modules.ForageModule.Component self) =>
            System.Math.Max(0, unchecked(self.Total - self.Count));

        [Restores("Core.Actors.Modules.ForageModule/Component", "get_TotalForageTime")]
        public static global::System.Single ReadTotalForageTime(ref global::Core.Actors.Modules.ForageModule.Component self) =>
            unchecked(self.CollectTime * self.Count) + self.CurrentForageTime;

        [Restores("Core.Actors.Modules.ForageModule/Component", "get_CurrentForageProgress")]
        public static global::System.Single ReadCurrentForageProgress(ref global::Core.Actors.Modules.ForageModule.Component self) =>
            self.CurrentForageTime / self.CollectTime;

        [Restores("Core.Actors.Modules.ForageModule", "get_DestroyOnEmpty")]
        public static global::System.Boolean ReadDestroyOnEmpty(global::Core.Actors.Modules.ForageModule self) =>
            (int)global::Core.Actors.Modules.ForageModule.__f_m_onEmptyBehaviour(self) == 1;

        [Restores("Core.Actors.Modules.ToolModule/Component", "get_HasBattery")]
        public static global::System.Boolean ReadHasBattery(ref global::Core.Actors.Modules.ToolModule.Component self) =>
            self.BatteryProgress > 0f;

        [Restores("Core.Actors.Modules.ToolModule/Component", "get_IsBatteryFull")]
        public static global::System.Boolean ReadIsBatteryFull(ref global::Core.Actors.Modules.ToolModule.Component self) =>
            self.BatteryProgress >= 1f;

        [Restores("Core.Actors.Modules.ToolModule/Component", "get_CanDock")]
        public static global::System.Boolean ReadCanDock(ref global::Core.Actors.Modules.ToolModule.Component self) =>
            self.ToolStationId == 0;

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "HasActiveSimulationPoints")]
        public static global::System.Boolean HasActiveSimulationPoints(ref global::Core.Actors.Modules.PipeTechModule.Component self) =>
            global::Core.Actors.Modules.PipeTechModule.Component.__f_m_simPointCount(ref self) > 1;

        [Restores("Core.Sim.Systems.Agenda.AgendaSystem_Host", "get_RECENT_HISTORY_SIZE")]
        public static global::System.Int32 ReadRECENT_HISTORY_SIZE(global::Core.Sim.Systems.Agenda.AgendaSystem_Host self) =>
            unchecked(self.LookAheadTime * 3);

    }
}
