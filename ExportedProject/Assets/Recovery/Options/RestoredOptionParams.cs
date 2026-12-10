using System;
using System.Collections.Generic;
using Core.Actors.InputActions;
using Core.Options;
using Core.Options.ParamTypes;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Options {
    // Option-parameter enumeration used by input rebinding, translated from native code
    // (Recovery/isil-annotated/PlatformOptions_NestedType__GetParamsOfType_d__30.txt,
    //  OptionParamGroup_NestedType__get_VisibleOptions_d__14.txt, OptionParamBase.txt, OptionParam_Rebind*.txt).
    public static class RestoredOptionParams {
        // The Windows build compiles the feature test down to "feature == Twitch" (the only enum member).
        static bool HasFeatures(OptionsCollection.EFeature[] features) {
            if (features == null || features.Length == 0) return true;
            foreach (var feature in features)
                if (feature != OptionsCollection.EFeature.Twitch) return false;
            return true;
        }

        // SteamManager / SteamUtils live in an assembly this one does not reference.
        static bool RunningOnSteamDeck() {
            try {
                var manager = FindType("SteamManager");
                if (manager == null || !(bool)manager.GetProperty("Initialized").GetValue(null)) return false;
                var utils = FindType("Steamworks.SteamUtils");
                return utils != null && (bool)utils.GetMethod("IsSteamRunningOnSteamDeck").Invoke(null, null);
            } catch (Exception) { return false; }
        }

        static Type FindType(string name) {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                var type = assembly.GetType(name, false);
                if (type != null) return type;
            }
            return null;
        }

        [Restores("Core.Options.ParamTypes.OptionParamBase", "ContainsCurrentPlatform")]
        public static bool ContainsCurrentPlatform(OptionParamBase.EPlatform[] platformList) {
            if (platformList == null || platformList.Length == 0) return true;
            foreach (var platform in platformList) {
                if (platform == OptionParamBase.EPlatform.SteamDeck && RunningOnSteamDeck()) return true;
                if (platform == OptionParamBase.EPlatform.PC) return true;
            }
            return false;
        }

        [Restores("Core.Options.OptionParamGroup", "get_VisibleOptions")]
        public static IEnumerable<OptionParamBase> get_VisibleOptions(OptionParamGroup self) {
            if (!HasFeatures(self.RequiredFeatures)) yield break;
            foreach (var param in OptionParamGroup.__f_m_params(self)) yield return param;
            foreach (var section in OptionParamGroup.__f_m_subSections(self)) {
                if (!HasFeatures(section.RequiredFeatures)) continue;
                if (!OptionParamBase.ContainsCurrentPlatform(section.VisiblePlatforms)) continue;
                foreach (var param in section.Options) yield return param;
            }
        }

        [Restores("Core.Options.PlatformOptions", "GetParamsOfType")]
        public static IEnumerable<OptionParamBase> GetParamsOfType(PlatformOptions self, OptionParamBase.EControlType type) {
            foreach (var group in PlatformOptions.__f_m_paramGroups(self))
                foreach (var param in group.VisibleOptions)
                    if (param.ControlType == type) yield return param;
        }

        [Restores("Core.Options.ParamTypes.OptionParam_RebindBase", "get_ControlType")]
        public static OptionParamBase.EControlType get_ControlType(OptionParam_RebindBase self) => (OptionParamBase.EControlType)3;

        [Restores("Core.Options.ParamTypes.OptionParam_Rebind", "get_Action")]
        public static InputActionReference Rebind_get_Action(OptionParam_Rebind self) => OptionParam_Rebind.__f_m_action(self);

        [Restores("Core.Options.ParamTypes.OptionParam_Rebind", "get_HasControllerBind")]
        public static bool Rebind_get_HasControllerBind(OptionParam_Rebind self) => true;

        [Restores("Core.Options.ParamTypes.OptionParam_Rebind", "get_HasMKBBind")]
        public static bool Rebind_get_HasMKBBind(OptionParam_Rebind self) => true;

        [Restores("Core.Options.ParamTypes.OptionParam_RebindControl", "get_Action")]
        public static InputActionReference RebindControl_get_Action(OptionParam_RebindControl self) => InputActionBindingReference.__f_m_inputAction(ref OptionParam_RebindControl.__f_m_bind(self));

        [Restores("Core.Actors.InputActions.InputActionBindingReference", "get_Action")]
        public static InputActionReference BindingReference_get_Action(ref InputActionBindingReference self) => InputActionBindingReference.__f_m_inputAction(ref self);

        [Restores("Core.Options.ParamTypes.OptionParam_RebindControl", "get_HasControllerBind")]
        public static bool RebindControl_get_HasControllerBind(OptionParam_RebindControl self) => false;

        [Restores("Core.Options.ParamTypes.OptionParam_RebindControl", "get_HasMKBBind")]
        public static bool RebindControl_get_HasMKBBind(OptionParam_RebindControl self) => true;
    }
}
