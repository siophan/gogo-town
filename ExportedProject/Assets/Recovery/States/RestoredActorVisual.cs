using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Audio;
using Core.Grids;
using Core.Maintenance;
using Core.Networking;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AddressableAssets;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // ActorVisual (base MonoBehaviour for every actor's model) plus VisualModule / VisualModule.Component and the
    // VisualMode variants, translated from native code.
    public static class RestoredActorVisual {
        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        static bool KeyEquals(AssetReference a, AssetReference b) =>
            a.RuntimeKey.ToString() == b.RuntimeKey.ToString();

        // =====================================================================================
        // VisualModule
        // =====================================================================================
        [Restores("Core.Actors.Modules.VisualModule", ".ctor")]
        public static void VisualModule_Ctor(VisualModule self) => self.Name = "Visual";

        [Restores("Core.Actors.Modules.VisualModule", "get_Components")]
        public static ComponentCollection<VisualModule.Component> VisualModule_Components() => VisualModule.Component.Components;

        [Restores("Core.Actors.Modules.VisualModule", "get_Id")]
        public static string VisualModule_Id(VisualModule self) => self.Name;

        [Restores("Core.Actors.Modules.VisualModule", "GetIconVisual")]
        public static AssetReference VisualModule_GetIconVisual(VisualModule self, ActorType a_actorType, bool a_allowRandomised) {
            var mode = self.VisualModeType;
            if (mode == null) return null;
            return a_allowRandomised ? mode.GetVisualAssetReference() : mode.GetFirstVisualAssetReference();
        }

        [Restores("Core.Actors.Modules.VisualModule", "InitInternal")]
        public static void VisualModule_InitInternal(VisualModule self, Actor a_actor) {
            var component = new VisualModule.Component {
                Source = self,
                Override = self.VisualModeType?.GetVisualAssetReference(),
            };
            VisualModule.Component.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        [Restores("Core.Actors.Modules.VisualModule", "ValidateModule")]
        public static bool VisualModule_ValidateModule(VisualModule self, out string a_reason) {
            a_reason = "";
            return true;
        }

        // ---------------- VisualMode variants ----------------
        [Restores("Core.Actors.Modules.VisualModule/VisualModeNone", "GetVisualAssetReference")]
        public static AssetReference ModeNone_Get(VisualModule.VisualModeNone self) => null;

        [Restores("Core.Actors.Modules.VisualModule/VisualModeNone", "GetFirstVisualAssetReference")]
        public static AssetReference ModeNone_GetFirst(VisualModule.VisualModeNone self) => null;

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSingle", "GetVisualAssetReference")]
        public static AssetReference ModeSingle_Get(VisualModule.VisualModeSingle self) => self.Visual;

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSingle", "GetFirstVisualAssetReference")]
        public static AssetReference ModeSingle_GetFirst(VisualModule.VisualModeSingle self) => self.Visual;

        [Restores("Core.Actors.Modules.VisualModule/VisualModeRandom", "GetVisualAssetReference")]
        public static AssetReference ModeRandom_Get(VisualModule.VisualModeRandom self) {
            var visuals = self.RandomVisuals;
            if (visuals == null) return null;
            return visuals[Rando.transitory.Next(0, visuals.Length)];
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeRandom", "GetFirstVisualAssetReference")]
        public static AssetReference ModeRandom_GetFirst(VisualModule.VisualModeRandom self) {
            var visuals = self.RandomVisuals;
            return visuals != null && visuals.Length != 0 ? visuals[0] : null;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeRandomWeighted", "GetVisualAssetReference")]
        public static AssetReference ModeRandomWeighted_Get(VisualModule.VisualModeRandomWeighted self) {
            ref var bag = ref VisualModule.VisualModeRandomWeighted.__f_m_localShuffleBag(self);
            bag ??= new Rando.ShuffleBag<AssetReferenceGameObject>(self.RandomVisuals);
            return bag.GetRandom(UnityEngine.Random.value);
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeRandomWeighted", "GetFirstVisualAssetReference")]
        public static AssetReference ModeRandomWeighted_GetFirst(VisualModule.VisualModeRandomWeighted self) {
            var visuals = self.RandomVisuals;
            return visuals != null && visuals.Length != 0 ? visuals[0].item : null;
        }

        // ---------------- VisualModeSelectable ----------------
        static VisualModule.VisualModeSelectable SelectableOf(ActorType a_type) {
            if (a_type == null) return null;
            return a_type.GetModule<VisualModule>()?.VisualModeType as VisualModule.VisualModeSelectable;
        }

        static int ClampIndex(VisualModule.VisualModeSelectable.Data[] a_visuals, int a_index) =>
            a_index < 0 ? 0 : (a_index > a_visuals.Length - 1 ? a_visuals.Length - 1 : a_index);

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "HasVisualVariants")]
        public static bool Selectable_HasVisualVariants(ActorType a_type) {
            var selectable = SelectableOf(a_type);
            return selectable != null && selectable.Visuals.Length > 1;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetData")]
        public static VisualModule.VisualModeSelectable.Data Selectable_GetData(VisualModule.VisualModeSelectable self, int a_index) {
            var visuals = self.Visuals;
            return visuals == null ? null : visuals[ClampIndex(visuals, a_index)];
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetVisualAssetReference")]
        public static AssetReference Selectable_Get(VisualModule.VisualModeSelectable self) => self.GetFirstVisualAssetReference();

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetFirstVisualAssetReference")]
        public static AssetReference Selectable_GetFirst(VisualModule.VisualModeSelectable self) {
            var visuals = self.Visuals;
            if (visuals == null || visuals.Length == 0) return null;
            return visuals[0].Visual;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TryGetIndex")]
        public static bool Selectable_TryGetIndex(VisualModule.VisualModeSelectable self, AssetReference a_reference, out int a_index) {
            var visuals = self.Visuals;
            for (int i = 0; i < visuals.Length; i++) {
                if (KeyEquals(visuals[i].Visual, a_reference)) { a_index = i; return true; }
            }
            a_index = -1;
            return false;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetNext")]
        public static AssetReference Selectable_GetNext(VisualModule.VisualModeSelectable self, AssetReference a_current) {
            if (!self.TryGetIndex(a_current, out int index)) index = 0;
            index = MathsHelper.Wrap(index + 1, 0, self.Visuals.Length - 1);
            return self.Visuals[index].Visual;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetNext")]
        public static AssetReference Selectable_GetNext(VisualModule.VisualModeSelectable self, int a_current, out int a_index) {
            a_index = MathsHelper.Wrap(a_current + 1, 0, self.Visuals.Length - 1);
            return self.Visuals[a_index].Visual;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetIcon")]
        public static AssetReferenceSprite Selectable_GetIcon(ActorType a_data, int a_variationIndex) {
            if (a_data == null) return null;
            var selectable = a_data.GetModule<VisualModule>()?.VisualModeType as VisualModule.VisualModeSelectable;
            if (selectable == null) return null;
            var visuals = selectable.Visuals;
            return visuals[ClampIndex(visuals, a_variationIndex)].Icon;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "GetVisual")]
        public static AssetReferenceGameObject Selectable_GetVisual(VisualModule a_visualCSource, int a_variationIndex) {
            var selectable = a_visualCSource.VisualModeType as VisualModule.VisualModeSelectable;
            if (selectable == null) return null;
            var visuals = selectable.Visuals;
            return visuals[ClampIndex(visuals, a_variationIndex)].Visual;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TryCycleVisual")]
        public static bool Selectable_TryCycleVisual(int a_from, int a_currentVariation, out int a_nextVariation) =>
            VisualModule.VisualModeSelectable.TryCycleVisual(SingletonManager<ActorManager>.Instance.GetActorType(a_from), a_currentVariation, out a_nextVariation);

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TryCycleVisual")]
        public static bool Selectable_TryCycleVisual(ActorType a_actorType, int a_currentVariation, out int a_nextVariation) {
            a_nextVariation = -1;
            var selectable = SelectableOf(a_actorType);
            if (selectable == null) return false;
            a_nextVariation = MathsHelper.Wrap(a_currentVariation + 1, 0, selectable.Visuals.Length - 1);
            return selectable.Visuals[a_nextVariation] != null;
        }

        static bool TryGetSelectable(int a_actorId, out VisualModule.Component a_component, out VisualModule.VisualModeSelectable a_selectable) {
            a_selectable = null;
            if (!VisualModule.Component.Components.TryGet(a_actorId, out a_component)) return false;
            a_selectable = a_component.Source.VisualModeType as VisualModule.VisualModeSelectable;
            return a_selectable != null;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TryCopyVisualVariation")]
        public static void Selectable_TryCopyVisualVariation(int a_from, int a_to) {
            var actors = SingletonManager<ActorManager>.Instance;
            var fromType = actors.GetActorType(a_from);
            var toType = actors.GetActorType(a_to);
            if (fromType is ConstructionActorType fromConstruction) {
                VisualModule.ConstructionVisualVariationCopy(a_from, a_to, true, fromConstruction);
                return;
            }
            if (toType is ConstructionActorType toConstruction) {
                VisualModule.ConstructionVisualVariationCopy(a_from, a_to, false, toConstruction);
                return;
            }
            if (fromType != toType) return;
            if (!TryGetSelectable(a_from, out var from, out _)) return;
            if (!TryGetSelectable(a_to, out var to, out _)) return;
            if (to.Override == from.Override) return;
            to.Override = from.Override;
            VisualModule.Component.Components.Commit(to, true);
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TryGetVariationIndex")]
        public static bool Selectable_TryGetVariationIndex(int a_from, out int a_index) {
            a_index = 0;
            if (!TryGetSelectable(a_from, out var component, out var selectable)) return false;
            return selectable.TryGetIndex(component.Override, out a_index);
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TryGetNextIndex")]
        public static bool Selectable_TryGetNextIndex(int a_from, out int a_index) {
            a_index = 0;
            if (!TryGetSelectable(a_from, out var component, out var selectable)) return false;
            if (!selectable.TryGetIndex(component.Override, out a_index)) return false;
            a_index++;
            // approx: a BaseExtensions helper follows the increment (inlined; no visible effect besides a null check).
            if (selectable.Visuals == null) throw new NullReferenceException();
            return true;
        }

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable", "TrySetIndex")]
        public static bool Selectable_TrySetIndex(int a_actorId, int a_variation) {
            if (!TryGetSelectable(a_actorId, out var component, out var selectable)) return false;
            if (a_variation < 0 || a_variation > selectable.Visuals.Length - 1) return false;
            var visual = selectable.Visuals[a_variation].Visual;
            if (KeyEquals(visual, component.Override)) return false;
            component.Override = visual;
            VisualModule.Component.Components.Commit(component, true);
            return true;
        }

        // ---------------- VisualModeSelectable.Data ----------------
        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable/Data", "GetSpriteRef")]
        public static AssetReferenceSprite SelectableData_GetSpriteRef(VisualModule.VisualModeSelectable.Data self) =>
            VisualModule.VisualModeSelectable.Data.__f_m_icon(self);

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable/Data", "get_Icon")]
        public static AssetReferenceSprite SelectableData_Icon(VisualModule.VisualModeSelectable.Data self) =>
            VisualModule.VisualModeSelectable.Data.__f_m_icon(self);

        [Restores("Core.Actors.Modules.VisualModule/VisualModeSelectable/Data", "get_DisplayName")]
        public static Core.Localization.LocalizedString SelectableData_DisplayName(VisualModule.VisualModeSelectable.Data self) =>
            Core.Localization.LocalizedString.Empty;

        // =====================================================================================
        // VisualModule.Component
        // =====================================================================================
        [Restores("Core.Actors.Modules.VisualModule/Component", ".cctor")]
        public static void Component_Cctor() {
            var collection = new ComponentCollection<VisualModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            VisualModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_SystemType")]
        public static Type Component_SystemType(ref VisualModule.Component self) => typeof(VisualModule.Component);

        [Restores("Core.Actors.Modules.VisualModule/Component", "TryGet")]
        public static bool Component_TryGet(ref VisualModule.Component self, int a_actorId) =>
            VisualModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.VisualModule/Component", "Remove")]
        public static void Component_Remove(ref VisualModule.Component self, int a_actorId) =>
            VisualModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.VisualModule/Component", "Add")]
        public static void Component_Add(ref VisualModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            VisualModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.VisualModule/Component", "Commit")]
        public static void Component_Commit(ref VisualModule.Component self, bool a_triggerChangeEvent) =>
            VisualModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.VisualModule/Component", "TryGetInChildren")]
        public static bool Component_TryGetInChildren(ref VisualModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = VisualModule.Component.Components.TryGetInChildren(a_parentId, out VisualModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.VisualModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Component_GetComponentsCopy(ref VisualModule.Component self) =>
            ComponentCollection<VisualModule.Component>.GetComponentsCopy(VisualModule.Component.Components);

        [Restores("Core.Actors.Modules.VisualModule/Component", "WriteComponents")]
        public static void Component_WriteComponents(ref VisualModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<VisualModule.Component>.WriteComponents(VisualModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.VisualModule/Component", "SetComponents")]
        public static void Component_SetComponents(ref VisualModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<VisualModule.Component>.SetComponents(VisualModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.VisualModule/Component", "ClearComponents")]
        public static void Component_ClearComponents(ref VisualModule.Component self) =>
            VisualModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.VisualModule/Component", "Dispose")]
        public static void Component_Dispose(ref VisualModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.VisualModule/Component", "Serialize")]
        public static void Component_Serialize(ref VisualModule.Component self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.VisualModule/Component", "SerializeChild")]
        public static void Component_SerializeChild(ref VisualModule.Component self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref VisualModule.Component.__f_ShouldHideSelf(ref self), false);
            a_serializer.AddBool(14, ref VisualModule.Component.__f_ShouldHide(ref self), false);
            a_serializer.AddAssetReference(14, ref self.Override);
            if (self.Override == null) self.RerollOverride();
        }

        [Restores("Core.Actors.Modules.VisualModule/Component", "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref VisualModule.Component self) { }

        [Restores("Core.Actors.Modules.VisualModule/Component", "IsValidComponent")]
        public static bool Component_IsValidComponent(ref VisualModule.Component self) => !ReferenceEquals(self.Source, null);

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_Asset")]
        public static AssetReference Component_Asset(ref VisualModule.Component self) => self.Override;

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_IsVisible")]
        public static bool Component_IsVisible(ref VisualModule.Component self) => self.State == VisualModule.Component.EState.Visible;

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_IsHidden")]
        public static bool Component_IsHidden(ref VisualModule.Component self) => self.State == VisualModule.Component.EState.Hidden;

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_IsNew")]
        public static bool Component_IsNew(ref VisualModule.Component self) => self.State == VisualModule.Component.EState.Created;

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_Enabled")]
        public static bool Component_Enabled(ref VisualModule.Component self) =>
            !VisualModule.Component.__f_ShouldHide(ref self) && !VisualModule.Component.__f_ShouldHideSelf(ref self);

        [Restores("Core.Actors.Modules.VisualModule/Component", "get_ActorId")]
        public static int Component_ActorId(ref VisualModule.Component self) => VisualModule.Component.__bf_ActorId(ref self);

        [Restores("Core.Actors.Modules.VisualModule/Component", "set_ActorId")]
        public static void Component_SetActorId(ref VisualModule.Component self, int value) => VisualModule.Component.__bf_ActorId(ref self) = value;

        [Restores("Core.Actors.Modules.VisualModule/Component", "GetValue")]
        public static T Component_GetValue<T>(ref VisualModule.Component self, string a_command, T a_default) => a_default;

        [Restores("Core.Actors.Modules.VisualModule/Component", "ShowHide")]
        public static void Component_ShowHide(int a_actorId, bool a_show, bool a_includeChildren) {
            if (!VisualModule.Component.Components.TryGet(a_actorId, out var component)) return;
            VisualModule.Component.__f_ShouldHideSelf(ref component) = !a_show;
            VisualModule.Component.Components.Commit(component, true);
            if (a_includeChildren) VisualModule.Component.ShowHideChildren(a_actorId, a_show);
        }

        [Restores("Core.Actors.Modules.VisualModule/Component", "ShowHideChildren")]
        public static void Component_ShowHideChildren(int a_actorId, bool a_show) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out var actor)) return;
            foreach (int child in Actor.__f_m_children(actor)) {
                if (!VisualModule.Component.Components.TryGet(child, out var component)) continue;
                VisualModule.Component.__f_ShouldHide(ref component) = !a_show;
                VisualModule.Component.Components.Commit(component, true);
                VisualModule.Component.ShowHideChildren(child, a_show);
            }
        }

        [Restores("Core.Actors.Modules.VisualModule/Component", "RerollOverride")]
        public static void Component_RerollOverride(ref VisualModule.Component self) =>
            self.Override = self.Source?.VisualModeType?.GetVisualAssetReference();

        // =====================================================================================
        // ActorVisual
        // =====================================================================================
        [Restores("Core.Visuals.Types.ActorVisual", ".ctor")]
        public static void ActorVisual_Ctor(ActorVisual self) {
            self.m_visualBinds = new List<ActorVisualBind>();
            self.m_transformDirtyFrames = 1;
        }

        [Restores("Core.Visuals.Types.ActorVisual", ".cctor")]
        public static void ActorVisual_Cctor() {
            ActorVisual.s_syncTransformPriorityMarker = new ProfilerMarker(ProfilerCategory.Render, "SyncTransform");
            ActorVisual.s_syncTransformPriorityMarker_OnPosUpdated = new ProfilerMarker(ProfilerCategory.Render, "SyncTransform_OnPosUpdated");
            ActorVisual.s_ghostingBitMask = 2;
            ActorVisual.s_syncTransformSimDirty = new ProfilerMarker(ProfilerCategory.Render, "SyncTransform_Sim.Dirty");
        }

        // ---------------- properties ----------------
        [Restores("Core.Visuals.Types.ActorVisual", "get_Parent")]
        public static ActorVisuals ActorVisual_Parent(ActorVisual self) => ActorVisual.__bf_Parent(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_Parent")]
        public static void ActorVisual_SetParent(ActorVisual self, ActorVisuals value) => ActorVisual.__bf_Parent(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_Grid")]
        public static GridManager.Grid ActorVisual_Grid(ActorVisual self) => ActorVisual.__bf_Grid(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_Grid")]
        public static void ActorVisual_SetGridProp(ActorVisual self, GridManager.Grid value) => ActorVisual.__bf_Grid(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_Id")]
        public static int ActorVisual_Id(ActorVisual self) => ActorVisual.__bf_Id(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_Id")]
        public static void ActorVisual_SetId(ActorVisual self, int value) => ActorVisual.__bf_Id(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_Type")]
        public static ActorType ActorVisual_Type(ActorVisual self) => ActorVisual.__bf_Type(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_Type")]
        public static void ActorVisual_SetType(ActorVisual self, ActorType value) => ActorVisual.__bf_Type(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_RuntimeKey")]
        public static string ActorVisual_RuntimeKey(ActorVisual self) => ActorVisual.__bf_RuntimeKey(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_RuntimeKey")]
        public static void ActorVisual_SetRuntimeKey(ActorVisual self, string value) => ActorVisual.__bf_RuntimeKey(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_IsPooled")]
        public static bool ActorVisual_IsPooled(ActorVisual self) => ActorVisual.__bf_IsPooled(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_IsPooled")]
        public static void ActorVisual_SetIsPooled(ActorVisual self, bool value) => ActorVisual.__bf_IsPooled(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_FromPoolType")]
        public static ActorVisual.PoolType ActorVisual_FromPoolType(ActorVisual self) => ActorVisual.__bf_FromPoolType(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_FromPoolType")]
        public static void ActorVisual_SetFromPoolType(ActorVisual self, ActorVisual.PoolType value) => ActorVisual.__bf_FromPoolType(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_UseSampledYPos")]
        public static bool ActorVisual_UseSampledYPos(ActorVisual self) => false;
        [Restores("Core.Visuals.Types.ActorVisual", "get_TransformCache")]
        public static Transform ActorVisual_TransformCache(ActorVisual self) => self.m_transformCache;
        [Restores("Core.Visuals.Types.ActorVisual", "get_CameraTargetPosition")]
        public static Vector3 ActorVisual_CameraTargetPosition(ActorVisual self) => self.m_transformCache.position;
        [Restores("Core.Visuals.Types.ActorVisual", "get_NeedsScaleReset")]
        public static bool ActorVisual_NeedsScaleReset(ActorVisual self) => ActorVisual.__bf_NeedsScaleReset(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_NeedsScaleReset")]
        public static void ActorVisual_SetNeedsScaleResetProp(ActorVisual self, bool value) => ActorVisual.__bf_NeedsScaleReset(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "SetNeedsScaleReset")]
        public static void ActorVisual_SetNeedsScaleReset(ActorVisual self, bool a_set) => ActorVisual.__bf_NeedsScaleReset(self) = a_set;

        [Restores("Core.Visuals.Types.ActorVisual", "get_RotationTransform")]
        public static Transform ActorVisual_RotationTransform(ActorVisual self) {
            var rotation = self.m_rotationTransform;
            return rotation != null ? rotation : self.transform;
        }

        [Restores("Core.Visuals.Types.ActorVisual", "get_VisualBinds")]
        public static List<ActorVisualBind> ActorVisual_VisualBinds(ActorVisual self) => self.m_visualBinds;
        [Restores("Core.Visuals.Types.ActorVisual", "get_UsesOcclusionLOD")]
        public static bool ActorVisual_UsesOcclusionLOD(ActorVisual self) => false;
        [Restores("Core.Visuals.Types.ActorVisual", "get_IsOccluded")]
        public static bool ActorVisual_IsOccluded(ActorVisual self) => ActorVisual.__bf_IsOccluded(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_IsOccluded")]
        public static void ActorVisual_SetIsOccluded(ActorVisual self, bool value) => ActorVisual.__bf_IsOccluded(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "OnUnoccluded")]
        public static void ActorVisual_OnUnoccluded(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "get_OverrideLOD")]
        public static bool ActorVisual_OverrideLOD(ActorVisual self) => ActorVisual.__bf_OverrideLOD(self);
        [Restores("Core.Visuals.Types.ActorVisual", "set_OverrideLOD")]
        public static void ActorVisual_SetOverrideLOD(ActorVisual self, bool value) => ActorVisual.__bf_OverrideLOD(self) = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_TransformDirty")]
        public static bool ActorVisual_TransformDirty(ActorVisual self) => self.m_transformDirtyFrames > 0;

        [Restores("Core.Visuals.Types.ActorVisual", "SetDirty")]
        public static void ActorVisual_SetDirty(ActorVisual self, int a_numFrames) {
            ref int frames = ref self.m_transformDirtyFrames;
            frames = Math.Max(frames, a_numFrames);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "set_TransformUpdateMode")]
        public static void ActorVisual_SetTransformUpdateMode(ActorVisual self, ActorVisual.ETransformUpdateMode value) => self.m_transformUpdateMode = value;
        [Restores("Core.Visuals.Types.ActorVisual", "get_TransformUpdateMode")]
        public static ActorVisual.ETransformUpdateMode ActorVisual_TransformUpdateMode(ActorVisual self) => self.m_transformUpdateMode;
        [Restores("Core.Visuals.Types.ActorVisual", "SetRotationTransform")]
        public static void ActorVisual_SetRotationTransform(ActorVisual self, Transform a_transform) => self.m_rotationTransform = a_transform;
        [Restores("Core.Visuals.Types.ActorVisual", "GetFluxPivot")]
        public static Transform ActorVisual_GetFluxPivot(ActorVisual self) => self.transform;
        [Restores("Core.Visuals.Types.ActorVisual", "get_OcclusionBoundsLocalCenter")]
        public static Vector3 ActorVisual_OcclusionBoundsLocalCenter(ActorVisual self) => Vector3.zero;
        [Restores("Core.Visuals.Types.ActorVisual", "get_OcclusionBoundsLocalExtents")]
        public static Vector3 ActorVisual_OcclusionBoundsLocalExtents(ActorVisual self) => Vector3.zero;
        [Restores("Core.Visuals.Types.ActorVisual", "OnDestroy")]
        public static void ActorVisual_OnDestroy(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "InitInternal")]
        public static void ActorVisual_InitInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "OnActorBindInternal")]
        public static void ActorVisual_OnActorBindInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "SetMaterialOverrideInternal")]
        public static void ActorVisual_SetMaterialOverrideInternal(ActorVisual self, Material[] a_material) { }
        [Restores("Core.Visuals.Types.ActorVisual", "SetActorBindInternal")]
        public static void ActorVisual_SetActorBindInternal(ActorVisual self, bool a_isFreshlyCreated) { }
        [Restores("Core.Visuals.Types.ActorVisual", "ReturnVisualInternal")]
        public static void ActorVisual_ReturnVisualInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "RectifyVisualInternal")]
        public static void ActorVisual_RectifyVisualInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "DoLateUpdate")]
        public static void ActorVisual_DoLateUpdate(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "ApplyTransformAttachIK")]
        public static void ActorVisual_ApplyTransformAttachIK(ActorVisual self, VisTagTarget.TagToTransform a_tagToTransform) { }
        [Restores("Core.Visuals.Types.ActorVisual", "RemoveTransformAttachIK")]
        public static void ActorVisual_RemoveTransformAttachIK(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "PreUpdateInternal")]
        public static void ActorVisual_PreUpdateInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "PostUpdateInternal")]
        public static void ActorVisual_PostUpdateInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "UpdatePositionInternal")]
        public static void ActorVisual_UpdatePositionInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "UpdateRotationInternal")]
        public static void ActorVisual_UpdateRotationInternal(ActorVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual", "PostTransformInternal")]
        public static void ActorVisual_PostTransformInternal(ActorVisual self) { }

        // ---------------- lifetime ----------------
        [Restores("Core.Visuals.Types.ActorVisual", "Init")]
        public static void ActorVisual_Init(ActorVisual self, ActorVisuals a_parent, ActorType a_type, string a_runtimeKey) {
            ActorVisual.__bf_Parent(self) = a_parent;
            ActorVisual.__bf_Type(self) = a_type;
            ActorVisual.__bf_RuntimeKey(self) = a_runtimeKey;
            self.goName = self.gameObject.name;
            var binds = self.m_visualBinds;
            self.GetComponentsInChildren(false, binds);
            self.InitInternal();
            foreach (var bind in binds) bind.InitInternal();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetGrid")]
        public static void ActorVisual_SetGrid(ActorVisual self, GridManager.Grid a_gridSource) => ActorVisual.__bf_Grid(self) = a_gridSource;

        [Restores("Core.Visuals.Types.ActorVisual", "TakeVisual")]
        public static void ActorVisual_TakeVisual(ActorVisual self, ActorVisual.PoolType a_poolType) {
            ActorVisual.__bf_FromPoolType(self) = a_poolType;
            ActorVisual.__bf_IsPooled(self) = false;
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetActorBind")]
        public static void ActorVisual_SetActorBind(ActorVisual self, int a_id, bool a_isFreshlyCreated) {
            var position = PositionModule.Component.Components.Get(a_id);
            var level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position));
            var grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
            self.SetActorBind(grid, a_id, a_isFreshlyCreated);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetActorBind")]
        public static void ActorVisual_SetActorBind(ActorVisual self, GridManager.Grid a_grid, int a_id, bool a_isFreshlyCreated) {
            ActorVisual.__bf_Grid(self) = a_grid;
            ActorVisual.__bf_Id(self) = a_id;
            self.m_transformCache = self.transform;
            var events = Events;

            if (self.m_maintenanceStates.Length != 0 && MaintenanceModule.Component.Components.Has(a_id)) {
                events.AddEventListener<MaintenanceModule.Component>(a_id, new EventDelegate(self.OnMaintenanceUpdate));
                if (MaintenanceModule.Component.Components.TryGet(a_id, out _))
                    self.UpdateMaintenanceState(MaintenanceSystem.GetActorState(a_id));
            }

            if (VisualTransformAttachModule.Component.Components.Has(a_id))
                events.AddEventListener<VisualTransformAttachModule.Component>(a_id, new EventDelegate(self.OnIndirectAttachChanged));
            if (VisualTransformAttachModule.Component.Components.TryGet(a_id, out var attach)) ApplyAttachMode(self, attach);

            events.AddEventListener<GhostingModule.Component>(a_id, new EventDelegate(self.OnGhostingChanged));
            events.AddEventListener<VisualModule.Component>(a_id, new EventDelegate(self.OnVisualChanged));
            events.AddEventListener<PositionModule.Component>(a_id, new EventDelegate(self.OnTransformComponentChanged));
            events.AddEventListener<RotationModule.Component>(a_id, new EventDelegate(self.OnTransformComponentChanged));
            events.AddEventListener<FluxModule.Component>(a_id, new EventDelegate(self.OnFluxChanged));
            self.m_transformDirtyFrames = 1;

            var binds = self.m_visualBinds;
            if (GhostingModule.Component.Components.TryGet(a_id, out var ghost)) {
                bool ghostActive = GhostingModule.Component.Components.TryGet(a_id, out var ghostNow) && ghostNow.IsGhostingActive;
                self.SetGhostingVisual(ghostActive);
                if (ghost.IsCreateMode) {
                    foreach (var bind in binds) {
                        if (!bind.DoGhostSetup) continue;
                        bind.SetBindActor(a_id);
                        bind.m_isGhostCreate = true;
                        bind.OnGhostSetupInternal();
                    }
                    self.DoUpdate();
                    return;
                }
            }

            self.SetActorBindInternal(a_isFreshlyCreated);
            foreach (var bind in binds) {
                bind.SetBindActor(a_id);
                bind.m_isGhostCreate = false;
                bind.OnSetBindsInternal(a_isFreshlyCreated);
            }
            ActorVisual.__bf_IsOccluded(self) = false;
            self.OnActorBindInternal();
            self.DoUpdate();
            foreach (var bind in binds) bind.OnBindSetPostUpdateInternal();
        }

        static void ApplyAttachMode(ActorVisual self, VisualTransformAttachModule.Component a_attach) {
            var mode = VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref a_attach) > 0
                ? ActorVisual.ETransformUpdateMode.INDIRECT_ATTACH
                : ActorVisual.ETransformUpdateMode.UPDATE_VISUAL_FROM_SIM_COMPONENT;
            if (mode != self.TransformUpdateMode && mode != ActorVisual.ETransformUpdateMode.INDIRECT_ATTACH) self.RemoveTransformAttachIK();
            self.TransformUpdateMode = mode;
            self.SetDirty(1);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "ForceGhostMode")]
        public static void ActorVisual_ForceGhostMode(ActorVisual self) {
            self.SetGhostingVisual(true);
            foreach (var bind in self.m_visualBinds) {
                if (!bind.DoGhostSetup) continue;
                bind.m_sourceId = -1;
                bind.m_isGhostCreate = true;
                bind.OnGhostSetupInternal();
            }
        }

        [Restores("Core.Visuals.Types.ActorVisual", "ForceGhostModeOff")]
        public static void ActorVisual_ForceGhostModeOff(ActorVisual self) {
            self.SetGhostingVisual(false);
            foreach (var bind in self.m_visualBinds) bind.GhostSetupOffInternal();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "TryGetBindComponent")]
        public static bool ActorVisual_TryGetBindComponent<T>(ActorVisual self, out T a_result) where T : ActorVisualBind {
            foreach (var bind in self.m_visualBinds) {
                if (bind is T match) { a_result = match; return true; }
            }
            a_result = null;
            return false;
        }

        [Restores("Core.Visuals.Types.ActorVisual", "TryGetBindComponent")]
        public static bool ActorVisual_TryGetBindComponent<T>(ActorVisual self, out T a_result, Func<T, bool> a_filter) where T : ActorVisualBind {
            foreach (var bind in self.m_visualBinds) {
                if (bind is T match && a_filter(match)) { a_result = match; return true; }
            }
            a_result = null;
            return false;
        }

        [Restores("Core.Visuals.Types.ActorVisual", "RefreshSpiceBinds")]
        public static void ActorVisual_RefreshSpiceBinds(ActorVisual self) {
            foreach (var bind in self.m_visualBinds)
                if (bind is VisualSpiceBind spice) spice.ForceRefresh();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetMaterialOverride")]
        public static void ActorVisual_SetMaterialOverride(ActorVisual self, Material a_material) =>
            self.SetMaterialOverrideInternal(new Material[] { a_material });

        // ---------------- component change events ----------------
        [Restores("Core.Visuals.Types.ActorVisual", "OnTransformComponentChanged")]
        public static void ActorVisual_OnTransformComponentChanged(ActorVisual self, int a_actorId) => self.SetDirty(1);

        [Restores("Core.Visuals.Types.ActorVisual", "OnFluxChanged")]
        public static void ActorVisual_OnFluxChanged(ActorVisual self, int a_actorId) => self.SetDirty(2);

        [Restores("Core.Visuals.Types.ActorVisual", "OnIndirectAttachChanged")]
        public static void ActorVisual_OnIndirectAttachChanged(ActorVisual self, int a_actorId) {
            if (VisualTransformAttachModule.Component.Components.TryGet(ActorVisual.__bf_Id(self), out var attach))
                ApplyAttachMode(self, attach);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "OnVisualChanged")]
        public static void ActorVisual_OnVisualChanged(ActorVisual self, int a_actorId) {
            if (!VisualModule.Component.Components.TryGet(a_actorId, out var component)) return;
            if (component.Override.RuntimeKey.ToString() == ActorVisual.__bf_RuntimeKey(self)) return;
            if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out var visuals)) return;
            int id = ActorVisual.__bf_Id(self);
            if (!visuals.Hide(id)) return;
            visuals.Show(id, VisualModule.Component.Components.Get(id), false);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "OnGhostingChanged")]
        public static void ActorVisual_OnGhostingChanged(ActorVisual self, int a_actorId) {
            bool active = GhostingModule.Component.Components.TryGet(a_actorId, out var ghost) && ghost.IsGhostingActive;
            self.SetGhostingVisual(active);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetGhostingVisual")]
        public static void ActorVisual_SetGhostingVisual(ActorVisual self, bool a_ghostEnabled) {
            foreach (var renderer in self.gameObject.GetComponentsInChildren<MeshRenderer>(false))
                ActorVisual_SetGhostingOnRenderer(renderer, a_ghostEnabled);
            foreach (var renderer in self.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                ActorVisual_SetGhostingOnRenderer(renderer, a_ghostEnabled);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "<SetGhostingVisual>g__SetGhostingOnRenderer|100_0")]
        public static void ActorVisual_SetGhostingOnRenderer(Renderer r, bool a_setEnabled) {
            uint bit = ActorVisual.s_ghostingBitMask;
            uint mask = r.renderingLayerMask;
            r.renderingLayerMask = a_setEnabled ? mask | bit : mask & ~bit;
        }

        // ---------------- pooling ----------------
        [Restores("Core.Visuals.Types.ActorVisual", "ReturnVisual")]
        public static void ActorVisual_ReturnVisual(ActorVisual self) {
            ActorVisual.__bf_IsPooled(self) = true;
            int id = ActorVisual.__bf_Id(self);
            if (VisualTransformAttachModule.Component.Components.Has(id))
                Events.RemoveEventListener<VisualTransformAttachModule.Component>(id, new EventDelegate(self.OnIndirectAttachChanged));
            if (GhostingModule.Component.Components.Has(id)) self.SetGhostingVisual(false);
            Events.RemoveEventListener<GhostingModule.Component>(id, new EventDelegate(self.OnGhostingChanged));
            Events.RemoveEventListener<VisualModule.Component>(id, new EventDelegate(self.OnVisualChanged));
            Events.RemoveEventListener<PositionModule.Component>(id, new EventDelegate(self.OnTransformComponentChanged));
            Events.RemoveEventListener<RotationModule.Component>(id, new EventDelegate(self.OnTransformComponentChanged));
            Events.RemoveEventListener<FluxModule.Component>(id, new EventDelegate(self.OnFluxChanged));
            self.gameObject.SetActive(false);
            self.TransformUpdateMode = ActorVisual.ETransformUpdateMode.UPDATE_VISUAL_FROM_SIM_COMPONENT;
            self.RotationTransform.rotation = Quaternion.identity;
            self.SetMaterialOverrideInternal(new Material[] { null });
            foreach (var bind in self.m_visualBinds) bind.Clear();
            if (self.m_maintenanceStates.Length != 0 && MaintenanceModule.Component.Components.Has(id))
                Events.RemoveEventListener<MaintenanceModule.Component>(id, new EventDelegate(self.OnMaintenanceUpdate));
            self.RemoveTransformAttachIK();
            self.ReturnVisualInternal();
            ActorVisual.__bf_Id(self) = -1;
            ActorVisual.__bf_Grid(self) = null;
        }

        // ---------------- maintenance (dirty / damaged variants) ----------------
        [Restores("Core.Visuals.Types.ActorVisual", "OnMaintenanceUpdate")]
        public static void ActorVisual_OnMaintenanceUpdate(ActorVisual self, int a_actorId) {
            if (MaintenanceModule.Component.Components.TryGet(a_actorId, out _))
                self.UpdateMaintenanceState(MaintenanceSystem.GetActorState(a_actorId));
        }

        [Restores("Core.Visuals.Types.ActorVisual", "TryCleanActorSpawnFX")]
        public static void ActorVisual_TryCleanActorSpawnFX(ActorVisual self, AssetReference a_ref, SoundData a_audio, int a_actor) {
            if (a_actor <= 0 || a_ref == null || !a_ref.RuntimeKeyIsValid()) return;
            if (!PFXHelper.TryGetActorVisualFXPosition(a_actor, Vector3.zero, out var position, null)) return;
            PFXHelper.SpawnPFX(a_ref, position);
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(position, a_audio, true, false);
        }

        [Restores("Core.Visuals.Types.ActorVisual", "UpdateMaintenanceState")]
        public static void ActorVisual_UpdateMaintenanceState(ActorVisual self, MaintenanceState a_state) {
            var states = self.m_maintenanceStates;
            ref var current = ref self.m_currrentMaintenanceGO;

            // Going back to clean: play the clean/repair FX for the variant that was showing.
            if (a_state == MaintenanceState.CLEAN && current != null) {
                foreach (var info in states) {
                    if (!ContainsUnityEqual(info.RandomEnableGO, current)) continue;
                    var system = MaintenanceSystem.Instance;
                    if (info.State == MaintenanceState.DIRTY)
                        self.TryCleanActorSpawnFX(system.CleanFX, system.CleanSFX, ActorVisual.__bf_Id(self));
                    else if (info.State == MaintenanceState.DAMAGED)
                        self.TryCleanActorSpawnFX(system.RepairFX, system.RepairSFX, ActorVisual.__bf_Id(self));
                    break;
                }
            }

            foreach (var info in states) {
                if (info.State != a_state) continue;
                var next = info.RandomEnableGO.Random();
                if (current != next) {
                    if (current != null) current.SetActive(false);
                    current = next;
                    if (current != null) current.SetActive(true);
                }
                return;
            }

            if (current != null) {
                current.SetActive(false);
                current = null;
            }
        }

        static bool ContainsUnityEqual(GameObject[] a_objects, GameObject a_target) {
            foreach (var go in a_objects) if (go == a_target) return true;
            return false;
        }

        [Restores("Core.Visuals.Types.ActorVisual", "RectifyVisual")]
        public static void ActorVisual_RectifyVisual(ActorVisual self) {
            self.gameObject.SetActive(true);
            self.RectifyVisualInternal();
        }

        // ---------------- transform sync ----------------
        [Restores("Core.Visuals.Types.ActorVisual", "DoUpdate")]
        public static void ActorVisual_DoUpdate(ActorVisual self) {
            self.PreUpdateInternal();
            self.SyncTransformWithMode(self.m_transformUpdateMode);
            self.PostUpdateInternal();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetTransformModeUpdateFromSim")]
        public static void ActorVisual_SetTransformModeUpdateFromSim(ActorVisual self) =>
            self.TransformUpdateMode = ActorVisual.ETransformUpdateMode.UPDATE_VISUAL_FROM_SIM_COMPONENT;

        [Restores("Core.Visuals.Types.ActorVisual", "OnPosUpdate")]
        public static void ActorVisual_OnPosUpdate(ActorVisual self) {
            self.UpdatePositionInternal();
            self.PostTransformInternal();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SyncTransform")]
        public static void ActorVisual_SyncTransform(ActorVisual self) => self.SyncTransformWithMode(self.m_transformUpdateMode);

        [Restores("Core.Visuals.Types.ActorVisual", "SyncTransformWithMode")]
        public static void ActorVisual_SyncTransformWithMode(ActorVisual self, ActorVisual.ETransformUpdateMode a_syncTransformMode) {
            switch (a_syncTransformMode) {
                case ActorVisual.ETransformUpdateMode.UPDATE_VISUAL_FROM_SIM_COMPONENT: self.SyncTransform_Sim(); break;
                case ActorVisual.ETransformUpdateMode.INDIRECT_ATTACH: self.SyncTransform_Attach(); break;
                case ActorVisual.ETransformUpdateMode.NO_UPDATE: break;
                default: throw new Exception("Invalid TransformUpdateMode");
            }
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SyncTransform_Attach")]
        public static void ActorVisual_SyncTransform_Attach(ActorVisual self) {
            if (VisualTransformAttachModule.Component.Components.TryGet(ActorVisual.__bf_Id(self), out var attach)
                && attach.GetIndirectAttach(self, out var position, out var rotation)) {
                var cache = self.m_transformCache;
                cache.position = position;
                cache.rotation = rotation;
                self.UpdatePositionInternal();
                self.PostTransformInternal();
                return;
            }
            self.SyncTransform_Sim();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SyncTransform_Sim")]
        public static void ActorVisual_SyncTransform_Sim(ActorVisual self) {
            ref int dirty = ref self.m_transformDirtyFrames;
            if (dirty <= 0) return;
            dirty--;
            int id = ActorVisual.__bf_Id(self);
            if (PositionModule.Component.Components.TryGet(id, out var position)) {
                ref var levelPosition = ref PositionModule.Component.__f_m_levelPosition(ref position);
                self.m_transformCache.localPosition =
                    PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref levelPosition) == 0
                        ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref levelPosition)
                        : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref levelPosition);
                if (self.UseSampledYPos) self.SetSampledYPos(true);
            }
            if (RotationModule.Component.Components.TryGet(id, out var rotation)) {
                self.RotationTransform.rotation = rotation.WorldRotation;
                self.UpdateRotationInternal();
            }
            self.UpdatePositionInternal();
            self.PostTransformInternal();
        }

        [Restores("Core.Visuals.Types.ActorVisual", "SetSampledYPos")]
        public static bool ActorVisual_SetSampledYPos(ActorVisual self, bool a_onlyUpdateIfMoved) {
            int id = ActorVisual.__bf_Id(self);
            if (!PositionModule.Component.Components.TryGet(id, out var position)) return false;
            var local = self.transform.localPosition;
            var type = SingletonManager<ActorManager>.Instance.GetActorType(id);
            if (type == null) return false;
            var pivot = type.Pivot;
            var level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position));
            float height = SingletonManager<GridManager>.Instance.SampleFloorHeight(level, new Vector3(local.x + pivot.x, local.y, local.z + pivot.y));
            self.transform.localPosition = new Vector3(local.x, height, local.z);
            return true;
        }
    }
}
