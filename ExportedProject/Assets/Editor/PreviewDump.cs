using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Renders prefabs listed in ../preview_request.txt to PNGs in ../previews.
// Runs once automatically after compile when the request file exists; also available from the menu.
[InitializeOnLoad]
public static class PreviewDump
{
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
    static string RequestFile => Path.Combine(Root, "preview_request.txt");
    static string OutDir => Path.Combine(Root, "previews");

    static PreviewDump()
    {
        var convertMarker = Path.Combine(Root, "convert_materials.txt");
        if (File.Exists(RequestFile) && !File.Exists(convertMarker)) EditorApplication.delayCall += Run;
    }

    [MenuItem("Tools/Dump Prefab Previews")]
    public static void Run()
    {
        if (!File.Exists(RequestFile)) { Debug.LogWarning("[PreviewDump] no request file"); return; }
        FixURPGlobalSettings.Ensure();
        var paths = File.ReadAllLines(RequestFile).Where(l => l.Trim().Length > 0).ToArray();
        File.Delete(RequestFile);
        Directory.CreateDirectory(OutDir);
        var log = new System.Text.StringBuilder();
        bool asyncWas = ShaderUtil.allowAsyncCompilation;
        ShaderUtil.allowAsyncCompilation = false;
        try
        {
            foreach (var p in paths)
            {
                try { log.AppendLine(Render(p.Trim())); }
                catch (System.Exception e) { log.AppendLine($"FAIL {p}: {e.Message}"); }
            }
        }
        finally { ShaderUtil.allowAsyncCompilation = asyncWas; }
        File.WriteAllText(Path.Combine(OutDir, "_done.txt"), log.ToString());
        Debug.Log("[PreviewDump] done\n" + log);
    }

    static string Render(string assetPath)
    {
        if (assetPath.StartsWith("CUBE:"))
        {
            var sh = Shader.Find(assetPath.Substring(5));
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var m = new Material(sh); m.SetColor("_BaseColor", new Color(0.9f, 0.4f, 0.2f));
            AssetDatabase.CreateAsset(m, "Assets/__preview_tmp.mat");
            cube.GetComponent<Renderer>().sharedMaterial = m;
            cube.hideFlags = HideFlags.HideAndDontSave;
            var info = $"shader={sh?.name} supported={sh?.isSupported} passes={sh?.passCount} matPasses={m.passCount} " +
                       string.Join(",", Enumerable.Range(0, m.passCount).Select(i => m.GetPassName(i) + ":" + m.GetShaderPassEnabled(m.GetPassName(i))));
            string r;
            var tmpPath = "Assets/__preview_tmp.prefab";
            PrefabUtility.SaveAsPrefabAsset(cube, tmpPath);
            Object.DestroyImmediate(cube);
            try { r = Render(tmpPath); } finally { AssetDatabase.DeleteAsset(tmpPath); AssetDatabase.DeleteAsset("Assets/__preview_tmp.mat"); }
            var safe = assetPath.Replace("/", "_").Replace(":", "_");
            if (File.Exists(Path.Combine(OutDir, "__preview_tmp.png"))) File.Move(Path.Combine(OutDir, "__preview_tmp.png"), Path.Combine(OutDir, safe + ".png"));
            return r + " " + info;
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null) return $"MISSING {assetPath}";
        var pru = new PreviewRenderUtility();
        try
        {
            var go = pru.InstantiatePrefabInScene(prefab);
            var rends = go.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            if (rends.Length == 0) return $"NORENDERERS {assetPath}";
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            float radius = Mathf.Max(b.extents.magnitude, 0.01f);

            var cam = pru.camera;
            cam.fieldOfView = 30f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.82f, 0.86f, 0.9f, 1f);
            var dir = Quaternion.Euler(28f, -135f, 0f) * Vector3.forward;
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            cam.transform.position = b.center - dir * dist;
            cam.transform.rotation = Quaternion.LookRotation(dir);
            cam.nearClipPlane = Mathf.Max(0.01f, dist - radius * 2f);
            cam.farClipPlane = dist + radius * 2f;

            pru.lights[0].intensity = 1.2f;
            pru.lights[0].transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            pru.lights[1].intensity = 0.6f;
            pru.ambientColor = new Color(0.45f, 0.45f, 0.5f);

            pru.BeginStaticPreview(new Rect(0, 0, 512, 512));
            pru.Render(true);
            var tex = pru.EndStaticPreview();
            var name = Path.GetFileNameWithoutExtension(assetPath) + ".png";
            File.WriteAllBytes(Path.Combine(OutDir, name), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return $"OK {assetPath} renderers={rends.Length}";
        }
        finally { pru.Cleanup(); }
    }
}
