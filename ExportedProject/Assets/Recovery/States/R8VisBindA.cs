using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Common;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Visuals.Types.Components;
using Core.Visuals.Types.Components.Actions;
using Core.Visuals.Types.Components.Progress;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Pass 8 (visbindA): visual binds Core.Visuals.Types.Components.* A-L, translated from the native disassembly.
    // This file: ActorVisualBind base virtuals, ActorVisualBind_Progress and other small binds.
    public static class R8VisBindA {
        const string TB = "Core.Visuals.Types.Components.ActorVisualBind";
        const string TP = "Core.Visuals.Types.Components.ActorVisualBind_Progress";

        // =====================================================================================
        // ActorVisualBind: the base virtuals are empty natively (OnSet/OnClearBindsInternal are abstract).
        // =====================================================================================
        [Restores(TB, "InitInternal")]
        public static void Bind_InitInternal(ActorVisualBind self) { }

        [Restores(TB, "OnGhostSetupInternal")]
        public static void Bind_OnGhostSetupInternal(ActorVisualBind self) { }

        [Restores(TB, "GhostSetupOffInternal")]
        public static void Bind_GhostSetupOffInternal(ActorVisualBind self) { }

        [Restores(TB, "OnBindSetPostUpdateInternal")]
        public static void Bind_OnBindSetPostUpdateInternal(ActorVisualBind self) { }

        [Restores(TB, "InformActionInternal")]
        public static void Bind_InformActionInternal(ActorVisualBind self, VisualBindAction a_action, bool a_active, bool a_force) { }

        [Restores(TB, ".ctor")]
        public static void Bind_Ctor(ActorVisualBind self) { }

        // =====================================================================================
        // ActorVisualBind_Progress (recipe / auto-forager progress, 0x180af0d00..0x180af1690)
        // =====================================================================================
        [Restores(TP, ".ctor")]
        public static void Progress_Ctor(ActorVisualBind_Progress self) {
            self.m_eventId = -1;
            self.m_prevProgress = -1f;
        }

        [Restores(TP, "GetProgress")]
        public static float Progress_GetProgress(ActorVisualBind_Progress self, CalendarTime a_time) {
            switch (self.m_mode) {
                case ActorVisualBind_Progress.EMode.None:
                    return 0f;
                case ActorVisualBind_Progress.EMode.RecipeProgress: {
                    RecipeProgressComponent recipeC = RecipeProgressComponent.Components.Get(self.m_actorId);
                    return recipeC.GetProgress(a_time);
                }
                case ActorVisualBind_Progress.EMode.ForageProgress: {
                    AutoForagerModule.Component forageC = AutoForagerModule.Component.Components.Get(self.m_actorId);
                    float total = forageC.TotalTimeToCollect;
                    if (total > 0f) return (total - forageC.TimeToCollect) / total;
                    return 0f;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(TP, "OnSetBindsInternal")]
        public static void Progress_OnSetBindsInternal(ActorVisualBind_Progress self, bool a_isFreshlyCreated) {
            self.m_mode = ActorVisualBind_Progress.EMode.None;
            if (RecipeProgressComponent.Components.Has(self.m_actorId)) {
                self.m_eventId = self.AddListener<RecipeProgressComponent>(new EventDelegate(self.EVENT_OnProgressUpdated));
                self.m_mode = ActorVisualBind_Progress.EMode.RecipeProgress;
            } else if (AutoForagerModule.Component.Components.Has(self.m_actorId)) {
                self.m_eventId = self.AddListener<AutoForagerModule.Component>(new EventDelegate(self.EVENT_OnProgressUpdated));
                self.m_mode = ActorVisualBind_Progress.EMode.ForageProgress;
            }
            if (self.m_mode != ActorVisualBind_Progress.EMode.None) {
                // Inlined UpdateManager.Add(this, UPDATE).
                UpdateManager updates = SingletonManager<UpdateManager>.Instance;
                updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            }
            self.EVENT_OnProgressUpdated(self.m_eventId);
        }

        [Restores(TP, "OnClearBindsInternal")]
        public static void Progress_OnClearBindsInternal(ActorVisualBind_Progress self) {
            switch (self.m_mode) {
                case ActorVisualBind_Progress.EMode.None:
                    break;
                case ActorVisualBind_Progress.EMode.RecipeProgress:
                    self.RemoveListener<RecipeProgressComponent>(self.m_eventId, new EventDelegate(self.EVENT_OnProgressUpdated));
                    break;
                case ActorVisualBind_Progress.EMode.ForageProgress:
                    self.RemoveListener<AutoForagerModule.Component>(self.m_eventId, new EventDelegate(self.EVENT_OnProgressUpdated));
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (self.m_mode != ActorVisualBind_Progress.EMode.None) {
                // Inlined UpdateManager.Remove(this, UPDATE).
                UpdateManager updates = SingletonManager<UpdateManager>.Instance;
                updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            }
            self.m_prevProgress = -1f;
            self.m_eventId = -1;
            self.m_mode = ActorVisualBind_Progress.EMode.None;
        }

        [Restores(TP, "OnUpdate")]
        public static void Progress_OnUpdate(ActorVisualBind_Progress self) => self.EVENT_OnProgressUpdated(self.m_eventId);

        // Inlined m_showEvent.Value: no override = always shown, else the comparison against the current progress.
        static bool Progress_IsShown(ActorVisualBind_Progress self) {
            if (!self.m_showEvent.Override) return true;
            Core.GameLogic.Logic.Comparisons.FloatComparison comparison = OverrideValue<Core.GameLogic.Logic.Comparisons.FloatComparison>.__f_m_value(ref self.m_showEvent);
            float progress = self.GetProgress(SingletonManager<CalendarManager>.Instance.m_time);
            return comparison.Evaluate(progress);
        }

        [Restores(TP, "EVENT_OnProgressUpdated")]
        public static void Progress_EVENT_OnProgressUpdated(ActorVisualBind_Progress self, int a_actorId) {
            float progress = self.GetProgress(SingletonManager<CalendarManager>.Instance.m_time);
            if (Mathf.Approximately(self.m_prevProgress, progress)) return;
            self.InformActions(Progress_IsShown(self), false);
            self.m_prevProgress = progress;
        }

        [Restores(TP, "InformActions")]
        public static void Progress_InformActions(ActorVisualBind_Progress self, bool a_force) =>
            ((ActorVisualBind)self).InformActions(Progress_IsShown(self), a_force);

        [Restores(TP, "InformActionInternal")]
        public static void Progress_InformActionInternal(ActorVisualBind_Progress self, VisualBindAction a_action, bool a_active, bool a_force) {
            if (a_action is VisualBindAction_ProgressBindable bindable)
                bindable.OnProgressChanged(self.GetProgress(SingletonManager<CalendarManager>.Instance.m_time));
        }
    }
}
