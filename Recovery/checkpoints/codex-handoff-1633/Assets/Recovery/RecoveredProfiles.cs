using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
namespace GGT.Recovery {
    // The native fresh-profile / pending-profile path, using a separate Editor storage namespace.
    // Pending profiles deliberately are not persisted before the first successful game save.
    public static class RecoveredProfiles {
        public static string ProfileRoot=>Path.Combine(Path.GetDirectoryName(BootOptions.ProfilePath),"towns");
        public static object SelectedWorld {get;private set;}
        public static bool PendingCreated {get;private set;}
        public static void EnterProfileState(object state,object previous) {
            var sku=R.Get(BootFlow.Manager("Core.Managers.Common.GameManager"),"m_sku");
            if(R.Flag(sku,"DisableSaves")){BootCompletion.Transition(state,"GameState_FrontEnd");return;}
            var save=BootFlow.Manager("Core.Saving.LoadSaveManager");
            InitTownProfiles(save,(Action)(()=>BootCompletion.Transition(state,"GameState_FrontEnd")));
        }
        public static void InitTownProfiles(object save,object completed) {
            BootManagers.BindSingleton(save);BootServices.Collections(save);R.Set(save,"m_activeTownProfileCallback",completed);
            // Existing binary profiles must be decoded before they can be exposed as loaded saves.
            if(Directory.Exists(ProfileRoot)&&Directory.EnumerateFileSystemEntries(ProfileRoot).Any())throw new NotSupportedException("Existing isolated Editor town files require the original save decoder; no files were changed.");
            ((IList)R.Ensure(save,"m_townProfiles")).Clear();R.Set(save,"<ActiveTownProfile>k__BackingField",null);
            ClearMetadata(save);PendingCreated=false;
            Debug.Log("[Recovery] Town profile list/active profile: original fresh-profile failure path; 64 manual and 12 automatic slots empty.");
            (completed as Action)?.Invoke();
        }
        static void ClearMetadata(object save) {
            var metadata=R.Type("Core.Saving.SaveMetaData");
            R.Set(save,"m_saveSlots",Array.CreateInstance(metadata,64));R.Set(save,"m_autoSaveSlots",Array.CreateInstance(metadata,12));R.Set(save,"m_metaLoadTally",0);
        }
        public static object[] AvailableWorlds() {
            var sku=R.Get(BootFlow.Manager("Core.Managers.Common.GameManager"),"m_sku");
            return ((IEnumerable)R.Get(R.Get(sku,"AvailableGameModes"),"m_availableWorlds")).Cast<object>().Where(x=>x!=null).ToArray();
        }
        public static void SelectWorld(object world) {
            if(!AvailableWorlds().Contains(world))throw new InvalidOperationException("World is not available in the active SKU.");
            SelectedWorld=world;
            var manager=BootFlow.Manager("Core.Managers.Common.GameManager");var machine=R.Get(manager,"<StateMachine>k__BackingField");
            var states=(IDictionary)R.Get(machine,"m_states");var run=states[R.Type("Core.States.GameState_Run_In")];
            var mode=Activator.CreateInstance(R.Type("Core.Level.GameModeData+Instance"));R.Set(mode,"m_activeWorldData",world);R.Set(mode,"m_primaryLevelData",R.Get(world,"m_startingLevel"));R.Set(run,"<ActiveGameMode>k__BackingField",mode);
        }
        public static object CreatePending(string name) {
            if(SelectedWorld==null)throw new InvalidOperationException("Select a world before creating a town.");
            var profile=Activator.CreateInstance(R.Type("Core.Platform.TownProfileInfo"));
            Construct(profile,name,SelectedWorld,true);Sanitise(profile);
            if(!Valid(profile))throw new ArgumentException("Town name must contain at least one character.",nameof(name));
            var save=BootFlow.Manager("Core.Saving.LoadSaveManager");SetPending(save,profile);PendingCreated=true;
            Debug.Log("[Recovery] Pending town profile created: "+UIName(profile)+"; world="+((UnityEngine.Object)SelectedWorld).name+". No save file has been written.");return profile;
        }
        public static void Construct(object owner,string displayName,object data,object pending) {
            R.Ensure(owner,"OnMetaDataLoaded");R.Set(owner,"DisplayName",displayName);R.Set(owner,"m_data",data);
            R.Set(owner,"DataId",data!=null?R.Get(data,"GUID"):Activator.CreateInstance(R.Type("Core.Utils.UID")));R.Set(owner,"m_isPendingProfile",Convert.ToBoolean(pending));
        }
        public static void ConstructEmpty(object owner)=>R.Ensure(owner,"OnMetaDataLoaded");
        public static void SetPending(object save,object profile) {R.Set(save,"<ActiveTownProfile>k__BackingField",profile);ClearMetadata(save);}
        public static object Data(object owner) {
            if(!Application.isPlaying)return null;
            var cached=R.Get(owner,"m_data") as UnityEngine.Object;if(cached!=null)return cached;
            var uid=R.Get(owner,"DataId");var found=BootAssets.Objects.FirstOrDefault(x=>R.Type("Core.Level.WorldData").IsInstanceOfType(x)&&BootAssets.UidEquals(R.Get(x,"GUID"),uid));
            if(found!=null){R.Set(owner,"m_data",found);return found;}
            return AvailableWorlds().FirstOrDefault(x=>R.Flag(x,"IsDefault"))??AvailableWorlds().FirstOrDefault();
        }
        public static void BeforeSerialize(object owner){Sanitise(owner);var data=Data(owner);R.Set(owner,"DataId",data!=null?R.Get(data,"GUID"):Activator.CreateInstance(R.Type("Core.Utils.UID")));}
        public static void AfterDeserialize(object owner){Sanitise(owner);if(BootAssets.UidValid(R.Get(owner,"DataId")))Data(owner);}
        public static void Sanitise(object owner){var name=R.Get(owner,"DisplayName") as string;if(name!=null&&name.Length>32)R.Set(owner,"DisplayName",name.Substring(0,32));}
        public static string UIName(object owner){var name=R.Get(owner,"DisplayName") as string;return string.IsNullOrEmpty(name)?BootMenus.LocalizedKey("UI/DefaultTownName"):name;}
        public static object WorldName(object owner)=>R.Get(Data(owner),"WorldDataName");
        public static bool Valid(object owner)=>!string.IsNullOrEmpty(R.Get(owner,"DisplayName") as string);
        public static bool Pending(object owner)=>R.Flag(owner,"m_isPendingProfile");
        public static void ClearPending(object owner)=>R.Set(owner,"m_isPendingProfile",false);
        public static string Description(object owner)=>"ProfileInfo: "+R.Get(owner,"DirName")+" - "+R.Get(owner,"DisplayName");
    }
}
