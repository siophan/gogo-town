using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Attributes;
using Core.Calendar;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Guide;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Sandbox;
using Core.Stats;
using Core.Story;
using Core.TechTree.Package;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using ItemData = Core.Actors.Categories.ActorCategoryCollection_Items.Data;
using ItemTier = Core.Actors.Categories.ActorCategoryCollection_Items.Tier;
using SlotData = Core.GameData.Data.GameData_SlotUnlocks.Data;
using EmitC = Core.Actors.GridEmit.GridEmitModuleProvider.Component;

namespace GGT.Recovery.States
{
    // Native: ActorCategoryCollection_Items(_NestedType_Data/_Tier).txt
    public static class RestoredMisc4Items
    {
        const string Items = "Core.Actors.Categories.ActorCategoryCollection_Items";

        static class TableField<T> where T : new()
        {
            internal static readonly FieldInfo Data = typeof(Table<T>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        // approx: Table<T>.Data (return m_data) is a stub in DWC.Core.Attributes.dll, which is not publicized; read the field
        static T[] TableData<T>(Table<T> a_table) where T : new()
        {
            if (a_table == null) throw new NullReferenceException();
            return (T[])TableField<T>.Data.GetValue(a_table);
        }

        [Restores(Items, ".ctor")]
        public static void Items_Ctor(ActorCategoryCollection_Items self) { }

        [Restores(Items + "/Tier", ".ctor")]
        public static void Tier_Ctor(ItemTier self) { }

        [Restores(Items + "/Data", ".ctor")]
        public static void Data_Ctor(ItemData self) { }

        // Tier index is clamped; a tier without values (or no tiers at all) falls back to the category's own table.
        [Restores(Items + "/Data", "GetOnConsumeValues")]
        public static StatValueCollection.ApplyValue[] Data_GetOnConsumeValues(ItemData self, int a_tier)
        {
            ItemTier[] tiers = self.Tiers;
            if (tiers.Length == 0) return TableData(ItemData.__f_OnConsumeValues(self));
            int index = a_tier < 0 ? 0 : (a_tier > tiers.Length - 1 ? tiers.Length - 1 : a_tier);
            if (TableData(tiers[index].OnConsumeValues).Length == 0) return TableData(ItemData.__f_OnConsumeValues(self));
            return TableData(self.Tiers[index].OnConsumeValues);
        }

        [Restores(Items + "/Data", "GetConsumeAction")]
        public static VariableGroupSO Data_GetConsumeAction(ItemData self, int a_agentId, bool a_isPost)
        {
            bool isPlayer = a_agentId >= 1 && a_agentId <= 4;
            if (!a_isPost)
            {
                VariableGroupSO action = ItemData.__f_ConsumeAction(self);
                if (isPlayer) return ItemData.__f_PlayerOverrideConsumeAction(self).GetOrElse(action);
                return action;
            }
            VariableGroupSO post = ItemData.__f_PostConsumeAction(self);
            if (isPlayer) return ItemData.__f_PlayerOverridePostConsumeAction(self).GetOrElse(post);
            return post;
        }
    }

    // Native: GameData_SlotUnlocks(_NestedType_Data).txt
    public static class RestoredMisc4SlotUnlocks
    {
        const string Slots = "Core.GameData.Data.GameData_SlotUnlocks";

        [Restores(Slots + "/Data", ".ctor")]
        public static void Data_Ctor(SlotData self) { }

        [Restores(Slots + "/Data", "FromContents")]
        public static SlotData Data_FromContents(PackageContents_Slots a_slot)
        {
            SlotData data = new SlotData();
            data.Prop = a_slot.Prop;
            data.SlotType = a_slot.SlotType;
            return data;
        }

        [Restores(Slots + "/Data", "FromValues")]
        public static SlotData Data_FromValues(PropActorType a_propActorType, OwnerSlotDef a_ownerSlotDef)
        {
            SlotData data = new SlotData();
            data.Prop = a_propActorType;
            data.SlotType = a_ownerSlotDef;
            return data;
        }

