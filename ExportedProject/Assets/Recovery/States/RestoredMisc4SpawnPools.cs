using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Schedules;
using Core.Actors.Wander;
using Core.Assets;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Conditions;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.RNG;
using Core.Spawning;
using Core.Spawning.Pools;
using Core.Trader;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using RNG;
using UnityEngine;
using TraderPoolData = Core.Spawning.Pools.SpawnPool_Traders.Data;
using VipPoolData = Core.Spawning.Pools.SpawnPool_VIP.Data;

namespace GGT.Recovery.States
{
    // Native: SpawnPool_NPCDef.txt, SpawnPool_Solo.txt, SpawnPool_Traders(_NestedType_Data).txt,
    // SpawnPool_VIP(_NestedType_Data).txt, ChosenSpawnable.txt
    public static class RestoredMisc4SpawnPools
    {
        const string NPCDef = "Core.Spawning.Pools.SpawnPool_NPCDef";
        const string Solo = "Core.Spawning.Pools.SpawnPool_Solo";
        const string Traders = "Core.Spawning.Pools.SpawnPool_Traders";
        const string VIP = "Core.Spawning.Pools.SpawnPool_VIP";
        const string Chosen = "Core.Spawning.ChosenSpawnable";

        // ---------------------------------------------------------------- ChosenSpawnable (leaf used by every pool)

        [Restores(Chosen, ".ctor")]
        public static void Chosen_Ctor(ref ChosenSpawnable self, UID a_spawnSource, UID a_spawnPoolInfoId, ISpawnable a_spawnable)
        {
            self.SourceType = ChosenSpawnable.ESourceType.SpawnPool;
            self.SourceId = a_spawnSource;
            self.SpawnPool_InfoId = a_spawnPoolInfoId;
            self.Spawnable = a_spawnable;
        }

        [Restores(Chosen, ".ctor")]
        public static void Chosen_CtorProvider(ref ChosenSpawnable self, ISpawnPoolProvider a_provider, ISpawnable a_spawnable)
        {
            self.SourceType = ChosenSpawnable.ESourceType.SpawnPoolProvider;
            self.SourceId = ((IUIDSource)a_provider).ID;
            self.SpawnPool_InfoId = UID.Invalid;
            self.Spawnable = a_spawnable;
        }

        [Restores(Chosen, "Matches")]
        public static bool Chosen_Matches(ref ChosenSpawnable self, ChosenSpawnable a_chosen)
        {
            if (a_chosen.SourceType != self.SourceType) return false;
            if (self.SourceType == ChosenSpawnable.ESourceType.SpawnPool)
            {
                if (!(self.SourceId == a_chosen.SourceId)) return false;
                if (!(self.SpawnPool_InfoId == a_chosen.SpawnPool_InfoId)) return false;
            }
            else if (self.SourceType == ChosenSpawnable.ESourceType.SpawnPoolProvider)
            {
                if (!(self.SourceId == a_chosen.SourceId)) return false;
            }
            else return false;
            return self.Spawnable.Equals(a_chosen.Spawnable);
        }

        [Restores(Chosen, "Contains")]
        public static bool Chosen_Contains(ISpawnable a_spawnable, List<ChosenSpawnable> a_spawnables)
        {
            foreach (ChosenSpawnable chosen in a_spawnables)
                if (ReferenceEquals(chosen.Spawnable, a_spawnable))
                    return true;
            return false;
        }

        // ---------------------------------------------------------------- SpawnPool_NPCDef

        // SpawnPool<T> field initialiser (the only non-default one).
        [Restores(NPCDef, ".ctor")]
        public static void NPCDef_Ctor(SpawnPool_NPCDef self) => self.IdleWanderDistance = -1;

        [Restores(NPCDef, ".cctor")]
        public static void NPCDef_Cctor() => SpawnPool_NPCDef.s_actorCache = new List<int>();

