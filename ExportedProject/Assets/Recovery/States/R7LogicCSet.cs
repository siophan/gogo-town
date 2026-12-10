using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Calendar;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.ImportExport;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: state-setting logic elements (SetActive, SetFishingState, ShooPest, SetRandomRotation,
    // SwitchExportMode, SetState, SetVisible, SortStorage, RequestAutoForage, SyncActorUpdate, ProgressTime). The
    // generic bodies read are the LogicComponent instantiations (Owner +44, Agent +48).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCSet {
        const string NS = "Core.GameLogic.Logic.Elements.";

        // ---------------------------------------------------------------- SetActive

        [Restores(NS + "LogicElement_SetActive", ".ctor")]
        public static void SetActive_Ctor(LogicElement_SetActive self) { }

        [Restores(NS + "LogicElement_SetActive", "CanExecute")]
        public static bool SetActive_CanExecute<T>(LogicElement_SetActive self, T a_owner) where T : ILogicOwner {
            ActorComponent actorC = ActorComponent.Components.Get(a_owner.Owner);
            return actorC.IsActive != LogicElement_SetActive.__f_m_active(self);
        }

        [Restores(NS + "LogicElement_SetActive", "Execute")]
        public static bool SetActive_Execute<T>(LogicElement_SetActive self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ActorComponent actorC = ActorComponent.Components.Get(a_owner.Owner);
            actorC.IsActive = LogicElement_SetActive.__f_m_active(self);
            actorC.Commit(true);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SetFishingState

        [Restores(NS + "LogicElement_SetFishingState", ".ctor")]
        public static void SetFishingState_Ctor(LogicElement_SetFishingState self) { }

        [Restores(NS + "LogicElement_SetFishingState", "CanTerminateInternal")]
        public static bool SetFishingState_CanTerminateInternal<T>(LogicElement_SetFishingState self, T a_owner, R7C_ExecState a_state)
            where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_SetFishingState", "CanExecute")]
        public static bool SetFishingState_CanExecute<T>(LogicElement_SetFishingState self, T a_owner) where T : ILogicOwner =>
            FishingModule.Component.Components.Has(a_owner.Agent);

        [Restores(NS + "LogicElement_SetFishingState", "Execute")]
        public static bool SetFishingState_Execute<T>(LogicElement_SetFishingState self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            if (FishingModule.Component.Components.TryGet(a_owner.Agent, out FishingModule.Component fishingC)) {
                fishingC.FishingState = LogicElement_SetFishingState.__f_m_state(self);
                FishingModule.Component.Components.Commit(fishingC, true);
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- ShooPest

        [Restores(NS + "LogicElement_ShooPest", ".ctor")]
        public static void ShooPest_Ctor(LogicElement_ShooPest self) { }

        [Restores(NS + "LogicElement_ShooPest", "CanExecute")]
        public static bool ShooPest_CanExecute<T>(LogicElement_ShooPest self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_ShooPest", "Execute")]
        public static bool ShooPest_Execute<T>(LogicElement_ShooPest self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (PestModule.Component.Components.TryGet(a_owner.Owner, out PestModule.Component pestC)) {
                pestC.ShooCount++;
                pestC.Commit(true);
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SetRandomRotation

        [Restores(NS + "LogicElement_SetRandomRotation", ".ctor")]
        public static void SetRandomRotation_Ctor(LogicElement_SetRandomRotation self) { }

        [Restores(NS + "LogicElement_SetRandomRotation", "CanExecute")]
        public static bool SetRandomRotation_CanExecute<T>(LogicElement_SetRandomRotation self, T a_owner) where T : ILogicOwner =>
            MoveableModule.Component.Components.Has(a_owner.Agent);

        // The agent looks at a random point within one unit (x and z) of where it stands.
        [Restores(NS + "LogicElement_SetRandomRotation", "Execute")]
        public static bool SetRandomRotation_Execute<T>(LogicElement_SetRandomRotation self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            MoveableModule.Component moveC = MoveableModule.Component.Components.Get(a_owner.Agent);
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_owner.Agent);
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition; // inlined in native
            float x = UnityEngine.Random.Range(-1f, 1f);
            float z = UnityEngine.Random.Range(-1f, 1f);
            moveC.SetLookAt(new Vector3(world.x + x, world.y + 0f, world.z + z)); // inlined in native
            moveC.Commit(true);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SwitchExportMode

        [Restores(NS + "LogicElement_SwitchExportMode", ".ctor")]
        public static void SwitchExportMode_Ctor(LogicElement_SwitchExportMode self) { }

        [Restores(NS + "LogicElement_SwitchExportMode", "CanExecute")]
        public static bool SwitchExportMode_CanExecute<T>(LogicElement_SwitchExportMode self, T a_owner) where T : ILogicOwner {
            if (a_owner.Agent < 1 || a_owner.Agent > 4) return false;
            return MiniExportModule.Component.Components.Has(a_owner.Owner);
        }

        // Toggles the export station between auto and manual mode.
        [Restores(NS + "LogicElement_SwitchExportMode", "Execute")]
        public static bool SwitchExportMode_Execute<T>(LogicElement_SwitchExportMode self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            MiniExportModule.Component exportC = MiniExportModule.Component.Components.Get(a_owner.Owner);
            exportC.IsAutoMode = !exportC.IsAutoMode;
            exportC.Commit(true);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SetState

        [Restores(NS + "LogicElement_SetState", ".ctor")]
        public static void SetState_Ctor(LogicElement_SetState self) {
            LogicElement_SetState.__f_m_target(self) = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(NS + "LogicElement_SetState", "CanTerminateInternal")]
        public static bool SetState_CanTerminateInternal<T>(LogicElement_SetState self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_SetState", "CanExecute")]
        public static bool SetState_CanExecute<T>(LogicElement_SetState self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_SetState", "ExecuteOnTerminate")]
        public static void SetState_ExecuteOnTerminate<T>(LogicElement_SetState self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            if (!LogicElement_SetState.__f_m_revertOnTerminate(self)) return;
            if (a_state != R7C_ExecState.Executing && a_state != R7C_ExecState.AlreadyExecuted) return;
            self.Apply(a_owner, !LogicElement_SetState.__f_m_setState(self));
        }

        // Adds (or removes) m_state on the target's actor state set; an exclusive state clears the others first.
        [Restores(NS + "LogicElement_SetState", "Apply")]
        public static void SetState_Apply<T>(LogicElement_SetState self, T a_owner, bool a_setState) where T : ILogicOwner {
            int target = ((ILogicOwner)a_owner).GetLogicAgent(LogicElement_SetState.__f_m_target(self));
            if (!ActorStateModule.Component.Components.TryGet(target, out ActorStateModule.Component stateC)) return;
            if (LogicElement_SetState.__f_m_setAsExclusiveState(self)) stateC.States.Clear();
            if (a_setState) {
                stateC.States.Add(LogicElement_SetState.__f_m_state(self));
            } else {
                stateC.States.Remove(LogicElement_SetState.__f_m_state(self));
            }
            ActorStateModule.Component.Components.Commit(stateC, true);
        }

        [Restores(NS + "LogicElement_SetState", "Execute")]
        public static bool SetState_Execute<T>(LogicElement_SetState self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            self.Apply(a_owner, LogicElement_SetState.__f_m_setState(self));
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SetVisible

        [Restores(NS + "LogicElement_SetVisible", ".ctor")]
        public static void SetVisible_Ctor(LogicElement_SetVisible self) { }

        [Restores(NS + "LogicElement_SetVisible", "get_ElementEditorDescription")]
        public static string SetVisible_get_ElementEditorDescription(LogicElement_SetVisible self) =>
            string.Format("Set {0} to {1}", LogicElement_SetVisible.__f_m_target(self), LogicElement_SetVisible.__f_m_visibleState(self) ? "Visible" : "Hidden");

        [Restores(NS + "LogicElement_SetVisible", "CanExecute")]
        public static bool SetVisible_CanExecute<T>(LogicElement_SetVisible self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_SetVisible", "ExecuteOnTerminate")]
        public static void SetVisible_ExecuteOnTerminate<T>(LogicElement_SetVisible self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            if (!LogicElement_SetVisible.__f_m_revertOnTerminate(self)) return;
            if (a_state != R7C_ExecState.Executing && a_state != R7C_ExecState.AlreadyExecuted) return;
            int target = ((ILogicOwner)a_owner).GetLogicAgent(LogicElement_SetVisible.__f_m_target(self));
            VisualModule.Component.ShowHide(target, !LogicElement_SetVisible.__f_m_visibleState(self), true); // Apply inlined
        }

        [Restores(NS + "LogicElement_SetVisible", "Apply")]
        public static void SetVisible_Apply(LogicElement_SetVisible self, int a_targetId, bool a_visibleState) {
            VisualModule.Component.ShowHide(a_targetId, a_visibleState, true);
        }

        [Restores(NS + "LogicElement_SetVisible", "Execute")]
        public static bool SetVisible_Execute<T>(LogicElement_SetVisible self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = ((ILogicOwner)a_owner).GetLogicAgent(LogicElement_SetVisible.__f_m_target(self));
            VisualModule.Component.ShowHide(target, LogicElement_SetVisible.__f_m_visibleState(self), true); // Apply inlined
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SortStorage

        [Restores(NS + "LogicElement_SortStorage", ".ctor")]
        public static void SortStorage_Ctor(LogicElement_SortStorage self) { }

        [Restores(NS + "LogicElement_SortStorage", "CanExecute")]
        public static bool SortStorage_CanExecute<T>(LogicElement_SortStorage self, T a_owner) where T : ILogicOwner {
            if (!StorageModule.Component.Components.TryGet(a_owner.Owner, out StorageModule.Component storageC)) return false;
            List<ItemStorage<ItemActorType>.Item> items = ItemStorage<ItemActorType>.__f_m_items(storageC.StoredItems);
            return items != null && items.Count != 0;
        }

        [Restores(NS + "LogicElement_SortStorage", "Execute")]
        public static bool SortStorage_Execute<T>(LogicElement_SortStorage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            StorageModule.Component storageC = StorageModule.Component.Components.Get(a_owner.Owner);
            storageC.StoredItems.Sort(storageC.ActorId);
            StorageModule.Component.Components.Commit(storageC, true);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- RequestAutoForage

        [Restores(NS + "LogicElement_RequestAutoForage", ".ctor")]
        public static void RequestAutoForage_Ctor(LogicElement_RequestAutoForage self) { }

        // An idle auto forager that needs manual activation.
        [Restores(NS + "LogicElement_RequestAutoForage", "CanExecute")]
        public static bool RequestAutoForage_CanExecute<T>(LogicElement_RequestAutoForage self, T a_owner) where T : ILogicOwner {
            if (!AutoForagerModule.Component.Components.TryGet(a_owner.Owner, out AutoForagerModule.Component foragerC)) return false;
            if (!foragerC.Source.ManualActivationRequired) return false;
            return foragerC.State == AutoForagerModule.Component.EState.Idle;
        }

        [Restores(NS + "LogicElement_RequestAutoForage", "Execute")]
        public static bool RequestAutoForage_Execute<T>(LogicElement_RequestAutoForage self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            AutoForagerModule.Component foragerC = AutoForagerModule.Component.Components.Get(a_owner.Owner);
            foragerC.ManualActivationRequested = true;
            foragerC.Commit(true);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- SyncActorUpdate

        [Restores(NS + "LogicElement_SyncActorUpdate", ".ctor")]
        public static void SyncActorUpdate_Ctor(LogicElement_SyncActorUpdate self) { }

        [Restores(NS + "LogicElement_SyncActorUpdate", "CanTerminateInternal")]
        public static bool SyncActorUpdate_CanTerminateInternal<T>(LogicElement_SyncActorUpdate self, T a_owner, R7C_ExecState a_state)
            where T : ILogicOwner => false;

        [Restores(NS + "LogicElement_SyncActorUpdate", "CanExecute")]
        public static bool SyncActorUpdate_CanExecute<T>(LogicElement_SyncActorUpdate self, T a_owner) where T : ILogicOwner => true;

        // Online co-op host only: when the owner (or the driver of the owner vehicle) is a local player, tells the
        // clients to begin / end syncing the agent; a remote player agent becomes server authoritative on begin.
        [Restores(NS + "LogicElement_SyncActorUpdate", "Execute")]
        public static bool SyncActorUpdate_Execute<T>(LogicElement_SyncActorUpdate self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            a_success = true;
            if (!NetworkState.IsOnlineCoopHost) return true;
            int actor = a_owner.Owner;
            if (VehicleModule.Component.Components.TryGet(actor, out VehicleModule.Component vehicleC) && vehicleC.DriverActorId > 0) {
                actor = vehicleC.DriverActorId;
            }
            int agent = a_owner.Agent;
            if (!SingletonManager<PlayerManager>.Instance.IsLocalPlayer(actor)) return true;
            if (self.State != (LogicElement_SyncActorUpdate.UpdateState)0) {
                NetworkMessage_EndSyncActorUpdate end = new NetworkMessage_EndSyncActorUpdate();
                end.Value = agent;
                NetworkMessage.SendMessage((NetworkMessage.MessageType)110, ((INetworkMessage)end).Serialize(), true);
                return true;
            }
            NetworkMessage_BeginSyncActorUpdate begin = new NetworkMessage_BeginSyncActorUpdate();
            begin.TargetId = agent;
            begin.GameTime = Time.unscaledTime;
            NetworkMessage.SendMessage((NetworkMessage.MessageType)109, ((INetworkMessage)begin).Serialize(), true);
            if (SingletonManager<PlayerManager>.Instance.IsRemotePlayer(agent)) {
                SingletonManager<ServerManager>.Instance.AddServerAuthoritativeActor(agent);
            }
            return true;
        }

        // ---------------------------------------------------------------- ProgressTime

        [Restores(NS + "LogicElement_ProgressTime", ".ctor")]
        public static void ProgressTime_Ctor(LogicElement_ProgressTime self) {
            LogicElement_ProgressTime.__f_m_hours(self) = new VariableInt.Ref();
            LogicElement_ProgressTime.__f_m_minutes(self) = new VariableInt.Ref();
        }

        [Restores(NS + "LogicElement_ProgressTime", "CanExecute")]
        public static bool ProgressTime_CanExecute<T>(LogicElement_ProgressTime self, T a_owner) where T : ILogicOwner =>
            a_owner.Agent == Actor.__f_m_id(SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer);

        // The local primary player sleeps m_hours:m_minutes forward.
        [Restores(NS + "LogicElement_ProgressTime", "Execute")]
        public static bool ProgressTime_Execute<T>(LogicElement_ProgressTime self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            int hours = LogicElement_ProgressTime.__f_m_hours(self).GetValue(a_owner);
            int minutes = LogicElement_ProgressTime.__f_m_minutes(self).GetValue(a_owner);
            CalendarData data = calendar.m_data;
            calendar.SleepTo(data.SecondsPerMinute * data.MinutesPerHour * hours + minutes * data.SecondsPerMinute);
            a_success = true;
            return true;
        }
    }
}