        [Restores(Slots + "/Data", "IsMatch")]
        public static bool Data_IsMatch(SlotData self, ActorType a_type, OwnerSlotDef a_def)
        {
            if (!(self.Prop == a_type)) return false;
            return self.SlotType == a_def;
        }

        // A slot flagged Locked on the module is locked while more locked slots of its definition precede (and include)
        // it than there are unlocks for this prop type + definition.
        [Restores(Slots, "IsSlotLocked")]
        public static bool IsSlotLocked(GameData_SlotUnlocks self, int a_actorId, int a_guid, OwnerModule a_sourceData)
        {
            ActorType type = ActorManager.Instance.GetActorType(a_actorId);
            if (type == null) return true;
            OwnerModule.OwnerSlot slot = a_sourceData.GetSlot(a_guid);
            OwnerSlotDef def = slot.Definition;
            if (def.LockAllSlotsIfFlagSet && StoryManager.Instance.IsFlagActive(def.LockAllSlotsFlag)) return true;
            if (SandboxModeHelper.IsSandboxMode) return false;
            int unlockCount = self.GetUnlockCount(type, def);
            int lockedCount = 0;
            for (int i = 0; i < a_sourceData.AssignableSlots.Length; i++)
            {
                OwnerModule.OwnerSlot other = a_sourceData.AssignableSlots[i];
                if (other.Definition == def && other.Locked)
                {
                    lockedCount++;
                    if (other.GUID == a_guid) return lockedCount > unlockCount;
                }
            }
            return false;
        }

        [Restores(Slots, "GetUnlockCount")]
        public static int GetUnlockCount(GameData_SlotUnlocks self, ActorType a_type, OwnerSlotDef a_def)
        {
            int count = 0;
            foreach (SlotData data in GameData_SlotUnlocks.__f_m_unlocks(self))
                if (data.IsMatch(a_type, a_def))
                    count++;
            return count;
        }

        [Restores(Slots, "NETWORKEVENT_OnInformNetworkSlotUnlocked")]
        public static void NETWORKEVENT_OnInformNetworkSlotUnlocked(GameData_SlotUnlocks self, PropActorType a_propActorType, OwnerSlotDef a_ownerSlotDef)
        {
            if (!NetworkState.IsOnlineCoopClient) return;
            GameData_SlotUnlocks.__f_m_unlocks(self).Add(SlotData.FromValues(a_propActorType, a_ownerSlotDef));
        }

        [Restores(Slots, "AddUnlock")]
        public static void AddUnlock(GameData_SlotUnlocks self, PackageContents_Slots a_package)
        {
            GameData_SlotUnlocks.__f_m_unlocks(self).Add(SlotData.FromContents(a_package));
            if (!NetworkState.IsHostMachine) return;
            NetworkCallback<PropActorType, OwnerSlotDef> inform = GameData_SlotUnlocks.__f_InformNetworkSlotUnlocked(self);
            if (inform == null) return;
            inform.Invoke(a_package.Prop, a_package.SlotType);
        }
    }

    // Native: GameDataManager.txt (the two UnlockGuideEntry overloads)
    public static class RestoredMisc4Guide
    {
        const string GDM = "Core.GameData.GameDataManager";

        [Restores(GDM, "UnlockGuideEntry")]
        public static bool UnlockGuideEntry(GameDataManager self, string a_currentTokenValue) =>
            self.m_guideInstance.Source.Unlock(a_currentTokenValue, ref self.m_guideInstance);

        [Restores(GDM, "UnlockGuideEntry")]
        public static bool UnlockGuideEntryRef(GameDataManager self, UIDCollectionBase<GuideCollection.GuideEntry>.Ref a_ref)
        {
            if (self.m_guideInstance.Source.GUID == a_ref.CollectionId)
                return self.m_guideInstance.Source.Unlock(a_ref.ItemId, ref self.m_guideInstance, false);
            return false;
        }
    }

    // Native: GridEmitModuleProvider(_NestedType_Component).txt, GridEmissionData.txt
    public static class RestoredMisc4GridEmit
    {
        const string Provider = "Core.Actors.GridEmit.GridEmitModuleProvider";
        const string Component = "Core.Actors.GridEmit.GridEmitModuleProvider/Component";
        const string EmissionData = "Core.Actors.GridEmit.GridEmissionData";

