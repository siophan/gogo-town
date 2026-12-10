using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery {
    public static class BootFlow {
        public static object Manager(string type)=>Resources.FindObjectsOfTypeAll(R.Type(type)).Cast<Component>().First(x=>x.gameObject.scene.IsValid());
        public static void TownProfile(object owner,object previous) {
            var save=Manager("Core.Saving.LoadSaveManager");BootManagers.BindSingleton(save);BootServices.Collections(save);
            var profileRoot=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(BootOptions.ProfilePath),"towns");
            if(System.IO.Directory.Exists(profileRoot)&&System.IO.Directory.EnumerateFileSystemEntries(profileRoot).Any())throw new NotSupportedException("Existing Editor town profile decoding is not restored; refusing to replace it.");
            ((IList)R.Get(save,"m_townProfiles")).Clear();R.Set(save,"<ActiveTownProfile>k__BackingField",null);
            var metadata=R.Type("Core.Saving.SaveMetaData");R.Set(save,"m_saveSlots",Array.CreateInstance(metadata,64));R.Set(save,"m_autoSaveSlots",Array.CreateInstance(metadata,12));R.Set(save,"m_metaLoadTally",0);
            // Original no-profile path completes with no active town and empty metadata slots.
            Debug.Log("[Recovery] Fresh isolated Editor profile: no saved towns; entering FrontEnd.");BootCompletion.Transition(owner,"GameState_FrontEnd");
        }
        public static void Splash(object owner,object previous)=>((MonoBehaviour)owner).StartCoroutine(SplashSequence(owner));
        static RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;rect.SetParent(parent,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
        static IEnumerator Fade(CanvasGroup group,float from,float to,float duration) {for(float t=0;t<duration;t+=Time.unscaledDeltaTime){group.alpha=Mathf.Lerp(from,to,t/duration);yield return null;}group.alpha=to;}
        static bool Ready()=>R.Flag(Manager("Core.Managers.Common.GameManager"),"<IsPreloadComplete>k__BackingField");
        static IEnumerator SplashSequence(object owner) {
            var reference=(AssetReference)R.Get(owner,"m_splashScreenData");var data=ExportedAssets.Load(reference.AssetGUID,R.Type("Core.UI.Menus.Splash.SplashScreenData"));
            var ui=Manager("Core.UI.UIManager");var root=(Canvas)R.Get(ui,"m_rootCanvas");
            var canvas=Rect("Splash",root.transform);var c=canvas.gameObject.AddComponent<Canvas>();c.overrideSorting=true;c.sortingOrder=30000;
            var bg=Rect("BG",canvas).gameObject.AddComponent<Image>();bg.sprite=(Sprite)R.Get(data,"SplashscreenBackgroundSprite");bg.material=(Material)R.Get(data,"SplashscreenBackgroundMaterial");
            var content=Rect("Content",canvas);var group=content.gameObject.AddComponent<CanvasGroup>();group.alpha=0;
            var skip=R.Get(owner,"m_skipInputReference") as UnityEngine.InputSystem.InputAction;skip?.Enable();
            foreach(var field in new[]{"SplashMembers","TextMembers"})foreach(var member in (IEnumerable)R.Get(data,field)) {
                GameObject visual;
                if(field=="SplashMembers") {
                    var prefab=R.Get(member,"m_splashObject") as GameObject;
                    if(prefab!=null)visual=UnityEngine.Object.Instantiate(prefab,content,false);
                    else {var rect=Rect("SplashImage",content);var image=rect.gameObject.AddComponent<Image>();image.sprite=(Sprite)R.Get(member,"SplashImage");image.preserveAspect=true;visual=rect.gameObject;}
                } else {
                    while(!Ready())yield return null;
                    var prefab=(Component)R.Get(data,"SplashLabelPrefab");visual=UnityEngine.Object.Instantiate(prefab.gameObject,content,false);
                    var text=visual.GetComponentsInChildren<Component>(true).FirstOrDefault(x=>x!=null&&x.GetType().GetProperty("text")!=null);
                    var library=R.Get(Manager("Core.Localization.LocalizationManager"),"m_library");var entries=(IDictionary)R.Get(library,"m_text");var uid=R.Get(R.Get(member,"m_text"),"m_uid");
                    if(text==null||!entries.Contains(uid))throw new InvalidOperationException("Splash text missing");
                    text.GetType().GetProperty("text").SetValue(text,R.Get(entries[uid],"Value"));
                }
                yield return Fade(group,0,1,Convert.ToSingle(R.Get(member,"m_fadeInTime")));
                float hold=Convert.ToSingle(R.Get(member,"m_holdTime"));for(float t=0;t<hold;t+=Time.unscaledDeltaTime){if(R.Flag(member,"m_canSkip")&&skip!=null&&skip.WasPerformedThisFrame())break;yield return null;}
                if(R.Flag(member,"m_waitForLoad"))while(!Ready())yield return null;
                yield return Fade(group,1,0,Convert.ToSingle(R.Get(member,"m_fadeOutTime")));UnityEngine.Object.Destroy(visual);
                yield return new WaitForSecondsRealtime(Convert.ToSingle(R.Get(data,"PauseBetweenScreens")));
            }
            R.Set(owner,"m_splashComplete",true);while(!Ready())yield return null;R.Set(owner,"m_preloadComplete",true);skip?.Disable();UnityEngine.Object.Destroy(canvas.gameObject);
            Debug.Log("[Recovery] Original splash sequence finished; entering TownProfileInit.");BootCompletion.Transition(owner,"GameState_TownProfileInit");
        }
    }
}
