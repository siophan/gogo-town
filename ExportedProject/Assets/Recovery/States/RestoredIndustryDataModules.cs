using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Actions.Scheduling.Modules;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar;
using Core.GameData;
using Core.InputOutput;
using Core.Managers;
using Core.Utils;
using UnityEngine;
using IM_ETask = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.ETask;
using IM_Instance = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Instance;
using IM_MapC = Core.Actors.Modules.ActionMapModule.Component;
using IM_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using IM_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // Schedule manager modules of the industry worker (ISIL SMM_Harvest.txt, SMM_WaterFarm.txt, SMM_FeedAnimals.txt,
    // SMM_CleanFloor.txt, SMM_CleanAutoForagers.txt). IndustryWorkScheduleManager.Instance asks each module in turn for
    // a job for one worker; a module answers by starting an action (ActionArchetype.TryExecute through
    // IndustryWorkExtensions.TryExecuteArchetype, which first checks no other worker of the zone is on the same target)
    // and records what the worker was sent to do in its IndustryWorkComponent.
    public static class RestoredIndustryDataModules {
        const string HARVEST = "Core.Actors.Actions.Scheduling.Modules.SMM_Harvest";
        const string WATER = "Core.Actors.Actions.Scheduling.Modules.SMM_WaterFarm";
        const string FEED = "Core.Actors.Actions.Scheduling.Modules.SMM_FeedAnimals";
        const string FLOOR = "Core.Actors.Actions.Scheduling.Modules.SMM_CleanFloor";
        const string FORAGERS = "Core.Actors.Actions.Scheduling.Modules.SMM_CleanAutoForagers";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        static InputOutputData IOData => InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);

        // ================================================================ SMM_Harvest

        [Restores(HARVEST, ".ctor")]
        public static void Harvest_Ctor(SMM_Harvest self) { }

        // Wanted item: pick it up from the ground if some lies around, otherwise harvest the nearest zone actor that
        // yields it.
        [Restores(HARVEST, "TryGetActionForItem")]
        public static bool Harvest_TryGetActionForItem(SMM_Harvest self, IScheduleManagerInstance a_instance, ItemActorType a_item, int a_actorId, CalendarTime a_time,
            bool a_isMakerIngredient, ref IM_ScheduleC a_scheduleC, ref IM_MapC a_actionMapC) {
            if (SMM_Harvest.__f_m_harvestArchetype(self) == null) SMM_Harvest.__f_m_harvestArchetype(self) = GlobalVars_Actions.Instance.Archetype_Harvest;
            IM_Instance instance = a_instance as IM_Instance;
            if (instance == null) return false;
            if (IM_StorageC.Components.TryGet(a_actorId, out IM_StorageC backpack) && backpack.IsFull) return false;
            if (!instance.ActionsByArchetype.TryGetValue(SMM_Harvest.__f_m_harvestArchetype(self), out HashSet<int> harvestActions)) return false;
            if (!instance.RuntimeWorkerData[a_actorId].CanFitInZone(instance, a_item, a_isMakerIngredient)) return false;
            if (instance.TryPickUpFromGround(a_item, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            InputOutputData data = IOData;
            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                foreach (int actionId in harvestActions) {
                    if (data.DoesActorOutput(actionId, a_item)) targets.Add(actionId);
                }
                ActorUtils.SortByDistance(a_actorId, ref targets);
                foreach (int targetId in targets) {
                    IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.Harvest);
                    if (instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_Harvest, a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                }
                return false;
            }
        }

        // ================================================================ SMM_WaterFarm

        [Restores(WATER, ".ctor")]
        public static void Water_Ctor(SMM_WaterFarm self) { }

        // Dry things in the zone that the hose can water (plots without a living crop are skipped; so is the one watered
        // last). With the hose in hand: water the nearest. Without it: go and take the best free hose.
        [Restores(WATER, "TryGetAction")]
        public static bool Water_TryGetAction(SMM_WaterFarm self, IScheduleManagerInstance a_instance, bool a_isRepeat, int a_actorId, CalendarTime a_time,
            ref IM_ScheduleC a_scheduleC, ref IM_MapC a_actionMapC) {
            if (a_isRepeat) return false;
            if (!(a_instance is IM_Instance instance)) return false;
            if (SMM_WaterFarm.__f_m_hoseTool(self) == null)
                SMM_WaterFarm.__f_m_hoseTool(self) = SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_HoseNozzle", false);
            if (SMM_WaterFarm.__f_m_waterArchetype(self) == null)
                SMM_WaterFarm.__f_m_waterArchetype(self) = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActionArchetype>("ActionArchetype_Water", false);
            if (!SMM_WaterFarm.__f_m_hoseTool(self)) return false;
            if (!SMM_WaterFarm.__f_m_waterArchetype(self)) return false;
            ActionMapProviderModule provider = SMM_WaterFarm.__f_m_hoseTool(self).GetModule<ActionMapProviderModule>();
            if (provider == null) return false;
            ActionMap_Activated hoseMap = provider.ActionMap as ActionMap_Activated;
            if (!instance.ActionsByMap.TryGetValue(hoseMap, out HashSet<int> hoseActions)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                foreach (int actionId in hoseActions) {
                    if (GrowModule.Component.Components.TryGet(actionId, out GrowModule.Component growC)) {
                        if (growC.State == GrowModule.Component.EState.Dead) continue;
                        if (!growC.HasGrowDef) continue;
                    }
                    if (!WetModule.Component.Components.TryGet(actionId, out WetModule.Component wetC)) continue;
                    if (wetC.IsWet) continue;
                    if (SMM_WaterFarm.__f_m_lastWaterTarget(self) == actionId) continue;
                    if (!SMM_WaterFarm.__f_m_waterArchetype(self).CanPerformWithMap(a_actorId, actionId, hoseMap)) continue;
                    targets.Add(actionId);
                }
                bool hasHose = instance.HasTool(a_actorId, out int _, SMM_WaterFarm.__f_m_hoseTool(self));
                bool hoseAvailable = instance.IsToolAvailable(a_actorId, out int bestHose, SMM_WaterFarm.__f_m_hoseTool(self));
                if (hasHose) {
                    ActorUtils.SortByDistance(a_actorId, ref targets);
                    foreach (int targetId in targets) {
                        IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.ToolUse);
                        if (!SMM_WaterFarm.__f_m_waterArchetype(self).TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) continue;
                        SMM_WaterFarm.__f_m_lastWaterTarget(self) = targetId;
                        return true;
                    }
                    SMM_WaterFarm.__f_m_lastWaterTarget(self) = -1;
                }
                if (hoseAvailable && targets.Count > 0) {
                    IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.ToolUse);
                    ActionsModule.ActionDefinition activation = hoseMap.m_activationLogic;
                    if (activation.TryExecute(a_actorId, bestHose, GlobalVars_Actions.Instance.Archetype_Use, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                }
                return false;
            }
        }

        // ================================================================ SMM_FeedAnimals

        [Restores(FEED, ".cctor")]
        public static void Feed_Cctor() => SMM_FeedAnimals.__f_s_tasks() = new[] { IM_ETask.CollectFeed, IM_ETask.DeliverFeed };

        [Restores(FEED, ".ctor")]
        public static void Feed_Ctor(SMM_FeedAnimals self) { }

        // One worker at a time looks after the troughs: collect feed (harvest it, else take it from storage), then
        // deliver it. A repeat continues the phase the worker was in.
        [Restores(FEED, "TryGetAction")]
        public static bool Feed_TryGetAction(SMM_FeedAnimals self, IScheduleManagerInstance a_instance, bool a_isRepeat, int a_actorId, CalendarTime a_time,
            ref IM_ScheduleC a_scheduleC, ref IM_MapC a_actionMapC) {
            if (SMM_FeedAnimals.__f_m_feedTrough(self) == null)
                SMM_FeedAnimals.__f_m_feedTrough(self) = SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_FeedTrough", false);
            if (SMM_FeedAnimals.__f_m_feedMaker(self) == null)
                SMM_FeedAnimals.__f_m_feedMaker(self) = SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_AnimalFeeder", false);
            if (SMM_FeedAnimals.__f_m_feed(self) == null) {
                SMM_FeedAnimals.__f_m_feed(self) = SingletonManager<AssetManager>.Instance.GetAssetWithName<ItemActorType>("ActorType_Item_Feed", false);
                SMM_FeedAnimals.__f_m_feedSize(self) = ItemSizeModule.__f_m_itemSize(SMM_FeedAnimals.__f_m_feed(self).GetModule<ItemSizeModule>()).m_itemSize;
            }
            if (!(a_instance is IM_Instance instance)) return false;
            if (instance.AnyOtherWorkerPerforming(a_actorId, SMM_FeedAnimals.__f_s_tasks())) return false;
            if (!a_isRepeat) return self.TryCollectFeed(instance, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC);
            IndustryWorkComponent workC = IndustryWorkComponent.Components.Get(a_actorId);
            if (workC.CurrentTask == IM_ETask.CollectFeed) {
                if (self.TryCollectFeed(instance, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                return self.TryDeliverFeed(instance, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC);
            }
            if (workC.CurrentTask != IM_ETask.DeliverFeed) return false;
            return self.TryDeliverFeed(instance, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC);
        }

        // Only when a trough the worker can reach has room for more feed than the workers already carry.
        [Restores(FEED, "TryCollectFeed")]
        public static bool Feed_TryCollectFeed(SMM_FeedAnimals self, IM_Instance a_instance, int a_actorId, CalendarTime a_time, ref IM_ScheduleC a_scheduleC,
            ref IM_MapC a_actionMapC) {
            if (IM_StorageC.Components.TryGet(a_actorId, out IM_StorageC backpack) && backpack.IsFull) return false;
            WorkerData worker = a_instance.RuntimeWorkerData[a_actorId];
            using (ThreadSafeListPool<int>.Get(out List<int> troughs))
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> openTroughs)) {
                foreach (int storageId in worker.CanDepositStorage) {
                    int rootId = Actor.GetRootActor(storageId);
                    if (!Actors.m_actors.TryGetValue(rootId, out Actor root)) continue;
                    if (Actor.__f_m_actorType(root) != SMM_FeedAnimals.__f_m_feedTrough(self)) continue;
                    troughs.Add(storageId);
                    if (!IM_StorageC.Components.TryGet(storageId, out IM_StorageC troughStorage)) continue;
                    if (troughStorage.IsFull) continue;
                    openTroughs.Add(storageId);
                }
                if (openTroughs.Count == 0) return false;
                ItemActorType feed = SMM_FeedAnimals.__f_m_feed(self);
                int carried = a_instance.GetWorkerQuantity(feed, -1);
                if (!worker.HasCapacity(feed, SMM_FeedAnimals.__f_m_feedSize(self), openTroughs, carried)) return false;
                if (self.TryHarvestFeed(a_instance, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                using (ThreadSafeListPool<int>.Get(out List<int> sources)) {
                    foreach (int storageId in worker.CanWithdrawStorage) {
                        if (troughs.Contains(storageId)) continue;
                        if (!IM_StorageC.Components.TryGet(storageId, out IM_StorageC storageC)) continue;
                        if (storageC.StoredItems.GetQuantity(SMM_FeedAnimals.__f_m_feed(self)) <= 0) continue;
                        sources.Add(storageId);
                    }
                    ActorUtils.SortByDistance(a_actorId, ref sources);
                    foreach (int sourceId in sources) {
                        IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.CollectFeed, SMM_FeedAnimals.__f_m_feed(self));
                        if (a_instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_ItemTake, a_actorId, sourceId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    }
                    return false;
                }
            }
        }

        [Restores(FEED, "TryHarvestFeed")]
        public static bool Feed_TryHarvestFeed(SMM_FeedAnimals self, IM_Instance a_instance, int a_actorId, CalendarTime a_time, ref IM_ScheduleC a_scheduleC,
            ref IM_MapC a_actionMapC) {
            if (SMM_FeedAnimals.__f_m_harvestArchetype(self) == null) SMM_FeedAnimals.__f_m_harvestArchetype(self) = GlobalVars_Actions.Instance.Archetype_Harvest;
            if (!a_instance.ActionsByArchetype.TryGetValue(SMM_FeedAnimals.__f_m_harvestArchetype(self), out HashSet<int> harvestActions)) return false;
            InputOutputData data = IOData;
            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                foreach (int actionId in harvestActions) {
                    if (data.DoesActorOutput(actionId, SMM_FeedAnimals.__f_m_feed(self))) targets.Add(actionId);
                }
                ActorUtils.SortByDistance(a_actorId, ref targets);
                foreach (int targetId in targets) {
                    IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.CollectFeed, SMM_FeedAnimals.__f_m_feed(self));
                    if (a_instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_Harvest, a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                }
                return false;
            }
        }

        // When the worker has no storage component at all, native still reads the (null) stored items and throws.
        [Restores(FEED, "TryDeliverFeed")]
        public static bool Feed_TryDeliverFeed(SMM_FeedAnimals self, IM_Instance a_instance, int a_actorId, CalendarTime a_time, ref IM_ScheduleC a_scheduleC,
            ref IM_MapC a_actionMapC) {
            if (IM_StorageC.Components.TryGet(a_actorId, out IM_StorageC backpack) && backpack.IsEmpty) return false;
            if (backpack.StoredItems.GetQuantity(SMM_FeedAnimals.__f_m_feed(self)) <= 0) return false;
            WorkerData worker = a_instance.RuntimeWorkerData[a_actorId];
            using (ThreadSafeListPool<int>.Get(out List<int> troughs)) {
                foreach (int storageId in worker.CanDepositStorage) {
                    int rootId = Actor.GetRootActor(storageId);
                    if (!Actors.m_actors.TryGetValue(rootId, out Actor root)) continue;
                    if (Actor.__f_m_actorType(root) != SMM_FeedAnimals.__f_m_feedTrough(self)) continue;
                    if (!IM_StorageC.Components.TryGet(storageId, out IM_StorageC troughStorage)) continue;
                    if (troughStorage.IsFull) continue;
                    troughs.Add(storageId);
                }
                if (troughs.Count == 0) return false;
                ActorUtils.SortByDistance(a_actorId, ref troughs);
                foreach (int troughId in troughs) {
                    IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.DeliverFeed, SMM_FeedAnimals.__f_m_feed(self));
                    if (a_instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_ItemPlace, a_actorId, troughId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                }
                return false;
            }
        }

        // ================================================================ SMM_CleanFloor

        [Restores(FLOOR, ".ctor")]
        public static void Floor_Ctor(SMM_CleanFloor self) { }

        // Picks up the nearest loose item of the zone that some storage still takes.
        [Restores(FLOOR, "TryGetAction")]
        public static bool Floor_TryGetAction(SMM_CleanFloor self, IScheduleManagerInstance a_instance, bool a_isRepeat, int a_actorId, CalendarTime a_time,
            ref IM_ScheduleC a_scheduleC, ref IM_MapC a_actionMapC) {
            IM_Instance instance = a_instance as IM_Instance;
            if (instance == null) return false;
            if (a_isRepeat) {
                if (!IndustryWorkComponent.Components.TryGet(a_actorId, out IndustryWorkComponent workC)) return false;
                if (workC.CurrentTask != IM_ETask.GroundClean) return false;
            }
            WorkerData worker = instance.RuntimeWorkerData[a_actorId];
            if (IM_StorageC.Components.TryGet(a_actorId, out IM_StorageC backpack) && backpack.IsFull) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> items)) {
                items.AddRange(IM_Instance.__f_m_groundItems(instance));
                ActorUtils.SortByDistance(a_actorId, ref items);
                foreach (int itemId in items) {
                    if (!Actors.m_actors.TryGetValue(itemId, out Actor item)) continue;
                    if (!(Actor.__f_m_actorType(item) is ItemActorType itemType)) continue;
                    if (!worker.CanFitInStorage(instance, itemType)) continue;
                    IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.GroundClean, itemType);
                    if (instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_PickUp, a_actorId, itemId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                }
                return false;
            }
        }

        // ================================================================ SMM_CleanAutoForagers

        [Restores(FORAGERS, ".ctor")]
        public static void Foragers_Ctor(SMM_CleanAutoForagers self) { }

        // Manually operated auto foragers that are full: switch an activated one off (Use), otherwise empty it (Harvest)
        // provided the zone can store at least one of the things it may hold.
        [Restores(FORAGERS, "TryGetAction")]
        public static bool Foragers_TryGetAction(SMM_CleanAutoForagers self, IScheduleManagerInstance a_instance, bool a_isRepeat, int a_actorId, CalendarTime a_time,
            ref IM_ScheduleC a_scheduleC, ref IM_MapC a_actionMapC) {
            if (a_isRepeat) {
                if (!IndustryWorkComponent.Components.TryGet(a_actorId, out IndustryWorkComponent workC)) return false;
                if (workC.CurrentTask != IM_ETask.Clean) return false;
            }
            IM_Instance instance = a_instance as IM_Instance;
            if (instance == null) return false;
            WorkerData worker = instance.RuntimeWorkerData[a_actorId];
            if (worker.AutoForagers.Count == 0) return false;
            if (IM_StorageC.Components.TryGet(a_actorId, out IM_StorageC backpack) && backpack.IsFull) return false;
            InputOutputData data = IOData;
            foreach (int foragerId in worker.AutoForagers) {
                if (!Actors.m_actors.TryGetValue(foragerId, out Actor _)) continue;
                if (!AutoForagerModule.Component.Components.TryGet(foragerId, out AutoForagerModule.Component foragerC)) continue;
                if (!foragerC.Source.ManualActivationRequired) continue;
                if (foragerC.State != AutoForagerModule.Component.EState.Full) continue;
                if (!ActorStateModule.Component.Components.TryGet(foragerId, out ActorStateModule.Component stateC)) continue;
                if (stateC.States.Contains(ActorStateModule.EState.Activated)) {
                    if (instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_Use, a_actorId, foragerId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    continue;
                }
                if (data.Summaries.TryGetValue(foragerId, out IOSummary summary)) {
                    bool canStore = false;
                    foreach (ItemActorType output in summary.OutputPotential.Keys) canStore |= worker.CanFitInZone(instance, output, false);
                    if (!canStore) continue;
                }
                IndustryWorkComponent.SetTarget(a_actorId, IM_ETask.Clean);
                if (instance.TryExecuteArchetype(GlobalVars_Actions.Instance.Archetype_Harvest, a_actorId, foragerId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }
    }
}
