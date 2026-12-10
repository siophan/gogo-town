using System;
using System.Collections.Generic;
using Animancer;
using Core.Animation;
using Core.Audio;
using Core.Common;
using Core.Data;
using Core.Interfaces;
using Core.Level;
using Core.Localization;
using Core.Options;
using Core.Platform;
using Core.RNG;
using Core.SaveSize;
using Core.Serialization;
using Core.Types;
using Core.Unlockables;
using Core.Utils;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.States {
    // par5 "misc" area, part C: Core.Unlockables save data, Core.Interfaces.IDisplayItem defaults, Core.Types, Core.Data.BindableValue,
    // Core.Animation, Core.Audio foot-fall library, Core.Utils.UIHelper, Core.Tools.Extensions, Core.SaveSize, Core.Platform.SaveGameInfo.
    public static class P5MiscC {
        // ------------------------------------------------------------------ Core.Unlockables.UnlockTreeSO.Data / Instance

        [Restores("Core.Unlockables.UnlockTreeSO/Data", "Serialize")]
        public static void UnlockData_Serialize(UnlockTreeSO.Data self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        [Restores("Core.Unlockables.UnlockTreeSO/Data", "SerializeChild")]
        public static void UnlockData_SerializeChild(UnlockTreeSO.Data self, Serializer a_serializer) {
            a_serializer.AddList(14, ref UnlockTreeSO.Data.__f_m_unlockedList(self), new List<UID>());
        }

        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "Serialize")]
        public static void UnlockInstance_Serialize(UnlockTreeSO.Instance self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "SerializeChild")]
        public static void UnlockInstance_SerializeChild(UnlockTreeSO.Instance self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref SOInstance.__f_m_source(self), null);
            UnlockTreeSO.Data data = self.InstanceData;
            // <SerializeChild>b__5_0: () => ((UnlockTreeSO)m_source).CreateInstanceData(this)
            a_serializer.AddChildSerialize(14, ref data, () => ((UnlockTreeSO)SOInstance.__f_m_source(self)).CreateInstanceData(self));
            SOInstance.__f_m_data(self) = data;
        }

        // ------------------------------------------------------------------ Core.Interfaces.IDisplayItem (default implementations)

        [Restores("Core.Interfaces.IDisplayItem", "get_DisplayDescription")]
        public static LocalizedString IDisplayItem_get_DisplayDescription(IDisplayItem self) {
            return self.DisplayName;
        }

        [Restores("Core.Interfaces.IDisplayItem", "get_DisplayNameWithIcon")]
        public static LocalizedString IDisplayItem_get_DisplayNameWithIcon(IDisplayItem self) {
            return self.DisplayName;
        }

        [Restores("Core.Interfaces.IDisplayItem", "get_DisplayCategory")]
        public static LocalizedString IDisplayItem_get_DisplayCategory(IDisplayItem self) {
            return LocalizedString.Empty;
        }

        // ------------------------------------------------------------------ Core.Types

        [Restores("Core.Types.PreRollRandomChance", "GetChance")]
        public static bool PreRollRandomChance_GetChance(ref PreRollRandomChance self) {
            if (RandoGameData.__f_s_instance() != null) {
                RandoGameData instance = RandoGameData.__f_s_instance();
                if (self.Id != null && self.Id.Length > 0) return instance.GetChance(self.Id, self.Value, self.Chance);
            }
            return Rando.transitory.Next(0, self.Chance) + 1 <= self.Value;
        }

        [Restores("Core.Types.TypeFactory", "SerializeType")]
        public static void TypeFactory_SerializeType(Serializer a_serializer, int a_version, ref Type a_type) {
            int id = 0;
            if (!Serializer.__f_m_isReading(a_serializer)) id = TypeFactory.GetIdForType(a_type); // approx: inlined TypeFactory.GetIdForType (same throws)
            a_serializer.AddInt(a_version, ref id, -1);
            a_type = TypeFactory.GetTypeForId(id);
        }

        // ------------------------------------------------------------------ Core.Data.BindableValue`1

        [Restores("Core.Data.BindableValue`1", "op_Implicit")]
        public static T BindableValue_ToValue<T>(BindableValue<T> a_value) where T : IComparable, IEquatable<T> {
            return BindableValue<T>.__f_m_value(a_value);
        }

        [Restores("Core.Data.BindableValue`1", "op_Implicit")]
        public static BindableValue<T> BindableValue_FromValue<T>(T a_value) where T : IComparable, IEquatable<T> {
            BindableValue<T> result = new BindableValue<T>();
            result.Value = a_value;
            return result;
        }

        [Restores("Core.Data.BindableValue`1", "CompareTo")]
        public static int BindableValue_CompareTo<T>(BindableValue<T> self, BindableValue<T> a_rightDesire) where T : IComparable, IEquatable<T> {
            // native compares the value with the BindableValue object itself (IComparable.CompareTo(object))
            return BindableValue<T>.__f_m_value(self).CompareTo(a_rightDesire);
        }

        // ------------------------------------------------------------------ Core.Animation

        [Restores("Core.Animation.PlayAnimation", "OnEnable")]
        public static void PlayAnimation_OnEnable(PlayAnimation self) {
            self.m_animancer.Play(self.m_animation);
        }

        [Restores("Core.Animation.PlayAnimationRandomised", "OnEnable")]
        public static void PlayAnimationRandomised_OnEnable(PlayAnimationRandomised self) {
            self.m_idleState = self.m_animancer.Play(self.m_base);
            // inlined ResetIdleAnim()
            self.m_idleIDX = -1;
            self.m_idleState.Clip = self.m_base;
            self.m_idleState.Time = 0f;
            self.m_idleState.Events.OnEnd = self.ChooseIdleRandom;
        }

        [Restores("Core.Animation.PlayAnimationRandomised", "ResetIdleAnim")]
        public static void PlayAnimationRandomised_ResetIdleAnim(PlayAnimationRandomised self) {
            self.m_idleIDX = -1;
            self.m_idleState.Clip = self.m_base;
            self.m_idleState.Time = 0f;
            self.m_idleState.Events.OnEnd = self.ChooseIdleRandom;
        }

        [Restores("Core.Animation.PlayAnimationRandomised", "ChooseIdleRandom")]
        public static void PlayAnimationRandomised_ChooseIdleRandom(PlayAnimationRandomised self) {
            if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
            else if (UnityEngine.Random.value < 0.66f) self.m_idleIDX = UnityEngine.Random.Range(0, self.m_spice.Length);
            self.m_idleState.Time = 0f;
            self.m_idleState.Clip = self.m_idleIDX >= 0 ? self.m_spice[self.m_idleIDX] : self.m_base;
        }

        // ------------------------------------------------------------------ Core.Audio.SoundData_FootFallLibrary

        [Restores("Core.Audio.SoundData_FootFallLibrary", "GetSFXBySurfaceType")]
        public static SoundData FootFall_GetSFXBySurfaceType(SoundData_FootFallLibrary self, TerrainType.SurfaceID surfaceID) {
            switch (surfaceID) {
                case TerrainType.SurfaceID.Dirt: return self.dirtClips;
                case TerrainType.SurfaceID.Stone: return self.stoneClips;
                case TerrainType.SurfaceID.Grass: return self.grassClips;
                case TerrainType.SurfaceID.Wood: return self.woodClips;
                case TerrainType.SurfaceID.Sand: return self.sandClips;
                default: return self.genericClips;
            }
        }

        // ------------------------------------------------------------------ Core.Utils.UIHelper / Core.Tools.Extensions

        [Restores("Core.Utils.UIHelper", "GetUnscaledHeight")]
        public static float UIHelper_GetUnscaledHeight(RectTransform a_transform) {
            float scale = GameOptions.Options.GetOption(EOptionsKeys.ui_scaling, 1f);
            return a_transform.rect.height * scale;
        }

        [Restores("Core.Utils.UIHelper", "StretchToFill")]
        public static void UIHelper_StretchToFill(RectTransform a_rectTransform) {
            a_rectTransform.anchorMin = Vector2.zero;
            a_rectTransform.anchorMax = Vector2.one;
            a_rectTransform.anchoredPosition = Vector2.zero;
        }

        [Restores("Core.Tools.Extensions.TMPExtensions", "MatchHeight")]
        public static void TMPExtensions_MatchHeight(TextMeshProUGUI a_label, float a_padding) {
            Vector2 preferred = a_label.GetPreferredValues(); // approx: inlined TMP_Text.GetPreferredValues()
            RectTransform rectTransform = a_label.transform as RectTransform;
            // approx: inlined RectTransform.SetSizeWithCurrentAnchors(Axis.Vertical, size)
            rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, a_padding + a_padding + preferred.y);
        }

        [Restores("Core.Tools.Extensions.GameObjectExtensions", "GetOrAddComponent")]
        public static T GameObjectExtensions_GetOrAddComponent<T>(GameObject go) where T : Component {
            if (go.TryGetComponent<T>(out T component)) return component;
            return go.AddComponent<T>();
        }

        // ------------------------------------------------------------------ Core.SaveSize / Core.Platform.SaveGameInfo`1

        [Restores("Core.SaveSize.SaveSizeTracker", "Begin")]
        public static SaveSizeTracker.Handle SaveSizeTracker_Begin(string a_name, Serializer a_serializer) {
            SaveSizeTracker.Handle handle = new SaveSizeTracker.Handle();
            handle.Name = a_name;
            handle.StartValue = Serializer.__f_m_ms(a_serializer).Position;
            handle.Serializer = a_serializer;
            return handle;
        }

        [Restores("Core.Platform.SaveGameInfo`1", "DeserializeDetails")]
        public static void SaveGameInfo_DeserializeDetails<T>(SaveGameInfo<T> self) where T : SaveGameInfo.IDetails, new() {
            self.Details = JsonUtility.FromJson<T>(SaveGameInfo<T>.__f_m_details(self));
        }

        [Restores("Core.Platform.SaveGameInfo`1", "GetDetails")]
        public static string SaveGameInfo_GetDetails<T>(SaveGameInfo<T> self) where T : SaveGameInfo.IDetails, new() {
            return JsonUtility.ToJson(self.Details, true);
        }
    }
}
