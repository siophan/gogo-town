using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace GGT.Recovery {
    public static class BootPreload {
        public static readonly List<string> Missing=new List<string>();
        public static IEnumerator Empty(object owner){yield return null;}
        public static IEnumerator Manager(object owner) {
            var inner=R.Call(owner,"DoPreloadInternal") as IEnumerator;
            if(inner==null){string missing=owner.GetType().FullName+".DoPreloadInternal";Missing.Add(missing);Debug.LogError("[Recovery] PRELOAD BLOCKED: "+missing);yield break;}
            yield return inner;
            if(R.Get(owner,"m_modules") is IEnumerable modules)foreach(var module in modules)yield return (IEnumerator)R.Call(module,"DoPreload");
            if(Missing.Count==0)R.Call(owner,"OnPreloadComplete");
        }
        public static IEnumerator GameManager(object owner) {
            yield return new WaitForSecondsRealtime(3);
            BootOptions.Load();
            while(!R.Flag(R.Type("Core.Options.GameOptions"),"<Loaded>k__BackingField"))yield return null;
            LoadWhatsNew();
            foreach(var manager in (IEnumerable)R.Get(owner,"m_managers"))yield return Manager(manager);
            if(Missing.Count!=0)Debug.LogError("[Recovery] Outstanding manager preloads: "+string.Join(", ",Missing.Distinct()));
        }
        public static void LoadWhatsNew() {
            var type=R.Type("Core.UI.Menus.WhatsNew.WhatsNewSO");R.Set(type,"<Loaded>k__BackingField",false);
            var stateType=R.Type("Core.UI.Menus.WhatsNew.WhatsNewSO+SeenState");
            string path=Path.Combine(Path.GetDirectoryName(BootOptions.ProfilePath),"whatsnew.txt");
            object seen=File.Exists(path)?JsonUtility.FromJson(File.ReadAllText(path),stateType):Activator.CreateInstance(stateType);
            if(seen==null)throw new InvalidDataException("Invalid whatsnew profile");R.Ensure(seen,"Seen");
            R.Set(type,"s_seen",seen);R.Set(type,"s_seenThisRun",Activator.CreateInstance(stateType));R.Ensure(R.Get(type,"s_seenThisRun"),"Seen");
            R.Set(type,"FileName","whatsnew.txt");R.Set(type,"<Loaded>k__BackingField",true);
        }
    }
}
