using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Audio;
using Core.Grids;
using Core.Managers;
using Core.Recipes;
using Core.Visuals.Types;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ConstructionC = Core.Actors.Types.ConstructionActorType.Component;
using LP = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // ActorVisual_Construction: a construction site's visual. While the site collects resources it lays out one ghost
    // visual per required ingredient (column per ingredient type, stacked by s_ySpacing) and hides the ghosts the storage
    // already holds; it also plays the looping build sound and animates the poles out. Translated from
    // ActorVisual_Construction.txt (+ objdis for the float math).
    public static class R8VisMiscConstruction {
        const string VC = "Core.Visuals.Types.ActorVisual_Construction";

        static ComponentManagerEvents Events => ComponentManager.Instance.Events;

        [Restores(VC, ".ctor")]
        public static void Ctor(ActorVisual_Construction self) {
            self.m_items = new Dictionary<ActorType, List<ActorVisual>>();
        }

        [Restores(VC, ".cctor")]
        public static void Cctor() {
            ActorVisual_Construction.s_xSpacing = 0.3f;
            ActorVisual_Construction.s_ySpacing = 0.25f;
        }

        [Restores(VC, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_Construction self, bool a_isFreshlyCreated) {
            self.__base_SetActorBindInternal(a_isFreshlyCreated);
            if (!FootprintModule.Component.Components.TryGet(self.Id, out FootprintModule.Component _)) return;
            self.AddIngredients();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroying));
            StorageModule.Component.Components.TryGetInChildren(self.Id, out StorageModule.Component _, out self.m_storageActorId);
            if (self.m_storageActorId != -1) {
                SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<StorageModule.Component>(self.m_storageActorId,
                    new ComponentManagerEvents.ComponentEvents.Delegate(self.OnStorageUpdated));
            }
            Events.AddEventListener<ConstructionC>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnConstructionUpdated));
            self.CheckConstructionAudio(true);
            self.CheckPoles(true);
            self.RefreshIngredients();
        }

        [Restores(VC, "OnConstructionUpdated")]
        public static void OnConstructionUpdated(ActorVisual_Construction self, int a_actorId) {
            ConstructionC constructionC = ConstructionC.Components.Get(a_actorId);
            if (constructionC.State == ConstructionC.EState.CollectResources) {
                self.AddIngredients();
                self.RefreshIngredients();
            } else {
                self.ClearItems();
            }
            self.CheckConstructionAudio(false);
            self.CheckPoles(false);
        }

        [Restores(VC, "CheckPoles")]
        public static void CheckPoles(ActorVisual_Construction self, bool a_isInstant) {
            ConstructionC constructionC = ConstructionC.Components.Get(self.Id);
            ConstructionC.EState state = constructionC.State;
            if ((uint)(state - ConstructionC.EState.UnderConstruction_Up) <= 2u || state == ConstructionC.EState.UnderConstruction_Down)
                self.PolesAnimateOut(a_isInstant);
        }

        [Restores(VC, "CheckConstructionAudio")]
        public static void CheckConstructionAudio(ActorVisual_Construction self, bool a_isInstant) {
            ConstructionC constructionC = ConstructionC.Components.Get(self.Id);
            if (constructionC.State != ConstructionC.EState.UnderConstruction_Wait && constructionC.State != ConstructionC.EState.UnderConstruction_Up) {
                self.StopConstructionAudio();
                return;
            }
            if (self.m_activeConstructSound != null) return;
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.Id);
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            self.m_activeConstructSound = audio.PlaySoundPositional(positionC.UnityWorldPosition, self.m_underConstructionSound, false, true);
        }

        // Native inlines AudioEvent.FadeDownAndRemove(0.33f) (m_fadeSpeed = 1 / 0.33, m_IsFadeDirUp = false).
        [Restores(VC, "StopConstructionAudio")]
        public static void StopConstructionAudio(ActorVisual_Construction self) {
            if (self.m_activeConstructSound == null) return;
            self.m_activeConstructSound.FadeDownAndRemove(0.33f);
            self.m_activeConstructSound = null;
        }

        [Restores(VC, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_Construction self) {
            self.__base_ReturnVisualInternal();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroying));
            self.RemoveStorageBinds();
            Events.RemoveEventListener<ConstructionC>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnConstructionUpdated));
            self.ClearItems();
            self.StopConstructionAudio();
        }

        [Restores(VC, "ClearItems")]
        public static void ClearItems(ActorVisual_Construction self) {
            foreach (KeyValuePair<ActorType, List<ActorVisual>> pair in self.m_items) {
                foreach (ActorVisual visual in pair.Value) {
                    visual.SetMaterialOverride(null);
                    visual.transform.SetParent(null, true);
                    self.Parent.Return(visual);
                }
            }
            self.m_items.Clear();
        }

        [Restores(VC, "OnStorageUpdated")]
        public static void OnStorageUpdated(ActorVisual_Construction self, int a_actorid) => self.RefreshIngredients();

        [Restores(VC, "RemoveStorageBinds")]
        public static void RemoveStorageBinds(ActorVisual_Construction self) {
            if (self.m_storageActorId == -1) return;
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<StorageModule.Component>(self.m_storageActorId,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.OnStorageUpdated));
            self.m_storageActorId = -1;
        }

        [Restores(VC, "EVENT_OnActorDestroying")]
        public static void EVENT_OnActorDestroying(ActorVisual_Construction self, int a_actorid) {
            if (self.m_storageActorId != a_actorid) return;
            self.ClearItems();
            self.RemoveStorageBinds();
        }

        static Vector3 WorldOf(ref LP a_pos) =>
            LP.__f_m_localOffsetRotation(ref a_pos) != 0 ? LP.__bf_RotatedWorldPosition(ref a_pos) : LP.__bf_RawWorldPosition(ref a_pos);

        // Native inlines LevelPosition getters: x/z come from this actor's position minus its world position, the floor is
        // sampled on the storage actor's level.
        [Restores(VC, "GetItemLocalPositionFromIndex")]
        public static Vector3 GetItemLocalPositionFromIndex(ActorVisual_Construction self, int a_x, int a_y, int a_storageActorId, float a_xOffset) {
            if (!PositionModule.Component.Components.TryGet(a_storageActorId, out PositionModule.Component storagePosC)) return Vector3.zero;
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.Id);
            ref LP own = ref PositionModule.Component.__f_m_levelPosition(ref positionC);
            float x = LP.__f_m_position(ref own).x + LP.__f_m_localOffsets(ref own).x;
            float z = LP.__f_m_position(ref own).z + LP.__f_m_localOffsets(ref own).z;
            float floor = SingletonManager<GridManager>.Instance.SampleFloorHeight(LP.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref storagePosC)), new Vector3(x, 0f, z)) + 0.2f;
            Vector3 world = WorldOf(ref own);
            x -= world.x;
            z -= world.z;
            z += 0.5f;
            return new Vector3((float)a_x * ActorVisual_Construction.s_xSpacing + a_xOffset + x,
                (float)a_y * ActorVisual_Construction.s_ySpacing + floor, z);
        }

        [Restores(VC, "GetItemLocalPosition")]
        public static Vector3 GetItemLocalPosition(ActorVisual_Construction self, int a_itemId) {
            ConstructionC.Components.TryGet(self.Id, out ConstructionC constructionC);
            if (constructionC.State != ConstructionC.EState.CollectResources) return Vector3.zero;
            if (!StorageModule.Component.Components.TryGetInChildren(self.Id, out StorageModule.Component storageC, out int _)) return Vector3.zero;
            ActorType itemType = SingletonManager<ActorManager>.Instance.GetActorType(a_itemId);
            int typeIndex = 0;
            float xOffset = 0.5f - (float)(constructionC.ConstructionCost.Length - 1) * ActorVisual_Construction.s_xSpacing * 0.5f;
            Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            ActorType previous = null;
            for (int i = 0; i < cost.Length; i++) {
                ActorType type = cost[i].Item;
                if (type == itemType) {
                    int index = 0;
                    foreach (int id in storageC.StoredItems.Values) {
                        ActorType storedType = SingletonManager<ActorManager>.Instance.GetActorType(id);
                        if (storedType != itemType) continue;
                        if (id == a_itemId)
                            return self.GetItemLocalPositionFromIndex(typeIndex, index, storageC.ActorId, xOffset);
                        index++;
                    }
                } else if (type != previous) {
                    typeIndex++;
                }
                previous = type;
            }
            return Vector3.zero;
        }

        // The ghost for each missing ingredient is shown with the ghost material; the ones already stored are hidden.
        [Restores(VC, "RefreshIngredients")]
        public static void RefreshIngredients(ActorVisual_Construction self) {
            ConstructionC.Components.TryGet(self.Id, out ConstructionC constructionC);
            if (constructionC.State != ConstructionC.EState.CollectResources) {
                self.ClearItems();
                return;
            }
            if (!StorageModule.Component.Components.TryGetInChildren(self.Id, out StorageModule.Component storageC, out int _)) return;
            Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                ItemActorType type = cost[i].Item;
                if (!self.m_items.TryGetValue(type, out List<ActorVisual> visuals)) continue;
                int stored = storageC.StoredItems.GetQuantity(type);
                for (int j = 0; j < visuals.Count; j++) {
                    if (j < stored) {
                        visuals[j].gameObject.SetActive(false);
                    } else {
                        visuals[j].gameObject.SetActive(true);
                        visuals[j].SetMaterialOverride(self.m_resourceGhostMaterial);
                    }
                }
            }
        }

        [Restores(VC, "AddIngredients")]
        public static void AddIngredients(ActorVisual_Construction self) {
            ConstructionC constructionC = ConstructionC.Components.Get(self.Id);
            if (constructionC.State != ConstructionC.EState.CollectResources) {
                self.ClearItems();
                return;
            }
            if (!StorageModule.Component.Components.TryGetInChildren(self.Id, out StorageModule.Component _, out int storageId)) return;
            PositionModule.Component storagePosC = PositionModule.Component.Components.Get(storageId);
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.Id);
            Vector3 storageWorld = WorldOf(ref PositionModule.Component.__f_m_levelPosition(ref storagePosC));
            float floor = SingletonManager<GridManager>.Instance.SampleFloorHeight(LP.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref storagePosC)),
                new Vector3(storageWorld.x, 0f, storageWorld.z)) + 0.2f;
            Vector3 ownWorld = WorldOf(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
            float z = storageWorld.z - ownWorld.z;
            float xSpacing = ActorVisual_Construction.s_xSpacing;
            z += 0.5f;
            float x = 0.5f - (float)(constructionC.ConstructionCost.Length - 1) * xSpacing * 0.5f;
            float y = floor;
            self.ClearItems();
            Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                ItemActorType type = cost[i].Item;
                int quantity = cost[i].Quantity;
                VisualModule visualModule = type.GetModule<VisualModule>();
                if (!self.m_items.TryGetValue(type, out List<ActorVisual> visuals)) {
                    visuals = new List<ActorVisual>();
                    self.m_items[type] = visuals;
                }
                for (int j = 0; j < quantity; j++) {
                    if (visualModule.VisualModeType == null) continue;
                    AssetReference asset = visualModule.VisualModeType.GetFirstVisualAssetReference();
                    if (asset == null) continue;
                    ActorVisual visual = self.Parent.GetActorVisual(type, asset);
                    visual.transform.SetParent(self.transform, false);
                    visual.transform.localPosition = new Vector3(x, y, z);
                    visual.RectifyVisual();
                    Vector3 up = Vector3.up;
                    float ySpacing = ActorVisual_Construction.s_ySpacing;
                    x = up.x * ySpacing + x;
                    y = up.y * ySpacing + y;
                    z = up.z * ySpacing + z;
                    visuals.Add(visual);
                }
                y = floor;
                x += ActorVisual_Construction.s_xSpacing;
            }
        }
    }
}
