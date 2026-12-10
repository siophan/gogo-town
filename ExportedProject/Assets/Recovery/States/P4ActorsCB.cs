using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.ActionStage.Logic;
using Core.Actors.Dockable;
using Core.Actors.GridEmit;
using Core.Actors.InputActions;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Schedules;
using Core.Actors.Tree;
using Core.Actors.Types;
using Core.GameLogic;
using Core.Items;
using Core.Managers;
using Core.Serialization;
using Core.Types;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using PosC = Core.Actors.Modules.PositionModule.Component;
using DockModuleC = Core.Actors.Dockable.DockModule.Component;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using ToolC = Core.Actors.Modules.ToolInteractorModule.Component;
using ScheduleC = Core.Actors.Schedules.ActorSchedule.Component;
using GoalMatch = Core.Actors.Schedules.ActorSchedule.GoalMatch;
using SlotRef = Core.Actors.Schedules.ActorSchedule.SlotRef;
using EmitC = Core.Actors.GridEmit.GridEmitModuleProvider.Component;

namespace GGT.Recovery.States {
    // Pass par4, area actorsC: DockHelper leftovers, DockableStorage, ActorTree, InputActionMapReference, the stage
    // group's ClearStateData, GridEmitModuleProvider.Component.PostSerializeFix and the ActorSchedule save data.
    // Translated from native code (ISIL + disassembly; rgctx slots resolved from metadata).
    public static class P4ActorsCB {
        const string DH = "Core.Actors.Dockable.DockHelper";
        const string TREE = "Core.Actors.Tree.ActorTree";
        const string IAMR = "Core.Actors.InputActions.InputActionMapReference";

        // =====================================================================================
        // DockableStorage
        // =====================================================================================

        // Native only calls ItemStorage<ActorType>..ctor(a_size, a_maxQuantity). The placeholder chains to the base
        // constructor with default arguments, so the base body is redone here with the real ones (after the field
        // initialisers, which the base call already ran): m_size, a fresh m_items, m_maxQuantity, RefreshArea().
        [Restores("Core.Actors.Dockable.DockableStorage", ".ctor")]
        public static void DockableStorage_Ctor(DockableStorage self, Vector3Int a_size, int a_maxQuantity) {
            ItemStorage<ActorType>.__f_m_size(self) = a_size;
            ItemStorage<ActorType>.__f_m_items(self) = new List<ItemStorage<ActorType>.Item>();
            ItemStorage<ActorType>.__f_m_maxQuantity(self) = a_maxQuantity;
            self.RefreshArea();
        }

        // =====================================================================================
        // DockHelper
        // =====================================================================================

        [Restores(DH, "DEBUG_DockHeld")]
        public static void DockHelper_DEBUG_DockHeld() => DockHelper.TryDockHeldItem(1);

        // Docks the first carried item that has a dockable target close to the player.
        [Restores(DH, "TryDockHeldItem")]
        public static void DockHelper_TryDockHeldItem(int a_playerId) {
            if (!StorageC.Components.TryGet(a_playerId, out StorageC storage)) return;
            foreach (ItemStorage<ItemActorType>.Item item in ItemStorage<ItemActorType>.__f_m_items(storage.StoredItems)) {
                if (DockHelper.TryGetClosestDockable(a_playerId, item, out int dockableId)) {
                    DockModuleC.DockItem(dockableId, item.Value);
                    break;
                }
            }
        }

        // Dock actors within one cell of the player, nearest first; the first one that can take the item wins.
        [Restores(DH, "TryGetClosestDockable")]
        public static bool DockHelper_TryGetClosestDockable(int a_playerId, ItemStorage<ItemActorType>.Item a_item, out int a_dockableId) {
            PosC position = PosC.Components.Get(a_playerId);
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsSpatial(PosC.__f_m_levelPosition(ref position), 1, ref actors, typeof(DockModuleC));
                using (ThreadSafeListPool<int>.Get(out List<int> actorIds)) {
                    foreach (Actor actor in actors) {
                        // Native inlines ListExtensions.AddUnique<int>.
                        int id = Actor.__f_m_id(actor);
                        if (actorIds.Count == 0 || actorIds.IndexOf(id) == -1) actorIds.Add(id);
                    }
                    ActorUtils.SortByDistance(PosC.__f_m_levelPosition(ref position), ref actorIds);
                    foreach (int dockId in actorIds) {
                        if (DockModuleC.CanDock(dockId, a_item.Value)) {
                            a_dockableId = dockId;
                            return true;
                        }
                    }
                    a_dockableId = -1;
                    return false;
                }
            }
        }

