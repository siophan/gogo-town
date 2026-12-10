using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Visuals.Types;
using UnityEngine;
using R7C_PIState = Core.GameLogic.Logic.Elements.LogicElement_PerformInteract.LogicStateData;
using R7C_PDState = Core.GameLogic.Logic.Elements.LogicElement_PlaceInDisposal.StateData;
using R7C_OMData = Core.GameLogic.Logic.Elements.LogicElement_OpenMenu.LogicData;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_OpenMenu (description + LogicData), LogicElement_PerformInteract (+LogicStateData),
    // LogicElement_PlaceInDisposal (+StateData). The generic bodies read are the LogicComponent instantiations
    // (Owner +44, Agent +48).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCInteract {
        const string NS = "Core.GameLogic.Logic.Elements.";
        const string OM = NS + "LogicElement_OpenMenu";
        const string PI = NS + "LogicElement_PerformInteract";
        const string PD = NS + "LogicElement_PlaceInDisposal";

        // ---------------------------------------------------------------- OpenMenu

        [Restores(OM, "get_ElementEditorDescription")]
        public static string OpenMenu_get_ElementEditorDescription(LogicElement_OpenMenu self) =>
            LogicElement_OpenMenu.__f_m_menuType(self).ToString();

        [Restores(OM + "/LogicData", "Serialize")]
        public static void OpenMenuData_Serialize(ref R7C_OMData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(OM + "/LogicData", "SerializeChild")]
        public static void OpenMenuData_SerializeChild(ref R7C_OMData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Initialised, false);
        }

        [Restores(OM + "/LogicData", "SetDefaultValues")]
        public static void OpenMenuData_SetDefaultValues(ref R7C_OMData self) { }

        // ---------------------------------------------------------------- PerformInteract

        [Restores(PI, ".ctor")]
        public static void PerformInteract_Ctor(LogicElement_PerformInteract self) {
            LogicElement_PerformInteract.__f_m_duration(self) = new VariableFloat.Ref();
        }

        [Restores(PI, "CanExecute")]
        public static bool PerformInteract_CanExecute<T>(LogicElement_PerformInteract self, T a_owner) where T : ILogicOwner => true;

        // Runs for m_duration game minutes.
        [Restores(PI, "Execute")]
        public static bool PerformInteract_Execute<T>(LogicElement_PerformInteract self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            float duration = LogicElement_PerformInteract.__f_m_duration(self).GetValue(a_owner);
            ref R7C_PIState state = ref self.GetStateDataRef(a_owner);
            if (state.Started) {
                state.Time = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes) + state.Time;
            } else {
                state.Started = true;
                state.Time = 0f;
            }
            a_success = true;
            return duration <= state.Time;
        }

        [Restores(PI + "/LogicStateData", "Serialize")]
        public static void PerformInteractState_Serialize(ref R7C_PIState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(PI + "/LogicStateData", "SerializeChild")]
        public static void PerformInteractState_SerializeChild(ref R7C_PIState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddFloat(14, ref self.Time, 0f);
        }

        [Restores(PI + "/LogicStateData", "SetDefaultValues")]
        public static void PerformInteractState_SetDefaultValues(ref R7C_PIState self) { }

        // ---------------------------------------------------------------- PlaceInDisposal

        // Native constructor only chains to LogicElementBase..ctor.
        [Restores(PD, ".ctor")]
        public static void PlaceInDisposal_Ctor(LogicElement_PlaceInDisposal self) { }

        // A destroying bin, and the agent carries an item of the filter type.
        [Restores(PD, "CanExecute")]
        public static bool PlaceInDisposal_CanExecute<T>(LogicElement_PlaceInDisposal self, T a_owner) where T : ILogicOwner {
            if (!GarbageBinModule.Component.Components.TryGet(a_owner.Owner, out GarbageBinModule.Component binC)) return false;
            if (binC.Source.Storage != GarbageBinModule.StorageMethod.DESTROY) return false;
            if (!StorageModule.Component.Components.TryGetInChildren(a_owner.Agent, out StorageModule.Component storageC, out int _)) return false;
            return storageC.StoredItems.GetQuantity(LogicElement_PlaceInDisposal.__f_ActorTypeFilter(self)) > 0;
        }

        // The item is thrown into the bin, the bin squishes and the item is destroyed.
        [Restores(PD, "Execute")]
        public static bool PlaceInDisposal_Execute<T>(LogicElement_PlaceInDisposal self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            int bin = a_owner.Owner;
            GarbageBinModule.Component.Components.TryGet(bin, out GarbageBinModule.Component binC); // result unused in native
            if (!StorageModule.Component.Components.TryGetInChildren(a_owner.Agent, out StorageModule.Component storageC, out int _)) {
                a_success = false;
                return true;
            }
            int item = StorageModule.Component.DropItem(storageC.ActorId, LogicElement_PlaceInDisposal.__f_ActorTypeFilter(self), false);
            if (item <= 0) {
                a_success = false;
                return true;
            }
            FluxOp_ItemLaunch.FromToDestination(item, bin, binC.Source.DestroyPositionOffset, true);
            ActorVisual_GarbageBin.OnGarbageIn.Invoke(bin);
            FluxOp_GenericTouchSquish squish = new FluxOp_GenericTouchSquish();
            squish.Init(0.5f);
            FluxSystem.DoFlux(squish, bin, false, false);
            Actor.AddChild(bin, item, true, false, false);
            PositionModule.Component.SetLocalPosition(item, binC.Source.DestroyPositionOffset, false);
            SingletonManager<ActorManager>.Instance.DestroyActor(item, false);
            a_success = true;
            return true;
        }

        [Restores(PD + "/StateData", "Serialize")]
        public static void PlaceInDisposalState_Serialize(ref R7C_PDState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(PD + "/StateData", "SerializeChild")]
        public static void PlaceInDisposalState_SerializeChild(ref R7C_PDState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddInt(14, ref self.ItemActorId, 0);
        }

        [Restores(PD + "/StateData", "SetDefaultValues")]
        public static void PlaceInDisposalState_SetDefaultValues(ref R7C_PDState self) { }
    }
}
