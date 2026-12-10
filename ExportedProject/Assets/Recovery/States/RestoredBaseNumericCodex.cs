using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredBaseNumericCodex {
  const string T="Core.Utils.BaseExtensions";
  [Restores(T,"WrapInt")]
  public static int Wrap(int x,int lower,int upper){unchecked{int width=upper-lower+1;if(x<lower)x=width-(lower-x)%width+lower;return (x-lower)%width+lower;}}
  [Restores(T,"GetDigitIndex")]
  public static int Digit(int x,int digit){int n=unchecked(digit-1);while(n>0){x/=10;n--;}return x%10;}
  [Restores(T,"PingpongInt")]
  public static int Pingpong(int x,int range){if(range<2)return 0;unchecked{int distance=range-x%(range*2-2)-1;int absolute=distance<0?-distance:distance;return range-absolute-1;}}
  [Restores(T,"Square")]
  public static float Square(float x)=>x*x;
  [Restores(T,"FracTrunc")]
  public static float Fraction(float x){float a=Mathf.Abs(x);return a-Mathf.Floor(a);}
  [Restores(T,"CurveSmoothInOut")]
  public static float Smooth(float x)=>(3f-(x+x))*(x*x);
  [Restores(T,"CurveSmoothIn")]
  public static float SmoothIn(float x)=>x*x;
  [Restores(T,"CurveSmoothOut")]
  public static float SmoothOut(float x){float a=1f-x;return 1f-a*a;}
  [Restores(T,"QuadraticLerp")]
  public static float Quadratic(float a,float b,float c,float t){float u=1f-t;float aa=u*u;float bb=(u+u)*t;float cc=t*t;return (bb*b+aa*a)+cc*c;}
  [Restores(T,"QuadraticLerp")]
  public static Vector3 QuadraticVector(Vector3 a,Vector3 b,Vector3 c,float t){float u=1f-t;float aa=u*u;float bb=(u+u)*t;float cc=t*t;return new Vector3((bb*b.x+aa*a.x)+cc*c.x,(bb*b.y+aa*a.y)+cc*c.y,(bb*b.z+aa*a.z)+cc*c.z);}
  [Restores(T,"SetAlpha")]
  public static Color Alpha(Color x,float alpha){x.a=alpha;return x;}
 }
}
