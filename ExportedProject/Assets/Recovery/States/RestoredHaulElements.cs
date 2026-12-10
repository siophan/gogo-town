using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Locate;
using Core.GameLogic.Queries;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;
using HE_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using HE_PosC = Core.Actors.Modules.PositionModule.Component;
using HE_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using HE_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using HE_StorageGroup = Core.GameLogic.Variables.Types.ActorComponentGroup<Core.Actors.Modules.Interaction.StorageModule.Component>;

namespace GGT.Recovery.States {
    // Hauling logic elements, part 1: moving a resource between two storages and the "locate" family that picks the
    // actor / storage / free item a later element works on.
    //
    //   LogicElement_TransferResources      one item from storage A/B to the other (direction fixed or found by content)
    //   Locate.LogicElement_Locate          base: locate-flag variable + IsValidLocation
    //   LogicElement_LocateActor            LogicQuery result -> blackboard actor
    //   LogicElement_LocateRandomActor      up to 100 random actors until one passes the locate flags
    //   LogicElement_LocateItemStorage      a storage the agent may deposit the (given or carried) item into
    //   LogicElement_LocateFreeResource     an item actor of a type (or from a query) the agent may collect
    //
    // The element methods are generic over the logic owner. The native bodies read are the LogicComponent
    // instantiations (Owner +44, Agent +48, Parent +52, Blackboard +32) or, for LogicElement_ConsumeItem, the fully
    // shared ones; every call they make through the method's rgctx (VariableRef<T>.GetValue, the owner's interface
    // getters, generic calls on the element itself) was resolved from the rgctx tables of global-metadata.dat.
    // approx (whole file): compiler-generated iterator types (<get_ExposedVariables>d__N,
    // <get_m_exposedVariablesInternal>d__N) are replaced by C# iterators in the getter helpers.
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (StorageModule.Components, PositionModule.Components, HoldModule.Components, ...) the component's own static
    // `Components` field is used: the getters return that same object.
    public static class RestoredHaulElements {
        const string TR = "Core.GameLogic.Logic.Elements.LogicElement_TransferResources";
        const string LOC = "Core.GameLogic.Logic.Elements.Locate.LogicElement_Locate";
        const string LACT = "Core.GameLogic.Logic.Elements.Locate.LogicElement_LocateActor";
        const string LRND = "Core.GameLogic.Logic.Elements.Locate.LogicElement_LocateRandomActor";
        const string LSTO = "Core.GameLogic.Logic.Elements.Locate.LogicElement_LocateItemStorage";
        const string LFREE = "Core.GameLogic.Logic.Elements.Locate.LogicElement_LocateFreeResource";

        // ================================================================ LogicElement_TransferResources

        [Restores(TR, ".cctor")]
        public static void Transfer_Cctor() {
            LogicElement_TransferResources.__f_s_AtoBResources() = new List<ItemActorType>();
            LogicElement_TransferResources.__f_s_BtoAResources() = new List<ItemActorType>();
        }

        [Restores(TR, ".ctor")]
        public static void Transfer_Ctor(LogicElement_TransferResources self) {
            LogicElement_TransferResources.__f_m_resource(self) = new VariableActorType.Ref();
            LogicElement_TransferResources.__f_m_storageA(self) = new VariableStorageComponent.Ref();
            LogicElement_TransferResources.__f_m_storageB(self) = new VariableStorageComponent.Ref();
        }

        [Restores(TR, "TrySetup")]
        public static bool Transfer_TrySetup<T>(LogicElement_TransferResources self, T a_owner) where T : ILogicOwner => true;

        [Restores(TR, "CanTerminateInternal")]
        public static bool Transfer_CanTerminateInternal<T>(LogicElement_TransferResources self, T a_owner, HE_ExecState a_state)
            where T : ILogicOwner => true;

        // Both storages must be set (Actor != 0) and some item must be transferable in an allowed direction.
        [Restores(TR, "CanExecute")]
        public static bool Transfer_CanExecute<T>(LogicElement_TransferResources self, T a_owner) where T : ILogicOwner {
            HE_StorageGroup storageA = LogicElement_TransferResources.__f_m_storageA(self).GetValue(a_owner);
            if (storageA == null || storageA.Actor == 0) return false;
            HE_StorageGroup storageB = LogicElement_TransferResources.__f_m_storageB(self).GetValue(a_owner);
            if (storageB == null || storageB.Actor == 0) return false;
            ItemActorType resource = LogicElement_TransferResources.__f_m_resource(self).GetValue(a_owner) as ItemActorType;
            return self.GetResourceAndDirection(a_owner.Agent, resource, storageA, storageB, out _, out _, out _);
        }

        // One tick, always finished. Moves one item `from` -> `to`; a garbage bin on either side records the item in
        // its TransferState first. With m_dropIfTargetStorageIsFull and a full / refusing target the item is dropped
        // at the target instead (a_success stays false on that path, as in native).
        [Restores(TR, "Execute")]
        public static bool Transfer_Execute<T>(LogicElement_TransferResources self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            HE_StorageGroup storageA = LogicElement_TransferResources.__f_m_storageA(self).GetValue(a_owner);
            HE_StorageGroup storageB = LogicElement_TransferResources.__f_m_storageB(self).GetValue(a_owner);
            ItemActorType resource = LogicElement_TransferResources.__f_m_resource(self).GetValue(a_owner) as ItemActorType;
            bool found = self.GetResourceAndDirection(a_owner.Agent, resource, storageA, storageB, out ItemActorType itemType,
                out HE_StorageGroup from, out HE_StorageGroup to);
            a_success = false;
            if (!found) return true;
            int agent = a_owner.Agent;
            // CanTransfer(agent, itemType, from, to), inlined in native
            if (!from.Component.CanAgentWithdraw(agent)) return true;
            if (from.Component.StoredItems.GetQuantity(itemType) <= 0) return true;
            if (!to.Component.CanAgentDeposit(agent)) return true;
            if (!self.CanAdd(to, itemType)) return true;

            if (GarbageBinModule.Component.Components.TryGet(from.Actor, out GarbageBinModule.Component binC)) {
                binC.TransferItemId = from.Component.GetItem(itemType);
                binC.TransferState = GarbageBinModule.TransferState.FROM;
                GarbageBinModule.Component.Components.Commit(binC, true);
            } else if (GarbageBinModule.Component.Components.TryGet(to.Actor, out binC)) {
                binC.TransferItemId = from.Component.GetItem(itemType);
                binC.TransferState = GarbageBinModule.TransferState.TO;
                GarbageBinModule.Component.Components.Commit(binC, true);
            }

            if (self.m_dropIfTargetStorageIsFull && (to.Component.IsFull || !to.Component.CanAdd(itemType, out _, true))) {
                int dropped = HE_StorageC.DropItem(from.Component.ActorId, itemType, true);
                FluxOp_ItemLaunch.From(dropped, from.Component.ActorId, to.Actor, true);
                if (!HE_PosC.Components.TryGet(to.Actor, out HE_PosC targetPosC)) return true;
                HE_PosC.ShufflePosition(dropped, HE_PosC.__f_m_levelPosition(ref targetPosC), 0.25f, 0.5f, true);
                RotationModule.Component.RandomiseRotation(dropped);
                return true;
            }

            // native loop `for (i = 0; i < 1; i++)`
            for (int i = 0; i < 1; i++) {
                int item = from.Component.GetItem(itemType);
                if (item > 0) {
                    int toActor = to.Actor;
                    if (!MakerModule.Component.Components.HasInParent(toActor)) FluxOp_ItemLaunch.From(item, from.Actor, toActor, true);
                    else HE_StorageC.LaunchTransferFlux(item, toActor);
                }
                Actor taken = from.Component.Take(itemType);
                if (taken == null) {
                    a_success = false;
                    return true;
                }
                HE_StorageC.Add(to.Actor, Actor.__f_m_id(taken));
                from.Commit();
                GameEvent_ActorAction.Trigger("TRANSFER_ITEM", from.Actor, item, to.Actor, 0);
            }
            a_success = true;
            return true;
        }

