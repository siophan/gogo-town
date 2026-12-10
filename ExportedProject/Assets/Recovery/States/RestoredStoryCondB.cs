using System;
using Core.Actors;
using Core.Actors.Types;
using Core.Events;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Story;
using Core.Story.Elements.Conditions;
using Core.TechTree;
using Core.Utils;
using AnyPkg = Core.Story.Elements.Conditions.StoryElement_Condition_OnAnyPackagePurchase;
using Pkg = Core.Story.Elements.Conditions.StoryElement_Condition_OnPackagePurchase;
using Dlg = Core.Story.Elements.Conditions.StoryElement_Condition_WaitForDialogue;
using Cons = Core.Story.Elements.Conditions.StoryElement_Condition_WaitForConstructionState;
using LogicOwner = Core.Story.Elements.Conditions.StoryElement_Condition_WaitForLogicOnOwner;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryElement_Condition_{OnAnyPackagePurchase,OnPackagePurchase,
    // WaitForDialogue,WaitForConstructionState,WaitForLogicOnOwner}*.txt.
    // Story conditions derived directly from StoryElement_Condition<T> (own ExecuteInternal / CleanInternal).
    public static class RestoredStoryCondB
    {
        const string NS = "Core.Story.Elements.Conditions.";
        const string TECHTREE_PACKAGE_UNLOCKED = "TECHTREE_PACKAGE_UNLOCKED";

        // ---- OnAnyPackagePurchase ----
        const string ANY = NS + "StoryElement_Condition_OnAnyPackagePurchase";

        [Restores(ANY, "ExecuteInternal")]
        public static void AnyPkg_ExecuteInternal(AnyPkg self, StoryExecutor a_executor, AnyPkg.ElementData a_data)
        {
            if (self.IsUnlocked())
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            // ElementData.Listen inlined natively
            a_data.Listen(self);
        }

        [Restores(ANY, "CleanInternal")]
        public static void AnyPkg_CleanInternal(AnyPkg self, StoryExecutor a_executor, AnyPkg.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(ANY, "IsUnlocked")]
        public static bool AnyPkg_IsUnlocked(AnyPkg self)
        {
            // GameDataManager.TryGetTechTree inlined natively
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null)
                throw new Exception("StoryElement_Condition_OnAnyPackagePurchase can only be used if tech tree is active");
            bool all = true;
            foreach (TechTreePackageRef packageRef in AnyPkg.__f_m_techTreePackageRef(self))
            {
                bool unlocked = techTree.IsUnlocked(packageRef.PackageSO);
                all &= unlocked;
                if (unlocked && AnyPkg.__f_m_mode(self) == AnyPkg.EMode.Any)
                    return true;
            }
            return AnyPkg.__f_m_mode(self) == AnyPkg.EMode.All && all;
        }

        [Restores(ANY, ".ctor")]
        public static void AnyPkg_Ctor(AnyPkg self) { }

        [Restores(ANY + "/ElementData", "Listen")]
        public static void AnyPkgData_Listen(AnyPkg.ElementData self, AnyPkg a_source)
        {
            AnyPkg.ElementData.__f_m_isListening(self) = true;
            AnyPkg.ElementData.__f_m_source(self) = a_source;
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TECHTREE_PACKAGE_UNLOCKED, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnPackageUnlocked));
        }

        [Restores(ANY + "/ElementData", "OnPackageUnlocked")]
        public static void AnyPkgData_OnPackageUnlocked(AnyPkg.ElementData self, UID a_eventid, GameEvent_Tally a_data)
        {
            // IsValidEvent inlined natively
            if (!self.IsValidEvent(a_data)) return;
            if (AnyPkg.ElementData.__f_m_source(self).IsUnlocked())
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(ANY + "/ElementData", "IsValidEvent")]
        public static bool AnyPkgData_IsValidEvent(AnyPkg.ElementData self, GameEvent_Tally a_tally)
        {
            foreach (TechTreePackageRef packageRef in AnyPkg.__f_m_techTreePackageRef(AnyPkg.ElementData.__f_m_source(self)))
            {
                if (a_tally.Source == packageRef.PackageSO)
                    return true;
            }
            return false;
        }

        [Restores(ANY + "/ElementData", "StopListen")]
        public static void AnyPkgData_StopListen(AnyPkg.ElementData self)
        {
            if (!AnyPkg.ElementData.__f_m_isListening(self)) return;
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TECHTREE_PACKAGE_UNLOCKED, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnPackageUnlocked));
        }

        [Restores(ANY + "/ElementData", ".ctor")]
        public static void AnyPkgData_Ctor(AnyPkg.ElementData self) { }

        // ---- OnPackagePurchase ----
        const string PKG = NS + "StoryElement_Condition_OnPackagePurchase";

        [Restores(PKG, "ExecuteInternal")]
        public static void Pkg_ExecuteInternal(Pkg self, StoryExecutor a_executor, Pkg.ElementData a_data)
        {
            // GameDataManager.TryGetTechTree inlined natively
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null)
                throw new Exception("StoryElement_Condition_OnPackagePurchase can only be used if tech tree is active");
            if (techTree.IsUnlocked(Pkg.__f_m_techTreePackageRef(self).PackageSO))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            // ElementData.Listen inlined natively
            a_data.Listen(self);
        }

        [Restores(PKG, "CleanInternal")]
        public static void Pkg_CleanInternal(Pkg self, StoryExecutor a_executor, Pkg.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(PKG, ".ctor")]
        public static void Pkg_Ctor(Pkg self) { }

        [Restores(PKG + "/ElementData", "Listen")]
        public static void PkgData_Listen(Pkg.ElementData self, Pkg a_source)
        {
            Pkg.ElementData.__f_m_isListening(self) = true;
            Pkg.ElementData.__f_m_source(self) = a_source;
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TECHTREE_PACKAGE_UNLOCKED, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnPackageUnlocked));
        }

        [Restores(PKG + "/ElementData", "OnPackageUnlocked")]
        public static void PkgData_OnPackageUnlocked(Pkg.ElementData self, UID a_eventid, GameEvent_Tally a_data)
        {
            if (a_data.Source == Pkg.__f_m_techTreePackageRef(Pkg.ElementData.__f_m_source(self)).PackageSO)
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(PKG + "/ElementData", "StopListen")]
        public static void PkgData_StopListen(Pkg.ElementData self)
        {
            if (!Pkg.ElementData.__f_m_isListening(self)) return;
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TECHTREE_PACKAGE_UNLOCKED, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnPackageUnlocked));
        }

        [Restores(PKG + "/ElementData", ".ctor")]
        public static void PkgData_Ctor(Pkg.ElementData self) { }

        // ---- WaitForDialogue ----
        const string DLG = NS + "StoryElement_Condition_WaitForDialogue";

        [Restores(DLG, "Check")]
        public static bool Dlg_Check(Dlg self, StoryExecutor a_executor)
        {
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ConversationHistory history);
            StoryAgentActorType targetActor = Dlg.__f_m_targetActor(self);
            if (targetActor != null)
                return history.HasSeen(Dlg.__f_m_dialogue(self), targetActor);
            return history.HasSeen(Dlg.__f_m_dialogue(self), a_executor.TargetActor);
        }

        [Restores(DLG, "ExecuteInternal")]
        public static void Dlg_ExecuteInternal(Dlg self, StoryExecutor a_executor, Dlg.ElementData a_data)
        {
            if (self.Check(a_executor))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            a_data.Listen(a_executor, self);
        }

        [Restores(DLG, "CleanInternal")]
        public static void Dlg_CleanInternal(Dlg self, StoryExecutor a_executor, Dlg.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(DLG, "get_ElementEditorDescription")]
        public static string Dlg_get_ElementEditorDescription(Dlg self)
        {
            DialogueSO dialogue = Dlg.__f_m_dialogue(self);
            string dialogueName = dialogue != null ? Dlg.__f_m_dialogue(self).name : "Any Dialogue";
            StoryAgentActorType actor = Dlg.__f_m_targetActor(self);
            string actorName = actor != null ? Dlg.__f_m_targetActor(self).name : "Story Actor";
            return "Wait for " + dialogueName + " from " + actorName;
        }

        [Restores(DLG, ".ctor")]
        public static void Dlg_Ctor(Dlg self) { }

        [Restores(DLG + "/ElementData", "Listen")]
        public static void DlgData_Listen(Dlg.ElementData self, StoryExecutor a_executor, Dlg a_source)
        {
            self.Source = a_source;
            self.Executor = a_executor;
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ConversationHistory history);
            history.OnConversationSeen.AddListener(new Action<GameData_ConversationHistory.Conversation>(self.HandleOnConversationSeen));
            self.IsListening = true;
        }

        [Restores(DLG + "/ElementData", "StopListen")]
        public static void DlgData_StopListen(Dlg.ElementData self)
        {
            if (!self.IsListening) return;
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ConversationHistory history);
            history.OnConversationSeen.RemoveListener(new Action<GameData_ConversationHistory.Conversation>(self.HandleOnConversationSeen));
            self.IsListening = false;
        }

        [Restores(DLG + "/ElementData", "HandleOnConversationSeen")]
        public static void DlgData_HandleOnConversationSeen(Dlg.ElementData self, GameData_ConversationHistory.Conversation a_conversation)
        {
            if (self.Source.Check(self.Executor))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(DLG + "/ElementData", ".ctor")]
        public static void DlgData_Ctor(Dlg.ElementData self) { }

        // ---- WaitForConstructionState ----
        const string CONS = NS + "StoryElement_Condition_WaitForConstructionState";

        [Restores(CONS, "ExecuteInternal")]
        public static void Cons_ExecuteInternal(Cons self, StoryExecutor a_executor, Cons.ElementData a_data)
        {
            int target = Cons.__f_m_target(self).GetValue(a_executor.Blackboard);
            a_data.Listen(self, target);
        }

        [Restores(CONS, "CleanInternal")]
        public static void Cons_CleanInternal(Cons self, StoryExecutor a_executor, Cons.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(CONS, "get_ElementEditorDescription")]
        public static string Cons_get_ElementEditorDescription(Cons self)
        {
            return string.Format("{0}", Cons.__f_m_state(self));
        }

        [Restores(CONS, ".ctor")]
        public static void Cons_Ctor(Cons self)
        {
            Cons.__f_m_target(self) = new VariableActor.Ref();
        }

        [Restores(CONS + "/ElementData", "Listen")]
        public static void ConsData_Listen(Cons.ElementData self, Cons a_source, int a_target)
        {
            Cons.ElementData.__f_m_source(self) = a_source;
            Cons.ElementData.__f_m_target(self) = a_target;
            if (!ConstructionActorType.Component.Components.TryGet(a_target, out ConstructionActorType.Component component))
                throw new Exception(string.Format("Unable to bind construction events to {0}.  Is missing ConstructionActorType", a_target));
            // IsTrue inlined natively
            if (component.State >= Cons.__f_m_state(Cons.ElementData.__f_m_source(self)))
            {
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
                return;
            }
            Cons.ElementData.__f_m_listening(self) = true;
            ComponentManager.Instance.Events.AddEventListener<ConstructionActorType.Component>(
                Cons.ElementData.__f_m_target(self), new ComponentManagerEvents.ComponentEvents.Delegate(self.OnEvent));
        }

        [Restores(CONS + "/ElementData", "IsTrue")]
        public static bool ConsData_IsTrue(Cons.ElementData self, ConstructionActorType.Component.EState a_state)
        {
            return a_state >= Cons.__f_m_state(Cons.ElementData.__f_m_source(self));
        }

        [Restores(CONS + "/ElementData", "OnEvent")]
        public static void ConsData_OnEvent(Cons.ElementData self, int a_actorId)
        {
            ConstructionActorType.Component component = ConstructionActorType.Component.Components.Get(a_actorId);
            // IsTrue inlined natively
            if (component.State >= Cons.__f_m_state(Cons.ElementData.__f_m_source(self)))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(CONS + "/ElementData", "StopListen")]
        public static void ConsData_StopListen(Cons.ElementData self)
        {
            if (!Cons.ElementData.__f_m_listening(self)) return;
            ComponentManager.Instance.Events.RemoveEventListener<ConstructionActorType.Component>(
                Cons.ElementData.__f_m_target(self), new ComponentManagerEvents.ComponentEvents.Delegate(self.OnEvent));
        }

        [Restores(CONS + "/ElementData", ".ctor")]
        public static void ConsData_Ctor(Cons.ElementData self) { }

        // ---- WaitForLogicOnOwner ----
        const string LOO = NS + "StoryElement_Condition_WaitForLogicOnOwner";

        [Restores(LOO, "ExecuteInternal")]
        public static void Logic_ExecuteInternal(LogicOwner self, StoryExecutor a_executor, LogicOwner.ElementData a_data)
        {
            int target = LogicOwner.__f_m_target(self).GetValue(a_executor.Blackboard);
            // ElementData.Listen inlined natively
            a_data.Listen(self, target);
        }

        [Restores(LOO, "CleanInternal")]
        public static void Logic_CleanInternal(LogicOwner self, StoryExecutor a_executor, LogicOwner.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(LOO, ".ctor")]
        public static void Logic_Ctor(LogicOwner self)
        {
            LogicOwner.__f_m_target(self) = new VariableActor.Ref();
        }

        [Restores(LOO + "/ElementData", "Listen")]
        public static void LogicData_Listen(LogicOwner.ElementData self, LogicOwner a_source, int a_target)
        {
            LogicOwner.ElementData.__f_m_source(self) = a_source;
            LogicOwner.ElementData.__f_m_listening(self) = true;
            LogicOwner.ElementData.__f_m_target(self) = a_target;
            GlobalEvents.OnLogicComplete.AddListener(new Action<int, int, int, LogicGroup>(self.OnEvent));
        }

        [Restores(LOO + "/ElementData", "OnEvent")]
        public static void LogicData_OnEvent(LogicOwner.ElementData self, int a_logicId, int a_agentId, int a_ownerId, LogicGroup a_logicGroup)
        {
            LogicOwner source = LogicOwner.ElementData.__f_m_source(self);
            if (LogicOwner.__f_m_logicGroup(source) != a_logicGroup) return;
            switch (LogicOwner.__f_m_type(LogicOwner.ElementData.__f_m_source(self)))
            {
                case LogicOwner.EType.Agent:
                    if (LogicOwner.ElementData.__f_m_target(self) != a_agentId) return;
                    break;
                case LogicOwner.EType.Owner:
                    if (LogicOwner.ElementData.__f_m_target(self) != a_ownerId) return;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(LOO + "/ElementData", "StopListen")]
        public static void LogicData_StopListen(LogicOwner.ElementData self)
        {
            if (!LogicOwner.ElementData.__f_m_listening(self)) return;
            GlobalEvents.OnLogicComplete.RemoveListener(new Action<int, int, int, LogicGroup>(self.OnEvent));
        }

        [Restores(LOO + "/ElementData", ".ctor")]
        public static void LogicData_Ctor(LogicOwner.ElementData self) { }
    }
}
