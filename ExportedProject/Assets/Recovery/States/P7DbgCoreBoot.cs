using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Core.Common;
using Core.Debugging;
using Core.Managers.Common;
using Core.UI;
using Core.Utils;
using GGT.Recovery;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Boot-path types of Core.Debugging (Log, LogFilters, DebugManager, DebugOptions and the PlayerPref* value wrappers).
    // In the shipped (release) build most of the PlayerPrefs plumbing is compiled out: PlayerPrefValue's ctor, TryLoad and
    // Save* are empty and Get* return the default, so values only live in memory. IMGUI drawing of these types is in P7DbgCoreGui*.
    public static class P7DbgCoreBoot
    {
        // ---------------------------------------------------------------- Log
        [Restores("Core.Debugging.Log", ".cctor")]
        public static void Log_cctor()
        {
            Log.__f_s_disabledFilters() = new HashSet<string>();
            Log.__f_s_stringBuilder() = new StringBuilder();
        }

        [Restores("Core.Debugging.Log", "Trace")]
        public static void Log_Trace(string a_message, UnityEngine.Object a_context)
        {
            Debug.Log(a_message ?? "", a_context);
        }

        // natively empty (LOGGING not defined in the shipped build)
        [Restores("Core.Debugging.Log", "EnableFilter")]
        public static void Log_EnableFilter(string filter, bool a_isEnabled) { }

        [Restores("Core.Debugging.Log", "Message")]
        public static void Log_Message(string a_message) { }

        [Restores("Core.Debugging.Log", "Message")]
        public static void Log_Message(string a_filter, string a_message, UnityEngine.Object a_context) { }

        [Restores("Core.Debugging.Log", "Message")]
        public static void Log_Message(string a_filter, string[] a_messages, UnityEngine.Object a_context) { }

        [Restores("Core.Debugging.Log", "Message")]
        public static void Log_Message(string a_filter, string[] a_messages) { }

        [Restores("Core.Debugging.Log", "Warn")]
        public static void Log_Warn(object a_message, UnityEngine.Object a_context) { }

        [Restores("Core.Debugging.Log", "Warn")]
        public static void Log_Warn(string a_filter, object a_message, UnityEngine.Object a_context) { }

        // ---------------------------------------------------------------- LogFilters
        [Restores("Core.Debugging.LogFilters", "Init")]
        public static void LogFilters_Init()
        {
            // native body only runs the class constructors of LogFilters and Log
            RuntimeHelpers.RunClassConstructor(typeof(LogFilters).TypeHandle);
            RuntimeHelpers.RunClassConstructor(typeof(Log).TypeHandle);
        }

        // approx: the fields are static readonly in the compiled DLL, so they are assigned by reflection (same values, same order)
        static void LF_Set(string field, string value) =>
            typeof(LogFilters).GetField(field, BindingFlags.Public | BindingFlags.Static).SetValue(null, value);

        [Restores("Core.Debugging.LogFilters", ".cctor")]
        public static void LogFilters_cctor()
        {
            LF_Set("Common", "Common");
            LF_Set("Managers", "Managers");
            LF_Set("Actors", "Actors");
            LF_Set("GameEvents", "GameEvents");
            LF_Set("Grid", "Grid");
            LF_Set("Assets", "Assets");
            LF_Set("UI", "UI");
            LF_Set("UITransitions", "UITransitions");
            LF_Set("Wildlife", "Wildlife");
            LF_Set("Cameras", "Cameras");
            LF_Set("Logic", "Logic");
            LF_Set("Time", "Time");
            LF_Set("Callback", "Callbacks");
            LF_Set("Blackboard", "Blackboard");
            LF_Set("Flux", "Flux");
            LF_Set("Gfx", "Gfx");
            LF_Set("Audio", "Audio");
            LF_Set("PathFinding", "PathFinding");
            LF_Set("Vehicles", "Vehicles");
            LF_Set("Growth", "Growth");
            LF_Set("Tools", "Tools");
            LF_Set("Save", "Save");
            LF_Set("Actions", "Actions");
            LF_Set("ActionMaps", "ActionMaps");
            LF_Set("ActionPositions", "ActionPositions");
            LF_Set("Schedule", "Schedule");
            LF_Set("Animations", "Animations");
            LF_Set("Couriers", "Couriers");
            LF_Set("Recipes", "Recipes");
            LF_Set("Serialization", "Serialization");
            LF_Set("Serialization_Read", "Serialization_Read");
            LF_Set("Serialization_Write", "Serialization_Write");
            LF_Set("Serialization_Validation", "Serialization_Write");
            LF_Set("NPC_Spawner", "NPC_Spawner");
            LF_Set("Input", "InputManager");
            LF_Set("Routes", "Routes");
            LF_Set("Queues", "Queues");
            LF_Set("Dialogue", "Dialogue");
            LF_Set("Cinematic", "Cinematics");
            LF_Set("Addressables", "Addressables");
            LF_Set("Story", "Story");
            LF_Set("Construction", "Construction");
            LF_Set("Agenda", "Agenda");
            LF_Set("Weather", "Weather");
            LF_Set("Visuals", "Visuals");
            LF_Set("Alerts", "Alerts");
            LF_Set("Forage", "Forage");
            LF_Set("OverlayFX", "OverlayFX");
            LF_Set("GameState", "GameState");
            LF_Set("Options", "Options");
            LF_Set("UserFeedback", "UserFeedback");
            LF_Set("Debugging", "Debugging");
            LF_Set("Selection", "Selection");
            LF_Set("TechTree", "TechTree");
            LF_Set("GrowSystem", "Grow System");
            LF_Set("Players", "Players");
            LF_Set("ImportExport", "ImportExport");
            LF_Set("Leaderboard", "Leaderboard");
            LF_Set("Feelings", "Feelings");
            LF_Set("Schedule_Animal", "Schedule-Animal");
            LF_Set("Maintenance", "Maintenance");
            LF_Set("Notifications", "Notifications");
            LF_Set("Stage", "Stage");
            LF_Set("Analytics", "Analytics");
            LF_Set("Coop", "COOP");
            LF_Set("Achievements", "Achievements");
            LF_Set("InputOutput", "InputOutput");
            LF_Set("IndustryWork", "IndustryWork");
            LF_Set("Traders", "Traders");
            LF_Set("VIPs", "VIP");
            LF_Set("AgendaQueueSO", "AgendaQueueSO");
            LF_Set("Stock", "Stock");
            LF_Set("Network", "Network");
            LF_Set("NetworkCommand", "NetworkCommand");
            LF_Set("NetworkMessage", "NetworkMessage");
            LF_Set("NetworkStatusMessage", "NetworkStatusMessage");
            LF_Set("TreasureSpawning", "TreasureSpawning");
            LF_Set("Twitch", "Twitch");
        }

        // ---------------------------------------------------------------- DebugManager
        [Restores("Core.Debugging.DebugManager", ".cctor")]
        public static void DebugManager_cctor()
        {
            var set = new HashSet<Assembly>();
            set.Add(Assembly.GetAssembly(typeof(MonoBehaviour)));
            DebugManager.s_unityAssemblies = set;
        }

        [Restores("Core.Debugging.DebugManager", ".ctor")]
        public static void DebugManager_ctor(DebugManager self)
        {
            self.m_pendingScreenshotCounter = -1;
            self.m_screenshotCommand = new Callback();
        }

        [Restores("Core.Debugging.DebugManager", "InitInternal")]
        public static void DebugManager_InitInternal(DebugManager self)
        {
            self.__base_InitInternal();
            LogFilters.Init(); // approx: inlined LogFilters.Init (class constructors of LogFilters and Log)
        }

        [Restores("Core.Debugging.DebugManager", "DoUpdate")]
        public static void DebugManager_DoUpdate(DebugManager self, float a_deltaTime)
        {
            self.__base_DoUpdate(a_deltaTime);
            if (self.m_pendingScreenshotCounter >= 0)
            {
                int counter = --self.m_pendingScreenshotCounter;
                if (counter == 1)
                {
                    self.m_screenshotCommand.Invoke();
                    var listeners = CallbackBase<Action>.__f_m_listeners(self.m_screenshotCommand); // approx: inlined CallbackBase`1.Clear
                    if (listeners != null)
                        listeners.Clear();
                }
                else if (counter == 0)
                {
                    TimeManager.Instance.m_timeScaleOverrides.Clear(self.m_screenshotTimeHandle);
                    UIManager.Instance.HideScreenshotUI(false);
                }
            }
            if (self.OnDebugTick != null)
                self.OnDebugTick(a_deltaTime);
        }

        [Restores("Core.Debugging.DebugManager", "InvokePendingScreenshot")]
        public static void DebugManager_InvokePendingScreenshot(DebugManager self, Action a_screenshotCommand)
        {
            TimeManager.Instance.m_timePauseOverrides.TryReserveHandle(ref self.m_screenshotTimeHandle); // approx: inlined StateHandler`1.TryReserveHandle
            TimeManager.Instance.m_timeScaleOverrides.Set(self.m_screenshotTimeHandle, 0f);
            UIManager.Instance.HideScreenshotUI(true);
            self.m_pendingScreenshotCounter = 16;
            self.m_screenshotCommand.SetListener(a_screenshotCommand);
        }

        [Restores("Core.Debugging.DebugManager", "TakeScreenshot")]
        public static void DebugManager_TakeScreenshot(DebugManager self, int dimensionMul, bool a_deferForDebugHide)
        {
            if (!a_deferForDebugHide)
            {
                string folder = Application.persistentDataPath + "/" + "Screenshots";
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);
                bool taken = false;
                for (int i = 0; i < 9999; i++)
                {
                    if (taken)
                        return;
                    string file = folder + "/Screenshot_" + i.ToString("D4") + ".png";
                    if (!File.Exists(file))
                    {
                        ScreenCapture.CaptureScreenshot(file, dimensionMul);
                        taken = true;
                    }
                }
                return;
            }
            Action command = () => self.TakeScreenshot(dimensionMul, false);
            TimeManager.Instance.m_timePauseOverrides.TryReserveHandle(ref self.m_screenshotTimeHandle); // approx: inlined StateHandler`1.TryReserveHandle
            TimeManager.Instance.m_timeScaleOverrides.Set(self.m_screenshotTimeHandle, 0f);
            UIManager.Instance.HideScreenshotUI(true);
            self.m_pendingScreenshotCounter = 16;
            self.m_screenshotCommand.SetListener(command);
        }

        [Restores("Core.Debugging.DebugManager", "get_BlockUpdate")]
        public static bool DebugManager_get_BlockUpdate(DebugManager self) => false;

        [Restores("Core.Debugging.DebugManager", "get_IsVisible")]
        public static bool DebugManager_get_IsVisible(DebugManager self) => false;

        // natively empty in the shipped build (OnDestroy does not call base)
        [Restores("Core.Debugging.DebugManager", "OnDestroy")]
        public static void DebugManager_OnDestroy(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "OnGameExitInternal")]
        public static void DebugManager_OnGameExitInternal(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "InitDebugMenu")]
        public static void DebugManager_InitDebugMenu(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "FindDebugWindows")]
        public static void DebugManager_FindDebugWindows(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "CreateDebugWindows")]
        public static void DebugManager_CreateDebugWindows(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "FindOverlays")]
        public static void DebugManager_FindOverlays(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "FindQuickInfos")]
        public static void DebugManager_FindQuickInfos(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "FindConsoleCommands")]
        public static void DebugManager_FindConsoleCommands(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "HideGUI")]
        public static void DebugManager_HideGUI(DebugManager self) { }
        [Restores("Core.Debugging.DebugManager", "EVENT_OnLogMessageReceived")]
        public static void DebugManager_EVENT_OnLogMessageReceived(DebugManager self, string a_condition, string a_stackTrace, LogType a_type) { }

        // ---------------------------------------------------------------- DebugOptions (static PlayerPrefBool wrappers)
        static bool DO_Get(PlayerPrefBool pref) => PlayerPrefSerializedValue<bool, int>.__f_m_value(pref); // inlined get_Value
        const string DO = "Core.Debugging.DebugOptions";
        [Restores(DO, "get_IgnoreBuildingCosts")] public static bool DO_get_IgnoreBuildingCosts() => DO_Get(DebugOptions.__f_m_ignoreBuildingCosts());
        [Restores(DO, "set_IgnoreBuildingCosts")] public static void DO_set_IgnoreBuildingCosts(bool value) => DebugOptions.__f_m_ignoreBuildingCosts().Value = value;
        [Restores(DO, "get_IgnoreBuildLimits")] public static bool DO_get_IgnoreBuildLimits() => DO_Get(DebugOptions.__f_m_ignoreBuildLimits());
        [Restores(DO, "set_IgnoreBuildLimits")] public static void DO_set_IgnoreBuildLimits(bool value) => DebugOptions.__f_m_ignoreBuildLimits().Value = value;
        [Restores(DO, "get_IgnorePlacementRestrictions")] public static bool DO_get_IgnorePlacementRestrictions() => DO_Get(DebugOptions.__f_m_ignorePlacementRestrictions());
        [Restores(DO, "set_IgnorePlacementRestrictions")] public static void DO_set_IgnorePlacementRestrictions(bool value) => DebugOptions.__f_m_ignorePlacementRestrictions().Value = value;
        [Restores(DO, "get_IgnoreNPCHouse")] public static bool DO_get_IgnoreNPCHouse() => DO_Get(DebugOptions.__f_m_ignoreNPCHouse());
        [Restores(DO, "set_IgnoreNPCHouse")] public static void DO_set_IgnoreNPCHouse(bool value) => DebugOptions.__f_m_ignoreNPCHouse().Value = value;
        [Restores(DO, "set_InfiniteSeeds")] public static void DO_set_InfiniteSeeds(bool value) => DebugOptions.__f_m_infiniteSeeds().Value = value;
        [Restores(DO, "get_InfiniteBattery")] public static bool DO_get_InfiniteBattery() => DO_Get(DebugOptions.__f_m_infiniteBattery());
        [Restores(DO, "set_InfiniteBattery")] public static void DO_set_InfiniteBattery(bool value) => DebugOptions.__f_m_infiniteBattery().Value = value;
        [Restores(DO, "set_UnlockEverything")] public static void DO_set_UnlockEverything(bool value) => DebugOptions.__f_m_unlockEverything().Value = value;
        [Restores(DO, "set_RapidFarmGrowth")] public static void DO_set_RapidFarmGrowth(bool value) => DebugOptions.__f_m_rapidFarmGrowth().Value = value;
        [Restores(DO, "set_RapidFarmDeath")] public static void DO_set_RapidFarmDeath(bool value) => DebugOptions.__f_m_rapidFarmDeath().Value = value;
        [Restores(DO, "set_InstantGrow")] public static void DO_set_InstantGrow(bool value) => DebugOptions.__f_m_instantGrow().Value = value;
    }

    public static class P7DbgCoreBootPrefs
    {
        // ---------------------------------------------------------------- PlayerPrefValue (shipped build: no PlayerPrefs access)
        const string PV = "Core.Debugging.PlayerPrefValue";
        [Restores(PV, "TryLoad")] public static void PV_TryLoad(PlayerPrefValue self) { }
        [Restores(PV, "SaveString")] public static void PV_SaveString(PlayerPrefValue self, string a_value) { }
        [Restores(PV, "SaveInt")] public static void PV_SaveInt(PlayerPrefValue self, int a_value) { }
        [Restores(PV, "SaveFloat")] public static void PV_SaveFloat(PlayerPrefValue self, float a_value) { }
        [Restores(PV, "GetString")] public static string PV_GetString(PlayerPrefValue self, string a_default) => a_default;
        [Restores(PV, "GetInt")] public static int PV_GetInt(PlayerPrefValue self, int a_default) => a_default;
        [Restores(PV, "GetFloat")] public static float PV_GetFloat(PlayerPrefValue self, float a_default) => a_default;

        // ---------------------------------------------------------------- PlayerPrefValue<T>
        const string PV1 = "Core.Debugging.PlayerPrefValue`1";

        [Restores(PV1, ".ctor")]
        public static void PV1_ctor<T>(PlayerPrefValue<T> self, string a_id, string a_label, T a_default, bool a_editor)
        {
            PlayerPrefValue<T>.__f_m_default(self) = a_default;
        }

        [Restores(PV1, "get_Value")]
        public static T PV1_get_Value<T>(PlayerPrefValue<T> self) => PlayerPrefValue<T>.__f_m_value(self);

        [Restores(PV1, "set_Value")]
        public static void PV1_set_Value<T>(PlayerPrefValue<T> self, T value)
        {
            if (!self.CanSet(PlayerPrefValue<T>.__f_m_value(self), value)) // approx: inlined CanSet
                return;
            PlayerPrefValue<T>.__f_m_value(self) = value;
            self.Save();
        }

        [Restores(PV1, "op_Implicit")]
        public static T PV1_op_Implicit<T>(PlayerPrefValue<T> a_pref) => PlayerPrefValue<T>.__f_m_value(a_pref);

        [Restores(PV1, "CanSet")]
        public static bool PV1_CanSet<T>(PlayerPrefValue<T> self, T a_value, T a_to)
        {
            if ((a_value == null) != (a_to == null))
                return true;
            return !a_value.Equals(a_to);
        }

        // ---------------------------------------------------------------- PlayerPrefSerializedValue<T, S>
        const string PSV = "Core.Debugging.PlayerPrefSerializedValue`2";

        [Restores(PSV, ".ctor")]
        public static void PSV_ctor<T, S>(PlayerPrefSerializedValue<T, S> self, string a_id, string a_label, T a_default, bool a_editor)
        {
            PlayerPrefSerializedValue<T, S>.__f_m_serializedDefault(self) = self.SerializeValue(a_default);
        }

        [Restores(PSV, "get_Value")]
        public static T PSV_get_Value<T, S>(PlayerPrefSerializedValue<T, S> self) => PlayerPrefSerializedValue<T, S>.__f_m_value(self);

        [Restores(PSV, "set_Value")]
        public static void PSV_set_Value<T, S>(PlayerPrefSerializedValue<T, S> self, T value)
        {
            if (!self.CanSet(PlayerPrefSerializedValue<T, S>.__f_m_value(self), value)) // approx: inlined CanSet
                return;
            PlayerPrefSerializedValue<T, S>.__f_m_value(self) = value;
            self.Save();
        }

        [Restores(PSV, "CanSet")]
        public static bool PSV_CanSet<T, S>(PlayerPrefSerializedValue<T, S> self, T a_value, T a_to)
        {
            if ((a_value == null) != (a_to == null))
                return true;
            return !a_value.Equals(a_to);
        }

        // ---------------------------------------------------------------- PlayerPrefBool
        const string PB = "Core.Debugging.PlayerPrefBool";
        static ref bool PB_Value(PlayerPrefBool self) => ref PlayerPrefSerializedValue<bool, int>.__f_m_value(self);

        [Restores(PB, "Load")]
        public static void PB_Load(PlayerPrefBool self)
        {
            self.Value = self.DeserializeValue(self.GetInt(PlayerPrefSerializedValue<bool, int>.__f_m_serializedDefault(self))); // approx: inlined GetInt
        }

        [Restores(PB, "Save")]
        public static void PB_Save(PlayerPrefBool self)
        {
            self.SaveInt(self.SerializeValue(PB_Value(self))); // approx: inlined SaveInt (empty)
        }

        [Restores(PB, "DeserializeValue")]
        public static bool PB_DeserializeValue(PlayerPrefBool self, int a_value) => a_value == 1;

        // ---------------------------------------------------------------- PlayerPrefFloat / PlayerPrefInt / PlayerPrefString
        [Restores("Core.Debugging.PlayerPrefFloat", ".ctor")]
        public static void PF_ctor(PlayerPrefFloat self, string a_id, string a_label, float a_default, bool a_editor)
        {
            PlayerPrefValue<float>.__f_m_default(self) = a_default; // inlined base ctor
        }

        [Restores("Core.Debugging.PlayerPrefFloat", "Save")]
        public static void PF_Save(PlayerPrefFloat self) => self.SaveFloat(self.Value); // approx: inlined SaveFloat (empty)

        [Restores("Core.Debugging.PlayerPrefFloat", "Load")]
        public static void PF_Load(PlayerPrefFloat self) => self.Value = self.GetFloat(PlayerPrefValue<float>.__f_m_default(self)); // approx: inlined GetFloat

        [Restores("Core.Debugging.PlayerPrefInt", ".ctor")]
        public static void PI_ctor(PlayerPrefInt self, string a_id, string a_label, int a_default, bool a_editor)
        {
            PlayerPrefValue<int>.__f_m_default(self) = a_default; // inlined base ctor
        }

        [Restores("Core.Debugging.PlayerPrefInt", "Save")]
        public static void PI_Save(PlayerPrefInt self) => self.SaveInt(self.Value); // approx: inlined SaveInt (empty)

        [Restores("Core.Debugging.PlayerPrefInt", "Load")]
        public static void PI_Load(PlayerPrefInt self) => self.Value = self.GetInt(PlayerPrefValue<int>.__f_m_default(self)); // approx: inlined GetInt

        [Restores("Core.Debugging.PlayerPrefString", ".ctor")]
        public static void PS_ctor(PlayerPrefString self, string a_id, string a_label, string a_default, bool a_editor)
        {
            PlayerPrefValue<string>.__f_m_default(self) = a_default; // inlined base ctor
        }

        [Restores("Core.Debugging.PlayerPrefString", "Save")]
        public static void PS_Save(PlayerPrefString self) => self.SaveString(self.Value); // approx: inlined SaveString (empty)

        [Restores("Core.Debugging.PlayerPrefString", "Load")]
        public static void PS_Load(PlayerPrefString self) => self.Value = self.GetString(PlayerPrefValue<string>.__f_m_default(self)); // approx: inlined GetString / set_Value

        // ---------------------------------------------------------------- PlayerPrefColor
        const string PC = "Core.Debugging.PlayerPrefColor";

        [Restores(PC, ".ctor")]
        public static void PC_ctor(PlayerPrefColor self, string a_id, string a_label, Color a_default, bool a_editor)
        {
            PlayerPrefSerializedValue<Color, string>.__f_m_serializedDefault(self) = self.SerializeValue(a_default);
        }

        [Restores(PC, "Load")]
        public static void PC_Load(PlayerPrefColor self)
        {
            self.Value = self.DeserializeValue(self.GetString(PlayerPrefSerializedValue<Color, string>.__f_m_serializedDefault(self))); // approx: inlined GetString / set_Value
        }

        [Restores(PC, "Save")]
        public static void PC_Save(PlayerPrefColor self)
        {
            self.SaveString(self.SerializeValue(PlayerPrefSerializedValue<Color, string>.__f_m_value(self))); // approx: inlined SaveString (empty)
        }

        [Restores(PC, "DeserializeValue")]
        public static Color PC_DeserializeValue(PlayerPrefColor self, string a_value)
        {
            string[] parts = a_value.Split(';');
            if (parts.Length != 4)
                return self.DeserializeValue("1;1;1;1");
            float r = float.Parse(parts[0]);
            float g = float.Parse(parts[1]);
            float b = float.Parse(parts[2]);
            float a = float.Parse(parts[3]);
            return new Color(r, g, b, a);
        }

        [Restores(PC, "SerializeValue")]
        public static string PC_SerializeValue(PlayerPrefColor self, Color a_colour)
        {
            return string.Concat(new string[] { a_colour.r.ToString(), ";", a_colour.g.ToString(), ";", a_colour.b.ToString(), ";", a_colour.a.ToString() });
        }

        // ---------------------------------------------------------------- PlayerPrefVector2
        const string PV2 = "Core.Debugging.PlayerPrefVector2";

        [Restores(PV2, ".ctor")]
        public static void PV2_ctor(PlayerPrefVector2 self, string a_id, string a_label, Vector2 a_default, bool a_editor)
        {
            PlayerPrefSerializedValue<Vector2, string>.__f_m_serializedDefault(self) = self.SerializeValue(a_default);
        }

        [Restores(PV2, "Load")]
        public static void PV2_Load(PlayerPrefVector2 self)
        {
            self.Value = self.DeserializeValue(self.GetString(PlayerPrefSerializedValue<Vector2, string>.__f_m_serializedDefault(self))); // approx: inlined GetString
        }

        [Restores(PV2, "Save")]
        public static void PV2_Save(PlayerPrefVector2 self)
        {
            self.SaveString(self.SerializeValue(PlayerPrefSerializedValue<Vector2, string>.__f_m_value(self))); // approx: inlined SaveString (empty)
        }

        [Restores(PV2, "DeserializeValue")]
        public static Vector2 PV2_DeserializeValue(PlayerPrefVector2 self, string a_value)
        {
            string[] parts = a_value.Split(';');
            if (parts.Length != 2)
                return self.DeserializeValue("0;0");
            float x = float.Parse(parts[0]);
            float y = float.Parse(parts[1]);
            return new Vector2(x, y);
        }

        [Restores(PV2, "SerializeValue")]
        public static string PV2_SerializeValue(PlayerPrefVector2 self, Vector2 a_vector)
        {
            return a_vector.x.ToString() + ";" + a_vector.y.ToString();
        }

        // ---------------------------------------------------------------- PlayerPrefListInt
        const string PLI = "Core.Debugging.PlayerPrefListInt";

        [Restores(PLI, ".ctor")]
        public static void PLI_ctor(PlayerPrefListInt self, string a_id, string a_label, List<int> a_default, bool a_editor)
        {
            PlayerPrefSerializedValue<List<int>, string>.__f_m_serializedDefault(self) = self.SerializeValue(a_default);
        }

        [Restores(PLI, "Save")]
        public static void PLI_Save(PlayerPrefListInt self)
        {
            self.SaveString(self.SerializeValue(PlayerPrefSerializedValue<List<int>, string>.__f_m_value(self))); // approx: inlined SaveString (empty)
        }

        [Restores(PLI, "Load")]
        public static void PLI_Load(PlayerPrefListInt self)
        {
            self.Value = self.DeserializeValue(self.GetString(PlayerPrefSerializedValue<List<int>, string>.__f_m_serializedDefault(self))); // approx: inlined GetString / set_Value
        }

        [Restores(PLI, "SerializeValue")]
        public static string PLI_SerializeValue(PlayerPrefListInt self, List<int> a_value)
        {
            if (a_value == null || a_value.Count == 0)
                return string.Empty;
            return string.Join<int>('\n', a_value);
        }

        [Restores(PLI, "DeserializeValue")]
        public static List<int> PLI_DeserializeValue(PlayerPrefListInt self, string a_value)
        {
            if (a_value == null || a_value.Length <= 0)
                return new List<int>();
            string[] parts = a_value.Split('\n');
            var list = new List<int>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int v))
                    list.Add(v);
            }
            return list;
        }

        [Restores(PLI, "ForceSave")]
        public static void PLI_ForceSave(PlayerPrefListInt self) => self.Save();

        // ---------------------------------------------------------------- PlayerPrefListString
        const string PLS = "Core.Debugging.PlayerPrefListString";

        [Restores(PLS, ".ctor")]
        public static void PLS_ctor(PlayerPrefListString self, string a_id, string a_label, List<string> a_default, bool a_editor)
        {
            PlayerPrefSerializedValue<List<string>, string>.__f_m_serializedDefault(self) = self.SerializeValue(a_default);
        }

        [Restores(PLS, "Save")]
        public static void PLS_Save(PlayerPrefListString self)
        {
            self.SaveString(self.SerializeValue(PlayerPrefSerializedValue<List<string>, string>.__f_m_value(self))); // approx: inlined SaveString (empty)
        }

        [Restores(PLS, "Load")]
        public static void PLS_Load(PlayerPrefListString self)
        {
            self.Value = self.DeserializeValue(self.GetString(PlayerPrefSerializedValue<List<string>, string>.__f_m_serializedDefault(self))); // approx: inlined GetString / set_Value
        }

        [Restores(PLS, "SerializeValue")]
        public static string PLS_SerializeValue(PlayerPrefListString self, List<string> a_value)
        {
            if (a_value == null || a_value.Count == 0)
                return string.Empty;
            return string.Join<string>('\n', a_value);
        }

        [Restores(PLS, "DeserializeValue")]
        public static List<string> PLS_DeserializeValue(PlayerPrefListString self, string a_value)
        {
            if (a_value == null || a_value.Length <= 0)
                return new List<string>();
            return a_value.Split('\n').ToList();
        }

        [Restores(PLS, "Deserialize")]
        public static List<string> PLS_Deserialize(string a_value)
        {
            if (a_value == null || a_value.Length <= 0)
                return new List<string>();
            return a_value.Split('\n').ToList();
        }

        [Restores(PLS, "ForceSave")]
        public static void PLS_ForceSave(PlayerPrefListString self) => self.Save();
    }
}
