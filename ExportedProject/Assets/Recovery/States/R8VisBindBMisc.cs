using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Story;
using Core.Utils;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using MaterialOp = Core.Visuals.Types.Components.VisualBindAction_MaterialColour.MaterialOp;
using GameFlagData = Core.Common.Data.DataSourceValue<Core.Story.GameFlagCollection.GameFlag>.Data;

namespace GGT.Recovery.States {
    // Round 8 (visbindB): actor visual binds M-Z, part 2 (tutorial state, mana harvester, story active, material colour, ctors).
    public static class R8VisBindBMisc {
        // ================= small constructors =================
        [Restores("Core.Visuals.Types.Components.PositionUpdateBind", ".ctor")]
        public static void PositionUpdateBind_Ctor(PositionUpdateBind self) => self.m_eventId = -1;

        [Restores("Core.Visuals.Types.Components.StateBind", ".ctor")]
        public static void StateBind_Ctor(StateBind self) => self.m_eventId = -1;

        [Restores("Core.Visuals.Types.Components.Progress.VisualBindAction_ProgressBindable", ".ctor")]
        public static void ProgressBindable_Ctor(Core.Visuals.Types.Components.Progress.VisualBindAction_ProgressBindable self) { }

        // ================= TutorialStateBind =================
        const string TSB = "Core.Visuals.Types.Components.TutorialStateBind";

        [Restores(TSB, ".ctor")]
        public static void TSB_Ctor(TutorialStateBind self) => self.m_eventId = -1;

        [Restores(TSB, "OnSetBindsInternal")]
        public static void TSB_OnSetBindsInternal(TutorialStateBind self, bool a_isFreshlyCreated) {
            self.m_eventId = self.AddListener<TutorialStateModule.Component>(new EventDelegate(self.OnStateChanged));
            self.InformActions(self.GetActiveState(self.m_eventId), true);
        }

        [Restores(TSB, "GetActiveState")]
        public static bool TSB_GetActiveState(TutorialStateBind self, int a_actorId) {
            if (!TutorialStateModule.Component.Components.TryGet(a_actorId, out TutorialStateModule.Component state)) return false;
            return state.State == self.m_onState;
        }

        [Restores(TSB, "OnClearBindsInternal")]
        public static void TSB_OnClearBindsInternal(TutorialStateBind self) {
            self.RemoveListener<TutorialStateModule.Component>(self.m_eventId, new EventDelegate(self.OnStateChanged));
            self.m_eventId = -1;
        }

        [Restores(TSB, "OnStateChanged")]
        public static void TSB_OnStateChanged(TutorialStateBind self, int a_actorid) => self.InformActions(self.GetActiveState(a_actorid), false);

        // ================= ManaHarvesterBind =================
        const string MHB = "Core.Visuals.Types.Components.ManaHarvesterBind";

        [Restores(MHB, ".ctor")]
        public static void MHB_Ctor(ManaHarvesterBind self) => self.m_autoForarageID = -1;

        [Restores(MHB, "OnSetBindsInternal")]
        public static void MHB_OnSetBindsInternal(ManaHarvesterBind self, bool a_isFreshlyCreated) {
            self.m_autoForarageID = self.AddListener<AutoForagerModule.Component>(new EventDelegate(self.OnAutoForageUpdated));
            if (self.m_autoForarageID != -1) self.EvaluateAutoForageState(self.m_autoForarageID, a_isFreshlyCreated);
        }

        [Restores(MHB, "OnClearBindsInternal")]
        public static void MHB_OnClearBindsInternal(ManaHarvesterBind self) {
            self.RemoveListener<AutoForagerModule.Component>(self.m_autoForarageID, new EventDelegate(self.OnAutoForageUpdated));
            self.m_autoForarageID = -1;
        }

        [Restores(MHB, "OnAutoForageUpdated")]
        public static void MHB_OnAutoForageUpdated(ManaHarvesterBind self, int a_actorid) => self.EvaluateAutoForageState(a_actorid, false);

