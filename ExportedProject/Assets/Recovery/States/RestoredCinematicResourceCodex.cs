using System;using Core.Cameras;using Core.Cinematics;using Core.Tools.Extensions;using Core.UI.Menus.OverlayFX;using UnityEngine;using UnityEngine.AddressableAssets;using UnityEngine.ResourceManagement.AsyncOperations;
namespace GGT.Recovery.States {public static class RestoredCinematicResourceCodex {
 [Restores("Core.Cinematics.CinematicSO","RequestSequence")]
 public static void Request(CinematicSO self,Action<ICinematicSequence> ready,ICinematicData data){var operation=CinematicExportResourceAdapterCodex.Instantiate(self.m_cinematicPrefabRef,CinematicSO.s_globalCinePosOffset);operation.Completed+=handle=>Complete(self,ready,handle);}
 // Reconstructs the native display-class callback as the implementation of RequestSequence.
 // The compiler-generated original callback is not independently bound or counted.
 public static void Complete(CinematicSO self,Action<ICinematicSequence> ready,AsyncOperationHandle<GameObject> operation){
  if(operation.Status==AsyncOperationStatus.Succeeded&&operation.Result){var go=operation.Result;var sequence=go.GetComponent<CinematicSequence>();if(sequence){var position=self.GetAnchorPosition(out var level);go.transform.SetPositionAndRotation(position,Quaternion.identity);sequence.m_targetPosition=level;ready?.Invoke(sequence);}else{Core.Debugging.Log.Error(Core.Debugging.LogFilters.Cinematic,"ERROR: cine stub "+self.name+" prefab is missing a CinematicSequence component!",null);CinematicExportResourceAdapterCodex.Destroy(go);}}
  else{Core.Debugging.Log.Error(Core.Debugging.LogFilters.Cinematic,"ERROR: cine stub "+self.name+" has not been able to load the asset reference!",null);if(operation.IsValid())Addressables.Release(operation);}
 }
 [Restores("Core.Cinematics.CinematicSO","DestroySequence")]
 public static void Destroy(CinematicSO self,ICinematicSequence sequence){if(sequence is CinematicSequence cinematic){CinematicExportResourceAdapterCodex.Destroy(cinematic.gameObject);CinematicEvent_CameraProxy.RemoveAnyCineProxyCamera(CameraTransition.EaseInOut_1);var fade=UIMenu_OverlayFX.Instance.m_fade;fade.m_outOverride=1f;fade.Deactivate(true);}}
}}
