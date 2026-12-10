using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Components;
using Core.Actors.Types;
using Core.Actors.Wander;
using Core.Audio;
using Core.Cinematics;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Managers.Common;
using Core.NPC;
using Core.Player;
using Core.Pooling;
using Core.Recipes;
using Core.RuntimeData;
using Core.Sim.Systems;
using Core.Story;
using Core.Story.Elements.Triggers;
using Core.UI.Prompts;
using Core.Utils;
using UnityEngine;
using CommonData = Core.Story.StoryElementBase.CommonData;
using FlagData = Core.Common.Data.DataSourceValue<Core.Story.GameFlagCollection.GameFlag>.Data;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Story trigger elements A..G (Core.Story.Elements.Triggers.StoryElement_Trigger_[A-G]*).
    // Native evidence: Recovery/isil-annotated/StoryElement_Trigger_*.txt (+ _NestedType_ElementData).
    // The ElementData Listen/StopListen helpers call StoryManager.TryGetStoryExecutor + StoryExecutor.GetElement and discard
    // the result natively (a stripped log); the calls are kept for faithfulness.
    public static class RestoredStoryTrigA
    {
        const string NS = "Core.Story.Elements.Triggers.";
        const string ADDNPC = NS + "StoryElement_Trigger_AddNPCToTown";
        const string ADDPROP = NS + "StoryElement_Trigger_AddPropToInventory";
        const string ASSIGN = NS + "StoryElement_Trigger_AssignToBuilding";
        const string BLOCK = NS + "StoryElement_Trigger_BlockManage";
        const string CIN = NS + "StoryElement_Trigger_Cinematic";
        const string CIND = NS + "StoryElement_Trigger_Cinematic/ElementData";
        const string CDLG = NS + "StoryElement_Trigger_CinematicDialogue";
        const string CDLGD = NS + "StoryElement_Trigger_CinematicDialogue/ElementData";
        const string LEADER = NS + "StoryElement_Trigger_CompleteLeaderboardChallenge";
        const string DESTROY = NS + "StoryElement_Trigger_DestroyActor";
        const string DISABLE = NS + "StoryElement_Trigger_DisableActions";
        const string DYN = NS + "StoryElement_Trigger_DynamicCinematic";
        const string DYND = NS + "StoryElement_Trigger_DynamicCinematic/ElementData";
        const string TRANS = NS + "StoryElement_Trigger_EnableTransition";
        const string ENDTUT = NS + "StoryElement_Trigger_EndTutorial";
        const string FLAG = NS + "StoryElement_Trigger_GameFlag";
        const string FLAGS = NS + "StoryElement_Trigger_GameFlags";
        const string COINS = NS + "StoryElement_Trigger_GiveCoins";

        // ---------------- GameFlag ----------------

        [Restores(FLAG, ".ctor")]
        public static void GameFlag_Ctor(StoryElement_Trigger_GameFlag self)
        {
            StoryElement_Trigger_GameFlag.__f_m_value(self) = true;
        }

        [Restores(FLAG, "Apply")]
        public static bool GameFlag_Apply(StoryElement_Trigger_GameFlag self, StoryExecutor a_executor)
        {
            StoryManager.Instance.SetFlag(StoryElement_Trigger_GameFlag.__f_m_gameFlag(self), StoryElement_Trigger_GameFlag.__f_m_value(self));
            return true;
        }

        [Restores(FLAG, "Revert")]
        public static void GameFlag_Revert(StoryElement_Trigger_GameFlag self, StoryExecutor a_executor)
        {
            StoryManager.Instance.SetFlag(StoryElement_Trigger_GameFlag.__f_m_gameFlag(self), !StoryElement_Trigger_GameFlag.__f_m_value(self));
        }

        [Restores(FLAG, "get_ElementEditorDescription")]
        public static string GameFlag_get_ElementEditorDescription(StoryElement_Trigger_GameFlag self)
        {
            return string.Format("Set {0} to {1}", StoryElement_Trigger_GameFlag.__f_m_gameFlag(self).Name, StoryElement_Trigger_GameFlag.__f_m_value(self));
        }

        // ---------------- GameFlags ----------------

        [Restores(FLAGS, ".ctor")]
        public static void GameFlags_Ctor(StoryElement_Trigger_GameFlags self) { }

        // native: StoryManager.SetFlag(Ref, bool) inlined (TryResolve against Collection.m_gameFlagCollection, then SetFlag(ID, v))
        [Restores(FLAGS, "Apply")]
        public static bool GameFlags_Apply(StoryElement_Trigger_GameFlags self, StoryExecutor a_executor)
        {
            StoryElement_Trigger_GameFlags.FlagValue[] flags = StoryElement_Trigger_GameFlags.__f_m_flags(self);
            for (int i = 0; i < flags.Length; i++)
            {
                StoryElement_Trigger_GameFlags.FlagValue flag = flags[i];
                StoryManager sm = StoryManager.Instance;
                bool value = flag.Value;
                if (flag.Flag.TryResolve(sm.Collection.m_gameFlagCollection, out FlagData data))
                    sm.SetFlag(data.ID, value);
            }
            return true;
        }

        [Restores(FLAGS, "Revert")]
        public static void GameFlags_Revert(StoryElement_Trigger_GameFlags self, StoryExecutor a_executor)
        {
            StoryElement_Trigger_GameFlags.FlagValue[] flags = StoryElement_Trigger_GameFlags.__f_m_flags(self);
            for (int i = 0; i < flags.Length; i++)
            {
                StoryElement_Trigger_GameFlags.FlagValue flag = flags[i];
                StoryManager sm = StoryManager.Instance;
                bool value = flag.Value;
                if (flag.Flag.TryResolve(sm.Collection.m_gameFlagCollection, out FlagData data))
                    sm.SetFlag(data.ID, !value);
            }
        }

        [Restores(FLAGS, "get_ElementEditorDescription")]
        public static string GameFlags_get_ElementEditorDescription(StoryElement_Trigger_GameFlags self)
        {
            using (StringBuilderPool.Get(out StringBuilder builder))
            {
                builder.Append("Set: ");
                for (int i = 0; i < StoryElement_Trigger_GameFlags.__f_m_flags(self).Length; i++)
                {
                    StoryElement_Trigger_GameFlags.FlagValue flag = StoryElement_Trigger_GameFlags.__f_m_flags(self)[i];
                    builder.Append(string.Format("{0}:{1}", flag.Flag.Name, flag.Value));
                    if (i < StoryElement_Trigger_GameFlags.__f_m_flags(self).Length - 1)
                        builder.Append(", ");
                }
                return builder.ToString();
            }
        }

        // ---------------- AddNPCToTown ----------------

        [Restores(ADDNPC, ".ctor")]
        public static void AddNPCToTown_Ctor(StoryElement_Trigger_AddNPCToTown self) { }

        [Restores(ADDNPC, "ExecuteInternal")]
        public static void AddNPCToTown_ExecuteInternal(StoryElement_Trigger_AddNPCToTown self, StoryExecutor a_executor, CommonData a_data)
        {
            NPCDefSO.AddToTown(a_executor.TargetActor);
            a_executor.CompleteElement(self, true);
        }

        // ---------------- AddPropToInventory ----------------

        [Restores(ADDPROP, ".ctor")]
        public static void AddPropToInventory_Ctor(StoryElement_Trigger_AddPropToInventory self) { }

        [Restores(ADDPROP, "Apply")]
        public static bool AddPropToInventory_Apply(StoryElement_Trigger_AddPropToInventory self, StoryExecutor a_executor)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_Props props);
            StoryElement_Trigger_AddPropToInventory.Prop[] list = StoryElement_Trigger_AddPropToInventory.__f_m_props(self);
            for (int i = 0; i < list.Length; i++)
            {
                StoryElement_Trigger_AddPropToInventory.Prop prop = list[i];
                props.Add(-1, false, prop.PropActorType, prop.Quantity, true);
            }
            return true;
        }

        // ---------------- AssignToBuilding ----------------

        [Restores(ASSIGN, ".ctor")]
        public static void AssignToBuilding_Ctor(StoryElement_Trigger_AssignToBuilding self)
        {
            StoryElement_Trigger_AssignToBuilding.__f_m_agent(self) = new VariableActor.Ref();
        }

        [Restores(ASSIGN, "ExecuteInternal")]
        public static void AssignToBuilding_ExecuteInternal(StoryElement_Trigger_AssignToBuilding self, StoryExecutor a_executor, CommonData a_data)
        {
            int agent = StoryElement_Trigger_AssignToBuilding.__f_m_agent(self).GetValue(a_executor); // inlined natively
            int building = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_AssignToBuilding.__f_m_targetStoryActor(self).StaticTarget);
            if (agent != -1 && building != -1)
                OwnerModule.Component.AddPermission(building, agent, StoryElement_Trigger_AssignToBuilding.__f_m_slotType(self).Value);
            a_executor.CompleteElement(self, true);
        }

        // ---------------- BlockManage ----------------

        [Restores(BLOCK, ".ctor")]
        public static void BlockManage_Ctor(StoryElement_Trigger_BlockManage self) { }

        [Restores(BLOCK, "ExecuteInternal")]
        public static void BlockManage_ExecuteInternal(StoryElement_Trigger_BlockManage self, StoryExecutor a_executor, CommonData a_data)
        {
            int actor = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_BlockManage.__f_m_actor(self).StaticTarget);
            if (actor > 0 && RuntimeDataManager.Instance.TryGetData(out BlockedManageRuntimeData data))
            {
                Core.Data.TypeRef[] types = StoryElement_Trigger_BlockManage.__f_m_managedTypes(self);
                for (int i = 0; i < types.Length; i++)
                {
                    Core.Data.TypeRef type = types[i]; // approx: native reads TypeRef.m_type; the restored Type getter re-resolves a blank type lazily
                    if (StoryElement_Trigger_BlockManage.__f_m_block(self))
                        data.Block(actor, type.Type);
                    else
                        data.Unblock(actor, type.Type);
                }
            }
            a_executor.CompleteElement(self, true);
        }

        // ---------------- Cinematic ----------------

        [Restores(CIN, ".ctor")]
        public static void Cinematic_Ctor(StoryElement_Trigger_Cinematic self) { }

        [Restores(CIN, "ExecuteInternal")]
        public static void Cinematic_ExecuteInternal(StoryElement_Trigger_Cinematic self, StoryExecutor a_executor, StoryElement_Trigger_Cinematic.ElementData a_data)
        {
            CinematicSO cinematic = StoryElement_Trigger_Cinematic.__f_m_cinematicSO(self);
            a_data.Listen(cinematic);
            if (!CinematicManager.Instance.QueuePlayCinematic(cinematic, null))
                a_executor.CompleteElement(self, true);
        }

        [Restores(CIN, "CleanInternal")]
        public static void Cinematic_CleanInternal(StoryElement_Trigger_Cinematic self, StoryExecutor a_executor, StoryElement_Trigger_Cinematic.ElementData a_data)
        {
            a_data.StopListen();
        }

        [Restores(CIND, ".ctor")]
        public static void CinematicData_Ctor(StoryElement_Trigger_Cinematic.ElementData self) { }

        [Restores(CIND, "Listen")]
        public static void CinematicData_Listen(StoryElement_Trigger_Cinematic.ElementData self, CinematicSO a_cinematic)
        {
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            StoryElement_Trigger_Cinematic.ElementData.__f_m_cinematic(self) = a_cinematic;
            self.IsListening = true;
            CinematicManager.Instance.OnCinematicComplete.AddListener(self.HandleOnComplete);
        }

        [Restores(CIND, "StopListen")]
        public static void CinematicData_StopListen(StoryElement_Trigger_Cinematic.ElementData self)
        {
            if (!self.IsListening) return;
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            CinematicManager.Instance.OnCinematicComplete.RemoveListener(self.HandleOnComplete); // inlined natively
            self.IsListening = false;
            StoryElement_Trigger_Cinematic.ElementData.__f_m_cinematic(self) = null;
        }

        [Restores(CIND, "HandleOnComplete")]
        public static void CinematicData_HandleOnComplete(StoryElement_Trigger_Cinematic.ElementData self, ICinematicSource a_cinematic, bool a_success)
        {
            if (a_cinematic != StoryElement_Trigger_Cinematic.ElementData.__f_m_cinematic(self)) return;
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            StoryManager.Instance.CompleteElement(self);
        }

        // ---------------- CinematicDialogue ----------------

        [Restores(CDLG, ".ctor")]
        public static void CinematicDialogue_Ctor(StoryElement_Trigger_CinematicDialogue self) { }

        [Restores(CDLG, "ExecuteInternal")]
        public static void CinematicDialogue_ExecuteInternal(StoryElement_Trigger_CinematicDialogue self, StoryExecutor a_executor, StoryElement_Trigger_CinematicDialogue.ElementData a_data)
        {
            Actor targetActor = ActorManager.Instance.GetFirstActorOfType(StoryElement_Trigger_CinematicDialogue.__f_m_targetActor(self));
            int target = -1;
            if (targetActor != null)
                target = Actor.__f_m_id(targetActor);

            ICinematicSource source;
            ICinematicData data;
            CinematicSO optional = StoryElement_Trigger_CinematicDialogue.__f_m_optionalCinematic(self);
            if (optional != null)
            {
                source = optional;
                data = new CinematicSequence.Data
                {
                    InjectedDialogue = StoryElement_Trigger_CinematicDialogue.__f_m_dialogue(self),
                    SourceActor = target,
                    Speaker = ActorUtils.GetActorName(target, false),
                };
            }
            else
            {
                source = StoryElement_Trigger_CinematicDialogue.__f_m_dialogue(self);
                data = new DialogueCinematic.Sequence.Data
                {
                    SourceActor = target,
                    Speaker = ActorUtils.GetActorName(target, false),
                };
            }

            a_data.Listen(target, source, StoryElement_Trigger_CinematicDialogue.__f_m_postCinematicRepeatingDialogue(self)); // inlined natively
            CinematicManager.Instance.QueuePlayCinematic(source, data);
        }

        [Restores(CDLG, "CleanInternal")]
        public static void CinematicDialogue_CleanInternal(StoryElement_Trigger_CinematicDialogue self, StoryExecutor a_executor, StoryElement_Trigger_CinematicDialogue.ElementData a_data)
        {
            a_data.StopListen();
        }

        [Restores(CDLGD, ".ctor")]
        public static void CinematicDialogueData_Ctor(StoryElement_Trigger_CinematicDialogue.ElementData self) { }

        [Restores(CDLGD, "Listen")]
        public static void CinematicDialogueData_Listen(StoryElement_Trigger_CinematicDialogue.ElementData self, int a_targetId, ICinematicSource a_source, DialogueSO a_postRepeating)
        {
            StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_source(self) = a_source;
            StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_target(self) = a_targetId;
            StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_postRepeating(self) = a_postRepeating;
            self.IsListening = true;
            CinematicManager.Instance.OnCinematicComplete.AddListener(self.HandleOnComplete);
        }

        [Restores(CDLGD, "StopListen")]
        public static void CinematicDialogueData_StopListen(StoryElement_Trigger_CinematicDialogue.ElementData self)
        {
            if (!self.IsListening) return;
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            CinematicManager.Instance.OnCinematicComplete.RemoveListener(self.HandleOnComplete); // inlined natively
            self.IsListening = false;
            StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_source(self) = null; // native clears this field twice
        }

        [Restores(CDLGD, "HandleOnComplete")]
        public static void CinematicDialogueData_HandleOnComplete(StoryElement_Trigger_CinematicDialogue.ElementData self, ICinematicSource a_cinematic, bool a_success)
        {
            if (a_cinematic != StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_source(self)) return;
            StoryManager.Instance.CompleteElement(self);
            StoryElement_Trigger_CinematicDialogue.ElementData.AddRepeatingDialogue(
                StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_target(self),
                StoryElement_Trigger_CinematicDialogue.ElementData.__f_m_postRepeating(self));
        }

        // native inlines ClearAll (null list throws instead of being skipped) and SetRepeatable(true)
        // (RepeatableIndex = Count - 1; Components.Commit; UpdatePromptState); here the methods are called.
        [Restores(CDLGD, "AddRepeatingDialogue")]
        public static void CinematicDialogueData_AddRepeatingDialogue(int a_actorId, DialogueSO a_dialogue)
        {
            if (a_actorId <= 0 || a_dialogue == null) return;
            if (!DialogueModule.Component.Components.TryGet(a_actorId, out DialogueModule.Component dialogue)) return;
            dialogue.ClearAll(); // approx: native inlines ClearAll and throws on a null list; ClearAll skips it
            dialogue.AddDialogue(a_dialogue);
            dialogue.SetRepeatable(true);
            dialogue.Commit(true);
            UIPromptManager.Instance.UpdatePromptState(a_actorId);
        }

        // ---------------- CompleteLeaderboardChallenge ----------------

        [Restores(LEADER, ".ctor")]
        public static void CompleteLeaderboardChallenge_Ctor(StoryElement_Trigger_CompleteLeaderboardChallenge self) { }

        [Restores(LEADER, "ExecuteInternal")]
        public static void CompleteLeaderboardChallenge_ExecuteInternal(StoryElement_Trigger_CompleteLeaderboardChallenge self, StoryExecutor a_executor, CommonData a_data)
        {
            a_executor.CompleteElement(self, true);
        }

        // ---------------- DestroyActor ----------------

        [Restores(DESTROY, ".ctor")]
        public static void DestroyActor_Ctor(StoryElement_Trigger_DestroyActor self)
        {
            StoryElement_Trigger_DestroyActor.__f_m_actor(self) = new VariableActor.Ref();
        }

        [Restores(DESTROY, "ExecuteInternal")]
        public static void DestroyActor_ExecuteInternal(StoryElement_Trigger_DestroyActor self, StoryExecutor a_executor, CommonData a_data)
        {
            int actor = StoryElement_Trigger_DestroyActor.__f_m_actor(self).GetValue(a_executor); // inlined natively
            if (actor > 0)
                ActorManager.Instance.DestroyActor(actor, false);
            else
                Log.Error("StoryElement_Trigger_DestroyActor: Unable to resolve actor", null);
            a_executor.CompleteElement(self, true);
        }

        // ---------------- DisableActions ----------------

        [Restores(DISABLE, ".ctor")]
        public static void DisableActions_Ctor(StoryElement_Trigger_DisableActions self) { }

        [Restores(DISABLE, "ExecuteInternal")]
        public static void DisableActions_ExecuteInternal(StoryElement_Trigger_DisableActions self, StoryExecutor a_executor, CommonData a_data)
        {
            int actor = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_DisableActions.__f_m_targetStoryActor(self).StaticTarget);
            DisabledActors.SetActions(actor, !StoryElement_Trigger_DisableActions.__f_m_enable(self), true);
            a_executor.CompleteElement(self, true);
        }

        [Restores(DISABLE, "get_ElementEditorDescription")]
        public static string DisableActions_get_ElementEditorDescription(StoryElement_Trigger_DisableActions self)
        {
            string verb = StoryElement_Trigger_DisableActions.__f_m_enable(self) ? "Enable" : "Disable";
            return string.Format("{0} Actions on {1}", verb, StoryElement_Trigger_DisableActions.__f_m_targetStoryActor(self));
        }

        // ---------------- DynamicCinematic ----------------

        [Restores(DYN, ".ctor")]
        public static void DynamicCinematic_Ctor(StoryElement_Trigger_DynamicCinematic self) { }

        [Restores(DYN, "ExecuteInternal")]
        public static void DynamicCinematic_ExecuteInternal(StoryElement_Trigger_DynamicCinematic self, StoryExecutor a_executor, StoryElement_Trigger_DynamicCinematic.ElementData a_data)
        {
            DialogueSO dialogue = StoryElement_Trigger_DynamicCinematic.__f_m_cinematicDialogue(self);
            a_data.Listen(dialogue);
            CinematicManager.Instance.QueuePlayCinematic(dialogue, null);
        }

        // native: ElementData.StopListen inlined
        [Restores(DYN, "CleanInternal")]
        public static void DynamicCinematic_CleanInternal(StoryElement_Trigger_DynamicCinematic self, StoryExecutor a_executor, StoryElement_Trigger_DynamicCinematic.ElementData a_data)
        {
            a_data.StopListen();
        }

        [Restores(DYND, ".ctor")]
        public static void DynamicCinematicData_Ctor(StoryElement_Trigger_DynamicCinematic.ElementData self) { }

        [Restores(DYND, "Listen")]
        public static void DynamicCinematicData_Listen(StoryElement_Trigger_DynamicCinematic.ElementData self, DialogueSO a_target)
        {
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            self.Target = a_target;
            self.IsListening = true;
            CinematicManager.Instance.OnCinematicComplete.AddListener(self.HandleOnComplete);
        }

        [Restores(DYND, "StopListen")]
        public static void DynamicCinematicData_StopListen(StoryElement_Trigger_DynamicCinematic.ElementData self)
        {
            if (!self.IsListening) return;
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            CinematicManager.Instance.OnCinematicComplete.RemoveListener(self.HandleOnComplete); // inlined natively
            self.IsListening = false;
        }

        [Restores(DYND, "HandleOnComplete")]
        public static void DynamicCinematicData_HandleOnComplete(StoryElement_Trigger_DynamicCinematic.ElementData self, ICinematicSource a_cinematic, bool a_success)
        {
            if (!(a_cinematic is DialogueSO dialogue)) return;
            if (!(dialogue == self.Target)) return;
            if (StoryManager.Instance.TryGetStoryExecutor(self.StoryId, out StoryExecutor executor))
                executor.GetElement(self.ElementId);
            StoryManager.Instance.CompleteElement(self);
        }

        // ---------------- EnableTransition ----------------

        [Restores(TRANS, ".ctor")]
        public static void EnableTransition_Ctor(StoryElement_Trigger_EnableTransition self) { }

        [Restores(TRANS, "ExecuteInternal")]
        public static void EnableTransition_ExecuteInternal(StoryElement_Trigger_EnableTransition self, StoryExecutor a_executor, StoryElement_Trigger_Todo.ElementData a_data)
        {
            int actor = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_EnableTransition.__f_m_targetTransition(self).StaticTarget);
            if (actor != -1)
            {
                ActorComponent component = ActorComponent.Components.Get(actor);
                component.IsActive = !component.IsActive;
                component.Commit(true);
                if (FootprintCollisionModifierModule.Component.Components.Has(actor))
                    FootprintCollisionModifierModule.Component.ApplyColliderOverride(component.ActorId, !component.IsActive);
                if (ActorStateModule.Component.Components.TryGet(actor, out ActorStateModule.Component state))
                    state.States.Add(ActorStateModule.EState.Activated);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---------------- EndTutorial ----------------

        [Restores(ENDTUT, ".ctor")]
        public static void EndTutorial_Ctor(StoryElement_Trigger_EndTutorial self) { }

        [Restores(ENDTUT, "ExecuteInternal")]
        public static void EndTutorial_ExecuteInternal(StoryElement_Trigger_EndTutorial self, StoryExecutor a_executor, CommonData a_data)
        {
            GameManager.Instance.m_quitPhase = GameManager.EQuitPhase.QuitNextFrame;
            a_executor.CompleteElement(self, true);
        }

        // ---------------- GiveCoins ----------------

        [Restores(COINS, ".ctor")]
        public static void GiveCoins_Ctor(StoryElement_Trigger_GiveCoins self) { }

        [Restores(COINS, "ExecuteInternal")]
        public static void GiveCoins_ExecuteInternal(StoryElement_Trigger_GiveCoins self, StoryExecutor a_executor, CommonData a_data)
        {
            GameData_Coins.AddCoins(StoryElement_Trigger_GiveCoins.__f_m_amount(self));
            a_executor.CompleteElement(self, true);
        }

        [Restores(COINS, "get_ElementEditorDescription")]
        public static string GiveCoins_get_ElementEditorDescription(StoryElement_Trigger_GiveCoins self)
        {
            return string.Format("Give the player {0} coins", StoryElement_Trigger_GiveCoins.__f_m_amount(self));
        }
    }
}
