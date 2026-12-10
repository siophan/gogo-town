using Core.Assets;using Core.Common;using Core.Localization;using Core.Utils;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredLocalizationUidResolutionCodex {
 [Restores("Core.Localization.LocalizationVariables","TryGetUID")]public static bool Resolve(LocalizationVariables self,string parameters,out UID value,out ScriptableObjectWithGUID asset){value=UID.Invalid;asset=null;if(parameters.StartsWith("/"))value=self.ProcessVariable(parameters);else if(Application.isPlaying){var found=AssetManager.Instance.GetAssetWithName<ScriptableObjectWithGUID>(parameters,false);if(found){asset=found;value=found.ID;}}return value.IsValid();}
}}
