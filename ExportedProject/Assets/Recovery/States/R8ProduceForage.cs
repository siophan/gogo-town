using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Components;
using Core.Actors.Makers;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Audio;
using Core.Calendar;
using Core.Data;
using Core.Debugging;
using Core.Events;
using Core.GameLogic;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Types;
using Core.Produce;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using ForageC = Core.Actors.Modules.ForageModule.Component;
using AutoC = Core.Actors.Modules.AutoForagerModule.Component;

namespace GGT.Recovery.States {
    // ForageModule (+Component), ManagerModule (+Component) and Core.Sim.Systems.ForageSystem
    // (isil-annotated ForageModule*.txt, ManagerModule*.txt, ForageSystem.txt + objdis of each type).
    public static class R8ProduceForage {
        const string FM = "Core.Actors.Modules.ForageModule";
        const string FC = "Core.Actors.Modules.ForageModule/Component";
        const string INJ = "Core.Actors.Modules.IActionsModuleInjector.";

        // ---------------- ForageModule ----------------

        [Restores(FM, INJ + "ShouldInjectActions")]
        public static bool ShouldInjectActions(ForageModule self, Actor a_actor) => ForageModule.__f_m_addForageActions(self);

        // A fresh ActionsModule holding the global forage action.
        [Restores(FM, INJ + "InitialiseActionsComponent")]
        public static ActionsModule.Component InitialiseActionsComponent(ForageModule self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            module.SetAction(logic.ForageAction);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave ForageModule an explicit (empty) copy of the interface default method; native has none, so
        // the default implementation applies.
        [Restores(FM, INJ + "TryAddActionsComponent")]
        public static void TryAddActionsComponent(ForageModule self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        // ---------------- ForageModule.Component ----------------

        [Restores(FC, "SerializeChild")]
        public static void Component_SerializeChild(ref ForageC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.Count, 0);
            a_serializer.AddInt(14, ref self.Total, 0);
            a_serializer.AddInt(14, ref self.CollectTime, 0);
            a_serializer.AddFloat(14, ref self.CurrentForageTime, 0f);
            if (!a_serializer.IsNetworking) a_serializer.AddInt(14, ref self.NextReplenishTime, 0);
        }

        [Restores(FC, "PlayOnForageBeginAudio")]
        public static void PlayOnForageBeginAudio(ref ForageC self) {
            if (!PositionModule.Component.Components.TryGet(self.ActorId, out PositionModule.Component positionC)) return;
            if (ForageModule.__f_m_onBeginForageAudio(self.Source) == null) return;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 position = positionC.UnityWorldPosition;
            audio.TriggerSoundPositional(position, ForageModule.__f_m_onBeginForageAudio(self.Source), true, false);
        }

        [Restores(FC, "PlayOnForageEndAudio")]
        public static void PlayOnForageEndAudio(ref ForageC self) {
            if (!PositionModule.Component.Components.TryGet(self.ActorId, out PositionModule.Component positionC)) return;
            if (ForageModule.__f_m_onEndForageAudio(self.Source) == null) return;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 position = positionC.UnityWorldPosition;
            audio.TriggerSoundPositional(position, ForageModule.__f_m_onEndForageAudio(self.Source), true, false);
        }

        [Restores(FC, "PerformLootAndForage")]
        public static bool PerformLootAndForage(int a_agentId, ref ForageC a_forageC) {
            ForageC.ProduceQuantity(a_agentId, a_forageC.ActorId, ForageModule.__f_m_forageProduce(a_forageC.Source), a_forageC.Source);
            return ForageC.OnForage(-1, a_forageC.ActorId);
        }

        // Rolls the amount, clamps it to what an industry worker's maker still wants, spawns the produce into the agent's
        // (child) storage and raises GlobalEvents.OnForageComplete for every actor type produced.
        [Restores(FC, "ProduceQuantity")]
        public static void ProduceQuantity(int a_agent, int a_owner, ProduceBase a_produce, ForageModule a_source) {
            IntRange perForage = ForageModule.__f_m_amountPerForage(a_source);
            int amount = Rando.transitory.Next(perForage.Min, perForage.Max + 1);
            if (IndustryWorkComponent.Components.TryGet(a_agent, out IndustryWorkComponent workC)) {
                IndustryWorkScheduleManager.Instance manager = null;
                WorkerData worker = null;
                if (workC.CurrentTask == IndustryWorkScheduleManager.ETask.Forage) {
                    int owner = ActionKnowledgeSystem.Instance.GetDominantOwner(workC.ActorId);
                    if (owner > 0
                        && ScheduleSystem.Instance.GetOrCreateScheduleManagerForOwner<IndustryWorkScheduleManager.Instance>(owner, out manager)
                        && manager.TryGetOrCreateWorkerData(workC.ActorId, out worker)) {
                        bool desired = manager.IsDesiredForMaker(workC.TargetItem);
                        worker.ClampCanFit(manager, workC.TargetItem, ref amount, desired);
                    }
                }
            }
            int target = StorageModule.Component.Components.TryGetInChildren(a_agent, out StorageModule.Component _, out int childId)
                ? childId : a_agent;
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> produced)) {
                IProduce.SpawnProduce(a_produce, a_owner, target, a_agent, amount, ref produced, IProduce.EProduceFlux.ItemLaunch, false);
                foreach (IProduce produce in produced) {
                    if (produce is ActorType actorType) GlobalEvents.OnForageComplete?.Invoke(a_owner, actorType);
                }
            }
        }

