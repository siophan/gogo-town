using System;
using Core.Assets;
using Core.Cameras;
using Core.Enviro;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/EnviroManager.txt, EnviroManager_NestedType_WeatherState.txt.
    // Weather timer: > 0 transitions in (0..1), <= 0 transitions out (-1..0, removed once it reaches >= 0).
    public static class R7StoryDepsEnviro
    {
        const string EM = "Core.Managers.Common.EnviroManager";
        const string WS = "Core.Managers.Common.EnviroManager/WeatherState";

        // =====================================================================================
        // EnviroManager
        // =====================================================================================
        [Restores(EM, "InitInternal")]
        public static void Em_InitInternal(EnviroManager self)
        {
            self.__base_InitInternal();
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.HandleOnPlayerChange));
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.HandleOnPlayerChange));
        }

        [Restores(EM, "PostInitInternal")]
        public static void Em_PostInitInternal(EnviroManager self)
        {
            self.m_allWeatherSO = AssetManager.Instance.GetAssetsOfType<WeatherDataSO>().ToArray();
        }

        [Restores(EM, "OnGameExitInternal")]
        public static void Em_OnGameExitInternal(EnviroManager self)
        {
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.RemoveListener(new Action<ELocalPlayerId>(self.HandleOnPlayerChange));
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.RemoveListener(new Action<ELocalPlayerId>(self.HandleOnPlayerChange));
            for (int i = self.m_weatherStack.Count - 1; i >= 0; i--)
            {
                self.m_weatherStack[i].RemoveImmediate();
                self.m_weatherStack.RemoveAt(i);
            }
        }

        [Restores(EM, "DoUpdate")]
        public static void Em_DoUpdate(EnviroManager self, float a_deltaTime)
        {
            self.__base_DoUpdate(a_deltaTime);
            self.WeatherUpdate(a_deltaTime);
            PlayerManager players = SingletonManager<PlayerManager>.Instance;
            foreach (ELocalPlayerId id in players.LocalPlayerIds)
                SingletonManager<PlayerManager>.s_instance.m_localPlayers[id].m_enviroModule.TickEnviro(a_deltaTime);
        }

        [Restores(EM, "HandleOnPlayerChange")]
        public static void Em_HandleOnPlayerChange(EnviroManager self, ELocalPlayerId a_playerId)
        {
            foreach (EnviroManager.WeatherState state in self.m_weatherStack)
                state.UpdateBindsForPlayerCameras();
        }

        [Restores(EM, "BeginWeather")]
        public static void Em_BeginWeather(EnviroManager self, WeatherDataSO a_weatherDataIn, bool a_immediate)
        {
            self.EndAllWeather();
            EnviroManager.WeatherState state = new EnviroManager.WeatherState();
            state.Init(a_weatherDataIn, a_immediate);
            self.m_weatherStack.Add(state);
        }

        [Restores(EM, "EndWeather")]
        public static void Em_EndWeather(EnviroManager self, WeatherDataSO a_weatherDataIn)
        {
            foreach (EnviroManager.WeatherState state in self.m_weatherStack)
            {
                if (state.m_boundWeatherDataSO == a_weatherDataIn)
                    state.TransitionOut();
            }
        }

        [Restores(EM, "EndAllWeather")]
        public static void Em_EndAllWeather(EnviroManager self)
        {
            foreach (EnviroManager.WeatherState state in self.m_weatherStack)
            {
                // WeatherState.TransitionOut inlined natively
                if (state.timer > 0f)
                    state.timer = Mathf.Clamp(-state.timer, -1f, 0f);
            }
        }

        [Restores(EM, "WeatherUpdate")]
        public static void Em_WeatherUpdate(EnviroManager self, float a_deltaTime)
        {
            for (int i = self.m_weatherStack.Count - 1; i >= 0; i--)
            {
                // WeatherState.Tick inlined natively
                EnviroManager.WeatherState state = self.m_weatherStack[i];
                float timer = state.timer;
                if (timer > 0f)
                {
                    state.timer = a_deltaTime / state.m_boundWeatherDataSO.m_transitionTime + timer;
                    state.UpdateVisuals(Mathf.Clamp(state.timer, 0f, 1f));
                }
                else
                {
                    state.timer = a_deltaTime / state.m_boundWeatherDataSO.m_transitionTime + timer;
                    state.UpdateVisuals(-Mathf.Clamp(state.timer, -1f, 0f));
                    if (state.timer >= 0f)
                    {
                        state.RemoveImmediate();
                        self.m_weatherStack.RemoveAt(i);
                    }
                }
            }
        }

        // =====================================================================================
        // EnviroManager.WeatherState
        // =====================================================================================
        [Restores(WS, ".ctor")]
        public static void Ws_Ctor(EnviroManager.WeatherState self) { }

        [Restores(WS, "Init")]
        public static void Ws_Init(EnviroManager.WeatherState self, WeatherDataSO a_weatherDataIn, bool a_immediate)
        {
            self.m_boundWeatherDataSO = a_weatherDataIn;
            if (self.m_boundWeatherDataSO.m_weatherFXPrefab != null)
            {
                self.m_weatherFXObj = Object.Instantiate(self.m_boundWeatherDataSO.m_weatherFXPrefab);
                self.m_weatherObjectRef = self.m_weatherFXObj.GetComponent<WeatherObject>();
                self.UpdateBindsForPlayerCameras();
            }
            float alpha;
            if (a_immediate)
            {
                self.timer = 1f;
                alpha = 1f;
            }
            else
            {
                self.timer = 0.0001f;
                alpha = 0f;
            }
            self.UpdateVisuals(alpha);
        }

        [Restores(WS, "CheckWeatherVisibleForPlayer")]
        public static bool Ws_CheckWeatherVisibleForPlayer(EnviroManager.WeatherState self, PlayerCamera a_playerCamera)
        {
            PlayerManager players = SingletonManager<PlayerManager>.Instance;
            if (!players.TryGetActorIdToLocalWrapper(a_playerCamera.Source.ActorId, out PlayerWrapper_Local wrapper)) return false;
            EnviroDataSO active = PlayerEnviro.__f_m_activeEnviroData(wrapper.m_enviroModule);
            if (active == null) return false;
            return !active.m_DisableGlobalWeather;
        }

        [Restores(WS, "UpdateBindsForPlayerCameras")]
        public static void Ws_UpdateBindsForPlayerCameras(EnviroManager.WeatherState self)
        {
            if (self.m_weatherFXObj == null) return;
            if (!self.m_weatherFXObj.TryGetComponent<PerCameraDrawingOptions>(out PerCameraDrawingOptions options)) return;
            options.RemoveAllPlayerCameraBinds();
            foreach (int actorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds)
                options.AddBindToPlayerCamera(actorId, new Func<PlayerCamera, bool>(self.CheckWeatherVisibleForPlayer));
        }

        [Restores(WS, "GetAlpha")]
        public static float Ws_GetAlpha(EnviroManager.WeatherState self)
        {
            float t = self.timer;
            if (t < 0f) t = -t;
            return Mathf.Clamp(t, 0f, 1f);
        }

        [Restores(WS, "RemoveImmediate")]
        public static void Ws_RemoveImmediate(EnviroManager.WeatherState self)
        {
            if (self.m_weatherFXObj != null)
                Object.Destroy(self.m_weatherFXObj, 0f);
            self.m_boundWeatherDataSO = null;
            self.timer = 0f;
        }

        [Restores(WS, "TransitionOut")]
        public static void Ws_TransitionOut(EnviroManager.WeatherState self)
        {
            if (self.timer > 0f)
                self.timer = Mathf.Clamp(-self.timer, -1f, 0f);
        }

        [Restores(WS, "Tick")]
        public static bool Ws_Tick(EnviroManager.WeatherState self, float a_deltaTime)
        {
            float timer = self.timer;
            self.timer = a_deltaTime / self.m_boundWeatherDataSO.m_transitionTime + timer;
            if (timer > 0f)
            {
                self.UpdateVisuals(Mathf.Clamp(self.timer, 0f, 1f));
                return false;
            }
            self.UpdateVisuals(-Mathf.Clamp(self.timer, -1f, 0f));
            return self.timer >= 0f;
        }

        [Restores(WS, "UpdateVisuals")]
        public static void Ws_UpdateVisuals(EnviroManager.WeatherState self, float a_alpha)
        {
            if (self.m_weatherObjectRef != null)
                self.m_weatherObjectRef.UpdateVisual(a_alpha);
        }

        // =====================================================================================
        // WeatherObject (leaf outside the area, called by WeatherState.UpdateVisuals)
        // =====================================================================================
        const string WO = "Core.Enviro.WeatherObject";

        [Restores(WO, ".cctor")]
        public static void Wo_Cctor() => WeatherObject.sv_AlphaFade = "_alphaFade";

        [Restores(WO, ".ctor")]
        public static void Wo_Ctor(WeatherObject self) { }

        [Restores(WO, "Awake")]
        public static void Wo_Awake(WeatherObject self) => self.sharedMPB = new MaterialPropertyBlock();

        [Restores(WO, "UpdateVisual")]
        public static void Wo_UpdateVisual(WeatherObject self, float a_alpha)
        {
            self.sharedMPB.SetFloat(Shader.PropertyToID(WeatherObject.sv_AlphaFade), a_alpha);
            foreach (Renderer renderer in self.m_rendererRefs)
                renderer.SetPropertyBlock(self.sharedMPB);
        }
    }
}
