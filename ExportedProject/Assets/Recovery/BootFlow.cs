using System;
using System.Collections;
using System.Linq;
using UnityEngine;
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
        public static void Splash(object owner, object previous)
        {
            States.RestoredSplashStateCodex.Enter((global::Core.States.GameState_Splash)owner);
        }
    }
}