        // Counts one forage on the target. When it is exhausted: Destroy behaviour destroys it (through the logic actor
        // when there is one), otherwise the replenish timer starts. Returns true when exhausted or destroyed.
        [Restores(FC, "OnForage")]
        public static bool OnForage(int a_logicActorId, int a_target) {
            if (!ForageC.Components.TryGet(a_target, out ForageC forageC)) return false;
            forageC.Count++;
            forageC.CurrentForageTime = 0f;
            bool canForage;
            bool destroy;
            if (forageC.Count < forageC.Total) {
                canForage = true;
                destroy = false;
            } else if (forageC.Total == 0) {
                canForage = true;
                destroy = false;
            } else {
                destroy = ForageModule.__f_m_onEmptyBehaviour(forageC.Source) == ForageModule.EBehaviour.Destroy;
                canForage = false;
            }
            if (a_logicActorId > 0 && destroy) LogicComponent.MarkToDestroy(a_logicActorId);
            if (!canForage) {
                CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
                int secondsPerMinute = SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute;
                forageC.NextReplenishTime = (int)Math.Floor(now.TotalTimeInSeconds / (double)secondsPerMinute)
                    + ForageModule.__f_m_replenishRate(forageC.Source);
            }
            ForageC.Components.Commit(forageC, true);
            if (a_logicActorId <= 0 && destroy) SingletonManager<ActorManager>.Instance.DestroyActor(a_target, false);
            if (forageC.Count < forageC.Total) return destroy;
            return forageC.Total != 0 || destroy;
        }

        // ---------------- ManagerModule ----------------

