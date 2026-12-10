using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers.Common;
using Core.UI.PlayerModules;
using Core.Colours;
using Core.Commands;
using Core.GameData;
using Core.Managers;
using Core.UI.Customisation;
using Core.UI.Transitions;
using Core.UI.Transitions.Types;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Data = Core.Actors.Components.CustomisationComponent.Data;
using Mapping = VisualSpiceBind.SpiceBindMapping;

namespace GGT.Recovery.States {
    // Pass par5, area "uiA": Core.Colours.CustomisationHelper (picking / applying colours and wallpapers on actors under
    // the cursor), Core.Colours.WallpaperSO (produce / collect), and small leftovers of Core.UI.Transitions and
    // Core.UI.Customisation. Translated from the native disassembly (annotated ISIL + objdump listings).
    public static class P5UiAB {
        const string CH = "Core.Colours.CustomisationHelper";
        const string WP = "Core.Colours.WallpaperSO";
        const string TT = "Core.UI.Transitions.Types.TransitionType_Trigger";

        // ---------------- CustomisationHelper ----------------

        // Raycasts the visible actors that have a CustomisationComponent (optionally only those that can take a
        // wallpaper) and resolves the spice-bind mapping of the hit part.
        [Restores(CH, "TryPickTarget")]
        public static bool TryPickTarget(Vector3 a_screenPosition, int a_player, Camera a_camera, out int a_target, out Mapping a_mapping, out string a_id, bool a_wallpaperOnly) {
            a_target = -1;
            a_mapping = Mapping.NONE;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                if (!a_wallpaperOnly)
                    VisualRaycastHelper.TryGetVisibleActorsWithComponent<CustomisationComponent>(a_player, ref actors);
                else
                    VisualRaycastHelper.TryGetVisibleActorsWithComponent<CustomisationComponent>(a_player, ref actors, new Func<int, bool>(CustomisationHelper.CanApplyWallpaper));
                VisualRaycastHelper.DoRaycast(a_camera, a_screenPosition, actors, out a_target, out a_id);
                if (a_target >= 0) {
                    a_mapping = CustomisationHelper.GetMapping(a_target, a_id);
                    return true;
                }
                return false;
            }
        }

        [Restores(CH, "CanApplyWallpaper")]
        public static bool CanApplyWallpaper(int a_arg) {
            if (CustomisationComponent.Components.TryGet(a_arg, out CustomisationComponent component))
                return component.CanSetWallpaper();
            return false;
        }

        [Restores(CH, "TryPickColour")]
        public static bool TryPickColour(Vector3 a_screenPosition, int a_player, Camera a_camera, out int a_target, out Mapping a_mapping, out ColourPalette a_palette) {
            a_palette = default;
            if (CustomisationHelper.TryPickTarget(a_screenPosition, a_player, a_camera, out a_target, out a_mapping, out string _, false))
                return CustomisationHelper.TryGetColourFromVisual(a_target, a_mapping, false, out a_palette);
            return false;
        }

        [Restores(CH, "TryApplyColour")]
        public static bool TryApplyColour(int a_playerId, int a_target, ColourPalette a_palette, Mapping a_mapping) {
            CMD_Build_Colour.Run(a_playerId, a_target, a_palette, a_mapping);
            return true;
        }

        [Restores(CH, "TryApplyColour")]
        public static bool TryApplyColourAt(Vector3 a_screenPosition, int a_playerId, Camera a_camera, ColourPalette a_palette) {
            if (CustomisationHelper.TryPickTarget(a_screenPosition, a_playerId, a_camera, out int target, out Mapping mapping, out string _, false)) {
                CMD_Build_Colour.Run(a_playerId, target, a_palette, mapping);
                return true;
            }
            return false;
        }

        [Restores(CH, "TryPickWallpaper")]
        public static bool TryPickWallpaper(Vector3 a_screenPosition, int a_player, Camera a_camera, out WallpaperSO a_wallpaper) {
            a_wallpaper = null;
            if (CustomisationHelper.TryPickTarget(a_screenPosition, a_player, a_camera, out int target, out Mapping mapping, out string _, true)) {
                a_wallpaper = CustomisationComponent.GetWallpaper(target, mapping);
                return a_wallpaper != null;
            }
            return false;
        }

