using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Transitions.Subways;
using Core.UserIcons;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Round 8 (visbindB): actor visual binds M-Z, part 1 (production anim, storage, stat, user/station icon, recipe stock).
    public static class R8VisBindB {
        // ================= ProductionAnimBind =================
        const string PAB = "Core.Visuals.Types.Components.ProductionAnimBind";

        [Restores(PAB, ".ctor")]
        public static void PAB_Ctor(ProductionAnimBind self) {
            self.m_eventIdRecipe = -1;
            self.m_eventIdState = -1;
        }

        [Restores(PAB + "/TimedVisTrigger", ".ctor")]
        public static void PAB_TimedVisTrigger_Ctor(ProductionAnimBind.TimedVisTrigger self) { }

        [Restores(PAB, "OnSetBindsInternal")]
        public static void PAB_OnSetBindsInternal(ProductionAnimBind self, bool a_isFreshlyCreated) {
            self.m_eventIdRecipe = self.AddListener<RecipeProgressComponent>(new EventDelegate(self.OnProgressUpdated));
            if (self.m_eventIdRecipe != -1) {
                RecipeProgressComponent progress = RecipeProgressComponent.Components.Get(self.m_eventIdRecipe);
                float prev = Core.Calendar.TimeCounter.__f_LockedPercent(ref progress.ProgressCounter);
                if (prev < 0f) prev = self.GetProgress();
                self.m_prevProgress = prev;
                self.EvaluateProgress(true);
                // Inlined UpdateManager.Add(this, UPDATE).
                UpdateManager updates = SingletonManager<UpdateManager>.Instance;
                updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            }
            self.m_eventIdState = self.AddListener<ActorStateModule.Component>(new EventDelegate(self.OnStateUpdated));
            if (self.m_eventIdState != -1) self.EvaluateState(self.m_eventIdState, a_isFreshlyCreated);
        }

        [Restores(PAB, "OnClearBindsInternal")]
        public static void PAB_OnClearBindsInternal(ProductionAnimBind self) {
            // Inlined UpdateManager.Remove(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            self.RemoveListener<RecipeProgressComponent>(self.m_eventIdRecipe, new EventDelegate(self.OnProgressUpdated));
            self.RemoveListener<ActorStateModule.Component>(self.m_eventIdState, new EventDelegate(self.OnStateUpdated));
            self.m_prevProgress = 0f;
            self.m_prevTarget = 0f;
            self.m_eventIdRecipe = -1;
            self.m_eventIdState = -1;
        }

        [Restores(PAB, "GetProgress")]
        public static float PAB_GetProgress(ProductionAnimBind self) {
            if (RecipeProgressComponent.Components.TryGet(self.m_eventIdRecipe, out RecipeProgressComponent progress))
                return progress.GetProgress(SingletonManager<Core.Calendar.CalendarManager>.Instance.m_time);
            return 0f;
        }

        [Restores(PAB, "OnProgressUpdated")]
        public static void PAB_OnProgressUpdated(ProductionAnimBind self, int a_actorid) => self.EvaluateProgress(false);

        [Restores(PAB, "OnStateUpdated")]
        public static void PAB_OnStateUpdated(ProductionAnimBind self, int a_actorid) => self.EvaluateState(self.m_eventIdState, false);

        [Restores(PAB, "OnUpdate")]
        public static void PAB_OnUpdate(ProductionAnimBind self) {
            if (!RecipeProgressComponent.Components.TryGet(self.m_eventIdRecipe, out RecipeProgressComponent progress)) return;
            if (progress.CurrentRecipe) self.EvaluateProgress(false);
        }

        // Eases the clip time towards the recipe progress (locked percent while the recipe is locked) and fires the timed triggers.
        [Restores(PAB, "EvaluateProgress")]
        public static void PAB_EvaluateProgress(ProductionAnimBind self, bool a_force) {
            float progress = self.GetProgress();
            if (!a_force && Mathf.Approximately(self.m_prevProgress, progress)) return;
            float prev = self.m_prevProgress;
            if (self.m_animState == null) {
                self.m_animState = self.m_animancerComponentRef.Play(self.m_animClip);
                self.m_animState.Speed = 0f;
            }
            if (RecipeProgressComponent.Components.TryGet(self.m_eventIdRecipe, out RecipeProgressComponent component)) {
                float target = Core.Calendar.TimeCounter.__f_LockedPercent(ref component.ProgressCounter);
                if (!(target < 0f)) {
                    bool wrapped = false;
                    if (self.m_prevTarget > target && (double)prev < 0.95) {
                        target = 1f;
                        wrapped = true;
                    }
                    float t = Time.deltaTime;
                    if (0f > t) t = 0f;
                    else if (t > 1f) t = 1f;
                    progress = (target - prev) * t + prev;
                    if (!wrapped) self.m_prevTarget = target;
                }
            }
            self.m_prevProgress = progress;
            self.m_animState.Time = self.m_animState.Length * progress;
            self.EvaluateTimedEvents(prev, progress);
        }

        [Restores(PAB, "EvaluateTimedEvents")]
        public static void PAB_EvaluateTimedEvents(ProductionAnimBind self, float a_prevProgress, float a_currentProgress) {
            if (a_prevProgress > a_currentProgress) return;
            var timed = self.m_timedTriggers;
            for (int i = 0; i < timed.Length; i++) {
                var entry = timed[i];
                if (entry.TriggerProgressTime >= a_prevProgress && a_currentProgress >= entry.TriggerProgressTime)
                    entry.Trigger.TriggerPlay(false);
            }
        }

        [Restores(PAB, "EvaluateState")]
        public static void PAB_EvaluateState(ProductionAnimBind self, int a_actorid, bool a_isFreshlyCreated) {
            bool working = ActorStateModule.Component.Is(a_actorid, ActorStateModule.EState.Working, false);
            var onWorking = self.m_onWorkingTriggers;
            if (onWorking != null && onWorking.Length != 0) {
                if (!working) {
                    for (int i = 0; i < onWorking.Length; i++) onWorking[i].TriggerStop();
                } else {
                    for (int i = 0; i < onWorking.Length; i++) onWorking[i].TriggerPlay(a_isFreshlyCreated);
                }
            }
            var timed = self.m_timedTriggers;
            if (timed != null && timed.Length != 0 && !working) {
                for (int i = 0; i < timed.Length; i++) timed[i].Trigger.TriggerStop();
            }
        }

        // ================= StorageBind =================
        const string SB = "Core.Visuals.Types.Components.StorageBind";

        [Restores(SB, ".ctor")]
        public static void SB_Ctor(StorageBind self) => self.m_eventId = -1;

        [Restores(SB, "OnSetBindsInternal")]
        public static void SB_OnSetBindsInternal(StorageBind self, bool a_isFreshlyCreated) {
            self.m_eventId = self.AddListener<StorageModule.Component>(new EventDelegate(self.OnStorageUpdated));
            bool active = self.m_eventId != -1 && self.GetActiveState(self.m_eventId);
            self.InformActions(active, true);
        }

        static bool StorageState(StorageBind self, int a_actorId) {
            StorageModule.Component storage = StorageModule.Component.Components.Get(a_actorId);
            switch (self.m_storageState) {
                case StorageBind.StorageState.Empty: return storage.StoredItems.Count == 0;
                case StorageBind.StorageState.Full: return storage.IsFull;
                default: return storage.StoredItems.Count != 0;
            }
        }

        [Restores(SB, "GetActiveState")]
        public static bool SB_GetActiveState(StorageBind self, int a_actorId) => StorageState(self, a_actorId);

        [Restores(SB, "OnClearBindsInternal")]
        public static void SB_OnClearBindsInternal(StorageBind self) {
            self.RemoveListener<StorageModule.Component>(self.m_eventId, new EventDelegate(self.OnStorageUpdated));
            self.m_eventId = -1;
        }

        [Restores(SB, "OnStorageUpdated")]
        public static void SB_OnStorageUpdated(StorageBind self, int a_actorid) => self.InformActions(self.GetActiveState(a_actorid), false);

        // ================= StorageBindBackpack =================
        const string SBB = "Core.Visuals.Types.Components.StorageBindBackpack";

        [Restores(SBB, ".ctor")]
        public static void SBB_Ctor(StorageBindBackpack self) => self.m_eventId = -1;

        [Restores(SBB, "OnSetBindsInternal")]
        public static void SBB_OnSetBindsInternal(StorageBindBackpack self, bool a_isFreshlyCreated) {
            self.m_eventIdBackpack = self.AddListener<NPCDefinitionModule.Component>(new EventDelegate(self.OnStorageUpdated));
            // Inlined StorageBind.OnSetBindsInternal.
            self.m_eventId = self.AddListener<StorageModule.Component>(new EventDelegate(self.OnStorageUpdated));
            bool active = self.m_eventId != -1 && self.GetActiveState(self.m_eventId);
            self.InformActions(active, true);
        }

        [Restores(SBB, "OnClearBindsInternal")]
        public static void SBB_OnClearBindsInternal(StorageBindBackpack self) {
            self.RemoveListener<NPCDefinitionModule.Component>(self.m_eventIdBackpack, new EventDelegate(self.OnStorageUpdated));
            // Inlined StorageBind.OnClearBindsInternal.
            self.RemoveListener<StorageModule.Component>(self.m_eventId, new EventDelegate(self.OnStorageUpdated));
            self.m_eventId = -1;
        }

        [Restores(SBB, "IsBackpackForcedVisible")]
        public static bool SBB_IsBackpackForcedVisible(StorageBindBackpack self, int a_actorId) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npc)) return false;
            return NPCDefinitionModule.Component.__f_m_backpackForcedVisible(ref npc);
        }

        [Restores(SBB, "GetActiveState")]
        public static bool SBB_GetActiveState(StorageBindBackpack self, int a_actorId) {
            if (StorageState(self, a_actorId)) return true;
            return self.IsBackpackForcedVisible(a_actorId);
        }

        // ================= StatBind =================
        const string ST = "Core.Visuals.Types.Components.StatBind";

        [Restores(ST, ".ctor")]
        public static void ST_Ctor(StatBind self) => self.m_subscribedId = -1;

        [Restores(ST, "OnSetBindsInternal")]
        public static void ST_OnSetBindsInternal(StatBind self, bool a_isFreshlyCreated) {
            self.m_IsActive = true;
            self.SetVisibility(true);
            if (StatModule.Component.Components.TryGetInChildren(self.m_actorId, out _, out int statActor)) {
                self.m_subscribedId = statActor;
                ComponentManager.Instance.Events.AddEventListener<StatModule.Component>(self.m_subscribedId, new EventDelegate(self.OnStatChanged));
                self.OnStatChanged(statActor);
            }
        }

        [Restores(ST, "OnClearBindsInternal")]
        public static void ST_OnClearBindsInternal(StatBind self) {
            if (self.m_subscribedId == -1) return;
            ComponentManager.Instance.Events.RemoveEventListener<StatModule.Component>(self.m_subscribedId, new EventDelegate(self.OnStatChanged));
            self.m_subscribedId = -1;
        }

        // Shows/hides when the stat fill (raw value / raw cap) crosses the threshold percent.
        [Restores(ST, "OnStatChanged")]
        public static void ST_OnStatChanged(StatBind self, int a_actorid) {
            StatModule.Component stats = StatModule.Component.Components.Get(a_actorid);
            int raw = stats.GetRawStatValue(self.m_stat, false);
            int cap = stats.GetCap(self.m_stat, true);
            float fill = (float)raw / (float)cap;
            bool show;
            switch (self.m_condition) {
                case StatBind.ECondition.GreaterThan: show = fill > self.m_thresholdPercent; break;
                case StatBind.ECondition.LessThan: show = self.m_thresholdPercent > fill; break;
                default: throw new ArgumentOutOfRangeException();
            }
            if (show) {
                if (self.m_IsActive) return;
                self.m_IsActive = true;
                self.SetVisibility(true);
                self.InformActions(true, false);
            } else {
                if (!self.m_IsActive) return;
                self.m_IsActive = false;
                self.SetVisibility(false);
                self.InformActions(false, false);
            }
        }

        [Restores(ST, "SetVisibility")]
        public static void ST_SetVisibility(StatBind self, bool a_visible) {
            if (self.m_show != null) self.m_show.SetActive(a_visible);
            if (self.m_hide != null) self.m_hide.SetActive(!a_visible);
        }

        // ================= UserIconBind =================
        const string UIB = "Core.Visuals.Types.Components.UserIconBind";

        [Restores(UIB, ".ctor")]
        public static void UIB_Ctor(UserIconBind self) => self.m_bindId = -1;

        [Restores(UIB, "OnSetBindsInternal")]
        public static void UIB_OnSetBindsInternal(UserIconBind self, bool a_isFreshlyCreated) {
            if (self.m_iconDisplay == null) return;
            if (!self.m_useZoneAnchorIcon) {
                self.m_bindId = self.AddListener<UserIconModule.Component>(new EventDelegate(self.EVENT_OnIconChanged));
            } else {
                if (UserIconModule.TryGetIconOwner(self.m_actorId, out int owner)) {
                    self.m_bindId = owner;
                    ComponentManager.Instance.Events.AddEventListener<UserIconModule.Component>(self.m_bindId, new EventDelegate(self.EVENT_OnIconChanged));
                }
                ComponentManager.Instance.Events.AddEventListener<PositionModule.Component>(self.m_actorId, new EventDelegate(self.EVENT_OnPositionChanged));
            }
            self.EVENT_OnIconChanged(self.m_bindId);
        }

        // Zone-anchored icons follow the owner zone the actor currently stands in.
        [Restores(UIB, "EVENT_OnPositionChanged")]
        public static void UIB_EVENT_OnPositionChanged(UserIconBind self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            if (self.m_bindId > 0 && actor.Zones.Contains(self.m_bindId)) return;
            ComponentManager.Instance.Events.RemoveEventListener<UserIconModule.Component>(self.m_bindId, new EventDelegate(self.EVENT_OnIconChanged));
            self.m_bindId = -1;
            if (UserIconModule.TryGetIconOwner(self.m_actorId, out int owner)) {
                self.m_bindId = owner;
                ComponentManager.Instance.Events.AddEventListener<UserIconModule.Component>(self.m_bindId, new EventDelegate(self.EVENT_OnIconChanged));
            }
            self.EVENT_OnIconChanged(self.m_bindId);
        }

        [Restores(UIB, "OnClearBindsInternal")]
        public static void UIB_OnClearBindsInternal(UserIconBind self) {
            if (self.m_iconDisplay == null) return;
            if (self.m_bindId > 0)
                self.RemoveListener<UserIconModule.Component>(self.m_bindId, new EventDelegate(self.EVENT_OnIconChanged));
            if (self.m_useZoneAnchorIcon)
                ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(self.m_actorId, new EventDelegate(self.EVENT_OnPositionChanged));
            self.m_bindId = -1;
        }

        [Restores(UIB, "EVENT_OnIconChanged")]
        public static void UIB_EVENT_OnIconChanged(UserIconBind self, int a_actorId) {
            var display = self.m_iconDisplay;
            display.Set(UserIconModule.GetIcon(self.m_bindId));
        }

        // ================= StationIconBind =================
        const string SIB = "Core.Visuals.Types.Components.StationIconBind";

        [Restores(SIB, ".ctor")]
        public static void SIB_Ctor(StationIconBind self) => self.m_bindId = -1;

        [Restores(SIB, "OnSetBindsInternal")]
        public static void SIB_OnSetBindsInternal(StationIconBind self, bool a_isFreshlyCreated) {
            self.m_transitionId = self.AddListener<TransitionModule.Component>(new EventDelegate(self.EVENT_OnTransitionChanged));
            self.FindTargetActorId();
            self.__base_OnSetBindsInternal(a_isFreshlyCreated);
        }

        // A station shows the icon of the actor its transition links to.
        [Restores(SIB, "FindTargetActorId")]
        public static void SIB_FindTargetActorId(StationIconBind self) {
            if (!TransitionModule.Component.Components.TryGet(self.m_actorId, out TransitionModule.Component transition)) return;
            var icons = UserIconModule.Component.Components;
            int target = transition.TargetId;
            if (icons.TryGet(target, out UserIconModule.Component icon)) self.m_actorId = icon.ActorId;
        }

        [Restores(SIB, "OnClearBindsInternal")]
        public static void SIB_OnClearBindsInternal(StationIconBind self) {
            if (self.m_transitionId > 0)
                self.RemoveListener<TransitionModule.Component>(self.m_transitionId, new EventDelegate(self.EVENT_OnTransitionChanged));
            self.__base_OnClearBindsInternal();
        }

        [Restores(SIB, "EVENT_OnTransitionChanged")]
        public static void SIB_EVENT_OnTransitionChanged(StationIconBind self, int a_actorid) {
            self.__base_OnClearBindsInternal();
            self.m_actorId = self.m_sourceId;
            self.FindTargetActorId();
            self.__base_OnSetBindsInternal(false);
        }

        [Restores(SIB, "EVENT_OnIconChanged")]
        public static void SIB_EVENT_OnIconChanged(StationIconBind self, int a_actorId) {
            bool linked = SubwayManager.TryGetLine(self.m_actorId, out SubwayLineDef _, true);
            var display = self.m_iconDisplay;
            if (!linked) display.Set(self.m_stationDisconnectedTexture);
            else display.Set(UserIconModule.GetIcon(self.m_bindId));
        }

        // ================= RecipeStockBind =================
        const string RSB = "Core.Visuals.Types.Components.RecipeStockBind";

        [Restores(RSB, ".ctor")]
        public static void RSB_Ctor(RecipeStockBind self) => self.m_subscribedId = -1;

        [Restores(RSB, "OnSetBindsInternal")]
        public static void RSB_OnSetBindsInternal(RecipeStockBind self, bool a_isFreshlyCreated) {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(self.m_actorId, out InventoryModuleBase<Recipe>.Component inventory)) return;
            Actor input = inventory.GetInputStorage();
            if (input == null) return;
            self.m_subscribedId = Actor.__f_m_id(input);
            ComponentManager.Instance.Events.AddEventListener<StorageModule.Component>(self.m_subscribedId, new EventDelegate(self.OnStorageChanged));
            self.Refresh(true);
        }

        [Restores(RSB, "OnClearBindsInternal")]
        public static void RSB_OnClearBindsInternal(RecipeStockBind self) {
            if (self.m_subscribedId == -1) return;
            ComponentManager.Instance.Events.RemoveEventListener<StorageModule.Component>(self.m_subscribedId, new EventDelegate(self.OnStorageChanged));
            self.m_subscribedId = -1;
        }

        [Restores(RSB, "OnStorageChanged")]
        public static void RSB_OnStorageChanged(RecipeStockBind self, int a_actorId) => self.Refresh(false);

        // Active when any slotted recipe has its ingredients in stock, or when no recipe is slotted at all.
        [Restores(RSB, "Refresh")]
        public static void RSB_Refresh(RecipeStockBind self, bool a_force) {
            if (self.m_actorId == -1) return;
            InventoryModuleBase<Recipe>.Component inventory = InventoryModuleBase<Recipe>.Components.Get(self.m_actorId);
            Dictionary<int, Recipe> slots = InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventory);
            if (slots == null) {
                self.InformActions(false, false);
                return;
            }
            int count = 0;
            foreach (Recipe recipe in slots.Values) {
                if (!recipe) continue;
                count++;
                if (RecipeHelper.HasIngredientsForRecipe(self.m_actorId, recipe)) {
                    self.InformActions(true, a_force);
                    return;
                }
            }
            self.InformActions(count <= 0, a_force);
        }
    }
}
