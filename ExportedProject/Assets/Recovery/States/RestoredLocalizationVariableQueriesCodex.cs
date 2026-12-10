using Core.Localization;using Core.Managers.Common;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredLocalizationVariableQueriesCodex {
 const string T="Core.Localization.LocalizationVariables";
 [Restores(T,"ProcessVariable")]public static UID Variable(LocalizationVariables self,string path){if(path.StartsWith("/")){var values=LocalizationVariables.__f_m_uidVariables(self);var key=path.Substring(1,path.Length-1);if(values.TryGetValue(key,out var result))return result;}return UID.Invalid;}
 [Restores(T,"GetTownName")]public static string Town(LocalizationVariables self)=>RuntimeManager.Instance?RuntimeManager.Instance.TownName:"Go-Go Town";
}}
