using System;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace GGT.Recovery {
    public static class BootCompletion {
        public static object SKU() {
            var all=BootAssets.Objects.Where(o=>o.GetType()==R.Type("Core.SKUData.SKUDataSetup")).ToList();
            var selected=all.SingleOrDefault(o=>R.Flag(o,"IsDefault"));
            if(selected==null)throw new InvalidOperationException("Original SKU data has no unique default.");return selected;
        }
        public static void PreloadComplete(object owner) {R.Set(owner,"m_sku",SKU());PostInit(owner);}
        public static void PostInit(object owner) {R.Call(owner,"PostInitInternal");if(R.Get(owner,"m_modules") is IEnumerable modules)foreach(var module in modules)R.Call(module,"PostInit");}
        public static void GamePostInit(object owner) {
            foreach(var manager in (IEnumerable)R.Get(owner,"m_managers"))PostInit(manager);
            R.Set(owner,"<IsPreloadComplete>k__BackingField",true);BootFoundation.InvokeCallback(R.Ensure(owner,"PreloadComplete"));
            Debug.Log("[Recovery] Asset/UI/localization preload completed. Original default SKU="+((UnityEngine.Object)R.Get(owner,"m_sku")).name+"; gameplay-specific PostInit bodies still require restoration.");
        }
        public static void Transition(object state,string name) {
            var machine=R.Get(state,"<Parent>k__BackingField");var states=(IDictionary)R.Get(machine,"m_states");
            var next=states[R.Type("Core.States."+name)]??throw new InvalidOperationException("Missing state "+name);
            BootManagers.SwitchState(machine,state,next);
        }
    }
}
