using System;using Core.Localization.Libraries;using Core.Utils;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredLocalizationLibraryPopulationCodex {
 const string T="Core.Localization.Libraries.RuntimeLibrary";
 [Restores(T+"/Entry",".ctor")]
 public static void Entry(ref RuntimeLibrary.Entry self,string key,string value){self.Key=key;self.Value=value;}
 [Restores(T+"/Entry",".ctor")]
 public static void Entry(ref RuntimeLibrary.Entry self,StringLibrarySource.Entry entry){self.Key=entry.Key;self.Value=entry.Value;}
 [Restores(T,"ClearRuntimeLibraries")]
 public static void Clear(RuntimeLibrary self){RuntimeLibrary.__f_m_text(self).Clear();}
 [Restores(T,"AddToRuntimeLibrary")]
 public static void Add(RuntimeLibrary self,IStringLibrary source){source.AddToRuntimeLibrary(self);}
 [Restores(T,"AddEntry")]
 public static void Add(RuntimeLibrary self,UID id,string value){string key=string.Empty;RuntimeLibrary.__f_m_keys(self).TryGetValue(id,out key);if(!RuntimeLibrary.__f_m_text(self).TryAdd(id,new RuntimeLibrary.Entry(key,value)))Duplicate(id,false);}
 [Restores(T,"AddEntry")]
 public static void Add(RuntimeLibrary self,StringLibrarySource.Entry entry){if(!RuntimeLibrary.__f_m_text(self).TryAdd(entry.UID,new RuntimeLibrary.Entry(entry)))Duplicate(entry.UID,false);}
 [Restores(T,"InitialiseKeys")]
 public static void Keys(RuntimeLibrary self,StringLibrarySource source){var entries=source.Entries;foreach(var entry in entries)if(!RuntimeLibrary.__f_m_keys(self).TryAdd(entry.UID,entry.Key))Duplicate(entry.UID,true);}
 [Restores("Core.Localization.Libraries.StringLibrarySource","AddToRuntimeLibrary")]
 public static void Source(StringLibrarySource self,RuntimeLibrary library){var entries=self.Entries;foreach(var entry in entries)library.AddEntry(entry);}
 static void Duplicate(UID id,bool key){Core.Debugging.Log.Error(string.Format(key?"Duplicate key detected: {0}":"Duplicate entry detected: {0}",id),null);Debug.LogException(new Exception(key?"Duplicate localisation key detected":"Duplicate localisation entry detected"));}
}}