        // With an explicit resource: direction from ValidateDirection, then the same checks as CanTransfer.
        // Without: every stored item type the other side accepts is collected (s_AtoBResources / s_BtoAResources) and
        // the first transferable one decides. Native passes s_AtoBResources to CanTransfer for BOTH directions
        // (s_BtoAResources is filled but never read); kept as is.
        [Restores(TR, "GetResourceAndDirection")]
        public static bool Transfer_GetResourceAndDirection(LogicElement_TransferResources self, int a_agentId, ItemActorType a_transferringResource,
            HE_StorageGroup a_storageA, HE_StorageGroup a_storageB, out ItemActorType a_itemType, out HE_StorageGroup a_from,
            out HE_StorageGroup a_to) {
            a_itemType = null;
            a_from = null;
            a_to = null;
            if (a_transferringResource != null) {
                a_itemType = a_transferringResource;
                if (!self.ValidateDirection(a_transferringResource, a_storageA, a_storageB, out HE_StorageGroup from, out HE_StorageGroup to))
                    return false;
                if (from.Component.IsEmpty) return false;
                a_from = from;
                a_to = to;
                // CanTransfer(a_agentId, a_itemType, from, to), inlined in native
                if (!from.Component.CanAgentWithdraw(a_agentId)) return false;
                if (from.Component.StoredItems.GetQuantity(a_itemType) <= 0) return false;
                if (!to.Component.CanAgentDeposit(a_agentId)) return false;
                return self.CanAdd(to, a_itemType);
            }
            LogicElement_TransferResources.__f_s_AtoBResources().Clear();
            LogicElement_TransferResources.__f_s_BtoAResources().Clear();
            // DetermineResources(ref s_AtoBResources, ref s_BtoAResources, a_storageA, a_storageB), inlined in native
            self.DetermineResources(ref LogicElement_TransferResources.__f_s_AtoBResources(), a_storageA, a_storageB);
            self.DetermineResources(ref LogicElement_TransferResources.__f_s_BtoAResources(), a_storageB, a_storageA);
            switch (LogicElement_TransferResources.__f_m_transferDirection(self)) {
                case LogicElement_TransferResources.ETransferDirection.BiDirectional:
                    a_from = a_storageA;
                    a_to = a_storageB;
                    if (self.CanTransfer(a_agentId, LogicElement_TransferResources.__f_s_AtoBResources(), a_from, a_to, out a_itemType)) return true;
                    a_from = a_storageB;
                    a_to = a_storageA;
                    return self.CanTransfer(a_agentId, LogicElement_TransferResources.__f_s_AtoBResources(), a_from, a_to, out a_itemType);
                case LogicElement_TransferResources.ETransferDirection.FromAToB:
                    a_from = a_storageA;
                    a_to = a_storageB;
                    return self.CanTransfer(a_agentId, LogicElement_TransferResources.__f_s_AtoBResources(), a_from, a_to, out a_itemType);
                case LogicElement_TransferResources.ETransferDirection.FromBToA:
                    a_from = a_storageB;
                    a_to = a_storageA;
                    return self.CanTransfer(a_agentId, LogicElement_TransferResources.__f_s_AtoBResources(), a_from, a_to, out a_itemType);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(TR, "DetermineResources")]
        public static void Transfer_DetermineResourcesBoth(LogicElement_TransferResources self, ref List<ItemActorType> a_AtoB,
            ref List<ItemActorType> a_BtoA, HE_StorageGroup a_storageA, HE_StorageGroup a_storageB) {
            self.DetermineResources(ref a_AtoB, a_storageA, a_storageB);
            self.DetermineResources(ref a_BtoA, a_storageB, a_storageA);
        }

        // Unique item types stored in a_from that a_to accepts.
        [Restores(TR, "DetermineResources")]
        public static void Transfer_DetermineResources(LogicElement_TransferResources self, ref List<ItemActorType> a_list,
            HE_StorageGroup a_from, HE_StorageGroup a_to) {
            foreach (int itemId in a_from.Component.StoredItems.Values) {
                if (!Actor.Is(itemId, out ItemActorType type)) continue;
                if (!self.CanAdd(a_to, type)) continue;
                if (a_list.Contains(type)) continue;
                a_list.Add(type);
            }
        }

        [Restores(TR, "CanTransfer")]
        public static bool Transfer_CanTransferAny(LogicElement_TransferResources self, int a_agentId, List<ItemActorType> a_resources,
            HE_StorageGroup a_fromStorage, HE_StorageGroup a_toStorage, out ItemActorType a_firstValidItem) {
            foreach (ItemActorType resource in a_resources) {
                if (!self.CanTransfer(a_agentId, resource, a_fromStorage, a_toStorage)) continue;
                a_firstValidItem = resource;
                return true;
            }
            a_firstValidItem = null;
            return false;
        }

        [Restores(TR, "CanTransfer")]
        public static bool Transfer_CanTransfer(LogicElement_TransferResources self, int a_agentId, ItemActorType a_transferringResource,
            HE_StorageGroup a_fromStorage, HE_StorageGroup a_toStorage) {
            if (!a_fromStorage.Component.CanAgentWithdraw(a_agentId)) return false;
            if (a_fromStorage.Component.StoredItems.GetQuantity(a_transferringResource) <= 0) return false;
            if (!a_toStorage.Component.CanAgentDeposit(a_agentId)) return false;
            return self.CanAdd(a_toStorage, a_transferringResource);
        }

        // With m_dropIfTargetStorageIsFull a full target (Full / NoSpace) still counts: the item gets dropped there.
        [Restores(TR, "CanAdd")]
        public static bool Transfer_CanAdd(LogicElement_TransferResources self, HE_StorageGroup a_storage, ItemActorType a_type) {
            if (a_type == null) return false;
            if (a_storage.Component.CanAdd(a_type, out HE_StorageC.EAddStatus status, true)) return true;
            if (!self.m_dropIfTargetStorageIsFull) return false;
            if (status == HE_StorageC.EAddStatus.Full) return true;
            return status == HE_StorageC.EAddStatus.NoSpace;
        }

        // FromAToB needs B to accept the item, FromBToA needs A to. BiDirectional as in native: A accepting the item
        // selects A -> B, otherwise B accepting it selects B -> A.
        [Restores(TR, "ValidateDirection")]
        public static bool Transfer_ValidateDirection(LogicElement_TransferResources self, ItemActorType a_type, HE_StorageGroup a_storageA,
            HE_StorageGroup a_storageB, out HE_StorageGroup a_from, out HE_StorageGroup a_to) {
            switch (LogicElement_TransferResources.__f_m_transferDirection(self)) {
                case LogicElement_TransferResources.ETransferDirection.BiDirectional:
                    if (self.CanAdd(a_storageA, a_type)) {
                        a_from = a_storageA;
                        a_to = a_storageB;
                        return true;
                    }
                    if (self.CanAdd(a_storageB, a_type)) {
                        a_from = a_storageB;
                        a_to = a_storageA;
                        return true;
                    }
                    break;
                case LogicElement_TransferResources.ETransferDirection.FromAToB:
                    if (self.CanAdd(a_storageB, a_type)) {
                        a_from = a_storageA;
                        a_to = a_storageB;
                        return true;
                    }
                    break;
                case LogicElement_TransferResources.ETransferDirection.FromBToA:
                    if (self.CanAdd(a_storageA, a_type)) {
                        a_from = a_storageB;
                        a_to = a_storageA;
                        return true;
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            a_from = null;
            a_to = null;
            return false;
        }

        // ================================================================ Locate.LogicElement_Locate (base)

        [Restores(LOC, ".ctor")]
        public static void Locate_Ctor(LogicElement_Locate self) {
            LogicElement_Locate.__f_m_locateRef(self) = new VariableLocateFlags.Ref();
        }

        // <get_ExposedVariables>d__2: the locate-flag reference, then the subclass' own variables.
        [Restores(LOC, "get_ExposedVariables")]
        public static IEnumerable<VariableRef> Locate_get_ExposedVariables(LogicElement_Locate self) {
            yield return LogicElement_Locate.__f_m_locateRef(self);
            if (self.m_exposedVariablesInternal != null) {
                foreach (VariableRef variable in self.m_exposedVariablesInternal) yield return variable;
            }
        }

        [Restores(LOC, "CanTerminateInternal")]
        public static bool Locate_CanTerminateInternal<T>(LogicElement_Locate self, T a_owner, HE_ExecState a_state) where T : ILogicOwner => true;

        [Restores(LOC, "IsValidLocation")]
        public static bool Locate_IsValidLocation<T>(LogicElement_Locate self, T a_owner, int a_agentId, int a_targetActor) where T : ILogicOwner =>
            ActorLocations.IsValidLocation(LogicElement_Locate.__f_m_locateRef(self).GetValue(a_owner), a_agentId, a_targetActor);

        // ================================================================ LogicElement_LocateActor

        [Restores(LACT, ".ctor")]
        public static void LocateActor_Ctor(LogicElement_LocateActor self) {
            LogicElement_LocateActor.__f_m_ignoreParticipants(self) = true;
            LogicElement_LocateActor.__f_m_query(self) = new VariableLogicQuerySO.Ref();
            LogicElement_LocateActor.__f_m_out_targetActor(self) = new VariableActor.Ref();
        }

        // <get_m_exposedVariablesInternal>d__4
        [Restores(LACT, "get_m_exposedVariablesInternal")]
        public static IEnumerable<VariableRef> LocateActor_get_m_exposedVariablesInternal(LogicElement_LocateActor self) {
            yield return LogicElement_LocateActor.__f_m_query(self);
        }

        // Runs the query with the locate flags; fails when it returns -1, else writes the actor id to the blackboard.
        [Restores(LACT, "TrySetup")]
        public static bool LocateActor_TrySetup<T>(LogicElement_LocateActor self, T a_owner) where T : ILogicOwner {
            LogicQuery query = LogicElement_LocateActor.__f_m_query(self).GetValue(a_owner).Query;
            ActorLocations.LocateFlagOption flags = LogicElement_Locate.__f_m_locateRef(self).GetValue(a_owner);
            int target = query.Execute(a_owner, flags, LogicElement_LocateActor.__f_m_ignoreParticipants(self));
            if (target == -1) return false;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(target, out Actor actor);
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateActor.__f_m_out_targetActor(self)), Actor.__f_m_id(actor));
            return true;
        }

        [Restores(LACT, "CanExecute")]
        public static bool LocateActor_CanExecute<T>(LogicElement_LocateActor self, T a_owner) where T : ILogicOwner => true;

        [Restores(LACT, "Execute")]
        public static bool LocateActor_Execute<T>(LogicElement_LocateActor self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_LocateRandomActor

        [Restores(LRND, ".ctor")]
        public static void LocateRandom_Ctor(LogicElement_LocateRandomActor self) {
            LogicElement_LocateRandomActor.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(LRND, "CanExecute")]
        public static bool LocateRandom_CanExecute<T>(LogicElement_LocateRandomActor self, T a_owner) where T : ILogicOwner => true;

        // Up to 100 random picks over a copy of all actors: not a zoned prop, not the owner, has a position and passes
        // the locate flags (checked with the OWNER id as the agent). Always finishes; a_success = found one.
        [Restores(LRND, "Execute")]
        public static bool LocateRandom_Execute<T>(LogicElement_LocateRandomActor self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            int ownerId = a_owner.Owner;
            Actor found = null;
            int tries = 0;
            List<Actor> actors = SingletonManager<ActorManager>.Instance.m_actors.Values.ToList();
            do {
                tries++;
                Rando.transitory.TryGetRandomElement(actors, out Actor actor);
                if (Actor.__f_m_actorType(actor) is ZonedPropActorType) continue;
                if (Actor.__f_m_id(actor) == ownerId) continue;
                if (!HE_PosC.Components.TryGet(Actor.__f_m_id(actor), out _)) continue;
                if (self.IsValidLocation(a_owner, ownerId, Actor.__f_m_id(actor))) found = actor;
            } while (found == null && tries < 100);
            if (found == null) {
                a_success = false;
                return true;
            }
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateRandomActor.__f_m_actorOut(self)), Actor.__f_m_id(found));
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_LocateItemStorage

        [Restores(LSTO, ".ctor")]
        public static void LocateStorage_Ctor(LogicElement_LocateItemStorage self) {
            LogicElement_LocateItemStorage.__f_m_itemType(self) = new VariableItemActorType.Ref();
            LogicElement_LocateItemStorage.__f_m_storageOut(self) = new VariableStorageComponent.Ref();
            LogicElement_LocateItemStorage.__f_m_storageActorOut(self) = new VariableActor.Ref();
        }

        // <get_m_exposedVariablesInternal>d__4
        [Restores(LSTO, "get_m_exposedVariablesInternal")]
        public static IEnumerable<VariableRef> LocateStorage_get_m_exposedVariablesInternal(LogicElement_LocateItemStorage self) {
            yield return LogicElement_LocateItemStorage.__f_m_itemType(self);
        }

        // Item type given: a storage for it. Otherwise the first carried item type that has a storage (written back
        // to m_itemType). Outputs the storage actor id and a refreshed component group.
        [Restores(LSTO, "TrySetup")]
        public static bool LocateStorage_TrySetup<T>(LogicElement_LocateItemStorage self, T a_owner) where T : ILogicOwner {
            int target = 0;
            ItemActorType itemType = LogicElement_LocateItemStorage.__f_m_itemType(self).GetValue(a_owner);
            if (itemType != null) {
                if (!self.TryLocateInput(a_owner.Agent, itemType, out target)) return false;
            } else {
                ItemActorType carried = self.TryLocateItem(a_owner, out target);
                if (carried == null) return false;
                a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateItemStorage.__f_m_itemType(self)), carried);
            }
            HE_StorageGroup group = new HE_StorageGroup();
            group.Actor = target;
            group.Refresh();
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateItemStorage.__f_m_storageActorOut(self)), target);
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateItemStorage.__f_m_storageOut(self)), group);
            return true;
        }

        // First item in the agent's own storage whose type has a deposit target.
        [Restores(LSTO, "TryLocateItem")]
        public static ItemActorType LocateStorage_TryLocateItem<T>(LogicElement_LocateItemStorage self, T a_owner, out int a_target)
            where T : ILogicOwner {
            a_target = -1;
            if (!HE_StorageC.Components.TryGet(a_owner.Agent, out HE_StorageC storageC)) return null;
            int agent = a_owner.Agent;
            foreach (int itemId in storageC.StoredItems.Values) {
                ItemActorType itemType = ActorComponent.Components.Get(itemId).Type as ItemActorType;
                if (self.TryLocateInput(agent, itemType, out a_target)) return itemType;
            }
            return null;
        }

        [Restores(LSTO, "CanExecute")]
        public static bool LocateStorage_CanExecute<T>(LogicElement_LocateItemStorage self, T a_owner) where T : ILogicOwner => true;

        [Restores(LSTO, "Execute")]
        public static bool LocateStorage_Execute<T>(LogicElement_LocateItemStorage self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            a_success = true;
            return true;
        }

        // First storage (in collection order) the agent may deposit into and that can take the item right now.
        [Restores(LSTO, "TryLocateInput")]
        public static bool LocateStorage_TryLocateInput(LogicElement_LocateItemStorage self, int a_agentId, ItemActorType a_itemType, out int a_target) {
            using (ThreadSafeListPool<int>.Get(out List<int> storages)) {
                HE_StorageC.Components.GetActors(storages);
                foreach (int storageId in storages) {
                    HE_StorageC storageC = HE_StorageC.Components.Get(storageId);
                    if (!storageC.CanAgentDeposit(a_agentId)) continue;
                    if (!storageC.CanAdd(a_itemType, out _, true)) continue;
                    a_target = storageId;
                    return true;
                }
                a_target = -1;
                return false;
            }
        }

        // ================================================================ LogicElement_LocateFreeResource

        [Restores(LFREE, ".ctor")]
        public static void LocateFree_Ctor(LogicElement_LocateFreeResource self) {
            LogicElement_LocateFreeResource.__f_m_itemType(self) = new VariableItemActorType.Ref();
            LogicElement_LocateFreeResource.__f_m_itemTypeQuery(self) = new VariableLogicQuerySO.Ref();
            LogicElement_LocateFreeResource.__f_m_out_targetActor(self) = new VariableActor.Ref();
        }

        // <get_m_exposedVariablesInternal>d__4
        [Restores(LFREE, "get_m_exposedVariablesInternal")]
        public static IEnumerable<VariableRef> LocateFree_get_m_exposedVariablesInternal(LogicElement_LocateFreeResource self) {
            yield return LogicElement_LocateFreeResource.__f_m_itemType(self);
            yield return LogicElement_LocateFreeResource.__f_m_itemTypeQuery(self);
        }

        // Item type given: the first actor of that type in a valid location that the agent may collect (no fallback to
        // the query). No item type: the query picks the actor, and its type is written back to m_itemType.
        [Restores(LFREE, "TrySetup")]
        public static bool LocateFree_TrySetup<T>(LogicElement_LocateFreeResource self, T a_owner) where T : ILogicOwner {
            ItemActorType itemType = LogicElement_LocateFreeResource.__f_m_itemType(self).GetValue(a_owner);
            if (itemType != null) {
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                    SingletonManager<ActorManager>.Instance.GetActorsOfType(itemType, ref actors, false);
                    if (actors.Count == 0) return false;
                    foreach (int actorId in actors) {
                        if (!self.IsValidLocation(a_owner, a_owner.Agent, actorId)) continue;
                        if (!self.CanCollect(a_owner, actorId)) continue;
                        a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateFreeResource.__f_m_out_targetActor(self)), actorId);
                        return true;
                    }
                }
                return false;
            }
            if (LogicElement_LocateFreeResource.__f_m_itemTypeQuery(self) == null) return false;
            LogicQuery query = LogicElement_LocateFreeResource.__f_m_itemTypeQuery(self).GetValue(a_owner).Query;
            ActorLocations.LocateFlagOption flags = LogicElement_Locate.__f_m_locateRef(self).GetValue(a_owner);
            int target = query.Execute(a_owner, flags, true);
            if (target == -1) return false;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(target, out Actor actor);
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateFreeResource.__f_m_itemType(self)),
                (ItemActorType)Actor.__f_m_actorType(actor));
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_LocateFreeResource.__f_m_out_targetActor(self)), Actor.__f_m_id(actor));
            return true;
        }

        // Loose items (no parent) are free; a stored item needs a parent storage the agent may withdraw from.
        [Restores(LFREE, "CanCollect")]
        public static bool LocateFree_CanCollect<T>(LogicElement_LocateFreeResource self, T a_owner, int a_actorId) where T : ILogicOwner {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor);
            if (Actor.__f_m_parentId(actor) <= 0) return true;
            if (!HE_StorageC.Components.TryGet(Actor.__f_m_parentId(actor), out HE_StorageC storageC)) return false;
            return storageC.CanAgentWithdraw(a_owner.Agent);
        }

        [Restores(LFREE, "CanExecute")]
        public static bool LocateFree_CanExecute<T>(LogicElement_LocateFreeResource self, T a_owner) where T : ILogicOwner => true;

        [Restores(LFREE, "Execute")]
        public static bool LocateFree_Execute<T>(LogicElement_LocateFreeResource self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            a_success = true;
            return true;
        }
    }

    // Hauling logic elements, part 2: single-item handling on the logic owner / agent.
    //
    //   LogicElement_TakeItemFromStorage   one item of a type out of the owner's (child) storage, to the agent's feet
    //   LogicElement_PickUpFromGround      the owner IS the loose item: into the agent's storage
    //   LogicElement_DropTopItem           drops the owner's top stored item on a free walkable neighbour cell
    //   LogicElement_HoldItem              agent holds the target (blackboard actor, else the owner's top stored item)
    public static class RestoredHaulItemElements {
        const string TAKE = "Core.GameLogic.Logic.Elements.LogicElement_TakeItemFromStorage";
        const string PICK = "Core.GameLogic.Logic.Elements.LogicElement_PickUpFromGround";
        const string DROP = "Core.GameLogic.Logic.Elements.LogicElement_DropTopItem";
        const string HOLD = "Core.GameLogic.Logic.Elements.LogicElement_HoldItem";

        // ================================================================ LogicElement_TakeItemFromStorage

        [Restores(TAKE, ".ctor")]
        public static void Take_Ctor(LogicElement_TakeItemFromStorage self) {
            LogicElement_TakeItemFromStorage.__f_m_resource(self) = new VariableActorType.Ref();
            LogicElement_TakeItemFromStorage.__f_m_itemActorOut(self) = new VariableActor.Ref();
        }

        [Restores(TAKE, "CanExecute")]
        public static bool Take_CanExecute<T>(LogicElement_TakeItemFromStorage self, T a_owner) where T : ILogicOwner {
            ItemActorType type = LogicElement_TakeItemFromStorage.__f_m_resource(self).GetValue(a_owner) as ItemActorType;
            if (type == null) return false;
            if (!HE_StorageC.Components.TryGetInChildren(a_owner.Owner, out HE_StorageC storageC, out _)) return false;
            return storageC.StoredItems.GetQuantity(type) > 0;
        }

        // Always finishes. The taken item is launched from the storage actor to the agent, placed at the agent's
        // position and written to m_itemActorOut.
        [Restores(TAKE, "Execute")]
        public static bool Take_Execute<T>(LogicElement_TakeItemFromStorage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = false;
            ItemActorType type = LogicElement_TakeItemFromStorage.__f_m_resource(self).GetValue(a_owner) as ItemActorType;
            if (type == null) return true;
            if (!HE_StorageC.Components.TryGetInChildren(a_owner.Owner, out HE_StorageC storageC, out int storageActor)) return true;
            Actor taken = storageC.Take(type);
            if (taken == null) {
                a_success = false;
                return true;
            }
            FluxOp_ItemLaunch.From(Actor.__f_m_id(taken), storageActor, a_owner.Agent, true);
            HE_PosC agentPosC = HE_PosC.Components.Get(a_owner.Agent);
            HE_PosC.SetPosition(Actor.__f_m_id(taken), HE_PosC.__f_m_levelPosition(ref agentPosC), true, false, true);
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_TakeItemFromStorage.__f_m_itemActorOut(self)), Actor.__f_m_id(taken));
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_PickUpFromGround
        // (ExposedVariables is an auto-property; .ctor only chains to the base.)

        [Restores(PICK, ".ctor")]
        public static void PickUp_Ctor(LogicElement_PickUpFromGround self) { }

        // Owner = a parentless item actor; the agent (or one of its children) has a storage that can take it.
        [Restores(PICK, "CanExecute")]
        public static bool PickUp_CanExecute<T>(LogicElement_PickUpFromGround self, T a_owner) where T : ILogicOwner {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor item)) return false;
            if (!(Actor.__f_m_actorType(item) is ItemActorType)) return false;
            if (Actor.__f_m_parentId(item) > 0) return false;
            if (!HE_StorageC.Components.TryGetInChildren(a_owner.Agent, out HE_StorageC storageC, out _)) return false;
            HE_StorageC.EAddStatus status = HE_StorageC.EAddStatus.NoItem;
            if (!(Actor.__f_m_actorType(item) is ItemActorType type)) return false;
            return storageC.CanAdd(type, out status, true);
        }

        [Restores(PICK, "CanTerminateInternal")]
        public static bool PickUp_CanTerminateInternal<T>(LogicElement_PickUpFromGround self, T a_owner, HE_ExecState a_state)
            where T : ILogicOwner => true;

        [Restores(PICK, "Execute")]
        public static bool PickUp_Execute<T>(LogicElement_PickUpFromGround self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int item = a_owner.Owner;
            FluxOp_ItemLaunch.From(item, true);
            HE_StorageC.Add(a_owner.Agent, item);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_DropTopItem
        // (.ctor only chains to the base.)

        [Restores(DROP, ".ctor")]
        public static void Drop_Ctor(LogicElement_DropTopItem self) { }

        [Restores(DROP, "CanExecute")]
        public static bool Drop_CanExecute<T>(LogicElement_DropTopItem self, T a_owner) where T : ILogicOwner {
            if (!HE_StorageC.Components.TryGet(a_owner.Owner, out HE_StorageC storageC)) return false;
            return storageC.StoredItems.Count != 0; // !IsEmpty, inlined in native
        }

        [Restores(DROP, "Execute")]
        public static bool Drop_Execute<T>(LogicElement_DropTopItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            if (HE_StorageC.Components.TryGet(a_owner.Owner, out HE_StorageC storageC) && storageC.StoredItems.Count != 0) {
                if (!self.TryDropRandomly(a_owner.Owner, storageC.TopActorType)) HE_StorageC.DropTopItem(a_owner.Owner);
            }
            a_success = true;
            return true;
        }

        // The cells around the owner in random order; the first Land / Road cell that is walkable and free of props
        // gets the item, at a shuffled spot (0.15 .. 0.45) around the cell centre.
        [Restores(DROP, "TryDropRandomly")]
        public static bool Drop_TryDropRandomly(LogicElement_DropTopItem self, int a_owner, ItemActorType a_item) {
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> cells)) {
                HE_PosC ownerPosC = HE_PosC.Components.Get(a_owner);
                HE_LevelPosition ownerPos = HE_PosC.__f_m_levelPosition(ref ownerPosC);
                Core.Level.LevelData.Level level = HE_LevelPosition.__f_m_level(ref ownerPos);
                Core.Grids.GridManager.Grid grid = Core.Grids.GridManager.Instance.m_indexToGrid[level.LevelIndex];
                grid.GetSurroundingCells(ownerPos.WorldPosition, ref cells);
                cells.Shuffle(); // BaseExtensions.Shuffle<Vector2Int>(cells, 0), inlined in native
                foreach (Vector2Int coordinate in cells) {
                    if (!grid.TryGetCellAtCoord(coordinate, out Core.Grids.GridCell cell)) continue;
                    Core.Level.TerrainType terrain = cell.Terrain;
                    if (terrain.m_category != Core.Level.TerrainType.ECategory.Land && terrain.m_category != Core.Level.TerrainType.ECategory.Road)
                        continue;
                    if ((terrain.m_allowedPathingAgents & Core.Grids.Pathing.PathFilter.WALKABLE) == 0) continue;
                    if (!cell.IsFreeFromProps()) continue;
                    Vector2Int cellCoordinates = cell.Coordinates;
                    // LevelPosition(Vector3, Level), inlined in native
                    HE_LevelPosition cellPos = new HE_LevelPosition(new Vector3(cellCoordinates.x + 0.5f, 0f, cellCoordinates.y + 0.5f), level);
                    HE_LevelPosition dropPos = HE_PosC.ShufflePosition(cellPos, 0.15f, 0.45f, false);
                    int dropped = HE_StorageC.DropItem(a_owner, a_item, true);
                    HE_PosC.SetPosition(dropped, dropPos, true, false, false);
                    return true;
                }
                return false;
            }
        }

        // ================================================================ LogicElement_HoldItem
        // (ExposedVariables / its iterator are already restored.)

        [Restores(HOLD, ".ctor")]
        public static void Hold_Ctor(LogicElement_HoldItem self) {
            LogicElement_HoldItem.__f_m_holdTarget(self) = new VariableActor.Ref();
        }

        [Restores(HOLD, "CanTerminateInternal")]
        public static bool Hold_CanTerminateInternal<T>(LogicElement_HoldItem self, T a_owner, HE_ExecState a_state) where T : ILogicOwner => true;

        [Restores(HOLD, "TrySetup")]
        public static bool Hold_TrySetup<T>(LogicElement_HoldItem self, T a_owner) where T : ILogicOwner {
            int target = self.GetTarget(a_owner);
            if (target == -1) return false;
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_HoldItem.__f_m_holdTarget(self)), target);
            return true;
        }

        [Restores(HOLD, "CanExecute")]
        public static bool Hold_CanExecute<T>(LogicElement_HoldItem self, T a_owner) where T : ILogicOwner => true;

        [Restores(HOLD, "GetTarget")]
        public static int Hold_GetTarget<T>(LogicElement_HoldItem self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_HoldItem.__f_m_holdTarget(self).GetValue(a_owner);
            if (target > 0) return target;
            if (!HE_StorageC.Components.TryGet(a_owner.Owner, out HE_StorageC storageC)) return -1;
            if (storageC.StoredItems.Count == 0) return -1; // IsEmpty, inlined in native
            return storageC.Top;
        }

        [Restores(HOLD, "Execute")]
        public static bool Hold_Execute<T>(LogicElement_HoldItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = self.GetTarget(a_owner);
            if (target == -1) {
                a_success = false;
            } else {
                HoldModule.Component.HoldActor(a_owner.Agent, target);
                a_success = true;
            }
            return true;
        }
    }

    // Hauling logic elements, part 3: garbage disposal and construction-site deliveries.
    public static class RestoredHaulSiteElements {
        const string DG = "Core.GameLogic.Logic.Elements.LogicElement_DisposeGarbage";
        const string CR = "Core.GameLogic.Logic.Elements.LogicElement_Construction_Resources";

        // ================================================================ LogicElement_DisposeGarbage

        [Restores(DG, ".ctor")]
        public static void Dispose_Ctor(LogicElement_DisposeGarbage self) {
            LogicElement_DisposeGarbage.__f_ActorSearchCache(self) = new List<Actor>();
            LogicElement_DisposeGarbage.__f_m_actorDistanceSort(self) = new ActorDistanceSort();
        }

        // The agent holds a garbage item.
        [Restores(DG, "CanExecute")]
        public static bool Dispose_CanExecute<T>(LogicElement_DisposeGarbage self, T a_owner) where T : ILogicOwner {
            Actor held = self.GetHeldItem(a_owner.Agent);
            if (held == null) return false;
            return Actor.__f_m_actorType(held) is GarbageItemActorType;
        }

        [Restores(DG, "GetHeldItem")]
        public static Actor Dispose_GetHeldItem(LogicElement_DisposeGarbage self, int a_actorId) {
            if (HoldModule.Component.Components.TryGetInChildren(a_actorId, out HoldModule.Component holdC, out _) && holdC.HeldActorId > 0
                && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(holdC.HeldActorId, out Actor held))
                return held;
            return null;
        }

        // Always finishes. Collects the garbage bins in range (Trait_BinSearchRange may widen SearchRadiusCells) that
        // can take the held item (STORAGE bins: storage accepts it; DESTROY bins: agent has the permission), nearest
        // first, and starts GarbageBinLogic on the first one whose logic sets up. Without a usable bin, or with
        // Trait_NoBins, ThrowGarbageLogic runs on the agent itself. The started logic id becomes the agent's
        // ScheduleModule ActiveLogicId; a_success = a logic was started.
        [Restores(DG, "Execute")]
        public static bool Dispose_Execute<T>(LogicElement_DisposeGarbage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int agent = a_owner.Agent;
            Actor held = self.GetHeldItem(agent);
            HE_PosC agentPosC = HE_PosC.Components.Get(agent);
            LogicElement_DisposeGarbage.__f_ActorSearchCache(self).Clear();
            int range = Core.NPC.Traits.Trait_BinSearchRange.TryGetRange(agent, self.SearchRadiusCells);
            SingletonManager<ActorManager>.Instance.GetActorsSpatial(HE_PosC.__f_m_levelPosition(ref agentPosC), range,
                ref LogicElement_DisposeGarbage.__f_ActorSearchCache(self), typeof(GarbageBinModule.Component));
            using (ThreadSafeListPool<int>.Get(out List<int> bins)) {
                foreach (Actor candidate in LogicElement_DisposeGarbage.__f_ActorSearchCache(self)) {
                    GarbageBinModule.Component binC = GarbageBinModule.Component.Components.Get(Actor.__f_m_id(candidate));
                    GarbageBinModule bin = binC.Source;
                    if (bin.Storage == GarbageBinModule.StorageMethod.STORAGE) {
                        if (!HE_StorageC.Components.TryGet(Actor.__f_m_id(candidate), out HE_StorageC binStorageC)) continue;
                        HE_StorageC.EAddStatus status = HE_StorageC.EAddStatus.NoItem;
                        if (!(Actor.__f_m_actorType(held) is ItemActorType heldType)) continue;
                        if (!binStorageC.CanAdd(heldType, out status, true)) continue;
                        bins.Add(Actor.__f_m_id(candidate));
                    } else if (bin.Storage == GarbageBinModule.StorageMethod.DESTROY) {
                        if (!bin.HasPermissions(agent)) continue;
                        bins.Add(Actor.__f_m_id(candidate));
                    }
                }
                LogicElement_DisposeGarbage.__f_m_actorDistanceSort(self).SortByDistance(HE_PosC.__f_m_levelPosition(ref agentPosC), ref bins);
                int logicId;
                // RuntimeTraitData.Instance[agent] (get_Item), inlined in native as GetOrCreate
                if (bins.Count != 0 && !Core.NPC.Traits.RuntimeTraitData.Instance.GetOrCreate(agent, out _).HasTrait<Core.NPC.Traits.Trait_NoBins>()) {
                    bool started = false;
                    logicId = 0;
                    foreach (int binId in bins) {
                        if (Core.Sim.Systems.LogicSystem.TrySetupLogic(0, binId, agent, self.GarbageBinLogic.VariableGroup,
                                out LogicComponent logicC)) {
                            logicId = Core.Sim.Systems.LogicSystem.Execute(binId, agent, logicC);
                            started = true;
                            break;
                        }
                        if (logicC.Blackboard != null) logicC.Blackboard.ReturnToPool();
                    }
                    if (!started) {
                        a_success = false;
                        return true;
                    }
                } else {
                    logicId = Core.Sim.Systems.LogicSystem.Execute(0, agent, agent, self.ThrowGarbageLogic.VariableGroup);
                }
                if (logicId <= 0) {
                    a_success = false;
                    return true;
                }
                if (ScheduleModule.Component.Components.TryGet(agent, out ScheduleModule.Component scheduleC)) {
                    scheduleC.ActiveLogicId = logicId;
                    ScheduleModule.Component.Components.Commit(scheduleC, true);
                }
                a_success = true;
                return true;
            }
        }

        // ================================================================ LogicElement_Construction_Resources
        // (.ctor only chains to the base.) Parent = the construction site, Agent = the carrier.

        [Restores(CR, ".ctor")]
        public static void Construction_Ctor(LogicElement_Construction_Resources self) { }

        // Site is collecting resources, has a storage, still misses something and the agent carries one of the
        // ingredients.
        [Restores(CR, "CanExecute")]
        public static bool Construction_CanExecute<T>(LogicElement_Construction_Resources self, T a_owner) where T : ILogicOwner {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Parent, out Actor site);
            if (!(Actor.__f_m_actorType(site) is ConstructionActorType)) return false;
            if (!ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(site), out ConstructionActorType.Component constructionC)) return false;
            if (constructionC.State != ConstructionActorType.Component.EState.CollectResources) return false;
            if (!HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(site), out _, out _)) return false;
            if (self.HasResources(a_owner)) return false;
            if (!self.HasIngredients(a_owner)) return false;
            return true;
        }

        [Restores(CR, "CanTerminateInternal")]
        public static bool Construction_CanTerminateInternal<T>(LogicElement_Construction_Resources self, T a_owner, HE_ExecState a_state)
            where T : ILogicOwner => true;

        // Always finishes. Per ingredient: one item at a time from the agent's storage to the site's while the site
        // accepts it, still needs it and the agent has it. All delivered -> OnAllResourcesAdded(site).
        [Restores(CR, "Execute")]
        public static bool Construction_Execute<T>(LogicElement_Construction_Resources self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Parent, out Actor site);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Agent, out Actor agent);
            ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(site), out ConstructionActorType.Component constructionC);
            HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(site), out HE_StorageC siteStorageC, out int siteStorageId);
            HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(agent), out HE_StorageC agentStorageC, out int agentStorageId);
            Core.Recipes.Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                Core.Recipes.Recipe.Ingredient ingredient = cost[i];
                while (siteStorageC.CanAdd(ingredient.Item, out _, true)
                       && siteStorageC.StoredItems.GetQuantity(ingredient.Item) < ingredient.Quantity
                       && agentStorageC.StoredItems.GetQuantity(ingredient.Item) > 0) {
                    HE_StorageC.Transfer(ingredient.Item, agentStorageId, siteStorageId, 1);
                    HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(site), out siteStorageC, out siteStorageId);
                    HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(agent), out agentStorageC, out agentStorageId);
                }
            }
            if (self.HasResources(a_owner)) ConstructionActorType.Component.OnAllResourcesAdded(Actor.__f_m_id(site));
            a_success = true;
            return true;
        }

        // The site's storage holds the full construction cost.
        [Restores(CR, "HasResources")]
        public static bool Construction_HasResources<T>(LogicElement_Construction_Resources self, T a_owner) where T : ILogicOwner {
            ConstructionActorType.Component.Components.TryGet(a_owner.Parent, out ConstructionActorType.Component constructionC);
            HE_StorageC.Components.TryGetInChildren(a_owner.Parent, out HE_StorageC storageC, out _);
            Core.Recipes.Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                Core.Recipes.Recipe.Ingredient ingredient = cost[i];
                if (storageC.StoredItems.GetQuantity(ingredient.Item) < ingredient.Quantity) return false;
            }
            return true;
        }

        // The agent carries at least one item of any ingredient.
        [Restores(CR, "HasIngredients")]
        public static bool Construction_HasIngredients<T>(LogicElement_Construction_Resources self, T a_owner) where T : ILogicOwner {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Agent, out Actor agent);
            if (!HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(agent), out HE_StorageC agentStorageC, out _)) return false;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Parent, out Actor site);
            ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(site), out ConstructionActorType.Component constructionC);
            HE_StorageC.Components.TryGetInChildren(Actor.__f_m_id(site), out _, out _);
            Core.Recipes.Recipe.Ingredient[] cost = constructionC.ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                Core.Recipes.Recipe.Ingredient ingredient = cost[i];
                if (agentStorageC.StoredItems.GetQuantity(ingredient.Item) > 0) return true;
            }
            return false;
        }
    }

    // Hauling logic elements, part 4: "store" elements (write one actor id to the blackboard target) and the personal
    // item pocket.
    public static class RestoredHaulStoreElements {
        const string STORE = "Core.GameLogic.Logic.Elements.Get.LogicElement_Store`1";
        const string SCLEAN = "Core.GameLogic.Logic.Elements.Get.LogicElement_Store_CleanSource";
        const string SHELD = "Core.GameLogic.Logic.Elements.Get.LogicElement_Store_HeldItem";
        const string SSTAT = "Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StatSource";
        const string SSTINK = "Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StinkSource";
        const string PSTORE = "Core.GameLogic.Logic.Elements.LogicElement_StorePersonalItem";
        const string PWITH = "Core.GameLogic.Logic.Elements.LogicElement_WithdrawPersonalItem";

        static int TargetGuid(Core.GameLogic.Logic.Elements.Get.LogicElement_Store<VariableActor.Ref> a_element) =>
            VariableRef.__f_m_guid(Core.GameLogic.Logic.Elements.Get.LogicElement_Store<VariableActor.Ref>.__f_m_target(a_element));

        // ================================================================ LogicElement_Store<T>

        [Restores(STORE, ".ctor")]
        public static void Store_Ctor<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store<T> self) where T : VariableRef, new() {
            Core.GameLogic.Logic.Elements.Get.LogicElement_Store<T>.__f_m_target(self) = Activator.CreateInstance<T>();
        }

        [Restores(STORE, "get_Colour")]
        public static Color Store_get_Colour<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store<T> self) where T : VariableRef, new() =>
            new Color(0.4f, 0.62f, 0.57f, 1f);

        // ================================================================ LogicElement_Store_CleanSource
        // (the .ctor of the Clean / Held / Stink variants only chains to LogicElement_Store<VariableActor.Ref>..ctor)

        [Restores(SCLEAN, ".ctor")]
        public static void StoreClean_Ctor(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_CleanSource self) { }

        [Restores(SHELD, ".ctor")]
        public static void StoreHeld_Ctor(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_HeldItem self) { }

        [Restores(SSTINK, ".ctor")]
        public static void StoreStink_Ctor(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StinkSource self) { }

        [Restores(SCLEAN, "CanExecute")]
        public static bool StoreClean_CanExecute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_CleanSource self, T a_owner)
            where T : ILogicOwner => true;

        // Agent's StinkReceiver: while PendingClean / Clean, its LastCleanSource. Returns false (not finished) when
        // the agent has no stink receiver.
        [Restores(SCLEAN, "Execute")]
        public static bool StoreClean_Execute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_CleanSource self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            if (!StinkReceiverModule.Component.Components.TryGet(a_owner.Agent, out StinkReceiverModule.Component stinkC)) {
                a_success = false;
                return false;
            }
            if (stinkC.CleanState != StinkReceiverModule.Component.ECleanState.PendingClean
                && stinkC.CleanState != StinkReceiverModule.Component.ECleanState.Clean) {
                a_success = false;
                return true;
            }
            a_owner.Blackboard.SetValue(TargetGuid(self), stinkC.LastCleanSource);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Store_HeldItem

        [Restores(SHELD, "CanExecute")]
        public static bool StoreHeld_CanExecute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_HeldItem self, T a_owner)
            where T : ILogicOwner => true;

        [Restores(SHELD, "Execute")]
        public static bool StoreHeld_Execute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_HeldItem self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            int held = HoldModule.Component.GetHeldActor(a_owner.Agent);
            a_owner.Blackboard.SetValue(TargetGuid(self), held);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Store_StatSource

        [Restores(SSTAT, ".ctor")]
        public static void StoreStat_Ctor(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StatSource self) {
            Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StatSource.__f_m_statType(self) = new VariableStatType.Ref();
        }

        [Restores(SSTAT, "CanExecute")]
        public static bool StoreStat_CanExecute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StatSource self, T a_owner)
            where T : ILogicOwner => true;

        // The agent's active provider of the stat. Returns false (not finished) without a stat type / StatModule.
        [Restores(SSTAT, "Execute")]
        public static bool StoreStat_Execute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StatSource self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            var statType = Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StatSource.__f_m_statType(self).GetValue(a_owner);
            if (statType == null || !StatModule.Component.Components.TryGet(a_owner.Agent, out StatModule.Component statC)) {
                a_success = false;
                return false;
            }
            int provider = statC.GetActiveProviders(statType);
            if (provider <= 0) {
                a_success = false;
                return true;
            }
            a_owner.Blackboard.SetValue(TargetGuid(self), provider);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Store_StinkSource

        [Restores(SSTINK, "CanExecute")]
        public static bool StoreStink_CanExecute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StinkSource self, T a_owner)
            where T : ILogicOwner => true;

        // Agent's StinkReceiver: not being cleaned and stinky -> its MostRecentProvider. Returns false (not finished)
        // when the agent has no stink receiver.
        [Restores(SSTINK, "Execute")]
        public static bool StoreStink_Execute<T>(Core.GameLogic.Logic.Elements.Get.LogicElement_Store_StinkSource self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            if (!StinkReceiverModule.Component.Components.TryGet(a_owner.Agent, out StinkReceiverModule.Component stinkC)) {
                a_success = false;
                return false;
            }
            if (stinkC.CleanState == StinkReceiverModule.Component.ECleanState.PendingClean
                || stinkC.CleanState == StinkReceiverModule.Component.ECleanState.Clean) {
                a_success = false;
                return true;
            }
            // stink amount getter, inlined in native: max(m_minStinkAmount, m_stinkAmount) unless being / been cleaned
            int stink = 0;
            if (stinkC.CleanState == StinkReceiverModule.Component.ECleanState.RequiresClean
                || stinkC.CleanState == StinkReceiverModule.Component.ECleanState.None) {
                stink = StinkReceiverModule.Component.__f_m_minStinkAmount(ref stinkC);
                if (!(stink > StinkReceiverModule.Component.__f_m_stinkAmount(ref stinkC)))
                    stink = StinkReceiverModule.Component.__f_m_stinkAmount(ref stinkC);
            }
            if (stink <= 0) {
                a_success = false;
                return true;
            }
            a_owner.Blackboard.SetValue(TargetGuid(self), stinkC.MostRecentProvider);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_StorePersonalItem
        // (.ctor only chains to the base.)

        [Restores(PSTORE, ".ctor")]
        public static void StorePersonal_Ctor(LogicElement_StorePersonalItem self) { }

        // Only while the agent's active action map is an idle map.
        [Restores(PSTORE, "CanExecute")]
        public static bool StorePersonal_CanExecute<T>(LogicElement_StorePersonalItem self, T a_owner) where T : ILogicOwner {
            if (!PersonalItemModule.Component.Components.TryGet(a_owner.Agent, out PersonalItemModule.Component personalC)) return false;
            if (!ActionMapModule.Component.Components.TryGet(a_owner.Agent, out ActionMapModule.Component actionMapC)) return false;
            Core.Actors.Actions.ActionMap activeMap = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC).Map; // ActiveActionMap, inlined
            if (activeMap == null) return false;
            if (!activeMap.IsIdleMap) return false;
            return PersonalItemModule.CanStoreActiveItem(ref personalC, self.Type, true, out _, out _);
        }

        [Restores(PSTORE, "Execute")]
        public static bool StorePersonal_Execute<T>(LogicElement_StorePersonalItem self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            PersonalItemModule.StoreItem(a_owner.Agent, self.Type);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_WithdrawPersonalItem
        // (.ctor only chains to the base.)

        [Restores(PWITH, ".ctor")]
        public static void WithdrawPersonal_Ctor(LogicElement_WithdrawPersonalItem self) { }

        [Restores(PWITH, "CanExecute")]
        public static bool WithdrawPersonal_CanExecute<T>(LogicElement_WithdrawPersonalItem self, T a_owner) where T : ILogicOwner =>
            PersonalItemModule.CanWithdrawItem(a_owner.Agent, self.Type);

        [Restores(PWITH, "Execute")]
        public static bool WithdrawPersonal_Execute<T>(LogicElement_WithdrawPersonalItem self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            PersonalItemModule.WithdrawItem(a_owner.Agent, self.Type, true);
            a_success = true;
            return true;
        }
    }

    // Hauling logic elements, part 5: collecting treasures / export tickets, and LogicElement_ConsumeItem.
    public static class RestoredHaulCollectElements {
        const string CTREASURE = "Core.Actors.Treasure.LogicElement_CollectTreasure";
        const string CSPAWN = "Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource";
        const string CTICKETS = "Core.GameLogic.Logic.Elements.LogicElement_CollectTickets";
        const string CONSUME = "Core.GameLogic.Logic.Elements.LogicElement_ConsumeItem";

        // ================================================================ LogicElement_CollectTreasure

        [Restores(CTREASURE, ".ctor")]
        public static void CollectTreasure_Ctor(Core.Actors.Treasure.LogicElement_CollectTreasure self) {
            Core.Actors.Treasure.LogicElement_CollectTreasure.__f_m_customTarget(self) = new VariableActor.Ref();
        }

        [Restores(CTREASURE, "GetTargetId")]
        public static int CollectTreasure_GetTargetId<T>(Core.Actors.Treasure.LogicElement_CollectTreasure self, T a_owner) where T : ILogicOwner {
            int target = Core.Actors.Treasure.LogicElement_CollectTreasure.__f_m_customTarget(self).GetValue(a_owner);
            if (target > 0) return target;
            return a_owner.Owner;
        }

        [Restores(CTREASURE, "CanExecute")]
        public static bool CollectTreasure_CanExecute<T>(Core.Actors.Treasure.LogicElement_CollectTreasure self, T a_owner) where T : ILogicOwner => true;

        [Restores(CTREASURE, "Execute")]
        public static bool CollectTreasure_Execute<T>(Core.Actors.Treasure.LogicElement_CollectTreasure self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            int agent = a_owner.Agent;
            a_success = Core.Actors.Treasure.TreasureInventory.TryCollect(agent, self.GetTargetId(a_owner)); // GetTargetId inlined in native
            return true;
        }

        // ================================================================ LogicElement_CollectFromTreasureSpawnSource

        [Restores(CSPAWN, ".cctor")]
        public static void CollectSpawn_Cctor() {
            Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_s_table() = new RNG.WeightedOptionTable<Core.Actors.Treasure.TreasureActorType>();
        }

        [Restores(CSPAWN, ".ctor")]
        public static void CollectSpawn_Ctor(Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource self) {
            Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_m_createdTreasureProxy(self) = new VariableActor.Ref();
            Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_m_destroyActorOnComplete(self) = true;
            Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_m_checkChance(self) = true;
        }

        [Restores(CSPAWN, "CanExecute")]
        public static bool CollectSpawn_CanExecute<T>(Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource self, T a_owner)
            where T : ILogicOwner => Core.Actors.Treasure.TreasureSpawnSourceModule.HasModule(a_owner.Owner, false);

        [Restores(CSPAWN, "Execute")]
        public static bool CollectSpawn_Execute<T>(Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            a_success = false;
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (!self.CanExecute(a_owner)) return true;
            if (!self.TrySpawnTreasure(a_owner, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), out int proxyActorId)) return true;
            a_owner.Blackboard.SetValue(
                VariableRef.__f_m_guid(Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_m_createdTreasureProxy(self)), proxyActorId);
            a_success = true;
            return true;
        }

        // Rolls a treasure from the source module's buckets (filtered by time and the level's biome tags) and creates
        // its proxy at the source's position; the source is destroyed when either flag asks for it.
        [Restores(CSPAWN, "TrySpawnTreasure")]
        public static bool CollectSpawn_TrySpawnTreasure<T>(Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource self, T a_owner,
            Core.Calendar.CalendarTime a_time, out int a_proxyActorId) where T : ILogicOwner {
            a_proxyActorId = -1;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor source)) return false;
            Core.Actors.Treasure.TreasureSpawnSourceModule module =
                Actor.__f_m_actorType(source).GetModule<Core.Actors.Treasure.TreasureSpawnSourceModule>();
            if (module == null) return false;
            if (Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_m_checkChance(self) && !module.ChanceToCatch.GetTransitoryChance())
                return false;
            HE_PosC sourcePosC = HE_PosC.Components.Get(a_owner.Owner);
            HE_LevelPosition sourcePos = HE_PosC.__f_m_levelPosition(ref sourcePosC);
            Core.Level.LevelData levelData =
                SingletonManager<Core.Assets.AssetManager>.Instance.GetLevelSOByLevelIndex(HE_LevelPosition.__f_m_level(ref sourcePos).LevelIndex, null);
            Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_s_table().Clear();
            Core.Actors.Treasure.TreasureSpawnRulesSO.LogicSpawnTrigger.TreasureBucket.BuildSpawnTable(module.PotentialSpawns, a_time,
                levelData.BiomeTags, ref Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_s_table());
            if (Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_s_table().Options.Count == 0) return false;
            if (!Core.Actors.Treasure.GlobalVars_Treasures.Instance.TryRoll(Core.Actors.Treasure.GlobalVars_Treasures.ESpawnType.Spawn,
                    Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_s_table(), out Core.Actors.Treasure.TreasureActorType rolled,
                    false, false))
                return false;
            Core.Actors.Treasure.TreasureProxyActorType proxyType = rolled.GetProxy();
            a_proxyActorId = Core.Actors.Treasure.TreasureProxyActorType.GetOrCreateTreasureProxy(rolled, proxyType, sourcePos, a_time, -1);
            if (Core.Actors.Treasure.LogicElement_CollectFromTreasureSpawnSource.__f_m_destroyActorOnComplete(self) || module.DestroyAfterSpawning)
                SingletonManager<ActorManager>.Instance.DestroyActorDeferred(a_owner.Owner);
            return true;
        }

        // ================================================================ LogicElement_CollectTickets
        // (.ctor only chains to the base.)

        [Restores(CTICKETS, ".ctor")]
        public static void CollectTickets_Ctor(LogicElement_CollectTickets self) { }

        // A player at an export point while tickets are pending.
        [Restores(CTICKETS, "CanExecute")]
        public static bool CollectTickets_CanExecute<T>(LogicElement_CollectTickets self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (agent < 1 || agent > 4) return false; // "is player", inlined
            if (!Core.ImportExport.ImportExportModule.TryGetComponentInChildren(a_owner.Owner, Core.ImportExport.ImportExportModule.EImportExportType.Export,
                    out _))
                return false;
            Core.ImportExport.ImportExportSO.Instance importExport = SingletonManager<Core.GameData.GameDataManager>.Instance.m_importExport;
            return Core.ImportExport.ImportExportSO.Instance.__f_m_pendingTickets(importExport) > 0; // PendingTickets, inlined
        }

        [Restores(CTICKETS, "Execute")]
        public static bool CollectTickets_Execute<T>(LogicElement_CollectTickets self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // virtual CanExecute<T> on this element (rgctx slot: LogicElementBase.CanExecute<T>)
            if (self.CanExecute(a_owner)
                && SingletonManager<Core.GameData.GameDataManager>.Instance.m_importExport is Core.ImportExport.ImportExportSO.HostInstance host) {
                host.ClaimTickets();
                a_success = true;
            } else {
                a_success = false;
            }
            return true;
        }

        // ================================================================ LogicElement_ConsumeItem
        // Runs the item's consume logic (LogicElement_Logic base): owner = the item, agent = the logic agent.
        // Native has only fully shared generic bodies for these methods; the rgctx slots name every generic callee.

        [Restores(CONSUME, ".ctor")]
        public static void Consume_Ctor(LogicElement_ConsumeItem self) {
            LogicElement_ConsumeItem.__f_m_itemActor(self) = new VariableActor.Ref();
        }

        [Restores(CONSUME, "get_ElementEditorDescription")]
        public static string Consume_get_ElementEditorDescription(LogicElement_ConsumeItem self) =>
            string.Format("{0} Consume Item", LogicElement_ConsumeItem.__f_m_stage(self));

        // The blackboard item, else whatever the agent (or a child of it) holds.
        [Restores(CONSUME, "TryGetItemActor")]
        public static bool Consume_TryGetItemActor<T>(LogicElement_ConsumeItem self, T a_owner, out int a_id) where T : ILogicOwner {
            a_id = LogicElement_ConsumeItem.__f_m_itemActor(self).GetValue(a_owner);
            if (a_id <= 0) {
                if (HoldModule.Component.Components.TryGetInChildren(a_owner.Agent, out HoldModule.Component holdC, out _) && holdC.HeldActorId > 0)
                    a_id = holdC.HeldActorId;
            }
            return a_id > 0;
        }

        [Restores(CONSUME, "GetAgent")]
        public static int Consume_GetAgent<T>(LogicElement_ConsumeItem self, T a_owner) where T : ILogicOwner => a_owner.Agent;

        // The out value is returned whatever TryGetItemActor answers.
        [Restores(CONSUME, "GetOwner")]
        public static int Consume_GetOwner<T>(LogicElement_ConsumeItem self, T a_owner) where T : ILogicOwner {
            self.TryGetItemActor(a_owner, out int itemActor);
            return itemActor;
        }

        [Restores(CONSUME, "CanExecute")]
        public static bool Consume_CanExecute<T>(LogicElement_ConsumeItem self, T a_owner) where T : ILogicOwner {
            switch (LogicElement_ConsumeItem.__f_m_stage(self)) {
                case LogicElement_ConsumeItem.EStage.Active:
                    return Logic_CanExecute(self, a_owner); // base.CanExecute(a_owner)
                case LogicElement_ConsumeItem.EStage.Post:
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(CONSUME, "CanTerminateInternal")]
        public static bool Consume_CanTerminateInternal<T>(LogicElement_ConsumeItem self, T a_owner, HE_ExecState a_state) where T : ILogicOwner => true;

        // The item type's consume action for the agent (the post action in the Post stage).
        [Restores(CONSUME, "GetVariableGroup")]
        public static LogicGroup.VariableGroup Consume_GetVariableGroup<T>(LogicElement_ConsumeItem self, T a_owner) where T : ILogicOwner {
            if (!self.TryGetItemActor(a_owner, out int itemActor)) return null;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(itemActor) is ItemActorType itemType)) return null;
            VariableGroupSO action = itemType.GetConsumeAction(a_owner.Agent, LogicElement_ConsumeItem.__f_m_stage(self) == LogicElement_ConsumeItem.EStage.Post);
            if (action == null) return null;
            return action.VariableGroup;
        }

        // Post stage, player agent: counts the item's PostConsumeAchievement.
        [Restores(CONSUME, "OnLogicBegin")]
        public static void Consume_OnLogicBegin<T>(LogicElement_ConsumeItem self, T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (agent < 1 || agent > 4) return; // "is player", inlined
            if (LogicElement_ConsumeItem.__f_m_stage(self) != LogicElement_ConsumeItem.EStage.Post) return;
            if (!self.TryGetItemActor(a_owner, out int itemActor)) return;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(itemActor) is ItemActorType itemType)) return;
            if (itemType.PostConsumeAchievement == 0) return;
            Singleton<AchievementStats>.Instance.AddValue(a_owner.Agent, itemType.PostConsumeAchievement, 1, 1);
        }

        // ================================================================ LogicElement_Logic.CanExecute (outside the hauling list)
        // Restored because ConsumeItem.CanExecute calls it as base.CanExecute and generic methods have no __base_ stub.
        // No sub logic -> true; otherwise agent and owner must be valid and the sub logic executable for them.
        [Restores("Core.GameLogic.Logic.Elements.LogicElement_Logic", "CanExecute")]
        public static bool Logic_CanExecute<T>(LogicElement_Logic self, T a_owner) where T : ILogicOwner {
            LogicGroup.VariableGroup group = self.GetVariableGroup(a_owner);
            if (group == null) return true;
            int agent = self.GetAgent(a_owner);
            if (agent <= 0) return false;
            int owner = self.GetOwner(a_owner);
            if (owner <= 0) return false;
            return Core.Sim.Systems.LogicSystem.CanExecute(0, owner, agent, group);
        }
    }
}
