using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Common;
using Core.Conditions;
using Core.Conditions.Logic;
using Core.Grids;
using Core.Items;
using Core.Managers;
using Core.NPC;
using Core.Produce;
using Unity.Profiling;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/Condition_{PropPlaced,StorageState,ActorIsWearing}.txt.
    public static class R7ConditionsLogicE
    {
        const string L = "Core.Conditions.Logic.";

        // ---------------------------------------------------------------- PropPlaced
        const string PP = L + "Condition_PropPlaced";

        [Restores(PP, "EvaluateInternal")]
        public static bool PropPlaced_Eval(Condition_PropPlaced self, State a_stateData)
        {
            using (Condition_PropPlaced.__f_s_marker().Auto())
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> counted))
            {
                int count = 0;
                PropActorType[] types = Condition_PropPlaced.__f_m_actors(self);
                for (int t = 0; t < types.Length; t++)
                {
                    if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(types[t], out HashSet<int> ids))
                        continue;
                    foreach (int id in ids)
                    {
                        if (!counted.Add(id))
                            continue;
                        ZonedPropActorType[] zones = Condition_PropPlaced.__f_m_zones(self);
                        if (!Condition_PropPlaced.__f_m_countStaticActors(self) && zones != null && zones.Length == 0)
                        {
                            count++;
                            continue;
                        }
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor))
                            continue;
                        zones = Condition_PropPlaced.__f_m_zones(self);
                        if (zones != null && zones.Length > 0)
                        {
                            // Actor.Zones, inlined natively.
                            if (Actor.__f_m_zonesDirty(actor))
                                actor.RefreshZones(true);
                            if (!PropPlaced_IsInZone(zones, Actor.__f_m_zones(actor)))
                                continue;
                        }
                        if (!Condition_PropPlaced.__f_m_countStaticActors(self))
                        {
                            // UID.IsValid on the actor's static UID, inlined natively.
                            if (Actor.__f_m_staticUID(actor).IsValid())
                                continue;
                        }
                        count++;
                    }
                }
                return self.Comparison.Evaluate(count);
            }
        }

        [Restores(PP, "IsInZone")]
        public static bool PropPlaced_IsInZone(ZonedPropActorType[] a_zones, HashSet<int> a_actorZones)
        {
            foreach (int zoneId in a_actorZones)
            {
                if (SingletonManager<ActorManager>.Instance.GetActorType(zoneId) is ZonedPropActorType zone && a_zones.Contains(zone))
                    return true;
            }
            return false;
        }

        [Restores(PP, ".ctor")]
        public static void PropPlaced_Ctor(Condition_PropPlaced self) { }

        [Restores(PP, ".cctor")]
        public static void PropPlaced_Cctor() => Condition_PropPlaced.__f_s_marker() = new ProfilerMarker("Condition_PropPlaced");

        // ---------------------------------------------------------------- StorageState
        const string SS = L + "Condition_StorageState";

        [Restores(SS, "EvaluateInternal")]
        public static bool StorageState_Eval(Condition_StorageState self, int a_target, State a_stateData)
        {
            if (!StorageModule.Component.Components.TryGetInChildren(a_target, out StorageModule.Component storageC, out int _))
                return false;
            switch (self.State)
            {
                case Condition_StorageState.EState.EMPTY:
                {
                    // ItemStorage.Count, inlined natively.
                    var items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
                    int count = items != null ? items.Count : 0;
                    return count == 0;
                }
                case Condition_StorageState.EState.HAS_ITEM:
                {
                    var items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
                    int count = items != null ? items.Count : 0;
                    return count != 0;
                }
                case Condition_StorageState.EState.FULL:
                    return storageC.IsFull;
                case Condition_StorageState.EState.CAN_STORE_ITEM:
                    return storageC.CanAdd(self.ItemToStore, out StorageModule.Component.EAddStatus _, true);
                case Condition_StorageState.EState.CAN_STORE_OUTPUT:
                    return StorageState_CanStoreOutput(ref storageC, a_target, a_stateData);
                default:
                    return false;
            }
        }

        // Body of the CAN_STORE_OUTPUT case (inline in native EvaluateInternal).
        static bool StorageState_CanStoreOutput(ref StorageModule.Component storageC, int a_target, State a_stateData)
        {
            if (storageC.IsFull)
                return false;
            int owner = a_stateData.Owner;
            if (StorageModule.Component.Components.TryGet(owner, out StorageModule.Component ownerStorageC))
            {
                using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> allowed))
                {
                    ownerStorageC.TryGetAllowedItems(ref allowed, out bool _, true);
                    foreach (ItemActorType item in allowed)
                    {
                        if (storageC.CanAdd(item, out StorageModule.Component.EAddStatus _, true))
                            return true;
                    }
                }
            }
            if (ForageModule.Component.Components.TryGet(a_stateData.Owner, out ForageModule.Component forageC))
            {
                using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> outputs))
                {
                    ForageModule.__f_m_forageProduce(forageC.Source).GetAllPotentialOutputs(a_target, ref outputs);
                    foreach (IProduce produce in outputs)
                    {
                        if (!(produce is ItemActorType item))
                            continue;
                        if (storageC.CanAdd(item, out StorageModule.Component.EAddStatus _, true))
                            return true;
                    }
                }
            }
            if (!GrowModule.Component.Components.TryGet(a_stateData.Owner, out GrowModule.Component growC))
                return false;
            if (growC.NumSpawned - growC.NumHarvested <= 0)
                return false;
            foreach (KeyValuePair<int, GrowModule.Component.SpawnedItem> pair in growC.SpawnedActors)
            {
                GrowModule.Component.SpawnedItem spawned = pair.Value;
                if (spawned == null)
                    continue;
                if (spawned.Type != GrowModule.Component.SpawnedItem.EType.Spawned)
                    continue;
                if (storageC.CanAdd(spawned.Item, out StorageModule.Component.EAddStatus _, true))
                    return true;
            }
            return false;
        }

        [Restores(SS, ".ctor")]
        public static void StorageState_Ctor(Condition_StorageState self) { }

        // ---------------------------------------------------------------- ActorIsWearing
        const string AW = L + "Condition_ActorIsWearing";

        [Restores(AW, "EvaluateInternal")]
        public static bool ActorIsWearing_Eval(Condition_ActorIsWearing self, int a_target, State a_stateData)
        {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_target, out NPCDefinitionModule.Component defC))
                return false;
            if (NPCDefinitionModule.Component.__f_m_customClothing(ref defC) == null)
                return false;
            Condition_ActorIsWearing.ECheck check = Condition_ActorIsWearing.__f_m_checkType(self);
            bool valid;
            bool isSet;
            bool result;
            // IsValid / TryEarlyOut are inlined natively for every slot.
            valid = ActorIsWearing_IsValidClothing(Condition_ActorIsWearing.__f_m_facialFeatures(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_facialFeatures, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidClothing(Condition_ActorIsWearing.__f_m_torso(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_torso, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidClothing(Condition_ActorIsWearing.__f_m_legs(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_legs, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidHat(self, Condition_ActorIsWearing.__f_m_hat(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_hat, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidClothing(Condition_ActorIsWearing.__f_m_faceAccessory(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_faceAccessory, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidHair(self, Condition_ActorIsWearing.__f_m_hair(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_hair, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidClothing(Condition_ActorIsWearing.__f_m_facialHair(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_facialHair, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            valid = ActorIsWearing_IsValidClothing(Condition_ActorIsWearing.__f_m_backpack(self), NPCDefinitionModule.Component.__f_m_customClothing(ref defC).m_backpack, out isSet);
            if (ActorIsWearing_TryEarlyOut(check, valid, isSet, out result)) return result;
            return Condition_ActorIsWearing.__f_m_checkType(self) == Condition_ActorIsWearing.ECheck.ALL && valid;
        }

        [Restores(AW, "TryEarlyOut")]
        public static bool ActorIsWearing_TryEarlyOut(Condition_ActorIsWearing.ECheck a_check, bool a_value, bool a_isSet, out bool a_result)
        {
            if (!a_isSet)
            {
                a_result = false;
                return false;
            }
            if (a_check == Condition_ActorIsWearing.ECheck.ANY && a_value)
            {
                a_result = true;
                return true;
            }
            if (a_check != Condition_ActorIsWearing.ECheck.ALL || a_value)
            {
                a_result = false;
                return false;
            }
            a_result = a_value;
            return true;
        }

        [Restores(AW, "IsValid")]
        public static bool ActorIsWearing_IsValidHat(Condition_ActorIsWearing self, OverrideValue<ItemTemplateHat[]> a_toCheck, ItemTemplateClothing[] a_values, out bool a_isSet)
        {
            a_isSet = false;
            if (!a_toCheck.Override)
                return true;
            ItemTemplateHat[] toCheck = OverrideValue<ItemTemplateHat[]>.__f_m_value(ref a_toCheck);
            if (toCheck.Length != 0)
            {
                if (a_values == null || a_values.Length == 0)
                    return false;
            }
            else if (a_values.Length == 0)
            {
                return true;
            }
            a_isSet = true;
            for (int i = 0; i < toCheck.Length; i++)
            {
                if (a_values.Contains<ItemTemplateClothing>(toCheck[i]))
                    return true;
            }
            return false;
        }

        [Restores(AW, "IsValid")]
        public static bool ActorIsWearing_IsValidHair(Condition_ActorIsWearing self, OverrideValue<ItemTemplateHair[]> a_toCheck, ItemTemplateHair[] a_values, out bool a_isSet)
        {
            a_isSet = false;
            if (!a_toCheck.Override)
                return true;
            ItemTemplateHair[] toCheck = OverrideValue<ItemTemplateHair[]>.__f_m_value(ref a_toCheck);
            if (toCheck.Length == 0 && a_values.Length == 0)
                return true;
            a_isSet = true;
            for (int i = 0; i < toCheck.Length; i++)
            {
                if (a_values.Contains(toCheck[i]))
                    return true;
            }
            return false;
        }

        [Restores(AW, "IsValid")]
        public static bool ActorIsWearing_IsValidClothing(OverrideValue<ItemTemplateClothing[]> a_toCheck, ItemTemplateClothing[] a_values, out bool a_isSet)
        {
            a_isSet = false;
            if (!a_toCheck.Override)
                return true;
            ItemTemplateClothing[] toCheck = OverrideValue<ItemTemplateClothing[]>.__f_m_value(ref a_toCheck);
            if (toCheck.Length == 0 && a_values.Length == 0)
                return true;
            a_isSet = true;
            for (int i = 0; i < toCheck.Length; i++)
            {
                if (a_values.Contains(toCheck[i]))
                    return true;
            }
            return false;
        }

        [Restores(AW, ".ctor")]
        public static void ActorIsWearing_Ctor(Condition_ActorIsWearing self) { }

        // ---------------------------------------------------------------- IsOnTerrain
        const string OT = L + "Condition_IsOnTerrain";

        // Grid lookups (GridHelper world/index conversions) are inlined natively; the float clamps below copy them.
        [Restores(OT, "EvaluateInternal")]
        public static bool IsOnTerrain_Eval(Condition_IsOnTerrain self, int a_target, State a_stateData)
        {
            if (!FootprintModule.Component.Components.TryGet(a_target, out FootprintModule.Component footprintC))
                return false;
            if (!PositionModule.Component.Components.TryGet(a_target, out PositionModule.Component posC))
                return false;
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null)
                return false;
            UnityEngine.Vector3 worldPos = levelPos.WorldPosition;
            float x = worldPos.x;
            float maxX = grid.Width - 1;
            if (0f > x) x = 0f;
            else if (x > maxX) x = maxX;
            float z = worldPos.z;
            float maxZ = grid.Height - 1;
            if (0f > z) z = 0f;
            else if (z > maxZ) z = maxZ;
            int index = (int)z * grid.Width + (int)x;
            if (index < 0 || index >= grid.TotalCells)
                return false;
            if (index >= grid.TotalCells)
                return false;
            int cellZ = UnityEngine.Mathf.FloorToInt((float)index / grid.Width);
            int cellX = index - cellZ * grid.Width;
            List<UnityEngine.Vector2Int> footprint = footprintC.Footprint;
            foreach (UnityEngine.Vector2Int offset in footprint)
            {
                float fx = cellX + offset.x;
                float fz = cellZ + offset.y;
                float limitX = grid.Width - 1;
                if (0f > fx) fx = 0f;
                else if (fx > limitX) fx = limitX;
                float limitZ = grid.Height - 1;
                if (0f > fz) fz = 0f;
                else if (fz > limitZ) fz = limitZ;
                int cellIndex = (int)fz * grid.Width + (int)fx;
                if (cellIndex < 0 || cellIndex >= grid.TotalCells)
                    continue;
                if (!grid.TryGetCellAtIndex(cellIndex, out Core.Grids.GridCell cell))
                    continue;
                bool contained = self.TerrainTypes.Contains(cell.Terrain);
                if (contained)
                {
                    if (self.FootprintCheckType == Condition_IsOnTerrain.CheckType.ANY)
                        return true;
                    if (self.FootprintCheckType == Condition_IsOnTerrain.CheckType.NONE)
                        return false;
                }
                else if (self.FootprintCheckType == Condition_IsOnTerrain.CheckType.ALL)
                {
                    return false;
                }
            }
            return self.FootprintCheckType == Condition_IsOnTerrain.CheckType.ALL;
        }
    }
}
