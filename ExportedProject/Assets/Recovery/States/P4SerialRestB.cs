using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.Platform;
using Core.Saving;
using Core.Serialization;
using Core.States;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Saving debug tooling: LoadSaveDebugWindow.Draw and ProcessedEditorSaveData (+ nested SerializerData types).
    public static class P4SerialRestB
    {
        const string PESD = "Core.Saving.ProcessedEditorSaveData";
        const string SD = PESD + "/SerializerData";
        const string DAM = PESD + "/Data_ActorManager";

        // ================================================================ LoadSaveDebugWindow

        [Restores("Core.Saving.LoadSaveDebugWindow", "Draw")]
        public static void LoadSaveDebugWindow_Draw(LoadSaveDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (!(SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_FrontEnd))
            {
                if (GUILayout.Button("Quick Save / Load", Array.Empty<GUILayoutOption>()))
                    Log.Error((object)"This doesnt work anymore, need to reimplement, sorry chaps", null);
            }
            using (new GUILayout.VerticalScope("box", Array.Empty<GUILayoutOption>()))
            {
                GUILayout.Label("Save", Array.Empty<GUILayoutOption>());
                if (GUILayout.Button("Save", Array.Empty<GUILayoutOption>()))
                    SingletonManager<LoadSaveManager>.Instance.Save(LoadSaveManager.EmptySlotRef);
            }
            using (new GUILayout.VerticalScope("box", Array.Empty<GUILayoutOption>()))
            {
                GUILayout.Label("Load", Array.Empty<GUILayoutOption>());
                for (int i = 0; i < SingletonManager<LoadSaveManager>.Instance.m_saveSlots.Length; i++)
                {
                    SaveMetaData meta = SingletonManager<LoadSaveManager>.Instance.m_saveSlots[i];
                    if (meta.ErrorCode == SaveErrorCode.Success)
                    {
                        if (GUILayout.Button(meta.DisplayName, Array.Empty<GUILayoutOption>()))
                            SingletonManager<LoadSaveManager>.Instance.BeginLoad(new LoadSaveManager.SlotRef(i, false));
                    }
                }
            }
        }

        // ================================================================ ProcessedEditorSaveData

        [Restores(PESD, ".cctor")]
        public static void ProcessedEditorSaveData_Cctor()
        {
            Type[] order = new Type[9]
            {
                typeof(ProcessedEditorSaveData.Data_GameDataManager),
                typeof(ProcessedEditorSaveData.Data_CalendarManager),
                typeof(ProcessedEditorSaveData.Data_GridManager),
                typeof(ProcessedEditorSaveData.Data_SimManager),
                typeof(ProcessedEditorSaveData.Data_ActorManager),
                typeof(ProcessedEditorSaveData.Data_GameStatManager),
                typeof(ProcessedEditorSaveData.Data_StoryManager),
                typeof(ProcessedEditorSaveData.Data_TodoManager),
                typeof(ProcessedEditorSaveData.Data_MascotManager),
            };
            // approx: public static readonly, written through reflection
            typeof(ProcessedEditorSaveData).GetField("Order", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, order);
        }

        [Restores(PESD, ".ctor")]
        public static void ProcessedEditorSaveData_Ctor(ProcessedEditorSaveData self, byte[] a_bytes)
        {
            ProcessedEditorSaveData.__f_m_data(self) = new List<ProcessedEditorSaveData.SerializerData>();
            ProcessedEditorSaveData.__f_m_rawBytes(self) = a_bytes;
            SerializerRead serializer = Singleton<SerializationManager>.Instance.GetReadSerializer(0);
            List<UID> list = null;
            List<UID> defaultValue = new List<UID>();
            // native: inlined SerializationExtensions.AddList(serializer, 0, ref list, defaultValue)
            serializer.AddList(0, ref list, defaultValue, SerializationExtensions.__f_s_readUIDElement(), SerializationExtensions.__f_s_writeUIDElement());
            ProcessedEditorSaveData.__f_m_data(self).Clear();
        }

        // per entry: Label("<b>{Title} : {Size}</b>") then DisplayInternal() (the inlined SerializerData.Display)
        [Restores(PESD, "Display")]
        public static void ProcessedEditorSaveData_Display(ProcessedEditorSaveData self)
        {
            foreach (ProcessedEditorSaveData.SerializerData data in ProcessedEditorSaveData.__f_m_data(self))
            {
                GUILayoutHelper.Label(string.Format("<b>{0} : {1}</b>", data.Title, data.End - data.Position));
                data.DisplayInternal();
            }
        }

        [Restores(PESD, "AddData")]
        public static void ProcessedEditorSaveData_AddData(ProcessedEditorSaveData self, ProcessedEditorSaveData.SerializerData a_data)
        {
            ProcessedEditorSaveData.__f_m_data(self).Add(a_data);
            if (ProcessedEditorSaveData.__f_m_data(self).Count != 1)
            {
                List<ProcessedEditorSaveData.SerializerData> data = ProcessedEditorSaveData.__f_m_data(self);
                ProcessedEditorSaveData.SerializerData previous = data[data.Count - 2];
                List<ProcessedEditorSaveData.SerializerData> data2 = ProcessedEditorSaveData.__f_m_data(self);
                previous.End = data2[data2.Count - 1].Position;
            }
        }

        // ================================================================ SerializerData

        [Restores(SD, "get_Title")]
        public static string SerializerData_get_Title(ProcessedEditorSaveData.SerializerData self)
        {
            return self.GetType().GetFriendlyName();
        }

        [Restores(SD, "get_Description")]
        public static string SerializerData_get_Description(ProcessedEditorSaveData.SerializerData self)
        {
            return string.Format("<b>{0} : {1}</b>", self.Title, self.End - self.Position);
        }

        [Restores(SD, "get_Size")]
        public static long SerializerData_get_Size(ProcessedEditorSaveData.SerializerData self)
        {
            return self.End - self.Position;
        }

        // m_ms (+40): vslot 13 get_Position, vslot 12 get_Length, then virtual LoadInternal
        [Restores(SD, "Load")]
        public static void SerializerData_Load(ProcessedEditorSaveData.SerializerData self, Serializer a_serializer)
        {
            self.Position = Serializer.__f_m_ms(a_serializer).Position;
            self.End = Serializer.__f_m_ms(a_serializer).Length;
            self.LoadInternal(a_serializer);
        }

        [Restores(SD, "Display")]
        public static void SerializerData_Display(ProcessedEditorSaveData.SerializerData self)
        {
            GUILayoutHelper.Label(string.Format("<b>{0} : {1}</b>", self.Title, self.End - self.Position));
            self.DisplayInternal();
        }

        // ================================================================ Data_ActorManager

        [Restores(DAM, ".ctor")]
        public static void Data_ActorManager_Ctor(ProcessedEditorSaveData.Data_ActorManager self)
        {
            ProcessedEditorSaveData.Data_ActorManager.__f_m_actorsToDestroy(self) = new List<int>();
            ProcessedEditorSaveData.Data_ActorManager.__f_m_deletedSourceActors(self) = new List<UID>();
            ProcessedEditorSaveData.Data_ActorManager.__f_m_actors(self) = new Dictionary<int, Actor>();
            ProcessedEditorSaveData.Data_ActorManager.__f_m_components(self) = new ComponentManager();
        }

        // <>c.b__4_0: AddInt(0, ref a_key, 0); AddChildSerialize<Actor>(a_dictSerializer, 0, ref a_value)
        static Serializer.ActionRefT<int, Actor> s_actorEntry;

        [Restores(DAM, "LoadInternal")]
        public static void Data_ActorManager_LoadInternal(ProcessedEditorSaveData.Data_ActorManager self, Serializer a_serializer)
        {
            a_serializer.AddListInt(0, ref ProcessedEditorSaveData.Data_ActorManager.__f_m_actorsToDestroy(self), new List<int>());
            a_serializer.AddList(0, ref ProcessedEditorSaveData.Data_ActorManager.__f_m_deletedSourceActors(self), new List<UID>());
            Dictionary<int, Actor> defaultActors = new Dictionary<int, Actor>();
            if (s_actorEntry == null)
            {
                s_actorEntry = (ref int a_key, ref Actor a_value, Serializer a_dictSerializer) =>
                {
                    a_dictSerializer.AddInt(0, ref a_key, 0);
                    a_dictSerializer.AddChildSerialize(0, ref a_value);
                };
            }
            a_serializer.AddDictionary(0, ref ProcessedEditorSaveData.Data_ActorManager.__f_m_actors(self), defaultActors, s_actorEntry);
            a_serializer.AddChildSerialize(0, ref ProcessedEditorSaveData.Data_ActorManager.__f_m_components(self), null);
        }

        [Restores(DAM, "DisplayInternal")]
        public static void Data_ActorManager_DisplayInternal(ProcessedEditorSaveData.Data_ActorManager self)
        {
            GUILayout.Label(string.Format("Actors: {0}", ProcessedEditorSaveData.Data_ActorManager.__f_m_actors(self).Count), Array.Empty<GUILayoutOption>());
        }

        [Restores(DAM, "Display")]
        public static void Data_ActorManager_Display(ProcessedEditorSaveData.Data_ActorManager self, Actor a_actor)
        {
            GUILayout.Label(a_actor.ToString(), Array.Empty<GUILayoutOption>());
            foreach (Type type in a_actor.ComponentTypes)
                GUILayout.Label("\t " + type.GetFriendlyName(), Array.Empty<GUILayoutOption>());
        }

        // ================================================================ empty Data_* overrides (native: ret)

        [Restores(PESD + "/Data_CalendarManager", "LoadInternal")]
        public static void Data_CalendarManager_LoadInternal(ProcessedEditorSaveData.Data_CalendarManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_CalendarManager", "DisplayInternal")]
        public static void Data_CalendarManager_DisplayInternal(ProcessedEditorSaveData.Data_CalendarManager self) { }

        [Restores(PESD + "/Data_GameDataManager", "LoadInternal")]
        public static void Data_GameDataManager_LoadInternal(ProcessedEditorSaveData.Data_GameDataManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_GameDataManager", "DisplayInternal")]
        public static void Data_GameDataManager_DisplayInternal(ProcessedEditorSaveData.Data_GameDataManager self) { }

        [Restores(PESD + "/Data_GameStatManager", "LoadInternal")]
        public static void Data_GameStatManager_LoadInternal(ProcessedEditorSaveData.Data_GameStatManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_GameStatManager", "DisplayInternal")]
        public static void Data_GameStatManager_DisplayInternal(ProcessedEditorSaveData.Data_GameStatManager self) { }

        [Restores(PESD + "/Data_GridManager", "LoadInternal")]
        public static void Data_GridManager_LoadInternal(ProcessedEditorSaveData.Data_GridManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_GridManager", "DisplayInternal")]
        public static void Data_GridManager_DisplayInternal(ProcessedEditorSaveData.Data_GridManager self) { }

        [Restores(PESD + "/Data_MascotManager", "LoadInternal")]
        public static void Data_MascotManager_LoadInternal(ProcessedEditorSaveData.Data_MascotManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_MascotManager", "DisplayInternal")]
        public static void Data_MascotManager_DisplayInternal(ProcessedEditorSaveData.Data_MascotManager self) { }

        [Restores(PESD + "/Data_SimManager", "LoadInternal")]
        public static void Data_SimManager_LoadInternal(ProcessedEditorSaveData.Data_SimManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_SimManager", "DisplayInternal")]
        public static void Data_SimManager_DisplayInternal(ProcessedEditorSaveData.Data_SimManager self) { }

        [Restores(PESD + "/Data_TodoManager", "LoadInternal")]
        public static void Data_TodoManager_LoadInternal(ProcessedEditorSaveData.Data_TodoManager self, Serializer a_serializer) { }
        [Restores(PESD + "/Data_TodoManager", "DisplayInternal")]
        public static void Data_TodoManager_DisplayInternal(ProcessedEditorSaveData.Data_TodoManager self) { }
    }
}
