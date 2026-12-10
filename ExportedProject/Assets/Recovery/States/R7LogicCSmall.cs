using System;
using Core.Actors.Modules;
using Core.Audio;
using Core.Common.Data;
using Core.Events;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Rumble;
using Core.Visuals;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R7C_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Round 7, area logicC: small logic elements (PlantLastSeed / ReplantSeed constructors, MoveUp, ReadyToTalk, Rumble,
    // PlaySound, SpawnPFX, NPCEmote, NPCVoice). The generic bodies read are the LogicComponent instantiations
    // (Owner +44, Agent +48).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCSmall {
        const string NS = "Core.GameLogic.Logic.Elements.";

        // ---------------------------------------------------------------- PlantLastSeed / ReplantSeed

        // Native constructors only chain to LogicElementBase..ctor.
        [Restores(NS + "LogicElement_PlantLastSeed", ".ctor")]
        public static void PlantLastSeed_Ctor(LogicElement_PlantLastSeed self) { }

        [Restores(NS + "LogicElement_ReplantSeed", ".ctor")]
        public static void ReplantSeed_Ctor(LogicElement_ReplantSeed self) { }

        // ---------------------------------------------------------------- MoveUp

        [Restores(NS + "LogicElement_MoveUp", ".ctor")]
        public static void MoveUp_Ctor(LogicElement_MoveUp self) { }

        [Restores(NS + "LogicElement_MoveUp", "CanExecute")]
        public static bool MoveUp_CanExecute<T>(LogicElement_MoveUp self, T a_owner) where T : ILogicOwner => true;

        // Raises the agent by m_rate per game minute until it reaches m_targetY.
        [Restores(NS + "LogicElement_MoveUp", "Execute")]
        public static bool MoveUp_Execute<T>(LogicElement_MoveUp self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_owner.Agent);
            R7C_LevelPosition current = PositionModule.Component.__f_m_levelPosition(ref posC);
            Vector3 world = current.WorldPosition; // inlined in native
            float y = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes) * LogicElement_MoveUp.__f_m_rate(self) + world.y;
            R7C_LevelPosition next = new R7C_LevelPosition(new Vector3(world.x, y, world.z), current.Level); // inlined in native
            PositionModule.Component.SetPosition(a_owner.Agent, next, true, false, true);
            a_success = true;
            return y >= LogicElement_MoveUp.__f_m_targetY(self);
        }

        // ---------------------------------------------------------------- ReadyToTalk

        [Restores(NS + "LogicElement_ReadyToTalk", ".ctor")]
        public static void ReadyToTalk_Ctor(LogicElement_ReadyToTalk self) { }

        [Restores(NS + "LogicElement_ReadyToTalk", "CanExecute")]
        public static bool ReadyToTalk_CanExecute<T>(LogicElement_ReadyToTalk self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_ReadyToTalk", "CanTerminateInternal")]
        public static bool ReadyToTalk_CanTerminateInternal<T>(LogicElement_ReadyToTalk self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        // Marks the owner's dialogue as ready to talk.
        [Restores(NS + "LogicElement_ReadyToTalk", "Execute")]
        public static bool ReadyToTalk_Execute<T>(LogicElement_ReadyToTalk self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            if (DialogueModule.Component.Components.TryGet(a_owner.Owner, out DialogueModule.Component dialogueC) && !dialogueC.ReadyToTalk) {
                dialogueC.ReadyToTalk = true;
                DialogueModule.Component.Components.Commit(dialogueC, true);
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- Rumble

        [Restores(NS + "LogicElement_Rumble", ".ctor")]
        public static void Rumble_Ctor(LogicElement_Rumble self) { }

        [Restores(NS + "LogicElement_Rumble", "GetTarget")]
        public static int Rumble_GetTarget<T>(LogicElement_Rumble self, T a_owner) where T : ILogicOwner =>
            self.AgentType == LogicElement_Rumble.EAgentType.Agent ? a_owner.Agent : a_owner.Owner;

        [Restores(NS + "LogicElement_Rumble", "CanExecute")]
        public static bool Rumble_CanExecute<T>(LogicElement_Rumble self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_Rumble", "CanTerminateInternal")]
        public static bool Rumble_CanTerminateInternal<T>(LogicElement_Rumble self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_Rumble", "Execute")]
        public static bool Rumble_Execute<T>(LogicElement_Rumble self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            RumbleCollection.RumbleOpData data = DataSourceValue<RumbleCollection.RumbleOpData>.GetOrElse(self.RumbleOp, null);
            if (data != null) {
                int target = self.AgentType == LogicElement_Rumble.EAgentType.Agent ? a_owner.Agent : a_owner.Owner; // GetTarget inlined
                RumbleController.AddPulse(target, ref data);
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- PlaySound

        [Restores(NS + "LogicElement_PlaySound", ".ctor")]
        public static void PlaySound_Ctor(LogicElement_PlaySound self) {
            self.TargetActorType = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(NS + "LogicElement_PlaySound", "CanExecute")]
        public static bool PlaySound_CanExecute<T>(LogicElement_PlaySound self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_PlaySound", "CanTerminateInternal")]
        public static bool PlaySound_CanTerminateInternal<T>(LogicElement_PlaySound self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_PlaySound", "GetTargetActor")]
        public static int PlaySound_GetTargetActor<T>(LogicElement_PlaySound self, T a_owner) where T : ILogicOwner =>
            ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorType);

        [Restores(NS + "LogicElement_PlaySound", "Execute")]
        public static bool PlaySound_Execute<T>(LogicElement_PlaySound self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            int target = ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorType); // GetTargetActor inlined
            SingletonManager<AudioManager>.Instance.TriggerSoundActor(target, LogicElement_PlaySound.__f_m_localPosOffset(self),
                LogicElement_PlaySound.__f_m_soundRef(self));
            return true;
        }

        // ---------------------------------------------------------------- SpawnPFX

        [Restores(NS + "LogicElement_SpawnPFX", ".ctor")]
        public static void SpawnPFX_Ctor(LogicElement_SpawnPFX self) {
            self.TargetActorType = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(NS + "LogicElement_SpawnPFX", "CanExecute")]
        public static bool SpawnPFX_CanExecute<T>(LogicElement_SpawnPFX self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_SpawnPFX", "CanTerminateInternal")]
        public static bool SpawnPFX_CanTerminateInternal<T>(LogicElement_SpawnPFX self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_SpawnPFX", "GetTargetActor")]
        public static int SpawnPFX_GetTargetActor<T>(LogicElement_SpawnPFX self, T a_owner) where T : ILogicOwner =>
            ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorType);

        [Restores(NS + "LogicElement_SpawnPFX", "Execute")]
        public static bool SpawnPFX_Execute<T>(LogicElement_SpawnPFX self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            int target = ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorType); // GetTargetActor inlined
            Core.Common.Tag bindTag = LogicElement_SpawnPFX.__f_m_bindToVisualTagTarget(self) ? LogicElement_SpawnPFX.__f_m_bindTag(self) : null;
            PFXHelper.TriggerAtActorPosition(LogicElement_SpawnPFX.__f_m_particleAsset(self), target, LogicElement_SpawnPFX.__f_m_localPosOffset(self), bindTag);
            return true;
        }

        // ---------------------------------------------------------------- NPCEmote

        [Restores(NS + "LogicElement_NPCEmote", ".ctor")]
        public static void NPCEmote_Ctor(LogicElement_NPCEmote self) {
            LogicElement_NPCEmote.__f_m_audioChance(self) = -1f;
            LogicElement_NPCEmote.__f_m_holdTime(self) = -1f;
            LogicElement_NPCEmote.__f_m_actorRef(self) = new VariableActor.Ref();
        }

        [Restores(NS + "LogicElement_NPCEmote", "CanExecute")]
        public static bool NPCEmote_CanExecute<T>(LogicElement_NPCEmote self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_NPCEmote", "CanTerminateInternal")]
        public static bool NPCEmote_CanTerminateInternal<T>(LogicElement_NPCEmote self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_NPCEmote", "GetTargetActor")]
        public static int NPCEmote_GetTargetActor<T>(LogicElement_NPCEmote self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_NPCEmote.__f_m_actorRef(self).GetValue(a_owner);
            return target > 0 ? target : a_owner.Agent;
        }

        [Restores(NS + "LogicElement_NPCEmote", "Execute")]
        public static bool NPCEmote_Execute<T>(LogicElement_NPCEmote self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = LogicElement_NPCEmote.__f_m_actorRef(self).GetValue(a_owner); // GetTargetActor inlined
            if (target <= 0) target = a_owner.Agent;
            LogicElement_NPCEmote.__f_m_emoteRef(self).TriggerEmoteEvent(target, LogicElement_NPCEmote.__f_m_holdTime(self),
                LogicElement_NPCEmote.__f_m_audioChance(self));
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- NPCVoice

        [Restores(NS + "LogicElement_NPCVoice", ".ctor")]
        public static void NPCVoice_Ctor(LogicElement_NPCVoice self) {
            LogicElement_NPCVoice.__f_m_actorRef(self) = new VariableActor.Ref();
        }

        [Restores(NS + "LogicElement_NPCVoice", "CanExecute")]
        public static bool NPCVoice_CanExecute<T>(LogicElement_NPCVoice self, T a_owner) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_NPCVoice", "CanTerminateInternal")]
        public static bool NPCVoice_CanTerminateInternal<T>(LogicElement_NPCVoice self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(NS + "LogicElement_NPCVoice", "GetTargetActor")]
        public static int NPCVoice_GetTargetActor<T>(LogicElement_NPCVoice self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_NPCVoice.__f_m_actorRef(self).GetValue(a_owner);
            return target > 0 ? target : a_owner.Agent;
        }

        // Plays the facial / voice sound on the target (OnFacialSoundEvent is a network callback).
        [Restores(NS + "LogicElement_NPCVoice", "Execute")]
        public static bool NPCVoice_Execute<T>(LogicElement_NPCVoice self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = LogicElement_NPCVoice.__f_m_actorRef(self).GetValue(a_owner); // GetTargetActor inlined
            if (target <= 0) target = a_owner.Agent;
            if (target != -1) {
                GlobalEvents.OnFacialSoundEvent.Invoke(target, LogicElement_NPCVoice.__f_m_npcVoiceSound(self)); // NetworkCallback`2.Invoke inlined
            }
            a_success = true;
            return true;
        }
    }
}
