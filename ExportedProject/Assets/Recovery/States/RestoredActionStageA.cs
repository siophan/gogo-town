using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.ActionStage.Positions;
using Core.Actors.Modules;
using Core.Commands;
using Core.Data;
using Core.GameLogic;
using Core.Serialization;
using UnityEngine;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;

namespace GGT.Recovery.States {
    // Core.Actors.ActionStage: the stage actor type, its ECS component and the performer structs, translated from native
    // code (objdump + ISIL).
    public static class RestoredActionStageA {
        const string AT = "Core.Actors.ActionStage.ActionStageActorType";
        const string COMP = "Core.Actors.ActionStage.ActionStageActorType/Component";
        const string PERF = "Core.Actors.ActionStage.ActionStagePerformer";
        const string POT = "Core.Actors.ActionStage.ActionStagePotentialPerformer";
        const string INJ = "Core.Actors.Modules.IActionsModuleInjector.";

        // ================================================================ ActionStageActorType

        [Restores(AT, ".ctor")]
        public static void ActorType_Ctor(ActionStageActorType self) {
            // ActorType field initialisers (inlined into this ctor natively) and ZoomLevel.
            self.ZoomLevel = 0.25f;
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = (ActorType.VisiblityPriority)1;
        }

        [Restores(AT, "get_Components")]
        public static ComponentCollection<StageC> ActorType_get_Components() => StageC.Components;

        [Restores(AT, "get_DefaultModules")]
        public static Type[] ActorType_get_DefaultModules(ActionStageActorType self) =>
            new Type[] { typeof(PositionModule), typeof(RotationModule), typeof(FootprintModule), typeof(IconModule) };

        [Restores(AT, "get_Pivot")]
        public static Vector2 ActorType_get_Pivot(ActionStageActorType self) => Vector2.zero;

        [Restores(AT, "get_PingOnTrigger")]
        public static bool ActorType_get_PingOnTrigger(ActionStageActorType self) => false;

        [Restores(AT, "get_FeelingsSprite")]
        public static Sprite ActorType_get_FeelingsSprite(ActionStageActorType self) => null;

        [Restores(AT, INJ + "ShouldInjectActions")]
        public static bool ActorType_ShouldInjectActions(ActionStageActorType self, Actor a_actor) {
            if (!self.m_addJoinAction && !self.m_addCancelAction && !self.m_addBeginAction) return false;
            return !self.HasModule(typeof(ActionsModule));
        }

