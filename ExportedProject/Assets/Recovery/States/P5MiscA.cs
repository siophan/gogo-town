using System;
using System.Collections.Generic;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Options;
using Core.Player;
using Core.Rumble;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States {
    // par5 "misc" area, part A: constructors / static constructors with field initialisers, Core.Rumble.RumbleController,
    // AudioManager.TriggerSoundPositional. Translated from Ghidra pseudocode + annotated ISIL + disassembly of GameAssembly.dll.
    public static class P5MiscA {
        // ------------------------------------------------------------------ constructors / static constructors

        [Restores("Core.Audio.RadioSound", ".ctor")]
        public static void RadioSound_ctor(RadioSound self) {
            self.volumeMod = 1f;
        }

        [Restores("Core.Common.ScriptableObjectPerSession", ".ctor")]
        public static void ScriptableObjectPerSession_ctor(Core.Common.ScriptableObjectPerSession self) {
            self.m_localID = int.MinValue;
        }

        [Restores("Core.Maintenance.MaintenanceSO", ".ctor")]
        public static void MaintenanceSO_ctor(Core.Maintenance.MaintenanceSO self) {
            self.CleanTime = 0.35f; // 0x3EB33333
        }

        [Restores("Core.Animation.PlayAnimationRandomised", ".ctor")]
        public static void PlayAnimationRandomised_ctor(Core.Animation.PlayAnimationRandomised self) {
            self.m_idleIDX = -1;
        }

        [Restores("Core.Platform.PC.GenericPCPlatform/UserInfo", ".ctor")]
        public static void GenericPCPlatform_UserInfo_ctor(Core.Platform.PC.GenericPCPlatform.UserInfo self, ELocalPlayerId a_id) {
            self.LocalId = a_id;
        }

        [Restores("Core.Unlockables.UnlockTreeSO", ".cctor")]
        public static void UnlockTreeSO_cctor() {
            Core.Unlockables.UnlockTreeSO.SCALE = 200;
        }

        [Restores("Core.UserFeedback.UserFeedback", ".cctor")]
        public static void UserFeedback_cctor() {
            Core.UserFeedback.UserFeedback.url = "https://3fusiq4qope24rf6icjq2kn2gm0aofku.lambda-url.ap-southeast-2.on.aws";
        }

        [Restores("Core.Data.GlobalVariableManager", ".cctor")]
        public static void GlobalVariableManager_cctor() {
            Core.Data.GlobalVariableManager.__f_m_globalVarList() = new Dictionary<Type, Core.Data.GlobalVars>();
        }

        [Restores("Core.Utils.BaseExtensions", ".cctor")]
        public static void BaseExtensions_cctor() {
            BaseExtensions.__f_suffixes() = new string[6] { "Bytes", "KB", "MB", "GB", "TB", "PB" };
        }

        // ------------------------------------------------------------------ Core.Rumble.RumbleController

        const string RC = "Core.Rumble.RumbleController";

        [Restores(RC, ".cctor")]
        public static void RumbleController_cctor() {
            RumbleController.TIMINGS = new Dictionary<ELocalPlayerId, List<double>>();
        }

        [Restores(RC, "OnControlSchemeChange")]
        public static void RumbleController_OnControlSchemeChange(RumbleController self) {
            self.Stop();
        }

        [Restores(RC, "Stop")]
        public static void RumbleController_Stop(RumbleController self) {
            RumbleController.__f_m_rumbleOps(self).Clear();
            RumbleController.__f_m_summedFrequency(self) = 0f;
            RumbleController.__f_m_summedAmplitude(self) = 0f;
            RumbleController.__f_m_overrideSetMotorsFrameCount(self) = 0;
            if (RumbleController.__f_m_lastValidGamepad(self) != null) {
                RumbleController.__f_m_lastValidGamepad(self).SetMotorSpeeds(0f, 0f);
                RumbleController.__f_m_lastValidGamepad(self) = null;
            }
        }

        [Restores(RC, "SetMotorSpeeds")]
        public static void RumbleController_SetMotorSpeeds(RumbleController self, float a_frequency, float a_amplitude) {
            PlayerManager pm = Core.Managers.SingletonManager<PlayerManager>.Instance;
            ELocalPlayerId id = RumbleController.__f_m_playerId(self);
            if (!pm.m_localPlayers.TryGetValue(id, out PlayerWrapper_Local wrapper)) return;
            Gamepad gamepad = wrapper.LastDevice as Gamepad;
            if (gamepad == null) return;
            RumbleController.__f_m_lastValidGamepad(self) = gamepad;
            float strength = GameOptions.Options.GetOption(EOptionsKeys.rumble_strength, 1f);
            float f = strength * a_frequency;
            float a = strength * a_amplitude;
            float low = Mathf.Clamp01(Mathf.Clamp01(f) * a);
            float high = Mathf.Clamp01(Mathf.Clamp01(1f - f) * a);
            gamepad.SetMotorSpeeds(low, high);
        }

        [Restores(RC, "Update")]
        public static void RumbleController_Update(RumbleController self, float a_dt) {
            if (RumbleController.__f_m_overrideSetMotorsFrameCount(self) == 0) {
                RumbleController.__f_m_summedFrequency(self) = 0f;
                RumbleController.__f_m_summedAmplitude(self) = 0f;
                if (a_dt > 0.0001f) {
                    for (int i = RumbleController.__f_m_rumbleOps(self).Count - 1; i >= 0; i--) {
                        RumbleController.RumbleOperation op = RumbleController.__f_m_rumbleOps(self)[i];
                        // approx: inlined RumbleOperation.UpdateAndSum (same statements as the restored callee)
                        if (op.UpdateAndSum(ref RumbleController.__f_m_summedFrequency(self), ref RumbleController.__f_m_summedAmplitude(self), a_dt))
                            RumbleController.__f_m_rumbleOps(self).RemoveAt(i);
                    }
                }
            } else if (RumbleController.__f_m_overrideSetMotorsFrameCount(self) > 0) {
                RumbleController.__f_m_overrideSetMotorsFrameCount(self)--;
            }
            self.SetMotorSpeeds(RumbleController.__f_m_summedFrequency(self), RumbleController.__f_m_summedAmplitude(self));
        }

        [Restores(RC, "GetRumbleController")]
        public static RumbleController RumbleController_GetRumbleController(int a_actorId) {
            if (a_actorId < 1 || a_actorId > 4) {
                if (!Core.Actors.Modules.VehicleModule.Component.Components.TryGet(a_actorId, out Core.Actors.Modules.VehicleModule.Component vehicle)) return null;
                a_actorId = vehicle.DriverActorId;
                if ((uint)(a_actorId - 1) > 3u) return null;
            }
            if (!Core.Managers.SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_actorId, out PlayerWrapper_Local wrapper)) return null;
            return wrapper.m_rumble;
        }

        [Restores(RC, "StopAll")]
        public static void RumbleController_StopAll() {
            foreach (ELocalPlayerId id in Core.Managers.SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                PlayerWrapper_Local wrapper = Core.Managers.SingletonManager<PlayerManager>.Instance.GetLocalWrapper(id);
                if ((bool)wrapper && wrapper.m_rumble != null) wrapper.m_rumble.Stop();
            }
        }

        [Restores(RC, "AddPulse")]
        public static void RumbleController_AddPulse(int a_actorId, ref RumbleCollection.RumbleOpData a_rumble) {
            RumbleController controller = RumbleController.GetRumbleController(a_actorId);
            if (controller == null) return;
            float timeIn = a_rumble.TimeIn;
            float timeOut = a_rumble.TimeOut;
            float low = a_rumble.LowFrequency;
            float high = a_rumble.HighFrequency;
            if (low <= Mathf.Epsilon && high <= Mathf.Epsilon) return;
            // inlined AddRumble(timeIn, timeOut, frequency, amplitude) -> new RumbleOperation: fields written directly
            RumbleController.__f_m_rumbleOps(controller).Add(new RumbleController.RumbleOperation(timeIn, timeOut, low, high));
        }

        // ------------------------------------------------------------------ Core.Audio.AudioManager

        [Restores("Core.Audio.AudioManager", "TriggerSoundPositional")]
        public static void AudioManager_TriggerSoundPositional(AudioManager self, Vector3 a_position, SoundData a_soundData, bool a_preventDuplicates, bool a_looping) {
            // native inlines NetworkCallback<Vector3, SoundData, bool, bool>.Invoke
            NetworkCallback<Vector3, SoundData, bool, bool> cb = self.TriggerPositional;
            cb.TryRegister();
            NetworkCallback<Vector3, SoundData, bool, bool>.__f_m_callback(cb).Invoke(a_position, a_soundData, a_preventDuplicates, a_looping);
            cb.InvokeNetwork(a_position, a_soundData, a_preventDuplicates, a_looping);
        }
    }
}
