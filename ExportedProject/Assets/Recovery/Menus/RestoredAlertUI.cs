using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Alerts;
using Core.Alerts.AlertTypes;
using Core.GameEvents;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.UI.Alerts;
using Core.UI.Menus.Storage;
using Core.Utils;
using Core.Visuals;
using DG.Tweening;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using AU_EAlertState = Core.Alerts.AlertManager.EAlertState;

namespace GGT.Recovery.Menus {
    // Core.UI.Alerts.UIV_AlertDisplay (ISIL UIV_AlertDisplay.txt): the HUD layer that owns every on-screen alert marker.
    // It listens to AlertManager (state change / hidden / removed / floaters), keeps one UIV_AlertGroup per actor that has a
    // visible alert on the player's level, and every late update moves each group to the screen position of its actor.
    // Fields: 0x78 m_floaterContainer, 0x80 m_alertGroupPrefab, 0x88 m_alertItemPrefab, 0x90 m_timeBetweenFloats,
    // 0x98 m_alertGroupCache, 0xA0 m_floaters, 0xA8 m_activeGroups, 0xB0 m_lastFloaterTime, 0xB8 m_alertVisuals,
    // 0xC0 m_hasActiveLevel, 0xC4 m_currentLevel; statics: 0x0 s_markerOnAlertStateChange, 0x8 s_markerCreateAlertGroup,
    // 0x10 s_removeAlerts.
    public static class RestoredAlertUIDisplay {
        const string AD = "Core.UI.Alerts.UIV_AlertDisplay";

        [Restores(AD, ".cctor")]
        public static void Cctor() {
            UIV_AlertDisplay.s_markerOnAlertStateChange = new ProfilerMarker("UIV_AlertDisplay.OnAlertStateChange");
            UIV_AlertDisplay.s_markerCreateAlertGroup = new ProfilerMarker("UIV_AlertDisplay.CreateAlertGroup");
            UIV_AlertDisplay.s_removeAlerts = new List<int>();
        }

        [Restores(AD, ".ctor")]
        public static void Ctor(UIV_AlertDisplay self) {
            self.m_timeBetweenFloats = 0.15f;
            self.m_alertGroupCache = new List<UIV_AlertGroup>();
            self.m_floaters = new List<UIV_UIFloater>();
            self.m_activeGroups = new Dictionary<int, UIV_AlertGroup>();
            self.m_lastFloaterTime = new Dictionary<int, float>();
        }

        [Restores(AD, "CreateInternal")]
        public static void CreateInternal(UIV_AlertDisplay self) {
            self.__base_CreateInternal();
            SingletonManager<VisualManager>.Instance.TryGetModule<AlertVisuals>(out self.m_alertVisuals);
        }