        // Also true when any live NPC already uses the definition a_guid points at.
        [Restores(NPCDef, "HasSpawned")]
        public static bool NPCDef_HasSpawned(SpawnPool_NPCDef self, UID a_parentID, UID a_id, UID a_guid, List<ChosenSpawnable> a_list)
        {
            if (SpawnedActorComponent.HasSpawned(a_parentID, a_id, a_guid, a_list)) return true;
            SpawnPool_NPCDef.s_actorCache.Clear();
            NPCDefinitionModule.Component.Components.GetActors(SpawnPool_NPCDef.s_actorCache);
            NPCDefSO def = AssetManager.GetAssetWithUID<NPCDefSO>(a_guid);
            foreach (int actorId in SpawnPool_NPCDef.s_actorCache)
            {
                NPCDefinitionModule.Component defC = NPCDefinitionModule.Component.Components.Get(actorId);
                if (defC.m_npcDef == def) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- SpawnPool_Solo

        [Restores(Solo, ".ctor")]
        public static void Solo_Ctor(SpawnPool_Solo self) => self.m_idleWanderDistance = -1;

        [Restores(Solo, "IsValid")]
        public static bool Solo_IsValid(SpawnPool_Solo self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time) =>
            !NPCUtils.DoesUniqueNPCExist(self.m_def, out int _);

        [Restores(Solo, "InitSpawnedActor")]
        public static void Solo_InitSpawnedActor(SpawnPool_Solo self, int a_spawnHubActorId, ChosenSpawnable a_spawnable, Actor a_actor)
        {
            if (self.m_schedule != null)
            {
                if (!ActorSchedule.Component.Components.Has(a_actor.Id))
                    self.m_schedule.AddScheduleComponent(a_actor);
                ActorSchedule.Component.InjectSchedule(a_actor.Id, self.m_schedule, true);
            }
            if (self.m_idleNearSpawner && a_spawnHubActorId > 0)
                WanderModule.Component.AddWanderTarget(a_actor.Id, a_spawnHubActorId, self.m_idleWanderDistance);
        }

        [Restores(Solo, "GetCandidates")]
        public static void Solo_GetCandidates(SpawnPool_Solo self, ref List<ChosenSpawnable> a_chosenListScratch, float a_spawnRateScale, AgendaEvent_Spawn a_event, CalendarTime a_time)
        {
            if (ChosenSpawnable.Contains(self.m_def, a_chosenListScratch)) return;
            a_chosenListScratch.Add(new ChosenSpawnable(self.GUID, self.m_def.GUID, self.m_def));
        }

        [Restores(Solo, "EDITOR_GetAllCandidates")]
        public static void Solo_EDITOR_GetAllCandidates(SpawnPool_Solo self, ref List<ISpawnable> a_spawnables) =>
            a_spawnables.Add(self.m_def);

        // ---------------------------------------------------------------- SpawnPool_Traders.Data

        [Restores(Traders + "/Data", ".ctor")]
        public static void TradersData_Ctor(TraderPoolData self) { }

        [Restores(Traders + "/Data", "AreConditionsValid")]
        public static bool TradersData_AreConditionsValid(TraderPoolData self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (self.Traders == null || self.Traders.Length == 0) return false;
            if (self.TimeWindow != null && !self.TimeWindow.IsInTimeWindow(CalendarManager.Instance.Data, a_time)) return false;
            if (self.Condition != null && !self.Condition.Evaluate(1, 0, a_time, CalendarManager.Instance.Data)) return false;
            if (self.SpawnEvents != null && self.SpawnEvents.Length > 0 && !self.SpawnEvents.Contains(a_spawnEvent)) return false;
            return true;
        }

        [Restores(Traders + "/Data", "IsValid")]
        public static bool TradersData_IsValid(TraderPoolData self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (!self.AreConditionsValid(a_spawnEvent, a_time)) return false;
            TraderDataSO[] traders = self.Traders;
            for (int i = 0; i < traders.Length; i++)
            {
                TraderDataSO trader = traders[i];
                if (trader.IsValid && !trader.HasSpawned()) return true;
            }
            return false;
        }

        [Restores(Traders + "/Data", "GetPotentialTraders")]
        public static void TradersData_GetPotentialTraders(TraderPoolData self, ref List<TraderDataSO> a_traders, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (!self.AreConditionsValid(a_spawnEvent, a_time)) return;
            TraderDataSO[] traders = self.Traders;
            for (int i = 0; i < traders.Length; i++)
            {
                TraderDataSO trader = traders[i];
                if (trader != null && !a_traders.Contains(trader) && trader.CanSpawn(a_time))
                    a_traders.Add(trader);
            }
        }

        // ---------------------------------------------------------------- SpawnPool_Traders

        [Restores(Traders, ".ctor")]
        public static void Traders_Ctor(SpawnPool_Traders self) { }

        [Restores(Traders, ".cctor")]
        public static void Traders_Cctor() => SpawnPool_Traders.s_table = new WeightedOptionTable<TraderDataSO>();

        [Restores(Traders, "IsValid")]
        public static bool Traders_IsValid(SpawnPool_Traders self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (self.m_data == null) return false;
            if (!TraderHelper.GetFreeTradingAreas(out int _)) return false;
            TraderPoolData[] all = self.m_data;
            for (int i = 0; i < all.Length; i++)
            {
                TraderPoolData data = all[i];
                if (data == null) continue;
                if (data.IsValid(a_spawnEvent, a_time)) return true;
                TraderDataSO[] traders = data.Traders;
                for (int j = 0; j < traders.Length; j++)
                {
                    TraderDataSO trader = traders[j];
                    if (trader != null && trader.IsValid && !trader.HasSpawned()) return true;
                }
            }
            return false;
        }

        [Restores(Traders, "InitSpawnedActor")]
        public static void Traders_InitSpawnedActor(SpawnPool_Traders self, int a_spawnHubActorId, ChosenSpawnable a_spawnable, Actor a_actor) { }

        // Rolls up to one trader per free trading area out of the currently possible ones; with a rando group the
        // weights are biased by that group's spawn history (round robin) and every pick is recorded in it.
        [Restores(Traders, "GetCandidates")]
        public static void Traders_GetCandidates(SpawnPool_Traders self, ref List<ChosenSpawnable> a_chosenListScratch, float a_spawnRateScale, AgendaEvent_Spawn a_event, CalendarTime a_time)
        {
            if (!TraderHelper.GetFreeTradingAreas(out int freeAreas)) return;
            using (ThreadSafeListPool<TraderDataSO>.Get(out List<TraderDataSO> traders))
            {
                self.GetPotentialTraders(ref traders, a_event, a_time);
                if (traders.Count == 0) return;
                int count = freeAreas;
                if (count >= traders.Count) count = traders.Count;
                SpawnPool_Traders.s_table.Clear();
                foreach (TraderDataSO trader in traders)
                    SpawnPool_Traders.s_table.AddOption(trader, 1);
                if (self.m_useRandoGroup && RandoGameData.Instance != null)
                    RandoGameData.Instance.GetHistory(self.m_randoGroup).ModifyTable(SpawnPool_Traders.s_table, WeightedOptionTable<TraderDataSO>.Modification.Exp);
                SpawnPool_Traders.s_table.RemoveOnRoll = true;
                for (int i = 0; i < count; i++)
                {
                    TraderDataSO chosen;
                    bool rolled;
                    if (self.m_useRandoGroup && RandoGameData.Instance != null)
                        rolled = RandoGameData.Instance.GetHistory(self.m_randoGroup).RoundRobinRoll(SpawnPool_Traders.s_table, out chosen);
                    else
                        rolled = SpawnPool_Traders.s_table.TryRoll(Rando.transitory, out chosen);
                    if (!rolled) continue;
                    if (ChosenSpawnable.Contains(chosen, a_chosenListScratch)) continue;
                    if (self.m_useRandoGroup && RandoGameData.Instance != null)
                        RandoGameData.Instance.GetHistory(self.m_randoGroup).AddHistory(((IUIDSource)chosen).ID);
                    a_chosenListScratch.Add(new ChosenSpawnable(self.GUID, chosen.GUID, chosen));
                }
            }
        }

        [Restores(Traders, "EDITOR_GetAllCandidates")]
        public static void Traders_EDITOR_GetAllCandidates(SpawnPool_Traders self, ref List<ISpawnable> a_spawnables)
        {
            TraderPoolData[] all = self.m_data;
            for (int i = 0; i < all.Length; i++)
                a_spawnables.AddRange(all[i].Traders);
        }

        [Restores(Traders, "GetPotentialTraders")]
        public static void Traders_GetPotentialTraders(SpawnPool_Traders self, ref List<TraderDataSO> a_traders, AgendaEvent_Spawn a_event, CalendarTime a_time)
        {
            TraderPoolData[] all = self.m_data;
            for (int i = 0; i < all.Length; i++)
                all[i].GetPotentialTraders(ref a_traders, a_event, a_time); // inlined natively
        }

        // ---------------------------------------------------------------- SpawnPool_VIP.Data

        [Restores(VIP + "/Data", ".ctor")]
        public static void VipData_Ctor(VipPoolData self) { }

        [Restores(VIP + "/Data", "AreConditionsValid")]
        public static bool VipData_AreConditionsValid(VipPoolData self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (self.VIPs == null || self.VIPs.Length == 0) return false;
            if (self.TimeWindow != null && !self.TimeWindow.IsInTimeWindow(CalendarManager.Instance.Data, a_time)) return false;
            if (self.Condition != null && !self.Condition.Evaluate(1, 0, a_time, CalendarManager.Instance.Data)) return false;
            if (self.SpawnEvents != null && self.SpawnEvents.Length > 0 && !self.SpawnEvents.Contains(a_spawnEvent)) return false;
            return true;
        }

        [Restores(VIP + "/Data", "IsValid")]
        public static bool VipData_IsValid(VipPoolData self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (!self.AreConditionsValid(a_spawnEvent, a_time)) return false;
            NPCVIPSO[] vips = self.VIPs;
            for (int i = 0; i < vips.Length; i++)
            {
                NPCVIPSO vip = vips[i];
                if (vip.IsValid && !vip.HasSpawned()) return true;
            }
            return false;
        }

        [Restores(VIP + "/Data", "GetPotentialVIP")]
        public static void VipData_GetPotentialVIP(VipPoolData self, ref List<NPCVIPSO> a_vipList, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (!self.AreConditionsValid(a_spawnEvent, a_time)) return;
            NPCVIPSO[] vips = self.VIPs;
            for (int i = 0; i < vips.Length; i++)
            {
                NPCVIPSO vip = vips[i];
                if (vip != null && !a_vipList.Contains(vip) && vip.IsValid && !vip.HasSpawned())
                    a_vipList.Add(vip);
            }
        }

        // ---------------------------------------------------------------- SpawnPool_VIP

        [Restores(VIP, ".ctor")]
        public static void Vip_Ctor(SpawnPool_VIP self) { }

        [Restores(VIP, ".cctor")]
        public static void Vip_Cctor() => SpawnPool_VIP.s_table = new WeightedOptionTable<NPCVIPSO>();

        [Restores(VIP, "IsValid")]
        public static bool Vip_IsValid(SpawnPool_VIP self, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            if (self.m_data == null) return false;
            if (self.m_spawnGroupCondition != null
                && !self.m_spawnGroupCondition.Evaluate(1, 0, a_time, CalendarManager.Instance.Data))
                return false;
            VipPoolData[] all = self.m_data;
            for (int i = 0; i < all.Length; i++)
            {
                VipPoolData data = all[i];
                if (data == null) continue;
                if (data.IsValid(a_spawnEvent, a_time)) return true;
                NPCVIPSO[] vips = data.VIPs;
                for (int j = 0; j < vips.Length; j++)
                {
                    NPCVIPSO vip = vips[j];
                    if (vip != null && vip.IsValid && !vip.HasSpawned()) return true;
                }
            }
            return false;
        }

        [Restores(VIP, "InitSpawnedActor")]
        public static void Vip_InitSpawnedActor(SpawnPool_VIP self, int a_spawnHubActorId, ChosenSpawnable a_spawnable, Actor a_actor)
        {
            if (self.m_schedule != null)
            {
                if (!ActorSchedule.Component.Components.Has(a_actor.Id))
                    self.m_schedule.AddScheduleComponent(a_actor);
                ActorSchedule.Component.InjectSchedule(a_actor.Id, self.m_schedule, true);
            }
            self.TriggerNotifOnVisit(a_actor.Id);
        }

        [Restores(VIP, "GetCandidates")]
        public static void Vip_GetCandidates(SpawnPool_VIP self, ref List<ChosenSpawnable> a_chosenListScratch, float a_spawnRateScale, AgendaEvent_Spawn a_event, CalendarTime a_time)
        {
            using (ThreadSafeListPool<NPCVIPSO>.Get(out List<NPCVIPSO> vips))
            {
                self.GetPotentialVIPs(ref vips, a_event, a_time);
                if (vips.Count == 0) return;
                int count = self.m_numVIPs;
                if (count >= vips.Count) count = vips.Count;
                SpawnPool_VIP.s_table.Clear();
                foreach (NPCVIPSO vip in vips)
                    SpawnPool_VIP.s_table.AddOption(vip, 1);
                SpawnPool_VIP.s_table.RemoveOnRoll = true;
                for (int i = 0; i < count; i++)
                {
                    if (!SpawnPool_VIP.s_table.TryRoll(Rando.transitory, out NPCVIPSO chosen)) continue;
                    if (ChosenSpawnable.Contains(chosen, a_chosenListScratch)) continue;
                    a_chosenListScratch.Add(new ChosenSpawnable(self.GUID, chosen.GUID, chosen));
                }
            }
        }

        [Restores(VIP, "EDITOR_GetAllCandidates")]
        public static void Vip_EDITOR_GetAllCandidates(SpawnPool_VIP self, ref List<ISpawnable> a_spawnables)
        {
            VipPoolData[] all = self.m_data;
            for (int i = 0; i < all.Length; i++)
                a_spawnables.AddRange(all[i].VIPs);
        }

        [Restores(VIP, "GetPotentialVIPs")]
        public static void Vip_GetPotentialVIPs(SpawnPool_VIP self, ref List<NPCVIPSO> a_vipList, AgendaEvent_Spawn a_event, CalendarTime a_time)
        {
            VipPoolData[] all = self.m_data;
            for (int i = 0; i < all.Length; i++)
                all[i].GetPotentialVIP(ref a_vipList, a_event, a_time); // inlined natively
        }

        [Restores(VIP, "TriggerNotifOnVisit")]
        public static void Vip_TriggerNotifOnVisit(SpawnPool_VIP self, int a_actorID)
        {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_actorID, out NPCDefinitionModule.Component defC)) return;
            self.m_notifyStringOnVisit.ClearParameters();
            self.m_notifyStringOnVisit.AddParameter("VALUE", defC.m_npcDef.m_entityName);
            if (self.m_notificationStyle != null)
                self.m_notificationStyle.Trigger(self.m_notifyStringOnVisit);
            else
                NotificationData.Add(new NotificationStyleSO.TextNotification(self.m_notifyStringOnVisit));
        }
    }
}
