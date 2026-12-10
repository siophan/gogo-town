namespace GGT.Recovery.States
{
    public static class RestoredCollectionConstructorsCodex
    {
        [Restores("Core.Zones.ZoneCellChanges", ".ctor")]
        public static void Construct(global::Core.Zones.ZoneCellChanges self) =>
            self.@Changes = new global::System.Collections.Generic.Dictionary<System.Int32,System.Collections.Generic.List<Core.Zones.ZoneCellChanges.Change>>();

        [Restores("Core.UI.Menus.WhatsNew.WhatsNewSO/SeenState", ".ctor")]
        public static void Construct(global::Core.UI.Menus.WhatsNew.WhatsNewSO.SeenState self) =>
            self.@Seen = new global::System.Collections.Generic.List<System.String>();

        [Restores("Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile/TileStateContainer", ".ctor")]
        public static void Construct(global::Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile.TileStateContainer self) =>
            self.@m_states = new global::System.Collections.Generic.List<Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile.TileState>();

        [Restores("Core.TownInfo.DataViewer/RuntimeData", ".ctor")]
        public static void Construct(global::Core.TownInfo.DataViewer.RuntimeData self) =>
            self.@Data = new global::System.Collections.Generic.Dictionary<System.Int32,System.Collections.Generic.Dictionary<Core.TownInfo.TownInfoRuntimeData.ESection,Core.TownInfo.DataViewer.RuntimeData.SectionPreferences>>();

        [Restores("Core.TownInfo.DataViewer/RuntimeData/SectionPreferences", ".ctor")]
        public static void Construct(global::Core.TownInfo.DataViewer.RuntimeData.SectionPreferences self) =>
            self.@ActiveFilterIndexes = new global::System.Collections.Generic.List<System.Int32>();

        [Restores("Core.TechTree.TechTreeSO/Tier", ".ctor")]
        public static void Construct(global::Core.TechTree.TechTreeSO.Tier self) =>
            self.@Packages = new global::System.Collections.Generic.List<Core.TechTree.TechTreeSO.Package>();

        [Restores("Core.RuntimeData.BlockedManageRuntimeData", ".ctor")]
        public static void Construct(global::Core.RuntimeData.BlockedManageRuntimeData self) =>
            global::Core.RuntimeData.BlockedManageRuntimeData.__f_m_blockedManage(self) = new global::System.Collections.Generic.Dictionary<System.Int32,System.Collections.Generic.HashSet<System.Type>>();

        [Restores("Core.Options.OptionParamGroup", ".ctor")]
        public static void Construct(global::Core.Options.OptionParamGroup self) =>
            global::Core.Options.OptionParamGroup.__f_m_subSections(self) = new global::System.Collections.Generic.List<Core.Options.OptionParamGroup.SubSection>();

        [Restores("Core.Grids.Roads.RoadNetwork/RoadIntersection", ".ctor")]
        public static void Construct(global::Core.Grids.Roads.RoadNetwork.RoadIntersection self) =>
            self.@ActorsInside = new global::System.Collections.Generic.List<System.Int32>();

        [Restores("Core.Commands.CommandHistory", ".ctor")]
        public static void Construct(global::Core.Commands.CommandHistory self) =>
            global::Core.Commands.CommandHistory.__f_m_history(self) = new global::System.Collections.Generic.Dictionary<NetworkMessage.MessageType,System.Int32>();

        [Restores("Core.Actors.ActorDistanceSort", ".ctor")]
        public static void Construct(global::Core.Actors.ActorDistanceSort self) =>
            global::Core.Actors.ActorDistanceSort.__f_m_quickDistances(self) = new global::System.Collections.Generic.Dictionary<System.Int32,System.Single>();

        [Restores("Core.Actors.DestroyedActorPool/Entry", ".ctor")]
        public static void Construct(global::Core.Actors.DestroyedActorPool.Entry self) =>
            self.@Values = new global::System.Collections.Generic.HashSet<System.Int32>();

        [Restores("Core.Actors.Modules.Interaction.EasySourceSort", ".ctor")]
        public static void Construct(global::Core.Actors.Modules.Interaction.EasySourceSort self) =>
            global::Core.Actors.Modules.Interaction.EasySourceSort.__f_m_quickDistances(self) = new global::System.Collections.Generic.Dictionary<System.Int32,System.Single>();

        [Restores("Core.Actors.Actions.Scheduling.GarbirdScheduleManager/Instance/History", ".ctor")]
        public static void Construct(global::Core.Actors.Actions.Scheduling.GarbirdScheduleManager.Instance.History self) =>
            self.@ActionHistory = new global::System.Collections.Generic.List<System.ValueTuple<System.Int32,Core.Actors.Actions.Scheduling.GarbirdScheduleManager.Instance.EAction>>();

    }
}