        [Restores(DH, "GetDebugColour")]
        public static Color DockHelper_GetDebugColour(DockGrid.EDockType a_type, int a_rotation) {
            int hash;
            switch (a_type) {
                case DockGrid.EDockType.Floor: hash = a_rotation + 1337; break;
                case DockGrid.EDockType.Wall: hash = a_rotation + 8008; break;
                default: throw new ArgumentOutOfRangeException("a_type", a_type, null);
            }
            return ColourUtils.GetRandomColour(hash, 0.5f, 0.8f);
        }

        // =====================================================================================
        // ActorTree ("<actorId>.<component>.<field>" paths)
        // =====================================================================================

        // Any exception (no '.', null path) is swallowed by the native catch block and reads as "not a path".
        [Restores(TREE, "TryParsePath")]
        public static bool ActorTree_TryParsePath(string a_path, out string a_actorStr, out string a_componentStr, out string a_fieldStr) {
            a_actorStr = null;
            a_componentStr = null;
            a_fieldStr = null;
            // approx: the catch handler exists in native; its protected range is inferred (exception table not read)
            try {
                int first = a_path.IndexOf('.');
                a_actorStr = a_path.Substring(0, first);
                if (!int.TryParse(a_actorStr, out int _)) return false;
                int second = a_path.IndexOf('.', first + 1);
                a_componentStr = a_path.Substring(first + 1, second - first - 1);
                a_fieldStr = a_path.Substring(second + 1);
                return true;
            } catch {
                return false;
            }
        }

        [Restores(TREE, "GetValueOrElse")]
        public static TValue ActorTree_GetValueOrElse<TValue, TComponent>(string a_path, TValue a_default) where TComponent : IActorComponent, new() {
            if (!ActorTree.TryParsePath(a_path, out string actorStr, out string componentStr, out string fieldStr)) return a_default;
            return ActorTree.GetValueOrElse<TValue, TComponent>(actorStr, componentStr, fieldStr, a_default);
        }

