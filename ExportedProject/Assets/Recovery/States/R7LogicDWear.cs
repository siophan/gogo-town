using System;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;
using E_EmitC = Core.Actors.GridEmit.GridEmitModuleProvider.Component;
using E_ClothC = Core.Actors.Modules.ClothingModule.Component;

namespace GGT.Recovery.States {
    // LogicElement_ToggleEmit, LogicElement_WearClothingItem, LogicElement_WearRandomClothing (ISIL LogicElement_*.txt).
    // The bodies read are the LogicComponent instantiations (LogicComponentId +0, Owner +44, Agent +48).
    public static class R7LogicDWear {
        const string TEM = "Core.GameLogic.Logic.Elements.LogicElement_ToggleEmit";
        const string WCI = "Core.GameLogic.Logic.Elements.LogicElement_WearClothingItem";
        const string WRC = "Core.GameLogic.Logic.Elements.LogicElement_WearRandomClothing";

        // ================================================================ LogicElement_ToggleEmit

        [Restores(TEM, ".ctor")]
        public static void Emit_Ctor(LogicElement_ToggleEmit self) { }

        // ("Rever" is the native literal.)
        [Restores(TEM, "get_ElementEditorDescription")]
        public static string Emit_get_ElementEditorDescription(LogicElement_ToggleEmit self) {
            GridEmissionSO emission = LogicElement_ToggleEmit.__f_m_emission(self);
            if (emission == null) return "";
            string prefix = LogicElement_ToggleEmit.__f_m_apply(self) ? "Apply" : "Rever";
            return prefix + " " + emission.name;
        }

        [Restores(TEM, "CanExecute")]
        public static bool Emit_CanExecute<T>(LogicElement_ToggleEmit self, T a_owner) where T : ILogicOwner =>
            E_EmitC.Components.TryGet(a_owner.Owner, out E_EmitC _);

        // Starts (m_apply) or completes m_emission on the owner's grid emitter.
        [Restores(TEM, "Execute")]
        public static bool Emit_Execute<T>(LogicElement_ToggleEmit self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            E_EmitC emit = E_EmitC.Components.Get(a_owner.Owner);
            GridEmissionSO emission = LogicElement_ToggleEmit.__f_m_emission(self);
            if (LogicElement_ToggleEmit.__f_m_apply(self)) emit.AddEmission(emission, false);
            else emit.CompleteEmission(emission);
            E_EmitC.Components.Commit(emit, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_WearClothingItem

        [Restores(WCI, ".ctor")]
        public static void WearItem_Ctor(LogicElement_WearClothingItem self) {
            LogicElement_WearClothingItem.__f_m_itemActor(self) = new VariableActor.Ref();
        }

        [Restores(WCI, "CanExecute")]
        public static bool WearItem_CanExecute<T>(LogicElement_WearClothingItem self, T a_owner) where T : ILogicOwner =>
            E_ClothC.Components.TryGet(a_owner.Agent, out E_ClothC _);

        // The agent puts on the clothing item; the held item is then let go and this logic ends.
        [Restores(WCI, "Execute")]
        public static bool WearItem_Execute<T>(LogicElement_WearClothingItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int item = LogicElement_WearClothingItem.__f_m_itemActor(self).GetValue(a_owner);
            a_success = E_ClothC.Wear(a_owner.Agent, item);
            if (a_success) {
                HoldModule.Component.ClearHeldActor(a_owner.Agent, false, false);
                LogicComponent.MarkToDestroy(a_owner.LogicComponentId);
            }
            return true;
        }

        // ================================================================ LogicElement_WearRandomClothing

        [Restores(WRC, ".ctor")]
        public static void WearRandom_Ctor(LogicElement_WearRandomClothing self) { }

        [Restores(WRC, "CanExecute")]
        public static bool WearRandom_CanExecute<T>(LogicElement_WearRandomClothing self, T a_owner) where T : ILogicOwner =>
            E_ClothC.Components.TryGet(a_owner.Agent, out E_ClothC _);

        [Restores(WRC, "Execute")]
        public static bool WearRandom_Execute<T>(LogicElement_WearRandomClothing self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (self.TryGetWearableClothing(a_owner.Agent, out ClothingItemActorType clothing)) a_success = E_ClothC.Wear(a_owner.Agent, clothing);
            else a_success = false;
            return true;
        }

        // From a random start, the first entry of m_clothing (wrapping around) that has a template and that the agent
        // can wear.
        [Restores(WRC, "TryGetWearableClothing")]
        public static bool TryGetWearableClothing(LogicElement_WearRandomClothing self, int a_agent, out ClothingItemActorType a_clothing) {
            a_clothing = null;
            if (!E_ClothC.Components.TryGet(a_agent, out E_ClothC clothing)) return false;
            ClothingItemActorType[] options = LogicElement_WearRandomClothing.__f_m_clothing(self);
            int start = Rando.transitory.Next(0, options.Length);
            for (int i = 0; i < options.Length; i++) {
                ClothingItemActorType option = options[(i + start) % options.Length];
                if (option.Template != null && clothing.CanWear(option)) {
                    a_clothing = option;
                    return true;
                }
            }
            return false;
        }
    }
}
