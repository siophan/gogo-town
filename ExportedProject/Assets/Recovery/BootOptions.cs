using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace GGT.Recovery {
    // Native option storage semantics, with a separate local Editor profile instead of Steam save storage.
    public static class BootOptions {
        static Type Game=>R.Type("Core.Options.GameOptions");
        public static object Options()=>R.Get(Game,"s_options");
        public static int RegisteredCount {get;private set;}
        public static string ProfilePath=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../Recovery/editor-profile/options.txt"));
        static IEnumerable<object> Items(object value)=>value is IEnumerable e?e.Cast<object>():Enumerable.Empty<object>();
        static bool PlatformMatches(object value)=>!Items(value).Any()||Items(value).Any(x=>x.ToString()=="PC");
        static object Setting(object p) {
            foreach(var v in Items(R.Get(p,"m_platformOverrides")))if(!R.Flag(v,"PlatformSpecific")||PlatformMatches(R.Get(v,"Platforms")))return R.Get(v,"m_setting");
            return R.Get(p,"m_defaultSetting");
        }
        public static bool IsHidden(object p)=>Setting(p) is object s&&R.Flag(s,"HiddenSetting");
        public static bool IsReadOnlyParam(object p)=>Setting(p) is object s&&R.Flag(s,"ReadonlySetting");
        public static object Default(object p) {
            if (p is Core.Options.ParamTypes.OptionParam_Resolution resolution) return resolution.GetDefault();
            if(p is Core.Options.ParamTypes.OptionParam_Permission permission)return permission.GetDefault();
            var setting=Setting(p);if(setting!=null)return R.Get(setting,"defaultValue");
            // Rebinding parameters store input override JSON; no overrides is the native default.
            if(p.GetType().Name.Contains("Rebind"))return "";
            throw new InvalidOperationException("No recovered default for "+p.GetType().FullName);
        }
        static IEnumerable<object> Params(object group,bool visible) {
            foreach(var p in Items(R.Get(group,"m_params")))if(p!=null&&(!visible||!IsHidden(p)))yield return p;
            foreach(var section in Items(R.Get(group,"m_subSections"))) {
                if(visible&&(!PlatformMatches(R.Get(section,"VisiblePlatforms"))||Items(R.Get(section,"RequiredFeatures")).Any()))continue;
                foreach(var p in Items(R.Get(section,"Options")))if(p!=null&&(!visible||!IsHidden(p)))yield return p;
            }
        }
        static string Kind(object value)=>value is float?"Float":value is string?"String":"Int";
        static object Stored(object value)=>value is bool b?(object)(b?1:0):value;
        static IDictionary Dict(object owner,string name)=>(IDictionary)R.Ensure(owner,name);
        public static void Init(object collection) {
            if(R.Flag(Game,"<Initialised>k__BackingField"))return;
            if(collection==null)throw new ArgumentNullException(nameof(collection));
            foreach(var f in Game.GetFields(R.All).Where(f=>f.IsStatic&&(f.FieldType.Name.StartsWith("Callback")||f.FieldType.Name.StartsWith("Dictionary"))))R.Ensure(Game,f.Name);
            var waiting=Activator.CreateInstance(R.Type("Core.Common.StateHandler`1").MakeGenericType(typeof(bool)),new object[]{false,null});R.Ensure(waiting,"m_stack");R.Ensure(waiting,"OnChanged");R.Set(waiting,"<DefaultValue>k__BackingField",false);R.Set(waiting,"<CachedValue>k__BackingField",false);R.Set(Game,"Waiting",waiting);
            var options=Activator.CreateInstance(R.Type("Core.Options.OptionTypes.PlatformOptions_PlainText"));
            R.Set(Game,"s_options",options);PlatformInit(options,collection);
            R.Set(Game,"<Initialised>k__BackingField",true);
            Debug.Log("[Recovery] Options initialized from serialized collection: "+RegisteredCount+" registered values; profile="+ProfilePath);
        }
        public static void PlatformInit(object owner,object collection) {
            for(var t=owner.GetType();t!=null;t=t.BaseType)foreach(var f in t.GetFields(R.All|System.Reflection.BindingFlags.DeclaredOnly))
                if(!f.IsStatic&&(typeof(IDictionary).IsAssignableFrom(f.FieldType)||typeof(IList).IsAssignableFrom(f.FieldType)&&!f.FieldType.IsArray||f.FieldType==typeof(StringBuilder)))R.Ensure(owner,f.Name);
            var groups=R.Get(collection,"Options");R.Set(owner,"m_paramGroups",groups);
            RegisteredCount=0;
            foreach(var group in Items(groups))foreach(var p in Params(group,true)) {
                if(p.GetType().Name.Contains("Action"))continue;
                var key=R.Get(p,"Key");var value=Default(p);var kind=Kind(value);
                ((IList)R.Get(owner,"m_"+kind.ToLowerInvariant()+"Keys")).Add(key);
                Dict(owner,"m_keyToParam")[key]=p;SetDefault(owner,key,value);RegisteredCount++;
            }
        }
        public static void SetDefault(object owner,object key,object value)=>Dict(owner,"m_default"+Kind(value)+"Values")[key]=Stored(value);
        public static object GetOption(object owner,object key,object fallback) {
            string k=Kind(fallback);var values=Dict(owner,"m_"+k.ToLowerInvariant()+"Values");var defaults=Dict(owner,"m_default"+k+"Values");
            object value=values.Contains(key)?values[key]:defaults.Contains(key)?defaults[key]:Stored(fallback);
            return fallback is bool?(object)(Convert.ToInt32(value)==1):value;
        }
        public static bool ReadOnly(object owner,object key) {var d=Dict(owner,"m_keyToParam");return d.Contains(key)&&IsReadOnlyParam(d[key]);}
        public static void LoadOption(object owner,object key,object value) {if(!ReadOnly(owner,key))Dict(owner,"m_"+Kind(value).ToLowerInvariant()+"Values")[key]=Stored(value);}
        public static object ParamValue(object p) {var fallback=Default(p);return IsReadOnlyParam(p)?fallback:GetOption(Options(),R.Get(p,"Key"),fallback);}
        public static void StoreDefault(object p,object options)=>SetDefault(options,R.Get(p,"Key"),Default(p));
        static readonly Dictionary<object,List<Action<object>>> editorListeners=new Dictionary<object,List<Action<object>>>();
        public static void Listen(object key,Action<object> callback){if(!editorListeners.TryGetValue(key,out var list))editorListeners[key]=list=new List<Action<object>>();if(!list.Contains(callback))list.Add(callback);}
        public static void AddEventListener(object key,object callback){var d=Dict(Game,"s_callbacks");if(!d.Contains(key))d[key]=Activator.CreateInstance(d.GetType().GetGenericArguments()[1]);((IList)d[key]).Add(callback);}
        public static void RemoveEventListener(object key,object callback){var d=Dict(Game,"s_callbacks");if(d.Contains(key))((IList)d[key]).Remove(callback);}
        public static bool SetOption(object owner,object key,object value) {
            if(Equals(GetOption(owner,key,value),value))return false;
            Dict(owner,"m_"+Kind(value).ToLowerInvariant()+"Values")[key]=Stored(value);MarkChanged(owner,key,value,false);return true;
        }
        public static void MarkChanged(object owner,object key,object value,object trigger) {
            var changes=(IList)R.Ensure(owner,"m_changed"+Kind(value)+"Keys");if(changes.Contains(key))return;changes.Add(key);OptionChanged(owner,trigger);
        }
        public static void OptionChanged(object owner,object trigger) {if((bool)trigger)TriggerChanges(owner);TriggerGeneric();}
        public static void TriggerChanges(object owner) {
            foreach(var kind in new[]{"String","Float","Int"}) {var changes=(IList)R.Ensure(owner,"m_changed"+kind+"Keys");var copy=changes.Cast<object>().ToArray();changes.Clear();foreach(var key in copy)TriggerKey(key);}
        }
        public static void TriggerKey(object key) {
            var callbacks=Dict(Game,"s_callbacks");if(callbacks.Contains(key))foreach(Delegate callback in ((IList)callbacks[key]).Cast<Delegate>().ToArray())callback.DynamicInvoke(key);
            if(editorListeners.TryGetValue(key,out var listeners))foreach(var listener in listeners.ToArray())listener(key);
            var any=R.Get(Game,"OnAnyValueChanged");if(any!=null)BootFoundation.Invoke1(any,key);
        }
        public static void TriggerKeys(object keys){foreach(var key in (IEnumerable)keys)TriggerKey(key);}
        public static void TriggerGeneric(){var cb=R.Get(Game,"OnChanged");if(cb!=null)BootFoundation.InvokeCallback(cb);}
        public static void PlatformSave(object owner,Action completed) {
            R.Set(owner,"m_onSaveComplete",completed);TriggerChanges(owner);
            var lines=new List<string>();foreach(var kind in new[]{"String","Float","Int"})foreach(DictionaryEntry item in Dict(owner,"m_"+kind.ToLowerInvariant()+"Values")) {
                var text=Convert.ToString(item.Value,CultureInfo.InvariantCulture);if(text.Contains("\n")||text.Contains("\r"))throw new InvalidDataException("Multiline option cannot be encoded in Editor profile");lines.Add(item.Key+"="+text);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));string temp=ProfilePath+".tmp";File.WriteAllLines(temp,lines.OrderBy(x=>x,StringComparer.Ordinal));if(File.Exists(ProfilePath))File.Replace(temp,ProfilePath,null);else File.Move(temp,ProfilePath);
            completed?.Invoke();R.Set(owner,"m_onSaveComplete",null);
        }
        public static void Save()=>PlatformSave(Options(),()=>BootFoundation.InvokeCallback(R.Ensure(Game,"OnSaveComplete")));
        public static void Load() {
            R.Set(Game,"<Loaded>k__BackingField",false);var options=Options()??throw new InvalidOperationException("Options are not initialized.");
            PlatformLoad(options,(Action)(()=> {R.Set(Game,"<Loaded>k__BackingField",true);BootFoundation.InvokeCallback(R.Ensure(Game,"OnInitialised"));Debug.Log("[Recovery] Options loaded successfully from local Editor profile/defaults.");}));
        }
        public static void PlatformLoad(object owner,Action completed) {
            R.Set(owner,"m_onLoadComplete",completed);
            if(File.Exists(ProfilePath)) {
                var keys=R.Type("Core.Options.EOptionsKeys");
                foreach(var line in File.ReadAllLines(ProfilePath)) {
                    int at=line.IndexOf('=');if(at<1)continue;
                    if(!Enum.TryParse(keys,line.Substring(0,at),false,out var key))continue;
                    string text=line.Substring(at+1);object value=null;
                    if(Dict(owner,"m_defaultFloatValues").Contains(key)){if(float.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out var f))value=f;}
                    else if(Dict(owner,"m_defaultIntValues").Contains(key)){if(int.TryParse(text,NumberStyles.Integer,CultureInfo.InvariantCulture,out var i))value=i;}
                    else if(Dict(owner,"m_defaultStringValues").Contains(key))value=text;
                    if(value!=null)LoadOption(owner,key,value);
                }
            }
            foreach(var group in Items(R.Get(owner,"m_paramGroups")))foreach(var p in Params(group,false))R.Call(p,"OnLoadComplete",owner);
            completed?.Invoke();R.Set(owner,"m_onLoadComplete",null);
        }
    }
}