        // Reads a public field (or else property) of the actor's TComponent by name. a_componentName is not used.
        [Restores(TREE, "GetValueOrElse")]
        public static TValue ActorTree_GetValueOrElse<TValue, TComponent>(string a_actorId, string a_componentName, string a_valueName, TValue a_default)
            where TComponent : IActorComponent, new() {
            if (!int.TryParse(a_actorId, out int actorId)) return a_default;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor _)) return a_default;
            TComponent component = new TComponent();
            if (!component.TryGet(actorId)) return a_default;
            Type type = typeof(TComponent);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
            FieldInfo field = type.GetField(a_valueName, flags);
            if (field != null) return (TValue)field.GetValue(component);
            PropertyInfo property = type.GetProperty(a_valueName, flags);
            if (property == null) return a_default;
            return (TValue)property.GetValue(component, null);
        }

        // =====================================================================================
        // InputActionMapReference
        // =====================================================================================

        [Restores(IAMR, "Set")]
        public static void MapReference_Set(ref InputActionMapReference self, InputActionMap a_actionMap) {
            if (a_actionMap == null) {
                InputActionMapReference.__f_m_asset(ref self) = null;
                InputActionMapReference.__f_m_mapId(ref self) = null;
                return;
            }
            InputActionMapReference.__f_m_asset(ref self) = a_actionMap.asset;
            InputActionMapReference.__f_m_map(ref self) = a_actionMap;
            InputActionMapReference.__f_m_mapId(ref self) = InputActionMapReference.__f_m_map(ref self).id.ToString();
        }

        // Native stores the map NAME in m_mapId here.
        [Restores(IAMR, "Set")]
        public static void MapReference_Set(ref InputActionMapReference self, InputActionAsset a_asset, string a_mapName) {
            if (a_asset == null) throw new System.ArgumentNullException("a_asset");
            if (string.IsNullOrEmpty(a_mapName)) throw new System.ArgumentNullException("a_mapName");
            InputActionMapReference.__f_m_asset(ref self) = a_asset;
            InputActionMapReference.__f_m_mapId(ref self) = a_mapName;
            InputActionMapReference.__f_m_map(ref self) = a_asset.FindActionMap(a_mapName, false);
            if (InputActionMapReference.__f_m_map(ref self) == null)
                throw new ArgumentException(string.Format("No action map {0} in {1}", a_mapName, a_asset));
        }

        // =====================================================================================
        // LogicElementGroup_Stage.ClearStateData<T>
        // =====================================================================================

        // rgctx: [1] LogicElementBase.ClearStateData<T> (base call), [2] ILogicElement.ClearStateData<T>,
        // [3] LogicElementBase.TrySetup<T> (virtual, result discarded: rebuilds the per-performer run state).
        [Restores("Core.Actors.ActionStage.Logic.LogicElementGroup_Stage", "ClearStateData")]
        public static void StageGroup_ClearStateData<T>(LogicElementGroup_Stage self, T a_owner) where T : ILogicOwner {
            // approx: no __base_ accessor exists for the generic override; body of LogicElementBase.ClearStateData<T>
            a_owner.Blackboard.SetStateData(Core.GameLogic.Logic.Elements.LogicElementBase.__f_m_id(self), self.GetLogicData());
            foreach (ILogicElement element in self.AllElements) {
                if (element == self) continue;
                element.ClearStateData(a_owner);
            }
            self.TrySetup(a_owner);
        }

        // =====================================================================================
        // GridEmitModuleProvider.Component.PostSerializeFix
        // =====================================================================================

        // Drops emissions whose asset no longer exists, then static emission data the module no longer lists.
        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "PostSerializeFix")]
        public static void EmitComponent_PostSerializeFix(ref EmitC self) {
            if (self.ActiveEmissions != null) {
                for (int i = self.ActiveEmissions.Count - 1; i >= 0; i--) {
                    if (self.ActiveEmissions[i] == null) self.ActiveEmissions.RemoveAt(i);
                }
            }
            if (self.ActiveEmissionData == null) return;
            List<UID> removed = new List<UID>();
            foreach (KeyValuePair<UID, GridEmissionData> entry in self.ActiveEmissionData) {
                if (!entry.Value.IsStatic) continue;
                if (self.Source == null || !self.Source.HasEmission(entry.Key)) removed.Add(entry.Key);
            }
            foreach (UID id in removed) {
                self.RemoveActiveEmission(id);
                self.ActiveEmissionData.Remove(id);
            }
        }

        // =====================================================================================
        // ActorSchedule save data
        // =====================================================================================

        [Restores("Core.Actors.Schedules.ActorSchedule/GoalMatch", "SerializeChild")]
        public static void GoalMatch_SerializeChild(ref GoalMatch self, Serializer a_serializer) {
            // The lambda is native's ActorSchedule.GoalMatch.<>c.<SerializeChild>b__1_0 (cached delegate).
            a_serializer.AddDictionary(14, ref self.SlotsMatched, new Dictionary<SlotRef, HashSet<ScheduleGoal>>(),
                (Serializer.ActionRefT<SlotRef, HashSet<ScheduleGoal>>)((ref SlotRef a_key, ref HashSet<ScheduleGoal> a_value, Serializer a_dictSerializer) => {
                    a_dictSerializer.AddChildSerialize(14, ref a_key);
                    a_dictSerializer.AddHashSetSO(14, ref a_value, new HashSet<ScheduleGoal>());
                }));
            a_serializer.AddHashSetSO(14, ref self.UniqueGoalsMatched, new HashSet<ScheduleGoal>());
        }

        // After a load the tools named by the previously active slots are granted to the actor again.
        [Restores("Core.Actors.Schedules.ActorSchedule/Component", "SerializeChild")]
        public static void ScheduleComponent_SerializeChild(ref ScheduleC self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.Source, null);
            a_serializer.AddTallyDictionary(14, ref self.InjectedSchedules, null);
            a_serializer.AddTallyDictionary(14, ref self.TimedSchedules, null);
            a_serializer.AddTallyDictionary(14, ref ScheduleC.__f_m_goalTally(ref self), null);
            a_serializer.AddTallyDictionary(14, ref ScheduleC.__f_m_previousGoalTally(ref self), null);
            a_serializer.AddChildTallyDictionary(14, ref ScheduleC.__f_m_slotTally(ref self), null);
            a_serializer.AddChildTallyDictionary(14, ref ScheduleC.__f_m_previousSlotTally(ref self), null);
            // Native inlines SerializationExtensions.AddChildTallyDictionary<SlotRef> (double values).
            if (Serializer.__f_m_isReading(a_serializer))
                SerializationExtensions.AddChildTallyDictionaryRead(a_serializer, 14, ref ScheduleC.__f_m_nextAvailableScheduleTime(ref self), null);
            else
                a_serializer.AddDictionary(14, ref ScheduleC.__f_m_nextAvailableScheduleTime(ref self), null,
                    SerializationExtensions.ChildTallySerializeCache<SlotRef>.Double);
            a_serializer.AddChildList(14, ref ScheduleC.__f_m_prevActiveSlots(ref self), null);
            a_serializer.AddInt(14, ref self.Day, 0);
            a_serializer.AddBool(14, ref self.OnlyUseInjectedSchedules, false);
            if (Serializer.__f_m_isReading(a_serializer) && ScheduleC.__f_m_prevActiveSlots(ref self) != null) {
                if (ToolC.Components.TryGet(self.ActorId, out ToolC tools)) {
                    bool changed = false;
                    foreach (SlotRef slotRef in ScheduleC.__f_m_prevActiveSlots(ref self)) {
                        ToolActorType[] validTools = slotRef.Slot.ValidToolTypes;
                        if (validTools == null || validTools.Length <= 0) continue;
                        for (int i = 0; i < validTools.Length; i++) tools.AddToolPermission(validTools[i]);
                        changed = true;
                    }
                    if (changed) ToolC.Components.Commit(tools, true);
                }
            }
            a_serializer.AddInt(14, ref self.SpeedBoostHandle, 0);
        }

        // =====================================================================================
        // Dock debug output
        // =====================================================================================

        // One "<actor id> @ <grid position>" line per docked actor.
        [Restores("Core.Actors.Dockable.DockModule/Component", "get_DebugText")]
        public static string DockComponent_get_DebugText(ref DockModuleC self) {
            if (self.Grid == null || DockGrid.__f_m_storedActorPositions(self.Grid) == null) return "";
            using (Core.Pooling.StringBuilderPool.Get(out System.Text.StringBuilder builder)) {
                foreach (KeyValuePair<int, Vector2Int> entry in DockGrid.__f_m_storedActorPositions(self.Grid))
                    builder.AppendLine(string.Format("{0} @ {1}", entry.Key, entry.Value));
                return builder.ToString();
            }
        }

        // Solid cube over the raycast bounds of every dock.
        [Restores("Core.Actors.Dockable.DockGizmos", "OnDrawGizmos")]
        public static void DockGizmos_OnDrawGizmos(DockGizmos self) {
            self.m_actors.Clear();
            DockModuleC.Components.GetActors(self.m_actors);
            Gizmos.color = new Color(0.92f, 0.61f, 1f, 1f);
            foreach (int actorId in self.m_actors) {
                DockModuleC dock = DockModuleC.Components.Get(actorId);
                Bounds bounds = dock.GetRaycastBoundsInUnitySpace();
                Gizmos.DrawCube(bounds.center, bounds.size);
            }
        }
    }
}
