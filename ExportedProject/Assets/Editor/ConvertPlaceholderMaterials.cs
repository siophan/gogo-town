using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// AssetRipper exports the game's custom shaders as placeholders that render solid white.
// Swap those materials to URP Lit and carry over the main texture / colour / normal map
// from whatever property names the original shader used. Backup: AuxiliaryFiles/mat_backup.
[InitializeOnLoad]
public static class ConvertPlaceholderMaterials
{
    static string Marker => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "convert_materials.txt"));

    static readonly string[] TexNames = { "_AlbedoMap", "_MainTex", "_BASE_COLOR_MAP", "_BaseMap", "_Tex", "_Layer1Tex", "_PlantTex" };
    static readonly string[] ColorNames = { "_AlbedoColor", "_BASE_COLOR", "_TintColor", "_BaseColor", "_Color" };
    static readonly string[] NormalNames = { "_NormalMap", "_BUMP_MAP", "_BumpMap" };
    static readonly string[] SkipShaderParts = { "Universal Render Pipeline", "GGT/", "TextMeshPro", "UI/", "Sprites/", "Skybox", "Hidden/", "FX", "Particle", "Fog", "Weather", "Water", "Screen", "BuildVis", "Outline", "Eyes", "Mouth" };

    static ConvertPlaceholderMaterials()
    {
        if (File.Exists(Marker)) EditorApplication.delayCall += () => { File.Delete(Marker); Run(); };
    }

    [MenuItem("Tools/Convert Placeholder Materials To URP Lit")]
    public static void Run()
    {
        var lit = Shader.Find("GGT/VertexColorLit");
        if (lit == null) { Debug.LogError("[ConvertMats] GGT/VertexColorLit not found"); return; }
        int converted = 0, skipped = 0, withTex = 0;
        var guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var g in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                var shaderName = mat.shader != null ? mat.shader.name : "";
                if ((SkipShaderParts.Any(s => shaderName.Contains(s)) && shaderName != "Hidden/InternalErrorShader") || mat.name.Contains("Treasure_FX")) { skipped++; continue; }

                var so = new SerializedObject(mat);
                var texEnvs = so.FindProperty("m_SavedProperties.m_TexEnvs");
                var colors = so.FindProperty("m_SavedProperties.m_Colors");
                Texture mainTex = FindTex(texEnvs, TexNames, out var scale, out var offset);
                Texture normal = FindTex(texEnvs, NormalNames, out _, out _);
                Color? col = FindColor(colors, ColorNames);

                var tri = new[] { FindColor(colors, new[] { "_TriColor1" }), FindColor(colors, new[] { "_TriColor2" }), FindColor(colors, new[] { "_TriColor3" }) };
                bool useVC = tri[0].HasValue || mat.name.Contains("VertexColor") || shaderName.Contains("VertexColor");
                mat.shader = lit;
                mat.SetFloat("_UseVertexColor", useVC ? 1f : 0f);
                if (tri[0].HasValue) { mat.SetColor("_TriColor1", tri[0].Value); mat.SetColor("_TriColor2", tri[1] ?? Color.green); mat.SetColor("_TriColor3", tri[2] ?? Color.blue); }
                if (mainTex != null) { mat.SetTexture("_BaseMap", mainTex); mat.SetTextureScale("_BaseMap", scale); mat.SetTextureOffset("_BaseMap", offset); withTex++; }
                var c = col ?? Color.white;
                c.a = 1f;
                mat.SetColor("_BaseColor", c);
                if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
                mat.SetFloat("_Smoothness", 0.25f);
                mat.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(mat);
                converted++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.SaveAssets();
        Debug.Log($"[ConvertMats] converted={converted} withTexture={withTex} skipped={skipped}");
        File.WriteAllText(Marker + ".done", $"converted={converted} withTexture={withTex} skipped={skipped}");
        PreviewDump.Run();
    }

    static Texture FindTex(SerializedProperty texEnvs, string[] names, out Vector2 scale, out Vector2 offset)
    {
        scale = Vector2.one; offset = Vector2.zero;
        foreach (var n in names)
            for (int i = 0; i < texEnvs.arraySize; i++)
            {
                var e = texEnvs.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("first").stringValue != n) continue;
                var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (t == null) continue;
                scale = e.FindPropertyRelative("second.m_Scale").vector2Value;
                offset = e.FindPropertyRelative("second.m_Offset").vector2Value;
                return t;
            }
        return null;
    }

    static Color? FindColor(SerializedProperty colors, string[] names)
    {
        foreach (var n in names)
            for (int i = 0; i < colors.arraySize; i++)
            {
                var e = colors.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("first").stringValue == n) return e.FindPropertyRelative("second").colorValue;
            }
        return null;
    }
}
