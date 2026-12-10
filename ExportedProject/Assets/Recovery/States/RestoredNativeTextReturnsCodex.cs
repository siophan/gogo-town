namespace GGT.Recovery.States
{
    public static class RestoredNativeTextReturnsCodex
    {
        [Restores("Core.Actors.ComponentManagerEvents/DebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.ComponentManagerEvents.DebugWindow self) => "Component Events";

        [Restores("Core.Actors.Debugging.AudioDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.AudioDebugWindow self) => "Audio";

        [Restores("Core.Actors.Debugging.CinematicDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.CinematicDebugWindow self) => "Cinematics";

        [Restores("Core.Actors.Debugging.EnviroDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.EnviroDebugWindow self) => "Environment";

        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.GraphicsDebugWindow self) => "Graphics";

        [Restores("Core.Actors.Debugging.MascotDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.MascotDebugWindow self) => "Mascot";

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.PhysicsDebugWindow self) => "Physics";

        [Restores("Core.Actors.Debugging.SpawnDebugWindow", "get_Name")]
        public static string GetName(global::Core.Actors.Debugging.SpawnDebugWindow self) => "Spawn";

        [Restores("Core.Actors.Types.PlayerActorType/Component", "GetEditorOffset")]
        public static string GetEditorOffset(ref global::Core.Actors.Types.PlayerActorType.Component self) => "";

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugWindow", "get_Name")]
        public static string GetName(global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow self) => "Agenda";

        [Restores("Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow", "get_Name")]
        public static string GetName(global::Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow self) => "Agenda Events";

        [Restores("Core.Common.UIDValidation.IUIDSource", "get_IDProperty")]
        public static string GetIDProperty(global::Core.Common.UIDValidation.IUIDSource self) => "m_id";

        [Restores("Core.GameData.Data.Debugging.GameDataDebugWindow", "get_Name")]
        public static string GetName(global::Core.GameData.Data.Debugging.GameDataDebugWindow self) => "Game Data";

        [Restores("Core.GameLogic.Logic.Elements.LogicElement_SpawnEmit", "get_ElementEditorTitle")]
        public static string GetElementEditorTitle(global::Core.GameLogic.Logic.Elements.LogicElement_SpawnEmit self) => "[PUSH] Spawn Emit";

        [Restores("Core.GameLogic.Queries.Elements.CanCollect", "get_Text")]
        public static string GetText(global::Core.GameLogic.Queries.Elements.CanCollect self) => "Can Collect";

        [Restores("Core.GameLogic.Queries.Elements.HasTag", "get_Text")]
        public static string GetText(global::Core.GameLogic.Queries.Elements.HasTag self) => "Has Tag";

        [Restores("Core.GameLogic.Queries.Elements.IsRecipeIngredient", "get_Text")]
        public static string GetText(global::Core.GameLogic.Queries.Elements.IsRecipeIngredient self) => "Is Recipe Ingredient";

        [Restores("Core.GameLogic.Queries.Elements.IsRecipeOutput", "get_Text")]
        public static string GetText(global::Core.GameLogic.Queries.Elements.IsRecipeOutput self) => "Is Recipe Output";

        [Restores("Core.GameLogic.Queries.LogicQueryGroup", "get_Text")]
        public static string GetText(global::Core.GameLogic.Queries.LogicQueryGroup self) => "Group";

        [Restores("Core.Guide.GuideDebugWindow", "get_Name")]
        public static string GetName(global::Core.Guide.GuideDebugWindow self) => "Guide";

        [Restores("Core.ImportExport.ImportExportDebugWindow", "get_Name")]
        public static string GetName(global::Core.ImportExport.ImportExportDebugWindow self) => "Import/Export";

        [Restores("Core.Map.MapDebugWindow", "get_Name")]
        public static string GetName(global::Core.Map.MapDebugWindow self) => "Map";

        [Restores("Core.Options.OptionsDebugWindow", "get_Name")]
        public static string GetName(global::Core.Options.OptionsDebugWindow self) => "Options";

        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind/DebugWindow", "get_Name")]
        public static string GetName(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow self) => "Input Bindings";

        [Restores("Core.Saving.LoadSaveDebugWindow", "get_Name")]
        public static string GetName(global::Core.Saving.LoadSaveDebugWindow self) => "Load / Save";

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_ClearHeldItems", "get_ElementEditorDescription")]
        public static string GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_ClearHeldItems self) => "Clear all held items, tools etc.";

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_ClearWanderTarget", "get_ElementEditorDescription")]
        public static string GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_ClearWanderTarget self) => "Clear wander target";

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_CompleteLeaderboardChallenge", "get_ElementEditorDescription")]
        public static string GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_CompleteLeaderboardChallenge self) => "Complete current leaderboard challenge";

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_EndTutorial", "get_ElementEditorDescription")]
        public static string GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_EndTutorial self) => "End tutorial and transition to front end";

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_SetWanderTarget", "get_ElementEditorDescription")]
        public static string GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_SetWanderTarget self) => "Set wander target";

        [Restores("Core.Story.StoryDebugWindow", "get_Name")]
        public static string GetName(global::Core.Story.StoryDebugWindow self) => "Story";

        [Restores("Core.TechTree.Package.PackageContents_Runtime", "GetDebugDescription")]
        public static string GetDebugDescription(global::Core.TechTree.Package.PackageContents_Runtime self) => "";

        [Restores("Core.TechTree.TechTreeDebugWindow", "get_Name")]
        public static string GetName(global::Core.TechTree.TechTreeDebugWindow self) => "Tech Tree";

        [Restores("Core.Todo.Elements.TodoElement_InviteNPCToTown", "get_ElementEditorDescription")]
        public static string GetElementEditorDescription(global::Core.Todo.Elements.TodoElement_InviteNPCToTown self) => "Invite NPC to town";

        [Restores("Core.Trader.TraderScheduleManager", "get_Name")]
        public static string GetName(global::Core.Trader.TraderScheduleManager self) => "Trader Schedule";

        [Restores("Core.UI.Debugging.UIDebugWindow", "get_Name")]
        public static string GetName(global::Core.UI.Debugging.UIDebugWindow self) => "UI";

        [Restores("Core.UI.GameMenu.NewsletterHelper", "get_URL")]
        public static string GetURL() => "https://assets.mailerlite.com/jsonp/305847/forms/105415971966027566/subscribe";

        [Restores("Core.Unlockables.UnlockablesDebugWindow", "get_Name")]
        public static string GetName(global::Core.Unlockables.UnlockablesDebugWindow self) => "Unlockables";

        [Restores("Core.Utils.CallbackDebug/CallbackDebugWindow", "get_Name")]
        public static string GetName(global::Core.Utils.CallbackDebug.CallbackDebugWindow self) => "Callbacks";

    }
}
