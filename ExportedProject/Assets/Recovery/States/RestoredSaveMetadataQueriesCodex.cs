using Core.Saving;
namespace GGT.Recovery.States { public static class RestoredSaveMetadataQueriesCodex {
 [Restores("Core.Saving.SaveMetaData","get_CanLoad")]
 public static bool CanLoad(ref SaveMetaData self)=>(int)self.ErrorCode==0;
 [Restores("Core.Saving.SaveMetaData","get_CanDisplay")]
 public static bool CanDisplay(ref SaveMetaData self){var code=(int)self.ErrorCode;return code==0||code==1||code==2;}
 [Restores("Core.Saving.SaveMetaData","get_CanAutoOverwrite")]
 public static bool CanOverwrite(ref SaveMetaData self)=>(int)self.SlotType==1||(int)self.ErrorCode==3;
 [Restores("Core.Saving.SaveMetaData","get_DateTime")]
 public static System.DateTime Date(ref SaveMetaData self)=>System.DateTime.FromFileTime(self.Date);
 [Restores("Core.Saving.SaveMetaData","get_DisplayName")]
 public static string Display(ref SaveMetaData self)=>(int)self.ErrorCode!=0?"Empty":System.DateTime.FromFileTime(self.Date).ToString("G");
}}
