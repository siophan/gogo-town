// Exact native whole-struct 8/12-byte stores; native layout and typed field-offset evidence.
// Evidence: Recovery/codex-validation/native-struct-setter-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeStructSettersCodex {
        // mov [rcx+80h],rdx; ret; UnityEngine.Vector2Int field offset 0x80
        [Restores("Core.UI.WorldSpace.PlacementCell","SetCoordinates")]
        public static void Write000(global::Core.UI.WorldSpace.PlacementCell self,global::UnityEngine.Vector2Int value)=>self.@m_coordinates=value;
        // movsd xmm0,qword ptr [rdx]; mov eax,[rdx+8]; movsd qword ptr [rcx+0B8h],xmm0; mov [rcx+0C0h],eax; ret; UnityEngine.Vector3 field offset 0xb8
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.set_BlendStartPos")]
        public static void Write001(global::Core.Cameras.Solvers.LookAtCameraSolver self,global::UnityEngine.Vector3 value)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_BlendStartPos(self)=value;
        // movsd xmm0,qword ptr [rdx]; mov eax,[rdx+8]; movsd qword ptr [rcx+68h],xmm0; mov [rcx+70h],eax; ret; UnityEngine.Vector3 field offset 0x68
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional","SetPos")]
        public static void Write002(global::Core.Audio.AudioManager.AudioEvent_Positional self,global::UnityEngine.Vector3 value)=>global::Core.Audio.AudioManager.AudioEvent_Positional.__f_m_position(self)=value;
    }
}
