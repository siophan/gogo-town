using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
namespace GGT.Recovery {
    public static class BootServices {
        static IEnumerable<object> Items(object value)=>value is IEnumerable e?e.Cast<object>():Enumerable.Empty<object>();
        static IDictionary Dict(object o,string name)=>(IDictionary)R.Ensure(o,name);
        public static void Collections(object o) {
            for(var t=o.GetType();t!=null;t=t.BaseType)foreach(var f in t.GetFields(R.All|System.Reflection.BindingFlags.DeclaredOnly))
                if(!f.IsStatic&&!f.FieldType.IsArray&&(typeof(IDictionary).IsAssignableFrom(f.FieldType)||typeof(IList).IsAssignableFrom(f.FieldType)||f.FieldType.IsGenericType&&f.FieldType.GetGenericTypeDefinition()==typeof(HashSet<>)))R.Ensure(o,f.Name);
        }
        public static IEnumerator Audio(object owner) {
            BootManagers.BindSingleton(owner);Collections(owner);
            var mono=(MonoBehaviour)owner;
            var source=R.Get(owner,"m_musicAudioSource") as AudioSource;
            if(source==null){var go=new GameObject("Music");go.transform.SetParent(mono.transform,false);source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.outputAudioMixerGroup=R.Get(owner,"musicMixerGroup") as UnityEngine.Audio.AudioMixerGroup;R.Set(owner,"m_musicAudioSource",source);}
            var radio=R.Ensure(owner,"m_radio");Collections(radio);var data=R.Ensure(radio,"m_data");Collections(data);
            R.Set(radio,"m_musicSource",source);R.Set(radio,"m_radioStationsData",R.Get(owner,"m_radioStationsData"));
            string path=Path.Combine(Path.GetDirectoryName(BootOptions.ProfilePath),"radio.dat");
            if(File.Exists(path))throw new NotSupportedException("Local radio binary profile decoder is not restored; refusing to discard existing data.");
            // Native Radio.CALLBACK_OnFailed is exactly Loaded=true (no persisted radio settings).
            R.Set(radio,"<Loaded>k__BackingField",true);
            Debug.Log("[Recovery] Radio preload completed via original no-profile fallback.");yield return null;
        }
        public static IEnumerator Localization(object owner) {
            BootManagers.BindSingleton(owner);Collections(owner);var library=R.Ensure(owner,"m_library");Collections(library);
            var keys=Dict(library,"m_keys");var quick=Dict(library,"m_quickLookup");var text=Dict(library,"m_text");keys.Clear();quick.Clear();text.Clear();
            foreach(var source in BootAssets.Objects.Where(o=>o.GetType().FullName=="Core.Localization.Libraries.StringLibrarySource"))foreach(var entry in Items(R.Get(source,"Entries"))) {
                var uid=R.Get(entry,"UID");string key=(string)R.Get(entry,"Key");keys[uid]=key;if(key!=null)quick[key]=uid;
            }
            var definitions=Items(R.Get(R.Get(owner,"m_locData"),"m_languageData")).ToList();if(definitions.Count==0)throw new InvalidDataException("No language definitions");
            var active=(IList)R.Ensure(owner,"m_activeLanguages");active.Clear();foreach(var d in definitions)active.Add(d);
            // Respect the saved language index; choose the project's English/default language for a fresh Editor profile.
            var keyLanguage=Enum.Parse(R.Type("Core.Options.EOptionsKeys"),"language");int selected=(int)BootOptions.GetOption(BootOptions.Options(),keyLanguage,-1);
            object definition=selected>=0&&selected<definitions.Count?definitions[selected]:definitions.FirstOrDefault(d=>((string)R.Get(d,"Code")).StartsWith("en",StringComparison.OrdinalIgnoreCase))??definitions[0];
            var reference=(AssetReference)R.Get(definition,"Data");var item=ExportedAssets.Load(reference.AssetGUID,R.Type("Core.Localization.Data.LocalizedDataItem"));
            var strings=R.Get(item,"StringLibrary");var entryType=R.Type("Core.Localization.Libraries.RuntimeLibrary+Entry");
            foreach(var entry in Items(R.Get(strings,"Entries"))) {var uid=R.Get(entry,"UID");var value=Activator.CreateInstance(entryType);R.Set(value,"Key",keys.Contains(uid)?keys[uid]:null);R.Set(value,"Value",R.Get(entry,"Value"));text[uid]=value;}
            if(text.Count==0)throw new InvalidDataException("Language data contains no strings: "+item.name);
            R.Set(owner,"m_currentLanguage",item);R.Set(owner,"m_activeLanguageCode",R.Get(definition,"Code"));R.Set(owner,"m_activeFontAsset",R.Get(item,"FontAsset")??R.Get(owner,"m_defaultFontAsset"));
            R.Set(owner,"<CurrentCulture>k__BackingField",CultureInfo.GetCultureInfo((string)R.Get(definition,"Code")));
            R.Ensure(owner,"OnLanguageChanged");BootFoundation.InvokeCallback(R.Get(owner,"OnLanguageChanged"));
            Debug.Log("[Recovery] Localization loaded "+R.Get(definition,"Code")+": "+text.Count+" translations, "+keys.Count+" keys.");yield return null;
        }
        public static IEnumerator UI(object owner) {
            BootManagers.BindSingleton(owner);Collections(owner);
            var canvas=(Canvas)R.Get(owner,"m_rootCanvas");if(canvas==null)throw new InvalidDataException("UI root canvas missing");
            var scaler=canvas.GetComponent<CanvasScaler>();if(scaler!=null)R.Set(owner,"m_defaultUIResolution",scaler.referenceResolution);
            var registry=R.Ensure(owner,"m_registry");Collections(registry);R.Set(registry,"<Preloading>k__BackingField",true);
            var menus=Dict(registry,"m_menuCollection");var layers=Dict(registry,"m_layerMenus");menus.Clear();layers.Clear();
            string label=(string)R.Get(owner,"m_addressableMenuLabel");var menuType=R.Type("Core.UI.UIMenuController");
            int i=0;
            foreach(var path in ExportedAssets.Paths(label,typeof(GameObject))) {
                var prefab=(GameObject)ExportedAssets.Load(path,typeof(GameObject));var menu=prefab.GetComponent(menuType);
                if(menu==null)continue; // Original UIRegistry ignores non-menu prefabs in the label.
                if(!menus.Contains(menu.GetType()))menus.Add(menu.GetType(),menu);
                if(Convert.ToInt32(R.Get(menu,"m_type"))==1){var layer=R.Get(menu,"m_layer");if(layer!=null)layers[layer]=menu;}
                if(++i%8==0)yield return null;
            }
            var ids=(IList)R.Ensure(registry,"m_menus");ids.Clear();foreach(var t in menus.Keys.Cast<Type>().OrderBy(t=>t.FullName,StringComparer.Ordinal))ids.Add(t);
            R.Set(registry,"<Preloading>k__BackingField",false);
            R.Set(owner,"m_primaryStack",CreateStack(owner,canvas,true));
            var playerPrefab=(Canvas)R.Get(owner,"m_playerUICanvasPrefab");if(playerPrefab==null)throw new InvalidDataException("Player UI canvas missing");
            var playerCanvas=UnityEngine.Object.Instantiate(playerPrefab,(Transform)R.Get(owner,"m_playerCanvasContainer"),false);
            var primary=Enum.ToObject(R.Type("Core.Input.Wrapper.ELocalPlayerId"),0);Dict(owner,"m_playerStacks")[primary]=CreateStack(owner,playerCanvas,false);
            Debug.Log("[Recovery] UI preloaded "+menus.Count+" menu prefabs; primary and local-player layer stacks created.");
        }
        static object CreateStack(object owner,Canvas canvas,bool shared) {
            var id=Enum.ToObject(R.Type("Core.Input.Wrapper.ELocalPlayerId"),0);
            var stack=Activator.CreateInstance(R.Type("Core.UI.UIStack"),new object[]{id,canvas,shared});Collections(stack);
            R.Set(stack,"m_ownerId",id);R.Set(stack,"m_canvas",canvas);R.Set(stack,"m_isShared",shared);
            var container=canvas.transform as RectTransform;var uiCanvas=canvas.GetComponent(R.Type("Core.UI.UICanvas"));
            if(uiCanvas!=null){var custom=R.Get(uiCanvas,"Container") as RectTransform;if(custom!=null)container=custom;}
            R.Set(stack,"m_container",container);
            var transition=R.Ensure(stack,"<Transitions>k__BackingField");Collections(transition);
            var layerList=(IList)R.Get(stack,"m_layers");
            foreach(var def in Items(R.Get(owner,"m_layerDefinitions"))) {
                bool global=Items(R.Get(def,"Targets")).Any(x=>Convert.ToInt32(x)==0);if(shared&&!global)continue;
                var go=new GameObject("LAYER_"+R.Get(def,"Name"),typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));go.layer=canvas.gameObject.layer;go.transform.SetParent(container,false);
                var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                var layer=Activator.CreateInstance(R.Type("Core.UI.UILayer"),new object[]{stack,def,rect});Collections(layer);R.Set(layer,"Def",def);R.Set(layer,"Stack",stack);R.Set(layer,"Transform",rect);
                R.Set(layer,"HasLayerMenu",Dict(R.Get(owner,"m_registry"),"m_layerMenus").Contains(def));layerList.Add(layer);
            }
            return stack;
        }
    }
}
