using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class RecoveryCapture {
    public static void Town() {
        var town=GGT.Recovery.RecoveryTown.Instance;
        if(town==null||town.View==null||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;
        var root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Recovery"));
        var rt=new RenderTexture(1440,900,24,RenderTextureFormat.ARGB32);rt.Create();var old=RenderTexture.active;
        var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
        RenderPipeline.SubmitRenderRequest(town.View,request);RenderTexture.active=rt;
        var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();
        File.WriteAllBytes(Path.Combine(root,"town-runtime.png"),texture.EncodeToPNG());
        var materials=town.GetComponentsInChildren<Renderer>(true).SelectMany(x=>x.sharedMaterials).Where(x=>x!=null).Distinct().ToArray();
        File.WriteAllLines(Path.Combine(root,"town-material-audit.txt"),materials.Select(m=>m.name+" shader="+(m.shader?.name??"NULL")+" supported="+(m.shader!=null&&m.shader.isSupported)));
        RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(texture);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
    }
}
