using System;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMathsAnglesCodex {
  const string M="Core.Utils.MathsHelper",A="Core.Utils.AngleHelper";
  static Exception Range(object min,object max)=>new Exception(string.Format("MinValue: {0} must be smaller than MaxValue: {1}",min,max));
  [Restores(M,"Wrap")]
  public static int WrapInt(int value,int min,int max){if(min==max)return min;if(min>max)throw Range(min,max);unchecked{int width=max-min+1;return ((value-min)%width+width)%width+min;}}
  [Restores(M,"Wrap")]
  public static float WrapFloat(float value,float min,float max){if(Mathf.Approximately(min,max))return min;if(min>max)throw Range(min,max);float width=max-min;return ((value-min)%width+width)%width+min;}
  static float NativeRound(float v){double integral=Math.Truncate((double)v),fraction=(double)v-integral;if(v>=0){if(fraction==.5d)return (float)integral+(((long)integral&1)!=0?1f:0f);return MathF.Floor(v+.5f);}if(fraction==-.5d)return (float)integral-(((long)integral&1)!=0?1f:0f);return MathF.Ceiling(v-.5f);}
  [Restores(M,"Snap")]
  public static float Snap(float value,float snap)=>NativeRound(value/snap)*snap;
  [Restores(M,"Frac")]
  public static float Frac(float x)=>x-MathF.Floor(x);
  [Restores(M,"FracTrunc")]
  public static float FracTrunc(float x){float a=Math.Abs(x);return a-MathF.Floor(a);}
  [Restores(M,"CharToInt")]
  public static int Char(char ch,int fallback)=>ch>='0'&&ch<='9'?ch-'0':fallback;
  [Restores(M,"FixQuaternion")]
  public static void Fix(ref Quaternion q){if(q.x==0&&q.y==0&&q.z==0&&q.w==0)q=Quaternion.identity;}
  [Restores(M,"GetQuadraticCoordinates")]
  public static float Quadratic(float start,float middle,float end,float t){float inv=1f-t;return ((t+t)*inv)*middle+(inv*inv)*start+(t*t)*end;}
  [Restores(M,"GetQuadraticCoordinates")]
  public static Vector3 Quadratic3(Vector3 start,Vector3 middle,Vector3 end,float t){float inv=1f-t,s=inv*inv,m=(t+t)*inv,e=t*t;return m*middle+s*start+e*end;}
  [Restores(M,"GetQuadraticCoordinatesMidPointIntersect")]
  public static float ThroughMiddle(float start,float middle,float end,float t){float inv=1f-t,control=(middle+middle)-(start+end)*.5f;return control*((t+t)*inv)+(inv*inv)*start+(t*t)*end;}
  [Restores(M,"GetQuadraticCoordinatesMidPointIntersect")]
  public static Vector3 ThroughMiddle3(Vector3 start,Vector3 middle,Vector3 end,float t){float inv=1f-t,s=inv*inv,m=(t+t)*inv,e=t*t;Vector3 control=2f*middle-(end+start)*.5f;return control*m+start*s+end*e;}
  [Restores(A,"NormalizeAngle")]
  public static float Normalize(float angle){while(angle>360f)angle+=-360f;while(angle<0)angle+=360f;return angle;}
  [Restores(A,"WrapAngleToRange")]
  public static int WrapAngle(int angle){int value=angle%360;return value<0?value+360:value;}
 }
}
