using Core.Input;

namespace GGT.Recovery.Input {
    // Core.Input.MPEventSystem, translated from native code (Recovery/isil-annotated/MPEventSystem.txt).
    // IsChildOf lives in RestoredPlayerWrappers.cs.
    public static class RestoredMPEventSystem {
        // Native calls EventSystem.OnDisable (MultiplayerEventSystem.OnDisable only forwards to it).
        [Restores("Core.Input.MPEventSystem", "OnDisable")]
        public static void OnDisable(MPEventSystem self) {
            self.__base_OnDisable();
        }
    }
}
