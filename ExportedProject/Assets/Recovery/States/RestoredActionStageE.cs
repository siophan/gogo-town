using System;
using System.Collections.Generic;
using Core.Actors.ActionStage;
using Core.Actors.ActionStage.Logic;
using Core.Common;
using Core.Emotes;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Serialization;
using Core.Utils;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;
using EmoteC = Core.Actors.ActionStage.EmoteProviderModule.Component;

namespace GGT.Recovery.States {
    // Core.Actors.ActionStage: the emote provider component and the simple stage logic elements, translated from
    // native code.
    //
    // approx (whole file): the logic element methods are generic over the logic owner; the native bodies read are the
    // LogicComponent instantiations (owner fields SourceActor / AgentActor read directly), written here as
    // a_owner.Owner / a_owner.Agent.
    public static class RestoredActionStageE {
        const string EMC = "Core.Actors.ActionStage.EmoteProviderModule/Component";
        const string BEGIN = "Core.Actors.ActionStage.Logic.LogicElement_BeginActionStage";
        const string CLEAR = "Core.Actors.ActionStage.Logic.LogicElement_ClearPerformerData";
        const string END = "Core.Actors.ActionStage.Logic.LogicElement_EndActionStage";
        const string JOIN = "Core.Actors.ActionStage.Logic.LogicElement_JoinActionStage";
        const string SPAWN = "Core.Actors.ActionStage.Logic.LogicElement_SpawnActionStage";
        const string EMOTE = "Core.Actors.ActionStage.Logic.LogicElement_TriggerEmote";
        const string WAIT = "Core.Actors.ActionStage.Logic.LogicElement_WaitForPerformerData";

        // ================================================================ EmoteProviderModule.Component

        [Restores(EMC, "SerializeChild")]
        public static void Emote_SerializeChild(ref EmoteC self, Serializer a_serializer) =>
            a_serializer.AddSO(14, ref EmoteC.__f_m_currentEmote(ref self), null);

        [Restores(EMC, "SetDefaultValues")]
        public static void Emote_SetDefaultValues(ref EmoteC self) { }

        [Restores(EMC, "set_CurrentEmote")]
        public static void Emote_set_CurrentEmote(ref EmoteC self, ActionStageActorType value) => EmoteC.__f_m_currentEmote(ref self) = value;

        // A stage emote without NPC slots needs a second player.
        [Restores(EMC, "EmoteIsLocked")]
        public static bool Emote_EmoteIsLocked(IPlayerEmote a_emote) {
            if (!(a_emote is ActionStageActorType stage)) return false;
            if (stage.NonPlayerPerformers.Max != 0) return false;
            return SingletonManager<PlayerManager>.Instance.m_players.Count <= 1;
        }

        // The current emote when it is usable, else the first unlocked emote of the emote inventory.
        [Restores(EMC, "TryGetEmote")]
        public static bool Emote_TryGetEmote(ref EmoteC self, out IPlayerEmote a_emote) {
            ActionStageActorType current = EmoteC.__f_m_currentEmote(ref self);
            if (current != null && !EmoteC.EmoteIsLocked(EmoteC.__f_m_currentEmote(ref self))) {
                a_emote = EmoteC.__f_m_currentEmote(ref self);
                return true;
            }
            a_emote = null;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Emotes>(out GameData_Inventory_Emotes data)) return false;
            using (ThreadSafeListPool<ScriptableObjectWithGUID>.Get(out List<ScriptableObjectWithGUID> entries)) {
                data.GetEntries(ref entries);
                if (entries.Count == 0) return false;
                foreach (ScriptableObjectWithGUID entry in entries) {
                    if (!(entry is IPlayerEmote emote)) continue;
                    if (EmoteC.EmoteIsLocked(emote)) continue;
                    a_emote = emote;
                    return true;
                }
                return false;
            }
        }

        // ================================================================ logic elements

        [Restores(BEGIN, "CanExecute")]
        public static bool Begin_CanExecute<T>(LogicElement_BeginActionStage self, T a_owner) where T : ILogicOwner {
            if (!StageC.Components.TryGet(a_owner.Owner, out StageC stageC)) return false;
            return ActionStageHelper.CanBeginStage(ref stageC, a_owner.Agent);
        }

        // ActionStageHelper.Begin inlined natively.
        [Restores(BEGIN, "Execute")]
        public static bool Begin_Execute<T>(LogicElement_BeginActionStage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            StageC stageC = StageC.Components.Get(a_owner.Owner);
            ActionStageHelper.Begin(ref stageC);
            stageC.Commit(true);
            a_success = true;
            return true;
        }

        [Restores(BEGIN, ".ctor")]
        public static void Begin_Ctor(LogicElement_BeginActionStage self) { }

        [Restores(CLEAR, "CanExecute")]
        public static bool Clear_CanExecute<T>(LogicElement_ClearPerformerData self, T a_owner) where T : ILogicOwner => true;

