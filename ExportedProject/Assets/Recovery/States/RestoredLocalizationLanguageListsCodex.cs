using System.Collections.Generic;
using Core.Localization;
using Core.Localization.Data;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredLocalizationLanguageListsCodex {
  [Restores("Core.Localization.LocalizationManager","PopulateActiveLanguages")]
  public static void Populate(LocalizationManager self){self.m_activeLanguages=new List<LocalizedData.LanguageDef>(self.m_locData.LanguageData);}
  [Restores("Core.Localization.LocalizationManager","get_ActiveLanguages")]
  public static List<LocalizedData.LanguageDef> Active(LocalizationManager self){if(self.m_activeLanguages==null)self.PopulateActiveLanguages();return self.m_activeLanguages;}
  [Restores("Core.Localization.LocalizationManager","get_ActiveLanguageCount")]
  public static int Count(LocalizationManager self){return self.ActiveLanguages.Count;}
  [Restores("Core.Localization.LocalizationManager","GetActiveLanguageCodes")]
  public static void Codes(LocalizationManager self,ref List<string> output){output.Clear();foreach(var item in self.ActiveLanguages)output.Add(item.Code);}
  [Restores("Core.Localization.LocalizationManager","GetActiveLanguageNames")]
  public static void Names(LocalizationManager self,ref List<LocalizedString> output){output.Clear();foreach(var item in self.ActiveLanguages)output.Add(item.Language);}
  [Restores("Core.Localization.LocalizationManager","GetActiveSystemLanguages")]
  public static void Systems(LocalizationManager self,ref List<SystemLanguage> output){output.Clear();foreach(var item in self.ActiveLanguages)output.Add(item.SystemLanguageValue);}
 }
}
