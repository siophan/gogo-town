using Core.Localization;
namespace GGT.Recovery.States {public static class RestoredLocalizedSanitizationCodex {
 [Restores("Core.Localization.LocalizationUtils","SanitiseString")]public static string Length(string value,int length)=>!string.IsNullOrEmpty(value)&&value.Length>length?value.Substring(0,length):value;
 [Restores("Core.Localization.LocalizationManager","SanitizeUserString")]public static string User(LocalizationManager self,string value)=>value;
 [Restores("Core.Localization.LocalizationManager","TrySanitizeUserString")]public static string Cached(LocalizationManager self,string value,ref bool shouldSanitise,ref string sanitized)=>shouldSanitise?sanitized:value;
}}
