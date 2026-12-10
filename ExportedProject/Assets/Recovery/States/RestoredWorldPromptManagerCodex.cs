using System.Collections.Generic;
using Core.Actors.Modules.Spawning;
using Core.UI;
using Core.UI.Interfaces;
using Core.UI.Prompts;
using Core.UI.Visuals.WorldPrompt;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredWorldPromptManagerCodex
    {
        private const string Target = "Core.UI.Visuals.WorldPrompt.UIV_PromptManager";

        [Restores(Target, ".ctor")]
        public static void Construct(UIV_PromptManager self)
        {
            self.m_prompts = new List<UIV_Prompt>();
        }

        [Restores(Target, "OnActivateInternal")]
        public static void Activate(UIV_PromptManager self, bool saveDesiredState)
        {
            if (saveDesiredState)
            {
                self.m_desiredActiveState = (UIBehaviour.EState)2;
            }
            self.RefreshPrompts();
        }

        [Restores(Target, "OnDeactivateInternal")]
        public static void Deactivate(UIV_PromptManager self, bool saveDesiredState)
        {
            if (saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
            {
                self.m_desiredActiveState = (UIBehaviour.EState)1;
            }
            self.ReturnPrompts();
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIV_PromptManager self)
        {
            UIPromptManager.Instance.OnPromptChange.AddListener(self.HandlePromptChange);
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals))
            {
                visuals.OnActorVisibilityChanged.AddListener(self.HandleActorVisibilityChanged);
            }
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_PromptManager self)
        {
            UIPromptManager.Instance.OnPromptChange.RemoveListener(self.HandlePromptChange);
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals))
            {
                visuals.OnActorVisibilityChanged.RemoveListener(self.HandleActorVisibilityChanged);
            }
        }

        [Restores(Target, "HandleActorVisibilityChanged")]
        public static void VisibilityChanged(UIV_PromptManager self, ActorVisual visual, bool isVisible)
        {
            if (!isVisible)
            {
                self.ReturnPrompt(visual);
            }
            else if (UIPromptManager.Instance.HasPrompt(visual.Id))
            {
                self.CreatePrompt(visual);
            }
        }

        [Restores(Target, "HandlePromptChange")]
        public static void PromptChanged(UIV_PromptManager self, int actorId)
        {
            if (UIPromptManager.Instance.HasPrompt(actorId))
            {
                self.CreatePrompt(actorId);
            }
            else
            {
                self.ReturnPrompt(actorId);
            }
        }

        [Restores(Target, "RefreshPrompts")]
        public static void Refresh(UIV_PromptManager self)
        {
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals))
            {
                foreach (ActorVisuals.GridData grid in visuals.Data.Values)
                {
                    foreach (KeyValuePair<int, ActorVisual> entry in grid.ActiveVisuals)
                    {
                        if (UIPromptManager.Instance.HasPrompt(entry.Key))
                        {
                            self.CreatePrompt(entry.Value);
                        }
                    }
                }
            }
        }

        [Restores(Target, "ReturnPrompts")]
        public static void ReturnAll(UIV_PromptManager self)
        {
            foreach (UIV_Prompt prompt in self.m_prompts)
            {
                self.Parent.ReturnPooledChild(self.m_promptPrefab, prompt);
            }
            self.m_prompts.Clear();
        }

        [Restores(Target, "ReturnPrompt")]
        public static void ReturnById(UIV_PromptManager self, int actorId)
        {
            for (int index = self.m_prompts.Count - 1; index >= 0; index--)
            {
                if (self.m_prompts[index].BindTarget.Id == actorId)
                {
                    self.Parent.ReturnPooledChild(self.m_promptPrefab, self.m_prompts[index]);
                    self.m_prompts.RemoveAt(index);
                }
            }
        }

        [Restores(Target, "ReturnPrompt")]
        public static void ReturnByVisual(UIV_PromptManager self, ActorVisual visual)
        {
            for (int index = self.m_prompts.Count - 1; index >= 0; index--)
            {
                if (self.m_prompts[index].BindTarget == visual)
                {
                    self.Parent.ReturnPooledChild(self.m_promptPrefab, self.m_prompts[index]);
                    self.m_prompts.RemoveAt(index);
                }
            }
        }

        [Restores(Target, "CreatePrompt")]
        public static void CreateById(UIV_PromptManager self, int actorId)
        {
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)
                && visuals.TryGetVisualForActor(actorId, out ActorVisual visual))
            {
                self.CreatePrompt(visual);
            }
        }

        [Restores(Target, "GetDefaultPrompt")]
        public static UIPromptStyle DefaultPrompt(UIV_PromptManager self, int actorId)
        {
            return SpawnedActorComponent.Components.Has(actorId)
                ? self.m_towniePromptStyle
                : self.m_defaultPromptStyle;
        }

        [Restores(Target, "CreatePrompt")]
        public static void CreateByVisual(UIV_PromptManager self, ActorVisual visual)
        {
            UIPromptStyle defaultStyle = self.GetDefaultPrompt(visual.Id);
            if (!self.HasPrompt(visual, out UIV_Prompt prompt))
            {
                prompt = self.Parent.CreatePooledChild(self.m_promptPrefab, self.m_promptContainer);
                // Expand the native default IBindable.Bind body; preserve setter then OnBind dispatch.
                prompt.BindTarget = visual;
                prompt.OnBindInternal();
                UIPromptManager.Instance.GetPromptSprite(visual.Id, defaultStyle, out Sprite sprite, out bool backing);
                prompt.SetSprite(sprite, backing);
                self.m_prompts.Add(prompt);
            }
            else
            {
                UIPromptManager.Instance.GetPromptSprite(visual.Id, defaultStyle, out Sprite sprite, out bool backing);
                prompt.SetSprite(sprite, backing);
            }
        }

        [Restores(Target, "HasPrompt")]
        public static bool HasPrompt(UIV_PromptManager self, ActorVisual visual, out UIV_Prompt prompt)
        {
            foreach (UIV_Prompt item in self.m_prompts)
            {
                if (item.BindTarget == visual)
                {
                    prompt = item;
                    return true;
                }
            }
            prompt = null;
            return false;
        }
    }
}
