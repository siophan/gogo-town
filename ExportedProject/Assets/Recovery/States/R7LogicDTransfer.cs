using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using UnityEngine;
using X_State = Core.GameLogic.Logic.Elements.LogicElement_TransferHeldItem.StateData;
using X_BinC = Core.Actors.Modules.GarbageBinModule.Component;
using X_HoldC = Core.Actors.Modules.HoldModule.Component;

namespace GGT.Recovery.States {
    // Core.GameLogic.Logic.Elements.LogicElement_TransferHeldItem (ISIL LogicElement_TransferHeldItem.txt): the agent
    // throws its held (or previously held) item into the owner, a garbage bin / store / recycler. The bodies read are
    // the LogicComponent instantiations (Owner +44, Agent +48, Blackboard +32).
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (GarbageBinModule.Components, StorageModule.Components, FluxModule.Components) the component's own static
    // `Components` field is used: the getters return that same object.
    public static class R7LogicDTransfer {
        const string THI = "Core.GameLogic.Logic.Elements.LogicElement_TransferHeldItem";
        const string THISD = THI + "/StateData";

        [Restores(THI, ".ctor")]
        public static void Ctor(LogicElement_TransferHeldItem self) { }

        [Restores(THI, "GetLogicData")]
        public static ILogicStateData GetLogicData(LogicElement_TransferHeldItem self) => default(X_State);

        // The held item (or, with PreviousHeldItem, the previous one) can go into the owner.
        [Restores(THI, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_TransferHeldItem self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            int owner = a_owner.Owner;
            if (!X_HoldC.Components.TryGetInChildren(agent, out X_HoldC hold, out int _)) return false;
            if (hold.HeldActorId > 0 && self.CanTransferItem(hold.HeldActorId, owner, agent)) return true;
            if (self.PreviousHeldItem && hold.PrevHeldActorId > 0 && self.CanTransferItem(hold.PrevHeldActorId, owner, agent)) return true;
            return false;
        }

        // Only garbage bins take items: destroying / recycling bins check the agent's permission, storing bins need
        // room in the owner's storage for the item type.
        [Restores(THI, "CanTransferItem")]
        public static bool CanTransferItem(LogicElement_TransferHeldItem self, int a_itemId, int a_ownerId, int a_agentId) {
            if (a_itemId <= 0 || a_ownerId <= 0) return false;
            if (!X_BinC.Components.TryGet(a_ownerId, out X_BinC bin)) return false;
            if (bin.Source.Storage != GarbageBinModule.StorageMethod.STORAGE) return bin.Source.HasPermissions(a_agentId);
            if (!StorageModule.Component.Components.TryGet(a_ownerId, out StorageModule.Component storage)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_itemId, out Actor actor)) return false;
            if (!(Actor.__f_m_actorType(actor) is ItemActorType itemType)) return false;
            StorageModule.Component.EAddStatus status = (StorageModule.Component.EAddStatus)1; // native pre-sets the out value to 1
            return storage.CanAdd(itemType, out status, true);
        }

        // First tick: the item is launched from the agent to the bin; a destroying / recycling bin parents it at its
        // destroy offset, a storing bin records the transfer and stores it. The element then waits while the item is
        // in flux; the next tick destroys it for a DESTROY bin.
        [Restores(THI, "Execute")]
        public static bool Execute<T>(LogicElement_TransferHeldItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int agent = a_owner.Agent;
            int owner = a_owner.Owner;
            if (!X_HoldC.Components.TryGetInChildren(agent, out X_HoldC hold, out int _)) {
                a_success = false;
                return true;
            }
            int item;
            if (hold.HeldActorId > 0) {
                item = X_HoldC.ClearHeldActor(agent, false, false);
            } else {
                if (!self.PreviousHeldItem) {
                    a_success = false;
                    return true;
                }
                item = hold.PrevHeldActorId;
            }
            if (item <= 0) {
                a_success = false;
                return true;
            }
            ref X_State state = ref self.GetStateDataRef(a_owner);
            if (FluxModule.Component.Components.TryGet(item, out FluxModule.Component _)) {
                a_success = true;
                return false;
            }
            if (!X_BinC.Components.TryGet(owner, out X_BinC bin)) {
                a_success = false;
                return true;
            }
            if (state.Started) {
                if (bin.Source.Storage == GarbageBinModule.StorageMethod.DESTROY) SingletonManager<ActorManager>.Instance.DestroyActor(item, false);
                a_success = true;
                return true;
            }
            state.Started = true;
            FluxOp_ItemLaunch.From(item, agent, owner, true);
            if (bin.Source.Storage != GarbageBinModule.StorageMethod.STORAGE) {
                Actor.AddChild(owner, item, true, false, false);
                PositionModule.Component.SetLocalPosition(item, bin.Source.DestroyPositionOffset, false);
                a_success = true;
                return false;
            }
            bin.TransferState = GarbageBinModule.TransferState.TO;
            bin.TransferItemId = item;
            X_BinC.Components.Commit(bin, true);
            StorageModule.Component.Add(owner, item);
            a_success = true;
            return false;
        }

        [Restores(THISD, "Serialize")]
        public static void State_Serialize(ref X_State self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(THISD, "SerializeChild")]
        public static void State_SerializeChild(ref X_State self, Serializer a_serializer) => a_serializer.AddBool(14, ref self.Started, false);

        [Restores(THISD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref X_State self) { }
    }
}
