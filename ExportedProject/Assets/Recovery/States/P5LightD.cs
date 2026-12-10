using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Types;
using Core.Data;
using Core.Debugging;
using Core.GFX;
using Core.Grids;
using Core.Managers;
using Core.Story;
using Core.Utils;
using Core.Vegetation;
using Core.UI.TreasurePresent;
using Core.Visuals;
using Thunderlib.Pooling;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.LowLevel;
using FootC = Core.Actors.Modules.FootprintModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Pass par5, area "light": appear FX helper, the PlayerLoop array utilities of CustomPlayerLoopSystem
    // and the tutorial progress bar. Translated from Ghidra pseudocode / ISIL.
    public static class P5LightD {
        // ==== Core.GFX.GlobalVars_FX ==============================================================
        // @ 0x180B36CA0
        [Restores("Core.GFX.GlobalVars_FX", "TriggerAppearFX")]
        public static void GlobalVarsFX_TriggerAppearFX(int a_actorId, bool a_eachFootprintCell) {
            AssetReference asset = GlobalVars.Get<GlobalVars_FX>().GenericAppearFX;
            if (a_eachFootprintCell
                && FootC.Components.TryGet(a_actorId, out FootC footprintC)
                && PosC.Components.TryGet(a_actorId, out PosC positionC)) {
                // approx: native inlines PositionModule.Component.get_GridWorldPosition
                Vector3 origin = positionC.GridWorldPosition;
                GridManager.Grid grid = positionC.GetGridRef();
                foreach (Vector2Int cell in footprintC.Footprint) {
                    PFXHelper.TriggerAtGridPosition(asset, grid,
                        new Vector3((float)cell.x + origin.x + 0.5f, origin.y + 0f + 0f, (float)cell.y + origin.z + 0.5f), true);
                }
                return;
            }
            PFXHelper.TriggerAtActorPosition(asset, a_actorId, new Vector3(0.5f, 0f, 0.5f), null);
        }

        // ==== CustomPlayerLoopSystem (PlayerLoop array utilities) =================================
        // @ 0x1809E2C70
        [Restores("CustomPlayerLoopSystem", "PrintLoop")]
        public static void CustomPlayerLoop_PrintLoop() {
            CustomPlayerLoopSystem.PrintLoop(PlayerLoop.GetCurrentPlayerLoop(), 0);
        }

        // @ 0x1809E2D70. Native logs through Log.Error(object, Object).
        [Restores("CustomPlayerLoopSystem", "PrintLoop")]
        public static void CustomPlayerLoop_PrintLoop(PlayerLoopSystem system, int indent) {
            Log.Error((object)string.Format("{0}{1}", new string(' ', indent * 2), system.type), null);
            if (system.subSystemList != null) {
                for (int i = 0; i < system.subSystemList.Length; i++) {
                    CustomPlayerLoopSystem.PrintLoop(system.subSystemList[i], indent + 1);
                }
            }
        }

        // @ 0x1809E2F60: moves systemType inside the sub-list of targetType to destinationIndex.
        [Restores("CustomPlayerLoopSystem", "MoveSystem")]
        public static bool CustomPlayerLoop_MoveSystem(ref PlayerLoopSystem root, Type targetType, Type systemType, int destinationIndex) {
            if (root.subSystemList == null) return false;
            for (int i = 0; i < root.subSystemList.Length; i++) {
                if (root.subSystemList[i].type == targetType) {
                    PlayerLoopSystem[] subSystems = root.subSystemList[i].subSystemList;
                    if (subSystems == null) return false;
                    if (subSystems.Length == 0) return false;
                    if (destinationIndex < 0 || destinationIndex >= subSystems.Length) throw new ArgumentOutOfRangeException("destinationIndex");
                    int found = -1;
                    for (int j = 0; j < subSystems.Length; j++) {
                        if (subSystems[j].type == systemType) { found = j; break; }
                    }
                    if (found < 0) return false;
                    if (found == destinationIndex) return true;
                    PlayerLoopSystem moved = subSystems[found];
                    if (found < destinationIndex) {
                        for (int k = found; k < destinationIndex; k++) subSystems[k] = subSystems[k + 1];
                    } else {
                        for (int k = found; k > destinationIndex; k--) subSystems[k] = subSystems[k - 1];
                    }
                    subSystems[destinationIndex] = moved;
                    root.subSystemList[i].subSystemList = subSystems;
                    return true;
                }
            }
            return false;
        }

        // @ 0x18110A0E0 (shared instantiation)
        [Restores("CustomPlayerLoopSystem", "Insert")]
        public static T[] CustomPlayerLoop_Insert<T>(T[] array, int index, T element) {
            if (array == null) throw new ArgumentNullException("array");
            if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException("index");
            T[] result = new T[array.Length + 1];
            if (index > 0) Array.Copy(array, 0, result, 0, index);
            result[index] = element;
            if (index < array.Length) Array.Copy(array, index, result, index + 1, array.Length - index);
            return result;
        }

        // @ 0x1809E3270
        [Restores("CustomPlayerLoopSystem", "InsertSystem")]
        public static void CustomPlayerLoop_InsertSystem(ref PlayerLoopSystem root, Type targetType, PlayerLoopSystem newSystem, int a_index) {
            for (int i = 0; i < root.subSystemList.Length; i++) {
                if (root.subSystemList[i].type == targetType) {
                    root.subSystemList[i].subSystemList = CustomPlayerLoopSystem.Insert(root.subSystemList[i].subSystemList, a_index, newSystem);
                    return;
                }
            }
        }

        // @ 0x1809E3400
        [Restores("CustomPlayerLoopSystem", "InsertSystem")]
        public static void CustomPlayerLoop_InsertSystem(ref PlayerLoopSystem root, Type targetType, PlayerLoopSystem newSystem, bool insertAtBeginning) {
            for (int i = 0; i < root.subSystemList.Length; i++) {
                if (root.subSystemList[i].type == targetType) {
                    PlayerLoopSystem[] oldSystems = root.subSystemList[i].subSystemList;
                    int count = oldSystems.Length;
                    PlayerLoopSystem[] newSystems = new PlayerLoopSystem[count + 1];
                    if (!insertAtBeginning) {
                        Array.Copy(oldSystems, 0, newSystems, 0, count);
                        newSystems[count] = newSystem;
                    } else {
                        newSystems[0] = newSystem;
                        Array.Copy(oldSystems, 0, newSystems, 1, count);
                    }
                    root.subSystemList[i].subSystemList = newSystems;
                    return;
                }
            }
        }

        // ==== UIV_TutorialProgress ================================================================
        // @ 0x1809E1A90
        [Restores("UIV_TutorialProgress", "CreateInternal")]
        public static void TutorialProgress_CreateInternal(UIV_TutorialProgress self) {
            self.__base_CreateInternal();
            self.m_pipPool = new TrackedPrefabPool<UIV_TutorialPip>(self.m_pipPrefab, self.m_pipContainer);
            self.Build();
        }

        // @ 0x1809E1B80: one pip per tutorial story, spread over the bar width.
        [Restores("UIV_TutorialProgress", "Build")]
        public static void TutorialProgress_Build(UIV_TutorialProgress self) {
            Rect rect = self.RectTransform.rect;
            float step = rect.width / (float)(self.m_tutorialStories.Length - 1);
            for (int i = 0; i < self.m_tutorialStories.Length; i++) {
                UIV_TutorialPip pip = self.m_pipPool.Get(self.m_pipContainer);
                pip.RectTransform.anchoredPosition = new Vector2((float)i * step, 0f);
            }
        }

        // @ 0x1809E1DB0
        [Restores("UIV_TutorialProgress", "RegisterEventsInternal")]
        public static void TutorialProgress_RegisterEventsInternal(UIV_TutorialProgress self) {
            SingletonManager<StoryManager>.Instance.OnStoryComplete.AddListener(self.EVENT_OnStoryComplete);
            SingletonManager<StoryManager>.Instance.OnStoryBegin.AddListener(self.EVENT_OnStoryBegin);
        }

        // @ 0x1809E1EE0
        [Restores("UIV_TutorialProgress", "DeregisterEventsInternal")]
        public static void TutorialProgress_DeregisterEventsInternal(UIV_TutorialProgress self) {
            SingletonManager<StoryManager>.Instance.OnStoryComplete.RemoveListener(self.EVENT_OnStoryComplete);
            SingletonManager<StoryManager>.Instance.OnStoryBegin.RemoveListener(self.EVENT_OnStoryBegin);
        }

        // Native inlines UIVisualBase.OnActivateInternal (stores the desired state) and refreshes.
        [Restores("UIV_TutorialProgress", "OnActivateInternal")]
        public static void TutorialProgress_OnActivateInternal(UIV_TutorialProgress self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshState();
        }

        [Restores("UIV_TutorialProgress", "EVENT_OnStoryComplete")]
        public static void TutorialProgress_EVENT_OnStoryComplete(UIV_TutorialProgress self, StoryExecutor a_obj) {
            self.RefreshState();
        }

        [Restores("UIV_TutorialProgress", "EVENT_OnStoryBegin")]
        public static void TutorialProgress_EVENT_OnStoryBegin(UIV_TutorialProgress self, StoryExecutor a_obj) {
            self.RefreshState();
        }

        // @ 0x1809E2070: pip images per story state, then the bar fill.
        [Restores("UIV_TutorialProgress", "RefreshState")]
        public static void TutorialProgress_RefreshState(UIV_TutorialProgress self) {
            // approx: native inlines the StoryManager.get_PlayerType statements (local primary player type)
            PlayerActorType playerType = SingletonManager<StoryManager>.Instance.PlayerType;
            int current = 0;
            for (int i = 0; i < self.m_tutorialStories.Length; i++) {
                Story story = self.m_tutorialStories[i];
                UIV_TutorialPip pip = self.m_pipPool.TrackedItems[i];
                if (!SingletonManager<StoryManager>.Instance.TryGetStoryExecutor(story, playerType, out StoryExecutor executor)) {
                    if (i == current) {
                        pip.m_filledImage.gameObject.SetActive(false);
                        pip.m_completeImage.gameObject.SetActive(false);
                        pip.m_nextImage.gameObject.SetActive(true);
                    } else {
                        pip.m_filledImage.gameObject.SetActive(false);
                        pip.m_completeImage.gameObject.SetActive(false);
                        pip.m_nextImage.gameObject.SetActive(false);
                    }
                    pip.m_activeImage.gameObject.SetActive(false);
                } else if (executor.State == StoryExecutor.EState.Active) {
                    pip.m_filledImage.gameObject.SetActive(true);
                    pip.m_completeImage.gameObject.SetActive(false);
                    pip.m_nextImage.gameObject.SetActive(false);
                    pip.m_activeImage.gameObject.SetActive(true);
                    current = i;
                } else if (executor.State == StoryExecutor.EState.Complete) {
                    current = i + 1;
                    pip.m_filledImage.gameObject.SetActive(true);
                    pip.m_completeImage.gameObject.SetActive(true);
                    pip.m_nextImage.gameObject.SetActive(false);
                    pip.m_activeImage.gameObject.SetActive(false);
                }
            }
            self.m_fgImage.fillAmount = Mathf.Clamp01((float)current / (float)(self.m_tutorialStories.Length - 1));
        }

        // ==== Core.Vegetation.VegetationRules =====================================================
        // @ 0x180B89530
        [Restores("Core.Vegetation.VegetationRules", ".ctor")]
        public static void VegetationRules_ctor(VegetationRules self) {
            self.m_cache = new HashSet<int>();
        }

        // @ 0x180B88570
        [Restores("Core.Vegetation.VegetationRules", "TryAdd")]
        public static void VegetationRules_TryAdd(VegetationRules self, GridCell a_cell, LevelPosition a_levelPosition) {
            for (int i = 0; i < self.m_rules.Length; i++) {
                self.TryAdd(self.m_rules[i], a_cell, a_levelPosition);
            }
        }

        // @ 0x180B886C0: terrain match, seeded per-cell chance, empty cell, then spawn a random type of the rule.
        [Restores("Core.Vegetation.VegetationRules", "TryAdd")]
        public static void VegetationRules_TryAdd(VegetationRules self, VegetationRules.Rule a_rule, GridCell a_cell, LevelPosition a_levelPosition) {
            if (!((IList)a_rule.TerrainTypes).Contains(a_cell.Terrain)) return;
            if (!Rando.SeededGetChance(a_cell.Index, a_rule.ChancePerCell)) return;
            if (!self.IsCellEmpty(a_rule, a_cell)) return;
            // Rando.TryGetRandomElement(T[], out T) inlined.
            ActorType[] actorTypes = a_rule.ActorTypes;
            if (actorTypes == null) return;
            ActorType actorType = actorTypes[Rando.transitory.Next(0, actorTypes.Length)];
            // approx: native inlines ActorManager.CreateActorWithPosition with its default arguments
            SingletonManager<ActorManager>.Instance.CreateActorWithPosition(actorType, a_levelPosition);
        }

        // @ 0x180B88BB0: rules whose terrain list no longer matches the cell drop their vegetation.
        [Restores("Core.Vegetation.VegetationRules", "TryRemove")]
        public static void VegetationRules_TryRemove(VegetationRules self, GridCell a_cell) {
            for (int i = 0; i < self.m_rules.Length; i++) {
                VegetationRules.Rule rule = self.m_rules[i];
                if (!((IList)rule.TerrainTypes).Contains(a_cell.Terrain)) {
                    self.TryRemove(rule, a_cell);
                }
            }
        }

        // @ 0x180B88DF0
        [Restores("Core.Vegetation.VegetationRules", "TryRemove")]
        public static void VegetationRules_TryRemove(VegetationRules self, VegetationRules.Rule a_rule, GridCell a_cell) {
            int[] actorIds = a_cell.Actors.ToArray();
            for (int i = actorIds.Length - 1; i >= 0; i--) {
                int actorId = actorIds[i];
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                if (actor.ActorType.IsAny(EActorTag.Vegetation)) {
                    for (int j = 0; j < a_rule.ActorTypes.Length; j++) {
                        if (actor.ActorType == a_rule.ActorTypes[j]) {
                            SingletonManager<ActorManager>.Instance.DestroyActor(actorId, false);
                            break;
                        }
                    }
                }
            }
        }

        // @ 0x180B89240: only (allowed) zones may share the cell.
        [Restores("Core.Vegetation.VegetationRules", "IsCellEmpty")]
        public static bool VegetationRules_IsCellEmpty(VegetationRules self, VegetationRules.Rule a_rule, GridCell a_cell) {
            foreach (int actorId in a_cell.Actors) {
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
                ZonedPropActorType zoneType = actor.ActorType as ZonedPropActorType;
                if ((object)zoneType == null) return false;
                if (a_rule.RestrictInZones && !a_rule.AllowedZones.Contains(zoneType)) return false;
            }
            return true;
        }
    }
}
