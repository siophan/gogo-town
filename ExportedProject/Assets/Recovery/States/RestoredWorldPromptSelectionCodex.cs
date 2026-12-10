using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.GameData;
using Core.GameData.Data;
using Core.UI.Prompts;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredWorldPromptSelectionCodex
    {
        private const string Target = "Core.UI.Prompts.UIPromptManager";

        [Restores(Target, "Init")]
        public static void Init(UIPromptManager self)
        {
            if (UIPromptManager.Instance != null)
            {
                throw new Exception("Already have an instance of UIPrompt Manager.  Shame on you");
            }
            UIPromptManager.Instance = self;
        }

        [Restores(Target, "UpdatePromptState")]
        public static void Update(UIPromptManager self, int actorId)
        {
            self.OnPromptChange?.Invoke(actorId);
        }

        [Restores(Target, "HasPrompt")]
        public static bool HasPrompt(UIPromptManager self, int actorId)
        {
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor))
            {
                return false;
            }
            if (SpawnedActorComponent.TryGetCustomPromptStyle(actorId, out UIPromptStyle custom))
            {
                return true;
            }
            foreach (EActorTag tag in Actor.__f_m_actorType(actor).m_tags)
            {
                if ((int)tag == 8)
                {
                    return false;
                }
            }
            if (Actor.__f_m_actorType(actor).HasModule(typeof(Core.Trader.TraderModule)))
            {
                return false;
            }
            if (!DialogueModule.Component.Components.TryGet(actorId, out DialogueModule.Component dialogue))
            {
                return false;
            }
            return dialogue.IsDialogueAvailable
                || SpawnedActorComponent.Components.Has(actorId)
                || Actor.__f_m_actorType(actor).HasModule(typeof(UIPromptModule));
        }

        [Restores(Target, "GetPromptForActor")]
        public static void GetPrompt(UIPromptManager self, int actorId, UIPromptStyle defaultPrompt,
            out UIPromptStyle prompt, out bool isSeen)
        {
            DialogueSO currentDialogue = null;
            if (DialogueModule.Component.Components.TryGet(actorId, out DialogueModule.Component dialogue))
            {
                currentDialogue = dialogue.CurrentDialogue;
            }
            isSeen = UIPromptManager.IsConversationSeen(actorId, currentDialogue);
            if (ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor))
            {
                if (SpawnedActorComponent.TryGetCustomPromptStyle(actorId, out prompt))
                {
                    return;
                }
                UIPromptModule module = Actor.__f_m_actorType(actor).GetModule<UIPromptModule>();
                if (module != null)
                {
                    prompt = module.PromptStyle ? module.PromptStyle : defaultPrompt;
                    return;
                }
            }
            prompt = currentDialogue && currentDialogue.Prompt ? currentDialogue.Prompt : defaultPrompt;
        }

        [Restores(Target, "IsConversationSeen")]
        public static bool IsSeen(int actorId, DialogueSO dialogue)
        {
            if (!dialogue)
            {
                return false;
            }
            GameDataManager.Instance.TryGetData(out GameData_ConversationHistory history);
            return history.HasSeen(dialogue, actorId);
        }

        [Restores(Target, "GetPromptSprite")]
        public static void GetSprite(UIPromptManager self, int actorId, UIPromptStyle defaultPrompt,
            out Sprite sprite, out bool backing)
        {
            self.GetPromptForActor(actorId, defaultPrompt, out UIPromptStyle prompt, out bool isSeen);
            backing = prompt.ShowBacking;
            if (!SpawnedActorComponent.Components.Has(actorId))
            {
                sprite = isSeen ? prompt.SeenIcon : prompt.Icon;
                return;
            }
            if (!NPCDefinitionModule.Components.TryGet(actorId, out NPCDefinitionModule.Component definition))
            {
                sprite = prompt.SeenIcon;
                return;
            }
            if (definition.m_npcDef.m_joinRequest != null
                && definition.m_npcDef.m_joinRequest.CanComplete(1, actorId, CalendarManager.Instance.m_time)
                && prompt.CanActionIcon)
            {
                sprite = prompt.CanActionIcon;
            }
            else
            {
                sprite = prompt.Icon;
            }
        }

        [Restores("Core.Actors.Modules.DialogueModule/Component", "get_CurrentDialogue")]
        public static DialogueSO CurrentDialogue(ref DialogueModule.Component self)
        {
            if (self.DialoguesIndex < 0)
            {
                return null;
            }
            var dialogues = DialogueModule.Component.__f_m_dialogues(ref self);
            return self.DialoguesIndex < dialogues.Count ? dialogues[self.DialoguesIndex] : null;
        }

        [Restores("Core.Actors.Modules.DialogueModule/Component", "get_IsDialogueAvailable")]
        public static bool DialogueAvailable(ref DialogueModule.Component self)
        {
            return self.CurrentDialogue;
        }
    }
}