        // ---------------------------------------------------------------- GridEmissionData (leaf used by the component)

        [Restores(EmissionData, ".ctor")]
        public static void Data_Ctor(ref GridEmissionData self, GridEmissionSO a_emission, bool a_isStatic)
        {
            self.ID = a_emission.GUID;
            self.LastTrigger = new Dictionary<int, double>();
            self.ExecutionCount = new Dictionary<int, int>();
            TimeCounter life = default;
            life.SetTimeRemaining(a_emission.Conditions.Lifetime);
            self.IsStatic = a_isStatic;
            self.Life = life;
        }

        [Restores(EmissionData, "get_TotalExecutions")]
        public static int Data_TotalExecutions(ref GridEmissionData self) => self.ExecutionCount.TallyTotal(true);

        [Restores(EmissionData, "OnSuccess")]
        public static void Data_OnSuccess(ref GridEmissionData self, int a_actorId, CalendarTime a_time)
        {
            self.LastTrigger[a_actorId] = a_time.GetTotalTimeInMinutes(CalendarManager.Instance.Data);
            if (!self.ExecutionCount.ContainsKey(a_actorId))
                self.ExecutionCount[a_actorId] = 0;
            self.ExecutionCount[a_actorId] = self.ExecutionCount[a_actorId] + 1;
        }

        [Restores(EmissionData, "Tick")]
        public static bool Data_Tick(ref GridEmissionData self, CalendarTime a_time) => self.Life.TryTick(a_time);

        [Restores(EmissionData, "SetDefaultValues")]
        public static void Data_SetDefaultValues(ref GridEmissionData self) { }

        // ---------------------------------------------------------------- PlayerManager leaf (used by AddEmission)

        [Restores("Core.Player.PlayerManager", "IsPlayerOrUsedByPlayer")]
        public static bool IsPlayerOrUsedByPlayer(int a_agentId)
        {
            if (a_agentId >= 1 && a_agentId <= 4) return true;
            if (VehicleModule.Component.Components.TryGet(a_agentId, out VehicleModule.Component vehicle)
                && vehicle.DriverActorId >= 1 && vehicle.DriverActorId <= 4)
                return true;
            if (ToolModule.Component.Components.TryGet(a_agentId, out ToolModule.Component tool)
                && tool.InteractorId >= 1 && tool.InteractorId <= 4)
                return true;
            return false;
        }

        // ---------------------------------------------------------------- GridEmitModuleProvider

        [Restores(Provider, "HasEmission")]
        public static bool Provider_HasEmission(GridEmitModuleProvider self, UID a_id)
        {
            foreach (GridEmissionSO emission in self.EmissionData)
                if (emission.GUID == a_id)
                    return true;
            return false;
        }

        // ---------------------------------------------------------------- Component

        [Restores(Component, "SetDefaultValues")]
        public static void SetDefaultValues(ref EmitC self) { }

        [Restores(Component, "GetActiveEmission")]
        public static GridEmissionSO GetActiveEmission(ref EmitC self, UID a_uid)
        {
            foreach (GridEmissionSO emission in self.ActiveEmissions)
                if (emission.GUID == a_uid)
                    return emission;
            throw new Exception(string.Format("Unable to find emission with uid: {0} on {1}", a_uid, self.ActorId));
        }

        [Restores(Component, "RemoveActiveEmission")]
        public static void RemoveActiveEmission(ref EmitC self, UID a_uid)
        {
            for (int i = self.ActiveEmissions.Count - 1; i >= 0; i--)
                if (self.ActiveEmissions[i].GUID == a_uid)
                    self.ActiveEmissions.RemoveAt(i);
        }

        [Restores(Component, "HasEmission")]
        public static bool HasEmission(ref EmitC self, GridEmissionSO a_emission)
        {
            if (self.ActiveEmissions == null) return false;
            return self.ActiveEmissions.Contains(a_emission);
        }

