// Native reference assignment plus inline collector write barrier; C# typed assignment supplies managed GC barrier.
// Evidence: Recovery/codex-validation/native-external-reference-setter-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeExternalReferenceSettersCodex {
        // mov [rcx+60h],rdx; inline write barrier; UnityEngine.Transform field offset 0x60
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional","SetTransformFollow")]
        public static void Write000(global::Core.Audio.AudioManager.AudioEvent_Positional self,global::UnityEngine.Transform value)=>global::Core.Audio.AudioManager.AudioEvent_Positional.__f_m_followTransform(self)=value;
    }
}
