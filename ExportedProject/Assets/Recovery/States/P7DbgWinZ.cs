using System;

namespace GGT.Recovery.States
{
    // par7 dbgwin: methods whose native body is a bare return.
    public static class P7DbgWinZ
    {
        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugWindow", "Init")]
        public static void AgendaDebugWindow_Init(global::Core.Calendar.Agenda.Debugging.AgendaDebugWindow self) { }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow", "Init")]
        public static void AgendaEventsDebugWindow_Init(global::Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow self) { }

        [Restores("Core.Actors.Debugging.CinematicDebugWindow", "Init")]
        public static void CinematicDebugWindow_Init(global::Core.Actors.Debugging.CinematicDebugWindow self) { }

        [Restores("Core.Actors.Debugging.EnviroDebugWindow", "Init")]
        public static void EnviroDebugWindow_Init(global::Core.Actors.Debugging.EnviroDebugWindow self) { }

        [Restores("Core.GameData.Data.Debugging.GameDataDebugWindow", "Init")]
        public static void GameDataDebugWindow_Init(global::Core.GameData.Data.Debugging.GameDataDebugWindow self) { }

        [Restores("Core.Guide.GuideDebugWindow", "Init")]
        public static void GuideDebugWindow_Init(global::Core.Guide.GuideDebugWindow self) { }

        [Restores("Core.ImportExport.ImportExportDebugWindow", "Init")]
        public static void ImportExportDebugWindow_Init(global::Core.ImportExport.ImportExportDebugWindow self) { }

        [Restores("Core.Actors.Debugging.MascotDebugWindow", "Init")]
        public static void MascotDebugWindow_Init(global::Core.Actors.Debugging.MascotDebugWindow self) { }

        [Restores("Core.Story.StoryDebugWindow", "Init")]
        public static void StoryDebugWindow_Init(global::Core.Story.StoryDebugWindow self) { }

        [Restores("Core.TechTree.TechTreeDebugWindow", "Init")]
        public static void TechTreeDebugWindow_Init(global::Core.TechTree.TechTreeDebugWindow self) { }

        [Restores("Core.UI.Debugging.UIDebugWindow", "Init")]
        public static void UIDebugWindow_Init(global::Core.UI.Debugging.UIDebugWindow self) { }

        [Restores("Core.Unlockables.UnlockablesDebugWindow", "Init")]
        public static void UnlockablesDebugWindow_Init(global::Core.Unlockables.UnlockablesDebugWindow self) { }

        [Restores("Core.Utils.CallbackDebug/CallbackDebugWindow", "Init")]
        public static void CallbackDebug_CallbackDebugWindow_Init(global::Core.Utils.CallbackDebug.CallbackDebugWindow self) { }

        [Restores("Core.Utils.CallbackDebug", "DebugLog")]
        public static void CallbackDebug_DebugLog() { }
    }
}
