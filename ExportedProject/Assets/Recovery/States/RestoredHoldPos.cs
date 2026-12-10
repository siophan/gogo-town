using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Data;
using Core.Events;
using Core.Grids;
using Core.Items;
using Core.Managers;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using HoldC = Core.Actors.Modules.HoldModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // HoldModule.Component (what an agent carries in its hands) and the rest of PositionModule
    // (local offsets, random shuffles, serialisation), translated from the native code
    // (HoldModule_NestedType_Component.txt, PositionModule*.txt; constants read with objdis).
    public static class RestoredHoldPos {
        const string HC = "Core.Actors.Modules.HoldModule/Component";
        const string PM = "Core.Actors.Modules.PositionModule";
        const string PC = "Core.Actors.Modules.PositionModule/Component";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ======================= HoldModule =======================

        [Restores("Core.Actors.Modules.HoldModule", ".ctor")]
        public static void HoldModule_Ctor(HoldModule self) { }

        [Restores(HC, "SerializeChild")]
        public static void Hold_SerializeChild(ref HoldC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.PrevHeldActorId, 0);
            a_serializer.AddInt(14, ref self.HeldActorId, 0);
        }

        [Restores(HC, "SetDefaultValues")]
        public static void Hold_SetDefaultValues(ref HoldC self) { }

        [Restores(HC, "GetHeldActor")]
        public static int Hold_GetHeldActor(int a_actorId) =>
            HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out _) ? holdC.HeldActorId : 0;

        [Restores(HC, "CanHoldActor")]
        public static bool Hold_CanHoldActor(ref HoldC self, int a_actorId) => self.HeldActorId <= 0;

        // Moves the held item into the agent's own storage (or just lets go of it when it does not fit).
        [Restores(HC, "StoreHeldItem")]
        public static bool Hold_StoreHeldItem(int a_agentId) {
            if (!HoldC.Components.TryGetInChildren(a_agentId, out HoldC holdC, out _)) return false;
            int held = holdC.HeldActorId;
            if (held <= 0) return false;
            holdC.PrevHeldActorId = held;
            holdC.HeldActorId = -1;
            holdC.Commit(true);
            FluxOp_ItemLaunch.From(held, holdC.ActorId, a_agentId, true);
            if (!StorageC.Components.TryGet(a_agentId, out StorageC _)
                || !StorageC.CanAdd(a_agentId, held, out StorageC.EAddStatus _)
                || !StorageC.Add(a_agentId, held))
                Actor.DetachChild(held, false, false);
            return true;
        }

        [Restores(HC, "HoldActor")]
        public static void Hold_HoldActor(int a_actorId, int a_targetId) {
            if (!Actors.m_actors.TryGetValue(a_targetId, out Actor target)) return;
            if (!HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out int holderId)) return;
            if (Actor.__f_m_actorType(target) is ItemActorType) {
                int parent = Actor.GetParentActor(a_targetId);
                if (parent != a_targetId
                    && StorageC.Components.TryGet(parent, out StorageC storageC)
                    && storageC.StoredItems.Contains(a_targetId))
                    StorageC.DropItem(parent, a_targetId, true);
            }
            Actor.AddChild(holderId, a_targetId, true, false, false);
            VisualModule.Component.ShowHide(a_targetId, true, true);
            holdC.HeldActorId = a_targetId;
            HoldC.Components.Commit(holdC, true);
        }

        [Restores(HC, "TerminateHold_Player")]
        public static void Hold_TerminateHold_Player(int a_actorId) {
            if (!Actors.HasActor(a_actorId, true)) return;
            if (!HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out _)) return;
            int held = holdC.HeldActorId;
            if (held == -1) return;
            if (StorageC.CanAdd(a_actorId, held, out StorageC.EAddStatus _)) HoldC.StoreHeldItem(a_actorId);
            else HoldC.DropHeldItem(a_actorId);
        }

        [Restores(HC, "ReHeldPreviousItem")]
        public static void Hold_ReHeldPreviousItem(int a_actorId) {
            if (!Actors.HasActor(a_actorId, true)) return;
            if (!HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out _)) return;
            if (holdC.HeldActorId != -1) return;
            if (holdC.PrevHeldActorId == -1) return;
            if (!Actors.m_actors.TryGetValue(holdC.PrevHeldActorId, out Actor previous)) return;
            if (!Actor.IsChildOf(Actor.__f_m_id(previous), a_actorId)) return;
            holdC.HeldActorId = Actor.__f_m_id(previous);
            holdC.PrevHeldActorId = -1;
            holdC.Commit(true);
        }

        // Ends a hold for good: garbage is dropped, anything else is consumed (optionally leaving garbage on the floor).
        [Restores(HC, "TerminateHold")]
        public static void Hold_TerminateHold(int a_actorId, bool a_ignoreIfGarbage) {
            if (!Actors.HasActor(a_actorId, true)) return;
            if (!HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out _)) return;
            if (holdC.HeldActorId == -1) return;
            ActorType type = Actors.GetActorType(holdC.HeldActorId);
            bool convertToGarbage = false;
            if (!ReferenceEquals(type, null)) {
                if (type is GarbageItemActorType) {
                    if (a_ignoreIfGarbage) return;
                    HoldC.DropHeldItem(a_actorId);
                    return;
                }
                if (type is ItemActorType itemType && itemType.ItemCategory.TryResolve(out ActorCategoryCollection_Items.Data category)) {
                    convertToGarbage = category.GeneratesGarbage;
                    if (itemType.DontGenerateGarbage) convertToGarbage = false;
                }
            }
            int cleared = HoldC.ClearHeldActor(a_actorId, convertToGarbage, true);
            if (!Actors.HasActor(cleared, true)) return;
            Actors.DestroyActor(cleared, false);
        }

        [Restores(HC, "HasHeldItem")]
        public static bool Hold_HasHeldItem(int a_actorId) =>
            HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out _) && holdC.HeldActorId > 0;

        [Restores(HC, "DropHeldItem")]
        public static bool Hold_DropHeldItem(int a_actorId) {
            int held = HoldC.ClearHeldActor(a_actorId, false, false);
            if (held <= 0) return false;
            FluxOp_ItemLaunch.From(held, a_actorId, -1, true);
            Actor.DetachChild(held, false, false);
            PosC.ShufflePosition(held, 0.25f, 0.75f, true);
            RotationModule.Component.RandomiseRotation(held);
            GlobalEvents.OnItemDropped?.Invoke(held, -1);
            return true;
        }

        // Empties the hand and returns the actor that was held (-1 when nothing was). With a_convertToGarbage the
        // item's garbage type is spawned: into the hand, or thrown on the floor (then the held item is destroyed here).
        [Restores(HC, "ClearHeldActor")]
        public static int Hold_ClearHeldActor(int a_actorId, bool a_convertToGarbage, bool a_dropGarbageOnFloor) {
            if (!HoldC.Components.TryGetInChildren(a_actorId, out HoldC holdC, out int holderId)) return -1;
            if (holdC.HeldActorId == -1) return -1;
            holdC.PrevHeldActorId = holdC.HeldActorId;
            ItemActorType itemType = Actors.GetActorType(holdC.HeldActorId) as ItemActorType;
            if ((itemType != null && itemType.DontGenerateGarbage) || !a_convertToGarbage || holdC.HeldActorId <= 0) {
                holdC.HeldActorId = -1;
            } else {
                GarbageItemActorType garbageType = null;
                if (holdC.PrevHeldActorId > 0 && ItemModule.Component.Components.TryGet(holdC.PrevHeldActorId, out ItemModule.Component itemC))
                    garbageType = itemC.Source.GarbageActorType;
                if (garbageType == null) {
                    if (!GlobalVariableManager.TryGet(out GlobalVars_Items itemVars)) throw new Exception("Unable to load GlobalVars_Items");
                    garbageType = itemVars.DefaultGarbageItemActorType;
                }
                if (!a_dropGarbageOnFloor) {
                    Actor garbage = Actors.CreateActor(garbageType, a_actorId, true, -1);
                    Actor.AddChild(holderId, Actor.__f_m_id(garbage), true, false, false);
                    holdC.HeldActorId = Actor.__f_m_id(garbage);
                    PosC.SetLocalPosition(Actor.__f_m_id(garbage), Vector3.zero, false);
                } else {
                    PosC heldPosC = PositionModule.Components.Get(holdC.PrevHeldActorId);
                    Actor garbage = Actors.CreateActorWithPosition(garbageType, PosC.__f_m_levelPosition(ref heldPosC), -1, null, "", -1, false, false, false, 0);
                    Actors.DestroyActor(holdC.HeldActorId, false);
                    holdC.HeldActorId = -1;
                    int garbageId = Actor.__f_m_id(garbage);
                    FluxOp_ItemLaunch.From(garbageId, a_actorId, -1, true);
                    PosC.ShufflePosition(garbageId, 0.25f, 0.75f, true);
                    RotationModule.Component.RandomiseRotation(garbageId);
                }
            }
            HoldC.Components.Commit(holdC, true);
            return holdC.PrevHeldActorId;
        }

        // Despite the name native takes the first stored item (the inlined getter is StorageModule.Component.Bottom).
        [Restores(HC, "HoldTopItem")]
        public static void Hold_HoldTopItem(int a_ownerAgent) {
            if (!StorageC.Components.TryGet(a_ownerAgent, out StorageC storageC)) return;
            if (storageC.IsEmpty) return;
            int item = storageC.Bottom;
            HoldC.StoreHeldItem(a_ownerAgent);
            HoldC.HoldActor(a_ownerAgent, item);
        }

        [Restores(HC, "TryGetHeldItem")]
        public static bool Hold_TryGetHeldItem(int a_agent, out int a_heldItem) {
            a_heldItem = -1;
            if (!HoldC.Components.TryGetInChildren(a_agent, out HoldC holdC, out _)) return false;
            a_heldItem = holdC.HeldActorId;
            return holdC.HasHeldActor;
        }

        [Restores(HC, "CanHold")]
        public static bool Hold_CanHold(int a_agent, int a_itemId) =>
            HoldC.Components.TryGetInChildren(a_agent, out HoldC holdC, out _) && holdC.CanHoldActor(a_itemId);

        // ======================= PositionModule =======================

        // Native only touches GetValue<LevelPosition> here (keeps the generic instantiation alive for AOT).
        [Restores(PM, ".cctor")]
        public static void PositionModule_Cctor() {
            default(PosC).GetValue<LevelPosition>("test", default);
        }

        [Restores(PM, ".ctor")]
        public static void PositionModule_Ctor(PositionModule self) => self.Name = "Position";

        [Restores(PM, "ClampInternalOffset")]
        public static Vector3 PositionModule_ClampInternalOffset(Vector3 a_offset) =>
            new Vector3(Mathf.Clamp(a_offset.x, -1f, 1f), a_offset.y, Mathf.Clamp(a_offset.z, -1f, 1f));

        [Restores(PC, "Serialize")]
        public static void Position_Serialize(ref PosC self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(PC, "SerializeChild")]
        public static void Position_SerializeChild(ref PosC self, Serializer a_serializer) =>
            a_serializer.AddChildSerialize(14, ref PosC.__f_m_levelPosition(ref self));

        [Restores(PC, "SetDefaultValues")]
        public static void Position_SetDefaultValues(ref PosC self) { }

        [Restores(PC + "/LevelPosition", "SetDefaultValues")]
        public static void LevelPosition_SetDefaultValues(ref LevelPosition self) { }

        // Offset of a child actor relative to its parent position; children of the actor follow.
        [Restores(PC, "SetLocalPosition")]
        public static void Position_SetLocalPosition(int a_actorId, Vector3 a_localPosition, bool a_updateGrid) {
            if (!Actors.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return;
            ref LevelPosition position = ref PosC.__f_m_levelPosition(ref posC);
            if (LevelPosition.__f_m_localOffsets(ref position) == a_localPosition) return;
            LevelPosition.__f_m_localOffsets(ref position) = a_localPosition;
            LevelPosition.__bf_RawWorldPosition(ref position) = LevelPosition.__f_m_position(ref position) + a_localPosition;
            LevelPosition.__bf_RotatedWorldPosition(ref position) = position.GetRotatedWorldPosition();
            PosC.Components.Commit(posC, true);
            if (a_updateGrid && FootprintModule.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)) {
                var level = LevelPosition.__f_m_level(ref position);
                SingletonManager<GridManager>.Instance.MoveActor(Actor.__f_m_actorType(actor), level, level, a_actorId, ref posC, ref footprintC, false);
            }
            LevelPosition committed = position;
            foreach (int child in Actor.__f_m_children(actor))
                PosC.SetPosition(child, committed, true, false, false);
        }

        [Restores(PC, "ShufflePosition")]
        public static void Position_ShufflePosition(int a_actorId, float a_minSize, float a_maxSize, bool a_ensureSafePosition) {
            PosC posC = PositionModule.Components.Get(a_actorId);
            LevelPosition shuffled = PosC.ShufflePosition(PosC.__f_m_levelPosition(ref posC), a_minSize, a_maxSize, a_ensureSafePosition);
            PosC.SetPosition(a_actorId, shuffled, true, false, false);
        }

        [Restores(PC, "ShufflePosition")]
        public static void Position_ShufflePosition(int a_actorId, LevelPosition a_position, float a_minSize, float a_maxSize, bool a_ensureSafePosition) {
            LevelPosition shuffled = PosC.ShufflePosition(a_position, a_minSize, a_maxSize, a_ensureSafePosition);
            PosC.SetPosition(a_actorId, shuffled, true, false, false);
        }

        // Random point in the ring [a_minSize, a_maxSize] around a_position: on the same pathing island when a safe
        // position is wanted, otherwise anywhere (note: the unsafe variant drops to y = 0 natively).
        [Restores(PC, "ShufflePosition")]
        public static LevelPosition Position_ShufflePosition(LevelPosition a_position, float a_minSize, float a_maxSize, bool a_ensureSafePosition) {
            if (a_ensureSafePosition) {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[(int)LevelPosition.__f_m_level(ref a_position)];
                if (grid.GetRandomPosWithSamePathingIslandInRadius(a_position, a_minSize, a_maxSize, out LevelPosition safe)) return safe;
                return a_position;
            }
            Vector2 direction = UnityEngine.Random.insideUnitCircle;
            direction = direction.normalized;
            float distance = Rando.global.NextFloat(a_minSize, a_maxSize);
            Vector3 world = a_position.WorldPosition;
            return new LevelPosition(new Vector3(distance * direction.x + world.x, 0f, world.z + distance * direction.y),
                LevelPosition.__f_m_level(ref a_position));
        }

        // Random point at [a_minSize, a_maxSize] from a_position, a_heading turned by a random angle of the arc
        // (a_ensureSafePosition is not read by native).
        [Restores(PC, "ShufflePositionInArc")]
        public static LevelPosition Position_ShufflePositionInArc(LevelPosition a_position, float a_minSize, float a_maxSize, Vector3 a_heading,
            float a_startAngle, float a_minAngle, float a_maxAngle, bool a_ensureSafePosition) {
            float distance = Rando.global.NextFloat(a_minSize, a_maxSize);
            float angle = Rando.global.NextFloat(a_minAngle, a_maxAngle);
            angle = (angle + (a_startAngle - (a_maxAngle - a_minAngle) * 0.5f)) * Mathf.Deg2Rad;
            float sin = Mathf.Sin(angle);
            float cos = Mathf.Cos(angle);
            float headingX = cos * a_heading.x - sin * a_heading.y;
            float headingZ = cos * a_heading.y + sin * a_heading.x;
            Vector3 world = a_position.WorldPosition;
            return new LevelPosition(new Vector3(headingX * distance + world.x, distance * 0f + world.y, headingZ * distance + world.z),
                LevelPosition.__f_m_level(ref a_position));
        }

        // Logic-variable lookup by name; only LevelPosition values are registered ("LevelPosition" -> the position).
        [Restores(PC, "GetValue")]
        public static T Position_GetValue<T>(ref PosC self, string a_command, T a_default) {
            if ((object)a_default is LevelPosition) {
                ref var table = ref PosC.__f_GetValue_LevelPosition();
                // approx: the restored Component .cctor (RestoredCollections.Position_Cctor) skips this table, so it is
                // built here on first use with the single entry the native .cctor registers.
                table ??= new Dictionary<string, IActorComponent.ComponentValueDelegate<LevelPosition, PosC>> {
                    { "LevelPosition", a_component => PosC.__f_m_levelPosition(ref a_component) }
                };
                if (table.TryGetValue(a_command, out var getter)) {
                    object value = getter(self);
                    if (value is T typed) return typed;
                }
            }
            return a_default;
        }
    }
}
