using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace GGT.Recovery {
    public static class BootPlatform {
        public static string Mode {get;private set;}="NotInitialized";
        public static T Singleton<T>() {
            var type=R.Type("Core.Managers.Singleton`1").MakeGenericType(typeof(T));
            var value=R.Get(type,"sInstance");if(value==null){value=Activator.CreateInstance(typeof(T),true);R.Set(type,"sInstance",value);}return (T)value;
        }
        public static object GetPlatform(object owner)=>Activator.CreateInstance(R.Type(Application.isEditor?"Core.Platform.PC.GenericPCPlatform":"Core.Platform.Steam.SteamPlatform"));
        public static void Init(object owner) {
            var platform=GetPlatform(owner);R.Set(owner,"m_platform",platform);R.Call(platform,"Init");
            var invite=R.Type("Core.Platform.IInvitePlatform");if(invite.IsInstanceOfType(platform))invite.GetMethod("BeginInviteListener").Invoke(platform,null);
            Mode=Application.isEditor?"GenericPC (offline Editor)":"Steam";
            Debug.Log("[Recovery] Platform initialized: "+Mode+"; using original GenericPCPlatform implementation in Editor.");
        }
        public static object PrimaryUser(object platform) {
            var id=Enum.ToObject(R.Type("Core.Input.Wrapper.ELocalPlayerId"),0);
            var user=Activator.CreateInstance(R.Type("Core.Platform.PC.GenericPCPlatform+UserInfo"),new[]{id});R.Set(user,"LocalId",id);return user;
        }
        public static string UserName(object user)=>R.Get(user,"LocalId").ToString();
        public static void EnterInit(object owner,object previous) {
            var type=R.Type("Core.Platform.PlatformController");var singleton=R.Type("Core.Managers.Singleton`1").MakeGenericType(type);
            var controller=singleton.GetProperty("Instance",R.All).GetValue(null);Init(controller);
            ((MonoBehaviour)owner).StartCoroutine(LoadScene(owner));
        }
        public static IEnumerator LoadScene(object owner) {
            string name=(string)R.Get(owner,"m_sceneName");
            yield return SceneManager.LoadSceneAsync(name,LoadSceneMode.Additive);
            var scene=SceneManager.GetSceneByName(name);if(!scene.IsValid()||!scene.isLoaded)throw new InvalidOperationException("Scene did not load: "+name);
            SceneManager.SetActiveScene(scene);
            var machine=R.Get(owner,"<Parent>k__BackingField");var states=(IDictionary)R.Get(machine,"m_states");
            BootManagers.SwitchState(machine,owner,states[R.Type("Core.States.GameState_Splash")]);
            Debug.Log("[Recovery] Game scene loaded additively; entered Splash.");
        }
    }
}
