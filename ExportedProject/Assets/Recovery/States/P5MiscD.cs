using System;
using System.Collections.Generic;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Level;
using Core.Logic.Elements;
using Core.Maintenance.Logic;
using Core.Managers.Common;
using Core.Platform;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // par5 "misc" area, part D: Core.Logic.Elements.LogicElement_InteractWithTarget, Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition
    // (all but Execute), Core.Utils.Callback`N.CallbackGroup.Process, Core.Platform.SaveDataNoImp.
    public static class P5MiscD {
        // ------------------------------------------------------------------ LogicElement_InteractWithTarget

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget", ".ctor")]
        public static void InteractWithTarget_Ctor(LogicElement_InteractWithTarget self) {
            LogicElement_InteractWithTarget.__f_m_targetActor(self) = new VariableActor.Ref();
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget", "get_ExposedVariables")]
        public static IEnumerable<VariableRef> InteractWithTarget_get_ExposedVariables(LogicElement_InteractWithTarget self) {
            // <get_ExposedVariables>d__5
            yield return LogicElement_InteractWithTarget.__f_m_targetActor(self);
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget", "TrySetup")]
        public static bool InteractWithTarget_TrySetup<T>(LogicElement_InteractWithTarget self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_InteractWithTarget.__f_m_targetActor(self).GetValue(a_owner);
            if (!ActionsModule.Component.Components.TryGet(target, out ActionsModule.Component _)) return false;
            if (!ActionMapModule.Components.TryGet(a_owner.Agent, out ActionMapModule.Component _)) return false;
            return true;
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget", "CanExecute")]
        public static bool InteractWithTarget_CanExecute<T>(LogicElement_InteractWithTarget self, T a_owner) where T : ILogicOwner {
            return true;
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget", "Execute")]
        public static bool InteractWithTarget_Execute<T>(LogicElement_InteractWithTarget self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // approx: the guard is a generic-context call (self, a_owner) -> bool whose target could not be told apart between
            // CanExecute<T> and TrySetup<T>; CanExecute is used because every sibling element opens Execute with it.
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            ref LogicElement_InteractWithTarget.LogicStateData data = ref self.GetStateDataRef(a_owner);
            return data.LogicComponent.VariableGroup.Group.m_collection.Group.Execute(data.LogicComponent, a_time, out a_success);
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget", "TickLogic")]
        public static bool InteractWithTarget_TickLogic<T>(LogicElement_InteractWithTarget self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref LogicElement_InteractWithTarget.LogicStateData data = ref self.GetStateDataRef(a_owner);
            return data.LogicComponent.VariableGroup.Group.m_collection.Group.Execute(data.LogicComponent, a_time, out a_success);
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget/LogicStateData", "Serialize")]
        public static void InteractWithTargetState_Serialize(ref LogicElement_InteractWithTarget.LogicStateData self, Serializer a_serializer) {
            a_serializer.SerializeStruct(ref self);
        }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget/LogicStateData", "SerializeChild")]
        public static void InteractWithTargetState_SerializeChild(ref LogicElement_InteractWithTarget.LogicStateData self, Serializer a_serializer) {
            int id = self.LogicComponent.ActorId;
            a_serializer.AddInt(14, ref id, 0);
            if (Serializer.__f_m_isReading(a_serializer)) {
                if (!LogicComponent.Components.TryGet(id, out LogicComponent component)) {
                    throw new Exception(string.Format("Unable to find LogicComponent {0}", id));
                }
                self.LogicComponent = component;
            }
        }

        // ------------------------------------------------------------------ LogicElement_GetClosestDirtyPosition (Execute is not restored)

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition", ".ctor")]
        public static void GetClosestDirty_Ctor(LogicElement_GetClosestDirtyPosition self) {
            LogicElement_GetClosestDirtyPosition.__f_m_targetPosition(self) = new VariableLevelPosition.Ref();
            LogicElement_GetClosestDirtyPosition.__f_m_targetCellIndex(self) = new VariableInt.Ref();
        }

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition", "CanExecute")]
        public static bool GetClosestDirty_CanExecute<T>(LogicElement_GetClosestDirtyPosition self, T a_owner) where T : ILogicOwner {
            return true;
        }

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition", "CanTerminateInternal")]
        public static bool GetClosestDirty_CanTerminateInternal<T>(LogicElement_GetClosestDirtyPosition self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner {
            return true;
        }

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition", "ExecuteOnTerminate")]
        public static void GetClosestDirty_ExecuteOnTerminate<T>(LogicElement_GetClosestDirtyPosition self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner {
            if (a_state != LogicElementBase.ExecutionState.AlreadyExecuted) return;
            PositionModule.Component.LevelPosition position = a_owner.Blackboard.GetOrDefault(
                VariableRef.__f_m_guid(LogicElement_GetClosestDirtyPosition.__f_m_targetPosition(self)), default(PositionModule.Component.LevelPosition));
            int cellIndex = a_owner.Blackboard.GetOrDefault(VariableRef.__f_m_guid(LogicElement_GetClosestDirtyPosition.__f_m_targetCellIndex(self)), -1);
            if (cellIndex <= 0) return;
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref position);
            if (level.LevelIndex <= 0) return;
            MaintenanceSystem.InstData inst = MaintenanceSystem.Instance.Data as MaintenanceSystem.InstData;
            if (inst.PendingCleans.TryGetValue(level, out HashSet<int> pending)) pending.Remove(cellIndex);
        }

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition/LogicStateData", "Serialize")]
        public static void GetClosestDirtyState_Serialize(ref LogicElement_GetClosestDirtyPosition.LogicStateData self, Serializer a_serializer) {
            a_serializer.SerializeStruct(ref self);
        }

        // ------------------------------------------------------------------ Core.Utils.Callback`N.CallbackGroup
        // Listeners is the pooled copy made by Callback.Invoke; Process runs it on the main thread and hands the list back.

        [Restores("Core.Utils.Callback`1/CallbackGroup", "Process")]
        public static void CallbackGroup1_Process<T1>(Callback<T1>.CallbackGroup self) {
            foreach (Action<T1> listener in self.Listeners) listener(self.Parameter);
            ThreadSafeListPool<Action<T1>>.Release(self.Listeners);
        }

        [Restores("Core.Utils.Callback`2/CallbackGroup", "Process")]
        public static void CallbackGroup2_Process<T1, T2>(Callback<T1, T2>.CallbackGroup self) {
            foreach (Action<T1, T2> listener in self.Listeners) listener(self.P1, self.P2);
            ThreadSafeListPool<Action<T1, T2>>.Release(self.Listeners);
        }

        [Restores("Core.Utils.Callback`3/CallbackGroup", "Process")]
        public static void CallbackGroup3_Process<T1, T2, T3>(Callback<T1, T2, T3>.CallbackGroup self) {
            foreach (Action<T1, T2, T3> listener in self.Listeners) listener(self.P1, self.P2, self.P3);
            ThreadSafeListPool<Action<T1, T2, T3>>.Release(self.Listeners);
        }

        [Restores("Core.Utils.Callback`4/CallbackGroup", "Process")]
        public static void CallbackGroup4_Process<T1, T2, T3, T4>(Callback<T1, T2, T3, T4>.CallbackGroup self) {
            foreach (Action<T1, T2, T3, T4> listener in self.Listeners) listener(self.P1, self.P2, self.P3, self.P4);
            ThreadSafeListPool<Action<T1, T2, T3, T4>>.Release(self.Listeners);
        }

        [Restores("Core.Utils.Callback`5/CallbackGroup", "Process")]
        public static void CallbackGroup5_Process<T1, T2, T3, T4, T5>(Callback<T1, T2, T3, T4, T5>.CallbackGroup self) {
            foreach (Action<T1, T2, T3, T4, T5> listener in self.Listeners) listener(self.P1, self.P2, self.P3, self.P4, self.P5);
            ThreadSafeListPool<Action<T1, T2, T3, T4, T5>>.Release(self.Listeners);
        }

        // ------------------------------------------------------------------ Core.Platform.SaveDataNoImp (platform without save support)

        [Restores("Core.Platform.SaveDataNoImp", "GetTownProfileList")]
        public static void NoImp_GetTownProfileList(SaveDataNoImp self, Action a_onFailed, Action<List<TownProfileInfo>> a_onSuccess) {
            a_onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "CreateTownProfile")]
        public static void NoImp_CreateTownProfile(SaveDataNoImp self, TownProfileInfo a_info, Action a_onFailed, Action<TownProfileInfo> a_onSuccess) {
            a_onSuccess(a_info);
        }

        [Restores("Core.Platform.SaveDataNoImp", "GetTownProfile")]
        public static void NoImp_GetTownProfile(SaveDataNoImp self, string a_name, Action a_onFailed, Action<TownProfileInfo> a_onSuccess) {
            a_onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "GetTownProfileFileList")]
        public static void NoImp_GetTownProfileFileList(SaveDataNoImp self, TownProfileInfo a_townProfile, Action a_onFailed, Action<List<string>> a_onSuccess) {
            a_onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "SaveTownProfile")]
        public static void NoImp_SaveTownProfile(SaveDataNoImp self, TownProfileInfo a_townProfile, Action a_onFailed, Action a_onSuccess) {
            a_onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "DeleteTownProfile")]
        public static void NoImp_DeleteTownProfile(SaveDataNoImp self, TownProfileInfo a_townProfile, Action a_onFailed, Action a_onSuccess) {
            a_onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "LoadAsync")]
        public static void NoImp_LoadAsync(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile, Action<SaveErrorCode> a_onFailed,
            Action<byte[], byte[], Texture2D> onSuccess) {
            a_onFailed(SaveErrorCode.Error);
        }

        [Restores("Core.Platform.SaveDataNoImp", "LoadAsyncRaw")]
        public static void NoImp_LoadAsyncRaw(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile, Action onFailed, Action<byte[]> onSuccess) {
            onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "SaveAsync")]
        public static void NoImp_SaveAsync(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile, byte[] metaData, byte[] saveFileData,
            int a_saveFileLength, byte[] a_icon, Action<bool> onFailed, Action onSuccess) {
            onFailed(false);
        }

        [Restores("Core.Platform.SaveDataNoImp", "SaveGenericAsync")]
        public static void NoImp_SaveGenericAsync(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile, byte[] saveFileData, Action<bool> onFailed,
            Action onSuccess) {
            onFailed(false);
        }

        [Restores("Core.Platform.SaveDataNoImp", "LoadGenericAsync")]
        public static void NoImp_LoadGenericAsync(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile, Action onFailed, Action<byte[]> onSuccess) {
            onFailed();
        }

        [Restores("Core.Platform.SaveDataNoImp", "LoadMetaDataAsync")]
        public static void NoImp_LoadMetaDataAsync(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile, Action<SaveErrorCode, byte[]> onFailed,
            Action<byte[], Texture2D> onSuccess) {
            onFailed(SaveErrorCode.Error, null);
        }

        [Restores("Core.Platform.SaveDataNoImp", "SaveOptionsAsync")]
        public static void NoImp_SaveOptionsAsync(SaveDataNoImp self, string filename, string a_data, Action<bool> onFailed, Action onSuccess) {
            onFailed?.Invoke(false);
        }

        [Restores("Core.Platform.SaveDataNoImp", "LoadOptionsAsync")]
        public static void NoImp_LoadOptionsAsync(SaveDataNoImp self, string filename, Action<bool> onFailed, Action<string> onSuccess) {
            onFailed(false);
        }
    }
}
