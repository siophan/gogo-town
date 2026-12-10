using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Types;
using Core.Colours;
using Core.Common;
using Core.Managers;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using UnityEngine.AddressableAssets;
using CustomisationData = Core.Actors.Components.CustomisationComponent.Data;
using SpiceBindMapping = VisualSpiceBind.SpiceBindMapping;

namespace GGT.Recovery.States {
    // Core.Visuals pass 4, part B: FakeActorVisual, the ghost / preview copy of an actor's visual tree (placement
    // previews, icons, carried items). It borrows visuals from the ActorVisuals pools and hands them back on Clear.
    public static class P4VisAB {
        [Restores("Core.Visuals.FakeActorVisual", ".ctor")]
        public static void Fake_Ctor(FakeActorVisual self) {
            self.m_actors = new List<ActorVisual>();
            self.m_customisation = new Dictionary<SpiceBindMapping, CustomisationData>();
        }

        [Restores("Core.Visuals.FakeActorVisual", "get_ActorVisuals")]
        public static ActorVisuals Fake_get_ActorVisuals(FakeActorVisual self) {
            if (self.m_actorVisuals == null)
                SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out self.m_actorVisuals);
            return self.m_actorVisuals;
        }

        [Restores("Core.Visuals.FakeActorVisual", "get_UseGhostEffect")]
        public static bool Fake_get_UseGhostEffect(FakeActorVisual self) => !(self.m_type is DockableActorType);

        // Props and dockables are shown, unless the type spawns other actors.
        [Restores("Core.Visuals.FakeActorVisual", "ShouldDisplayType")]
        public static bool Fake_ShouldDisplayType(FakeActorVisual self, ActorType a_type) {
            if (a_type != null && (a_type is PropActorType || a_type is DockableActorType))
                return !a_type.HasModule<SpawnerModule>(out _);
            return false;
        }

