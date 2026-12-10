using System;using System.Collections.Generic;using Core.Localization.Data;
namespace GGT.Recovery.States {public static class RestoredLocalizationDataQueriesCodex {
 [Restores("Core.Localization.Data.LocalizedData","GetSourceLanguageCodes")]
 public static List<string> Codes(LocalizedData self){var result=new List<string>();foreach(var item in self.m_languageData)result.Add(item.Code);return result;}
 [Restores("Core.Localization.Data.LocalizedData","GetLanguage")]
 public static LocalizedData.LanguageDef Language(LocalizedData self,string code){for(int i=0;i<self.m_languageData.Count;i++)if(string.Equals(self.m_languageData[i].Code,code,StringComparison.OrdinalIgnoreCase))return self.m_languageData[i];return null;}
}}