        // Managed when the actor type forces the manage menu, or the actor carries any IManaged component.
        [Restores("Core.Actors.Modules.ManagerModule", "CanManage")]
        public static bool ManagerModule_CanManage(int a_target) {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_target, out Actor actor);
            ManagedOutputModule output = Actor.__f_m_actorType(actor).GetModule<ManagedOutputModule>();
            if (output != null && output.ForceManageMenu) return true;
            foreach (Type type in actor.ComponentTypes) {
                if (type != null && type.InheritsFrom(typeof(IManaged))) return true;
            }
            return false;
        }

        const string MC = "Core.Actors.Modules.ManagerModule/Component";

        [Restores(MC, "SerializeChild")]
        public static void ManagerComponent_SerializeChild(ref Core.Actors.Modules.ManagerModule.Component self, Serializer a_serializer) =>
            a_serializer.AddInt(14, ref self.Target, 0);

        [Restores(MC, "SetDefaultValues")]
        public static void ManagerComponent_SetDefaultValues(ref Core.Actors.Modules.ManagerModule.Component self) { }

        [Restores(MC, "GetValue")]
        public static T ManagerComponent_GetValue<T>(ref Core.Actors.Modules.ManagerModule.Component self, string a_command, T a_default) => a_default;

        // ---------------- ForageSystem ----------------

        const string FS = "Core.Sim.Systems.ForageSystem";

        [Restores(FS, ".ctor")]
        public static void ForageSystem_Ctor(ForageSystem self) {
            // base("Forage"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Forage";
            self.ProfileMarker = new Unity.Profiling.ProfilerMarker("Forage System");
        }

        [Restores(FS, "TickInternal")]
        public static void ForageSystem_TickInternal(ForageSystem self) {
            self.Data.ActorCache.Clear();
            ForageC.Components.GetActors(self.Data.ActorCache);
            double totalSeconds = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).TotalTimeInSeconds;
            int currentMinute = (int)Math.Floor(totalSeconds / (double)SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute);
            foreach (int actorId in self.Data.ActorCache) {
                // Inlined ProcessForageModule.
                ForageC forageC = ForageC.Components.Get(actorId);
                forageC.UpdateReplenish(currentMinute);
            }
            self.Data.ActorCache.Clear();
            AutoC.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) self.ProcessAutoForager(actorId);
        }

        [Restores(FS, "ProcessAutoForager")]
        public static void ForageSystem_ProcessAutoForager(ForageSystem self, int a_actorId) {
            AutoC autoC = AutoC.Components.Get(a_actorId);
            if (!DisabledActors.CanProcessActions(a_actorId, false)) {
                // Inlined TryTerminateAutoForager.
                if (autoC.State != AutoC.EState.Processing) return;
                autoC.CurrentForageTarget = -1;
                autoC.State = AutoC.EState.Idle;
                MakerSystem.SetWorkingState(autoC.ActorId, false);
                autoC.Commit(true);
                return;
            }
            if (autoC.State != AutoC.EState.Processing) {
                if (ForageSystem.TryBeginForage(ref autoC, out bool isDirty)) {
                    MakerSystem.SetWorkingState(a_actorId, true);
                    autoC.Commit(true);
                } else if (isDirty) {
                    autoC.Commit(true);
                }
                return;
            }
            if (!ForageC.Components.TryGet(autoC.CurrentForageTarget, out ForageC forageC)) {
                Log.Error((object)string.Format("Unable to find forage module for {0}", autoC.CurrentForageTarget), null);
                autoC.CurrentForageTarget = -1;
                autoC.State = AutoC.EState.Idle;
                MakerSystem.SetWorkingState(autoC.ActorId, false);
                autoC.Commit(true);
                return;
            }
            float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes;
            autoC.TimeToCollect -= Mathf.Max(0f, delta);
            if (autoC.TimeToCollect <= 0f) {
                ForageSystem.AutoForageComplete(ref autoC, ref forageC);
                ForageC.OnForage(-1, autoC.CurrentForageTarget);
                MakerSystem.SetWorkingState(a_actorId, false);
                autoC.State = ForageSystem.IsFull(ref autoC) ? AutoC.EState.Full : AutoC.EState.Idle;
                autoC.CurrentForageTarget = -1;
            }
            autoC.Commit(true);
        }

        // Looks for a forage actor in the auto forager's own grid cell.
        [Restores(FS, "TryBeginForage")]
        public static bool ForageSystem_TryBeginForage(ref AutoC a_autoForager, out bool a_isDirty) {
            a_isDirty = false;
            if (ForageSystem.IsFull(ref a_autoForager)) {
                a_isDirty = a_autoForager.State != AutoC.EState.Full;
                a_autoForager.State = AutoC.EState.Full;
                return false;
            }
            a_isDirty = a_autoForager.State != AutoC.EState.Idle;
            a_autoForager.State = AutoC.EState.Idle;
            if (a_autoForager.Source.ManualActivationRequired && !a_autoForager.ManualActivationRequested) return false;
            PositionModule.Component positionC = PositionModule.Component.Components.Get(a_autoForager.ActorId);
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref positionC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[
                PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            // Inlined LevelPosition.WorldPosition.
            Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref levelPos) == 0
                ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref levelPos)
                : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref levelPos);
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z)), out GridCell cell))
                return false;
            foreach (int actorId in cell.Actors) {
                if (!ForageC.Components.TryGet(actorId, out ForageC forageC)) continue;
                a_autoForager.ManualActivationRequested = false;
                a_autoForager.State = AutoC.EState.Processing;
                a_autoForager.CurrentForageTarget = actorId;
                a_autoForager.TimeToCollect = forageC.CollectTime;
                a_autoForager.TotalTimeToCollect = forageC.CollectTime;
                return true;
            }
            a_autoForager.State = AutoC.EState.NoForageTarget;
            a_isDirty = true;
            return false;
        }

        // Spawns one roll of the target's produce into the auto forager's output storage (clamped to what fits).
        [Restores(FS, "AutoForageComplete")]
        public static void ForageSystem_AutoForageComplete(ref AutoC a_autoForager, ref ForageC a_target) {
            IProduce produce = ForageModule.__f_m_forageProduce(a_target.Source).GetProduce(a_autoForager.ActorId);
            IntRange perForage = ForageModule.__f_m_amountPerForage(a_target.Source);
            int amount = Rando.transitory.Next(perForage.Min, perForage.Max + 1);
            Actor output = a_autoForager.Source.StorageOut.GetActor(a_autoForager.ActorId);
            if (produce is ItemActorType itemType
                && StorageModule.Component.Components.TryGet(output.Id, out StorageModule.Component storageC)) {
                ItemSizeModule sizeModule = itemType.GetModule<ItemSizeModule>();
                int canFit = storageC.StoredItems.GetCanFitCount(ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize);
                amount = amount < 0 ? 0 : (amount > canFit ? canFit : amount);
            }
            IProduce.SpawnProduce(produce, a_autoForager.ActorId, output.Id, -1, amount, IProduce.EProduceFlux.None, false, false);
        }
    }
}
