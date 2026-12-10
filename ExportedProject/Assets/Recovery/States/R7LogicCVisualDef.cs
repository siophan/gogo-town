using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Debugging;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Managers.Common;
using Core.NPC;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R7C_CVD = Core.GameLogic.Logic.Elements.LogicElement_NPCChangeVisualDefinition;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_NPCChangeVisualDefinition (ISIL LogicElement_NPCChangeVisualDefinition.txt).
    // The generic bodies read are the LogicComponent instantiations (Agent +48).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCVisualDef {
        const string CVD = "Core.GameLogic.Logic.Elements.LogicElement_NPCChangeVisualDefinition";

        [Restores(CVD, ".ctor")]
        public static void Ctor(R7C_CVD self) { }

        [Restores(CVD, "CanExecute")]
        public static bool CanExecute<T>(R7C_CVD self, T a_owner) where T : ILogicOwner =>
            NPCDefinitionModule.Component.Components.Has(a_owner.Agent);

        [Restores(CVD, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(R7C_CVD self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        // Adds the outfit definitions to (or removes them from) the agent's visual definition stack, re-sorting it
        // after each change and committing once if anything changed.
        [Restores(CVD, "Execute")]
        public static bool Execute<T>(R7C_CVD self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            NPCDefinitionModule.Component npcC = NPCDefinitionModule.Component.Components.Get(a_owner.Agent);
            a_success = true;
            bool changed = false;
            NPCVisualDefinition_Outfit_BaseSO[] defs = R7C_CVD.__f_m_visualDef(self);
            switch (R7C_CVD.__f_m_operationType(self)) {
                case R7C_CVD.ChangeOperation.ADD_TO_STACK:
                    for (int i = 0; i < defs.Length; i++) {
                        NPCVisualDefinition_Outfit_BaseSO def = defs[i];
                        if (npcC.m_visualDefinitionStack.Contains(def)) continue;
                        npcC.m_visualDefinitionStack.Add(def);
                        npcC.SortVisualStack();
                        changed = true;
                    }
                    break;
                case R7C_CVD.ChangeOperation.REMOVE_FROM_STACK:
                    for (int i = 0; i < defs.Length; i++) {
                        if (!npcC.m_visualDefinitionStack.Remove(defs[i])) continue;
                        npcC.SortVisualStack();
                        changed = true;
                    }
                    break;
                default:
                    return true;
            }
            if (changed) NPCDefinitionModule.Component.Components.Commit(npcC, true);
            if (!a_success) {
                Log.Error((object)("LogicElement_NPCChangeVisualDefinition = " + (a_success ? "True" : "False")), (UnityEngine.Object)null);
            }
            return true;
        }
    }
}
