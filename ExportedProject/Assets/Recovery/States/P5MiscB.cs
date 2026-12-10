using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common;
using Core.Common.Data;
using Core.Conditions;
using Core.Data;
using Core.Equations.Elements;
using Core.Equations.Functions;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Variables.Types;
using Core.Guide;
using Core.Logic;
using Core.Logic.Elements;
using Core.Maintenance.Logic;
using Core.Managers;
using Core.Managers.Common;
using Core.Seeds;
using Core.Sim.Systems;
using Core.UI.PlayerModules;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // par5 "misc" area, part B: Core.GameData (manager guide queries, tickets, seed inventory), Core.Common.Data,
    // Core.Equations, Core.EGO, small logic elements (CloseMenu / WaitForMenu / CleanCell).
    // Generic logic-element bodies were read from the LogicComponent instantiation (Owner +44, Agent +48).
    public static class P5MiscB {
        // ------------------------------------------------------------------ Core.GameData.GameDataManager (guide)

        const string GDM = "Core.GameData.GameDataManager";

        [Restores(GDM, "DEBUG_UnlockGuideEntry")]
        public static bool GDM_DEBUG_UnlockGuideEntry(GameDataManager self, GuideCollection.GuideEntry a_entry) {
            return self.m_guideInstance.Source.Unlock(GuideCollection.GuideEntry.__f_m_id(ref a_entry), ref self.m_guideInstance, true);
        }

        [Restores(GDM, "IsUnlocked")]
        public static bool GDM_IsUnlocked(GameDataManager self, GuideCollection.GuideEntry a_entry) {
            return self.m_guideInstance.Source.IsUnlocked(GuideCollection.GuideEntry.__f_m_id(ref a_entry), ref self.m_guideInstance);
        }

        [Restores(GDM, "GetAllEntries")]
        public static List<GuideCollection.GuideEntry> GDM_GetAllEntries(GameDataManager self) {
            return self.m_guideInstance.Source.m_values;
        }

        [Restores(GDM, "GetKnownCategories")]
        public static List<GuideCategory> GDM_GetKnownCategories(GameDataManager self) {
            return self.m_guideInstance.Source.GetKnownCategories(ref self.m_guideInstance);
        }

        [Restores(GDM, "GetKnownEntries")]
        public static List<GuideCollection.GuideEntry> GDM_GetKnownEntries(GameDataManager self, UID a_currentCategory) {
            return self.m_guideInstance.Source.GetKnownEntries(a_currentCategory, ref self.m_guideInstance);
        }

        [Restores(GDM, "GetUnseenGuideCount")]
        public static int GDM_GetUnseenGuideCount(GameDataManager self, GuideCategory a_category) {
            return self.m_guideInstance.Source.GetUnseenCount(ref self.m_guideInstance, a_category);
        }

        [Restores(GDM, "IsGuideUnseen")]
        public static bool GDM_IsGuideUnseen(GameDataManager self, GuideCollection.GuideEntry a_entry) {
            // inlined GuideCollection.Instance.IsUnseen(a_entry.ID)
            GuideCollection.Instance instance = self.m_guideInstance;
            if (Core.Sandbox.SandboxModeHelper.IsSandboxMode) return false;
            List<UID> unseen = GuideCollection.Instance.__f_m_unseen(instance);
            if (unseen.Count == 0) return false;
            return unseen.Contains(GuideCollection.GuideEntry.__f_m_id(ref a_entry));
        }

        [Restores(GDM, "MarkGuideAsSeen")]
        public static void GDM_MarkGuideAsSeen(GameDataManager self, GuideCollection.GuideEntry a_value) {
            // inlined GuideCollection.Instance.MarkAsSeen(a_value.ID): m_unseen.Remove(id)
            GuideCollection.Instance.__f_m_unseen(self.m_guideInstance).Remove(GuideCollection.GuideEntry.__f_m_id(ref a_value));
        }

        [Restores(GDM, "IsPackageUnlocked")]
        public static bool GDM_IsPackageUnlocked(GameDataManager self, UID a_id) {
            if (self.TechTree == null) {
                if (self.ResearchTree == null) return false;
                return self.ResearchTree.IsEntryUnlocked(a_id);
            }
            return self.TechTree.IsUnlocked(a_id);
        }

        // ------------------------------------------------------------------ Core.GameData.Data.GameData_Tickets

        const string TK = "Core.GameData.Data.GameData_Tickets";

        [Restores(TK, "AddTickets")]
        public static void Tickets_AddTickets(int a_amount) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Tickets>(out GameData_Tickets tickets)) return;
            tickets.Value = tickets.Value + a_amount; // approx: inlined GameData_Currency.get_Value / set_Value (clamp to cap, TriggerOnChanged on change)
        }

        [Restores(TK, "CanAfford")]
        public static bool Tickets_CanAfford(int a_price) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Tickets>(out GameData_Tickets tickets)) return false;
            return GameData_Currency.__f_m_amount(tickets) >= a_price;
        }

        [Restores(TK, "GetValue")]
        public static int Tickets_GetValue() {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Tickets>(out GameData_Tickets tickets)) return 0;
            return GameData_Currency.__f_m_amount(tickets);
        }

        // ------------------------------------------------------------------ Core.GameData.Data.GameData_Inventory_SeedType

        const string SEED = "Core.GameData.Data.GameData_Inventory_SeedType";

        [Restores(SEED, "IsIdentified")]
        public static bool Seed_IsIdentified(GameData_Inventory_SeedType self, SeedType a_seedType) {
            if (!self.IsDiscovered(a_seedType)) return false; // approx: inlined IsDiscovered (m_entries.TryGetValue(a_seedType.GUID, out _))
            if (a_seedType.m_unlockText == null) return true;
            SingletonManager<GameDataManager>.Instance.TryGetData<GameData_ConversationHistory>(out GameData_ConversationHistory history);
            return history.HasSeen(a_seedType.m_unlockText);
        }

        [Restores(SEED, "OnItemDiscoveredInternal")]
        public static void Seed_OnItemDiscoveredInternal(GameData_Inventory_SeedType self, int a_discoveredBy, SeedType a_object, bool a_silent) {
            if (a_object.m_unlockText == null) return;
            Actor keeper = SingletonManager<ActorManager>.Instance.GetFirstActorOfType(GameData_Inventory_SeedType.__f_m_seedKeeper(self));
            if (keeper == null) return;
            DialogueModule.Component dialogueC = DialogueModule.Component.Components.Get(keeper.Id);
            dialogueC.AddDialogue(a_object.m_unlockText);
            DialogueModule.Component.Components.Commit(dialogueC, true);
        }

        [Restores(SEED, "GetQuantity")]
        public static int Seed_GetQuantity(SeedType a_seedType) {
            if (Core.Debugging.DebugOptions.InfiniteSeeds) return 1;
            SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_SeedType>(out GameData_Inventory_SeedType inventory);
            return inventory.GetCount(a_seedType.GUID);
        }

        [Restores(SEED, "OnAddedInternal")]
        public static void Seed_OnAddedInternal(GameData_Inventory_SeedType self, SeedType a_object, int a_amount, bool a_silent) {
            if (a_silent) return;
            GameEvent_Tally.Trigger("COLLECT_ITEM", 1, a_amount, a_object.GUID);
        }

        // ------------------------------------------------------------------ Core.Common.*

        [Restores("Core.Common.Data.GlobalDataCollection/Instance", "RegisterInstance")]
        public static void GlobalData_RegisterInstance(GlobalDataCollection.Instance self, DataInstance a_instance) {
            self.RegisteredInstances[a_instance.RootSource.GUID] = a_instance;
        }

        [Restores("Core.Common.Data.GlobalDataCollection/Instance", "OnDisposeInternal")]
        public static void GlobalData_OnDisposeInternal(GlobalDataCollection.Instance self) {
            self.RegisteredInstances.Clear();
        }

        [Restores("Core.Common.GlobalVars_Sorting", "get_Instance")]
        public static GlobalVars_Sorting GlobalVars_Sorting_get_Instance() {
            if (GlobalVars_Sorting.s_instance == null) GlobalVars_Sorting.s_instance = GlobalVariableManager.Get<GlobalVars_Sorting>();
            return GlobalVars_Sorting.s_instance;
        }

        [Restores("Core.Common.Data.DataSource`1", "get_UIDValidatorCount")]
        public static int DataSource_get_UIDValidatorCount<T>(DataSource<T> self) where T : class, IData {
            return 1;
        }

        // ISerializationCallbackReceiver / OnValidate dispatch to the virtual *Internal methods.
        [Restores("Core.Common.ScriptableObjectWithGUID", "OnBeforeSerialize")]
        public static void SOWithGUID_OnBeforeSerialize(ScriptableObjectWithGUID self) {
            self.OnBeforeSerializeInternal(false);
        }

        [Restores("Core.Common.ScriptableObjectWithGUID", "OnAfterDeserialize")]
        public static void SOWithGUID_OnAfterDeserialize(ScriptableObjectWithGUID self) {
            self.OnAfterDeserializeInternal();
        }

        [Restores("Core.Common.ScriptableObjectWithGUID", "OnValidate")]
        public static void SOWithGUID_OnValidate(ScriptableObjectWithGUID self) {
            self.OnValidateInternal();
        }

        // ------------------------------------------------------------------ Core.Equations.*

        [Restores("Core.Equations.Elements.EquationElementBase", "EvaluateRange")]
        public static float Equation_EvaluateRange(int a_from, int a_to, int a_value) {
            int min = a_from > a_to ? a_to : a_from;
            int max = a_from > a_to ? a_from : a_to;
            float t;
            if (a_value < min) t = 0f;
            else if (a_value >= max) t = 1f;
            else t = (float)(a_value - min + 1) / (float)(max - min + 1);
            if (a_from > a_to) return 1f - t;
            return t;
        }

        [Restores("Core.Equations.Elements.EquationElement_Bool", "Evaluate")]
        public static float EquationBool_Evaluate(EquationElement_Bool self, ConditionElement.StateData a_stateData, bool a_debug) {
            return EquationElement_Bool.__f_m_value(self) ? EquationElement_Bool.__f_m_trueValue(self) : EquationElement_Bool.__f_m_falseValue(self);
        }

        [Restores("Core.Equations.Elements.EquationElement_Tally", "Evaluate")]
        public static float EquationTally_Evaluate(EquationElement_Tally self, ConditionElement.StateData a_stateData, bool a_debug) {
            TallyFunctionSO tallyFunction = EquationElement_Tally.__f_m_tally(self);
            // inlined TallyFunctionSO.GetTally + EquationElementBase.EvaluateRange
            int tally = tallyFunction.m_function != null ? tallyFunction.m_function.GetTally(tallyFunction, a_stateData) : 0;
            return Equation_EvaluateRange(EquationElement_Tally.__f_m_from(self), EquationElement_Tally.__f_m_to(self), tally);
        }

        [Restores("Core.Equations.Functions.TallyFunctionSO", "GetTally")]
        public static int TallyFunction_GetTally(TallyFunctionSO self, ConditionElement.StateData a_stateData) {
            if (self.m_function != null) return self.m_function.GetTally(self, a_stateData);
            return 0;
        }

        [Restores("Core.Equations.Functions.TallyFunctionSO", "IsValid")]
        public static bool TallyFunction_IsValid(TallyFunctionSO self, int a_playerId, int a_actorId) {
            if (self.m_condition == null) return true;
            // inlined ConditionSO.Evaluate(int, int)
            return self.m_condition.Condition.Group.Evaluate(a_playerId, a_actorId);
        }

        [Restores("Core.Equations.Functions.TallyFunctionSO/TallyActor", "GetTally")]
        public static int TallyActor_GetTally(TallyFunctionSO.TallyActor self, TallyFunctionSO a_tallyFunction, ConditionElement.StateData a_stateData) {
            int count = 0;
            foreach (KeyValuePair<int, Actor> pair in SingletonManager<ActorManager>.Instance.m_actors) {
                if (!Enumerable.Contains(TallyFunctionSO.TallyActor.__f_m_actorTypes(self), Actor.__f_m_actorType(pair.Value))) continue;
                if (!a_tallyFunction.IsValid(1, pair.Key)) continue;
                count++;
            }
            return count;
        }

        // ------------------------------------------------------------------ Core.EGO.EGOValueCollection

        [Restores("Core.EGO.EGOValueCollection", "Apply")]
        public static bool EGO_Apply(DataSource<DataSourceValue<int>.Data>.Ref a_ref, out int a_amountApplied) {
            a_amountApplied = 0;
            if (!UID.IsValid(a_ref.CollectionId) || !UID.IsValid(a_ref.ItemId)) return false;
            if (!a_ref.TryResolve(out DataSourceValue<int>.Data data, true)) return false;
            a_amountApplied = data.Value;
            if (a_amountApplied == 0) return false;
            SingletonManager<GameDataManager>.Instance.TryGetData<GameData_EGO>(out GameData_EGO ego);
            ego.Value = GameData_Currency.__f_m_amount(ego) + a_amountApplied;
            return true;
        }

        // ------------------------------------------------------------------ Core.Logic.Elements.LogicElement_CloseMenu

        const string CM = "Core.Logic.Elements.LogicElement_CloseMenu";

        [Restores(CM, "get_ElementEditorDescription")]
        public static string CloseMenu_get_ElementEditorDescription(LogicElement_CloseMenu self) {
            return LogicElement_CloseMenu.__f_m_menuType(self).ToString();
        }

        [Restores(CM, "CanExecute")]
        public static bool CloseMenu_CanExecute<T>(LogicElement_CloseMenu self, T a_owner) where T : ILogicOwner {
            if (LogicElement_CloseMenu.__f_m_ignoreCanExecute(self)) return true;
            return IUIStack.IsActive(LogicElement_CloseMenu.__f_m_menuType(self).Type, a_owner.Agent, false);
        }

        [Restores(CM, "Execute")]
        public static bool CloseMenu_Execute<T>(LogicElement_CloseMenu self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            IUIStack.Close(LogicElement_CloseMenu.__f_m_menuType(self).Type, a_owner.Agent);
            a_success = true;
            return true;
        }

        // ------------------------------------------------------------------ Core.Logic.LogicElement_WaitForMenu

        const string WM = "Core.Logic.LogicElement_WaitForMenu";

        [Restores(WM, ".ctor")]
        public static void WaitForMenu_ctor(LogicElement_WaitForMenu self) {
            LogicElement_WaitForMenu.__f_m_customTarget(self) = new VariableActor.Ref();
        }

        [Restores(WM, "get_ElementEditorDescription")]
        public static string WaitForMenu_get_ElementEditorDescription(LogicElement_WaitForMenu self) {
            return LogicElement_WaitForMenu.__f_m_menuType(self).ToString();
        }

        [Restores(WM, "CanExecute")]
        public static bool WaitForMenu_CanExecute<T>(LogicElement_WaitForMenu self, T a_owner) where T : ILogicOwner {
            return true;
        }

        [Restores(WM, "GetTargetId")]
        public static int WaitForMenu_GetTargetId<T>(LogicElement_WaitForMenu self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_WaitForMenu.__f_m_customTarget(self).GetValue(a_owner);
            if (target > 0) return target;
            return a_owner.Owner;
        }

        [Restores(WM, "Execute")]
        public static bool WaitForMenu_Execute<T>(LogicElement_WaitForMenu self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            a_success = true;
            int player = a_owner.Agent;
            // inlined GetTargetId
            int target = LogicElement_WaitForMenu.__f_m_customTarget(self).GetValue(a_owner);
            if (target <= 0) target = a_owner.Owner;
            return !IUIStack.IsActive(LogicElement_WaitForMenu.__f_m_menuType(self).Type, player, target, true);
        }

        // ------------------------------------------------------------------ Core.Maintenance.Logic.LogicElement_CleanCell

        const string CC = "Core.Maintenance.Logic.LogicElement_CleanCell";

        [Restores(CC, ".ctor")]
        public static void CleanCell_ctor(LogicElement_CleanCell self) {
            LogicElement_CleanCell.__f_m_targetPosition(self) = new VariableLevelPosition.Ref();
            LogicElement_CleanCell.__f_m_targetCellIndex(self) = new VariableInt.Ref();
        }

        [Restores(CC, "CanExecute")]
        public static bool CleanCell_CanExecute<T>(LogicElement_CleanCell self, T a_owner) where T : ILogicOwner {
            return true;
        }

        [Restores(CC, "Execute")]
        public static bool CleanCell_Execute<T>(LogicElement_CleanCell self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            LevelPosition position = LogicElement_CleanCell.__f_m_targetPosition(self).GetValue(a_owner);
            int cellIndex = LogicElement_CleanCell.__f_m_targetCellIndex(self).GetValue(a_owner);
            MaintenanceSystem.Instance.CleanCell(LevelPosition.__f_m_level(ref position), cellIndex);
            a_success = true;
            return true;
        }
    }
}