        [Restores(CH, "TryApplyWallpaper")]
        public static bool TryApplyWallpaper(Vector3 a_screenPosition, int a_player, Camera a_camera, WallpaperSO a_wallpaper) {
            if (CustomisationHelper.TryPickTarget(a_screenPosition, a_player, a_camera, out int target, out Mapping mapping, out string _, true)) {
                CMD_Build_Wallpaper.Run(a_player, target, a_wallpaper, mapping);
                return true;
            }
            return false;
        }

        [Restores(CH, "ApplyWallpaper")]
        public static void ApplyWallpaper(int a_playerId, int a_target, WallpaperSO a_wallpaper, Mapping a_mapping) {
            CMD_Build_Wallpaper.Run(a_playerId, a_target, a_wallpaper, a_mapping);
        }

        [Restores(CH, "GetMapping")]
        public static Mapping GetMapping(int a_target, string a_id) {
            if (string.IsNullOrEmpty(a_id)) return Mapping.NONE;
            if (!CustomisationComponent.TryGetComponent(a_target, out CustomisationComponent component)) return Mapping.NONE;
            return component.GetSpiceBindForId(a_id); // approx: inlined CustomisationComponent.GetSpiceBindForId
        }

        [Restores(CH, "SavePalette")]
        public static void SavePalette(ColourPalette a_palette) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ColourPaletteHistory history))
                history.AddToHistory(a_palette, true);
        }

        [Restores(CH, "ReplacePalette")]
        public static void ReplacePalette(ColourPalette a_oldPalette, ColourPalette a_newPalette) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_ColourPaletteHistory history))
                history.Replace(a_oldPalette, a_newPalette); // approx: inlined GameData_ColourPaletteHistory.Replace
        }

        // The palette an actor part currently shows: the stored customisation if there is one, else the first valid
        // palette its spice binds would roll from their palette collections (same seed formula as EvaluatePalette).
        [Restores(CH, "TryGetColourFromVisual")]
        public static bool TryGetColourFromVisual(int a_actor, Mapping a_mapping, bool a_getRoot, out ColourPalette a_palette) {
            a_palette = default;
            if (a_getRoot) a_actor = Actor.GetRootActor(a_actor);
            if (CustomisationComponent.TryGetComponent(a_actor, out CustomisationComponent component)
                && component.TryGetPalette(out a_palette, a_mapping))
                return true;
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return false;
            if (!visuals.TryGetVisualForActor(a_actor, out ActorVisual visual)) return false;
            using (ThreadSafeListPool<VisualSpiceBind>.Get(out List<VisualSpiceBind> binds)) {
                visual.GetComponentsInChildren<VisualSpiceBind>(false, binds);
                foreach (VisualSpiceBind bind in binds) {
                    if (bind.m_spiceMaterialParams == null || bind.m_spiceMaterialParams.Length == 0) continue;
                    int seed = bind.MaterialSeed;
                    for (int i = 0; i < bind.m_spiceMaterialParams.Length; i++) {
                        VisualSpiceBind.MaterialParams mp = bind.m_spiceMaterialParams[i];
                        if (mp == null) continue;
                        if (mp.m_triColParam == null) continue;
                        if (mp.m_triColParam.m_paletteCollection == null) continue;
                        ColourPalette palette = mp.m_triColParam.m_paletteCollection.GetPalette(seed + (i * 9 + 17) * 2);
                        if (palette.IsValid) {
                            a_palette = palette;
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        [Restores(CH, "Clone")]
        public static void Clone(int a_from, int a_to) {
            if (CustomisationComponent.Components.TryGet(a_from, out CustomisationComponent component))
                component.CopyDataTo(a_to);
        }

        [Restores(CH, "Clone")]
        public static void CloneData(int a_from, ref Dictionary<Mapping, Data> a_data, ref int a_legacyColour) {
            a_data.Clear();
            if (CustomisationComponent.Components.TryGet(a_from, out CustomisationComponent component))
                component.CopyDataTo(ref a_data, ref a_legacyColour);
        }

        // ---------------- WallpaperSO ----------------

        // Native returns constant false.
        [Restores(WP, "get_IsHiddenContent")]
        public static bool Wallpaper_get_IsHiddenContent(WallpaperSO self) => false;

        // Native returns constant false.
        [Restores(WP, "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool Wallpaper_get_ShowInCollections(WallpaperSO self) => false;

        // A wallpaper can only be produced while it is not in the wallpaper inventory yet.
        [Restores(WP, "CanProduce")]
        public static bool Wallpaper_CanProduce(WallpaperSO self) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Wallpapers inventory)
                && !inventory.IsDiscovered(self)) // approx: inlined GameData_Inventory<T>.IsDiscovered(T)
                return true;
            return false;
        }

        // Adds the wallpaper to the target player's inventory once (serialized, amount -1, not silent).
        [Restores(WP, "Collect")]
        public static void Wallpaper_Collect(WallpaperSO self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            a_actualQuantity = 0;
            a_uid = self.GUID;
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Wallpapers inventory)
                && !inventory.IsDiscovered(self)) { // approx: inlined GameData_Inventory<T>.IsDiscovered(T)
                inventory.Add(a_targetActor, true, self, -1, false);
                a_actualQuantity = 1;
            }
        }

        [Restores(WP, "TryGetSprite")]
        public static bool Wallpaper_TryGetSprite(WallpaperSO self, out AssetReferenceSprite a_sprite) {
            a_sprite = self.m_icon;
            return true;
        }

        // Native body is a bare return.
        [Restores(WP, "OnDiscovered")]
        public static void Wallpaper_OnDiscovered(WallpaperSO self, int a_discoveredBy) { }

        // ---------------- Core.UI.Transitions ----------------

        [Restores(TT, "SetStartValues")]
        public static void Trigger_SetStartValues(TransitionType_Trigger self, UITransition a_target) {
            self.TryFire(a_target);
        }

        [Restores(TT, "SetEndValues")]
        public static void Trigger_SetEndValues(TransitionType_Trigger self, UITransition a_target) {
            self.TryFire(a_target);
        }

        // Native body is a bare return.
        [Restores(TT, "Evaluate")]
        public static void Trigger_Evaluate(TransitionType_Trigger self, UITransition a_target, float a_time) { }

        [Restores(TT, "SetToIn")]
        public static void Trigger_SetToIn(TransitionType_Trigger self, UITransition a_target) {
            self.m_lastFired = null;
        }

        [Restores(TT, "SetToOut")]
        public static void Trigger_SetToOut(TransitionType_Trigger self, UITransition a_target) {
            self.m_lastFired = null;
        }

        [Restores("Core.UI.Transitions.UITransition", "ResetState")]
        public static void Transition_ResetState(UITransition self) {
            self.State = UITransition.EState.None;
        }

        // Field initialisers: Delay = -1, Time = -1.
        [Restores("Core.UI.Transitions.UITransition/TimingData", ".ctor")]
        public static void TimingData_Ctor(UITransition.TimingData self) {
            self.Delay = -1f;
            self.Time = -1f;
        }

        // ---------------- Core.UI.Customisation ----------------

        // Field initialiser: Pivot = (0.5, 0, 0.5).
        [Restores("Core.UI.Customisation.CustomisationTargetModule", ".ctor")]
        public static void CustomisationTargetModule_Ctor(CustomisationTargetModule self) {
            self.Pivot = new Vector3(0.5f, 0f, 0.5f);
        }

        // ---------------- LogicElement_Customise ----------------
        // Logic element that opens the customisation menu on an actor (the player itself, or the first child of
        // the target whose NPC definition allows customising). Read from the LogicComponent instantiations.
        const string LEC = "Core.UI.Customisation.LogicElement_Customise";

        [Restores(LEC, ".ctor")]
        public static void Customise_Ctor(LogicElement_Customise self) {
            self.m_targetActor = new VariableActor.Ref();
        }

        [Restores(LEC, "CanExecute")]
        public static bool Customise_CanExecute<T>(LogicElement_Customise self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (agent < 1 || agent > 4) return false;
            int target = self.m_targetActor.GetValue(a_owner);
            if (target >= 1 && target <= 4) return true;
            return self.TryGetTarget(target, out int _);
        }

        [Restores(LEC, "TryGetTarget")]
        public static bool Customise_TryGetTarget<T>(LogicElement_Customise self, T a_owner, out int a_id) where T : ILogicOwner {
            int target = self.m_targetActor.GetValue(a_owner);
            if (target >= 1 && target <= 4) {
                a_id = target;
                return true;
            }
            return self.TryGetTarget(target, out a_id);
        }

        // Depth-first search of the actor and its children for one whose NPC definition has CanCustomise.
        [Restores(LEC, "TryGetTarget")]
        public static bool Customise_TryGetTargetIn(LogicElement_Customise self, int a_parent, out int a_outTarget) {
            SingletonManager<ActorManager>.Instance.TryGetActor(a_parent, out Actor actor); // approx: inlined ActorManager.TryGetActor
            if (NPCDefinitionModule.Component.Components.TryGet(a_parent, out NPCDefinitionModule.Component npc) && npc.Source.CanCustomise) {
                a_outTarget = a_parent;
                return true;
            }
            foreach (int child in Actor.__f_m_children(actor)) {
                if (self.TryGetTarget(child, out a_outTarget)) return true;
            }
            a_outTarget = -1;
            return false;
        }

        // First run: opens UIMenu_Customisation for the agent, marks the source actor as Working, and when the
        // target is a player stops it, makes it hop and turns it to face out of the source actor's footprint.
        // Later runs: finished once the menu is no longer active; then the Working state and the forced backpack
        // visibility are removed again.
        [Restores(LEC, "Execute")]
        public static bool Customise_Execute<T>(LogicElement_Customise self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            ref LogicElement_OpenMenu.LogicData data = ref self.GetStateDataRef(a_owner);
            a_success = true;
            if (data.Initialised) {
                bool done = !IUIStack.IsActive(typeof(UIMenu_Customisation), a_owner.Agent, true);
                if (done) {
                    if (ActorStateModule.Component.Components.TryGet(a_owner.Owner, out ActorStateModule.Component state)) {
                        state.States.Remove(ActorStateModule.EState.Working);
                        ActorStateModule.Component.Components.Commit(state, true);
                    }
                    if (self.TryGetTarget(a_owner, out int shown)) {
                        if (NPCDefinitionModule.Component.Components.TryGet(shown, out NPCDefinitionModule.Component npc)) {
                            NPCDefinitionModule.Component.__f_m_backpackForcedVisible(ref npc) = false;
                            npc.Commit(true);
                        }
                    }
                }
                return done;
            }

            if (!self.TryGetTarget(a_owner, out int target)) { // approx: inlined TryGetTarget<T>(T, out int)
                a_success = false;
                return true;
            }
            IUIStack.OpenAndBind(typeof(UIMenu_Customisation), a_owner.Agent, a_owner.Owner);
            data.Initialised = true;
            if (ActorStateModule.Component.Components.TryGet(a_owner.Owner, out ActorStateModule.Component working)) {
                working.States.Add(ActorStateModule.EState.Working);
                ActorStateModule.Component.Components.Commit(working, true);
            }
            if (target >= 1 && target <= 4) {
                if (MoveableModule.Component.Components.TryGet(target, out MoveableModule.Component moveable)) {
                    moveable.ClearMovement();
                    moveable.Commit(true);
                }
                FluxOp_Jump.Create(target);
                Quaternion look = Quaternion.LookRotation(new Vector3(0f, 0f, -1f));
                Quaternion footprint = Quaternion.Euler(0f, (float)PositionUtils.GetFootprintRotation(a_owner.Owner), 0f);
                RotationModule.Component.SetRotation(target, look * footprint);
                if (NPCDefinitionModule.Component.Components.TryGet(target, out NPCDefinitionModule.Component npc)) {
                    NPCDefinitionModule.Component.__f_m_backpackForcedVisible(ref npc) = true;
                    npc.Commit(true);
                }
            }
            return false;
        }
    }
}
