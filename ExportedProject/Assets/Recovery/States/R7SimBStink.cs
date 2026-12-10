using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using Core.Story;
using Unity.Profiling;
using UnityEngine;
using ReceiverC = Core.Actors.Modules.StinkReceiverModule.Component;
using ProviderC = Core.Actors.Modules.StinkProviderModule.Component;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.StinkSystem + StinkReceiverModule.Component (+StinkInfo), translated from isil-annotated/StinkSystem*.txt,
    // StinkReceiverModule_NestedType_Component*.txt and the objdis output of StinkSystem::ProcessEmit (float cell bounds).
    public static class R7SimBStink {
        const string T = "Core.Sim.Systems.StinkSystem";
        const string TD = "Core.Sim.Systems.StinkSystem/StinkSystemData";
        const string RC = "Core.Actors.Modules.StinkReceiverModule/Component";
        const string SI = "Core.Actors.Modules.StinkReceiverModule/Component/StinkInfo";
        const string PC = "Core.Actors.Modules.StinkProviderModule/Component";

        // ---------------- StinkSystem ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(StinkSystem self) {
            self.StinkCooldownTime = 3;
            self.CleanCooldownTime = 5;
            self.VomitReactionCooldownTime = 10;
            self.VomitMinStinkTime = 2;
            self.GrossReactionCooldownTime = 5;
            self.VomitStrength = 5;
            // base("Stink"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Stink";
            self.ProfileMarker = new ProfilerMarker("Stink System");
        }

        // Native inlines SimActorQueue..ctor (m_queuedActorIds = new HashSet<int>(), m_queue = new Queue<int>()).
        [Restores(T, ".cctor")]
        public static void Cctor() {
            var queue = new SimActorQueue();
            SimActorQueue.__f_m_queuedActorIds(queue) = new HashSet<int>();
            SimActorQueue.__f_m_queue(queue) = new Queue<int>();
            StinkSystem.ReactionQueue = queue;
            StinkSystem.__f_s_processEmit() = new ProfilerMarker("StinkProcessEmit");
            StinkSystem.__f_s_processEmit_GetCells() = new ProfilerMarker("StinkProcessEmit.GetCells");
            StinkSystem.__f_s_processEmit_ProcessCells() = new ProfilerMarker("StinkProcessEmit.ProcessCells");
            StinkSystem.__f_s_processEmit_ProcessStink() = new ProfilerMarker("StinkProcessEmit.ProcessStink");
        }

        // Native: InstanceData..ctor() only (CalendarTimeSystemData has no field initialisers of its own).
        [Restores(TD, ".ctor")]
        public static void Data_Ctor(StinkSystem.StinkSystemData self) { }

        // No base call natively.
        [Restores(T, "OnNewMinuteInternal")]
        public static void OnNewMinuteInternal(StinkSystem self, int a_old, int a_new, CalendarTime a_newTime) {
            StinkSystem.__f_m_isStinkEnabled(self) = SingletonManager<StoryManager>.Instance.GetFlagValue(self.StinkFlag.ItemId);
            StinkSystem.__f_m_isVomitEnabled(self) = SingletonManager<StoryManager>.Instance.GetFlagValue(self.VomitFlag.ItemId);
            using (ThreadSafeListPool<int>.Get(out List<int> providers)) {
                ProviderC.Components.GetActors(providers);
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> receivers)) {
                    ReceiverC.Components.GetActors(receivers);
                    foreach (int providerId in providers) {
                        if (!ProviderC.Components.TryGet(providerId, out ProviderC providerC)) continue;
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(providerId, out Actor actor)) continue;
                        if (Actor.__f_m_parentId(actor) > 0) continue;
                        self.ProcessEmit(actor, a_new, ref providerC, receivers);
                    }
                    foreach (int receiverId in receivers) {
                        if (!ReceiverC.Components.TryGet(receiverId, out ReceiverC receiverC)) continue;
                        if (self.ProcessStink(a_new, ref receiverC)) receiverC.Commit(true);
                    }
                }
            }
        }

        [Restores(T, "TryStink")]
        public static void TryStink(int a_currentTime, ref ReceiverC a_receiverC, ref ProviderC a_providerC) {
            if (a_receiverC.TryStink(a_currentTime, ref a_providerC, out bool _, out int _))
                a_receiverC.Commit(true);
        }

        [Restores(T, "ProcessEmit")]
        public static void ProcessEmit(StinkSystem self, Actor a_providerActor, int a_currentTime, ref ProviderC a_providerC, HashSet<int> a_receivers) {
            using (StinkSystem.__f_s_processEmit().Auto()) {
                if (a_providerC.StinkStrength <= 0) return;
                // Inlined get_RequiresActivation (Source != null && Source.RequiresActivation).
                if (a_providerC.Source != null && a_providerC.Source.RequiresActivation) return;
                PositionModule.Component posC = PositionModule.Component.Components.Get(a_providerC.ActorId);
                ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
                Vector3 pos = levelPos.WorldPosition; // inlined: m_localOffsetRotation == 0 ? RawWorldPosition : RotatedWorldPosition
                using (ThreadSafeListPool<int>.Get(out List<int> cells)) {
                    using (StinkSystem.__f_s_processEmit_GetCells().Auto()) {
                        // Inlined get_Radius (Source != null ? Source.Radius : 1).
                        int radius = a_providerC.Source != null ? a_providerC.Source.Radius : 1;
                        float r = radius;
                        float xMin = pos.x - r;
                        float zMin = pos.z - r;
                        int minX = Mathf.FloorToInt(xMin);
                        int minZ = Mathf.FloorToInt(zMin);
                        int maxX = Mathf.CeilToInt(xMin + (r + r));
                        int maxZ = Mathf.CeilToInt((r + r) + zMin);
                        for (int z = minZ; z < maxZ; z++) {
                            if (z < 0 || z >= grid.Height) continue;
                            for (int x = minX; x < maxX; x++) {
                                if (x < 0 || x >= grid.Width) continue;
                                if (GridHelper.GetIndexForCoordinates(grid, new Vector2Int(x, z), out int index))
                                    cells.Add(index);
                            }
                        }
                    }
                    using (StinkSystem.__f_s_processEmit_ProcessCells().Auto()) {
                        foreach (int cellIndex in cells) {
                            if (!grid.TryGetCellAtIndex(cellIndex, out GridCell cell)) continue;
                            foreach (int actorId in cell.Actors) {
                                if (actorId == a_providerActor.Id) continue;
                                if (!a_receivers.Contains(actorId)) continue;
                                if (!ReceiverC.Components.TryGet(actorId, out ReceiverC receiverC)) continue;
                                StinkSystem.TryStink(a_currentTime, ref receiverC, ref a_providerC);
                            }
                        }
                    }
                }
            }
        }

        [Restores(T, "ProcessStink")]
        public static bool ProcessStink(StinkSystem self, int a_currentTime, ref ReceiverC a_stinkReceiverC) {
            using (StinkSystem.__f_s_processEmit_ProcessStink().Auto()) {
                bool changed = false;
                switch (a_stinkReceiverC.CleanState) {
                    case ReceiverC.ECleanState.None:
                    case ReceiverC.ECleanState.RequiresClean:
                        break;
                    case ReceiverC.ECleanState.PendingClean:
                        if (ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) > 0 && ReceiverC.__f_m_minStinkAmount(ref a_stinkReceiverC) > 0)
                            self.TryTriggerReaction(a_stinkReceiverC.ActorId, a_stinkReceiverC.LastCleanSource, GlobalVars.Get<GlobalVars_Logic>().CleanReaction);
                        a_stinkReceiverC.CleanState = ReceiverC.ECleanState.Clean;
                        changed = true;
                        break;
                    case ReceiverC.ECleanState.Clean:
                        if (self.CleanCooldownTime + a_stinkReceiverC.LastCleanTime < a_currentTime) {
                            a_stinkReceiverC.CleanState = ReceiverC.ECleanState.None;
                            a_stinkReceiverC.LastCleanTime = 0;
                            changed = true;
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                List<ReceiverC.StinkInfo> info = a_stinkReceiverC.Info;
                if (info == null || info.Count == 0) {
                    // Inlined TryChangeStinkAmount(0).
                    bool amountChanged = false;
                    if (ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) != 0) {
                        ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) = 0;
                        amountChanged = true;
                    }
                    return amountChanged | changed;
                }

                int actorId = a_stinkReceiverC.ActorId;
                bool immune = PermissionsModule.Component.Components.TryGet(actorId, out PermissionsModule.Component permC)
                              && permC.HasPermission(self.ImmuneToStinkPermission);
                if (immune || !StinkSystem.__f_m_isStinkEnabled(self)) {
                    if (a_stinkReceiverC.IsStinky) {
                        if (ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) != 0) ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) = 0;
                        a_stinkReceiverC.CleanState = ReceiverC.ECleanState.None;
                        a_stinkReceiverC.Info?.Clear();
                        changed = true;
                    }
                    return changed;
                }

                int mostRecentStinkTime = 0;
                int mostRecentStinkSource = 0;
                int total = 0;
                for (int i = a_stinkReceiverC.Info.Count - 1; i >= 0; i--) {
                    ReceiverC.StinkInfo stinkInfo = a_stinkReceiverC.Info[i];
                    int providerId = stinkInfo.ActorId;
                    if (!ProviderC.Components.TryGet(providerId, out ProviderC providerC)) {
                        a_stinkReceiverC.Info.RemoveAt(i);
                        changed = true;
                        continue;
                    }
                    if (providerC.StinkStrength == 0) continue;
                    if (mostRecentStinkTime < stinkInfo.StartTime) {
                        mostRecentStinkTime = stinkInfo.StartTime;
                        mostRecentStinkSource = providerId;
                    }
                    if (stinkInfo.StartTime > a_currentTime) continue;
                    if (stinkInfo.LastApplyTime > a_currentTime) continue;
                    if (self.StinkCooldownTime + stinkInfo.LastApplyTime <= a_currentTime) {
                        a_stinkReceiverC.Info.RemoveAt(i);
                        changed = true;
                        continue;
                    }
                    total += providerC.StinkStrength;
                }

                // Inlined TryChangeStinkAmount(total).
                bool totalChanged = false;
                if (ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) != total) {
                    ReceiverC.__f_m_stinkAmount(ref a_stinkReceiverC) = total;
                    totalChanged = true;
                }
                changed = changed | totalChanged;
                if (a_stinkReceiverC.IsNotCleaned
                    && self.TryTriggerStinkReaction(a_currentTime, mostRecentStinkTime, mostRecentStinkSource, ref a_stinkReceiverC)) {
                    a_stinkReceiverC.LastReactionTime = a_currentTime;
                    changed = true;
                }
                return changed;
            }
        }

        [Restores(T, "IsImmuneToStink")]
        public static bool IsImmuneToStink(StinkSystem self, int a_actorId) {
            if (PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permC))
                return permC.HasPermission(self.ImmuneToStinkPermission);
            return false;
        }

        [Restores(T, "TryTriggerStinkReaction")]
        public static bool TryTriggerStinkReaction(StinkSystem self, int a_currentTime, int a_mostRecentStinkTime, int a_mostRecentStinkSource, ref ReceiverC a_stinkReceiverC) {
            int stinkDuration = a_currentTime - a_mostRecentStinkTime;
            if (StinkSystem.__f_m_isVomitEnabled(self)
                && a_stinkReceiverC.Source.CanVomitReact
                && self.VomitReactionCooldownTime + a_stinkReceiverC.LastReactionTime < a_currentTime
                && a_stinkReceiverC.TotalStinkAmount > self.VomitStrength
                && stinkDuration >= self.VomitMinStinkTime
                && ReceiverC.__f_m_minStinkAmount(ref a_stinkReceiverC) <= 0) {
                if (self.TryTriggerReaction(a_stinkReceiverC.ActorId, a_mostRecentStinkSource, GlobalVars.Get<GlobalVars_Logic>().StinkVomit))
                    return true;
            }
            if (a_stinkReceiverC.Source.CanGrossReact
                && self.GrossReactionCooldownTime + a_stinkReceiverC.LastReactionTime < a_currentTime
                && stinkDuration <= 1) {
                if (self.TryTriggerReaction(a_stinkReceiverC.ActorId, a_mostRecentStinkSource, GlobalVars.Get<GlobalVars_Logic>().StinkGross))
                    return true;
            }
            return false;
        }

        [Restores(T, "TryTriggerReaction")]
        public static bool TryTriggerReaction(StinkSystem self, int a_agent, int a_source, LogicGroup.VariableGroup a_variableGroup) {
            if (VehicleDriverModule.Component.Components.TryGet(a_agent, out VehicleDriverModule.Component driverC)
                && (VehicleDriverModule.Component.__f_m_isDriving(ref driverC) || VehicleDriverModule.Component.__f_m_isPassenger(ref driverC)))
                return false;
            if (!LogicSystem.CanInterrupt(a_agent)) return false;
            LogicSystem.TerminateAll(a_agent, true, true);
            LogicSystem.Execute(0, a_source, a_agent, a_variableGroup);
            return true;
        }

        // ---------------- StinkReceiverModule.Component ----------------

        [Restores(RC, "SerializeChild")]
        public static void Receiver_SerializeChild(ref ReceiverC self, Serializer a_serializer) {
            a_serializer.AddInt(88, ref ReceiverC.__f_m_stinkAmount(ref self), 0);
            a_serializer.AddInt(88, ref ReceiverC.__f_m_minStinkAmount(ref self), 0);
            a_serializer.AddInt(88, ref self.MostRecentProvider, 0);
            a_serializer.AddInt(88, ref self.LastCleanTime, 0);
            a_serializer.AddInt(88, ref self.LastCleanSource, 0);
            a_serializer.AddEnum(88, ref self.CleanState, ReceiverC.ECleanState.RequiresClean);
            if (!a_serializer.IsNetworking)
                a_serializer.AddChildList(88, ref self.Info, new List<ReceiverC.StinkInfo>(), () => default(ReceiverC.StinkInfo));
        }

        [Restores(RC, "SetDefaultValues")]
        public static void Receiver_SetDefaultValues(ref ReceiverC self) { }

        [Restores(RC, "get_IsNotCleaned")]
        public static bool Receiver_get_IsNotCleaned(ref ReceiverC self) =>
            self.CleanState == ReceiverC.ECleanState.RequiresClean || self.CleanState == ReceiverC.ECleanState.None;

        [Restores(RC, "get_IsCleaned")]
        public static bool Receiver_get_IsCleaned(ref ReceiverC self) =>
            self.CleanState == ReceiverC.ECleanState.Clean || self.CleanState == ReceiverC.ECleanState.PendingClean;

        [Restores(RC, "get_IsStinky")]
        public static bool Receiver_get_IsStinky(ref ReceiverC self) {
            if (self.CleanState == ReceiverC.ECleanState.Clean || self.CleanState == ReceiverC.ECleanState.PendingClean) return false;
            return self.TotalStinkAmount > 0;
        }

        [Restores(RC, "TryClean")]
        public static bool Receiver_TryClean(ref ReceiverC self, int a_timeInMinutes, int a_cleanSourceId) {
            ReceiverC.ECleanState state = self.CleanState;
            if ((state == ReceiverC.ECleanState.Clean || state == ReceiverC.ECleanState.PendingClean) && self.LastCleanTime == a_timeInMinutes)
                return false;
            self.LastCleanTime = a_timeInMinutes;
            self.LastCleanSource = a_cleanSourceId;
            if (state != ReceiverC.ECleanState.Clean) self.CleanState = ReceiverC.ECleanState.PendingClean;
            return true;
        }

        [Restores(RC, "TryStink")]
        public static bool Receiver_TryStink(ref ReceiverC self, int a_timeInMinutes, ref ProviderC a_provider, out bool a_newStinkSource, out int a_totalStinkTime) {
            a_newStinkSource = false;
            a_totalStinkTime = -1;
            if (self.CleanState == ReceiverC.ECleanState.Clean || self.CleanState == ReceiverC.ECleanState.PendingClean) return false;
            self.CleanState = ReceiverC.ECleanState.RequiresClean;
            int index = self.GetOrCreateStinkInfo(a_provider.ActorId, a_timeInMinutes, out a_newStinkSource);
            ReceiverC.StinkInfo info = self.Info[index];
            a_totalStinkTime = a_timeInMinutes - info.LastApplyTime;
            if (info.LastApplyTime == a_timeInMinutes) return false;
            info.LastApplyTime = a_timeInMinutes;
            self.Info[index] = info;
            self.MostRecentProvider = a_provider.ActorId;
            return true;
        }

        [Restores(RC, "GetOrCreateStinkInfo")]
        public static int Receiver_GetOrCreateStinkInfo(ref ReceiverC self, int a_actorId, int a_timeInMinutes, out bool a_newStinkSource) {
            a_newStinkSource = false;
            if (self.Info == null) self.Info = new List<ReceiverC.StinkInfo>();
            for (int i = 0; i < self.Info.Count; i++) {
                if (self.Info[i].ActorId == a_actorId) return i;
            }
            a_newStinkSource = true;
            self.Info.Add(new ReceiverC.StinkInfo { ActorId = a_actorId, StartTime = a_timeInMinutes, LastApplyTime = 0 });
            return self.Info.Count - 1;
        }

        [Restores(RC, "TryChangeStinkAmount")]
        public static bool Receiver_TryChangeStinkAmount(ref ReceiverC self, int a_amount) {
            if (ReceiverC.__f_m_stinkAmount(ref self) == a_amount) return false;
            ReceiverC.__f_m_stinkAmount(ref self) = a_amount;
            return true;
        }

        [Restores(RC, "SetMinStink")]
        public static void Receiver_SetMinStink(ref ReceiverC self, int a_amount) {
            ReceiverC.__f_m_minStinkAmount(ref self) = a_amount;
            self.CleanState = ReceiverC.ECleanState.RequiresClean;
        }

        // ---------------- StinkInfo ----------------

        [Restores(SI, "Serialize")]
        public static void StinkInfo_Serialize(ref ReceiverC.StinkInfo self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(SI, "SerializeChild")]
        public static void StinkInfo_SerializeChild(ref ReceiverC.StinkInfo self, Serializer a_serializer) {
            a_serializer.AddInt(88, ref self.ActorId, 0);
            a_serializer.AddInt(88, ref self.StartTime, 0);
            a_serializer.AddInt(88, ref self.LastApplyTime, 0);
        }

        [Restores(SI, "SetDefaultValues")]
        public static void StinkInfo_SetDefaultValues(ref ReceiverC.StinkInfo self) { }

        // ---------------- leaf outside the area (rule 4) ----------------

        // StinkProviderModule.Component.get_StinkStrength: providers without a module source emit their own receiver stink.
        [Restores(PC, "get_StinkStrength")]
        public static int Provider_get_StinkStrength(ref ProviderC self) {
            if (self.Source != null) return self.Source.Strength;
            if (!ReceiverC.Components.TryGet(self.ActorId, out ReceiverC receiverC)) return 0;
            if (receiverC.CleanState == ReceiverC.ECleanState.PendingClean || receiverC.CleanState == ReceiverC.ECleanState.Clean) return 0;
            // Inlined TotalStinkAmount.
            if (receiverC.CleanState == ReceiverC.ECleanState.RequiresClean || receiverC.CleanState == ReceiverC.ECleanState.None) {
                int min = ReceiverC.__f_m_minStinkAmount(ref receiverC);
                int raw = ReceiverC.__f_m_stinkAmount(ref receiverC);
                return min > raw ? min : raw;
            }
            return 0;
        }
    }
}