        [Restores(AD, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_AlertDisplay self) {
            SingletonManager<AlertManager>.Instance.OnAlertStateChange.AddListener(
                new Action<int, IAlertDef, AU_EAlertState, AU_EAlertState>(self.OnAlertStateChange));
            SingletonManager<AlertManager>.Instance.OnAlertHidden.AddListener(new Action<int>(self.OnAlertHidden));
            SingletonManager<AlertManager>.Instance.OnAlertRemoved.AddListener(new Action<int, IAlertDef>(self.OnAlertRemoved));
            SingletonManager<AlertManager>.Instance.OnFloater.AddListener(
                new Action<FloaterInstance, UID, IGameEvent>(self.OnFloater));
            SingletonManager<AlertManager>.Instance.OnGenericFloater.AddListener(
                new Action<FloaterInstance, EGenericEventTypes, int, int>(self.OnGenericFloater));
            SingletonManager<GridManager>.Instance.OnLevelChanged.AddListener(
                new Action<ELocalPlayerId, LevelData.Level>(self.EVENT_OnLevelChanged));
        }

        [Restores(AD, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_AlertDisplay self) {
            SingletonManager<AlertManager>.Instance.OnAlertStateChange.RemoveListener(
                new Action<int, IAlertDef, AU_EAlertState, AU_EAlertState>(self.OnAlertStateChange));
            SingletonManager<AlertManager>.Instance.OnAlertHidden.RemoveListener(new Action<int>(self.OnAlertHidden));
            SingletonManager<AlertManager>.Instance.OnAlertRemoved.RemoveListener(new Action<int, IAlertDef>(self.OnAlertRemoved));
            SingletonManager<AlertManager>.Instance.OnFloater.RemoveListener(
                new Action<FloaterInstance, UID, IGameEvent>(self.OnFloater));
            SingletonManager<AlertManager>.Instance.OnGenericFloater.RemoveListener(
                new Action<FloaterInstance, EGenericEventTypes, int, int>(self.OnGenericFloater));
            SingletonManager<GridManager>.Instance.OnLevelChanged.RemoveListener(
                new Action<ELocalPlayerId, LevelData.Level>(self.EVENT_OnLevelChanged));
        }

        [Restores(AD, "EVENT_OnLevelChanged")]
        public static void EVENT_OnLevelChanged(UIV_AlertDisplay self, ELocalPlayerId a_playerId, LevelData.Level a_level) {
            if (a_playerId != self.OwnerPlayerId) return;
            self.m_hasActiveLevel = true;
            self.m_currentLevel = a_level;
            self.ReturnAll();
            self.RefreshAll();
        }

        [Restores(AD, "OnActivateComplete")]
        public static void OnActivateComplete(UIV_AlertDisplay self) {
            self.__base_OnActivateComplete(); // inlined UIBehaviour.OnActivateComplete (m_active = True, register events once)
            self.m_currentLevel = default;
            self.m_hasActiveLevel = false;
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            ELocalPlayerId playerId = self.OwnerPlayerId;
            if (gridManager.m_activeGrids.TryGetValue(playerId, out GridManager.Grid grid)) {
                self.m_hasActiveLevel = true;
                self.m_currentLevel = Grid2D.__f_m_level(grid);
            }
            self.RefreshAll();
        }

        [Restores(AD, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIV_AlertDisplay self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal
            self.m_currentLevel = default;
            self.m_hasActiveLevel = false;
            self.ReturnAll();
        }

        [Restores(AD, "ReturnAll")]
        public static void ReturnAll(UIV_AlertDisplay self) {
            List<int> keys = self.m_activeGroups.Keys.ToList();
            foreach (int key in keys) self.m_parent.ReturnPooledChild(self.m_activeGroups[key], self.m_alertGroupCache);
            self.m_activeGroups.Clear();
            foreach (UIV_UIFloater floater in self.m_floaters) self.m_parent.ReturnPooledChild(floater.m_prefab, floater);
            self.m_floaters.Clear();
        }

        // Replays the current state of every alert the visuals module is subscribed to (static alerts, then dynamic groups).
        [Restores(AD, "RefreshAll")]
        public static void RefreshAll(UIV_AlertDisplay self) {
            foreach (int actorId in self.m_alertVisuals.m_subscribedAlerts) {
                if (!SingletonManager<AlertManager>.Instance.m_activeAlerts.TryGetValue(actorId, out AlertGroup group)) continue;
                foreach (AlertInstance alert in group.Alerts)
                    self.OnAlertStateChange(actorId, alert.Source, AU_EAlertState.None, alert.AlertState);
                foreach (IDynamicGroup dynamicGroup in group.DynamicGroups) {
                    foreach (AlertInstance alert in dynamicGroup.Alerts)
                        self.OnAlertStateChange(actorId, alert.Source, AU_EAlertState.None, alert.AlertState);
                }
            }
        }

        // Decides whether a floater may show for this player and either reuses the running one (Replace) or takes a new
        // pooled instance. a_delay spaces floaters on the same target by m_timeBetweenFloats.
        [Restores(AD, "TryInitFloater")]
        public static bool TryInitFloater(UIV_AlertDisplay self, FloaterInstance a_floaterInstance, out UIV_UIFloater a_prefab,
            out UIV_UIFloater a_floater, out float a_delay, out bool a_isUpdate) {
            a_floater = null;
            a_delay = 0f;
            a_isUpdate = false;
            a_prefab = FloaterDef.__f_m_floaterPrefab(ref a_floaterInstance.Source);
            if (a_prefab == null) return false;
            int target = a_floaterInstance.Target;
            if (!self.IsActorOnPlayerLevel(target)) return false;
            if (target >= 1 && target <= 4 && !a_floaterInstance.Source.DisplayForAllPlayers && self.OwnerActorId != target)
                return false;
            if (a_floaterInstance.Source.AvoidDuplicateOverlaps && self.HasActiveOnTarget(target, a_prefab)) return false;
            float now = SingletonManager<TimeManager>.Instance.AppTime_UnscaledSinceStart;
            if (self.m_lastFloaterTime.TryGetValue(target, out float last)) {
                float elapsed = now - last;
                if (self.m_timeBetweenFloats > elapsed) a_delay = self.m_timeBetweenFloats - elapsed;
            }
            if (a_floaterInstance.Source.Replace && self.TryGetFloater(target, a_prefab, out a_floater)) {
                self.m_lastFloaterTime[target] = now;
                a_isUpdate = true;
                return true;
            }
            self.m_lastFloaterTime[target] = now + a_delay;
            a_floater = self.m_parent.CreatePooledChild(a_prefab, (Transform)self.m_floaterContainer);
            self.m_floaters.Add(a_floater);
            return true;
        }

        [Restores(AD, "IsActorOnPlayerLevel")]
        public static bool IsActorOnPlayerLevel(UIV_AlertDisplay self, int a_ownerId) {
            if (!self.m_hasActiveLevel) return false;
            if (a_ownerId == self.OwnerActorId) return true;
            if (!PositionModule.Component.Components.TryGet(a_ownerId, out PositionModule.Component positionC)) return false;
            return positionC.Level.LevelIndex == self.m_currentLevel.LevelIndex;
        }

        // Native inlines UIV_UIFloater.Populate (PopulateCommon + the UIV_UIFloater_GenericFail text) here.
        [Restores(AD, "OnGenericFloater")]
        public static void OnGenericFloater(UIV_AlertDisplay self, FloaterInstance a_floaterInstance, EGenericEventTypes a_eventId,
            int a_actorId, int a_ownerId) {
            if (!self.TryInitFloater(a_floaterInstance, out UIV_UIFloater prefab, out UIV_UIFloater floater, out float delay,
                    out bool isUpdate)) return;
            floater.Populate(self, delay, a_floaterInstance.Target, prefab, a_eventId, isUpdate);
        }

        // Native inlines UIV_UIFloater.Populate (PopulateCommon + virtual PopulateInternal) here.
        [Restores(AD, "OnFloater")]
        public static void OnFloater(UIV_AlertDisplay self, FloaterInstance a_floaterInstance, UID a_eventId, IGameEvent a_gameData) {
            if (!self.TryInitFloater(a_floaterInstance, out UIV_UIFloater prefab, out UIV_UIFloater floater, out float delay,
                    out bool isUpdate)) return;
            floater.Populate(self, delay, a_floaterInstance.Target, prefab, a_eventId, a_gameData, isUpdate);
        }

        [Restores(AD, "TryGetFloater")]
        public static bool TryGetFloater(UIV_AlertDisplay self, int a_target, UIV_UIFloater a_prefab, out UIV_UIFloater a_floater) {
            foreach (UIV_UIFloater floater in self.m_floaters) {
                if (!floater.IsActive()) continue;
                if (floater.m_targetId != a_target) continue;
                if (floater.GetType() != a_prefab.GetType()) continue;
                a_floater = floater;
                return true;
            }
            a_floater = null;
            return false;
        }

        [Restores(AD, "HasActiveOnTarget")]
        public static bool HasActiveOnTarget(UIV_AlertDisplay self, int a_target, UIV_UIFloater a_prefab) {
            foreach (UIV_UIFloater floater in self.m_floaters) {
                if (!floater.IsActive()) continue;
                if (floater.m_targetId != a_target) continue;
                if (floater.GetType() != a_prefab.GetType()) continue;
                return true;
            }
            return false;
        }

        [Restores(AD, "HasActiveFloater")]
        public static bool HasActiveFloater<T>(UIV_AlertDisplay self) where T : UIV_UIFloater {
            foreach (UIV_UIFloater floater in self.m_floaters) {
                T typed = floater as T;
                if ((object)typed == null) continue;
                if (!floater.IsActive()) continue;
                if (typed.m_state != UIV_UIFloater.EFloaterState.Active) continue; // inlined IsActiveState
                return true;
            }
            return false;
        }

        [Restores(AD, "OnAlertHidden")]
        public static void OnAlertHidden(UIV_AlertDisplay self, int a_actorId) {
            if (!self.m_activeGroups.TryGetValue(a_actorId, out UIV_AlertGroup group)) return;
            self.m_parent.ReturnPooledChild(group, self.m_alertGroupCache);
            self.m_activeGroups.Remove(a_actorId);
        }

        [Restores(AD, "OnAlertRemoved")]
        public static void OnAlertRemoved(UIV_AlertDisplay self, int a_actorId, IAlertDef a_alertDef) {
            if (self.m_activeGroups.TryGetValue(a_actorId, out UIV_AlertGroup group)) group.OnAlertRemoved(a_alertDef);
        }

        // A group only comes into existence when an alert turns Visible on an actor of the player's level.
        [Restores(AD, "OnAlertStateChange")]
        public static void OnAlertStateChange(UIV_AlertDisplay self, int a_actorId, IAlertDef a_alertDef, AU_EAlertState a_prevState,
            AU_EAlertState a_currentState) {
            using (UIV_AlertDisplay.s_markerOnAlertStateChange.Auto()) {
                if (self.m_activeGroups.TryGetValue(a_actorId, out UIV_AlertGroup group)) {
                    group.OnAlertStateChange(a_alertDef, a_prevState, a_currentState);
                    return;
                }
                if (a_currentState != AU_EAlertState.Visible) return;
                if (!self.IsActorOnPlayerLevel(a_actorId)) return;
                self.CreateAlertGroup(a_actorId).OnAlertStateChange(a_alertDef, a_prevState, AU_EAlertState.Visible);
            }
        }

        [Restores(AD, "CreateAlertGroup")]
        public static UIV_AlertGroup CreateAlertGroup(UIV_AlertDisplay self, int a_actorId) {
            using (UIV_AlertDisplay.s_markerCreateAlertGroup.Auto()) {
                UIV_AlertGroup group = self.m_parent.CreatePooledChild(self.m_alertGroupPrefab, self.m_alertGroupCache,
                    self.RectTransform);
                group.Setup(a_actorId, self); // inlined
                self.m_activeGroups[a_actorId] = group;
                PositionModule.Component playerPositionC = PositionModule.Component.Components.Get(self.OwnerActorId);
                self.UpdateGroupPosition(a_actorId, group, ref playerPositionC);
                return group;
            }
        }

        [Restores(AD, "GetNewAlertItem")]
        public static UIV_AlertItem GetNewAlertItem(UIV_AlertDisplay self, RectTransform a_transform,
            List<UIV_AlertItem> a_localItemCache) {
            UIV_AlertItem item;
            if (a_localItemCache.Count <= 0) {
                item = UnityEngine.Object.Instantiate(self.m_alertItemPrefab, a_transform);
                item.OnTakenFromPool();
                return item;
            }
            item = a_localItemCache[0];
            item.OnTakenFromPool();
            a_localItemCache.RemoveAt(0);
            return item;
        }

        [Restores(AD, "ReturnFloater")]
        public static void ReturnFloater(UIV_AlertDisplay self, UIV_UIFloater a_floater) => self.m_floaters.Remove(a_floater);

        // Ticks the floaters (dropping those whose target actor is gone), repositions every group and returns the groups of
        // destroyed actors to the pool.
        [Restores(AD, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIV_AlertDisplay self, float a_deltaTime) {
            for (int i = self.m_floaters.Count - 1; i >= 0; i--) {
                UIV_UIFloater floater = self.m_floaters[i];
                if (!SingletonManager<ActorManager>.Instance.HasActor(floater.m_targetId, true)) {
                    floater.ReturnElement(false);
                    self.m_floaters.RemoveAt(i);
                } else {
                    floater.Tick(a_deltaTime);
                }
            }
            PositionModule.Component playerPositionC = PositionModule.Component.Components.Get(self.m_parent.OwnerActorId);
            foreach (KeyValuePair<int, UIV_AlertGroup> pair in self.m_activeGroups) {
                int actorId = pair.Key;
                if (SingletonManager<ActorManager>.Instance.HasActor(actorId, true))
                    self.UpdateGroupPosition(actorId, pair.Value, ref playerPositionC);
                else
                    UIV_AlertDisplay.s_removeAlerts.Add(actorId);
            }
            foreach (int actorId in UIV_AlertDisplay.s_removeAlerts) {
                if (!self.m_activeGroups.TryGetValue(actorId, out UIV_AlertGroup group)) continue;
                self.m_parent.ReturnPooledChild(group, self.m_alertGroupCache);
                self.m_activeGroups.Remove(actorId);
            }
            UIV_AlertDisplay.s_removeAlerts.Clear();
        }

        // Places the group at the screen position of its actor's visual. Groups with a display distance are only in range
        // while the on-screen distance to the player is within (canvas pixel height * distance); that range test is the
        // inlined UIV_AlertGroup.SetCurrentDistance(sqrDistance, (height * distance)^2).
        [Restores(AD, "UpdateGroupPosition")]
        public static void UpdateGroupPosition(UIV_AlertDisplay self, int a_actorId, UIV_AlertGroup a_group,
            ref PositionModule.Component a_playerPositionC) {
            if (!PositionModule.Component.Components.Has(a_actorId)) return;
            if (!a_group.TryGetVisualPosition(out Vector3 visualPosition)) return;
            self.TryGetVisualToScreenPoint(visualPosition, out Vector2 screenPosition);
            float alertDistance = a_group.GetAlertDistance();
            bool isTarget = IsTargetCore(self, a_actorId); // inlined IsTarget
            if (!(alertDistance > 0f)) {
                a_group.SetInRange(); // inlined
            } else {
                self.TryGetWorldToScreenPoint(a_playerPositionC.GridWorldPosition, out Vector2 playerScreenPosition);
                float dx = playerScreenPosition.x - screenPosition.x;
                float dy = playerScreenPosition.y - screenPosition.y;
                float sqrDistance = dy * dy + dx * dx;
                float range = Mathf.Pow(self.Stack.m_canvas.pixelRect.height * alertDistance, 2f);
                a_group.SetCurrentDistance(sqrDistance, range); // inlined
            }
            a_group.SetIsTarget(isTarget);
            a_group.SetPosition(new Vector3(screenPosition.x, screenPosition.y, 0f)); // inlined
            if (a_group.m_inRange) a_group.TryDisplay();
        }

        [Restores(AD, "IsTarget")]
        public static bool IsTarget(UIV_AlertDisplay self, int a_actorId) => IsTargetCore(self, a_actorId);

        // The actor the owning player currently targets, or a construction site sharing its root actor with that target.
        static bool IsTargetCore(UIV_AlertDisplay self, int a_actorId) {
            int target = ActionTargetModule.Component.Components.Get(self.m_parent.OwnerActorId).TargetActorId;
            if (target == a_actorId) return true;
            if (Actor.GetRootActor(a_actorId) != Actor.GetRootActor(target)) return false;
            return SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is ConstructionActorType;
        }

        [Restores(AD, "IsStorage")]
        public static bool IsStorage(UIV_AlertDisplay self, int a_actorId) => StorageModule.Component.Components.Has(a_actorId);
    }

    // Core.UI.Alerts.UIV_AlertItem (ISIL UIV_AlertItem.txt): one alert icon (+ expandable text and count) inside a group.
    // Fields: 0x20 m_image, 0x28 m_defaultSprite, 0x30 m_imageContainer, 0x38 m_textContainerTransform, 0x40 m_textContainer,
    // 0x48 m_text, 0x50 m_defaultHeight, 0x54 m_expandedHeight, 0x58 m_padding, 0x60 m_count, 0x68 m_textLabel,
    // 0x70 m_expanded, 0x74 m_index, 0x78 m_targetId, 0x80 Def, 0x88 m_canvasGroup, 0x90 m_rectTransform,
    // 0x98 m_isAlertVisible, 0xA0 Owner.
    public static class RestoredAlertUIItem {
        const string AI = "Core.UI.Alerts.UIV_AlertItem";
        const float TWEEN_TIME = 0.3f; // 0x184807ECC

        [Restores(AI, ".ctor")]
        public static void Ctor(UIV_AlertItem self) {
            self.m_padding = 5f;
        }

        [Restores(AI, "get_CanvasGroup")]
        public static CanvasGroup get_CanvasGroup(UIV_AlertItem self) {
            if (self.m_canvasGroup == null) self.m_canvasGroup = self.GetComponent<CanvasGroup>();
            return self.m_canvasGroup;
        }

        [Restores(AI, "get_RectTransform")]
        public static RectTransform get_RectTransform(UIV_AlertItem self) {
            if (self.m_rectTransform == null) self.m_rectTransform = self.transform as RectTransform;
            return self.m_rectTransform;
        }

        [Restores(AI, "set_IsAlertVisible")]
        public static void set_IsAlertVisible(UIV_AlertItem self, bool value) {
            self.m_isAlertVisible = value;
            // inlined get_CanvasGroup
            if (self.m_canvasGroup == null) self.m_canvasGroup = self.GetComponent<CanvasGroup>();
            self.m_canvasGroup.alpha = self.m_isAlertVisible ? 1f : 0f;
        }

        [Restores(AI, "Awake")]
        public static void Awake(UIV_AlertItem self) {
            if (self.m_textLabel == null) self.m_textLabel = self.m_text.GetComponent<TextMeshProUGUI>();
            self.m_textContainer.alpha = 0f;
            self.m_count.Set(-1);
        }

        [Restores(AI, "Show")]
        public static void Show(UIV_AlertItem self) => self.IsAlertVisible = true;

        [Restores(AI, "Hide")]
        public static void Hide(UIV_AlertItem self) => self.IsAlertVisible = false;

        [Restores(AI, "Set")]
        public static void Set(UIV_AlertItem self, int a_targetId, IAlertDef a_def) {
            self.Def = a_def;
            self.m_targetId = a_targetId;
            self.Refresh(a_targetId);
        }

        [Restores(AI, "Refresh")]
        public static void Refresh(UIV_AlertItem self, int a_id) {
            self.Def.SetAlertItem(self, a_id);
            self.m_count.Set(self.Def.GetQuantity(a_id));
        }

        [Restores(AI, "SetDefaultSprite")]
        public static void SetDefaultSprite(UIV_AlertItem self) => self.m_image.SetSprite(self.m_defaultSprite, Color.white);

        [Restores(AI, "SetIndex")]
        public static void SetIndex(UIV_AlertItem self, int a_index, bool a_snap) {
            self.m_index = a_index;
            if (!a_snap) {
                self.RectTransform.DOLocalMoveY(TargetPositionCore(self), TWEEN_TIME, false);
                return;
            }
            Vector3 localPosition = self.RectTransform.localPosition;
            self.RectTransform.localPosition = new Vector3(localPosition.x, TargetPositionCore(self), localPosition.z);
        }

        [Restores(AI, "get_TargetPosition")]
        public static float get_TargetPosition(UIV_AlertItem self) => TargetPositionCore(self);

        // Stack offset of the item: one row (expanded or default height) plus padding per index.
        static float TargetPositionCore(UIV_AlertItem self) {
            float index = self.m_index;
            float rows = self.m_expanded ? index * self.m_expandedHeight : index * self.m_defaultHeight;
            return index * self.m_padding + rows;
        }

        [Restores(AI, "Expand")]
        public static void Expand(UIV_AlertItem self) {
            if (self.m_expanded) return;
            self.m_expanded = true;
            self.RectTransform.DOLocalMoveY(TargetPositionCore(self), TWEEN_TIME, false);
            self.RectTransform.DOSizeDelta(new Vector2(self.m_expandedHeight, self.m_expandedHeight), TWEEN_TIME, false);
            self.m_textContainer.DOFade(1f, TWEEN_TIME);
        }

        [Restores(AI, "Collapse")]
        public static void Collapse(UIV_AlertItem self) {
            if (!self.m_expanded) return;
            self.m_expanded = false;
            self.RectTransform.DOLocalMoveY(TargetPositionCore(self), TWEEN_TIME, false);
            self.RectTransform.DOSizeDelta(new Vector2(self.m_defaultHeight, self.m_defaultHeight), TWEEN_TIME, false);
            self.m_textContainer.DOFade(0f, TWEEN_TIME);
        }

        [Restores(AI, "OnReturnToPool")]
        public static void OnReturnToPool(UIV_AlertItem self) {
            self.IsAlertVisible = false;
            self.m_count.Set(-1);
        }

        [Restores(AI, "OnTakenFromPool")]
        public static void OnTakenFromPool(UIV_AlertItem self) {
            self.m_textContainer.alpha = 0f;
            self.RectTransform.sizeDelta = Vector2.one * self.m_defaultHeight;
        }
    }
}
