// Original short branches verified including raw target bytes; no I/O or higher-level sequence emulation.
namespace GGT.Recovery.States { public static class RestoredNativeShortBranchesCodex {
 [Restores("Core.Cinematics.CinematicEvent_Wait","InternalTriggerEvent")]
 public static bool Trigger(global::Core.Cinematics.CinematicEvent_Wait self)=>!self.m_waitUntilEnded&&!self.m_isDelayWaiting;
 [Restores("Core.UI.Menus.Storage.UIV_StorageList","get_HasTarget")]
 public static bool HasTarget(global::Core.UI.Menus.Storage.UIV_StorageList self)=>(int)self.m_type==1||self.m_storageId>0;
 [Restores("Core.Audio.AudioManager/AudioEvent","IsPreventingDuplicates")]
 public static bool Prevents(global::Core.Audio.AudioManager.AudioEvent self)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_preventDupes(self)&&!global::Core.Audio.AudioManager.AudioEvent.__f_m_IsLooping(self);
 [Restores("Core.Saving.LoadSaveManager","get_IsBusy")]
 public static bool Busy(global::Core.Saving.LoadSaveManager self)=>self.m_saving||self.m_loading;
 [Restores("Core.Saving.LoadSaveManager","get_HasPendingLoad")]
 public static bool Pending(global::Core.Saving.LoadSaveManager self)=>self.m_loading&&self.m_pendingLoad.Index!=-1;
 [Restores("Core.Level.TerrainType","get_NoTerraformUnderActors")]
 public static bool NoTerraform(global::Core.Level.TerrainType self){var category=(int)self.m_category;return category!=2&&category!=4;}
 [Restores("Core.Saving.LoadSaveManager/SlotRef",".ctor")]
 public static void SlotCtor(ref global::Core.Saving.LoadSaveManager.SlotRef self,int a_index,bool a_isAutoSave){self.Index=a_index;self.IsAutoSave=a_isAutoSave;}
 [Restores("Core.Saving.LoadSaveManager/SlotRef","IsValid")]
 public static bool SlotValid(ref global::Core.Saving.LoadSaveManager.SlotRef self)=>self.Index!=-1;
}}
