using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Debugging;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Debugging;
using Core.Debugging;
using Core.GameLogic;
using Core.GameLogic.Debugging;
using Core.Actors.Schedules;
using Core.Utils;
using Core.Sim;
using Core.Managers;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin: constructors, static constructors, DebugHistory and the small debug-window methods.
    public static class P7DbgWinA
    {
        // ================================================================ constructors

        [Restores("Core.Visuals.Types.Debugging.ActorVisual_Debug", ".ctor")]
        public static void ActorVisual_Debug_Ctor(global::Core.Visuals.Types.Debugging.ActorVisual_Debug self)
        {
            self.m_numPerRow = 10;
        }

        [Restores("Core.Visuals.Types.Debugging.ActorVisual_StatusDebugController", ".ctor")]
        public static void ActorVisual_StatusDebugController_Ctor(global::Core.Visuals.Types.Debugging.ActorVisual_StatusDebugController self)
        {
            self.DebugPadding = 5f;
            self.m_debuggers = new List<global::Core.Visuals.Types.Debugging.ActorVisual_StatusDebug>();
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw/AgendaColumn", ".ctor")]
        public static void AgendaColumn_Ctor(AgendaDebugDraw.AgendaColumn self, AgendaItem a_item)
        {
            self.Items = new List<AgendaItem>();
            self.Items.Add(a_item);
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw/AgendaDrawPrefs", ".ctor")]
        public static void AgendaDrawPrefs_Ctor(AgendaDebugDraw.AgendaDrawPrefs self, string a_key)
        {
            // approx: the PlayerPref constructors are inlined natively (only the default value is stored); called here
            self.NumPerRow = new PlayerPrefInt(a_key + ".NumPerRow", "Num Per Row", 2);
            self.MonthsToDisplay = new PlayerPrefInt(a_key + ".MonthsToDisplay", "Months To Display", 2);
            self.SpecificStartTime = new PlayerPrefBool(a_key + ".SpecificStartTime", "Specific Time", false);
            self.SpecificMonth = new PlayerPrefInt(a_key + ".SpecificMonth", "Month", 1);
            self.SpecificYear = new PlayerPrefInt(a_key + ".SpecificYear", "Year", 1);
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", ".cctor")]
        public static void AgendaDebugDraw_Cctor()
        {
            AgendaDebugDraw.__f_BG_COLOR() = new Color(0f, 0f, 0f, 0.25f);
            AgendaDebugDraw.__f_DAY_COLOR() = new Color(0.25f, 0.25f, 0.25f, 1f);
            AgendaDebugDraw.__f_SEL_COLOR() = new Color(1f, 0.57f, 0.37f, 1f);
            GUIStyle style = new GUIStyle("label");
            style.alignment = TextAnchor.LowerRight;
            style.fontSize = 10;
            AgendaDebugDraw.__f_DAY_LABEL() = style;
            AgendaDebugDraw.__f_MONTH_HEADER_SIZE() = 25f;
            AgendaDebugDraw.__f_MONTH_INDENT() = 4f;
            AgendaDebugDraw.__f_DAY_INDENT() = 2f;
            AgendaDebugDraw.DefaultPrefs = new AgendaDebugDraw.AgendaDrawPrefs("AgendaDebugDraw.Editor.");
            AgendaDebugDraw.__f_s_agendaColumns() = new List<AgendaDebugDraw.AgendaColumn>();
            AgendaDebugDraw.__f_s_agendaItemScratch() = new List<AgendaItem>();
            AgendaDebugDraw.__f_s_categoryRuleScratch() = new List<AgendaSO.CategoryRule>();
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaEventsDebugWindow", ".ctor")]
        public static void AgendaEventsDebugWindow_Ctor(AgendaEventsDebugWindow self)
        {
            AgendaEventsDebugWindow.__f_m_columnWidth(self) = 200f;
        }

        [Restores("Core.Actors.Debugging.AudioDebugWindow", ".ctor")]
        public static void AudioDebugWindow_Ctor(AudioDebugWindow self)
        {
            AudioDebugWindow.__f_ambRowToColumn(self) = new List<string[]>();
            AudioDebugWindow.__f_inspectAudioRowToColumn(self) = new List<string[]>();
        }

        [Restores("Core.Actors.Debugging.AudioDebugWindow", ".cctor")]
        public static void AudioDebugWindow_Cctor()
        {
            AudioDebugWindow.__f_ambColumnNum() = 5;
            AudioDebugWindow.__f_string_isPlaying() = "<color=green>Playing</color>";
            AudioDebugWindow.__f_string_notPlaying() = "<color=red>Inactive</color>";
            AudioDebugWindow.__f_string_paused() = "<color=orange>Paused</color>";
        }

        [Restores("Core.Utils.CallbackDebug/CallbackDebugWindow", ".ctor")]
        public static void CallbackDebugWindow_Ctor(CallbackDebug.CallbackDebugWindow self)
        {
            CallbackDebug.CallbackDebugWindow.__f_m_builder(self) = new System.Text.StringBuilder();
        }

        [Restores("Core.GameData.Data.Debugging.GameDataDebugWindow", ".ctor")]
        public static void GameDataDebugWindow_Ctor(global::Core.GameData.Data.Debugging.GameDataDebugWindow self)
        {
            global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_selectedIndex(self) = -1;
        }

        [Restores("Core.Map.MapDebugWindow", ".ctor")]
        public static void MapDebugWindow_Ctor(global::Core.Map.MapDebugWindow self)
        {
            // approx: PlayerPrefFloat constructor is inlined natively (only the default value is stored); called here
            global::Core.Map.MapDebugWindow.__f_m_scale(self) = new PlayerPrefFloat("MapDebugWindow.m_scale", "Scale", 1f);
        }

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", ".cctor")]
        public static void PhysicsDebugWindow_Cctor()
        {
            PhysicsDebugWindow.__f_s_headers() = new string[3] { "ActorID", "Steps", "Delta" };
            PhysicsDebugWindow.__f_m_moveDataDict() = new SortedDictionary<int, PhysicsDebugWindow.MovePhysData>();
        }

        [Restores("Core.Actors.Debugging.SpawnDebugWindow", ".ctor")]
        public static void SpawnDebugWindow_Ctor(SpawnDebugWindow self)
        {
            SpawnDebugWindow.__f_m_actorTypes(self) = new Dictionary<Type, HashSet<ActorType>>();
            SpawnDebugWindow.__f_m_selectedTypes(self) = new List<Type>();
            SpawnDebugWindow.__f_m_panelWidth(self) = 200f;
            SpawnDebugWindow.__f_m_contentWidth(self) = 400f;
            SpawnDebugWindow.__f_m_padding(self) = 5f;
        }

        [Restores("Core.Unlockables.UnlockablesDebugWindow", ".ctor")]
        public static void UnlockablesDebugWindow_Ctor(global::Core.Unlockables.UnlockablesDebugWindow self)
        {
            // approx: the PlayerPref constructors are inlined natively (only the default value is stored); called here
            global::Core.Unlockables.UnlockablesDebugWindow.__f_m_scale(self) = new PlayerPrefFloat("UnlockablesDebugWindow.m_scale", "", 1f);
            global::Core.Unlockables.UnlockablesDebugWindow.__f_m_offset(self) = new PlayerPrefVector2("UnlockablesDebugWindow.m_offset", "", Vector2.zero);
            global::Core.Unlockables.UnlockablesDebugWindow.__f_m_ignoreEGOCost(self) = new PlayerPrefBool("UnlockablesDebugWindow.m_ignoreEGOCost", "", false);
            global::Core.Unlockables.UnlockablesDebugWindow.__f_m_ignoreRequirements(self) = new PlayerPrefBool("UnlockablesDebugWindow.m_ignoreRequirements", "", false);
        }

        // ================================================================ DebugHistory (logic history)

        [Restores("Core.GameLogic.Debugging.DebugHistory", ".cctor")]
        public static void DebugHistory_Cctor()
        {
            DebugHistory.Groups = new Dictionary<int, DebugLogicHistoryGroup>();
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "TryCreateHistory")]
        public static DebugLogicHistory DebugHistory_TryCreateHistory(LogicComponent a_logicComponent)
        {
            int agent = a_logicComponent.AgentActor;
            DebugLogicHistoryGroup group;
            if (!DebugHistory.Groups.TryGetValue(agent, out group))
            {
                // approx: inlined DebugLogicHistoryGroup..ctor (restored below)
                DebugHistory.Groups[agent] = new DebugLogicHistoryGroup(agent);
            }
            else
            {
                DebugLogicHistory existing;
                if (group.Data.TryGetValue(a_logicComponent.VariableGroup, out existing))
                    return existing;
            }
            // approx: inlined DebugLogicHistory..ctor (restored below)
            DebugLogicHistory history = new DebugLogicHistory(a_logicComponent);
            DebugHistory.Groups[agent].Data.Add(a_logicComponent.VariableGroup, history);
            return history;
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "LogSetupFailure")]
        public static void DebugHistory_LogSetupFailure(LogicComponent a_logicComponent, int a_index)
        {
            DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
            if (history != null)
                history.Elements[a_index] = DebugLogicHistory.EState.FailSetup;
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "LogSetupSuccess")]
        public static void DebugHistory_LogSetupSuccess(LogicComponent a_logicComponent)
        {
            DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
            if (history != null)
            {
                for (int i = 0; i < history.Elements.Count; i++)
                    history.Elements[i] = DebugLogicHistory.EState.PassSetup;
            }
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "LogFailure")]
        public static void DebugHistory_LogFailure(LogicComponent a_logicComponent, int a_index)
        {
            DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
            if (history != null)
                history.Elements[a_index] = DebugLogicHistory.EState.FailCanExecute;
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "LogSuccess")]
        public static void DebugHistory_LogSuccess(LogicComponent a_logicComponent)
        {
            DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
            if (history != null)
            {
                for (int i = 0; i < history.Elements.Count; i++)
                    history.Elements[i] = DebugLogicHistory.EState.PassCanExecute;
            }
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "LogNew")]
        public static void DebugHistory_LogNew(LogicComponent a_logicComponent, int a_time)
        {
            DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
            if (history != null)
            {
                // inlined DebugLogicHistory.Reset
                DebugLogicHistory.__bf_IsRunning(history) = false;
                DebugLogicHistory.__bf_ResetTime(history) = a_time;
                for (int i = 0; i < history.Elements.Count; i++)
                    history.Elements[i] = DebugLogicHistory.EState.NotEvaluated;
            }
        }

        [Restores("Core.GameLogic.Debugging.DebugHistory", "SetIsRunning")]
        public static void DebugHistory_SetIsRunning(LogicComponent a_logicComponent)
        {
            DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
            if (history != null)
                DebugLogicHistory.__bf_IsRunning(history) = true;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", ".ctor")]
        public static void DebugLogicHistory_Ctor(DebugLogicHistory self, LogicComponent a_component)
        {
            self.Elements = new List<DebugLogicHistory.EState>();
            self.SourceLogicGroup = a_component.VariableGroup.Group;
            DebugLogicHistory.__bf_SourceId(self) = a_component.SourceActor;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", "get_Name")]
        public static string DebugLogicHistory_get_Name(DebugLogicHistory self)
        {
            return string.Format("{0} [{1}]", self.SourceLogicGroup.name, DebugLogicHistory.__bf_ResetTime(self));
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", "Reset")]
        public static void DebugLogicHistory_Reset(DebugLogicHistory self, int a_currentTime)
        {
            DebugLogicHistory.__bf_IsRunning(self) = false;
            DebugLogicHistory.__bf_ResetTime(self) = a_currentTime;
            for (int i = 0; i < self.Elements.Count; i++)
                self.Elements[i] = DebugLogicHistory.EState.NotEvaluated;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", "LogSetupSuccess")]
        public static void DebugLogicHistory_LogSetupSuccess(DebugLogicHistory self)
        {
            for (int i = 0; i < self.Elements.Count; i++)
                self.Elements[i] = DebugLogicHistory.EState.PassSetup;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", "LogSuccess")]
        public static void DebugLogicHistory_LogSuccess(DebugLogicHistory self)
        {
            for (int i = 0; i < self.Elements.Count; i++)
                self.Elements[i] = DebugLogicHistory.EState.PassCanExecute;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", "LogSetupFailure")]
        public static void DebugLogicHistory_LogSetupFailure(DebugLogicHistory self, int a_index)
        {
            self.Elements[a_index] = DebugLogicHistory.EState.FailSetup;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistory", "LogFailure")]
        public static void DebugLogicHistory_LogFailure(DebugLogicHistory self, int a_elementIndex)
        {
            self.Elements[a_elementIndex] = DebugLogicHistory.EState.FailCanExecute;
        }

        [Restores("Core.GameLogic.Debugging.DebugLogicHistoryGroup", ".ctor")]
        public static void DebugLogicHistoryGroup_Ctor(DebugLogicHistoryGroup self, int a_agentId)
        {
            self.Data = new Dictionary<LogicGroup.VariableGroup, DebugLogicHistory>();
            DebugLogicHistoryGroup.__bf_AgentId(self) = a_agentId;
        }

        [Restores("Core.GameLogic.Debugging.DebugScheduleHistory", ".ctor")]
        public static void DebugScheduleHistory_Ctor(DebugScheduleHistory self, ScheduleGoal a_goal)
        {
            DebugScheduleHistory.__bf_Goal(self) = a_goal;
        }

        // ================================================================ small window methods

        [Restores("Core.Actors.Debugging.AudioDebugWindow", "PausesGame")]
        public static bool AudioDebugWindow_PausesGame(AudioDebugWindow self) { return false; }

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", "PausesGame")]
        public static bool PhysicsDebugWindow_PausesGame(PhysicsDebugWindow self) { return false; }

        [Restores("Core.Map.MapDebugWindow", "Init")]
        public static void MapDebugWindow_Init(global::Core.Map.MapDebugWindow self)
        {
            global::Core.Map.MapDebugWindow.__f_m_playerIndex(self) = 0;
        }

        [Restores("Core.Map.MapDebugWindow", "CheckSelection")]
        public static void MapDebugWindow_CheckSelection(global::Core.Map.MapDebugWindow self)
        {
            if (global::Core.Map.MapDebugWindow.__f_m_playerIndex(self) < 0)
            {
                global::Core.Map.MapDebugWindow.__f_m_playerIndex(self) = global::Core.Managers.SingletonManager<global::Core.Player.PlayerManager>.Instance.ActiveLocalActors.Count - 1;
                return;
            }
            if (global::Core.Map.MapDebugWindow.__f_m_playerIndex(self) >= global::Core.Managers.SingletonManager<global::Core.Player.PlayerManager>.Instance.ActiveLocalActors.Count)
                global::Core.Map.MapDebugWindow.__f_m_playerIndex(self) = 0;
        }

        [Restores("Core.Actors.Debugging.SpawnDebugWindow", "Init")]
        public static void SpawnDebugWindow_Init(SpawnDebugWindow self)
        {
            self.CacheTypes();
        }

        [Restores("Core.ImportExport.ImportExportDebugWindow", "get_Data")]
        public static global::Core.ImportExport.ImportExportSO.Instance ImportExportDebugWindow_get_Data(global::Core.ImportExport.ImportExportDebugWindow self)
        {
            return global::Core.Managers.SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_importExport;
        }

        [Restores("Core.ImportExport.ImportExportDebugWindow", "DrawImport")]
        public static void ImportExportDebugWindow_DrawImport(global::Core.ImportExport.ImportExportDebugWindow self)
        {
            GUILayout.Box("IMPORT", Array.Empty<GUILayoutOption>());
        }

        [Restores("Core.ImportExport.ImportExportDebugWindow", "Draw")]
        public static void ImportExportDebugWindow_Draw(global::Core.ImportExport.ImportExportDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (global::Core.ImportExport.ImportExportSystem.IsImportExportActive())
            {
                float half = a_windowWidth * 0.5f;
                GUILayout.BeginArea(new Rect(half + 20f, 0f, half - 20f, a_windowHeight));
                self.DrawImport(); // approx: inlined DrawImport (restored above)
                GUILayout.EndArea();
                return;
            }
            if (GUILayout.Button("Enable", Array.Empty<GUILayoutOption>()))
                global::Core.ImportExport.ImportExportSystem.EnableSystem();
        }

        [Restores("Core.Unlockables.UnlockablesDebugWindow", "get_Offset")]
        public static Vector2 UnlockablesDebugWindow_get_Offset(global::Core.Unlockables.UnlockablesDebugWindow self)
        {
            Vector2 offset = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(global::Core.Unlockables.UnlockablesDebugWindow.__f_m_offset(self));
            float scale = PlayerPrefValue<float>.__f_m_value(global::Core.Unlockables.UnlockablesDebugWindow.__f_m_scale(self));
            return new Vector2(offset.x * scale, offset.y * scale);
        }

        [Restores("Core.Utils.CallbackDebug/CallbackDebugWindow", "Draw")]
        public static void CallbackDebugWindow_Draw(CallbackDebug.CallbackDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.Label("Requires DEBUG_CALLBACKS #define", Array.Empty<GUILayoutOption>());
        }

        // ================================================================ GraphicsDebugWindow (small)

        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "Init")]
        public static void GraphicsDebugWindow_Init(GraphicsDebugWindow self)
        {
            GraphicsDebugWindow.__f_m_zoomFactor(self) = 1f;
            GraphicsDebugWindow.__f_m_currentSelectionIdx(self) = 0;
            GraphicsDebugWindow.__f_m_rttDrawMode(self) = 0;
            GraphicsDebugWindow.__f_m_screenshotCycle(self) = 5f;
            GraphicsDebugWindow.__f_m_screenshotTicker(self) = 5f;
            GraphicsDebugWindow.__f_m_screenshotCycleString(self) = "5";
            GraphicsDebugWindow.__f_m_autoTimedScreenshots(self) = false;
        }

        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "OnCycleRT")]
        public static void GraphicsDebugWindow_OnCycleRT(GraphicsDebugWindow self)
        {
            self.CheckSelection();
            GraphicsDebugWindow.__f_m_zoomFactor(self) = 1f;
            GraphicsDebugWindow.__f_m_rttDrawMode(self) = 0;
        }

        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "CheckSelection")]
        public static void GraphicsDebugWindow_CheckSelection(GraphicsDebugWindow self)
        {
            if (GraphicsDebugWindow.__f_m_currentSelectionIdx(self) < 0)
            {
                GraphicsDebugWindow.__f_m_currentSelectionIdx(self) = GraphicsDebugWindow.__f_s_registeredRTs().Count - 1;
                return;
            }
            if (GraphicsDebugWindow.__f_m_currentSelectionIdx(self) >= GraphicsDebugWindow.__f_s_registeredRTs().Count)
                GraphicsDebugWindow.__f_m_currentSelectionIdx(self) = 0;
        }

        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "ValidateRT")]
        public static void GraphicsDebugWindow_ValidateRT(GraphicsDebugWindow self)
        {
            for (int i = GraphicsDebugWindow.__f_s_registeredRTs().Count - 1; i >= 0; i--)
            {
                GraphicsDebugWindow.TrackedRT tracked = GraphicsDebugWindow.__f_s_registeredRTs()[i];
                if (tracked == null || tracked.rt == null || !tracked.rt.IsCreated())
                    GraphicsDebugWindow.__f_s_registeredRTs().RemoveAt(i);
            }
            self.CheckSelection();
        }

        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "UpdateScreenshotTicker")]
        public static void GraphicsDebugWindow_UpdateScreenshotTicker(GraphicsDebugWindow self, float a_deltaTime)
        {
            // native ignores a_deltaTime and reads Time.deltaTime
            GraphicsDebugWindow.__f_m_screenshotTicker(self) = GraphicsDebugWindow.__f_m_screenshotTicker(self) - Time.deltaTime;
            if (GraphicsDebugWindow.__f_m_screenshotTicker(self) <= 0f)
            {
                SingletonManager<DebugManager>.Instance.TakeScreenshot(1, true);
                GraphicsDebugWindow.__f_m_screenshotTicker(self) = GraphicsDebugWindow.__f_m_screenshotCycle(self);
            }
        }

        // ================================================================ AudioDebugWindow / SpawnDebugWindow / UpdateVersionText (small)

        [Restores("Core.Actors.Debugging.AudioDebugWindow", "Init")]
        public static void AudioDebugWindow_Init(AudioDebugWindow self)
        {
            string[] row = new string[AudioDebugWindow.__f_ambColumnNum()];
            row[0] = "Sound Data";
            row[1] = "Weight";
            row[2] = "Priority?";
            row[3] = "Audio Source?";
            row[4] = "Spice";
            AudioDebugWindow.__f_ambRowToColumn(self).Add(row);
        }

        [Restores("Core.Actors.Debugging.SpawnDebugWindow", "CacheTypes")]
        public static void SpawnDebugWindow_CacheTypes(SpawnDebugWindow self)
        {
            SpawnDebugWindow.__f_m_actorTypes(self).Clear();
            foreach (ActorType actorType in SingletonManager<global::Core.Assets.AssetManager>.Instance.GetAssetsOfType<ActorType>())
            {
                Type type = actorType.GetType();
                if (!SpawnDebugWindow.__f_m_actorTypes(self).ContainsKey(type))
                    SpawnDebugWindow.__f_m_actorTypes(self)[type] = new HashSet<ActorType>();
                SpawnDebugWindow.__f_m_actorTypes(self)[type].Add(actorType);
            }
        }

        [Restores("Core.UI.Debugging.UpdateVersionText", "Start")]
        public static void UpdateVersionText_Start(global::Core.UI.Debugging.UpdateVersionText self)
        {
            self.Text.color = new Color(1f, 1f, 1f, 1f);
            // native: both branches load the same empty string literal
            string suffix = SingletonManager<global::Core.Managers.Common.GameManager>.Instance.SKU.AppType == AppTypeEnum.FULL_GAME ? "" : "";
            self.Text.text = "v" + Application.version + suffix;
            self.Text.autoSizeTextContainer = true;
        }

        // ================================================================ AgendaDebugDraw (small)

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw/AgendaColumn", "CanFit")]
        public static bool AgendaColumn_CanFit(AgendaDebugDraw.AgendaColumn self, global::Core.Calendar.CalendarData a_data, AgendaSO a_agenda, AgendaItem a_item)
        {
            global::Core.Calendar.CalendarTime endTime = a_item.EndTime;
            return global::Core.Sim.Systems.Agenda.AgendaSystem_Host.IsFreeTime(null, a_data, a_agenda, a_item.StartTime, endTime, self.Items, null);
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "ClampTime")]
        public static global::Core.Calendar.CalendarTime AgendaDebugDraw_ClampTime(global::Core.Calendar.CalendarTime a_time, global::Core.Calendar.CalendarTime a_min, global::Core.Calendar.CalendarTime a_max)
        {
            if (a_min.TotalTimeInSeconds > a_time.TotalTimeInSeconds)
                return a_min;
            if (a_time.TotalTimeInSeconds > a_max.TotalTimeInSeconds)
                return a_max;
            return a_time;
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "IsActive")]
        public static bool AgendaDebugDraw_IsActive(global::Core.Sim.Systems.Agenda.IAgendaSystem a_agendaSystem, AgendaItem a_item)
        {
            List<AgendaItem> list = a_agendaSystem.AgendaList;
            if (list.Count == 0)
                return false;
            return list.Contains(a_item);
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "DrawAgenda")]
        public static void AgendaDebugDraw_DrawAgenda(Rect a_rect, AgendaDebugDraw.AgendaDrawPrefs a_prefs, AgendaSO a_agenda, global::Core.Calendar.CalendarData a_calendarData)
        {
            int selectedDay = 0;
            AgendaDebugDraw.DrawAgenda(a_rect, a_prefs, a_agenda, a_calendarData, default(global::Core.Calendar.CalendarTime), ref selectedDay);
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "GetDaySizes")]
        public static void AgendaDebugDraw_GetDaySizes(float a_width, global::Core.Calendar.CalendarData a_data, out int a_numPerRow, out int a_numRows, out float a_itemSize)
        {
            a_numPerRow = a_data.DaysOfTheWeek.Length;
            a_numRows = a_data.WeeksPerMonth;
            a_itemSize = a_width / (float)a_numPerRow;
        }

        [Restores("Core.Calendar.Agenda.Debugging.AgendaDebugDraw", "GetAgendaHeight")]
        public static float AgendaDebugDraw_GetAgendaHeight(float a_width, AgendaDebugDraw.AgendaDrawPrefs a_prefs, global::Core.Calendar.CalendarData a_data)
        {
            // approx: PlayerPrefValue<int> implicit conversions are inlined natively as reads of m_value
            int numPerRow = PlayerPrefValue<int>.__f_m_value(a_prefs.NumPerRow);
            int months = PlayerPrefValue<int>.__f_m_value(a_prefs.MonthsToDisplay);
            if (months <= 0)
                months = a_data.SeasonsPerYear.Length * a_data.MonthsPerSeason;
            float monthWidth = a_width / (float)numPerRow;
            int rows = Mathf.CeilToInt((float)months / (float)PlayerPrefValue<int>.__f_m_value(a_prefs.NumPerRow));
            float indent = AgendaDebugDraw.__f_MONTH_INDENT();
            float daySize = (monthWidth - (indent + indent)) / (float)a_data.DaysOfTheWeek.Length;
            return ((float)a_data.WeeksPerMonth * daySize + (indent + indent) + AgendaDebugDraw.__f_MONTH_HEADER_SIZE()) * (float)rows;
        }

        // ================================================================ PhysicsDebugWindow

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", "Init")]
        public static void PhysicsDebugWindow_Init(PhysicsDebugWindow self)
        {
            PhysicsDebugWindow.__f_m_moveDataDict().Clear();
        }

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", "ResetMovePhysicsData")]
        public static void PhysicsDebugWindow_ResetMovePhysicsData()
        {
            PhysicsDebugWindow.__f_m_moveDataDict().Clear();
        }

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", "SetMovePhysicsData")]
        public static void PhysicsDebugWindow_SetMovePhysicsData(int a_actorID, int a_stepNum, float a_delta)
        {
            PhysicsDebugWindow.MovePhysData data = null;
            if (!PhysicsDebugWindow.__f_m_moveDataDict().TryGetValue(a_actorID, out data))
            {
                // inlined object initialiser of MovePhysData
                PhysicsDebugWindow.MovePhysData created = new PhysicsDebugWindow.MovePhysData();
                created.m_delta = a_delta;
                created.m_actorID = a_actorID;
                created.m_stepNum = a_stepNum;
                created.m_frame = SimThreadSafeVars.FrameCount;
                PhysicsDebugWindow.__f_m_moveDataDict().Add(a_actorID, created);
                return;
            }
            data.m_stepNum = a_stepNum;
            data.m_delta = a_delta;
            data.m_frame = SimThreadSafeVars.FrameCount;
        }

        [Restores("Core.Actors.Debugging.PhysicsDebugWindow", "Draw")]
        public static void PhysicsDebugWindow_Draw(PhysicsDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.BeginVertical("box", new GUILayoutOption[] { GUILayout.ExpandHeight(true) });
            string header = string.Format("{0} -- Move iterations per actorID @ {1}hz ... {2} max steps:",
                PhysicsDebugWindow.__f_m_moveDataDict().Count, (int)Math.Round(30.0), 24);
            GUILayout.Label(header, "SubHeader", new GUILayoutOption[] { GUILayout.Height(22f) });
            int minFrame = Time.frameCount - 2;
            GUILayout.BeginHorizontal(GUIStyleHelper.GetStyle("SolidBoxBlack"), Array.Empty<GUILayoutOption>());
            string[] headers = PhysicsDebugWindow.__f_s_headers();
            for (int i = 0; i < headers.Length; i++)
                GUILayout.Box(headers[i], new GUILayoutOption[] { GUILayout.Width(128f), GUILayout.Height(22f) });
            GUILayout.EndHorizontal();
            foreach (PhysicsDebugWindow.MovePhysData data in PhysicsDebugWindow.__f_m_moveDataDict().Values)
            {
                if (data.m_frame > minFrame)
                {
                    GUILayout.BeginHorizontal(GUIStyleHelper.GetStyle("SolidBoxBlack"), Array.Empty<GUILayoutOption>());
                    GUILayout.Box(data.m_actorID.ToString(), new GUILayoutOption[] { GUILayout.Width(128f), GUILayout.Height(22f) });
                    GUILayout.Box(data.m_stepNum.ToString(), new GUILayoutOption[] { GUILayout.Width(128f), GUILayout.Height(22f) });
                    GUILayout.Box(data.m_delta.ToString(), new GUILayoutOption[] { GUILayout.Width(128f), GUILayout.Height(22f) });
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }
    }
}