        // A fresh ActionsModule holding the global join / cancel / begin stage actions the type asks for.
        [Restores(AT, INJ + "InitialiseActionsComponent")]
        public static ActionsModule.Component ActorType_InitialiseActionsComponent(ActionStageActorType self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            var actions = new List<ActionsModule.ActionDefinition>();
            if (self.m_addJoinAction) actions.Add(logic.ActionStage_Join);
            if (self.m_addCancelAction) actions.Add(logic.ActionStage_Cancel);
            if (self.m_addBeginAction) actions.Add(logic.ActionStage_Begin);
            module.SetActions(actions);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave the type an explicit (empty) copy of the interface default method; native has none, so the
        // default implementation applies (same forward as ItemActorType / TreasureDisplayModule).
        [Restores(AT, INJ + "TryAddActionsComponent")]
        public static void ActorType_TryAddActionsComponent(ActionStageActorType self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        // Native does not call base.InitInternal.
        [Restores(AT, "InitInternal")]
        public static void ActorType_InitInternal(ActionStageActorType self, Actor a_actor) =>
            StageC.Components.Add(a_actor.Id, new StageC { Source = self }, false, false);

        [Restores(AT, "Trigger")]
        public static void ActorType_Trigger(ActionStageActorType self, int a_actorId) => CMD_ActionStageRequest.Run(a_actorId, self);

        // Not while the emote is locked; agents without an action map always can, otherwise only while their default
        // action map is the active one.
        [Restores(AT, "CanPerform")]
        public static bool ActorType_CanPerform(ActionStageActorType self, int a_agent) {
            if (EmoteProviderModule.Component.EmoteIsLocked(self)) return false;
            // approx: native reads ActionMapModule.Components (same object as the component's static collection).
            if (!ActionMapModule.Component.Components.TryGet(a_agent, out ActionMapModule.Component mapC)) return true;
            return ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map == mapC.Source.ActionMap;
        }

        // ================================================================ ActionStageActorType.Component

        [Restores(COMP, "Add")]
        public static void Comp_Add(ref StageC self, int a_actorId, bool a_replaceIfExists) =>
            StageC.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(COMP, "Commit")]
        public static void Comp_Commit(ref StageC self, bool a_triggerChangeEvent) => StageC.Components.Commit(self, a_triggerChangeEvent);

        [Restores(COMP, "TryGetInChildren")]
        public static bool Comp_TryGetInChildren(ref StageC self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = StageC.Components.TryGetInChildren(a_parentId, out StageC child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(COMP, "Dispose")]
        public static void Comp_Dispose(ref StageC self) => self.Commit(true);

        [Restores(COMP, "Serialize")]
        public static void Comp_Serialize(ref StageC self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(COMP, "SerializeChild")]
        public static void Comp_SerializeChild(ref StageC self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.StagePhase, StageC.EStagePhase.NONE);
            a_serializer.AddChildList(14, ref self.Performers, new List<ActionStagePerformer>());
            a_serializer.AddInt(14, ref self.Owner, 0);
            if (!a_serializer.IsNetworking) a_serializer.AddChildList(14, ref self.PotentialPerformers, new List<ActionStagePotentialPerformer>());
            if (!a_serializer.IsNetworking) a_serializer.AddInt(14, ref self.LastAttractTime, 0);
            if (Serializer.__f_m_isReading(a_serializer)) self.CalculateCounts(true);
        }

        [Restores(COMP, "SetDefaultValues")]
        public static void Comp_SetDefaultValues(ref StageC self) { }

        [Restores(COMP, "get_ActiveAndPotentialNPCCount")]
        public static int Comp_get_ActiveAndPotentialNPCCount(ref StageC self) =>
            (self.PotentialPerformers?.Count + self.NPCCount) ?? self.NPCCount;

        [Restores(COMP, "GetPerformerIds")]
        public static void Comp_GetPerformerIds(ref StageC self, ref List<int> a_list) {
            foreach (ActionStagePerformer performer in self.Performers) a_list.Add(performer.ActorId);
        }

        [Restores(COMP, "AddParticipant")]
        public static void Comp_AddParticipant(int a_ownerId, int a_agentId) {
            if (!StageC.Components.TryGet(a_ownerId, out StageC stageC)) return;
            if (!ActionStageHelper.TryAddPerformer(ref stageC, a_agentId)) return;
            if (stageC.Owner <= 0) stageC.Owner = a_agentId;
            stageC.CalculateCounts(false);
            stageC.Commit(true);
        }

        // Players are actor ids 1..4. The participants are re-arranged when the total changed and a player takes part.
        [Restores(COMP, "CalculateCounts")]
        public static void Comp_CalculateCounts(ref StageC self, bool a_dontArrangeParticipants) {
            int previousTotal = self.NPCCount + self.PlayerCount;
            self.PlayerCount = 0;
            self.NPCCount = 0;
            foreach (ActionStagePerformer performer in self.Performers) {
                if ((uint)(performer.ActorId - 1) <= 3u) self.PlayerCount++;
                else self.NPCCount++;
            }
            if (a_dontArrangeParticipants) return;
            if (self.PlayerCount <= 0) return;
            if (previousTotal == self.NPCCount + self.PlayerCount) return;
            ActionStageHelper.RearrangeParticipants(self);
        }

        [Restores(COMP, "SetPerformerData")]
        public static void Comp_SetPerformerData(ref StageC self, int a_actorId, int a_key, int a_value) {
            for (int i = 0; i < self.Performers.Count; i++) {
                ActionStagePerformer performer = self.Performers[i];
                if (performer.ActorId != a_actorId) continue;
                performer.Set(a_key, a_value);
                self.Performers[i] = performer;
                return;
            }
        }

        [Restores(COMP, "ClearPerformerData")]
        public static void Comp_ClearPerformerData(ref StageC self, int a_actorId) {
            int count = self.Performers.Count;
            for (int i = 0; i < count; i++) {
                ActionStagePerformer performer = self.Performers[i];
                if (performer.ActorId != a_actorId) continue;
                performer.Clear();
                self.Performers[i] = performer;
                return;
            }
        }

        [Restores(COMP, "IsOwner")]
        public static bool Comp_IsOwner(int a_actorId, int a_targetId) =>
            StageC.Components.TryGet(a_actorId, out StageC stageC) && stageC.Owner == a_targetId;

        // ================================================================ ActionStagePerformer

        [Restores(PERF, ".ctor")]
        public static void Perf_Ctor(ref ActionStagePerformer self, int a_actorId) {
            self.ActorId = a_actorId;
            self.Phase = ActionStagePerformer.EPerformerPhase.NONE;
            self.ExitReason = ActionStagePerformer.EExitReason.NONE;
            ActionStagePerformer.__f_m_intVariables(ref self) = new Dictionary<int, int>();
        }

        [Restores(PERF, "Serialize")]
        public static void Perf_Serialize(ref ActionStagePerformer self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Native caches the delegate in <>c.<>9__1_0 (<SerializeChild>b__1_0).
        static readonly Serializer.ActionRefT<int, int> s_serializeIntVariable = (ref int a_key, ref int a_value, Serializer a_serializer1) => {
            a_serializer1.AddInt(14, ref a_key, 0);
            a_serializer1.AddInt(14, ref a_value, 0);
        };

        [Restores(PERF, "SerializeChild")]
        public static void Perf_SerializeChild(ref ActionStagePerformer self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.ActorId, 0);
            a_serializer.AddEnum(14, ref self.Phase, ActionStagePerformer.EPerformerPhase.NONE);
            a_serializer.AddEnum(14, ref self.ExitReason, ActionStagePerformer.EExitReason.NONE);
            a_serializer.AddDictionary(14, ref ActionStagePerformer.__f_m_intVariables(ref self), new Dictionary<int, int>(), s_serializeIntVariable);
        }

        [Restores(PERF, "get_IsExiting")]
        public static bool Perf_get_IsExiting(ref ActionStagePerformer self) =>
            self.Phase == ActionStagePerformer.EPerformerPhase.Exit || self.Phase == ActionStagePerformer.EPerformerPhase.Exiting;

        [Restores(PERF, "Set")]
        public static void Perf_Set(ref ActionStagePerformer self, int a_key, int a_value) =>
            ActionStagePerformer.__f_m_intVariables(ref self)[a_key] = a_value;

        [Restores(PERF, "Get")]
        public static int Perf_Get(ref ActionStagePerformer self, int a_key, int a_default) =>
            ActionStagePerformer.__f_m_intVariables(ref self).GetValueOrDefault(a_key, a_default);

        [Restores(PERF, "Clear")]
        public static void Perf_Clear(ref ActionStagePerformer self) => ActionStagePerformer.__f_m_intVariables(ref self).Clear();

        // TryGetValue inlined; a stored -1 counts as unset.
        [Restores(PERF, "Has")]
        public static bool Perf_Has(ref ActionStagePerformer self, int a_key) =>
            ActionStagePerformer.__f_m_intVariables(ref self).TryGetValue(a_key, out int value) && value != -1;

        // ================================================================ ActionStagePotentialPerformer

        [Restores(POT, "Serialize")]
        public static void Pot_Serialize(ref ActionStagePotentialPerformer self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(POT, "SerializeChild")]
        public static void Pot_SerializeChild(ref ActionStagePotentialPerformer self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.ActorId, 0);
            a_serializer.AddInt(14, ref self.SpeedHandle, 0);
        }

        // ================================================================ ActionStagePosition

        // The 2D placement on the ground plane (x, z) with y = 0.
        [Restores("Core.Actors.ActionStage.ActionStagePosition", "GetPosition3")]
        public static void Position_GetPosition3(ActionStagePosition self, int a_index, int a_totalParticipants, Vector3 a_sourcePosition,
            Vector3 a_sourceHeading, out Vector3 a_position, out Vector3 a_heading) {
            self.GetPosition(a_index, a_totalParticipants, new Vector2(a_sourcePosition.x, a_sourcePosition.z),
                new Vector2(a_sourceHeading.x, a_sourceHeading.z), out Vector2 position, out Vector2 heading);
            a_position = new Vector3(position.x, 0f, position.y);
            a_heading = new Vector3(heading.x, 0f, heading.y);
        }

        [Restores("Core.Actors.ActionStage.ActionStagePosition", ".ctor")]
        public static void Position_Ctor(ActionStagePosition self) { }

        [Restores("Core.Actors.ActionStage.ActionArchetype_Emote", ".ctor")]
        public static void ArchetypeEmote_Ctor(ActionArchetype_Emote self) { }
    }
}
