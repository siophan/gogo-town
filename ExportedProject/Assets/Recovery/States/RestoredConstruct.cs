using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar;
using Core.Common;
using Core.Grids;
using Core.Managers;
using Core.Recipes;
using Core.Serialization;
using Core.Story;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Actors.Types.ConstructionActorType (+Component): building sites. Translated from
    // isil-annotated/ConstructionActorType.txt and ConstructionActorType_NestedType_Component.txt.
    public static class RestoredConstruct {
        const string T = "Core.Actors.Types.ConstructionActorType";
        const string C = "Core.Actors.Types.ConstructionActorType/Component";

        // ======================= ConstructionActorType =======================
        // Inlined ActorType field initialisers (m_showInCollections, m_radiositySingleHeight, VisPriority).
        [Restores(T, ".ctor")]
        public static void Ctor(ConstructionActorType self) {
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = (ActorType.VisiblityPriority)1;
        }

        [Restores(T, "get_DefaultModules")]
        public static Type[] get_DefaultModules(ConstructionActorType self) => new Type[] { typeof(FootprintCollisionModifierModule) };

        [Restores(T, "get_Components")]
        public static ComponentCollection<ConstructionActorType.Component> get_Components() => ConstructionActorType.Component.Components;

        [Restores(T, "get_ConstructionZones")]
        public static PropActorType.ConstructionZone[] get_ConstructionZones(ConstructionActorType self) {
            if (self.m_overrideConstructionZones.Override)
                return OverrideValue<PropActorType.ConstructionZone[]>.__f_m_value(ref self.m_overrideConstructionZones);
            return self.m_defaultActorType != null ? self.m_defaultActorType.m_constructionZones : null;
        }

        // OverrideValue.GetOrElse inlined.
        [Restores(T, "get_ConstructionCost")]
        public static Recipe.Ingredient[] get_ConstructionCost(ConstructionActorType self) {
            Recipe.Ingredient[] fallback = self.m_defaultActorType != null ? self.m_defaultActorType.ConstructionCost : null;
            return self.m_overrideConstructionCost.Override
                ? OverrideValue<Recipe.Ingredient[]>.__f_m_value(ref self.m_overrideConstructionCost)
                : fallback;
        }

        [Restores(T, "get_ConstructionDuration")]
        public static int get_ConstructionDuration(ConstructionActorType self) {
            int fallback = self.m_defaultActorType != null ? self.m_defaultActorType.m_constructionDuration : 0;
            return self.m_overrideConstructionDuration.Override
                ? OverrideValue<int>.__f_m_value(ref self.m_overrideConstructionDuration)
                : fallback;
        }

        [Restores(T, "SetConstructionZones")]
        public static void SetConstructionZones(ConstructionActorType self, PropActorType.ConstructionZone[] a_collection) {
            OverrideValue<PropActorType.ConstructionZone[]>.__f_m_value(ref self.m_overrideConstructionZones) = a_collection;
            self.m_overrideConstructionZones.Override = true;
        }

        [Restores(T, "InitInternal")]
        public static void InitInternal(ConstructionActorType self, Actor a_actor) {
            var comp = default(ConstructionActorType.Component);
            comp.Source = self;
            if (self.m_defaultActorType != null) comp.Target = self.m_defaultActorType;
            ConstructionActorType.Component.Components.Add(a_actor.Id, comp, false, false);
        }

        [Restores(T, "LoadInternal")]
        public static void LoadInternal(ConstructionActorType self, int a_actorId, Dictionary<Type, int> a_componentMap) { }

        // Copies the default prop's footprint onto this type's own footprint module.
        [Restores(T, "OnValidateInternal")]
        public static void OnValidateInternal(ConstructionActorType self) {
            self.__base_OnValidateInternal();
            if (self.m_defaultActorType == null) return;
            FootprintModule source = self.m_defaultActorType.GetModule<FootprintModule>();
            if (source == null) return;
            FootprintModule own = self.GetModule<FootprintModule>();
            if (own == null) return;
            own.GridFootprint = source.GridFootprint;
        }

        // Props without a construction cost are created directly; otherwise an "ActorType_Construction" site is created
        // (inlined ActorManager.CreateActorWithPosition without the creation event), given the prop as its target and the
        // prop's footprint / rotation, registered in the grid, and only then announced.
        [Restores(T, "CreateConstruction")]
        public static Actor CreateConstruction(GridManager.Grid a_grid, PropActorType a_prop, Vector2Int a_targetCoordinates,
            List<Vector2Int> a_gridFootprint, HashSet<Vector2Int> a_allCoords, int a_rotation, out bool a_isConstruction) {
            var position = new LevelPosition(new Vector3(a_targetCoordinates.x, 0f, a_targetCoordinates.y), a_grid.Level);
            ActorUtils.ClearVegetation(position, a_allCoords);
            ZonedPropActorType.GetZoneAtPosition(a_targetCoordinates, a_grid.Level);

            if (a_prop.ConstructionCost == null || a_prop.ConstructionCost.Length == 0) {
                a_isConstruction = false;
                return SingletonManager<ActorManager>.Instance.CreateActorWithPosition(a_prop, position, -1, null, "", -1, true, false, false, a_rotation);
            }

            a_isConstruction = true;
            var footprint = new List<Vector2Int>(a_gridFootprint);
            ConstructionActorType type = AssetManager.Instance.GetAssetWithName<ConstructionActorType>("ActorType_Construction", false);
            ActorManager manager = SingletonManager<ActorManager>.Instance;

            string name = "";
            if (string.IsNullOrEmpty(name)) name = type.m_threadSafeName;
            int id = manager.GetNextFreeId();
            type.BeforeCreateInternal(position, false, 0);
            var actor = new Actor(name, id);
            manager.AddActor(actor);
            manager.RegisterActorType(type, actor);
            actor.Init(type, -1, null);
            PositionModule.Component.SetPosition(actor.Id, position, false, true, false);
            actor.OnCreated(true, true);
            actor.ActorType.InitChildren(actor, false, false, 0);

            ConstructionActorType.Component.Components.TryGet(actor.Id, out ConstructionActorType.Component constructionC);
            constructionC.Target = a_prop;
            ConstructionActorType.Component.Components.Commit(constructionC, true);

            FootprintModule.Component.Components.TryGet(actor.Id, out FootprintModule.Component footprintC);
            FootprintModule.Component.__f_m_customFootprint(ref footprintC) = footprint;
            FootprintModule.Component.__f_m_hasCustomFootprint(ref footprintC) = true;
            footprintC.LocalRotation = a_rotation;
            footprintC.UpdateRotation();
            FootprintModule.Component.Components.Commit(footprintC, true);

            PositionModule.Component.Components.TryGet(actor.Id, out PositionModule.Component positionC);
            SingletonManager<GridManager>.Instance.MoveActor(actor.ActorType, a_grid.Level, a_grid.Level, actor.Id, ref positionC, ref footprintC, false);
            SingletonManager<ActorManager>.Instance.TriggerActorCreated(actor);
            return actor;
        }

        // Native tests the out parameter itself (just cleared) instead of the component's Target, so this never
        // reports a construction storage; kept as shipped.
        [Restores(T, "IsConstructionStorage")]
        public static bool IsConstructionStorage(int a_actorId, out ActorType a_actorType) {
            a_actorType = null;
            if (!StorageModule.Component.Components.Has(a_actorId)) return false;
            int root = Actor.GetRootActor(a_actorId);
            if (!ConstructionActorType.Component.Components.TryGet(root, out ConstructionActorType.Component constructionC)) return false;
            if (a_actorType != null) {
                a_actorType = constructionC.Target;
                return true;
            }
            return false;
        }

        // ======================= ConstructionActorType.Component =======================
        [Restores(C, "TryGet")]
        public static bool C_TryGet(ref ConstructionActorType.Component self, int a_actorId) =>
            ConstructionActorType.Component.Components.TryGet(a_actorId, out self);

        [Restores(C, "Add")]
        public static void C_Add(ref ConstructionActorType.Component self, int a_actorId, bool a_replaceIfExists) =>
            ConstructionActorType.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(C, "Commit")]
        public static void C_Commit(ref ConstructionActorType.Component self, bool a_triggerChangeEvent) =>
            ConstructionActorType.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores(C, "TryGetInChildren")]
        public static bool C_TryGetInChildren(ref ConstructionActorType.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ConstructionActorType.Component.Components.TryGetInChildren(a_parentId, out ConstructionActorType.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(C, "ClearComponents")]
        public static void C_ClearComponents(ref ConstructionActorType.Component self) => ConstructionActorType.Component.Components.ClearComponents();

        [Restores(C, "Dispose")]
        public static void C_Dispose(ref ConstructionActorType.Component self) => self.Commit(true);

        [Restores(C, "Serialize")]
        public static void C_Serialize(ref ConstructionActorType.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(C, "SerializeChild")]
        public static void C_SerializeChild(ref ConstructionActorType.Component self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.Source, null);
            a_serializer.AddSO(14, ref self.Target, null);
            a_serializer.AddListInt(14, ref self.Interactions, null);
            a_serializer.AddListInt(14, ref self.InteractionsComplete, null);
            a_serializer.AddChildSerialize(14, ref self.TimeRemaining);
            a_serializer.AddEnum(14, ref self.State, ConstructionActorType.Component.EState.Init); // inlined in native
            a_serializer.AddInt(14, ref self.StorageActor, 0);
            a_serializer.AddAssetReference(58, ref self.VisualSelectionOverrideRef);
        }

        [Restores(C, "SetDefaultValues")]
        public static void C_SetDefaultValues(ref ConstructionActorType.Component self) { }

        [Restores(C, "get_ConstructionZones")]
        public static PropActorType.ConstructionZone[] C_get_ConstructionZones(ref ConstructionActorType.Component self) {
            ConstructionActorType source = self.Source;
            if ((object)source == null) throw new NullReferenceException();
            PropActorType.ConstructionZone[] fallback = self.Target != null ? self.Target.m_constructionZones : null;
            return source.m_overrideConstructionZones.Override
                ? OverrideValue<PropActorType.ConstructionZone[]>.__f_m_value(ref source.m_overrideConstructionZones)
                : fallback;
        }

        [Restores(C, "get_ConstructionDuration")]
        public static int C_get_ConstructionDuration(ref ConstructionActorType.Component self) {
            ConstructionActorType source = self.Source;
            if ((object)source == null) throw new NullReferenceException();
            int fallback = self.Target != null ? self.Target.m_constructionDuration : 0;
            return source.m_overrideConstructionDuration.Override
                ? OverrideValue<int>.__f_m_value(ref source.m_overrideConstructionDuration)
                : fallback;
        }

        [Restores(C, "get_CanBegin")]
        public static bool C_get_CanBegin(ref ConstructionActorType.Component self) {
            if (!self.Source.m_requiresFlagToUnlock) return true;
            return SingletonManager<StoryManager>.Instance.IsFlagActive(self.Source.m_canBuildFlag);
        }

        // UnderConstruction_Up, UnderConstruction_Wait, ReadyToComplete, UnderConstruction_Down.
        [Restores(C, "AreConstructionVisualsVisible")]
        public static bool C_AreConstructionVisualsVisible(ref ConstructionActorType.Component self) {
            int state = (int)self.State;
            return state == 5 || (uint)(state - 6) <= 1u || state == 8;
        }

        [Restores(C, "SetUnderConstruction")]
        public static void C_SetUnderConstruction(ref ConstructionActorType.Component self) {
            self.TimeRemaining.SetTimeRemaining(ConstructionActorType.Component.__f_s_animateBuildDuration());
            self.State = ConstructionActorType.Component.EState.UnderConstruction_Up;
        }

        [Restores(C, "SetCompleted")]
        public static void C_SetCompleted(ref ConstructionActorType.Component self) {
            self.TimeRemaining.SetTimeRemaining(ConstructionActorType.Component.__f_s_animateBuildDuration());
            self.State = ConstructionActorType.Component.EState.UnderConstruction_Down;
            FootprintCollisionModifierModule.Component.ApplyColliderOverride(self.ActorId, false);
        }

        // Cost of the item minus what the site's child storage already holds; -1 without a storage child.
        [Restores(C, "GetQuantityRemaining")]
        public static int C_GetQuantityRemaining(ref ConstructionActorType.Component self, ItemActorType a_itemActorType) {
            int total = 0;
            if (!StorageModule.Component.Components.TryGetInChildren(self.ActorId, out StorageModule.Component storageC, out int _)) return -1;
            Recipe.Ingredient[] cost = self.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                Recipe.Ingredient ingredient = cost[i];
                if (ingredient.Item == a_itemActorType) total += ingredient.Quantity;
            }
            return total - storageC.StoredItems.GetQuantity(a_itemActorType);
        }

        // Spawns one construction bench per zone (child of the site, at the site position + zone offset) and waits
        // for them; without zones the build animation starts at once.
        [Restores(C, "OnAllResourcesAdded")]
        public static void C_OnAllResourcesAdded(int a_actorId) {
            ConstructionActorType.Component comp = ConstructionActorType.Component.Components.Get(a_actorId);
            if (comp.ConstructionZones.Length == 0) {
                comp.State = ConstructionActorType.Component.EState.UnderConstruction_Up;
            } else {
                PositionModule.Component positionC = PositionModule.Component.Components.Get(a_actorId);
                comp.Interactions = new List<int>();
                PropActorType.ConstructionZone[] zones = comp.ConstructionZones;
                for (int i = 0; i < zones.Length; i++) {
                    PropActorType.ConstructionZone zone = zones[i];
                    LevelPosition position = PositionModule.Component.__f_m_levelPosition(ref positionC);
                    position.Set(position.WorldPosition, new Vector3(zone.Position.x, 0f, zone.Position.y));
                    Actor bench = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(
                        comp.Source.m_constructionBenchActorType, position, a_actorId, null, "", -1, false, false, false, 0);
                    comp.Interactions.Add(bench.Id);
                }
                comp.State = ConstructionActorType.Component.EState.InteractWithBenches;
            }
            ConstructionActorType.Component.Components.Commit(comp, true);
        }

        // Returns true once every construction zone's bench has been worked.
        [Restores(C, "OnInteractionComplete")]
        public static bool C_OnInteractionComplete(int a_actorId, int a_interaction) {
            ConstructionActorType.Component comp = ConstructionActorType.Component.Components.Get(a_actorId);
            if (comp.InteractionsComplete == null) comp.InteractionsComplete = new List<int>();
            comp.InteractionsComplete.Add(a_interaction);
            ConstructionActorType.Component.Components.Commit(comp, true);
            return comp.InteractionsComplete.Count >= comp.ConstructionZones.Length;
        }

        [Restores(C, "OnInteractionsComplete")]
        public static void C_OnInteractionsComplete(int a_actorId) {
            ConstructionActorType.Component comp = ConstructionActorType.Component.Components.Get(a_actorId);
            comp.State = ConstructionActorType.Component.EState.BenchesComplete;
            comp.TimeRemaining.SetTimeRemaining(comp.ConstructionDuration);
            ConstructionActorType.Component.Components.Commit(comp, true);
        }

        [Restores(C, "GetValue")]
        public static TValue C_GetValue<TValue>(ref ConstructionActorType.Component self, string a_command, TValue a_default) => a_default;

        // ======================= leaf outside the area (COMMON.md rule 4) =======================
        // FootprintCollisionModifierModule is ConstructionActorType's default module; SetCompleted calls this.
        // Native inlines SetApplyState (m_active != a_apply -> set) and commits only on a change.
        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule/Component", "ApplyColliderOverride")]
        public static void FootprintCollisionModifier_ApplyColliderOverride(int a_actorId, bool a_apply) {
            if (!FootprintCollisionModifierModule.Component.Components.TryGet(a_actorId, out FootprintCollisionModifierModule.Component comp)) return;
            if (!comp.SetApplyState(a_apply)) return;
            comp.Commit(true);
        }
    }
}