        // Clone of a live actor: its current visual asset, its children at their local offsets, its footprint
        // rotation and its customisation.
        [Restores("Core.Visuals.FakeActorVisual", "Load")]
        public static void Fake_LoadActor(FakeActorVisual self, int a_actorToClone, bool a_isRoot, out ActorVisual a_createdVisual, bool a_clearIfRequired) {
            a_createdVisual = null;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorToClone, out Actor actor)) return;
            if (!self.ShouldDisplayType(Actor.__f_m_actorType(actor))) return;
            if (!VisualModule.Component.Components.TryGet(Actor.__f_m_id(actor), out VisualModule.Component visualComponent)) return;

            if (a_isRoot) {
                if (self.m_clonedActorId == a_actorToClone && self.m_rootVisual != null) return;
                if (a_clearIfRequired) self.Clear();
                self.m_clonedActorId = a_actorToClone;
                self.m_type = Actor.__f_m_actorType(actor);
            }

            AssetReference asset = visualComponent.Override;
            if (asset == null) return;
            if (!asset.RuntimeKeyIsValid()) return;
            if (a_isRoot) VisualModule.VisualModeSelectable.TryGetVariationIndex(a_actorToClone, out self.m_variationIndex);

            a_createdVisual = self.ActorVisuals.GetActorVisual(Actor.__f_m_actorType(actor), asset);
            a_createdVisual.gameObject.SetActive(true);

            foreach (int childId in Actor.__f_m_children(actor)) {
                self.Load(childId, false, out ActorVisual child, true);
                if (child == null) continue;
                PositionModule.Component childPosition = PositionModule.Component.Components.Get(childId);
                child.transform.SetParent(a_createdVisual.RotationTransform, false);
                Transform childTransform = child.transform;
                Vector3 zero = Vector3.zero;
                Vector3 parentLocal = a_createdVisual.RotationTransform.localPosition;
                Vector3 offsets = PositionModule.Component.LevelPosition.__f_m_localOffsets(ref PositionModule.Component.__f_m_levelPosition(ref childPosition));
                childTransform.localPosition = new Vector3(zero.x - parentLocal.x + offsets.x, zero.y - parentLocal.y + offsets.y, zero.z - parentLocal.z + offsets.z);
                child.RotationTransform.rotation = Quaternion.identity;
            }

            if (a_isRoot) a_createdVisual.transform.SetParent(self.transform, false);
            a_createdVisual.transform.localPosition = Vector3.zero;
            if (self.UseGhostEffect) a_createdVisual.ForceGhostMode();

            if (a_isRoot) {
                self.m_localRotation = FootprintModule.Component.Components.Get(a_actorToClone).LocalRotation;
                self.m_rootVisual = a_createdVisual;
                self.TryApplyRotation();
            }

            if (CustomisationComponent.Components.TryGet(a_actorToClone, out CustomisationComponent customisation))
                self.TryApplyCustomisation(a_createdVisual, ref customisation);
            else
                self.TryApplyDefaultCustomisation(Actor.__f_m_actorType(actor), a_createdVisual);

            self.m_actors.Add(a_createdVisual);
        }

        // Visual of an actor type (no live actor): the selected variation, its sub actors at their local positions.
        [Restores("Core.Visuals.FakeActorVisual", "Load")]
        public static void Fake_LoadType(FakeActorVisual self, ActorType a_type, out ActorVisual a_createdVisual, bool a_isRoot, bool a_clearIfRequired) {
            a_createdVisual = null;
            if (!self.ShouldDisplayType(a_type)) return;

            int variation = 0;
            if (a_isRoot) {
                if (self.m_type == a_type && self.m_rootVisual != null) return;
                if (a_clearIfRequired) self.Clear();
                self.m_type = a_type;
                variation = self.m_variationIndex;
            }

            if (!FakeActorVisual.TryGetAssetReference(a_type, variation, out AssetReference reference)) return;

            // approx: inlined ActorVisuals.GetActorVisual(ActorType, AssetReference) + InstantiateVisual (pool lookup by
            // runtime key, m_numLoads bookkeeping, InstantiateAsync + WaitForCompletion, Init, pool flags reset); the
            // restored method is called, which resolves the prefab without an Addressables catalog.
            a_createdVisual = self.ActorVisuals.GetActorVisual(a_type, reference);
            a_createdVisual.gameObject.SetActive(true);

            ActorType.SubActor[] subActors = a_type.m_subActors;
            for (int i = 0; i < subActors.Length; i++) {
                Vector2 subLocal = subActors[i].LocalPosition;
                self.Load(subActors[i].Type, out ActorVisual child, false, false);
                if (child == null) continue;
                child.transform.SetParent(a_createdVisual.RotationTransform, false);
                Transform childTransform = child.transform;
                Vector3 zero = Vector3.zero;
                Vector3 parentLocal = a_createdVisual.RotationTransform.localPosition;
                childTransform.localPosition = new Vector3(zero.x - parentLocal.x + subLocal.x, zero.y - parentLocal.y + 0f, zero.z - parentLocal.z + subLocal.y);
                child.RotationTransform.rotation = Quaternion.identity;
            }

            if (a_isRoot) a_createdVisual.transform.SetParent(self.transform, false);
            a_createdVisual.transform.localPosition = Vector3.zero;
            if (!(self.m_type is DockableActorType)) a_createdVisual.ForceGhostMode(); // inlined UseGhostEffect

            if (!a_isRoot) {
                self.TryApplyDefaultCustomisation(a_type, a_createdVisual);
            } else {
                self.m_rootVisual = a_createdVisual;
                self.TryApplyRotation();
                self.TryApplyCustomisation(a_type, a_createdVisual);
            }

            self.m_actors.Add(a_createdVisual);
        }

        // Selectable visuals: the variation's own asset (index clamped); every other mode: the mode's asset.
        [Restores("Core.Visuals.FakeActorVisual", "TryGetAssetReference")]
        public static bool Fake_TryGetAssetReference(ActorType a_type, int a_variationIndex, out AssetReference a_reference) {
            a_reference = null;
            if (!a_type.HasModule<VisualModule>(out VisualModule visual)) return false;

            AssetReference reference = null;
            if (visual.VisualModeType is VisualModule.VisualModeSelectable selectable) {
                VisualModule.VisualModeSelectable.Data[] visuals = selectable.Visuals;
                int index = 0;
                if (a_variationIndex >= 0) {
                    index = visuals.Length - 1;
                    if (a_variationIndex <= index) index = a_variationIndex;
                }
                reference = visuals[index].Visual;
            }
            a_reference = reference;
            if (a_reference == null) a_reference = visual.VisualModeType.GetVisualAssetReference();
            return a_reference != null;
        }

        [Restores("Core.Visuals.FakeActorVisual", "TryRefresh")]
        public static void Fake_TryRefresh(FakeActorVisual self) {
            if (self.m_rootVisual == null) return;
            self.ReturnVisuals();
            self.Load(self.m_type, out ActorVisual _, true, false);
        }

        [Restores("Core.Visuals.FakeActorVisual", "Clear")]
        public static void Fake_Clear(FakeActorVisual self) {
            self.ReturnVisuals();
            self.m_localRotation = 0;
            self.m_parentRotation = 0;
            self.m_variationIndex = 0;
            self.m_customisation.Clear();
            self.m_type = null;
            self.m_clonedActorId = -1;
        }

        // Hands every borrowed visual back to the ActorVisuals pools with its transforms reset.
        [Restores("Core.Visuals.FakeActorVisual", "ReturnVisuals")]
        public static void Fake_ReturnVisuals(FakeActorVisual self) {
            foreach (ActorVisual visual in self.m_actors) {
                visual.ForceGhostModeOff();
                visual.transform.SetParent(null, false);
                self.ActorVisuals.Return(visual);
                visual.RotationTransform.rotation = Quaternion.identity;
                visual.transform.rotation = Quaternion.identity;
                visual.transform.localPosition = Vector3.zero;
            }
            self.m_actors.Clear();
            self.m_rootVisual = null;
        }

        [Restores("Core.Visuals.FakeActorVisual", "SetVariation")]
        public static int Fake_SetVariation(FakeActorVisual self, int a_variationIndex) {
            int previous = self.m_variationIndex;
            self.m_variationIndex = a_variationIndex;
            if (previous == a_variationIndex) return a_variationIndex;
            if (self.m_rootVisual != null) {
                self.ReturnVisuals();
                self.Load(self.m_type, out ActorVisual _, true, false);
            }
            return self.m_variationIndex;
        }

        [Restores("Core.Visuals.FakeActorVisual", "SetRotation")]
        public static void Fake_SetRotation(FakeActorVisual self, int a_localRotation, int a_parentRotation) {
            self.m_localRotation = a_localRotation;
            self.m_parentRotation = a_parentRotation;
            self.TryApplyRotation();
        }

        // Wall dockables turn around the wall normal (z) on top of the parent's yaw; everything else just yaws.
        [Restores("Core.Visuals.FakeActorVisual", "TryApplyRotation")]
        public static void Fake_TryApplyRotation(FakeActorVisual self) {
            if (self.m_rootVisual == null) return;
            if (self.m_type.HasModule<DockableModule>(out DockableModule dockable) && dockable.DockableType == DockGrid.EDockType.Wall) {
                Transform rotationTransform = self.m_rootVisual.RotationTransform;
                rotationTransform.rotation = Quaternion.Euler(0f, self.m_parentRotation, self.m_localRotation);
            } else {
                Transform rotationTransform = self.m_rootVisual.RotationTransform;
                rotationTransform.rotation = Quaternion.Euler(0f, self.m_parentRotation + self.m_localRotation, 0f);
            }
        }

        [Restores("Core.Visuals.FakeActorVisual", "TryApplyCustomisation")]
        public static void Fake_TryApplyCustomisation(FakeActorVisual self, ActorVisual a_visual, ref CustomisationComponent a_component) {
            foreach (ActorVisualBind bind in a_visual.m_visualBinds) {
                if (bind is VisualSpiceBind spice) spice.ForceSet(ref a_component);
            }
        }

        // The preview's own customisation when it has one, else the module defaults.
        [Restores("Core.Visuals.FakeActorVisual", "TryApplyCustomisation")]
        public static void Fake_TryApplyCustomisation(FakeActorVisual self, ActorType a_type, ActorVisual a_visual) {
            if (!a_type.HasModule<CustomisationModule>(out CustomisationModule module)) return;
            foreach (ActorVisualBind bind in a_visual.m_visualBinds) {
                if (!(bind is VisualSpiceBind spice)) continue;
                if (self.m_customisation.Count != 0) {
                    spice.ForceSet(module, self.m_customisation);
                    continue;
                }
                ApplyDefaults(spice, module);
            }
        }

        [Restores("Core.Visuals.FakeActorVisual", "TryApplyDefaultCustomisation")]
        public static void Fake_TryApplyDefaultCustomisation(FakeActorVisual self, ActorType a_type, ActorVisual a_visual) {
            if (!a_type.HasModule<CustomisationModule>(out CustomisationModule module)) return;
            foreach (ActorVisualBind bind in a_visual.m_visualBinds) {
                if (bind is VisualSpiceBind spice) ApplyDefaults(spice, module);
            }
        }

        // Shared tail of the two methods above (the same inlined statements in both): bespoke data = the module's
        // default palette (or the empty palette) + default wallpaper, then re-evaluate the materials.
        static void ApplyDefaults(VisualSpiceBind a_spice, CustomisationModule a_module) {
            CustomisationData data = default;
            // inlined OverrideValue<ColourPalette>.GetOrElse(ColourPalette.EMPTY)
            data.Palette = a_module.DefaultPalette.Override ? OverrideValue<ColourPalette>.__f_m_value(ref a_module.DefaultPalette) : ColourPalette.EMPTY;
            data.Wallpaper = a_module.DefaultWallpaper;
            // inlined OverrideValue<CustomisationComponent.Data>.set_Value
            OverrideValue<CustomisationData>.__f_m_value(ref a_spice.m_bespokeData) = data;
            a_spice.m_bespokeData.Override = true;
            a_spice.EvaluateMaterialParams(a_spice.seedOffset);
        }

        [Restores("Core.Visuals.FakeActorVisual", "SetCustomisation")]
        public static void Fake_SetCustomisation(FakeActorVisual self, Dictionary<SpiceBindMapping, CustomisationData> a_customisation, int a_colourId) {
            self.m_customisation.Clear();
            foreach (KeyValuePair<SpiceBindMapping, CustomisationData> pair in a_customisation)
                self.m_customisation.Add(pair.Key, pair.Value);
            if (self.m_type != null && self.m_rootVisual != null) self.TryApplyCustomisation(self.m_type, self.m_rootVisual);
        }
    }
}