        // States 0-2 light the active indicator, state 3 the inactive one; the dial turns 30..330 degrees with the collect progress.
        [Restores(MHB, "EvaluateAutoForageState")]
        public static void MHB_EvaluateAutoForageState(ManaHarvesterBind self, int a_actorid, bool a_isFreshlyCreated) {
            if (!AutoForagerModule.Component.Components.TryGet(a_actorid, out AutoForagerModule.Component forager)) return;
            uint state = (uint)forager.State;
            if (state <= 2) {
                self.m_activeIndicator.SetActive(true);
                self.m_inactiveIndicator.SetActive(false);
            } else if (state == 3) {
                self.m_activeIndicator.SetActive(false);
                self.m_inactiveIndicator.SetActive(true);
            }
            float total = forager.TotalTimeToCollect;
            float t = total > 0f ? (total - forager.TimeToCollect) / total : 0f;
            if (0.001f > t) t = 0.001f;
            else if (t > 0.999f) t = 0.999f;
            self.m_productionDial.localRotation = Quaternion.Euler(0f, 0f, -(t * 300f + 30f));
        }

        [Restores(MHB, "SetActivityIndicator")]
        public static void MHB_SetActivityIndicator(ManaHarvesterBind self, bool a_isActive) {
            self.m_activeIndicator.SetActive(a_isActive);
            self.m_inactiveIndicator.SetActive(!a_isActive);
        }

        // ================= StoryActiveBind =================
        const string SAB = "Core.Visuals.Types.Components.StoryActiveBind";

        [Restores(SAB, ".ctor")]
        public static void SAB_Ctor(StoryActiveBind self) { }

        [Restores(SAB, "OnSetBindsInternal")]
        public static void SAB_OnSetBindsInternal(StoryActiveBind self, bool a_isFreshlyCreated) {
            switch (self.m_storyEventType) {
                case StoryActiveBind.StoryEventType.Flag_TRUE:
                    SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.AddListener(new Action<UID, bool>(self.EVENT_OnFlagChangedTRUE));
                    break;
                case StoryActiveBind.StoryEventType.Flag_FALSE:
                    SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.AddListener(new Action<UID, bool>(self.EVENT_OnFlagChangedFALSE));
                    break;
                case StoryActiveBind.StoryEventType.StoryComplete:
                    SingletonManager<StoryManager>.Instance.OnStoryComplete.AddListener(new Action<StoryExecutor>(self.EVENT_OnStoryComplete));
                    break;
            }
            // Native logs this on every bind (the shipped build does too).
            Core.Debugging.Log.Error((object)"BIND", (UnityEngine.Object)null);
        }

        [Restores(SAB, "OnClearBindsInternal")]
        public static void SAB_OnClearBindsInternal(StoryActiveBind self) {
            switch (self.m_storyEventType) {
                case StoryActiveBind.StoryEventType.Flag_TRUE:
                    SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.RemoveListener(new Action<UID, bool>(self.EVENT_OnFlagChangedTRUE));
                    break;
                case StoryActiveBind.StoryEventType.Flag_FALSE:
                    SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.RemoveListener(new Action<UID, bool>(self.EVENT_OnFlagChangedFALSE));
                    break;
                case StoryActiveBind.StoryEventType.StoryComplete:
                    SingletonManager<StoryManager>.Instance.OnStoryComplete.RemoveListener(new Action<StoryExecutor>(self.EVENT_OnStoryComplete));
                    break;
            }
        }

        [Restores(SAB, "EVENT_OnStoryComplete")]
        public static void SAB_EVENT_OnStoryComplete(StoryActiveBind self, StoryExecutor a_executor) {
            if (a_executor.Target == self.m_storyRef) self.InformActions(true, false);
        }

        [Restores(SAB, "EVENT_OnFlagChangedTRUE")]
        public static void SAB_EVENT_OnFlagChangedTRUE(StoryActiveBind self, UID a_flagID, bool a_isSet) {
            if (!a_isSet) return;
            var flags = SingletonManager<StoryManager>.Instance.Collection.m_gameFlagCollection;
            if (!self.m_gameFlag.TryResolve(flags, out GameFlagData flag)) return;
            if (GameFlagData.__f_m_uid(flag) == a_flagID) self.InformActions(true, false);
        }