        [Restores(CLEAR, "Execute")]
        public static bool Clear_Execute<T>(LogicElement_ClearPerformerData self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (StageC.Components.TryGet(a_owner.Owner, out StageC stageC)
                && ActionStageHelper.TryGetPerformer(ref stageC, a_owner.Agent, out ActionStagePerformer _)) {
                stageC.ClearPerformerData(a_owner.Agent);
                stageC.Commit(true);
                a_success = true;
                return true;
            }
            a_success = false;
            return true;
        }

        [Restores(CLEAR, ".ctor")]
        public static void Clear_Ctor(LogicElement_ClearPerformerData self) { }

        // ActionStageHelper.CanEndStage inlined natively.
        [Restores(END, "CanExecute")]
        public static bool End_CanExecute<T>(LogicElement_EndActionStage self, T a_owner) where T : ILogicOwner {
            if (!StageC.Components.TryGet(a_owner.Owner, out StageC stageC)) return false;
            return ActionStageHelper.CanEndStage(ref stageC, a_owner.Agent);
        }

        [Restores(END, "Execute")]
        public static bool End_Execute<T>(LogicElement_EndActionStage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            StageC stageC = StageC.Components.Get(a_owner.Owner);
            if (ActionStageHelper.TryExitPerformer(ref stageC, a_owner.Agent, ActionStagePerformer.EExitReason.Cancel)) stageC.Commit(true);
            a_success = true;
            return true;
        }

        [Restores(END, ".ctor")]
        public static void End_Ctor(LogicElement_EndActionStage self) { }

        [Restores(JOIN, "CanExecute")]
        public static bool Join_CanExecute<T>(LogicElement_JoinActionStage self, T a_owner) where T : ILogicOwner {
            if (!StageC.Components.TryGet(a_owner.Owner, out StageC stageC)) return false;
            return ActionStageHelper.CanJoinStage(ref stageC, a_owner.Agent);
        }

        [Restores(JOIN, "Execute")]
        public static bool Join_Execute<T>(LogicElement_JoinActionStage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            StageC.AddParticipant(a_owner.Owner, a_owner.Agent);
            a_success = true;
            return true;
        }

        [Restores(JOIN, ".ctor")]
        public static void Join_Ctor(LogicElement_JoinActionStage self) { }

        [Restores(SPAWN, "CanExecute")]
        public static bool Spawn_CanExecute<T>(LogicElement_SpawnActionStage self, T a_owner) where T : ILogicOwner =>
            LogicElement_SpawnActionStage.__f_m_actorType(self) != null;

        [Restores(SPAWN, "Execute")]
        public static bool Spawn_Execute<T>(LogicElement_SpawnActionStage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ActionStageHelper.SpawnStage(a_owner.Agent, LogicElement_SpawnActionStage.__f_m_actorType(self));
            a_success = true;
            return true;
        }

        [Restores(SPAWN, ".ctor")]
        public static void Spawn_Ctor(LogicElement_SpawnActionStage self) { }

        [Restores(EMOTE, "CanExecute")]
        public static bool Emote_CanExecute<T>(LogicElement_TriggerEmote self, T a_owner) where T : ILogicOwner {
            if (!EmoteC.Components.TryGet(a_owner.Agent, out EmoteC emoteC)) return false;
            return emoteC.TryGetEmote(out IPlayerEmote _);
        }

        [Restores(EMOTE, "Execute")]
        public static bool Emote_Execute<T>(LogicElement_TriggerEmote self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            EmoteC emoteC = EmoteC.Components.Get(a_owner.Agent);
            emoteC.TryGetEmote(out IPlayerEmote emote);
            emote.Trigger(a_owner.Agent);
            a_success = true;
            return true;
        }

        [Restores(EMOTE, ".ctor")]
        public static void Emote_Ctor(LogicElement_TriggerEmote self) { }

        [Restores(WAIT, "CanExecute")]
        public static bool Wait_CanExecute<T>(LogicElement_WaitForPerformerData self, T a_owner) where T : ILogicOwner => true;

        // Completes once the performer has the key set; without a stage / performer it completes unsuccessfully.
        [Restores(WAIT, "Execute")]
        public static bool Wait_Execute<T>(LogicElement_WaitForPerformerData self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (StageC.Components.TryGet(a_owner.Owner, out StageC stageC)
                && ActionStageHelper.TryGetPerformer(ref stageC, a_owner.Agent, out ActionStagePerformer performer)) {
                a_success = true;
                return performer.Has(LogicElement_WaitForPerformerData.__f_m_key(self));
            }
            a_success = false;
            return true;
        }

        [Restores(WAIT, ".ctor")]
        public static void Wait_Ctor(LogicElement_WaitForPerformerData self) { }
    }
}
