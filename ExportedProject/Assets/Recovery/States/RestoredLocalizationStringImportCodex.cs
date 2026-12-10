using System.Collections.Generic;using Core.Localization.Libraries;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredLocalizationStringImportCodex {
 [Restores("Core.Localization.Libraries.StringLibrary","TrySetEntry")]
 public static bool Set(StringLibrary self,UID id,string value,bool create,bool machine){for(int i=0;i<self.Entries.Length;i++){var entry=self.Entries[i];if(entry.UID!=id)continue;if(entry.Value==value)return false;entry.Value=value;entry.IsMachineTranslated=machine;self.Entries[i]=entry;return true;}return false;}
 [Restores("Core.Localization.Libraries.StringLibrary","Import")]
 public static bool Import(StringLibrary self,Dictionary<UID,string> data){bool changed=false;foreach(var pair in data)changed|=self.TrySetEntry(pair.Key,pair.Value,true,false);return changed;}
}}
