using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Interactive preview of the verified isolated build. Uses the existing new-town menu path.
// No timed shutdown, UI test execution or synthetic input in this launch mode.
[InitializeOnLoad]
public static class CodexTownPreview {
 const string Key="Codex.TownPreview.Active";
 static bool FullEdition => Environment.GetCommandLineArgs().Any(x => string.Equals(x,"-startupsku=GGT",StringComparison.OrdinalIgnoreCase));
 static double nextPoll;
 static bool requestedTown,captured;
 static string Output => Path.GetFullPath(Path.Combine(Application.dataPath,"../../Recovery/interactive-preview.txt"));
 static CodexTownPreview(){EditorApplication.update+=Poll;if(Array.IndexOf(Environment.GetCommandLineArgs(),"CodexTownPreview.Open")>=0&&!SessionState.GetBool(Key,false))EditorApplication.delayCall+=Open;}
 [InitializeOnEnterPlayMode]
 static void UsePreviewProfile()
 {
  if (!SessionState.GetBool(Key, false) || EditorSceneManager.GetActiveScene().path != "Assets/Scenes/Loader.unity") return;
  var root = Path.GetFullPath(Path.Combine(Application.dataPath, FullEdition ? "../../Recovery/editor-profile/preview-full/" + System.Diagnostics.Process.GetCurrentProcess().Id : "../../Recovery/editor-profile/preview"));
  Directory.CreateDirectory(root);
  var storage = Type.GetType("Core.Platform.PC.SaveDataPC, DWC.Core", true);
  storage.GetField("s_persistentDataPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, root);
 }
 public static void Open(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  SessionState.EraseString("GGT.Probe.Run");SessionState.SetBool("GGT.Probe.Batch",false);
  SessionState.SetBool(Key,true);
  EditorSceneManager.OpenScene("Assets/Scenes/Loader.unity",OpenSceneMode.Single);
  Focus();EditorApplication.isPlaying=true;
 }
 static void Focus(){var t=typeof(Editor).Assembly.GetType("UnityEditor.GameView");if(t!=null){var w=EditorWindow.GetWindow(t);w.Show();w.Focus();}}
 static void Poll(){
  if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<nextPoll)return;
  nextPoll=EditorApplication.timeSinceStartup+1;
  try{
   var manager=Resources.FindObjectsOfTypeAll<MonoBehaviour>().FirstOrDefault(x=>x&&x.gameObject.scene.IsValid()&&x.GetType().FullName=="Core.Managers.Common.GameManager");
   var machine=manager==null?null:manager.GetType().GetProperty("StateMachine").GetValue(manager);
   var current=machine==null?null:machine.GetType().GetProperty("CurrentState").GetValue(machine);
   string state=current?.GetType().FullName??"initializing";
   bool inFullEntry = state == "Core.States.GameState_FrontEnd" || state == "Core.States.GameState_Run_In"
       || state == "Core.States.GameState_Run" || state == "Core.States.GameState_Cinematic";
   bool fullReady = FullEdition && inFullEntry && GGT.Recovery.Menus.FullTownPreviewEntry.Advance();
   if(!FullEdition && state=="Core.States.GameState_FrontEnd"&&!requestedTown){
    var front=Resources.FindObjectsOfTypeAll<MonoBehaviour>().FirstOrDefault(x=>x&&x.gameObject.activeInHierarchy&&x.GetType().FullName=="Core.UI.Menus.FrontEnd.UIMenu_FrontEnd");
    if(front!=null){requestedTown=true;var host=new GameObject("[Codex preview] Menu startup");UnityEngine.Object.DontDestroyOnLoad(host);host.AddComponent<GGT.Recovery.Menus.FrontEndAutoEnter>();}
   }
   string position = fullReady ? "playerGrid=" + GGT.Recovery.Menus.RestoredCustomisationMenu.GetPosition(1).ToString("F3",System.Globalization.CultureInfo.InvariantCulture) + "\n" : "";
   File.WriteAllText(Output,"utc="+DateTime.UtcNow.ToString("O")+"\nisPlaying=true\nstate="+state+"\n"+(FullEdition ? "edition=GGT\nfullTownReady="+fullReady+"\n" : "")+position+"frame="+Time.frameCount+"\n");
   if(state=="Core.States.GameState_Run"&&(!FullEdition||fullReady)&&!captured){captured=true;Focus();Debug.Log("[Codex preview] Town running; normal keyboard input; no timed shutdown.");}
  }catch(Exception e){File.WriteAllText(Output,e.ToString());SessionState.SetBool(Key,false);Debug.LogException(e);}
 }
}
