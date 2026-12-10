// Generated only from exact two-instruction native field setters plus metadata offsets.
// Manifest: Recovery/codex-validation/native-scalar-setter-audit/verified-fields.json
// Existing original IL bodies, already-bound methods, active agent domains and NPC work are excluded.
namespace GGT.Recovery.States {
    public static class RestoredNativeScalarSettersCodex {
        // Native mov [rcx+10h],edx; ret; Core.IconStudio/MultiShotParams.m_index
        [Restores("Core.IconStudio/MultiShotParams","SetIndex")]
        public static void Write000(global::Core.IconStudio.MultiShotParams self,int value)=>global::Core.IconStudio.MultiShotParams.__f_m_index(self)=value;
        // Native mov [rcx+64h],edx; ret; Core.UI.Inventory.Modes.InventoryMode_Paint.m_activeIndex
        [Restores("Core.UI.Inventory.Modes.InventoryMode_Paint","SetHoverVisual")]
        public static void Write001(global::Core.UI.Inventory.Modes.InventoryMode_Paint self,int value)=>self.@m_activeIndex=value;
        // Native mov [rcx+94h],edx; ret; Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_AlertHistory.m_id
        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_AlertHistory","Set")]
        public static void Write002(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_AlertHistory self,int value)=>self.@m_id=value;
        // Native mov [rcx+88h],edx; ret; Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_LocationHeading.m_actorId
        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_LocationHeading","Set")]
        public static void Write003(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_LocationHeading self,int value)=>self.@m_actorId=value;
        // Native mov [rcx+90h],edx; ret; Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Owner.m_actorId
        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Owner","Set")]
        public static void Write004(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Owner self,int value)=>self.@m_actorId=value;
        // Native movss dword ptr [rcx+0B4h],xmm1; ret; Core.Cameras.Solvers.LookAtCameraSolver.<Core.Cameras.Solvers.IBlendable.BlendTime>k__BackingField
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.set_BlendTime")]
        public static void Write005(global::Core.Cameras.Solvers.LookAtCameraSolver self,float value)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_BlendTime(self)=value;
        // Native mov [rcx+0C4h],dl; ret; Core.Cameras.Solvers.LookAtCameraSolver.<Core.Cameras.Solvers.IBlendable.HasCustomTransition>k__BackingField
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.set_HasCustomTransition")]
        public static void Write006(global::Core.Cameras.Solvers.LookAtCameraSolver self,bool value)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_HasCustomTransition(self)=value;
        // Native mov [rcx+10h],edx; ret; Core.Alerts.AlertTypes.AlertGroup.Target
        [Restores("Core.Alerts.AlertTypes.AlertGroup","SetTarget")]
        public static void Write007(global::Core.Alerts.AlertTypes.AlertGroup self,int value)=>self.@Target=value;
        // Native movss dword ptr [rcx+38h],xmm1; ret; Core.Audio.AudioManager/AudioEvent.m_basePitch
        [Restores("Core.Audio.AudioManager/AudioEvent","SetPitch")]
        public static void Write008(global::Core.Audio.AudioManager.AudioEvent self,float value)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_basePitch(self)=value;
        // Native mov [rcx+18h],dl; ret; Core.Audio.AudioManager/AudioEvent.m_IsAutoDuckingMusic
        [Restores("Core.Audio.AudioManager/AudioEvent","SetAutoDuck")]
        public static void Write009(global::Core.Audio.AudioManager.AudioEvent self,bool value)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_IsAutoDuckingMusic(self)=value;
        // Native mov [rcx+49h],dl; ret; Core.Audio.AudioManager/AudioEvent.m_IsLooping
        [Restores("Core.Audio.AudioManager/AudioEvent","SetLooping")]
        public static void Write010(global::Core.Audio.AudioManager.AudioEvent self,bool value)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_IsLooping(self)=value;
        // Native mov [rcx+58h],dl; ret; Core.Audio.AudioManager/AudioEvent.m_preventDupes
        [Restores("Core.Audio.AudioManager/AudioEvent","SetPreventDuplicates")]
        public static void Write011(global::Core.Audio.AudioManager.AudioEvent self,bool value)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_preventDupes(self)=value;
        // Native movss dword ptr [rcx+74h],xmm1; ret; Core.Audio.AudioManager/AudioEvent_Positional.m_dopplerLevel
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional","SetDoppler")]
        public static void Write012(global::Core.Audio.AudioManager.AudioEvent_Positional self,float value)=>global::Core.Audio.AudioManager.AudioEvent_Positional.__f_m_dopplerLevel(self)=value;
        // Native movss dword ptr [rcx+78h],xmm1; ret; Core.Audio.AudioManager/AudioEvent_Positional.m_phaseOffset
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional","SetPhaseOffset")]
        public static void Write013(global::Core.Audio.AudioManager.AudioEvent_Positional self,float value)=>global::Core.Audio.AudioManager.AudioEvent_Positional.__f_m_phaseOffset(self)=value;
        // Native movss dword ptr [rcx+7Ch],xmm1; ret; Core.Audio.AudioManager/AudioEvent_Positional.m_distanceMul
        [Restores("Core.Audio.AudioManager/AudioEvent_Positional","SetDistance")]
        public static void Write014(global::Core.Audio.AudioManager.AudioEvent_Positional self,float value)=>global::Core.Audio.AudioManager.AudioEvent_Positional.__f_m_distanceMul(self)=value;
    }
}
