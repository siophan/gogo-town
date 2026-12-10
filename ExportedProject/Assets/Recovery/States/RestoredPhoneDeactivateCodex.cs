using Core.Cameras.Solvers;using Core.Commands;using Core.UI;using Core.UI.Menus.Phone;using DG.Tweening;
namespace GGT.Recovery.States {public static class RestoredPhoneDeactivateCodex {
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","OnDeactivateInternal")]
 public static void Deactivate(UIMenu_Phone self,bool saveDesiredState){GGT.Recovery.UI.RestoredUIMenuController.OnDeactivateInternal(self,saveDesiredState);ActionMapMenu.IActionMapMenu.PopMap(self.OwnerActorId,self);if(self.m_appInstall.HasPendingInstall)self.m_appInstall.TerminateInstall();self.ResetOrientation();self.m_pendingAppDef=null;self.m_appTransition.Deactivate(true);self.OnPhoneRotationComplete(true);self.m_appContainer.DOComplete(false);self.m_hoverLabel.Deactivate(true);var orbit=self.OwnerPlayer.m_cameraModule.Solver.ActiveSolver as OrbitCameraPreferences.Solver;if(orbit!=null)orbit.ClearScreenOffsetOverride();CMD_MarkAsSeen.SendPendingSeen(self.OwnerActorId);}
}}
