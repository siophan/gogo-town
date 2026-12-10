using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Tools.Extensions;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredOrbitPostRefinementCodex {
  static bool Intersect(Ray ray, Vector3 point, Vector3 normal, out float distance) {
   normal = normal.normalized;
   float denominator = Vector3.Dot(ray.direction, normal);
   if (!(Mathf.Abs(denominator) > float.Epsilon)) { distance = float.PositiveInfinity; return false; }
   distance = Vector3.Dot(point - ray.origin, normal) / denominator;
   return distance >= 0;
  }
  [Restores("Core.Cameras.Solvers.OrbitCameraPreferences/Solver", "PostCameraUpdate")]
  public static bool Post(OrbitCameraPreferences.Solver self, float delta, Camera camera, Transform cameraTransform) {
   var offset = self.ScreenOffset;
   bool hasOverride = OrbitCameraPreferences.Solver.__f_m_hasScreenOffsetOverride(self);
   if (!hasOverride && Vector2Extensions.IsBasically(offset, Vector2.zero)) return false;
   ref float timer = ref OrbitCameraPreferences.Solver.__f_m_screenOffsetBlendTime(self);
   if (hasOverride && .3f > timer) timer += delta;
   var preferences = CameraSolver<OrbitCameraPreferences>.__bf_Preferences(self);
   float alpha = self.VertAlpha;
   var target = preferences.GetLookOffset(alpha, false) + OrbitCameraPreferences.Solver.__f_m_prevTargetWorldPosition(self);
   var normal = (target - self.Position).normalized;
   var rayX = OrbitCameraPreferences.Solver.ViewportPointToRay(OrbitCameraPreferences.Solver.__f_s_rayXVPPos(), camera);
   var rayY = OrbitCameraPreferences.Solver.ViewportPointToRay(OrbitCameraPreferences.Solver.__f_s_rayYVPPos(), camera);
   if (!Intersect(rayX, target, normal, out float x) || !Intersect(rayY, target, normal, out float y)) return false;
   var movement = (target - rayX.GetPoint(x)) * offset.x + (target - rayY.GetPoint(y)) * offset.y;
   if (!PlayerCameraSolver.__f_m_blend(self.Source.Solver).IsBlending) cameraTransform.position = cameraTransform.position + movement;
   else { var previous = cameraTransform.position; cameraTransform.position = previous + PlayerCameraSolver.__f_m_blend(self.Source.Solver).Evaluate(Vector3.zero, movement); }
   OrbitCameraPreferences.Solver.__f_m_modifiedPosition(self) = cameraTransform.position;
   return true;
  }
 }
}
