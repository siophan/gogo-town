using System;
using System.Collections;
using Core.Assets;
using Core.SKUData;
using UnityEngine;
namespace GGT.Recovery {
    public static class BootCompletion {
        public static object SKU() {
            var skus = AssetManager.Instance.GetAssetsOfType<SKUDataSetup>();
            var requested = SKUDataSetup.GetStartingSKUFromCommandLine(skus);
            if (requested) return requested;
            if (Application.isEditor)
            {
                // The exported SKU assets retain SKUDataSetup_ in their Unity object names.
                var exported = States.RestoredStartupSkuCodex.Match(skus, "skudatasetup_");
                if (exported) return exported;
            }
            foreach (var sku in skus)
                if (sku.IsDefault) return sku;
            throw new Exception("Unable to find any SKU marked as 'IsDefault'");
        }
        public static void PreloadComplete(object owner) {R.Set(owner,"m_sku",SKU());PostInit(owner);}
        public static void PostInit(object owner) {R.Call(owner,"PostInitInternal");if(R.Get(owner,"m_modules") is IEnumerable modules)foreach(var module in modules)R.Call(module,"PostInit");}
        public static void GamePostInit(object owner) {
            foreach(var manager in (IEnumerable)R.Get(owner,"m_managers"))PostInit(manager);
            R.Set(owner,"<IsPreloadComplete>k__BackingField",true);BootFoundation.InvokeCallback(R.Ensure(owner,"PreloadComplete"));
            Debug.Log("[Recovery] Asset/UI/localization preload completed. Original selected SKU="+((UnityEngine.Object)R.Get(owner,"m_sku")).name+"; gameplay-specific PostInit bodies still require restoration.");
        }
        public static void Transition(object state,string name) {
            var machine=R.Get(state,"<Parent>k__BackingField");var states=(IDictionary)R.Get(machine,"m_states");
            var next=states[R.Type("Core.States."+name)]??throw new InvalidOperationException("Missing state "+name);
            BootManagers.SwitchState(machine,state,next);
        }
    }
}
