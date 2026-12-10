// Exact native whole-struct 12/16-byte loads; native layout and typed field-offset evidence.
// Evidence: Recovery/codex-validation/native-wide-struct-field-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeWideStructFieldsCodex {
        // movups xmm0,[rdx+38h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Color field offset 0x38
        [Restores("Core.ResearchTree.ResearchStreamCategories/Category","get_Colour")]
        public static global::UnityEngine.Color Read000(global::Core.ResearchTree.ResearchStreamCategories.Category self)=>global::Core.ResearchTree.ResearchStreamCategories.Category.__f_m_colour(self);
        // movups xmm0,[rdx+78h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Color field offset 0x78
        [Restores("Core.UI.Menus.Phone.AppMenus.Tech.UIV_TechMode","get_Colour")]
        public static global::UnityEngine.Color Read001(global::Core.UI.Menus.Phone.AppMenus.Tech.UIV_TechMode self)=>self.@m_colour;
        // movups xmm0,[rdx+10h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Color field offset 0x10
        [Restores("Core.Debugging.UI.DebugStyle/GUIColor","get_FontColour")]
        public static global::UnityEngine.Color Read002(global::Core.Debugging.UI.DebugStyle.GUIColor self)=>global::Core.Debugging.UI.DebugStyle.GUIColor.__f_m_cachedFontColour(self);
        // movups xmm0,[rdx+20h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Color field offset 0x20
        [Restores("Core.Debugging.UI.DebugStyle/GUIColor","get_FontColour_Hover")]
        public static global::UnityEngine.Color Read003(global::Core.Debugging.UI.DebugStyle.GUIColor self)=>global::Core.Debugging.UI.DebugStyle.GUIColor.__f_m_cachedFontColour_Hover(self);
        // movups xmm0,[rdx+10h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Color field offset 0x10
        [Restores("Core.Debugging.UI.DebugStyle/GUIColorDef","get_NormalColour")]
        public static global::UnityEngine.Color Read004(global::Core.Debugging.UI.DebugStyle.GUIColorDef self)=>global::Core.Debugging.UI.DebugStyle.GUIColorDef.__f_m_colour(self);
        // mov eax,[rdx+8Ch]; movsd xmm0,qword ptr [rdx+84h]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0x84
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","get_PrevTargetPos")]
        public static global::UnityEngine.Vector3 Read005(global::Core.Cameras.Solvers.LookAtCameraSolver self)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__f_m_prevTargetPos(self);
        // mov eax,[rdx+0C0h]; movsd xmm0,qword ptr [rdx+0B8h]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0xb8
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.get_BlendStartPos")]
        public static global::UnityEngine.Vector3 Read006(global::Core.Cameras.Solvers.LookAtCameraSolver self)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_BlendStartPos(self);
        // mov eax,[rdx+8Ch]; movsd xmm0,qword ptr [rdx+84h]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0x84
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IActorFollowCamera.get_CurrentTargetPosition")]
        public static global::UnityEngine.Vector3 Read007(global::Core.Cameras.Solvers.LookAtCameraSolver self)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__f_m_prevTargetPos(self);
        // mov eax,[rdx+74h]; movsd xmm0,qword ptr [rdx+6Ch]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0x6c
        [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","get_PrevTargetPos")]
        public static global::UnityEngine.Vector3 Read008(global::Core.Cameras.Solvers.LookAtGroupSolverPreferences.Solver self)=>global::Core.Cameras.Solvers.LookAtGroupSolverPreferences.Solver.__f_m_prevTargetPos(self);
        // mov eax,[rdx+60h]; movsd xmm0,qword ptr [rdx+58h]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0x58
        [Restores("Core.Cameras.Solvers.FixedPositionCamera/Solver","GetPosition")]
        public static global::UnityEngine.Vector3 Read009(global::Core.Cameras.Solvers.FixedPositionCamera.Solver self)=>global::Core.Cameras.Solvers.FixedPositionCamera.Solver.__f_m_modifiedPosition(self);
        // movups xmm0,[rdx+90h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Vector4 field offset 0x90
        [Restores("Core.Mascot.MascotElementSO","get_SpriteScaleOffset")]
        public static global::UnityEngine.Vector4 Read010(global::Core.Mascot.MascotElementSO self)=>self.@m_spriteDrawScaleOffset;
        // mov eax,[rdx+70h]; movsd xmm0,qword ptr [rdx+68h]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0x68
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional","GetPosActual")]
        public static global::UnityEngine.Vector3 Read011(global::Core.Audio.AudioManager.AudioEvent_Positional self)=>global::Core.Audio.AudioManager.AudioEvent_Positional.__f_m_position(self);
        // movups xmm0,[rdx+58h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.Color field offset 0x58
        [Restores("Core.Level.TerrainType","get_DebugColour")]
        public static global::UnityEngine.Color Read012(global::Core.Level.TerrainType self)=>self.@m_debugColour;
        // mov eax,[rdx+0A4h]; movsd xmm0,qword ptr [rdx+9Ch]; movsd qword ptr [rcx],xmm0; mov [rcx+8],eax; mov rax,rcx; ret; UnityEngine.Vector3 field offset 0x9c
        [Restores("Core.Level.TerrainType","get_LXColorV3")]
        public static global::UnityEngine.Vector3 Read013(global::Core.Level.TerrainType self)=>self.@m_colorLX_V3;
        // movups xmm0,[rdx+0C0h]; mov rax,rcx; movups [rcx],xmm0; ret; UnityEngine.RectInt field offset 0xc0
        [Restores("Core.Level.LevelData","get_GridBounds")]
        public static global::UnityEngine.RectInt Read014(global::Core.Level.LevelData self)=>self.@m_buildModeCameraBorderBounds;
    }
}
