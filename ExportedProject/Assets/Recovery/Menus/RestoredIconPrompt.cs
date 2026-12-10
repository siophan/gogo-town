using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions;
using Core.Actors.ActionStage;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Addressable;
using Core.Common;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Player;
using Core.Tools.Extensions;
using Core.UI.Visuals.Actions;
using Core.UI.Visuals.Prompts;
using Core.Visuals.Types.Components;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.Menus {
    // Action prompt groups (ISIL Core/UI/Visuals/Actions/UIV_Action_PromptGroup*.txt) and the world icon quad
    // (ISIL Core/Visuals/Types/Components/IconDisplay.txt).
    // - UIV_Action_PromptGroup: rebuilds its prompt list from the agent's ActionTargetModule potential actions.
    // - UIV_Action_PromptGroupAttached: the same list pinned to the target actor's screen position, with a name label.
    // - IconDisplay: renderer material instance that shows an addressable sprite.
    public static class RestoredIconPrompt {
        const string PG = "Core.UI.Visuals.Actions.UIV_Action_PromptGroup";
        const string PGA = "Core.UI.Visuals.Actions.UIV_Action_PromptGroupAttached";
        const string ID = "Core.Visuals.Types.Components.IconDisplay";

        // ---------------- UIV_Action_PromptGroup ----------------
        // Fields: 0xA8 m_activePrompts, 0xB0 m_pool, 0xB8 m_mode, 0xBC m_registerWithHUD, 0xC0 m_target,
        // 0xC4 m_hasBestPosition, 0xC8 m_bestPosition (PotentialPosition, 0x98 bytes), 0x160 m_visibility,
        // 0x168 m_baseVisibilityHandleId.

        // Native only inlines the UIV_PromptGroup field initialisers (m_promptPool / m_activePrompts) and chains to
        // UIVisualBase..ctor; the placeholder already chains to the restored UIV_PromptGroup..ctor.
        [Restores(PG, ".ctor")]
        public static void PG_Ctor(UIV_Action_PromptGroup self) { }

        [Restores(PG, ".cctor")]
        public static void PG_Cctor() =>
            UIV_Action_PromptGroup.s_marker_ShouldDisplayAction = new ProfilerMarker("PromptGroup.ShouldDisplayAction");

        [Restores(PG, "SetTarget")]
        public static void PG_SetTarget(UIV_Action_PromptGroup self, int a_agent, int a_target) {
            int target = SingletonManager<ActorManager>.Instance.HasActor(a_target, true) ? a_target : -1;
            if (self.m_mode != UIV_Action_PromptGroup.EMode.Self && target <= 0) {
                self.m_target = -1;
                self.Hide(ref self.m_baseVisibilityHandleId);
                return;
            }

            ActionTargetModule.Component targetC = ActionTargetModule.Component.Components.Get(a_agent);
            Dictionary<ActionArchetype, PotentialAction.Collection> potentialActions = targetC.PotentialActions;
            if (potentialActions == null) {
                self.Hide(ref self.m_baseVisibilityHandleId);
                return;
            }

            bool changed = self.OnTargetSet(target);
            using (ThreadSafeListPool<UIV_Prompt>.Get(out List<UIV_Prompt> oldPrompts))
            using (ThreadSafeListPool<UIV_Prompt>.Get(out List<UIV_Prompt> newPrompts)) {
                oldPrompts.AddRange(self.m_activePrompts);
                self.m_hasBestPosition = false;

                foreach (KeyValuePair<ActionArchetype, PotentialAction.Collection> pair in potentialActions) {
                    PotentialAction.Collection collection = pair.Value;
                    for (int i = 0; i < collection.Count; i++) {
                        PotentialAction action = collection[i];
                        if (action.Archetype != null && action.Archetype.Definition.HideIfNotExecutable &&
                            action.ExecutionState != PotentialAction.EExecutionState.Valid) continue;
                        if (!self.ShouldDisplayAction(action, a_target, a_agent)) continue;
                        if (!action.TryGetMapping(out ActionMap.Mapping mapping)) continue;

                        if (!self.m_hasBestPosition && action.AgentId != self.m_target &&
                            PotentialAction.TryGetBestPosition(PotentialAction.__f_m_validActionPositions(action), out PotentialPosition best)) {
                            self.m_hasBestPosition = true;
                            self.m_bestPosition = best;
                        }

                        // Native inlines Add(PotentialAction, Mapping, ref, ref) here (with UIV_Prompt.Is / Set inlined too).
                        changed |= self.Add(action, mapping, ref oldPrompts, ref newPrompts);
                    }
                }

                if (self.m_mode == UIV_Action_PromptGroup.EMode.Self &&
                    SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_agent, out PlayerWrapper_Local wrapper)) {
                    changed |= self.AddInputActions(wrapper.LocalId, ref oldPrompts, ref newPrompts);
                }

                bool reposition = changed || oldPrompts.Count > 0;
                foreach (UIV_Prompt prompt in oldPrompts) {
                    // inlined ReturnPrompt(prompt, false)
                    self.m_parent.ReturnChild(prompt);
                    self.m_pool.Return(prompt);
                }

                self.m_activePrompts.Clear();
                self.m_activePrompts.AddRange(newPrompts);

                if (self.ShouldHide(a_target)) {
                    self.Hide(ref self.m_baseVisibilityHandleId);
                    return;
                }

                self.Show(ref self.m_baseVisibilityHandleId);
                foreach (UIV_Prompt prompt in self.m_activePrompts) self.RefreshPrompt(prompt);
                if (reposition) self.Reposition(self.m_activePrompts);
            }
        }

        [Restores(PG, "ShouldDisplayAction")]
        public static bool PG_ShouldDisplayAction(UIV_Action_PromptGroup self, PotentialAction a_action, int a_target, int a_agent) {
            using (UIV_Action_PromptGroup.s_marker_ShouldDisplayAction.Auto()) {
                if (a_action.IsAutoExecutable()) return false;
                switch (self.m_mode) {
                    case UIV_Action_PromptGroup.EMode.All:
                        return true;
                    case UIV_Action_PromptGroup.EMode.Self:
                        if (a_action.OwnerId != a_agent && !Actor.IsRelatedTo(a_action.OwnerId, a_agent)) return false;
                        if (ActionStageActorType.Component.Components.Has(a_action.OwnerId)) return false;
                        return a_action.ExecutionState == PotentialAction.EExecutionState.Valid;
                    case UIV_Action_PromptGroup.EMode.Other:
                        if (a_action.Archetype.ShowSelfActionOnTarget(a_target, a_agent)) return true;
                        if (a_action.OwnerId != a_target) return false;
                        return !Actor.IsRelatedTo(a_action.OwnerId, a_agent);
                    default:
                        return true;
                }
            }
        }

        [Restores(PG, "OnTargetSetInternal")]
        public static void PG_OnTargetSetInternal(UIV_Action_PromptGroup self, int a_target) { }

        // Agents (other than tourists) always keep their group visible; anything else hides when it has no prompts.
        [Restores(PG, "ShouldHide")]
        public static bool PG_ShouldHide(UIV_Action_PromptGroup self, int a_target) {
            if (a_target > 0 && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_target, out Actor actor) &&
                Actor.__f_m_actorType(actor) is AgentActorType &&
                !Actor.__f_m_actorType(actor).m_tags.Contains(EActorTag.Tourist)) {
                return false;
            }
            return self.m_activePrompts.Count == 0;
        }

        [Restores(PG, "AddInputActions")]
        public static bool PG_AddInputActions(UIV_Action_PromptGroup self, ELocalPlayerId a_owner,
            ref List<UIV_Prompt> a_oldPrompts, ref List<UIV_Prompt> a_newPrompts) {
            PlayerInputSubManager.Data data = PlayerInputSubManager.Instance.GetInputData(a_owner);
            if (data == null || data.Action == null) return false;
            bool added = false;
            foreach (ActionArchetype.Def def in data.Action.GetExtraActions()) {
                added |= self.Add(def, ref a_oldPrompts, ref a_newPrompts);
            }
            return added;
        }

        [Restores(PG, "Add")]
        public static bool PG_Add_Def(UIV_Action_PromptGroup self, ActionArchetype.Def a_archetype,
            ref List<UIV_Prompt> a_oldPrompts, ref List<UIV_Prompt> a_newPrompts) {
            for (int i = 0; i < a_oldPrompts.Count; i++) {
                UIV_Prompt prompt = a_oldPrompts[i];
                if (!a_archetype.Equals(prompt.m_archetype)) continue;   // inlined UIV_Prompt.Is(Def)
                a_oldPrompts.RemoveAt(i);
                a_newPrompts.Add(prompt);
                return prompt.Set(a_archetype);
            }
            UIV_Prompt created = self.GetPrompt();
            created.Set(a_archetype);
            a_newPrompts.Add(created);
            return true;
        }

        [Restores(PG, "Add")]
        public static bool PG_Add_Action(UIV_Action_PromptGroup self, PotentialAction a_potentialAction, ActionMap.Mapping a_mapping,
            ref List<UIV_Prompt> a_oldPrompts, ref List<UIV_Prompt> a_newPrompts) {
            if (a_mapping.Hide) return false;
            a_potentialAction.GetInputPrompt(out InputActionReference reference);   // inlined natively
            for (int i = 0; i < a_oldPrompts.Count; i++) {
                UIV_Prompt prompt = a_oldPrompts[i];
                if (!prompt.Is(a_potentialAction, a_mapping, reference)) continue;
                a_oldPrompts.RemoveAt(i);
                a_newPrompts.Add(prompt);
                return prompt.Set(a_potentialAction, a_mapping, reference);
            }
            UIV_Prompt created = self.GetPrompt();
            created.Set(a_potentialAction, a_mapping, reference);
            a_newPrompts.Add(created);
            return true;
        }

        // Valid / Potential_When_Activated prompts are fully opaque, the others are half transparent.
        [Restores(PG, "RefreshPrompt")]
        public static void PG_RefreshPrompt(UIV_Action_PromptGroup self, UIV_Prompt a_prompt) {
            CanvasGroup group = a_prompt.Group;
            PotentialAction.EExecutionState state = a_prompt.m_executionState;
            group.alpha = state == PotentialAction.EExecutionState.Valid ||
                          state == PotentialAction.EExecutionState.Potential_When_Activated ? 1f : 0.5f;
        }

        // ---------------- UIV_Action_PromptGroupAttached ----------------
        // Fields: 0x170 m_label, 0x178 m_worldOffset, 0x184 m_screenOffset, 0x190 m_pivot, 0x198 m_visibilityHandle.

        // Same as the base class: only inlined base field initialisers.
        [Restores(PGA, ".ctor")]
        public static void PGA_Ctor(UIV_Action_PromptGroupAttached self) { }

        [Restores(PGA, "OnTargetSetInternal")]
        public static void PGA_OnTargetSetInternal(UIV_Action_PromptGroupAttached self, int a_target) {
            if (self.m_label == null) return;
            if (self.m_mode == UIV_Action_PromptGroup.EMode.Self) {
                self.m_label.Clear();
                return;
            }
            // inlined LocalizedTextComponent.Set(text, ELocalPlayerId.None)
            self.m_label.Set(ActorUtils.GetActorName(a_target, false), ELocalPlayerId.None);
        }

        [Restores(PGA, "DoLateUpdateInternal")]
        public static void PGA_DoLateUpdateInternal(UIV_Action_PromptGroupAttached self, float a_deltaTime) {
            if (self.m_target > 0 && PosC.Components.TryGet(self.m_target, out PosC _)) {
                Vector3 attach = self.GetAttachPosition(out Vector2 uiOffset);
                Vector3 world = new Vector3(self.m_worldOffset.x + attach.x, self.m_worldOffset.y + attach.y, self.m_worldOffset.z + attach.z);
                if (self.TryGetWorldToScreenPoint(world, out Vector2 screen)) {
                    self.Show(ref self.m_visibilityHandle);
                    Vector3 local = self.m_parent.RectTransform.InverseTransformPoint(new Vector3(screen.x, screen.y, 0f));
                    self.m_pivot.anchoredPosition = new Vector2(
                        local.x + self.m_screenOffset.x + uiOffset.x,
                        local.y + self.m_screenOffset.y + uiOffset.y);
                    return;
                }
            }
            self.Hide(ref self.m_visibilityHandle);
        }

        // World position the group is pinned to: the best action position when one was found by SetTarget, otherwise
        // the target's grid position plus the offsets of its ActionPositionModule trigger.
        [Restores(PGA, "GetAttachPosition")]
        public static Vector3 PGA_GetAttachPosition(UIV_Action_PromptGroupAttached self, out Vector2 a_uiOffsetOut) {
            if (!self.m_hasBestPosition) {
                a_uiOffsetOut = Vector2.zero;
                PosC.Components.TryGet(self.m_target, out PosC posC);   // result ignored natively
                Vector3 position = posC.GridWorldPosition;
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.m_target, out Actor actor) &&
                    Actor.__f_m_actorType(actor).HasModule(out ActionPositionModule module) &&
                    module.TriggerPosition.Override) {
                    TriggerPosition trigger = module.TriggerPosition.Value;
                    Vector3 offset = trigger.WorldspaceUIOffset.GetOrElse(Vector3.zero);
                    // m_bestPosition is stale / default here; native reads its OwnerId anyway.
                    if (FootprintModule.Component.Components.TryGet(self.m_bestPosition.OwnerId, out FootprintModule.Component footprint) &&
                        footprint.LocalRotation != 0) {
                        Vector2 rotated = Vector2Extensions.RotateAroundPoint(new Vector2(offset.x, offset.z), Vector2.zero, footprint.LocalRotation);
                        offset.x = rotated.x;
                        offset.z = rotated.y;
                    }
                    a_uiOffsetOut = trigger.UIOffset.GetOrElse(Vector2.zero);
                    position = new Vector3(position.x + offset.x, position.y + offset.y, position.z + offset.z);
                }
                return position;
            }

            Vector3 bestOffset = self.m_bestPosition.TriggerPos.WorldspaceUIOffset.GetOrElse(Vector3.zero);
            if (FootprintModule.Component.Components.TryGet(self.m_bestPosition.OwnerId, out FootprintModule.Component bestFootprint) &&
                bestFootprint.LocalRotation != 0) {
                Vector2 rotated = Vector2Extensions.RotateAroundPoint(new Vector2(bestOffset.x, bestOffset.z), Vector2.zero, bestFootprint.LocalRotation);
                bestOffset.x = rotated.x;
                bestOffset.z = rotated.y;
            }
            a_uiOffsetOut = self.m_bestPosition.TriggerPos.UIOffset.GetOrElse(Vector2.zero);
            Vector3 worldPosition = self.m_bestPosition.WorldPosition;
            return new Vector3(bestOffset.x + worldPosition.x, bestOffset.y + worldPosition.y, bestOffset.z + worldPosition.z);
        }

        // ---------------- IconDisplay ----------------
        // Fields: 0x20 m_iconRendererRef, 0x28 m_emptyTexture, 0x30 m_materialIndex, 0x38 m_iconMatInstance,
        // 0x40 m_cachedSprite, 0x48 Owner (auto property, already working). Statics: s_svIconTexture, s_svColor.

        [Restores(ID, ".ctor")]
        public static void Icon_Ctor(IconDisplay self) { }

        [Restores(ID, ".cctor")]
        public static void Icon_Cctor() {
            IconDisplay.s_svIconTexture = Shader.PropertyToID("_AlbedoMap");
            IconDisplay.s_svColor = Shader.PropertyToID("_AlbedoColor");
        }

        [Restores(ID, "get_CachedSprite")]
        public static AddressableLoad<AssetReferenceSprite, Sprite> Icon_get_CachedSprite(IconDisplay self) {
            if (self.m_cachedSprite == null) {
                self.m_cachedSprite = new AddressableLoad<AssetReferenceSprite, Sprite>();
                self.m_cachedSprite.OnLoadComplete.AddListener(new Action<Sprite>(self.SetImage));
            }
            return self.m_cachedSprite;
        }

        // Lazily replaces the renderer's shared material at m_materialIndex with a private copy.
        [Restores(ID, "get_IconMatInstance")]
        public static Material Icon_get_IconMatInstance(IconDisplay self) {
            if (self.m_iconMatInstance == null) {
                if (self.m_materialIndex < 0 || self.m_materialIndex >= self.m_iconRendererRef.sharedMaterials.Length) {
                    Log.Error(string.Format("Material index is out of range :: {0} vs {1}",
                        self.m_materialIndex, self.m_iconRendererRef.sharedMaterials.Length), self);
                    return null;
                }
                self.m_iconMatInstance = new Material(self.m_iconRendererRef.sharedMaterials[self.m_materialIndex]);
                Material[] materials = self.m_iconRendererRef.sharedMaterials;
                materials[self.m_materialIndex] = self.m_iconMatInstance;
                self.m_iconRendererRef.sharedMaterials = materials;
            }
            return self.m_iconMatInstance;
        }

        [Restores(ID, "OnDestroy")]
        public static void Icon_OnDestroy(IconDisplay self) {
            self.CachedSprite.ReleaseBound(true);
            if (self.m_iconMatInstance != null) UnityEngine.Object.Destroy(self.m_iconMatInstance);
        }

        [Restores(ID, "Set")]
        public static void Icon_Set(IconDisplay self, AssetReferenceSprite a_sprite) {
            self.SetToEmpty();
            self.CachedSprite.Load(a_sprite);
        }

        [Restores(ID, "SetImage")]
        public static void Icon_SetImage(IconDisplay self, Sprite a_sprite) {
            Material material = self.IconMatInstance;
            int id = IconDisplay.s_svIconTexture;
            material.SetTexture(id, a_sprite != null ? a_sprite.texture : null);
        }

        [Restores(ID, "SetColorMul")]
        public static void Icon_SetColorMul(IconDisplay self, Color a_color) =>
            self.IconMatInstance.SetColor(IconDisplay.s_svColor, a_color);

        [Restores(ID, "SetToEmpty")]
        public static void Icon_SetToEmpty(IconDisplay self) {
            self.CachedSprite.ReleaseBound(false);
            self.IconMatInstance.SetTexture(IconDisplay.s_svIconTexture, self.m_emptyTexture);
        }

        [Restores(ID, "OnTakenFromPool")]
        public static void Icon_OnTakenFromPool(IconDisplay self) { }

        [Restores(ID, "OnReturnToPool")]
        public static void Icon_OnReturnToPool(IconDisplay self) => self.SetToEmpty();

        // ---------------- leaf outside the area (rule 4) ----------------
        // PotentialAction.GetInputPrompt: every prompt added from a potential action gets its input glyph from here
        // (native inlines it into UIV_Action_PromptGroup.Add). Fields: 0x10 m_mode, 0x20 m_logic, 0x30 m_mapping;
        // ActionLogic 0x40 CustomActionPrompt.
        [Restores("Core.Actors.Actions.PotentialAction", "GetInputPrompt")]
        public static bool PA_GetInputPrompt(PotentialAction self, out InputActionReference a_reference) {
            a_reference = null;
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef: {
                    ActionDef.ActionLogic logic = PotentialAction.__f_m_logic(self);
                    if (logic.CustomActionPrompt.Override) {
                        a_reference = OverrideValue<InputActionReference>.__f_m_value(ref logic.CustomActionPrompt);
                        return true;
                    }
                    ActionMap.Mapping mapping = PotentialAction.__f_m_mapping(self);
                    if (mapping != null) {
                        a_reference = mapping.ActionReference;
                        return true;
                    }
                    return false;
                }
                case PotentialAction.EMode.Inline:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
