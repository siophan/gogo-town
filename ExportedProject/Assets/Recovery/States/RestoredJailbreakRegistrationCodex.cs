using System.Collections.Generic;
using Core.Common.Data;
using Core.GameData;
using Core.GameData.Data;
using Jailbreak;
using UnityEngine.InputSystem;
namespace GGT.Recovery.States
{
    public static class RestoredJailbreakRegistrationCodex
    {
        [Restores("Jailbreak.JailbreakCode", ".ctor")]
        public static void CodeCtor(JailbreakCode self) { self.Timeout = -1f; }
        [Restores("Jailbreak.JailbreakCode", "CreateListener")]
        public static JailbreakCode.Listener Create(JailbreakCode self) => new JailbreakCode.Listener(self);
        [Restores("Jailbreak.JailbreakCode/Listener", ".ctor")]
        public static void ListenerCtor(JailbreakCode.Listener self, JailbreakCode source)
        {
            self.Source = source;
            ThreadSafeListPool<bool>.Get(out JailbreakCode.Listener.__f_m_codeState(self));
        }
        [Restores("Jailbreak.JailbreakCode/Listener", "Dispose")]
        public static void Dispose(JailbreakCode.Listener self) => ThreadSafeListPool<bool>.Release(JailbreakCode.Listener.__f_m_codeState(self));
        [Restores("Jailbreak.JailbreakSO/Instance", ".ctor")]
        public static void InstanceCtor(JailbreakSO.Instance self)
        {
            JailbreakSO.Instance.__f_m_history(self) = new Dictionary<DataSource<JailbreakElementCollection.JailbreakElement>.Ref, int>();
        }
        [Restores("Jailbreak.JailbreakSO/Instance", "get_HasJailbreakApp")]
        public static bool HasApp(JailbreakSO.Instance self)
        {
            return GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps)
                && !self.Source.m_jailbreakApp.ForceDisable && apps.IsDiscovered(self.Source.m_jailbreakApp);
        }
        [Restores("Jailbreak.JailbreakSO/Instance", "RegisterJailbreakAppActivation")]
        public static void Register(JailbreakSO.Instance self)
        {
            if (self.HasJailbreakApp || JailbreakSO.Instance.__f_m_isListeningForAppActivation(self)) return;
            JailbreakSO.Instance.__f_m_isListeningForAppActivation(self) = true;
            JailbreakSO.Instance.__f_m_appUnlockListener(self) = self.Source.m_activationCode.CreateListener();
            InputSystem.onEvent += self.EVENT_OnInputEvent;
        }
        [Restores("Jailbreak.JailbreakSO/Instance", "DeregisterJailbreakAppActivation")]
        public static void Deregister(JailbreakSO.Instance self)
        {
            if (!JailbreakSO.Instance.__f_m_isListeningForAppActivation(self)) return;
            JailbreakSO.Instance.__f_m_isListeningForAppActivation(self) = false;
            InputSystem.onEvent -= self.EVENT_OnInputEvent;
            JailbreakSO.Instance.__f_m_appUnlockListener(self)?.Dispose();
            JailbreakSO.Instance.__f_m_appUnlockListener(self) = null;
        }
    }
}