        [Restores(SAB, "EVENT_OnFlagChangedFALSE")]
        public static void SAB_EVENT_OnFlagChangedFALSE(StoryActiveBind self, UID a_flagID, bool a_isSet) {
            if (a_isSet) return;
            var flags = SingletonManager<StoryManager>.Instance.Collection.m_gameFlagCollection;
            if (!self.m_gameFlag.TryResolve(flags, out GameFlagData _)) return;
            if (self.m_gameFlag.ItemId == a_flagID) self.InformActions(true, false);
        }

        // ================= VisualBindAction_MaterialColour =================
        const string VMC = "Core.Visuals.Types.Components.VisualBindAction_MaterialColour";

        [Restores(VMC, ".ctor")]
        public static void VMC_Ctor(VisualBindAction_MaterialColour self) { }

        [Restores(VMC, "SetData")]
        public static void VMC_SetData(VisualBindAction_MaterialColour self, Color a_data) {
            var ops = self.m_matOps;
            for (int i = 0; i < ops.Length; i++) {
                MaterialOp op = ops[i];
                op.EnsureMaterialInstance();
                MaterialOp.__f_m_matInstance(op).SetColor(op.m_colorShaderParameter, a_data);
            }
        }

        [Restores(VMC, "ClearData")]
        public static void VMC_ClearData(VisualBindAction_MaterialColour self) {
            var ops = self.m_matOps;
            for (int i = 0; i < ops.Length; i++) {
                MaterialOp op = ops[i];
                op.EnsureMaterialInstance();
                MaterialOp.__f_m_matInstance(op).SetColor(op.m_colorShaderParameter, op.m_clearColor);
            }
        }

        [Restores(VMC, "OnDestroy")]
        public static void VMC_OnDestroy(VisualBindAction_MaterialColour self) {
            var ops = self.m_matOps;
            if (ops == null) return;
            for (int i = 0; i < ops.Length; i++) {
                MaterialOp op = ops[i];
                // Inlined MaterialOp.DestroyInstance.
                Material mat = MaterialOp.__f_m_matInstance(op);
                if (mat == null) continue;
                if (!Application.isPlaying) UnityEngine.Object.DestroyImmediate(mat);
                else UnityEngine.Object.Destroy(mat);
                MaterialOp.__f_m_matInstance(op) = null;
            }
        }

        // ================= VisualBindAction_MaterialColour.MaterialOp =================
        const string MOP = VMC + "/MaterialOp";

        [Restores(MOP, ".ctor")]
        public static void MOP_Ctor(MaterialOp self) => self.m_clearColor = new Color(0.66f, 0.66f, 0.66f, 1f);

        // Swaps the target slot of the renderer for a private copy of its shared material.
        [Restores(MOP, "EnsureMaterialInstance")]
        public static void MOP_EnsureMaterialInstance(MaterialOp self) {
            if (MaterialOp.__f_m_matInstance(self) != null) return;
            Material[] mats = self.m_targetRenderer.sharedMaterials;
            MaterialOp.__f_m_matInstance(self) = new Material(mats[self.m_targetMaterialID]);
            mats[self.m_targetMaterialID] = MaterialOp.__f_m_matInstance(self);
            self.m_targetRenderer.sharedMaterials = mats;
        }

        [Restores(MOP, "SetColor")]
        public static void MOP_SetColor(MaterialOp self, Color a_data) {
            self.EnsureMaterialInstance();
            MaterialOp.__f_m_matInstance(self).SetColor(self.m_colorShaderParameter, a_data);
        }

        [Restores(MOP, "ClearColor")]
        public static void MOP_ClearColor(MaterialOp self) {
            self.EnsureMaterialInstance();
            MaterialOp.__f_m_matInstance(self).SetColor(self.m_colorShaderParameter, self.m_clearColor);
        }

        [Restores(MOP, "DestroyInstance")]
        public static void MOP_DestroyInstance(MaterialOp self) {
            Material mat = MaterialOp.__f_m_matInstance(self);
            if (mat == null) return;
            if (!Application.isPlaying) UnityEngine.Object.DestroyImmediate(mat);
            else UnityEngine.Object.Destroy(mat);
            MaterialOp.__f_m_matInstance(self) = null;
        }
    }
}