        [Restores(Component, "AddEmission")]
        public static bool AddEmission(ref EmitC self, GridEmissionSO a_emission, bool a_isStatic)
        {
            if (a_emission.OnlyPlayerCanEmit && !PlayerManager.IsPlayerOrUsedByPlayer(self.ActorId)) return false;
            if (self.ActiveEmissions == null)
                self.ActiveEmissions = new List<GridEmissionSO>();
            else if (self.ActiveEmissions.Contains(a_emission))
                return false;
            self.ActiveEmissions.Add(a_emission);
            if (self.ActiveEmissionData == null)
                self.ActiveEmissionData = new Dictionary<UID, GridEmissionData>();
            self.ActiveEmissionData.Add(a_emission.GUID, new GridEmissionData(a_emission, a_isStatic));
            if (self.CompletedEmissions != null && self.CompletedEmissions.Contains(a_emission.GUID))
                self.CompletedEmissions.Remove(a_emission.GUID);
            return true;
        }

        [Restores(Component, "OnSuccess")]
        public static void OnSuccess(ref EmitC self, int a_actorId, GridEmissionSO a_emission, CalendarTime a_time)
        {
            if (self.ActiveEmissionData == null)
                self.ActiveEmissionData = new Dictionary<UID, GridEmissionData>();
            if (!self.ActiveEmissionData.TryGetValue(a_emission.GUID, out GridEmissionData data))
                throw new Exception("Er, missing emissions data");
            data.OnSuccess(a_actorId, a_time);
            self.ActiveEmissionData[a_emission.GUID] = data;
        }

        [Restores(Component, "CompleteEmission")]
        public static bool CompleteEmission(ref EmitC self, GridEmissionSO a_emission)
        {
            if (a_emission == null) return false;
            if (self.ActiveEmissionData == null) return false;
            if (!self.ActiveEmissions.Contains(a_emission)) return false;
            if (self.CompletedEmissions == null)
                self.CompletedEmissions = new HashSet<UID>();
            self.CompletedEmissions.Add(a_emission.GUID);
            self.ActiveEmissions.Remove(a_emission);
            self.ActiveEmissionData.Remove(a_emission.GUID);
            return true;
        }

        [Restores(Component, "TickEmission")]
        public static bool TickEmission(ref EmitC self, GridEmissionSO a_emission, CalendarTime a_time)
        {
            if (a_emission.Conditions.Lifetime <= 0) return false;
            GridEmissionData data = self.ActiveEmissionData[a_emission.GUID];
            bool ticked = data.Life.TryTick(a_time);
            self.ActiveEmissionData[a_emission.GUID] = data;
            return ticked;
        }

        [Restores(Component, "CanExecute")]
        public static bool CanExecute(ref EmitC self, int a_targetId, GridEmissionSO a_emission, CalendarTime a_time)
        {
            if (self.IsComplete(a_emission, a_time)) return false;
            GridEmissionData data = self.ActiveEmissionData[a_emission.GUID];
            if (a_emission.Conditions.MaximumExecutionsPerTarget > 0
                && data.ExecutionCount.TryGetValue(a_targetId, out int count)
                && count >= a_emission.Conditions.MaximumExecutionsPerTarget)
                return false;
            if (a_emission.Conditions.TargetCooldown > 0
                && data.LastTrigger.TryGetValue(a_targetId, out double last))
            {
                int cooldown = a_emission.Conditions.TargetCooldown;
                if ((double)cooldown + last > (double)a_time.GetTotalTimeInMinutes(CalendarManager.Instance.Data))
                    return false;
            }
            return true;
        }

        [Restores(Component, "IsComplete")]
        public static bool IsComplete(ref EmitC self, GridEmissionSO a_emission, CalendarTime a_time)
        {
            GridEmissionData data = self.ActiveEmissionData[a_emission.GUID];
            bool lifeComplete = a_emission.Conditions.Lifetime > 0 && data.Life.IsComplete(a_time);
            bool executionsComplete = a_emission.Conditions.MaximumExecutions > 0
                && data.ExecutionCount.TallyTotal(true) >= a_emission.Conditions.MaximumExecutions;
            return executionsComplete | lifeComplete;
        }

        [Restores(Component, "AreAllComplete")]
        public static bool AreAllComplete(ref EmitC self) => self.ActiveEmissions.Count == 0;
    }
}
