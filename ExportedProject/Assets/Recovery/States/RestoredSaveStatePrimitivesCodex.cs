using Core.Saving;
namespace GGT.Recovery.States { public static class RestoredSaveStatePrimitivesCodex {
 [Restores("Core.Saving.LoadSaveManager","get_NumTownProfiles")]
 public static int Count(LoadSaveManager self)=>self.m_townProfiles.Count;
 [Restores("Core.Saving.LoadSaveManager","OnSaveBegin")]
 public static void SaveBegin(LoadSaveManager self)=>self.m_saving=true;
 [Restores("Core.Saving.LoadSaveManager","OnSaveEnd")]
 public static void SaveEnd(LoadSaveManager self)=>self.m_saving=false;
 [Restores("Core.Saving.LoadSaveManager","FlagAutoSave")]
 public static void Flag(LoadSaveManager self)=>self.m_startAutosave=true;
 [Restores("Core.Saving.LoadSaveManager","SetSaveOnExit")]
 public static void ExitFlag(LoadSaveManager self)=>self.m_saveOnExit=true;
 [Restores("Core.Saving.LoadSaveManager","OnLoadBegin")]
 public static void LoadBegin(LoadSaveManager self)=>self.m_loading=true;
 [Restores("Core.Saving.LoadSaveManager","OnLoadEnd")]
 public static void LoadEnd(LoadSaveManager self)=>self.m_loading=false;
 [Restores("Core.Saving.LoadSaveManager","ClearPendingSaves")]
 public static void ClearPending(LoadSaveManager self){
  self.m_pendingSaveCommit=default;
  if((int)self.m_saveCommitState==1)self.m_saveCommitState=(LoadSaveManager.SaveCommitState)0;
  else if((int)self.m_saveCommitState==3)self.m_saveCommitState=(LoadSaveManager.SaveCommitState)2;
 }
 [Restores("Core.Saving.LoadSaveManager","OnSaveCommitWriteEnd")]
 public static void WriteEnd(LoadSaveManager self)=>self.m_saveCommitState=(LoadSaveManager.SaveCommitState)((int)self.m_saveCommitState==3?1:0);
}}
