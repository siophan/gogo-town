using UnityEngine;
using Core.UI.Components;
namespace GGT.Recovery.States {
 public static class RestoredUIParallaxCodex {
  const string T="Core.UI.Components.UIC_ParallaxScroll";
  static float Clamp(float value,float min,float max){if(value<min)return min;if(value>max)return max;return value;}
  [Restores(T,".ctor")]
  public static void Construct(UIC_ParallaxScroll self){self.m_panDistance=720f;self.m_smoothSpeed=8f;self.m_autoPan=true;self.m_autoPanPeriod=12f;self.m_handicam=true;self.m_handicamZoom=1.12f;self.m_handicamAmplitude=new Vector2(40f,28f);self.m_handicamFrequency=new Vector2(.37f,.29f);}
  [Restores(T,"SetPan")]
  public static void SetPan(UIC_ParallaxScroll self,float a_normalized)=>self.m_targetNormalized=Clamp(a_normalized,-1f,1f);
  [Restores(T,"SetPanImmediate")]
  public static void SetImmediate(UIC_ParallaxScroll self,float a_normalized){float pan=Clamp(a_normalized,-1f,1f);self.m_targetNormalized=pan;self.m_currentNormalized=pan;self.ApplyOffsets();}
  [Restores(T,"Awake")]
  public static void Awake(UIC_ParallaxScroll self){float x=Random.Range(0f,1000f);float y=Random.Range(0f,1000f);self.m_handicamSeed=new Vector2(x,y);}
  [Restores(T,"OnEnable")]
  public static void Enable(UIC_ParallaxScroll self)=>self.ApplyOffsets();
  [Restores(T,"LateUpdate")]
  public static void Update(UIC_ParallaxScroll self){
   if(self.m_autoPan){self.m_autoPanTime+=Time.unscaledDeltaTime;float phase=self.m_autoPanPeriod>0f?(self.m_autoPanTime/self.m_autoPanPeriod)*Mathf.PI*2f:0f;float pan=Mathf.Sin(phase+self.m_startPhase);self.m_targetNormalized=pan;self.m_currentNormalized=pan;}
   else if(Mathf.Abs(self.m_currentNormalized-self.m_targetNormalized)>=.0005f){
    if(self.m_smoothSpeed>0f){float t=Clamp(1f-Mathf.Exp(Time.unscaledDeltaTime*(-self.m_smoothSpeed)),0f,1f);self.m_currentNormalized=self.m_currentNormalized+(self.m_targetNormalized-self.m_currentNormalized)*t;}
    else self.m_currentNormalized=self.m_targetNormalized;
   }
   self.ApplyOffsets();
  }
  [Restores(T,"ApplyOffsets")]
  public static void Apply(UIC_ParallaxScroll self){
   if(self.m_layers==null)return;float pan=self.m_currentNormalized*self.m_panDistance;float zoom=self.m_handicam?self.m_handicamZoom:1f;if(zoom<1f)zoom=1f;Vector2 noise=Vector2.zero;
   if(self.m_handicam){float time=Time.unscaledTime;noise.x=(Mathf.PerlinNoise(time*self.m_handicamFrequency.x+self.m_handicamSeed.x,0f)*2f-1f)*self.m_handicamAmplitude.x;noise.y=(Mathf.PerlinNoise(0f,time*self.m_handicamFrequency.y+self.m_handicamSeed.y)*2f-1f)*self.m_handicamAmplitude.y;}
   for(int i=0;i<self.m_layers.Length;i++){var layer=self.m_layers[i];var rect=layer.Rect;if(!rect)continue;var scale=new Vector3(zoom,zoom,1f);if(rect.localScale!=scale)rect.localScale=scale;
    float layerPan=layer.Multiplier*pan;var bounds=rect.rect;var pivot=rect.pivot;float extraX=(zoom-1f)*bounds.width,extraY=(zoom-1f)*bounds.height;
    float x=Clamp(noise.x,(1f-pivot.x)*(-extraX),pivot.x*extraX);float y=Clamp(noise.y,(1f-pivot.y)*(-extraY),pivot.y*extraY);
    _=rect.anchoredPosition;rect.anchoredPosition=new Vector2((layer.BaseOffset.x+layerPan)+x,layer.BaseOffset.y+y);
   }
  }
 }
}
