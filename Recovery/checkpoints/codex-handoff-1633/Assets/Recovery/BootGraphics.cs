using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace GGT.Recovery {
    // Editor port of the native graphics-option preload; the project pipeline asset is never edited.
    public static class BootGraphics {
        static object owner;
        static RenderPipelineAsset original,originalQuality,working;
        static int Option(string name,int fallback)=>(int)BootOptions.GetOption(BootOptions.Options(),Enum.Parse(R.Type("Core.Options.EOptionsKeys"),name),fallback);
        static void Property(string name,object value){if(working!=null)working.GetType().GetProperty(name,R.All).SetValue(working,value);}
        public static IEnumerator Preload(object manager) {
            owner=manager;BootManagers.BindSingleton(owner);BootServices.Collections(owner);
            original=GraphicsSettings.defaultRenderPipeline;originalQuality=QualitySettings.renderPipeline;
            if(original!=null){working=UnityEngine.Object.Instantiate(original);working.name=original.name+" (Recovery runtime)";GraphicsSettings.defaultRenderPipeline=working;QualitySettings.renderPipeline=working;}
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged-=Cleanup;
            UnityEditor.EditorApplication.playModeStateChanged+=Cleanup;
#endif
            foreach(var key in new[]{"resolution","screen_mode","vsync_mode","lodquality","shadowquality","lightingquality","antialiasing","SSBNquality"}) {
                BootOptions.Listen(Enum.Parse(R.Type("Core.Options.EOptionsKeys"),key),Apply);
                Apply(Enum.Parse(R.Type("Core.Options.EOptionsKeys"),key));
            }
            Debug.Log("[Recovery] Graphics preload applied native quality mappings; Editor keeps its Game View resolution.");yield return null;
        }
#if UNITY_EDITOR
        static void Cleanup(UnityEditor.PlayModeStateChange state) {
            if(state!=UnityEditor.PlayModeStateChange.ExitingPlayMode)return;
            GraphicsSettings.defaultRenderPipeline=original;QualitySettings.renderPipeline=originalQuality;
            if(working!=null)UnityEngine.Object.Destroy(working);
            UnityEditor.EditorApplication.playModeStateChanged-=Cleanup;
        }
#endif
        static void Keyword(string name,bool value){if(value)Shader.EnableKeyword(name);else Shader.DisableKeyword(name);}
        static void Apply(object key) {
            switch(key.ToString()) {
                case "lodquality":int lod=Option("lodquality",2);QualitySettings.lodBias=lod==0?.2f:lod==1?.5f:1;break;
                case "shadowquality":int shadow=Option("shadowquality",4);Property("shadowDistance",shadow==0?0f:25f);if(shadow!=0){Property("shadowCascadeCount",1);Property("mainLightShadowmapResolution",shadow<=2?1024:shadow==3?2048:4096);}break;
                case "lightingquality":int light=Option("lightingquality",3);var names=new[]{"LOW","MEDIUM","HIGH","ULTRA"};for(int i=0;i<4;i++)Keyword("LIGHTQUALITY_"+names[i],i==light);break;
                case "antialiasing":int aa=Option("antialiasing",3);Keyword("AAQUALITY_MEDIUM",aa==2);Keyword("AAQUALITY_HIGH",aa==3);break;
                case "vsync_mode":int mode=Option("vsync_mode",2);QualitySettings.maxQueuedFrames=2;QualitySettings.vSyncCount=mode==2?1:0;Application.targetFrameRate=mode==1?Math.Max(30,(int)Math.Round(Screen.currentResolution.refreshRateRatio.value)):-1;break;
                case "SSBNquality":int quality=Option("SSBNquality",3);var ssbn=R.Ensure(owner,"m_ssbnOptions");R.Set(ssbn,"bEnabled",quality>0);R.Set(ssbn,"bDownsampled",quality<3);R.Set(ssbn,"sampleType",Enum.Parse(R.Field(ssbn.GetType(),"sampleType").FieldType,quality<2?"Low":"High"));R.Set(ssbn,"radiiScaler",quality==4?1f:.5f);break;
                // Screen.SetResolution changes a standalone window, not an Editor Game View.
                case "resolution":case "screen_mode":break;
            }
        }
    }
}
