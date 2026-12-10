// Generated only from exact two-instruction native field getters plus metadata offsets.
// Manifest: Recovery/codex-validation/native-method-field-audit/verified-fields.json
// Existing original IL bodies, already-bound methods, active agent domains and NPC work are excluded.
namespace GGT.Recovery.States {
    public static class RestoredNativeMethodFieldsCodex {
        // Native mov eax,[rcx+10h]; ret; Core.IconStudio/MultiShotParams.m_index
        [Restores("Core.IconStudio/MultiShotParams","GetIndex")]
        public static int Read000(global::Core.IconStudio.MultiShotParams self)=>global::Core.IconStudio.MultiShotParams.__f_m_index(self);
        // Native mov eax,[rcx+64h]; ret; Core.UI.Inventory.Modes.InventoryMode_Paint.m_activeIndex
        [Restores("Core.UI.Inventory.Modes.InventoryMode_Paint","GetIndexForCurrent")]
        public static int Read001(global::Core.UI.Inventory.Modes.InventoryMode_Paint self)=>self.@m_activeIndex;
        // Native movzx eax,byte ptr [rcx+50h]; ret; Core.UI.Alignment.UIC_Alignable.m_alignHorizontally
        [Restores("Core.UI.Alignment.UIC_Alignable","Core.UI.Alignment.IAlignable.get_AlignHorizontally")]
        public static bool Read002(global::Core.UI.Alignment.UIC_Alignable self)=>self.@m_alignHorizontally;
        // Native movzx eax,byte ptr [rcx+51h]; ret; Core.UI.Alignment.UIC_Alignable.m_alignVertically
        [Restores("Core.UI.Alignment.UIC_Alignable","Core.UI.Alignment.IAlignable.get_AlignVertically")]
        public static bool Read003(global::Core.UI.Alignment.UIC_Alignable self)=>self.@m_alignVertically;
        // Native mov rax,[rcx+10h]; ret; Core.UI.Menus.Credits.CreditsSO/Entry.Text
        [Restores("Core.UI.Menus.Credits.CreditsSO/Entry","GetText")]
        public static string Read004(global::Core.UI.Menus.Credits.CreditsSO.Entry self)=>self.@Text;
        // Native movss xmm0,dword ptr [rcx+10h]; ret; Core.Utils.SpringHelper/SpringFloat.currentVal
        [Restores("Core.Utils.SpringHelper/SpringFloat","GetCurrentVal")]
        public static float Read005(global::Core.Utils.SpringHelper.SpringFloat self)=>global::Core.Utils.SpringHelper.SpringFloat.__f_currentVal(self);
        // Native movss xmm0,dword ptr [rcx+14h]; ret; Core.Utils.SpringHelper/SpringFloat.velocity
        [Restores("Core.Utils.SpringHelper/SpringFloat","GetCurrentVelocity")]
        public static float Read006(global::Core.Utils.SpringHelper.SpringFloat self)=>global::Core.Utils.SpringHelper.SpringFloat.__f_velocity(self);
        // Native movss xmm0,dword ptr [rcx+0B4h]; ret; Core.Cameras.Solvers.LookAtCameraSolver.<Core.Cameras.Solvers.IBlendable.BlendTime>k__BackingField
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.get_BlendTime")]
        public static float Read007(global::Core.Cameras.Solvers.LookAtCameraSolver self)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_BlendTime(self);
        // Native movzx eax,byte ptr [rcx+0C4h]; ret; Core.Cameras.Solvers.LookAtCameraSolver.<Core.Cameras.Solvers.IBlendable.HasCustomTransition>k__BackingField
        [Restores("Core.Cameras.Solvers.LookAtCameraSolver","Core.Cameras.Solvers.IBlendable.get_HasCustomTransition")]
        public static bool Read008(global::Core.Cameras.Solvers.LookAtCameraSolver self)=>global::Core.Cameras.Solvers.LookAtCameraSolver.__bf_Core_Cameras_Solvers_IBlendable_HasCustomTransition(self);
        // Native mov rax,[rcx+28h]; ret; Core.Common.ScriptableObjectWithGUID.m_threadSafeName
        [Restores("Core.Common.ScriptableObjectWithGUID","ToString")]
        public static string Read009(global::Core.Common.ScriptableObjectWithGUID self)=>self.@m_threadSafeName;
        // Native movzx eax,byte ptr [rcx+49h]; ret; Core.Audio.AudioManager/AudioEvent.m_IsLooping
        [Restores("Core.Audio.AudioManager/AudioEvent","IsLooping")]
        public static bool Read010(global::Core.Audio.AudioManager.AudioEvent self)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_IsLooping(self);
        // Native movzx eax,byte ptr [rcx+48h]; ret; Core.Audio.AudioManager/AudioEvent.m_pauseState
        [Restores("Core.Audio.AudioManager/AudioEvent","IsPaused")]
        public static bool Read011(global::Core.Audio.AudioManager.AudioEvent self)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_pauseState(self);
        // Native movzx eax,byte ptr [rcx+128h]; ret; Core.Audio.AudioManager.bMusicDisabled
        [Restores("Core.Audio.AudioManager","IsMusicDisabled")]
        public static bool Read012(global::Core.Audio.AudioManager self)=>self.@bMusicDisabled;
        // Native movss xmm0,dword ptr [rcx+38h]; ret; Core.Audio.SoundData_Ambience.baseVolume
        [Restores("Core.Audio.SoundData_Ambience","GetVolume")]
        public static float Read013(global::Core.Audio.SoundData_Ambience self)=>self.@baseVolume;
        // Native movss xmm0,dword ptr [rcx+30h]; ret; Core.Audio.RadioSound.volumeMod
        [Restores("Core.Audio.RadioSound","GetVolume")]
        public static float Read014(global::Core.Audio.RadioSound self)=>self.@volumeMod;
        // Native mov eax,[rcx+40h]; ret; Core.TownInfo.TownInfoRuntimeData/IndustryData.OwnerId
        [Restores("Core.TownInfo.TownInfoRuntimeData/IndustryData","Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_SlotStatusWidget.ISlotOwner.get_OwnerRootId")]
        public static int Read015(global::Core.TownInfo.TownInfoRuntimeData.IndustryData self)=>self.@OwnerId;
        // Native mov eax,[rcx+38h]; ret; Core.TownInfo.TownInfoRuntimeData/ActorData.<Id>k__BackingField
        [Restores("Core.TownInfo.TownInfoRuntimeData/HouseData","Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_SlotStatusWidget.ISlotOwner.get_OwnerRootId")]
        public static int Read016(global::Core.TownInfo.TownInfoRuntimeData.HouseData self)=>global::Core.TownInfo.TownInfoRuntimeData.ActorData.__bf_Id(self);
    }
}
