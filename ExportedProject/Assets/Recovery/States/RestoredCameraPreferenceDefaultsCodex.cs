using Core.Cameras.Solvers;
using Core.Types;
namespace GGT.Recovery.States {
 public static class RestoredCameraPreferenceDefaultsCodex {
  [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", ".ctor")]
  public static void Orbit(OrbitCameraPreferences self) {
   self.ZoomRange = new FloatRange { Min = -.5f, Max = .5f };
   self.ZoomRange_Switch = new FloatRange { Min = -.5f, Max = .5f };
   self.ZoomRange_Switch2 = new FloatRange { Min = -.5f, Max = .5f };
   self.ResetTime = 1; self.ResetDuration = .5f; self.FieldOfView = 40;
   self.FollowSmoothing = 20; self.Alpha = .5f; self.RotationDegrees = 15;
  }
  [Restores("Core.Cameras.Solvers.SmoothedLookAtCameraPreferences", ".ctor")]
  public static void Smoothed(SmoothedLookAtCameraPreferences self) { self.BlendDuration = .3f; }
  [Restores("Core.Cameras.Solvers.LookAtCameraPreferences", ".ctor")]
  public static void LookAt(LookAtCameraPreferences self) { self.FollowSmoothing = 20; }
  [Restores("Core.Cameras.Solvers.FixedPositionCamera", ".ctor")]
  public static void Fixed(FixedPositionCamera self) { self.FoV = 40; }
  [Restores("Core.Cameras.Solvers.FreeCameraSolverPreferences", ".ctor")]
  public static void Free(FreeCameraSolverPreferences self) { self.SpeedMultiplier = 1.5f; }
  [Restores("Core.Cameras.Solvers.OrbitCameraPreferences", "GetFOVOffset")]
  public static float Fov(OrbitCameraPreferences self, float alpha, bool invert) {
   float first = invert ? self.FoV_High : self.FoV_Low;
   float last = invert ? self.FoV_Low : self.FoV_High;
   if (first <= 0) first = self.FieldOfView;
   float middle = self.FoV_Mid <= 0 ? self.FieldOfView : self.FoV_Mid;
   if (last <= 0) last = self.FieldOfView;
   float oneMinus = 1 - alpha;
   return first * (oneMinus * oneMinus) + middle * ((alpha + alpha) * oneMinus) + last * (alpha * alpha);
  }
 }
}
