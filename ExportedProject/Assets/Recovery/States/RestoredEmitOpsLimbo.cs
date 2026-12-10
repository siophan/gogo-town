using System;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Common;
using Core.Data;
using Core.GFX;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Serialization;
using Core.Visuals;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Common.Sorting static comparers and Core.Actors.Components.LimboComponent (hides actors on the limbo level and
    // brings them back), translated from isil-annotated/Sorting*.txt and LimboComponent.txt (+ objdis of SendToLimbo).
    public static class RestoredEmitOpsLimbo {
        // ---------------- Sorting ----------------

        // Compare_ActorTypeName: ordinal by actor type name; equal names of two treasures sort by range size, larger first.
        [Restores("Core.Common.Sorting", ".cctor")]
        public static void Sorting_Cctor() {
            Sorting.Compare_ActorTypeName = (Actor a_x, Actor a_y) => {
                string nameX = Actor.__f_m_actorType(a_x).m_threadSafeName;
                string nameY = Actor.__f_m_actorType(a_y).m_threadSafeName;
                if ((object)nameX != nameY) {
                    int result = string.CompareOrdinal(nameX, nameY);
                    if (result != 0) return result;
                }
                if (!(Actor.__f_m_actorType(a_x) is TreasureActorType) || !(Actor.__f_m_actorType(a_y) is TreasureActorType)) return 0;
                if (!TreasureVariableRangeModule.Component.Components.TryGet(a_x.Id, out TreasureVariableRangeModule.Component rangeX)) return 0;
                if (!TreasureVariableRangeModule.Component.Components.TryGet(a_y.Id, out TreasureVariableRangeModule.Component rangeY)) return 0;
                if (rangeY.Size < rangeX.Size) return -1;
                return rangeY.Size > rangeX.Size ? 1 : 0;
            };
        }

        // ---------------- LimboComponent plumbing ----------------
        const string L = "Core.Actors.Components.LimboComponent";

        [Restores(L, "Add")]
        public static void Limbo_Add(ref LimboComponent self, int a_actorId, bool a_replaceIfExists) =>
            LimboComponent.Components.Add(a_actorId, self, a_replaceIfExists, true);

        [Restores(L, "Commit")]
        public static void Limbo_Commit(ref LimboComponent self, bool a_triggerChangeEvent) =>
            LimboComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(L, "TryGetInChildren")]
        public static bool Limbo_TryGetInChildren(ref LimboComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = LimboComponent.Components.TryGetInChildren(a_parentId, out LimboComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(L, "Dispose")]
        public static void Limbo_Dispose(ref LimboComponent self) => self.Commit(true);

        [Restores(L, "Serialize")]
        public static void Limbo_Serialize(ref LimboComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(L, "SerializeChild")]
        public static void Limbo_SerializeChild(ref LimboComponent self, Serializer a_serializer) =>
            a_serializer.AddChildSerialize(47, ref self.SourcePosition);

        [Restores(L, "SetDefaultValues")]
        public static void Limbo_SetDefaultValues(ref LimboComponent self) { }

        // ---------------- limbo ----------------

        // Inlined LevelPosition(Vector3, Vector3, Level) constructor.
        static LevelPosition MakeLevelPosition(Vector3 a_position, Vector3 a_localOffsets, LevelData.Level a_level) {
            LevelPosition pos = default;
            LevelPosition.__f_m_position(ref pos) = a_position;
            LevelPosition.__f_m_localOffsets(ref pos) = a_localOffsets;
            LevelPosition.__f_m_localOffsetRotation(ref pos) = 0;
            LevelPosition.__f_m_level(ref pos) = a_level;
            LevelPosition.__bf_RawWorldPosition(ref pos) = a_position + a_localOffsets;
            LevelPosition.__bf_RotatedWorldPosition(ref pos) = a_position + a_localOffsets;
            return pos;
        }

        // Remembers the current position in a LimboComponent and moves the actor to (1,1,1) on the limbo level.
        [Restores(L, "SendToLimbo")]
        public static void SendToLimbo(int a_actorId, bool a_triggerEffect) {
            if (LimboComponent.Components.Has(a_actorId)) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            if (a_triggerEffect)
                PFXHelper.TriggerAtActorPosition(GlobalVars.Get<GlobalVars_FX>().GenericAppearFX, a_actorId, Vector3.zero, null);
            LimboComponent limbo = new LimboComponent { SourcePosition = PositionModule.Component.__f_m_levelPosition(ref posC) };
            limbo.Add(a_actorId, false);
            LevelPosition target = MakeLevelPosition(Vector3.one, Vector3.zero, GridManager.__bf_Limbo(SingletonManager<GridManager>.Instance));
            PositionModule.Component.SetPosition(a_actorId, target, true, false, false);
        }

        [Restores(L, "ReturnFromLimbo")]
        public static void ReturnFromLimbo(int a_actorId, bool a_bypassPositionSet) {
            if (!LimboComponent.Components.TryGet(a_actorId, out LimboComponent limbo)) return;
            if (!a_bypassPositionSet)
                PositionModule.Component.SetPosition(a_actorId, limbo.SourcePosition, true, false, false);
            LimboComponent.Components.Remove(a_actorId, true);
        }

        [Restores(L, "ReturnFromLimbo")]
        public static void ReturnFromLimbo(int a_actorId, LevelPosition a_targetPosition, bool a_triggerEffect) {
            if (!LimboComponent.Components.TryGet(a_actorId, out LimboComponent _)) return;
            PositionModule.Component.SetPosition(a_actorId, a_targetPosition, true, false, false);
            LimboComponent.Components.Remove(a_actorId, true);
            if (!a_triggerEffect) return;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref a_targetPosition).LevelIndex];
            if (grid == null) return;
            PFXHelper.TriggerAtGridPosition(GlobalVars.Get<GlobalVars_FX>().GenericAppearFX, grid, a_targetPosition.WorldPosition, true);
        }
    }
}
