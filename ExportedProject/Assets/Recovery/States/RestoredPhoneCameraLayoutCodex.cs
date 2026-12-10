using Core.Cameras.Solvers;using Core.UI.Menus.Phone;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredPhoneCameraLayoutCodex {
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","AdjustCameraIfRequired")]
 public static void Camera(UIMenu_Phone self,UIMenu_Phone.EOrientation orientation){var orbit=self.OwnerPlayer.m_cameraModule.Solver.ActiveSolver as OrbitCameraPreferences.Solver;if(orbit==null)return;float width=orientation==0?self.m_portraitContainer.rect.width:self.m_landscapeContainer.rect.width;float ratio=width/self.RectTransform.rect.width;var scale=self.RectTransform.localScale;orbit.SetScreenOffsetOverride(new Vector2(scale.x*ratio+0f,0f));}
 [Restores("Core.UI.Menus.Phone.UIMenu_Phone","AdjustPhoneUIScale")]
 public static void Scale(UIMenu_Phone self){var available=self.RectTransform.rect;var landscape=self.m_landscapeContainer.rect;if(landscape.width>available.width){float scale=self.RectTransform.rect.width/self.m_landscapeContainer.rect.width;self.RectTransform.localScale=Vector3.one*scale;}else self.RectTransform.localScale=Vector3.one;}
}}
