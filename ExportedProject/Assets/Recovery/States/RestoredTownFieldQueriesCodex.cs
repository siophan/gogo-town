namespace GGT.Recovery.States
{
    public static class RestoredTownFieldQueriesCodex
    {
        [Restores("LightMod", "get_GridRef")]
        public static global::Core.Grids.GridManager.Grid GetGridRef(global::LightMod self) => self.@m_gridRef;

        [Restores("VisBlockMask", "get_BoundPlayerID")]
        public static global::Core.Input.Wrapper.ELocalPlayerId GetBoundPlayerID(global::VisBlockMask self) => self.@m_boundPlayerID;

        [Restores("TAACameraData", "GetCamera")]
        public static global::UnityEngine.Camera GetCamera(global::TAACameraData self) => self.@m_cameraCached;

        [Restores("TAACameraData", "IsAAEnabled")]
        public static global::System.Boolean IsAAEnabled(global::TAACameraData self) => self.@bAAEnabled;

        [Restores("ActorVisualDynamic", "get_DisplayPoles")]
        public static global::System.Boolean GetDisplayPoles(global::ActorVisualDynamic self) => self.@m_displayPoles;

        [Restores("ActorVisualDynamic/Pool", "get_RequiresHeightSampling")]
        public static global::System.Boolean GetRequiresHeightSampling(global::ActorVisualDynamic.Pool self) => global::ActorVisualDynamic.Pool.__f_m_requiresHeightSampling(self);

        [Restores("ActorVisualDynamic/Pool", "get_RestrictToBuildModeOnlyVis")]
        public static global::System.Boolean GetRestrictToBuildModeOnlyVis(global::ActorVisualDynamic.Pool self) => global::ActorVisualDynamic.Pool.__f_m_optionalBuildModeOnlyVis(self);

        [Restores("ActorVisualDynamic/Pool", "GetAllActive")]
        public static global::System.Collections.Generic.List<UnityEngine.GameObject> GetAllActive(global::ActorVisualDynamic.Pool self) => global::ActorVisualDynamic.Pool.__f_m_active(self);

        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove", "get_CustomisationData")]
        public static global::System.Collections.Generic.Dictionary<VisualSpiceBind.SpiceBindMapping,Core.Actors.Components.CustomisationComponent.Data> GetCustomisationData(global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove self) => global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove.__bf_Customisation(self);

        [Restores("Core.UI.WorldSpace.Modules.ActorVisualisationModule", "get_FakeVisuals")]
        public static global::Core.Visuals.FakeActorVisual GetFakeVisuals(global::Core.UI.WorldSpace.Modules.ActorVisualisationModule self) => self.@m_fakeVisuals;

        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Calendar", "get_AgendaDisplays")]
        public static global::System.Collections.Generic.Dictionary<System.Int32,Core.Calendar.Agenda.AgendaUtils.AgendaDisplay> GetAgendaDisplays(global::Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Calendar self) => self.@m_agendaDisplay;

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem", "Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.IWidgetHolder.get_Data")]
        public static global::Core.TownInfo.TownInfoRuntimeData.SectionData GetData(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem self) => self.@m_data;

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem", "Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.IWidgetHolder.get_WidgetContainer")]
        public static global::UnityEngine.RectTransform GetWidgetContainer(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem self) => self.@m_contentsContainer;

        [Restores("Core.Networking.ClientNetworking", "get_ConnectionState")]
        public static global::Core.Networking.ConnectionState GetConnectionState(global::Core.Networking.ClientNetworking self) => self.@m_connectionState;

        [Restores("Core.KeyItems.KeyItem", "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static global::System.Boolean GetShowInCollections(global::Core.KeyItems.KeyItem self) => self.@m_showInCollections;

        [Restores("Core.Visuals.ActorVisualCritter", "Core.NPC.FacialFeatures.IFacialAnimTrigger.get_FacialBindId")]
        public static global::System.Int32 GetFacialBindId(global::Core.Visuals.ActorVisualCritter self) => global::Core.Visuals.ActorVisualCritter.__bf_Core_NPC_FacialFeatures_IFacialAnimTrigger_FacialBindId(self);

        [Restores("Core.Visuals.FakeActorVisual", "get_CustomisationData")]
        public static global::System.Collections.Generic.Dictionary<VisualSpiceBind.SpiceBindMapping,Core.Actors.Components.CustomisationComponent.Data> GetCustomisationData(global::Core.Visuals.FakeActorVisual self) => self.@m_customisation;

        [Restores("Core.Visuals.FakeActorVisual", "get_VariationIndex")]
        public static global::System.Int32 GetVariationIndex(global::Core.Visuals.FakeActorVisual self) => self.@m_variationIndex;

        [Restores("Core.Visuals.Types.VisualItemSorting/StorageCachedInfo", "get_StartedJob")]
        public static global::System.Boolean GetStartedJob(global::Core.Visuals.Types.VisualItemSorting.StorageCachedInfo self) => global::Core.Visuals.Types.VisualItemSorting.StorageCachedInfo.__f_m_startedJob(self);

        [Restores("Core.Visuals.Types.Components.ActorVisualStoragePosition", "get_AttachPoint")]
        public static global::UnityEngine.Transform GetAttachPoint(global::Core.Visuals.Types.Components.ActorVisualStoragePosition self) => self.@m_attachPoint;

        [Restores("Core.Visuals.Types.Components.ActorVisualStoragePosition", "get_AnimatedAttachPoint")]
        public static global::System.Boolean GetAnimatedAttachPoint(global::Core.Visuals.Types.Components.ActorVisualStoragePosition self) => self.@m_animatedAttachPoint;

        [Restores("Core.Sim.SimManager", "get_Timings")]
        public static global::System.Collections.Generic.Dictionary<Core.Sim.Systems.SimSystem,System.Collections.Generic.List<System.Int64>> GetTimings(global::Core.Sim.SimManager self) => self.@m_timings;

    }
}
