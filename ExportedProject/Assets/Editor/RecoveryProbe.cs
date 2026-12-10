using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

// Explicit request-driven smoke test. Never saves or overwrites an open scene.
[InitializeOnLoad]
public static class RecoveryProbe
{
    static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Recovery"));
    static string Request => Path.Combine(Root, "probe-request.txt");
    static double nextPoll, started;
    static string run;
    static readonly StringBuilder events = new StringBuilder();
    static bool runtimeException;
    static RecoveryProbe() {
        run=SessionState.GetString("GGT.Probe.Run",""); if(run=="")run=null;
        started=SessionState.GetFloat("GGT.Probe.Start",0);
        EditorApplication.update += Poll; Application.logMessageReceived += Log;
        EditorApplication.delayCall += CheckTypes;
    }
    public static void BatchCompile() { CheckTypes(); FoundationChecks.Run(); }
    public static void BatchRun() { AssetDatabase.ImportAsset("Assets/Content/Prefabs/Managers/GameManager.prefab",ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport); SessionState.SetBool("GGT.Probe.Batch",true); File.WriteAllText(Request,"recovered"); }
    static void CheckTypes() {
        var sb=new StringBuilder();
        var assembly=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetName().Name=="DWC.Core");
        if(assembly==null)return;
        foreach(var name in new[]{"Core.Colours.WallpaperSO","Core.Mascot.MascotElementSO","Core.Managers.Common.GameManager","Core.States.GameState_Splash","Core.States.GameState_SignIn","Core.States.GameState_Run_In","Core.States.GameState_Pause","Core.UI.UIMenuController","Core.UI.UIVisualBase","Core.UI.UIBehaviour","Core.UI.Menus.Splash.UISplashScreen","Core.UI.Menus.SignIn.UIMenu_SignIn","Core.UI.Menus.Loading.UIMenu_Loading","Core.UI.Menus.Pause.UIMenu_Pause"}) {
            try { var t=assembly.GetType(name,true); sb.AppendLine(name+" OK methods="+t.GetMethods().Length); }
            catch(Exception e){sb.AppendLine(name+" FAIL "+e);}
        }
        Directory.CreateDirectory(Root);File.WriteAllText(Path.Combine(Root,"type-load-check.txt"),sb.ToString());
    }
    static void Log(string message,string stack,LogType type) {
        if(run!=null && type==LogType.Exception)runtimeException=true;
        if (run != null && events.Length < 120000) events.AppendLine(type + ": " + message + "\n" + stack);
    }
    static void Poll() {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + .5;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (run != null) {
            if (!EditorApplication.isPlaying) {
                if(EditorApplication.timeSinceStartup-started>120) { File.WriteAllText(Path.Combine(Root,"probe-blocked.txt"),"Play mode did not start within 120 seconds.");run=null;SessionState.EraseString("GGT.Probe.Run");if(Application.isBatchMode)EditorApplication.Exit(2); }
                return;
            }
            if(run=="recovered"&&EditorApplication.timeSinceStartup-started>50)GGT.Recovery.UI.UIFrameworkCheck.Begin();
            if(EditorApplication.timeSinceStartup-started<90)return;
            Snapshot(); SessionState.EraseString("GGT.Probe.Run"); EditorApplication.isPlaying = false; run = null;
            if(SessionState.GetBool("GGT.Probe.Batch",false)) EditorApplication.delayCall += () => EditorApplication.Exit(0);
            return;
        }
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var label = File.ReadAllText(Request).Trim(); File.Delete(Request);
        if (SceneManager.GetActiveScene().isDirty) { File.WriteAllText(Path.Combine(Root,"probe-blocked.txt"),"Active scene has unsaved changes."); return; }
        if(label == "foundation") { FoundationChecks.Run(); return; }
        if(label == "import-manager") {
            try {
                const string asset = "Assets/Content/Prefabs/Managers/GameManager.prefab";
                AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                var obj=AssetDatabase.LoadAssetAtPath<GameObject>(asset);
                File.WriteAllText(Path.Combine(Root,"manager-import.txt"),"Loaded="+(obj!=null)+" type="+AssetDatabase.GetMainAssetTypeAtPath(asset));
            }catch(Exception e) { File.WriteAllText(Path.Combine(Root,"manager-import.txt"),e.ToString()); }
            return;
        }
        run = label == "baseline" ? "baseline" : "recovered"; events.Clear(); runtimeException=false;
        try {
            EditorSceneManager.OpenScene("Assets/Scenes/Loader.unity", OpenSceneMode.Single);
            started = EditorApplication.timeSinceStartup;
            SessionState.SetString("GGT.Probe.Run",run); SessionState.SetFloat("GGT.Probe.Start",(float)started);
            EditorApplication.isPlaying = true;
        } catch (Exception e) { events.AppendLine(e.ToString()); Snapshot(); run = null; }
    }
    [Serializable] class BootResult {
        public string timestampUtc, activeState, scope="Startup and original-town reconstruction; simulation tracked separately", outcome="BLOCKED_NOT_PLAYABLE";
        public bool startupChecksPassed, loaderDestroyed, noMissingScripts, singletonBound, stateParentBound, preloadComplete, runtimeException;
        public int behaviours, missingScripts, managers, optionsRegistered;
        public bool optionsInitialized, optionsLoaded, gameSceneLoaded;
        public string platformMode;
        public bool townVisualsLoaded, townPlayable;public int townCells,townTerrain,townActors,townMissingVisuals;
    }
    static void VerifyBoot(StringBuilder sb) {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        var result=new BootResult {timestampUtc=DateTime.UtcNow.ToString("O"),runtimeException=runtimeException};
        try {
            var manager=Resources.FindObjectsOfTypeAll<MonoBehaviour>().First(c=>c!=null&&c.gameObject.scene.IsValid()&&c.GetType().FullName=="Core.Managers.Common.GameManager");
            var type=manager.GetType();
            var stateMachine=type.GetProperty("StateMachine",flags).GetValue(manager);
            var state=stateMachine.GetType().GetProperty("CurrentState",flags).GetValue(stateMachine);
            result.activeState=state?.GetType().FullName;
            var options=Type.GetType("Core.Options.GameOptions, DWC.Core",true);
            result.optionsInitialized=(bool)options.GetProperty("Initialised",flags).GetValue(null);
            result.optionsLoaded=(bool)options.GetProperty("Loaded",flags).GetValue(null);
            result.optionsRegistered=GGT.Recovery.BootOptions.RegisteredCount;
            result.platformMode=GGT.Recovery.BootPlatform.Mode;
            result.gameSceneLoaded=SceneManager.GetSceneByName("Game").isLoaded;
            result.stateParentBound=ReferenceEquals(state?.GetType().GetProperty("Parent",flags)?.GetValue(state),stateMachine);
            result.singletonBound=ReferenceEquals(type.BaseType.GetProperty("Instance",flags).GetValue(null),manager);
            result.managers=((IList)type.GetField("m_managers",flags).GetValue(manager)).Count;
            result.preloadComplete=(bool)type.GetProperty("IsPreloadComplete",flags).GetValue(manager);
            foreach(var c in manager.GetComponentsInChildren<Component>(true)) {if(c==null)result.missingScripts++;else if(c is MonoBehaviour)result.behaviours++;}
            result.noMissingScripts=result.missingScripts==0;
            result.loaderDestroyed=!Resources.FindObjectsOfTypeAll<GGT.Recovery.RecoveredAddressableLoader>().Any(c=>c.gameObject.scene.IsValid());
            result.startupChecksPassed=result.noMissingScripts&&result.singletonBound&&result.stateParentBound&&result.loaderDestroyed&&result.managers>0&&result.activeState!="Core.States.GameState_Init"&&result.optionsInitialized&&result.optionsLoaded&&result.optionsRegistered>0&&result.gameSceneLoaded&&result.platformMode=="GenericPC (offline Editor)"&&result.preloadComplete&&!runtimeException;
            var town=GGT.Recovery.RecoveryTown.Instance;
            if(town!=null){result.townVisualsLoaded=town.Loaded;result.townCells=town.SourceCells;result.townTerrain=town.TerrainInstances;result.townActors=town.ActorInstances;result.townMissingVisuals=town.Missing.Count;}
            result.townPlayable=false; // No success until actual player and simulation runtime are verified.
            if(result.townVisualsLoaded&&!runtimeException)result.outcome="TOWN_VISUALS_ONLY";
        } catch(Exception e) {sb.AppendLine("BOOT VERIFICATION ERROR "+e);}
        File.WriteAllText(Path.Combine(Root,"boot-verification.json"),JsonUtility.ToJson(result,true));
        sb.AppendLine("STARTUP_CHECKS="+result.startupChecksPassed+" OUTCOME="+result.outcome);
    }
    static void Snapshot() {
        var sb = new StringBuilder(); sb.AppendLine("isPlaying=" + EditorApplication.isPlaying);
        sb.AppendLine("frame="+Time.frameCount+" scene="+SceneManager.GetActiveScene().path);
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>().Where(g=>g.scene.IsValid() && g.transform.parent==null)) {
            sb.AppendLine("ROOT "+go.name+" scene="+go.scene.name);
            foreach(var c in go.GetComponentsInChildren<Component>(true))
                sb.AppendLine(c == null ? " MISSING SCRIPT" : " "+c.gameObject.name+" : "+c.GetType().FullName);
        }
        if(run=="recovered") { VerifyBoot(sb); RecoveryCapture.Town(); }
        if(run=="recovered") File.WriteAllText(Path.Combine(Root,"ui-framework-check.txt"),(GGT.Recovery.UI.UIFrameworkCheck.Finished?"":"UNFINISHED\n")+GGT.Recovery.UI.UIFrameworkCheck.Report);
        sb.AppendLine("LOGS:"); sb.Append(events);
        Directory.CreateDirectory(Root); File.WriteAllText(Path.Combine(Root,"probe-"+run+".txt"),sb.ToString());
    }
}
