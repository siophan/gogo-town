using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Bags;
using Core.Common;
using Core.Data;
using Core.GameLogic;
using Core.Items;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Recipes;
using Core.Serialization;
using Core.Sim.Systems;
using Core.UserIcons;
using Core.Utils;
using Core.Zones;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Actor-module init path translated from native code: each module's .ctor field initialisers and InitInternal
    // (which adds that module's ECS component to the new actor), the ActorModule dispatchers, and the standard
    // IActorComponent collection plumbing of every module component struct (RotationModule.Component pattern).
    public static class RestoredModulesCore {
        // ================= ActorModule (base) =================
        [Restores("Core.Actors.ActorModule", "get_Id")]
        public static string ActorModule_Id(ActorModule self) => self.GetType().Name;

        [Restores("Core.Actors.ActorModule", "get_ModuleActorType")]
        public static ActorType ActorModule_ModuleActorType(ActorModule self) =>
            SingletonManager<Core.Assets.AssetManager>.Instance.GetFirstAssetOfType<ModuleActorType>();

        [Restores("Core.Actors.ActorModule", "get_DisplayName")]
        public static LocalizedString ActorModule_DisplayName(ActorModule self) => LocalizedString.Empty;

        [Restores("Core.Actors.ActorModule", "get_LocalOffset")]
        public static Vector3 ActorModule_LocalOffset(ActorModule self) => Vector3.zero;

        [Restores("Core.Actors.ActorModule", "InitChildren")]
        public static void ActorModule_InitChildren(ActorModule self, Actor a_actor) => self.InitChildrenInternal(a_actor);

        [Restores("Core.Actors.ActorModule", "PostInitChildren")]
        public static void ActorModule_PostInitChildren(ActorModule self, Actor a_actor) => self.PostInitChildrenInternal(a_actor);

        [Restores("Core.Actors.ActorModule", "OnCreated")]
        public static void ActorModule_OnCreated(ActorModule self, Actor a_actor) => self.OnCreatedInternal(a_actor);

        [Restores("Core.Actors.ActorModule", "OnDestroyed")]
        public static void ActorModule_OnDestroyed(ActorModule self, Actor a_actor) => self.OnDestroyedInternal(a_actor);

        [Restores("Core.Actors.ActorModule", "PostLoad")]
        public static void ActorModule_PostLoad(ActorModule self, Actor a_actor) => self.OnPostLoadInternal(a_actor);

        // Native is an iterator that yields nothing.
        [Restores("Core.Actors.ActorModule", "InitComponents")]
        public static IEnumerable<IActorComponent> ActorModule_InitComponents(ActorModule self, bool a_isLoad) =>
            Array.Empty<IActorComponent>(); // approx: native returns a compiler iterator object, same (empty) sequence

        [Restores("Core.Actors.ActorModule", "ValidateModule")]
        public static bool ActorModule_ValidateModule(ActorModule self, out string a_reason) {
            a_reason = "";
            return true;
        }

        [Restores("Core.Actors.ActorModule", "Has")]
        public static bool ActorModule_Has<T>(int a_actorId, out T a_module) where T : ActorModule {
            a_module = null;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out var actor)) return false;
            return Actor.__f_m_actorType(actor).HasModule(out a_module);
        }

        // ================= IActionsModuleInjector (default interface method) =================
        // Modules that inject a default ActionsModule component (e.g. storage take/place/sort) when the actor type
        // does not already carry an ActionsModule.
        // Public so other modules / actor types whose export carries an empty explicit copy can forward to it.
        public static void TryAddActionsComponentImpl(IActionsModuleInjector self, Actor a_actor) {
            if (!self.ShouldInjectActions(a_actor)) return;
            if (Actor.__f_m_actorType(a_actor).HasModule(typeof(ActionsModule))) return;
            int id = Actor.__f_m_id(a_actor);
            if (ActionsModule.Component.Components.Has(id)) return;
            var actions = self.InitialiseActionsComponent();
            ActionsModule.Component.Components.Add(id, actions, false, false);
            if (!ActorComponent.Components.TryGet(id, out var actorComponent))
                throw new Exception(string.Format("Whoops, {0} does not have an actor component!?", id));
            actorComponent.HasActions = true;
            ActorComponent.Components.Commit(actorComponent, true); // ActorComponent.Commit(true) forwards here
        }

        [Restores("Core.Actors.Modules.IActionsModuleInjector", "TryAddActionsComponent")]
        public static void ActionsModuleInjector_TryAddActionsComponent(IActionsModuleInjector self, Actor a_actor) =>
            TryAddActionsComponentImpl(self, a_actor);

        // ================= ActorStateModule =================
        [Restores("Core.Actors.Modules.ActorStateModule", ".ctor")]
        public static void ActorStateModule_Ctor(ActorStateModule self) => self.Name = "Actor State";

        [Restores("Core.Actors.Modules.ActorStateModule", "get_Components")]
        public static ComponentCollection<ActorStateModule.Component> ActorStateModule_Components() => ActorStateModule.Component.Components;

        [Restores("Core.Actors.Modules.ActorStateModule", "InitInternal")]
        public static void ActorStateModule_InitInternal(ActorStateModule self, Actor a_actor) {
            var component = new ActorStateModule.Component { States = new HashSet<ActorStateModule.EState>() };
            ActorStateModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // True when the actor's state set contains a_state; with a_orNull also when the actor has no states.
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Is")]
        public static bool ActorState_Is(int a_actorId, ActorStateModule.EState a_state, bool a_orNull) {
            if (!ActorStateModule.Component.Components.TryGet(a_actorId, out var component)) return false;
            var states = component.States;
            if (a_orNull && (states == null || states.Count == 0)) return true;
            foreach (var state in states)
                if (state == a_state) return true;
            return false;
        }

        // ================= StorageModule =================
        [Restores("Core.Actors.Modules.Interaction.StorageModule", ".ctor")]
        public static void StorageModule_Ctor(StorageModule self) {
            self.Name = "Storage";
            StorageModule.__f_m_addPlaceAction(self) = true;
            StorageModule.__f_m_addTakeAction(self) = true;
        }

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_Components")]
        public static ComponentCollection<StorageModule.Component> StorageModule_Components() => StorageModule.Component.Components;

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_Id")]
        public static string StorageModule_Id(StorageModule self) => StorageModule.__f_m_createActor(self) ? self.Name : self.GetType().Name;

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_CreateActor")]
        public static bool StorageModule_CreateActor(StorageModule self) => StorageModule.__f_m_createActor(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_ItemVisualXOffset")]
        public static Vector3 StorageModule_ItemVisualXOffset(StorageModule self) => StorageModule.__f_m_itemVisualXOffset(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_ItemVisualYOffset")]
        public static Vector3 StorageModule_ItemVisualYOffset(StorageModule self) => StorageModule.__f_m_itemVisualYOffset(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_ItemVisualZOffset")]
        public static Vector3 StorageModule_ItemVisualZOffset(StorageModule self) => StorageModule.__f_m_itemVisualZOffset(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_VisualPivotOverride")]
        public static OverrideValue<Vector3> StorageModule_VisualPivotOverride(StorageModule self) => StorageModule.__f_m_visualPivotOverride(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_MaxStorageSize")]
        public static int StorageModule_MaxStorageSize(StorageModule self) =>
            StorageModule.__f_m_storageSize(self).z * StorageModule.__f_m_storageSize(self).y * StorageModule.__f_m_storageSize(self).x;

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_IsInfiniteStorage")]
        public static bool StorageModule_IsInfiniteStorage(StorageModule self) =>
            StorageModule.__f_m_storageSize(self).x == 0 && StorageModule.__f_m_storageSize(self).y == 0 && StorageModule.__f_m_storageSize(self).z == 0;

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_StorageSize")]
        public static Vector3Int StorageModule_StorageSize(StorageModule self) => StorageModule.__f_m_storageSize(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_ItemVisualPosition")]
        public static Vector3 StorageModule_ItemVisualPosition(StorageModule self) => StorageModule.__f_m_itemVisualPosition(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_CellOffset")]
        public static Vector2Int StorageModule_CellOffset(StorageModule self) => StorageModule.__f_m_cellOffset(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_AddDefaultActions")]
        public static bool StorageModule_AddDefaultActions(StorageModule self) => StorageModule.__f_m_addDefaultActions(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_CanInspect")]
        public static bool StorageModule_CanInspect(StorageModule self) => StorageModule.__f_m_canInspect(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_StorageType")]
        public static StorageModule.EStorageType StorageModule_StorageType(StorageModule self) => StorageModule.__f_m_storageType(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_CanLock")]
        public static bool StorageModule_CanLock(StorageModule self) => StorageModule.__f_m_storageType(self) == 0 && StorageModule.__f_m_canLock(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_NumLockSlots")]
        public static int StorageModule_NumLockSlots(StorageModule self) => StorageModule.__f_m_numLockSlots(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_AllowedToDeposit")]
        public static PermissionsGroupDef StorageModule_AllowedToDeposit(StorageModule self) => StorageModule.__f_m_allowedToDeposit(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_AllowedToWithdraw")]
        public static PermissionsGroupDef StorageModule_AllowedToWithdraw(StorageModule self) => StorageModule.__f_m_allowedToWithdraw(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_AllowedItems")]
        public static ActorCollection StorageModule_AllowedItems(StorageModule self) => StorageModule.__f_m_allowedItems(self);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_DestroyOnBloodMoon")]
        public static bool StorageModule_DestroyOnBloodMoon(StorageModule self) => StorageModule.__f_m_destroyOnBloodMoon(self);

        // Cell offset (x, z) as a local position.
        [Restores("Core.Actors.Modules.Interaction.StorageModule", "get_LocalOffset")]
        public static Vector3 StorageModule_LocalOffset(StorageModule self) => new Vector3(StorageModule.__f_m_cellOffset(self).x, 0f, StorageModule.__f_m_cellOffset(self).y);

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "Core.Actors.Modules.IActionsModuleInjector.ShouldInjectActions")]
        public static bool StorageModule_ShouldInjectActions(StorageModule self, Actor a_actor) {
            if (!StorageModule.__f_m_addDefaultActions(self)) return false;
            return StorageModule.__f_m_addTakeAction(self) || StorageModule.__f_m_addPlaceAction(self) || StorageModule.__f_m_allowSorting(self);
        }

        // Default storage actions (take / place / sort) from the logic global vars, in a fresh ActionsModule.
        [Restores("Core.Actors.Modules.Interaction.StorageModule", "Core.Actors.Modules.IActionsModuleInjector.InitialiseActionsComponent")]
        public static ActionsModule.Component StorageModule_InitialiseActionsComponent(StorageModule self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            var actions = new List<ActionsModule.ActionDefinition>();
            if (StorageModule.__f_m_addTakeAction(self)) actions.Add(logic.Storage_Take);
            if (StorageModule.__f_m_addPlaceAction(self)) actions.Add(logic.Storage_Place);
            if (StorageModule.__f_m_allowSorting(self)) actions.Add(logic.Storage_Sort);
            module.SetActions(actions);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave StorageModule an explicit (empty) copy of the interface default method; native has none.
        [Restores("Core.Actors.Modules.Interaction.StorageModule", "Core.Actors.Modules.IActionsModuleInjector.TryAddActionsComponent")]
        public static void StorageModule_TryAddActionsComponent(StorageModule self, Actor a_actor) => TryAddActionsComponentImpl(self, a_actor);

        // Storage component (item grid sized by the module) plus the position / rotation / footprint components a
        // storage child actor needs when its type has none of its own.
        [Restores("Core.Actors.Modules.Interaction.StorageModule", "InitInternal")]
        public static void StorageModule_InitInternal(StorageModule self, Actor a_actor) {
            var component = new StorageModule.Component {
                Source = self,
                StoredItems = new ActorItemStorage(StorageModule.__f_m_storageSize(self), StorageModule.__f_m_maxQuantity(self)),
            };
            int id = Actor.__f_m_id(a_actor);
            StorageModule.Component.Components.Add(id, component, false, false);
            if (!PositionModule.Component.Components.Has(id))
                PositionModule.Component.Components.Add(id, default, false, false);
            if (!RotationModule.Component.Components.Has(id)) {
                var rotation = new RotationModule.Component { Rotation = Quaternion.identity, LocalRotation = Quaternion.identity };
                RotationModule.Component.Components.Add(id, rotation, false, false);
            }
            if (!FootprintModule.Component.Components.Has(id)) {
                var footprint = new List<Vector2Int> { Vector2Int.zero };
                FootprintModule.Component.Components.Add(id, FootprintModule.Component.FromFootprint(footprint), false, false);
            }
        }

        [Restores("Core.Actors.Modules.Interaction.StorageModule", "GetStorage")]
        public static bool StorageModule_GetStorage(int a_actorId, out StorageModule.Component a_component) {
            if (StorageModule.Component.Components.TryGetInChildren(a_actorId, out a_component, out _)) return true;
            a_component = default;
            return false;
        }

        // ================= InventoryModuleBase<T> / RecipeInventoryModule =================
        [Restores("Core.Actors.Modules.InventoryModuleBase`1", ".ctor")]
        public static void InventoryModuleBase_Ctor<T>(InventoryModuleBase<T> self) where T : ScriptableObjectWithGUID, IInventoryItem =>
            self.Name = "InventoryModule (" + typeof(T).Name + ")";

        [Restores("Core.Actors.Modules.InventoryModuleBase`1", "get_Components")]
        public static ComponentCollection<InventoryModuleBase<T>.Component> InventoryModuleBase_Components<T>() where T : ScriptableObjectWithGUID, IInventoryItem =>
            InventoryModuleBase<T>.Component.Components;

        [Restores("Core.Actors.Modules.InventoryModuleBase`1", "get_Slots")]
        public static InventoryModuleBase<T>.Slot[] InventoryModuleBase_Slots<T>(InventoryModuleBase<T> self) where T : ScriptableObjectWithGUID, IInventoryItem =>
            InventoryModuleBase<T>.__f_m_slots(self);

        [Restores("Core.Actors.Modules.InventoryModuleBase`1", "InitInternal")]
        public static void InventoryModuleBase_InitInternal<T>(InventoryModuleBase<T> self, Actor a_actor) where T : ScriptableObjectWithGUID, IInventoryItem {
            var component = default(InventoryModuleBase<T>.Component);
            component.Init(self);
            InventoryModuleBase<T>.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // Slot GUID -> default item, plus an empty order book.
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "Init")]
        public static void Inventory_Component_Init<T>(ref InventoryModuleBase<T>.Component self, InventoryModuleBase<T> a_source) where T : ScriptableObjectWithGUID, IInventoryItem {
            self.Source = a_source;
            var slots = new Dictionary<int, T>();
            InventoryModuleBase<T>.Component.__f_m_slots(ref self) = slots;
            foreach (var slot in InventoryModuleBase<T>.__f_m_slots(self.Source)) slots.Add(slot.GUID, slot.DefaultValue); // TryInsert(ThrowOnExisting)
            self.Orders = new Dictionary<int, RecipeOrder>();
        }

        [Restores("Core.Actors.Modules.Inventories.RecipeInventoryModule", ".ctor")]
        public static void RecipeInventoryModule_Ctor(RecipeInventoryModule self) => self.DemandFillPercent = 1f;

        [Restores("Core.Actors.Modules.Inventories.RecipeInventoryModule", "InitInternal")]
        public static void RecipeInventoryModule_InitInternal(RecipeInventoryModule self, Actor a_actor) {
            self.__base_InitInternal(a_actor);
            RecipeProgressComponent.Components.Add(Actor.__f_m_id(a_actor), default, false, false);
        }

        // Cache the input / output storage child actor ids once the children exist.
        [Restores("Core.Actors.Modules.Inventories.RecipeInventoryModule", "PostInitChildrenInternal")]
        public static void RecipeInventoryModule_PostInitChildrenInternal(RecipeInventoryModule self, Actor a_actor) {
            int id = Actor.__f_m_id(a_actor);
            if (!InventoryModuleBase<Recipe>.Component.Components.TryGet(id, out var component)) return;
            bool dirty = false;
            var input = self.GetInputStorage(id);
            if (input != null) { component.StorageInCache = Actor.__f_m_id(input); dirty = true; }
            var output = self.GetOutputStorage(id);
            if (output != null) { component.StorageOutCache = Actor.__f_m_id(output); dirty = true; }
            if (dirty) component.Commit(false);
        }

        // ================= BagModule =================
        [Restores("Core.Bags.BagModule", "get_Components")]
        public static ComponentCollection<BagModule.Component> BagModule_Components() => BagModule.Component.Components;

        [Restores("Core.Bags.BagModule", "InitInternal")]
        public static void BagModule_InitInternal(BagModule self, Actor a_actor) =>
            BagModule.Component.Components.Add(Actor.__f_m_id(a_actor), new BagModule.Component { Source = self }, false, false);

        // ================= ItemModule =================
        [Restores("Core.Actors.Modules.ItemModule", ".ctor")]
        public static void ItemModule_Ctor(ItemModule self) => self.Name = "Garbage Item";

        [Restores("Core.Actors.Modules.ItemModule", "get_Components")]
        public static ComponentCollection<ItemModule.Component> ItemModule_Components() => ItemModule.Component.Components;

        [Restores("Core.Actors.Modules.ItemModule", "GetDecomposeTime")]
        public static int ItemModule_GetDecomposeTime(ItemModule self) {
            if (self.OverrideDecomposeInMinutes > 0) return self.OverrideDecomposeInMinutes;
            if (!GlobalVariableManager.TryGet<GlobalVars_Items>(out var items))
                throw new Exception("Unable to load GlobalVars_Items");
            return items.DefaultDisposeItemInMinutes;
        }

        [Restores("Core.Actors.Modules.ItemModule", "InitInternal")]
        public static void ItemModule_InitInternal(ItemModule self, Actor a_actor) {
            int minutes = self.GetDecomposeTime();
            var component = new ItemModule.Component { Source = self, MinutesUntilDecompose = minutes, LastMinute = 0 };
            ItemModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        [Restores("Core.Actors.Modules.ItemModule/Component", "SetDefaultValues")]
        public static void Item_Component_SetDefaultValues(ref ItemModule.Component self) {
            self.MinutesUntilDecompose = 0;
            self.LastMinute = 0;
        }

        // ================= ItemSizeModule =================
        [Restores("Core.Actors.Modules.ItemSizeModule", ".ctor")]
        public static void ItemSizeModule_Ctor(ItemSizeModule self) => self.Name = "Item Size";

        [Restores("Core.Actors.Modules.ItemSizeModule", "get_Components")]
        public static ComponentCollection<ItemSizeModule.Component> ItemSizeModule_Components() => ItemSizeModule.Component.Components;

        [Restores("Core.Actors.Modules.ItemSizeModule", "get_Id")]
        public static string ItemSizeModule_Id(ItemSizeModule self) => self.Name;

        [Restores("Core.Actors.Modules.ItemSizeModule", "get_ItemSize")]
        public static ItemSize ItemSizeModule_ItemSize(ItemSizeModule self) => ItemSizeModule.__f_m_itemSize(self);

        [Restores("Core.Actors.Modules.ItemSizeModule", "InitInternal")]
        public static void ItemSizeModule_InitInternal(ItemSizeModule self, Actor a_actor) =>
            ItemSizeModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ItemSizeModule.Component { Source = self }, false, false);

        // ================= MoveableModule =================
        [Restores("Core.Actors.Modules.MoveableModule", ".ctor")]
        public static void MoveableModule_Ctor(MoveableModule self) {
            self.Name = "Move";
            self.SteerAngle = 60f;
            self.MoveSpeed = 30f;
            self.Drag = 0.98f;
            self.BrakeDrag = 0.95f;
            self.Traction = 1f;
            self.LostTractionDrag = 0.1f;
            self.LoseTractionAngleRadians = 0.3f;
            self.ImpulseDrag = 5f;
            self.ImpulseDecay = 1f;
            self.ImpulseAmount = 250f;
            self.ImpulseHeadingRotationSpeed = 8f;
            self.Mass = 1000f;
            self.BaseSpeedMultiplier = 0.25f;
            self.MaxVelocity = 2.5f;
            self.Acceleration = 45f;
            self.BackfacingDampen = -0.5f;
            self.DecaySpeed = 18f;
            self.HeadingRotationSpeed = 8f;
            self.pathingAgentType = Core.Grids.Pathing.PathFilter.WALKABLE;
        }

        [Restores("Core.Actors.Modules.MoveableModule", "get_Components")]
        public static ComponentCollection<MoveableModule.Component> MoveableModule_Components() => MoveableModule.Component.Components;

        [Restores("Core.Actors.Modules.MoveableModule", "get_Id")]
        public static string MoveableModule_Id(MoveableModule self) => self.Name;

        // Movement state plus the pathing and routing components every mover carries.
        [Restores("Core.Actors.Modules.MoveableModule", "InitInternal")]
        public static void MoveableModule_InitInternal(MoveableModule self, Actor a_actor) {
            int id = Actor.__f_m_id(a_actor);
            var component = new MoveableModule.Component { Source = self, Speed = 1f };
            MoveableModule.Component.Components.Add(id, component, false, false);
            var pathing = default(PathingComponent);
            pathing.PathFinding = true;
            PathingComponent.Components.Add(id, pathing, false, false);
            RoutingSystem.Component.Components.Add(id, default, false, false);
        }

        // ================= AnimationModule =================
        [Restores("Core.Actors.Modules.AnimationModule", ".ctor")]
        public static void AnimationModule_Ctor(AnimationModule self) => self.Name = "Animation";

        [Restores("Core.Actors.Modules.AnimationModule", "get_Components")]
        public static ComponentCollection<AnimationModule.Component> AnimationModule_Components() => AnimationModule.Component.Components;

        [Restores("Core.Actors.Modules.AnimationModule", "get_Id")]
        public static string AnimationModule_Id(AnimationModule self) => self.Name;

        [Restores("Core.Actors.Modules.AnimationModule", "InitInternal")]
        public static void AnimationModule_InitInternal(AnimationModule self, Actor a_actor) {
            var component = new AnimationModule.Component { Source = self, animEvents = new List<ActorEventSO.Instance>() };
            AnimationModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // ================= OwnerModule =================
        [Restores("Core.Actors.Modules.OwnerModule", ".ctor")]
        public static void OwnerModule_Ctor(OwnerModule self) => self.Name = "Owner";

        [Restores("Core.Actors.Modules.OwnerModule", "get_Components")]
        public static ComponentCollection<OwnerModule.Component> OwnerModule_Components() => OwnerModule.Component.Components;

        [Restores("Core.Actors.Modules.OwnerModule", "InitInternal")]
        public static void OwnerModule_InitInternal(OwnerModule self, Actor a_actor) {
            var component = new OwnerModule.Component { Source = self };
            component.Init();
            OwnerModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        [Restores("Core.Actors.Modules.OwnerModule/Component", "Init")]
        public static void Owner_Component_Init(ref OwnerModule.Component self) => OwnerModule.Component.__f_m_managedSlots(ref self) = new Dictionary<int, int>();

        // ================= PermissionsModule =================
        [Restores("Core.Actors.Modules.PermissionsModule", ".ctor")]
        public static void PermissionsModule_Ctor(PermissionsModule self) => self.Name = "Permissions";

        [Restores("Core.Actors.Modules.PermissionsModule", "get_Components")]
        public static ComponentCollection<PermissionsModule.Component> PermissionsModule_Components() => PermissionsModule.Component.Components;

        [Restores("Core.Actors.Modules.PermissionsModule", "InitInternal")]
        public static void PermissionsModule_InitInternal(PermissionsModule self, Actor a_actor) {
            var component = new PermissionsModule.Component { Source = self };
            PermissionsModule.Component.__f_m_permissions(ref component) =
                new HashSet<PermissionsDef>(self.Permissions, EqualityComparer<PermissionsDef>.Default);
            PermissionsModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // ================= ZoneModule =================
        [Restores("Core.Actors.Modules.ZoneModule", ".ctor")]
        public static void ZoneModule_Ctor(ZoneModule self) => self.Name = "Zone";

        [Restores("Core.Actors.Modules.ZoneModule", "get_Components")]
        public static ComponentCollection<ZoneModule.Component> ZoneModule_Components() => ZoneModule.Component.Components;

        [Restores("Core.Actors.Modules.ZoneModule", "get_Id")]
        public static string ZoneModule_Id(ZoneModule self) => self.Name;

        [Restores("Core.Actors.Modules.ZoneModule", "get_IsConstructionZone")]
        public static bool ZoneModule_IsConstructionZone(ZoneModule self) => ZoneModule.__f_m_isConstructionZone(self);

        [Restores("Core.Actors.Modules.ZoneModule", "get_AllowedSubActors")]
        public static PropActorType[] ZoneModule_AllowedSubActors(ZoneModule self) => ZoneModule.__f_m_allowedSubActors(self);

        [Restores("Core.Actors.Modules.ZoneModule", "get_UniqueSubActors")]
        public static PropActorType[] ZoneModule_UniqueSubActors(ZoneModule self) => ZoneModule.__f_m_uniqueSubActors(self);

        [Restores("Core.Actors.Modules.ZoneModule", "InitInternal")]
        public static void ZoneModule_InitInternal(ZoneModule self, Actor a_actor) =>
            ZoneModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ZoneModule.Component { Source = self }, false, false);

        // ================= ZoneAnchorModule =================
        [Restores("Core.Actors.Modules.ZoneAnchorModule", ".ctor")]
        public static void ZoneAnchorModule_Ctor(ZoneAnchorModule self) => self.Name = "Zone Anchor";

        [Restores("Core.Actors.Modules.ZoneAnchorModule", "get_Components")]
        public static ComponentCollection<ZoneAnchorModule.Component> ZoneAnchorModule_Components() => ZoneAnchorModule.Component.Components;

        [Restores("Core.Actors.Modules.ZoneAnchorModule", "InitInternal")]
        public static void ZoneAnchorModule_InitInternal(ZoneAnchorModule self, Actor a_actor) =>
            ZoneAnchorModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ZoneAnchorModule.Component { Source = self }, false, false);

        // ================= ZoneBlockerModule =================
        [Restores("Core.Zones.ZoneBlockerModule", ".ctor")]
        public static void ZoneBlockerModule_Ctor(ZoneBlockerModule self) => self.Name = "Zone Blocker";

        [Restores("Core.Zones.ZoneBlockerModule", "get_Components")]
        public static ComponentCollection<ZoneBlockerModule.Component> ZoneBlockerModule_Components() => ZoneBlockerModule.Component.Components;

        // Blockers that can be removed from the build menu are registered with the (MP) blocker cache.
        [Restores("Core.Zones.ZoneBlockerModule", "InitInternal")]
        public static void ZoneBlockerModule_InitInternal(ZoneBlockerModule self, Actor a_actor) {
            int id = Actor.__f_m_id(a_actor);
            ZoneBlockerModule.Component.Components.Add(id, new ZoneBlockerModule.Component { Source = self }, false, false);
            if (!SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out var cache)) return;
            if (!ZoneBlockerModule.Component.Components.TryGet(id, out var component)) return;
            if (!component.Source.CanRemove || !component.Source.UnlockedViaBuildMenu) return;
            cache.BuildMenuBlockers.Add(id);
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(cache) = true;
        }

        [Restores("Core.Zones.ZoneBlockerModule", "OnDestroyedInternal")]
        public static void ZoneBlockerModule_OnDestroyedInternal(ZoneBlockerModule self, Actor a_actor) {
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetData<ZoneBlockerCache>(out var cache))
                ZoneBlockerCache.__f_m_buildMenuBlockersDirty(cache) = true;
        }

        // ================= ManagerModule =================
        [Restores("Core.Actors.Modules.ManagerModule", ".ctor")]
        public static void ManagerModule_Ctor(Core.Actors.Modules.ManagerModule self) => self.Name = "Manager";

        [Restores("Core.Actors.Modules.ManagerModule", "get_Components")]
        public static ComponentCollection<Core.Actors.Modules.ManagerModule.Component> ManagerModule_Components() =>
            Core.Actors.Modules.ManagerModule.Component.Components;

        [Restores("Core.Actors.Modules.ManagerModule", "get_Id")]
        public static string ManagerModule_Id(Core.Actors.Modules.ManagerModule self) => self.Name;

        [Restores("Core.Actors.Modules.ManagerModule", "InitInternal")]
        public static void ManagerModule_InitInternal(Core.Actors.Modules.ManagerModule self, Actor a_actor) =>
            Core.Actors.Modules.ManagerModule.Component.Components.Add(Actor.__f_m_id(a_actor), default, false, false);

        // ================= ActionsModule =================
        [Restores("Core.Actors.Modules.ActionsModule", ".ctor")]
        public static void ActionsModule_Ctor(ActionsModule self) => self.Name = "Actions";

        [Restores("Core.Actors.Modules.ActionsModule", ".cctor")]
        public static void ActionsModule_Cctor() => ActionsModule.__f_s_TryGetActionWithGUID() = new ProfilerMarker("TryGetActionWithGUID");

        [Restores("Core.Actors.Modules.ActionsModule", "get_Components")]
        public static ComponentCollection<ActionsModule.Component> ActionsModule_Components() => ActionsModule.Component.Components;

        [Restores("Core.Actors.Modules.ActionsModule", "get_Id")]
        public static string ActionsModule_Id(ActionsModule self) => self.Name;

        [Restores("Core.Actors.Modules.ActionsModule", "get_Actions")]
        public static ActionsModule.ActionDefinition[] ActionsModule_Actions(ActionsModule self) => ActionsModule.__f_m_actions(self);

        [Restores("Core.Actors.Modules.ActionsModule", "SetAction")]
        public static void ActionsModule_SetAction(ActionsModule self, ActionsModule.ActionDefinition a_action) =>
            ActionsModule.__f_m_actions(self) = new[] { a_action };

        [Restores("Core.Actors.Modules.ActionsModule", "SetActions")]
        public static void ActionsModule_SetActions(ActionsModule self, List<ActionsModule.ActionDefinition> a_actions) {
            var actions = new ActionsModule.ActionDefinition[a_actions.Count];
            ActionsModule.__f_m_actions(self) = actions;
            for (int i = 0; i < a_actions.Count; i++) actions[i] = a_actions[i];
        }

        [Restores("Core.Actors.Modules.ActionsModule", "InitInternal")]
        public static void ActionsModule_InitInternal(ActionsModule self, Actor a_actor) {
            int id = Actor.__f_m_id(a_actor);
            var component = new ActionsModule.Component { Source = self, ActiveQueues = new Dictionary<UID, ActiveQueue>() };
            ActionsModule.Component.Components.Add(id, component, false, false);
            if (!ActorComponent.Components.TryGet(id, out var actorComponent))
                throw new Exception(string.Format("Whoops, {0} does not have an actor component!?", id));
            actorComponent.HasActions = true;
            ActorComponent.Components.Commit(actorComponent, true); // ActorComponent.Commit(true) forwards here
        }

        // ================= ActionTargetModule =================
        [Restores("Core.Actors.Modules.ActionTargetModule", ".ctor")]
        public static void ActionTargetModule_Ctor(ActionTargetModule self) => self.Name = "Action Target";

        [Restores("Core.Actors.Modules.ActionTargetModule", "get_Components")]
        public static ComponentCollection<ActionTargetModule.Component> ActionTargetModule_Components() => ActionTargetModule.Component.Components;

        [Restores("Core.Actors.Modules.ActionTargetModule", "InitInternal")]
        public static void ActionTargetModule_InitInternal(ActionTargetModule self, Actor a_actor) =>
            ActionTargetModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ActionTargetModule.Component { Source = self }, false, false);

        // ================= ActionMapModule =================
        [Restores("Core.Actors.Modules.ActionMapModule", ".ctor")]
        public static void ActionMapModule_Ctor(ActionMapModule self) => self.Name = "Action Map";

        [Restores("Core.Actors.Modules.ActionMapModule", ".cctor")]
        public static void ActionMapModule_Cctor() => ActionMapModule.TEMP = new Dictionary<int, PotentialAction.Collection>();

        [Restores("Core.Actors.Modules.ActionMapModule", "get_Components")]
        public static ComponentCollection<ActionMapModule.Component> ActionMapModule_Components() => ActionMapModule.Component.Components;

        [Restores("Core.Actors.Modules.ActionMapModule", "get_Id")]
        public static string ActionMapModule_Id(ActionMapModule self) => self.Name;

        // Non-player actors start with the module's map pushed; players 1..4 keep it pending until BeginGame.
        [Restores("Core.Actors.Modules.ActionMapModule", "InitInternal")]
        public static void ActionMapModule_InitInternal(ActionMapModule self, Actor a_actor) {
            int id = Actor.__f_m_id(a_actor);
            var component = new ActionMapModule.Component { Source = self };
            if (id < 1 || id > 4) component.PushMap(self.ActionMap, id, true);
            else component.SetPending(self.ActionMap, id);   // players: resumed by GameState_Run_In.BeginGame
            ActionMapModule.Component.Components.Add(id, component, false, false);
        }

        // ================= ActionMapProviderModule =================
        [Restores("Core.Actors.Modules.ActionMapProviderModule", ".ctor")]
        public static void ActionMapProviderModule_Ctor(ActionMapProviderModule self) => self.Name = "Action Map Provider";

        [Restores("Core.Actors.Modules.ActionMapProviderModule", "get_Components")]
        public static ComponentCollection<ActionMapProviderModule.Component> ActionMapProviderModule_Components() => ActionMapProviderModule.Component.Components;

        [Restores("Core.Actors.Modules.ActionMapProviderModule", "get_Id")]
        public static string ActionMapProviderModule_Id(ActionMapProviderModule self) => self.Name;

        [Restores("Core.Actors.Modules.ActionMapProviderModule", "InitInternal")]
        public static void ActionMapProviderModule_InitInternal(ActionMapProviderModule self, Actor a_actor) =>
            ActionMapProviderModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ActionMapProviderModule.Component { Source = self }, false, false);

        // ================= IconModule =================
        [Restores("Core.Actors.Modules.IconModule", ".ctor")]
        public static void IconModule_Ctor(IconModule self) => self.Name = "Icon";

        [Restores("Core.Actors.Modules.IconModule", "get_Components")]
        public static ComponentCollection<IconModule.Component> IconModule_Components() => IconModule.Component.Components;

        [Restores("Core.Actors.Modules.IconModule", "get_Id")]
        public static string IconModule_Id(IconModule self) => self.Name;

        [Restores("Core.Actors.Modules.IconModule", "InitInternal")]
        public static void IconModule_InitInternal(IconModule self, Actor a_actor) =>
            IconModule.Component.Components.Add(Actor.__f_m_id(a_actor), new IconModule.Component { Source = self }, false, false);

        // ================= UserIconModule =================
        [Restores("Core.UserIcons.UserIconModule", ".ctor")]
        public static void UserIconModule_Ctor(UserIconModule self) => self.Name = "User Icon";

        [Restores("Core.UserIcons.UserIconModule", "get_Components")]
        public static ComponentCollection<UserIconModule.Component> UserIconModule_Components() => UserIconModule.Component.Components;

        [Restores("Core.UserIcons.UserIconModule", "InitInternal")]
        public static void UserIconModule_InitInternal(UserIconModule self, Actor a_actor) =>
            UserIconModule.Component.Components.Add(Actor.__f_m_id(a_actor), new UserIconModule.Component { Source = self }, false, false);

        // ================= StatModule =================
        [Restores("Core.Actors.Modules.StatModule", ".ctor")]
        public static void StatModule_Ctor(StatModule self) => self.Name = "Stat";

        [Restores("Core.Actors.Modules.StatModule", "get_Components")]
        public static ComponentCollection<StatModule.Component> StatModule_Components() => StatModule.Component.Components;

        [Restores("Core.Actors.Modules.StatModule", "get_Id")]
        public static string StatModule_Id(StatModule self) => self.Name;

        [Restores("Core.Actors.Modules.StatModule", "InitInternal")]
        public static void StatModule_InitInternal(StatModule self, Actor a_actor) {
            var component = new StatModule.Component { Source = self };
            component.InitStats();
            StatModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // ================= ProgressModule =================
        [Restores("Core.Actors.Modules.ProgressModule", ".ctor")]
        public static void ProgressModule_Ctor(ProgressModule self) {
            self.Name = "Progress";
            self.Max = 10;
        }

        [Restores("Core.Actors.Modules.ProgressModule", "get_Components")]
        public static ComponentCollection<ProgressModule.Component> ProgressModule_Components() => ProgressModule.Component.Components;

        [Restores("Core.Actors.Modules.ProgressModule", "get_Id")]
        public static string ProgressModule_Id(ProgressModule self) => self.Name;

        [Restores("Core.Actors.Modules.ProgressModule", "InitInternal")]
        public static void ProgressModule_InitInternal(ProgressModule self, Actor a_actor) =>
            ProgressModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ProgressModule.Component { Source = self, Value = 0 }, false, false);

        // ================= ColourModule =================
        [Restores("Core.Actors.Modules.ColourModule", ".ctor")]
        public static void ColourModule_Ctor(ColourModule self) => self.Name = "Colour";

        [Restores("Core.Actors.Modules.ColourModule", "get_Components")]
        public static ComponentCollection<ColourModule.Component> ColourModule_Components() => ColourModule.Component.Components;

        [Restores("Core.Actors.Modules.ColourModule", "get_Id")]
        public static string ColourModule_Id(ColourModule self) => self.Name;

        [Restores("Core.Actors.Modules.ColourModule", "InitInternal")]
        public static void ColourModule_InitInternal(ColourModule self, Actor a_actor) =>
            ColourModule.Component.Components.Add(Actor.__f_m_id(a_actor), new ColourModule.Component { Source = self }, false, false);

        // ================= CustomisationModule =================
        [Restores("Core.Actors.Components.CustomisationModule", ".ctor")]
        public static void CustomisationModule_Ctor(CustomisationModule self) => self.Name = "Customisation";

        [Restores("Core.Actors.Components.CustomisationModule", "get_Components")]
        public static ComponentCollection<CustomisationComponent> CustomisationModule_Components() => CustomisationComponent.Components;

        [Restores("Core.Actors.Components.CustomisationModule", "get_Id")]
        public static string CustomisationModule_Id(CustomisationModule self) => self.Name;

        [Restores("Core.Actors.Components.CustomisationModule", "InitInternal")]
        public static void CustomisationModule_InitInternal(CustomisationModule self, Actor a_actor) =>
            CustomisationComponent.Components.Add(Actor.__f_m_id(a_actor), new CustomisationComponent { Source = self }, false, false);

        // ================= ClothingModule =================
        [Restores("Core.Actors.Modules.ClothingModule", "get_Components")]
        public static ComponentCollection<ClothingModule.Component> ClothingModule_Components() => ClothingModule.Component.Components;

        [Restores("Core.Actors.Modules.ClothingModule", "InitInternal")]
        public static void ClothingModule_InitInternal(ClothingModule self, Actor a_actor) {
            var clothing = new List<ClothingItemActorType>();
            foreach (var item in ClothingModule.__f_m_initial(self)) clothing.Add(item);
            var component = new ClothingModule.Component { Source = self, Clothing = clothing };
            ClothingModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // ================= component collection plumbing =================
        // ---- ActorStateModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActorStateModule/Component", ".cctor")]
        public static void ActorState_Component_Cctor() {
            var collection = new ComponentCollection<ActorStateModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ActorStateModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "get_SystemType")]
        public static Type ActorState_Component_SystemType(ref ActorStateModule.Component self) => typeof(ActorStateModule.Component);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "TryGet")]
        public static bool ActorState_Component_TryGet(ref ActorStateModule.Component self, int a_actorId) => ActorStateModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Remove")]
        public static void ActorState_Component_Remove(ref ActorStateModule.Component self, int a_actorId) => ActorStateModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Add")]
        public static void ActorState_Component_Add(ref ActorStateModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ActorStateModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Commit")]
        public static void ActorState_Component_Commit(ref ActorStateModule.Component self, bool a_triggerChangeEvent) =>
            ActorStateModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "TryGetInChildren")]
        public static bool ActorState_Component_TryGetInChildren(ref ActorStateModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ActorStateModule.Component.Components.TryGetInChildren(a_parentId, out ActorStateModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ActorState_Component_GetComponentsCopy(ref ActorStateModule.Component self) =>
            ComponentCollection<ActorStateModule.Component>.GetComponentsCopy(ActorStateModule.Component.Components);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "WriteComponents")]
        public static void ActorState_Component_WriteComponents(ref ActorStateModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ActorStateModule.Component>.WriteComponents(ActorStateModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "SetComponents")]
        public static void ActorState_Component_SetComponents(ref ActorStateModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ActorStateModule.Component>.SetComponents(ActorStateModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "ClearComponents")]
        public static void ActorState_Component_ClearComponents(ref ActorStateModule.Component self) => ActorStateModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Dispose")]
        public static void ActorState_Component_Dispose(ref ActorStateModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Serialize")]
        public static void ActorState_Component_Serialize(ref ActorStateModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        // Native struct has no override: the slot is IActorComponent's default body (return true).
        [Restores("Core.Actors.Modules.ActorStateModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool ActorState_Component_IsValidComponent(ref ActorStateModule.Component self) => true;

        // ---- StorageModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", ".cctor")]
        public static void Storage_Component_Cctor() {
            var collection = new ComponentCollection<StorageModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            StorageModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "get_SystemType")]
        public static Type Storage_Component_SystemType(ref StorageModule.Component self) => typeof(StorageModule.Component);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "TryGet")]
        public static bool Storage_Component_TryGet(ref StorageModule.Component self, int a_actorId) => StorageModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "Remove")]
        public static void Storage_Component_Remove(ref StorageModule.Component self, int a_actorId) => StorageModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "Add")]
        public static void Storage_Component_Add(ref StorageModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            StorageModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "Commit")]
        public static void Storage_Component_Commit(ref StorageModule.Component self, bool a_triggerChangeEvent) =>
            StorageModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "TryGetInChildren")]
        public static bool Storage_Component_TryGetInChildren(ref StorageModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = StorageModule.Component.Components.TryGetInChildren(a_parentId, out StorageModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Storage_Component_GetComponentsCopy(ref StorageModule.Component self) =>
            ComponentCollection<StorageModule.Component>.GetComponentsCopy(StorageModule.Component.Components);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "WriteComponents")]
        public static void Storage_Component_WriteComponents(ref StorageModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<StorageModule.Component>.WriteComponents(StorageModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "SetComponents")]
        public static void Storage_Component_SetComponents(ref StorageModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<StorageModule.Component>.SetComponents(StorageModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "ClearComponents")]
        public static void Storage_Component_ClearComponents(ref StorageModule.Component self) => StorageModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "Dispose")]
        public static void Storage_Component_Dispose(ref StorageModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "Serialize")]
        public static void Storage_Component_Serialize(ref StorageModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        // Native struct has no override: the slot is IActorComponent's default body (return true).
        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool Storage_Component_IsValidComponent(ref StorageModule.Component self) => true;

        // ---- BagModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Bags.BagModule/Component", ".cctor")]
        public static void Bag_Component_Cctor() {
            var collection = new ComponentCollection<BagModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            BagModule.Component.Components = collection;
        }
        [Restores("Core.Bags.BagModule/Component", "get_SystemType")]
        public static Type Bag_Component_SystemType(ref BagModule.Component self) => typeof(BagModule.Component);
        [Restores("Core.Bags.BagModule/Component", "TryGet")]
        public static bool Bag_Component_TryGet(ref BagModule.Component self, int a_actorId) => BagModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Bags.BagModule/Component", "Remove")]
        public static void Bag_Component_Remove(ref BagModule.Component self, int a_actorId) => BagModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Bags.BagModule/Component", "Add")]
        public static void Bag_Component_Add(ref BagModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            BagModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Bags.BagModule/Component", "Commit")]
        public static void Bag_Component_Commit(ref BagModule.Component self, bool a_triggerChangeEvent) =>
            BagModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Bags.BagModule/Component", "TryGetInChildren")]
        public static bool Bag_Component_TryGetInChildren(ref BagModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = BagModule.Component.Components.TryGetInChildren(a_parentId, out BagModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Bags.BagModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Bag_Component_GetComponentsCopy(ref BagModule.Component self) =>
            ComponentCollection<BagModule.Component>.GetComponentsCopy(BagModule.Component.Components);
        [Restores("Core.Bags.BagModule/Component", "WriteComponents")]
        public static void Bag_Component_WriteComponents(ref BagModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<BagModule.Component>.WriteComponents(BagModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Bags.BagModule/Component", "SetComponents")]
        public static void Bag_Component_SetComponents(ref BagModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<BagModule.Component>.SetComponents(BagModule.Component.Components, a_components);
        [Restores("Core.Bags.BagModule/Component", "ClearComponents")]
        public static void Bag_Component_ClearComponents(ref BagModule.Component self) => BagModule.Component.Components.ClearComponents();
        [Restores("Core.Bags.BagModule/Component", "Dispose")]
        public static void Bag_Component_Dispose(ref BagModule.Component self) => self.Commit(true);
        [Restores("Core.Bags.BagModule/Component", "Serialize")]
        public static void Bag_Component_Serialize(ref BagModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Bags.BagModule/Component", "IsValidComponent")]
        public static bool Bag_Component_IsValidComponent(ref BagModule.Component self) => self.Source != null;

        // ---- ItemModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ItemModule/Component", ".cctor")]
        public static void Item_Component_Cctor() {
            var collection = new ComponentCollection<ItemModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ItemModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ItemModule/Component", "get_SystemType")]
        public static Type Item_Component_SystemType(ref ItemModule.Component self) => typeof(ItemModule.Component);
        [Restores("Core.Actors.Modules.ItemModule/Component", "TryGet")]
        public static bool Item_Component_TryGet(ref ItemModule.Component self, int a_actorId) => ItemModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ItemModule/Component", "Remove")]
        public static void Item_Component_Remove(ref ItemModule.Component self, int a_actorId) => ItemModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ItemModule/Component", "Add")]
        public static void Item_Component_Add(ref ItemModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ItemModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ItemModule/Component", "Commit")]
        public static void Item_Component_Commit(ref ItemModule.Component self, bool a_triggerChangeEvent) =>
            ItemModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ItemModule/Component", "TryGetInChildren")]
        public static bool Item_Component_TryGetInChildren(ref ItemModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ItemModule.Component.Components.TryGetInChildren(a_parentId, out ItemModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ItemModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Item_Component_GetComponentsCopy(ref ItemModule.Component self) =>
            ComponentCollection<ItemModule.Component>.GetComponentsCopy(ItemModule.Component.Components);
        [Restores("Core.Actors.Modules.ItemModule/Component", "WriteComponents")]
        public static void Item_Component_WriteComponents(ref ItemModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ItemModule.Component>.WriteComponents(ItemModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ItemModule/Component", "SetComponents")]
        public static void Item_Component_SetComponents(ref ItemModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ItemModule.Component>.SetComponents(ItemModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ItemModule/Component", "ClearComponents")]
        public static void Item_Component_ClearComponents(ref ItemModule.Component self) => ItemModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ItemModule/Component", "Dispose")]
        public static void Item_Component_Dispose(ref ItemModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ItemModule/Component", "Serialize")]
        public static void Item_Component_Serialize(ref ItemModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ItemModule/Component", "IsValidComponent")]
        public static bool Item_Component_IsValidComponent(ref ItemModule.Component self) => self.Source != null;

        // ---- ItemSizeModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", ".cctor")]
        public static void ItemSize_Component_Cctor() {
            var collection = new ComponentCollection<ItemSizeModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ItemSizeModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "get_SystemType")]
        public static Type ItemSize_Component_SystemType(ref ItemSizeModule.Component self) => typeof(ItemSizeModule.Component);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "TryGet")]
        public static bool ItemSize_Component_TryGet(ref ItemSizeModule.Component self, int a_actorId) => ItemSizeModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "Remove")]
        public static void ItemSize_Component_Remove(ref ItemSizeModule.Component self, int a_actorId) => ItemSizeModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "Add")]
        public static void ItemSize_Component_Add(ref ItemSizeModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ItemSizeModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "Commit")]
        public static void ItemSize_Component_Commit(ref ItemSizeModule.Component self, bool a_triggerChangeEvent) =>
            ItemSizeModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "TryGetInChildren")]
        public static bool ItemSize_Component_TryGetInChildren(ref ItemSizeModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ItemSizeModule.Component.Components.TryGetInChildren(a_parentId, out ItemSizeModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ItemSize_Component_GetComponentsCopy(ref ItemSizeModule.Component self) =>
            ComponentCollection<ItemSizeModule.Component>.GetComponentsCopy(ItemSizeModule.Component.Components);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "WriteComponents")]
        public static void ItemSize_Component_WriteComponents(ref ItemSizeModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ItemSizeModule.Component>.WriteComponents(ItemSizeModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "SetComponents")]
        public static void ItemSize_Component_SetComponents(ref ItemSizeModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ItemSizeModule.Component>.SetComponents(ItemSizeModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "ClearComponents")]
        public static void ItemSize_Component_ClearComponents(ref ItemSizeModule.Component self) => ItemSizeModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "Dispose")]
        public static void ItemSize_Component_Dispose(ref ItemSizeModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "IsValidComponent")]
        public static bool ItemSize_Component_IsValidComponent(ref ItemSizeModule.Component self) => self.Source != null;

        // ---- MoveableModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.MoveableModule/Component", ".cctor")]
        public static void Moveable_Component_Cctor() {
            var collection = new ComponentCollection<MoveableModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            MoveableModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.MoveableModule/Component", "get_SystemType")]
        public static Type Moveable_Component_SystemType(ref MoveableModule.Component self) => typeof(MoveableModule.Component);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "TryGet")]
        public static bool Moveable_Component_TryGet(ref MoveableModule.Component self, int a_actorId) => MoveableModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "Remove")]
        public static void Moveable_Component_Remove(ref MoveableModule.Component self, int a_actorId) => MoveableModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "Add")]
        public static void Moveable_Component_Add(ref MoveableModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            MoveableModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "Commit")]
        public static void Moveable_Component_Commit(ref MoveableModule.Component self, bool a_triggerChangeEvent) =>
            MoveableModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "TryGetInChildren")]
        public static bool Moveable_Component_TryGetInChildren(ref MoveableModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = MoveableModule.Component.Components.TryGetInChildren(a_parentId, out MoveableModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.MoveableModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Moveable_Component_GetComponentsCopy(ref MoveableModule.Component self) =>
            ComponentCollection<MoveableModule.Component>.GetComponentsCopy(MoveableModule.Component.Components);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "WriteComponents")]
        public static void Moveable_Component_WriteComponents(ref MoveableModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<MoveableModule.Component>.WriteComponents(MoveableModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "SetComponents")]
        public static void Moveable_Component_SetComponents(ref MoveableModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<MoveableModule.Component>.SetComponents(MoveableModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "ClearComponents")]
        public static void Moveable_Component_ClearComponents(ref MoveableModule.Component self) => MoveableModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.MoveableModule/Component", "Dispose")]
        public static void Moveable_Component_Dispose(ref MoveableModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "Serialize")]
        public static void Moveable_Component_Serialize(ref MoveableModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.MoveableModule/Component", "IsValidComponent")]
        public static bool Moveable_Component_IsValidComponent(ref MoveableModule.Component self) => self.Source != null;

        // ---- AnimationModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.AnimationModule/Component", ".cctor")]
        public static void Animation_Component_Cctor() {
            var collection = new ComponentCollection<AnimationModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            AnimationModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.AnimationModule/Component", "get_SystemType")]
        public static Type Animation_Component_SystemType(ref AnimationModule.Component self) => typeof(AnimationModule.Component);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "TryGet")]
        public static bool Animation_Component_TryGet(ref AnimationModule.Component self, int a_actorId) => AnimationModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "Remove")]
        public static void Animation_Component_Remove(ref AnimationModule.Component self, int a_actorId) => AnimationModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "Add")]
        public static void Animation_Component_Add(ref AnimationModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            AnimationModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "Commit")]
        public static void Animation_Component_Commit(ref AnimationModule.Component self, bool a_triggerChangeEvent) =>
            AnimationModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "TryGetInChildren")]
        public static bool Animation_Component_TryGetInChildren(ref AnimationModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = AnimationModule.Component.Components.TryGetInChildren(a_parentId, out AnimationModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.AnimationModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Animation_Component_GetComponentsCopy(ref AnimationModule.Component self) =>
            ComponentCollection<AnimationModule.Component>.GetComponentsCopy(AnimationModule.Component.Components);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "WriteComponents")]
        public static void Animation_Component_WriteComponents(ref AnimationModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<AnimationModule.Component>.WriteComponents(AnimationModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "SetComponents")]
        public static void Animation_Component_SetComponents(ref AnimationModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<AnimationModule.Component>.SetComponents(AnimationModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "ClearComponents")]
        public static void Animation_Component_ClearComponents(ref AnimationModule.Component self) => AnimationModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.AnimationModule/Component", "Dispose")]
        public static void Animation_Component_Dispose(ref AnimationModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "Serialize")]
        public static void Animation_Component_Serialize(ref AnimationModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.AnimationModule/Component", "IsValidComponent")]
        public static bool Animation_Component_IsValidComponent(ref AnimationModule.Component self) => self.Source != null;

        // ---- OwnerModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.OwnerModule/Component", ".cctor")]
        public static void Owner_Component_Cctor() {
            var collection = new ComponentCollection<OwnerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            OwnerModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.OwnerModule/Component", "get_SystemType")]
        public static Type Owner_Component_SystemType(ref OwnerModule.Component self) => typeof(OwnerModule.Component);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "TryGet")]
        public static bool Owner_Component_TryGet(ref OwnerModule.Component self, int a_actorId) => OwnerModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "Remove")]
        public static void Owner_Component_Remove(ref OwnerModule.Component self, int a_actorId) => OwnerModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "Add")]
        public static void Owner_Component_Add(ref OwnerModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            OwnerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "Commit")]
        public static void Owner_Component_Commit(ref OwnerModule.Component self, bool a_triggerChangeEvent) =>
            OwnerModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "TryGetInChildren")]
        public static bool Owner_Component_TryGetInChildren(ref OwnerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = OwnerModule.Component.Components.TryGetInChildren(a_parentId, out OwnerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.OwnerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Owner_Component_GetComponentsCopy(ref OwnerModule.Component self) =>
            ComponentCollection<OwnerModule.Component>.GetComponentsCopy(OwnerModule.Component.Components);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "WriteComponents")]
        public static void Owner_Component_WriteComponents(ref OwnerModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<OwnerModule.Component>.WriteComponents(OwnerModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "SetComponents")]
        public static void Owner_Component_SetComponents(ref OwnerModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<OwnerModule.Component>.SetComponents(OwnerModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "ClearComponents")]
        public static void Owner_Component_ClearComponents(ref OwnerModule.Component self) => OwnerModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.OwnerModule/Component", "Dispose")]
        public static void Owner_Component_Dispose(ref OwnerModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "Serialize")]
        public static void Owner_Component_Serialize(ref OwnerModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.OwnerModule/Component", "IsValidComponent")]
        public static bool Owner_Component_IsValidComponent(ref OwnerModule.Component self) => self.Source != null;

        // ---- PermissionsModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.PermissionsModule/Component", ".cctor")]
        public static void Permissions_Component_Cctor() {
            var collection = new ComponentCollection<PermissionsModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            PermissionsModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "get_SystemType")]
        public static Type Permissions_Component_SystemType(ref PermissionsModule.Component self) => typeof(PermissionsModule.Component);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "TryGet")]
        public static bool Permissions_Component_TryGet(ref PermissionsModule.Component self, int a_actorId) => PermissionsModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "Remove")]
        public static void Permissions_Component_Remove(ref PermissionsModule.Component self, int a_actorId) => PermissionsModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "Add")]
        public static void Permissions_Component_Add(ref PermissionsModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            PermissionsModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "Commit")]
        public static void Permissions_Component_Commit(ref PermissionsModule.Component self, bool a_triggerChangeEvent) =>
            PermissionsModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "TryGetInChildren")]
        public static bool Permissions_Component_TryGetInChildren(ref PermissionsModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = PermissionsModule.Component.Components.TryGetInChildren(a_parentId, out PermissionsModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Permissions_Component_GetComponentsCopy(ref PermissionsModule.Component self) =>
            ComponentCollection<PermissionsModule.Component>.GetComponentsCopy(PermissionsModule.Component.Components);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "WriteComponents")]
        public static void Permissions_Component_WriteComponents(ref PermissionsModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<PermissionsModule.Component>.WriteComponents(PermissionsModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "SetComponents")]
        public static void Permissions_Component_SetComponents(ref PermissionsModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<PermissionsModule.Component>.SetComponents(PermissionsModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "ClearComponents")]
        public static void Permissions_Component_ClearComponents(ref PermissionsModule.Component self) => PermissionsModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "Dispose")]
        public static void Permissions_Component_Dispose(ref PermissionsModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "Serialize")]
        public static void Permissions_Component_Serialize(ref PermissionsModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.PermissionsModule/Component", "IsValidComponent")]
        public static bool Permissions_Component_IsValidComponent(ref PermissionsModule.Component self) => self.Source != null;

        // ---- ZoneModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ZoneModule/Component", ".cctor")]
        public static void Zone_Component_Cctor() {
            var collection = new ComponentCollection<ZoneModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ZoneModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ZoneModule/Component", "get_SystemType")]
        public static Type Zone_Component_SystemType(ref ZoneModule.Component self) => typeof(ZoneModule.Component);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "TryGet")]
        public static bool Zone_Component_TryGet(ref ZoneModule.Component self, int a_actorId) => ZoneModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "Remove")]
        public static void Zone_Component_Remove(ref ZoneModule.Component self, int a_actorId) => ZoneModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "Add")]
        public static void Zone_Component_Add(ref ZoneModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ZoneModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "Commit")]
        public static void Zone_Component_Commit(ref ZoneModule.Component self, bool a_triggerChangeEvent) =>
            ZoneModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "TryGetInChildren")]
        public static bool Zone_Component_TryGetInChildren(ref ZoneModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ZoneModule.Component.Components.TryGetInChildren(a_parentId, out ZoneModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ZoneModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Zone_Component_GetComponentsCopy(ref ZoneModule.Component self) =>
            ComponentCollection<ZoneModule.Component>.GetComponentsCopy(ZoneModule.Component.Components);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "WriteComponents")]
        public static void Zone_Component_WriteComponents(ref ZoneModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ZoneModule.Component>.WriteComponents(ZoneModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "SetComponents")]
        public static void Zone_Component_SetComponents(ref ZoneModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ZoneModule.Component>.SetComponents(ZoneModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "ClearComponents")]
        public static void Zone_Component_ClearComponents(ref ZoneModule.Component self) => ZoneModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ZoneModule/Component", "Dispose")]
        public static void Zone_Component_Dispose(ref ZoneModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ZoneModule/Component", "IsValidComponent")]
        public static bool Zone_Component_IsValidComponent(ref ZoneModule.Component self) => self.Source != null;

        // ---- ZoneAnchorModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", ".cctor")]
        public static void ZoneAnchor_Component_Cctor() {
            var collection = new ComponentCollection<ZoneAnchorModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ZoneAnchorModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "get_SystemType")]
        public static Type ZoneAnchor_Component_SystemType(ref ZoneAnchorModule.Component self) => typeof(ZoneAnchorModule.Component);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "TryGet")]
        public static bool ZoneAnchor_Component_TryGet(ref ZoneAnchorModule.Component self, int a_actorId) => ZoneAnchorModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "Remove")]
        public static void ZoneAnchor_Component_Remove(ref ZoneAnchorModule.Component self, int a_actorId) => ZoneAnchorModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "Add")]
        public static void ZoneAnchor_Component_Add(ref ZoneAnchorModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ZoneAnchorModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "Commit")]
        public static void ZoneAnchor_Component_Commit(ref ZoneAnchorModule.Component self, bool a_triggerChangeEvent) =>
            ZoneAnchorModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "TryGetInChildren")]
        public static bool ZoneAnchor_Component_TryGetInChildren(ref ZoneAnchorModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ZoneAnchorModule.Component.Components.TryGetInChildren(a_parentId, out ZoneAnchorModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ZoneAnchor_Component_GetComponentsCopy(ref ZoneAnchorModule.Component self) =>
            ComponentCollection<ZoneAnchorModule.Component>.GetComponentsCopy(ZoneAnchorModule.Component.Components);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "WriteComponents")]
        public static void ZoneAnchor_Component_WriteComponents(ref ZoneAnchorModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ZoneAnchorModule.Component>.WriteComponents(ZoneAnchorModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "SetComponents")]
        public static void ZoneAnchor_Component_SetComponents(ref ZoneAnchorModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ZoneAnchorModule.Component>.SetComponents(ZoneAnchorModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "ClearComponents")]
        public static void ZoneAnchor_Component_ClearComponents(ref ZoneAnchorModule.Component self) => ZoneAnchorModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "Dispose")]
        public static void ZoneAnchor_Component_Dispose(ref ZoneAnchorModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "Serialize")]
        public static void ZoneAnchor_Component_Serialize(ref ZoneAnchorModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ZoneAnchorModule/Component", "IsValidComponent")]
        public static bool ZoneAnchor_Component_IsValidComponent(ref ZoneAnchorModule.Component self) => self.Source != null;

        // ---- ZoneBlockerModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Zones.ZoneBlockerModule/Component", ".cctor")]
        public static void ZoneBlocker_Component_Cctor() {
            var collection = new ComponentCollection<ZoneBlockerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ZoneBlockerModule.Component.Components = collection;
        }
        [Restores("Core.Zones.ZoneBlockerModule/Component", "get_SystemType")]
        public static Type ZoneBlocker_Component_SystemType(ref ZoneBlockerModule.Component self) => typeof(ZoneBlockerModule.Component);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "TryGet")]
        public static bool ZoneBlocker_Component_TryGet(ref ZoneBlockerModule.Component self, int a_actorId) => ZoneBlockerModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "Remove")]
        public static void ZoneBlocker_Component_Remove(ref ZoneBlockerModule.Component self, int a_actorId) => ZoneBlockerModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "Add")]
        public static void ZoneBlocker_Component_Add(ref ZoneBlockerModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ZoneBlockerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "Commit")]
        public static void ZoneBlocker_Component_Commit(ref ZoneBlockerModule.Component self, bool a_triggerChangeEvent) =>
            ZoneBlockerModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "TryGetInChildren")]
        public static bool ZoneBlocker_Component_TryGetInChildren(ref ZoneBlockerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ZoneBlockerModule.Component.Components.TryGetInChildren(a_parentId, out ZoneBlockerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Zones.ZoneBlockerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ZoneBlocker_Component_GetComponentsCopy(ref ZoneBlockerModule.Component self) =>
            ComponentCollection<ZoneBlockerModule.Component>.GetComponentsCopy(ZoneBlockerModule.Component.Components);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "WriteComponents")]
        public static void ZoneBlocker_Component_WriteComponents(ref ZoneBlockerModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ZoneBlockerModule.Component>.WriteComponents(ZoneBlockerModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "SetComponents")]
        public static void ZoneBlocker_Component_SetComponents(ref ZoneBlockerModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ZoneBlockerModule.Component>.SetComponents(ZoneBlockerModule.Component.Components, a_components);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "ClearComponents")]
        public static void ZoneBlocker_Component_ClearComponents(ref ZoneBlockerModule.Component self) => ZoneBlockerModule.Component.Components.ClearComponents();
        [Restores("Core.Zones.ZoneBlockerModule/Component", "Dispose")]
        public static void ZoneBlocker_Component_Dispose(ref ZoneBlockerModule.Component self) => self.Commit(true);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "Serialize")]
        public static void ZoneBlocker_Component_Serialize(ref ZoneBlockerModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Zones.ZoneBlockerModule/Component", "IsValidComponent")]
        public static bool ZoneBlocker_Component_IsValidComponent(ref ZoneBlockerModule.Component self) => self.Source != null;

        // ---- Core.Actors.Modules.ManagerModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ManagerModule/Component", ".cctor")]
        public static void Manager_Component_Cctor() {
            var collection = new ComponentCollection<Core.Actors.Modules.ManagerModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            Core.Actors.Modules.ManagerModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ManagerModule/Component", "get_SystemType")]
        public static Type Manager_Component_SystemType(ref Core.Actors.Modules.ManagerModule.Component self) => typeof(Core.Actors.Modules.ManagerModule.Component);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "TryGet")]
        public static bool Manager_Component_TryGet(ref Core.Actors.Modules.ManagerModule.Component self, int a_actorId) => Core.Actors.Modules.ManagerModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "Remove")]
        public static void Manager_Component_Remove(ref Core.Actors.Modules.ManagerModule.Component self, int a_actorId) => Core.Actors.Modules.ManagerModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "Add")]
        public static void Manager_Component_Add(ref Core.Actors.Modules.ManagerModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            Core.Actors.Modules.ManagerModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "Commit")]
        public static void Manager_Component_Commit(ref Core.Actors.Modules.ManagerModule.Component self, bool a_triggerChangeEvent) =>
            Core.Actors.Modules.ManagerModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "TryGetInChildren")]
        public static bool Manager_Component_TryGetInChildren(ref Core.Actors.Modules.ManagerModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = Core.Actors.Modules.ManagerModule.Component.Components.TryGetInChildren(a_parentId, out Core.Actors.Modules.ManagerModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ManagerModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Manager_Component_GetComponentsCopy(ref Core.Actors.Modules.ManagerModule.Component self) =>
            ComponentCollection<Core.Actors.Modules.ManagerModule.Component>.GetComponentsCopy(Core.Actors.Modules.ManagerModule.Component.Components);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "WriteComponents")]
        public static void Manager_Component_WriteComponents(ref Core.Actors.Modules.ManagerModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<Core.Actors.Modules.ManagerModule.Component>.WriteComponents(Core.Actors.Modules.ManagerModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "SetComponents")]
        public static void Manager_Component_SetComponents(ref Core.Actors.Modules.ManagerModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<Core.Actors.Modules.ManagerModule.Component>.SetComponents(Core.Actors.Modules.ManagerModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "ClearComponents")]
        public static void Manager_Component_ClearComponents(ref Core.Actors.Modules.ManagerModule.Component self) => Core.Actors.Modules.ManagerModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ManagerModule/Component", "Dispose")]
        public static void Manager_Component_Dispose(ref Core.Actors.Modules.ManagerModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ManagerModule/Component", "Serialize")]
        public static void Manager_Component_Serialize(ref Core.Actors.Modules.ManagerModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        // Native struct has no override: the slot is IActorComponent's default body (return true).
        [Restores("Core.Actors.Modules.ManagerModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool Manager_Component_IsValidComponent(ref Core.Actors.Modules.ManagerModule.Component self) => true;

        // ---- ActionsModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActionsModule/Component", ".cctor")]
        public static void Actions_Component_Cctor() {
            var collection = new ComponentCollection<ActionsModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ActionsModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ActionsModule/Component", "get_SystemType")]
        public static Type Actions_Component_SystemType(ref ActionsModule.Component self) => typeof(ActionsModule.Component);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "TryGet")]
        public static bool Actions_Component_TryGet(ref ActionsModule.Component self, int a_actorId) => ActionsModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "Remove")]
        public static void Actions_Component_Remove(ref ActionsModule.Component self, int a_actorId) => ActionsModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "Add")]
        public static void Actions_Component_Add(ref ActionsModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ActionsModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "Commit")]
        public static void Actions_Component_Commit(ref ActionsModule.Component self, bool a_triggerChangeEvent) =>
            ActionsModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "TryGetInChildren")]
        public static bool Actions_Component_TryGetInChildren(ref ActionsModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ActionsModule.Component.Components.TryGetInChildren(a_parentId, out ActionsModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ActionsModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Actions_Component_GetComponentsCopy(ref ActionsModule.Component self) =>
            ComponentCollection<ActionsModule.Component>.GetComponentsCopy(ActionsModule.Component.Components);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "WriteComponents")]
        public static void Actions_Component_WriteComponents(ref ActionsModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ActionsModule.Component>.WriteComponents(ActionsModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "SetComponents")]
        public static void Actions_Component_SetComponents(ref ActionsModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ActionsModule.Component>.SetComponents(ActionsModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "ClearComponents")]
        public static void Actions_Component_ClearComponents(ref ActionsModule.Component self) => ActionsModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ActionsModule/Component", "Dispose")]
        public static void Actions_Component_Dispose(ref ActionsModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "Serialize")]
        public static void Actions_Component_Serialize(ref ActionsModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ActionsModule/Component", "IsValidComponent")]
        public static bool Actions_Component_IsValidComponent(ref ActionsModule.Component self) => self.Source != null;

        // ---- ActionTargetModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", ".cctor")]
        public static void ActionTarget_Component_Cctor() {
            var collection = new ComponentCollection<ActionTargetModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ActionTargetModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "get_SystemType")]
        public static Type ActionTarget_Component_SystemType(ref ActionTargetModule.Component self) => typeof(ActionTargetModule.Component);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "TryGet")]
        public static bool ActionTarget_Component_TryGet(ref ActionTargetModule.Component self, int a_actorId) => ActionTargetModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "Remove")]
        public static void ActionTarget_Component_Remove(ref ActionTargetModule.Component self, int a_actorId) => ActionTargetModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "Add")]
        public static void ActionTarget_Component_Add(ref ActionTargetModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ActionTargetModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "Commit")]
        public static void ActionTarget_Component_Commit(ref ActionTargetModule.Component self, bool a_triggerChangeEvent) =>
            ActionTargetModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "TryGetInChildren")]
        public static bool ActionTarget_Component_TryGetInChildren(ref ActionTargetModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ActionTargetModule.Component.Components.TryGetInChildren(a_parentId, out ActionTargetModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ActionTarget_Component_GetComponentsCopy(ref ActionTargetModule.Component self) =>
            ComponentCollection<ActionTargetModule.Component>.GetComponentsCopy(ActionTargetModule.Component.Components);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "WriteComponents")]
        public static void ActionTarget_Component_WriteComponents(ref ActionTargetModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ActionTargetModule.Component>.WriteComponents(ActionTargetModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "SetComponents")]
        public static void ActionTarget_Component_SetComponents(ref ActionTargetModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ActionTargetModule.Component>.SetComponents(ActionTargetModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "ClearComponents")]
        public static void ActionTarget_Component_ClearComponents(ref ActionTargetModule.Component self) => ActionTargetModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "Dispose")]
        public static void ActionTarget_Component_Dispose(ref ActionTargetModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "Serialize")]
        public static void ActionTarget_Component_Serialize(ref ActionTargetModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "IsValidComponent")]
        public static bool ActionTarget_Component_IsValidComponent(ref ActionTargetModule.Component self) => self.Source != null;

        // ---- ActionMapModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActionMapModule/Component", ".cctor")]
        public static void ActionMap_Component_Cctor() {
            var collection = new ComponentCollection<ActionMapModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ActionMapModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "get_SystemType")]
        public static Type ActionMap_Component_SystemType(ref ActionMapModule.Component self) => typeof(ActionMapModule.Component);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "TryGet")]
        public static bool ActionMap_Component_TryGet(ref ActionMapModule.Component self, int a_actorId) => ActionMapModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "Remove")]
        public static void ActionMap_Component_Remove(ref ActionMapModule.Component self, int a_actorId) => ActionMapModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "Add")]
        public static void ActionMap_Component_Add(ref ActionMapModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ActionMapModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "Commit")]
        public static void ActionMap_Component_Commit(ref ActionMapModule.Component self, bool a_triggerChangeEvent) =>
            ActionMapModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "TryGetInChildren")]
        public static bool ActionMap_Component_TryGetInChildren(ref ActionMapModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ActionMapModule.Component.Components.TryGetInChildren(a_parentId, out ActionMapModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ActionMap_Component_GetComponentsCopy(ref ActionMapModule.Component self) =>
            ComponentCollection<ActionMapModule.Component>.GetComponentsCopy(ActionMapModule.Component.Components);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "WriteComponents")]
        public static void ActionMap_Component_WriteComponents(ref ActionMapModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ActionMapModule.Component>.WriteComponents(ActionMapModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "SetComponents")]
        public static void ActionMap_Component_SetComponents(ref ActionMapModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ActionMapModule.Component>.SetComponents(ActionMapModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "ClearComponents")]
        public static void ActionMap_Component_ClearComponents(ref ActionMapModule.Component self) => ActionMapModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "Dispose")]
        public static void ActionMap_Component_Dispose(ref ActionMapModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "Serialize")]
        public static void ActionMap_Component_Serialize(ref ActionMapModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "IsValidComponent")]
        public static bool ActionMap_Component_IsValidComponent(ref ActionMapModule.Component self) => self.Source != null;

        // ---- ActionMapProviderModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", ".cctor")]
        public static void ActionMapProvider_Component_Cctor() {
            var collection = new ComponentCollection<ActionMapProviderModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ActionMapProviderModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "get_SystemType")]
        public static Type ActionMapProvider_Component_SystemType(ref ActionMapProviderModule.Component self) => typeof(ActionMapProviderModule.Component);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "TryGet")]
        public static bool ActionMapProvider_Component_TryGet(ref ActionMapProviderModule.Component self, int a_actorId) => ActionMapProviderModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "Remove")]
        public static void ActionMapProvider_Component_Remove(ref ActionMapProviderModule.Component self, int a_actorId) => ActionMapProviderModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "Add")]
        public static void ActionMapProvider_Component_Add(ref ActionMapProviderModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ActionMapProviderModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "Commit")]
        public static void ActionMapProvider_Component_Commit(ref ActionMapProviderModule.Component self, bool a_triggerChangeEvent) =>
            ActionMapProviderModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "TryGetInChildren")]
        public static bool ActionMapProvider_Component_TryGetInChildren(ref ActionMapProviderModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ActionMapProviderModule.Component.Components.TryGetInChildren(a_parentId, out ActionMapProviderModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> ActionMapProvider_Component_GetComponentsCopy(ref ActionMapProviderModule.Component self) =>
            ComponentCollection<ActionMapProviderModule.Component>.GetComponentsCopy(ActionMapProviderModule.Component.Components);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "WriteComponents")]
        public static void ActionMapProvider_Component_WriteComponents(ref ActionMapProviderModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ActionMapProviderModule.Component>.WriteComponents(ActionMapProviderModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "SetComponents")]
        public static void ActionMapProvider_Component_SetComponents(ref ActionMapProviderModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ActionMapProviderModule.Component>.SetComponents(ActionMapProviderModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "ClearComponents")]
        public static void ActionMapProvider_Component_ClearComponents(ref ActionMapProviderModule.Component self) => ActionMapProviderModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "Dispose")]
        public static void ActionMapProvider_Component_Dispose(ref ActionMapProviderModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "Serialize")]
        public static void ActionMapProvider_Component_Serialize(ref ActionMapProviderModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "IsValidComponent")]
        public static bool ActionMapProvider_Component_IsValidComponent(ref ActionMapProviderModule.Component self) => self.Source != null;

        // ---- IconModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.IconModule/Component", ".cctor")]
        public static void Icon_Component_Cctor() {
            var collection = new ComponentCollection<IconModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            IconModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.IconModule/Component", "get_SystemType")]
        public static Type Icon_Component_SystemType(ref IconModule.Component self) => typeof(IconModule.Component);
        [Restores("Core.Actors.Modules.IconModule/Component", "TryGet")]
        public static bool Icon_Component_TryGet(ref IconModule.Component self, int a_actorId) => IconModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.IconModule/Component", "Remove")]
        public static void Icon_Component_Remove(ref IconModule.Component self, int a_actorId) => IconModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.IconModule/Component", "Add")]
        public static void Icon_Component_Add(ref IconModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            IconModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.IconModule/Component", "Commit")]
        public static void Icon_Component_Commit(ref IconModule.Component self, bool a_triggerChangeEvent) =>
            IconModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.IconModule/Component", "TryGetInChildren")]
        public static bool Icon_Component_TryGetInChildren(ref IconModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = IconModule.Component.Components.TryGetInChildren(a_parentId, out IconModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.IconModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Icon_Component_GetComponentsCopy(ref IconModule.Component self) =>
            ComponentCollection<IconModule.Component>.GetComponentsCopy(IconModule.Component.Components);
        [Restores("Core.Actors.Modules.IconModule/Component", "WriteComponents")]
        public static void Icon_Component_WriteComponents(ref IconModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<IconModule.Component>.WriteComponents(IconModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.IconModule/Component", "SetComponents")]
        public static void Icon_Component_SetComponents(ref IconModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<IconModule.Component>.SetComponents(IconModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.IconModule/Component", "ClearComponents")]
        public static void Icon_Component_ClearComponents(ref IconModule.Component self) => IconModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.IconModule/Component", "Dispose")]
        public static void Icon_Component_Dispose(ref IconModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.IconModule/Component", "IsValidComponent")]
        public static bool Icon_Component_IsValidComponent(ref IconModule.Component self) => self.Source != null;

        // ---- UserIconModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.UserIcons.UserIconModule/Component", ".cctor")]
        public static void UserIcon_Component_Cctor() {
            var collection = new ComponentCollection<UserIconModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            UserIconModule.Component.Components = collection;
        }
        [Restores("Core.UserIcons.UserIconModule/Component", "get_SystemType")]
        public static Type UserIcon_Component_SystemType(ref UserIconModule.Component self) => typeof(UserIconModule.Component);
        [Restores("Core.UserIcons.UserIconModule/Component", "TryGet")]
        public static bool UserIcon_Component_TryGet(ref UserIconModule.Component self, int a_actorId) => UserIconModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.UserIcons.UserIconModule/Component", "Remove")]
        public static void UserIcon_Component_Remove(ref UserIconModule.Component self, int a_actorId) => UserIconModule.Component.Components.Remove(a_actorId);
        [Restores("Core.UserIcons.UserIconModule/Component", "Add")]
        public static void UserIcon_Component_Add(ref UserIconModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            UserIconModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.UserIcons.UserIconModule/Component", "Commit")]
        public static void UserIcon_Component_Commit(ref UserIconModule.Component self, bool a_triggerChangeEvent) =>
            UserIconModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.UserIcons.UserIconModule/Component", "TryGetInChildren")]
        public static bool UserIcon_Component_TryGetInChildren(ref UserIconModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = UserIconModule.Component.Components.TryGetInChildren(a_parentId, out UserIconModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.UserIcons.UserIconModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> UserIcon_Component_GetComponentsCopy(ref UserIconModule.Component self) =>
            ComponentCollection<UserIconModule.Component>.GetComponentsCopy(UserIconModule.Component.Components);
        [Restores("Core.UserIcons.UserIconModule/Component", "WriteComponents")]
        public static void UserIcon_Component_WriteComponents(ref UserIconModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<UserIconModule.Component>.WriteComponents(UserIconModule.Component.Components, a_serializer, a_version);
        [Restores("Core.UserIcons.UserIconModule/Component", "SetComponents")]
        public static void UserIcon_Component_SetComponents(ref UserIconModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<UserIconModule.Component>.SetComponents(UserIconModule.Component.Components, a_components);
        [Restores("Core.UserIcons.UserIconModule/Component", "ClearComponents")]
        public static void UserIcon_Component_ClearComponents(ref UserIconModule.Component self) => UserIconModule.Component.Components.ClearComponents();
        [Restores("Core.UserIcons.UserIconModule/Component", "Dispose")]
        public static void UserIcon_Component_Dispose(ref UserIconModule.Component self) => self.Commit(true);
        [Restores("Core.UserIcons.UserIconModule/Component", "Serialize")]
        public static void UserIcon_Component_Serialize(ref UserIconModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        // Native struct has no override: the slot is IActorComponent's default body (return true).
        [Restores("Core.UserIcons.UserIconModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool UserIcon_Component_IsValidComponent(ref UserIconModule.Component self) => true;

        // ---- StatModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.StatModule/Component", ".cctor")]
        public static void Stat_Component_Cctor() {
            var collection = new ComponentCollection<StatModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            StatModule.Component.Components = collection;
            StatModule.Component.__f_s_getStatValue() = new ProfilerMarker("StatModule.GetStatValue");
            StatModule.Component.__f_s_getRawStatValue() = new ProfilerMarker("StatModule.GetRawStatValue");
            StatModule.Component.__f_p_SubtractActiveProviders() = new ProfilerMarker("StatModule.SubtractActiveProviders");
            StatModule.Component.__f_s_toRemove() = new List<int>();
            StatModule.Component.__f_p_SetRawStatValue() = new ProfilerMarker("StatModule.SetRawStatValue");
            StatModule.Component.__f_p_GetTick() = new ProfilerMarker("StatGetTick");
        }
        [Restores("Core.Actors.Modules.StatModule/Component", "get_SystemType")]
        public static Type Stat_Component_SystemType(ref StatModule.Component self) => typeof(StatModule.Component);
        [Restores("Core.Actors.Modules.StatModule/Component", "TryGet")]
        public static bool Stat_Component_TryGet(ref StatModule.Component self, int a_actorId) => StatModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.StatModule/Component", "Remove")]
        public static void Stat_Component_Remove(ref StatModule.Component self, int a_actorId) => StatModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.StatModule/Component", "Add")]
        public static void Stat_Component_Add(ref StatModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            StatModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.StatModule/Component", "Commit")]
        public static void Stat_Component_Commit(ref StatModule.Component self, bool a_triggerChangeEvent) =>
            StatModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.StatModule/Component", "TryGetInChildren")]
        public static bool Stat_Component_TryGetInChildren(ref StatModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = StatModule.Component.Components.TryGetInChildren(a_parentId, out StatModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.StatModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Stat_Component_GetComponentsCopy(ref StatModule.Component self) =>
            ComponentCollection<StatModule.Component>.GetComponentsCopy(StatModule.Component.Components);
        [Restores("Core.Actors.Modules.StatModule/Component", "WriteComponents")]
        public static void Stat_Component_WriteComponents(ref StatModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<StatModule.Component>.WriteComponents(StatModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.StatModule/Component", "SetComponents")]
        public static void Stat_Component_SetComponents(ref StatModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<StatModule.Component>.SetComponents(StatModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.StatModule/Component", "ClearComponents")]
        public static void Stat_Component_ClearComponents(ref StatModule.Component self) => StatModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.StatModule/Component", "Dispose")]
        public static void Stat_Component_Dispose(ref StatModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.StatModule/Component", "Serialize")]
        public static void Stat_Component_Serialize(ref StatModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Modules.StatModule/Component", "IsValidComponent")]
        public static bool Stat_Component_IsValidComponent(ref StatModule.Component self) => self.Source != null;

        // ---- ProgressModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ProgressModule/Component", ".cctor")]
        public static void Progress_Component_Cctor() {
            var collection = new ComponentCollection<ProgressModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ProgressModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ProgressModule/Component", "get_SystemType")]
        public static Type Progress_Component_SystemType(ref ProgressModule.Component self) => typeof(ProgressModule.Component);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "TryGet")]
        public static bool Progress_Component_TryGet(ref ProgressModule.Component self, int a_actorId) => ProgressModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "Remove")]
        public static void Progress_Component_Remove(ref ProgressModule.Component self, int a_actorId) => ProgressModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "Add")]
        public static void Progress_Component_Add(ref ProgressModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ProgressModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "Commit")]
        public static void Progress_Component_Commit(ref ProgressModule.Component self, bool a_triggerChangeEvent) =>
            ProgressModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "TryGetInChildren")]
        public static bool Progress_Component_TryGetInChildren(ref ProgressModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ProgressModule.Component.Components.TryGetInChildren(a_parentId, out ProgressModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ProgressModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Progress_Component_GetComponentsCopy(ref ProgressModule.Component self) =>
            ComponentCollection<ProgressModule.Component>.GetComponentsCopy(ProgressModule.Component.Components);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "WriteComponents")]
        public static void Progress_Component_WriteComponents(ref ProgressModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ProgressModule.Component>.WriteComponents(ProgressModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "SetComponents")]
        public static void Progress_Component_SetComponents(ref ProgressModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ProgressModule.Component>.SetComponents(ProgressModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "ClearComponents")]
        public static void Progress_Component_ClearComponents(ref ProgressModule.Component self) => ProgressModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ProgressModule/Component", "Dispose")]
        public static void Progress_Component_Dispose(ref ProgressModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ProgressModule/Component", "Serialize")]
        public static void Progress_Component_Serialize(ref ProgressModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        // Native struct has no override: the slot is IActorComponent's default body (return true).
        [Restores("Core.Actors.Modules.ProgressModule/Component", "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool Progress_Component_IsValidComponent(ref ProgressModule.Component self) => true;

        // ---- ColourModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ColourModule/Component", ".cctor")]
        public static void Colour_Component_Cctor() {
            var collection = new ComponentCollection<ColourModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ColourModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ColourModule/Component", "get_SystemType")]
        public static Type Colour_Component_SystemType(ref ColourModule.Component self) => typeof(ColourModule.Component);
        [Restores("Core.Actors.Modules.ColourModule/Component", "TryGet")]
        public static bool Colour_Component_TryGet(ref ColourModule.Component self, int a_actorId) => ColourModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ColourModule/Component", "Remove")]
        public static void Colour_Component_Remove(ref ColourModule.Component self, int a_actorId) => ColourModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ColourModule/Component", "Add")]
        public static void Colour_Component_Add(ref ColourModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ColourModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ColourModule/Component", "Commit")]
        public static void Colour_Component_Commit(ref ColourModule.Component self, bool a_triggerChangeEvent) =>
            ColourModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ColourModule/Component", "TryGetInChildren")]
        public static bool Colour_Component_TryGetInChildren(ref ColourModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ColourModule.Component.Components.TryGetInChildren(a_parentId, out ColourModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ColourModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Colour_Component_GetComponentsCopy(ref ColourModule.Component self) =>
            ComponentCollection<ColourModule.Component>.GetComponentsCopy(ColourModule.Component.Components);
        [Restores("Core.Actors.Modules.ColourModule/Component", "WriteComponents")]
        public static void Colour_Component_WriteComponents(ref ColourModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ColourModule.Component>.WriteComponents(ColourModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ColourModule/Component", "SetComponents")]
        public static void Colour_Component_SetComponents(ref ColourModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ColourModule.Component>.SetComponents(ColourModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ColourModule/Component", "ClearComponents")]
        public static void Colour_Component_ClearComponents(ref ColourModule.Component self) => ColourModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ColourModule/Component", "Dispose")]
        public static void Colour_Component_Dispose(ref ColourModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ColourModule/Component", "IsValidComponent")]
        public static bool Colour_Component_IsValidComponent(ref ColourModule.Component self) => self.Source != null;

        // ---- ClothingModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.ClothingModule/Component", ".cctor")]
        public static void Clothing_Component_Cctor() {
            var collection = new ComponentCollection<ClothingModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            ClothingModule.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.ClothingModule/Component", "get_SystemType")]
        public static Type Clothing_Component_SystemType(ref ClothingModule.Component self) => typeof(ClothingModule.Component);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "TryGet")]
        public static bool Clothing_Component_TryGet(ref ClothingModule.Component self, int a_actorId) => ClothingModule.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "Remove")]
        public static void Clothing_Component_Remove(ref ClothingModule.Component self, int a_actorId) => ClothingModule.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "Add")]
        public static void Clothing_Component_Add(ref ClothingModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            ClothingModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "Commit")]
        public static void Clothing_Component_Commit(ref ClothingModule.Component self, bool a_triggerChangeEvent) =>
            ClothingModule.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "TryGetInChildren")]
        public static bool Clothing_Component_TryGetInChildren(ref ClothingModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ClothingModule.Component.Components.TryGetInChildren(a_parentId, out ClothingModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.ClothingModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Clothing_Component_GetComponentsCopy(ref ClothingModule.Component self) =>
            ComponentCollection<ClothingModule.Component>.GetComponentsCopy(ClothingModule.Component.Components);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "WriteComponents")]
        public static void Clothing_Component_WriteComponents(ref ClothingModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<ClothingModule.Component>.WriteComponents(ClothingModule.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "SetComponents")]
        public static void Clothing_Component_SetComponents(ref ClothingModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<ClothingModule.Component>.SetComponents(ClothingModule.Component.Components, a_components);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "ClearComponents")]
        public static void Clothing_Component_ClearComponents(ref ClothingModule.Component self) => ClothingModule.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.ClothingModule/Component", "Dispose")]
        public static void Clothing_Component_Dispose(ref ClothingModule.Component self) => self.Commit(true);
        [Restores("Core.Actors.Modules.ClothingModule/Component", "IsValidComponent")]
        public static bool Clothing_Component_IsValidComponent(ref ClothingModule.Component self) => self.Source != null;

        // ---- CustomisationComponent collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Components.CustomisationComponent", ".cctor")]
        public static void Customisation_Component_Cctor() {
            var collection = new ComponentCollection<CustomisationComponent>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            CustomisationComponent.Components = collection;
        }
        [Restores("Core.Actors.Components.CustomisationComponent", "get_SystemType")]
        public static Type Customisation_Component_SystemType(ref CustomisationComponent self) => typeof(CustomisationComponent);
        [Restores("Core.Actors.Components.CustomisationComponent", "TryGet")]
        public static bool Customisation_Component_TryGet(ref CustomisationComponent self, int a_actorId) => CustomisationComponent.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Components.CustomisationComponent", "Remove")]
        public static void Customisation_Component_Remove(ref CustomisationComponent self, int a_actorId) => CustomisationComponent.Components.Remove(a_actorId);
        [Restores("Core.Actors.Components.CustomisationComponent", "Add")]
        public static void Customisation_Component_Add(ref CustomisationComponent self, int a_actorId, bool a_replaceIfExists) =>
            CustomisationComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Components.CustomisationComponent", "Commit")]
        public static void Customisation_Component_Commit(ref CustomisationComponent self, bool a_triggerChangeEvent) =>
            CustomisationComponent.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Components.CustomisationComponent", "TryGetInChildren")]
        public static bool Customisation_Component_TryGetInChildren(ref CustomisationComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = CustomisationComponent.Components.TryGetInChildren(a_parentId, out CustomisationComponent child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Components.CustomisationComponent", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Customisation_Component_GetComponentsCopy(ref CustomisationComponent self) =>
            ComponentCollection<CustomisationComponent>.GetComponentsCopy(CustomisationComponent.Components);
        [Restores("Core.Actors.Components.CustomisationComponent", "WriteComponents")]
        public static void Customisation_Component_WriteComponents(ref CustomisationComponent self, Serializer a_serializer, int a_version) =>
            ComponentCollection<CustomisationComponent>.WriteComponents(CustomisationComponent.Components, a_serializer, a_version);
        [Restores("Core.Actors.Components.CustomisationComponent", "SetComponents")]
        public static void Customisation_Component_SetComponents(ref CustomisationComponent self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<CustomisationComponent>.SetComponents(CustomisationComponent.Components, a_components);
        [Restores("Core.Actors.Components.CustomisationComponent", "ClearComponents")]
        public static void Customisation_Component_ClearComponents(ref CustomisationComponent self) => CustomisationComponent.Components.ClearComponents();
        [Restores("Core.Actors.Components.CustomisationComponent", "Dispose")]
        public static void Customisation_Component_Dispose(ref CustomisationComponent self) => self.Commit(true);
        [Restores("Core.Actors.Components.CustomisationComponent", "Serialize")]
        public static void Customisation_Component_Serialize(ref CustomisationComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores("Core.Actors.Components.CustomisationComponent", "IsValidComponent")]
        public static bool Customisation_Component_IsValidComponent(ref CustomisationComponent self) => true;

        // ---- InventoryModuleBase<T>.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", ".cctor")]
        public static void Inventory_Component_Cctor<T>() where T : ScriptableObjectWithGUID, IInventoryItem {
            var collection = new ComponentCollection<InventoryModuleBase<T>.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            InventoryModuleBase<T>.Component.Components = collection;
        }
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "get_SystemType")]
        public static Type Inventory_Component_SystemType<T>(ref InventoryModuleBase<T>.Component self) where T : ScriptableObjectWithGUID, IInventoryItem => typeof(InventoryModuleBase<T>.Component);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "TryGet")]
        public static bool Inventory_Component_TryGet<T>(ref InventoryModuleBase<T>.Component self, int a_actorId) where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.Component.Components.TryGet(a_actorId, out self);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "Remove")]
        public static void Inventory_Component_Remove<T>(ref InventoryModuleBase<T>.Component self, int a_actorId) where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.Component.Components.Remove(a_actorId);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "Add")]
        public static void Inventory_Component_Add<T>(ref InventoryModuleBase<T>.Component self, int a_actorId, bool a_replaceIfExists) where T : ScriptableObjectWithGUID, IInventoryItem =>
            InventoryModuleBase<T>.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "Commit")]
        public static void Inventory_Component_Commit<T>(ref InventoryModuleBase<T>.Component self, bool a_triggerChangeEvent) where T : ScriptableObjectWithGUID, IInventoryItem =>
            InventoryModuleBase<T>.Component.Components.Commit(self, a_triggerChangeEvent);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "TryGetInChildren")]
        public static bool Inventory_Component_TryGetInChildren<T>(ref InventoryModuleBase<T>.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) where T : ScriptableObjectWithGUID, IInventoryItem {
            bool found = InventoryModuleBase<T>.Component.Components.TryGetInChildren(a_parentId, out InventoryModuleBase<T>.Component child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Inventory_Component_GetComponentsCopy<T>(ref InventoryModuleBase<T>.Component self) where T : ScriptableObjectWithGUID, IInventoryItem =>
            ComponentCollection<InventoryModuleBase<T>.Component>.GetComponentsCopy(InventoryModuleBase<T>.Component.Components);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "WriteComponents")]
        public static void Inventory_Component_WriteComponents<T>(ref InventoryModuleBase<T>.Component self, Serializer a_serializer, int a_version) where T : ScriptableObjectWithGUID, IInventoryItem =>
            ComponentCollection<InventoryModuleBase<T>.Component>.WriteComponents(InventoryModuleBase<T>.Component.Components, a_serializer, a_version);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "SetComponents")]
        public static void Inventory_Component_SetComponents<T>(ref InventoryModuleBase<T>.Component self, Dictionary<int, IActorComponent> a_components) where T : ScriptableObjectWithGUID, IInventoryItem =>
            ComponentCollection<InventoryModuleBase<T>.Component>.SetComponents(InventoryModuleBase<T>.Component.Components, a_components);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "ClearComponents")]
        public static void Inventory_Component_ClearComponents<T>(ref InventoryModuleBase<T>.Component self) where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.Component.Components.ClearComponents();
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "Dispose")]
        public static void Inventory_Component_Dispose<T>(ref InventoryModuleBase<T>.Component self) where T : ScriptableObjectWithGUID, IInventoryItem => self.Commit(true);
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "Serialize")]
        public static void Inventory_Component_Serialize<T>(ref InventoryModuleBase<T>.Component self, Serializer a_serializer) where T : ScriptableObjectWithGUID, IInventoryItem => a_serializer.SerializeStruct(ref self);
    }
}
