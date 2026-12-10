using System.Collections.Generic;using Core.Localization.Libraries;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredLocalizationStringLibraryCodex {
 const string T="Core.Localization.Libraries.StringLibrary";
 [Restores(T,"TryGetEntry")]
 public static bool One(StringLibrary self,UID id,out StringLibrary.Entry output){foreach(var entry in self.Entries)if(entry.UID==id){output=entry;return true;}output=default;return false;}
 [Restores(T,"TryGetEntries")]
 public static bool Many(StringLibrary self,UID id,out List<StringLibrary.Entry> output){output=new List<StringLibrary.Entry>();foreach(var entry in self.Entries)if(entry.UID==id)output.Add(entry);return output.Count>0;}
 [Restores(T,"HasKey")]
 public static bool Has(StringLibrary self,UID id){foreach(var entry in self.Entries)if(entry.UID==id)return true;return false;}
 [Restores(T,"NumRemoved")]
 public static int Removed(StringLibrary.Entry[] entries,List<StringLibrary.Entry> remaining){int count=0;foreach(var entry in entries){bool found=false;foreach(var other in remaining)if(other.UID==entry.UID){found=true;break;}if(!found)count++;}return count;}
 [Restores(T,"AddToRuntimeLibrary")]
 public static void Add(StringLibrary self,RuntimeLibrary library){foreach(var entry in self.Entries)library.AddEntry(entry.UID,entry.Value);}
}}
