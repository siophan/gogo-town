using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The export has no URP global settings asset, so URP scans every asset type to find one
// and dies on a stub type that fails to load. Create and register one up front.
[InitializeOnLoad]
public static class FixURPGlobalSettings
{
    const string AssetPath = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";

    static FixURPGlobalSettings() => EditorApplication.delayCall += Ensure;

    [MenuItem("Tools/Fix URP Global Settings")]
    public static void Ensure()
    {
        if (GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>() != null) return;
        var type = typeof(UniversalRenderPipeline).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
        var asset = AssetDatabase.LoadAssetAtPath(AssetPath, type) as RenderPipelineGlobalSettings;
        if (asset == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
            asset = (RenderPipelineGlobalSettings)ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
        }
        EditorGraphicsSettings.SetRenderPipelineGlobalSettingsAsset<UniversalRenderPipeline>(asset);
        AssetDatabase.SaveAssets();
        Debug.Log("[FixURP] registered " + AssetPath);
    }
}
