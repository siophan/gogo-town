using Core.Saving;
namespace GGT.Recovery.States { public static class RestoredSaveManagerConstantsCodex {
 // Native LoadSaveManager cctor: static offsets 0,4,8,0xC,0x14.
 [Restores("Core.Saving.LoadSaveManager",".cctor")]
 public static void Initialize(){
  LoadSaveManager.MaxAutoSaveSlots=12;
  LoadSaveManager.MaxSaveSlots=64;
  LoadSaveManager.MaxProfileCount=-1;
  LoadSaveManager.EmptySlotRef=new LoadSaveManager.SlotRef(-1,false);
  LoadSaveManager.s_autoSaveMinPlayerMoveDistanceSq=16f;
 }
}}
