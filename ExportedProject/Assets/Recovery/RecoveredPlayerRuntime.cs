using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
namespace GGT.Recovery {
    // Reconstructs the native two-phase local-player registration and action dispatch.
    // Actor simulation, camera solvers, glyph streaming and player save serialization are separate recovery work.
    public static class RecoveredPlayerRuntime {
        static readonly HashSet<object> initialized=new HashSet<object>();
        static IEnumerable<object> Items(object x)=>x is IEnumerable e?e.Cast<object>():Enumerable.Empty<object>();
        static IDictionary Dict(object o,string n)=>(IDictionary)R.Ensure(o,n);
        static IList List(object o,string n)=>(IList)R.Ensure(o,n);
        static object Manager(string name)=>BootFlow.Manager(name);
        static object Players=>Manager("Core.Player.PlayerManager");
        static object Input=>Manager("Core.Input.InputManager");
        static object Primary=>R.Get(Players,"<LocalPrimaryPlayerWrapper>k__BackingField");
        static object LocalId(int id)=>Enum.ToObject(R.Type("Core.Input.Wrapper.ELocalPlayerId"),id);
        static PlayerInput PlayerInput(object wrapper)=>(PlayerInput)R.Get(wrapper,"<PlayerInput>k__BackingField");
        static object Source(object module)=>R.Get(module,"<Source>k__BackingField");
        static void Callbacks(object owner) {
            for(var t=owner.GetType();t!=null;t=t.BaseType)foreach(var f in t.GetFields(R.All|BindingFlags.DeclaredOnly))if(!f.IsStatic&&f.FieldType.Namespace=="Core.Utils"&&f.FieldType.Name.StartsWith("Callback"))R.Ensure(owner,f.Name);
        }
        static void Invoke(object callback,params object[] args) {
            if(callback==null)return;
            var listeners=R.Get(callback,"m_listeners") as IList;if(listeners==null)return;
            foreach(var listener in listeners.Cast<Delegate>().ToArray())listener.DynamicInvoke(args);
        }
        static Delegate MethodDelegate(object owner,string name,Type delegateType)=>Delegate.CreateDelegate(delegateType,owner,owner.GetType().GetMethod(name,R.All));
        public static void PlayerInit(object owner) {
            BootManagers.BindSingleton(owner);BootServices.Collections(owner);Callbacks(owner);
            var callback=R.Ensure(R.Type("Core.Options.GameOptions"),"OnAnyValueChanged");
            var delegateType=typeof(Action<>).MakeGenericType(R.Type("Core.Options.EOptionsKeys"));
            BootFoundation.AddListener(callback,MethodDelegate(owner,"EVENT_OnOptionsChanged",delegateType));
        }
        public static void PlayerPostInit(object owner) {
            var primary=R.Get(owner,"<LocalPrimaryPlayerWrapper>k__BackingField");if(primary==null)throw new InvalidOperationException("Primary player wrapper should be ready!?");
            PlayerCreated(owner,primary);
        }
        public static void InputAddModules(object owner) {
            BootManagers.BindSingleton(owner);BootServices.Collections(owner);Callbacks(owner);
            var mouse=Activator.CreateInstance(R.Type("Core.Input.Modules.MouseModule"));BootServices.Collections(mouse);R.Set(owner,"<MouseModule>k__BackingField",mouse);BootManagers.AddModule(owner,mouse);InitDefaultPlayer(owner);
        }
        public static void InitDefaultPlayer(object owner) {
            var inputManager=((Component)owner).GetComponent<PlayerInputManager>();if(inputManager==null||inputManager.playerPrefab==null)throw new InvalidOperationException("Original PlayerInputManager/player prefab missing.");
            R.Set(owner,"m_playerInputManager",inputManager);inputManager.notificationBehavior=PlayerNotifications.InvokeCSharpEvents;
            inputManager.onPlayerJoined+=p=>Joined(owner,p);
            // Joining is the original initialization operation; no synthetic InputDevice is created in batchmode.
            var result=inputManager.JoinPlayer(0,-1,null,(InputDevice)null);if(result==null)throw new InvalidOperationException("Primary PlayerInput creation failed.");
        }
        public static void Joined(object owner,object value) {
            var input=(PlayerInput)value;var wrapper=input.GetComponent(R.Type("Core.Input.Wrapper.PlayerWrapper_Local"));if(wrapper==null)throw new InvalidOperationException("P_PlayerInput has no PlayerWrapper_Local.");
            R.Set(wrapper,"<PlayerInput>k__BackingField",input);R.Set(wrapper,"<ActorId>k__BackingField",-1);PlayerCreated(Players,wrapper);
        }
        public static void RegisterLocal(object owner,object wrapper,object id) {
            var players=Dict(owner,"m_localPlayers");if(players.Contains(id))throw new InvalidOperationException("Already have a local player registered with "+id);
            R.Set(wrapper,"<LocalId>k__BackingField",id);players[id]=wrapper;List(owner,"LocalPlayerIds").Add(id);List(owner,"m_allWrappers").Add(wrapper);
        }
        public static void PlayerCreated(object owner,object wrapper) {
            var primary=R.Get(owner,"<LocalPrimaryPlayerWrapper>k__BackingField");
            if(primary==null){R.Set(owner,"<LocalPrimaryPlayerWrapper>k__BackingField",wrapper);R.Set(owner,"m_hostPlayerWrapper",wrapper);RegisterLocal(owner,wrapper,LocalId(0));return;}
            if(!ReferenceEquals(primary,wrapper))throw new NotSupportedException("Secondary local-player join needs actor/network lifecycle recovery; primary input remains available.");
            WrapperInit(wrapper);IdentityFromLocal(R.Get(wrapper,"m_identity"),R.Get(wrapper,"<LocalId>k__BackingField"));
            GenerateCompositeLookup(Input);ApplyBindings(Input);WrapperPostInit(wrapper);BootFoundation.InvokeCallback(R.Get(wrapper,"OnPlayerResolved"));
            Debug.Log("[Recovery] Primary PlayerWrapper initialized from original PlayerInput prefab; action maps="+PlayerInput(wrapper).actions.actionMaps.Count+", actorId="+R.Get(wrapper,"<ActorId>k__BackingField")+" (actor spawning is a separate stage).");
        }
        public static void WrapperInit(object owner) {
            if(!initialized.Add(owner))return;
            if(PlayerInput(owner)==null)throw new InvalidOperationException("PlayerInput must be set before calling Init");
            Callbacks(owner);WrapperModules(owner);WrapperOnInit(owner);
        }
        public static void WrapperModules(object owner) {
            var modules=List(owner,"m_modules");modules.Clear();
            foreach(var row in new[]{new[]{"m_identity","Core.Input.Wrapper.PlayerWrapperIdentityModule"},new[]{"m_actions","Core.Input.Wrapper.PlayerInputActions"},new[]{"m_glyphModule","Core.Input.Wrapper.PlayerWrapperGlyphModule"},new[]{"m_inputModule","Core.Input.Wrapper.PlayerWrapperInputModule"},new[]{"m_cameraModule","Core.Cameras.PlayerCamera"},new[]{"m_enviroModule","Core.Cameras.PlayerEnviro"},new[]{"m_uiStack","Core.UI.PlayerModules.UIStackPlayerModule_Local"},new[]{"m_chatModule","Core.Input.Wrapper.PlayerChatModule"}}) {
                var module=Activator.CreateInstance(R.Type(row[1]));BootServices.Collections(module);Callbacks(module);R.Set(owner,row[0],module);modules.Add(module);
                if(row[0]=="m_cameraModule"){R.Set(module,"m_flatCameraForward",Vector3.forward);R.Set(module,"m_flatCameraRight",Vector3.right);}
            }
            foreach(var module in modules)ModuleCreate(module,owner);
        }
        public static void ModuleCreate(object owner,object source) {
            R.Set(owner,"<Source>k__BackingField",source);
            if(owner.GetType().FullName=="Core.Input.Wrapper.PlayerInputActions")ActionsCreated(owner);
            else if(owner.GetType().FullName=="Core.Input.Wrapper.PlayerWrapperInputModule")InputModuleCreated(owner);
            else R.Call(owner,"OnCreated");
        }
        public static object LocalSource(object owner)=>Source(owner);
        public static int ModuleActorId(object owner)=>(int)R.Get(Source(owner),"<ActorId>k__BackingField");
        public static void WrapperOnInit(object owner) {
            var input=PlayerInput(owner);input.onControlsChanged+=p=>ControlsChanged(owner,p);input.onActionTriggered+=c=>WrapperAction(owner,c);ControlsChanged(owner,input);
            var rumble=Activator.CreateInstance(R.Type("Core.Rumble.RumbleController"),new object[]{R.Get(owner,"<LocalId>k__BackingField")});BootServices.Collections(rumble);R.Set(rumble,"m_playerId",R.Get(owner,"<LocalId>k__BackingField"));R.Set(rumble,"m_stopwatch",new System.Diagnostics.Stopwatch());R.Set(rumble,"SwitchRumble_FreqMod",10);R.Set(rumble,"SwitchRumble_AmpMod",5);R.Set(rumble,"Switch_LowFreqMultiplier",200);R.Set(rumble,"Switch_HighFreqMultiplier",400);R.Set(owner,"m_rumble",rumble);
        }
        public static void WrapperPostInit(object owner) {
            var go=((Component)owner).gameObject;var events=go.GetComponent<MultiplayerEventSystem>();if(events==null)throw new InvalidOperationException("Original MPEventSystem missing");R.Set(owner,"m_eventSystem",events);
            var ui=Manager("Core.UI.UIManager");var primary=Convert.ToInt32(R.Get(owner,"<LocalId>k__BackingField"))==0;
            var stack=primary?R.Get(ui,"m_primaryStack"):Dict(ui,"m_playerStacks")[R.Get(owner,"<LocalId>k__BackingField")];
            events.playerRoot=((Canvas)R.Get(stack,"m_canvas")).gameObject;
            var module=go.GetComponent<InputSystemUIInputModule>()??go.AddComponent<InputSystemUIInputModule>();module.AssignDefaultActions();module.actionsAsset=PlayerInput(owner).actions;PlayerInput(owner).uiInputModule=module;R.Set(owner,"m_UIInputModule",module);
            // InputSystem's public PlayerInput API remaps the UI actions to this player's action asset/devices.
            PlayerInput(owner).ActivateInput();
        }
        public static void ControlsChanged(object owner,object value) {
            var input=(PlayerInput)value;var scheme=input.currentControlScheme;R.Set(owner,"m_currentControlScheme",scheme);
            var kind=Enum.Parse(R.Type("Core.Input.InputManager+EControlType"),scheme=="Keyboard&Mouse"?"MKB":scheme=="Gamepad"?"Controller":"Unknown");R.Set(owner,"<ActiveControllerType>k__BackingField",kind);
            foreach(var module in Items(R.Get(owner,"m_modules")))if(R.Type("Core.Input.Wrapper.PlayerWrapperModule_Local").IsInstanceOfType(module))R.Call(module,"HandleOnControlsChange",kind);
            Invoke(R.Get(Input,"OnControllerChange"),R.Get(owner,"<LocalId>k__BackingField"),kind);
        }
        public static void WrapperAction(object owner,object value) {
            var context=(InputAction.CallbackContext)value;if(!context.started&&!context.performed&&!context.canceled)return;R.Set(owner,"<LastDevice>k__BackingField",context.control?.device);Dispatch(R.Get(owner,"m_actions"),context);
        }
        public static void ActionsCreated(object owner) {
            BootServices.Collections(owner);var source=Source(owner);var generated=Activator.CreateInstance(R.Type("DWC_Input"));
            // Editor exported-asset adapter: native DWC_Input ctor initializes this callback list.
            R.Ensure(generated,"m_UI_DialogueActionsCallbackInterfaces");
            // The exported InputActionAsset is the source of truth; original action GUIDs are preserved.
            var asset=UnityEngine.Object.Instantiate(PlayerInput(source).actions);R.Set(generated,"<asset>k__BackingField",asset);
            foreach(var f in generated.GetType().GetFields(R.All)) {
                if(f.FieldType==typeof(InputActionMap)&&f.Name.StartsWith("m_"))f.SetValue(generated,asset.FindActionMap(f.Name.Substring(2),false));
                if(f.FieldType==typeof(InputAction)&&f.Name.StartsWith("m_")){foreach(var map in asset.actionMaps.OrderByDescending(m=>m.name.Length)){string prefix="m_"+new string(map.name.Where(c=>char.IsLetterOrDigit(c)||c=='_').ToArray())+"_";if(!f.Name.StartsWith(prefix))continue;string name=f.Name.Substring(prefix.Length);f.SetValue(generated,map.actions.FirstOrDefault(a=>new string(a.name.Where(c=>char.IsLetterOrDigit(c)||c=='_').ToArray())==name));break;}}
            }
            R.Set(owner,"<InputActions>k__BackingField",generated);
        }
        public static void InputModuleCreated(object owner) {
            var handler=Activator.CreateInstance(R.Type("Core.Common.StateHandler`1").MakeGenericType(typeof(bool)),new object[]{false,(Func<List<bool>,bool>)(list=>list.Any(v=>v))});R.Set(handler,"m_getValue",(Func<List<bool>,bool>)(list=>list.Any(v=>v)));R.Ensure(handler,"m_stack");R.Ensure(handler,"OnChanged");R.Set(handler,"<DefaultValue>k__BackingField",false);R.Set(handler,"<CachedValue>k__BackingField",false);R.Set(owner,"m_inputPauseOverrides",handler);
            BootFoundation.AddListener(R.Get(handler,"OnChanged"),(Action<bool>)(b=>InputPause(owner,b)));
            var data=Activator.CreateInstance(R.Type("Core.Player.PlayerInputSubManager+Data"));BootServices.Collections(data);R.Set(data,"Wrapper",Source(owner));R.Set(data,"m_moveVal",Vector2.zero);R.Set(data,"<LastMoveValue>k__BackingField",Vector2.zero);R.Set(owner,"Data",data);
        }
        public static void InputPause(object owner,object value) {bool blocked=(bool)value;R.Set(owner,"<IsBlocked>k__BackingField",blocked);var input=PlayerInput(Source(owner));if(blocked){input.DeactivateInput();ClearMove(R.Get(owner,"Data"));}else input.ActivateInput();}
        public static object PrimaryPlayer(object owner)=>Primary;
        public static object InputManagerComponent(object owner)=>R.Get(owner,"m_playerInputManager");
        public static object Actions(object owner)=>R.Get(owner,"m_actions");
        public static object InputModule(object owner)=>R.Get(owner,"m_inputModule");
        public static object CameraModule(object owner)=>R.Get(owner,"m_cameraModule");
        public static object GlyphModule(object owner)=>R.Get(owner,"m_glyphModule");
        public static object Identity(object owner)=>R.Get(owner,"m_identity");
        public static object Modules(object owner)=>R.Get(owner,"m_modules");
        public static object UIStack(object owner)=>R.Get(owner,"m_uiStack");
        public static object GetLocalWrapper(object owner,object id){var players=Dict(owner,"m_localPlayers");return players.Contains(id)?players[id]:null;}
        public static object GetWrapper(object owner,object id){var players=Dict(owner,"m_players");return players.Contains(id)?players[id]:null;}
        public static object LocalPlayers(object owner)=>R.Get(owner,"m_localPlayers");
        public static object PlayerDictionary(object owner)=>R.Get(owner,"m_players");
        public static object GetActionReference(object owner,object reference)=>((InputActionReference)reference)?.action is InputAction action?PlayerInput(owner).actions.FindAction(action.id):null;
        public static object GetActionGuid(object owner,object id)=>PlayerInput(owner).actions.FindAction((Guid)id);
        public static object ActionsGetAction(object owner,object action)=>action is InputAction a?PlayerInput(Source(owner)).actions.FindAction(a.id):null;
        public static void GenerateCompositeLookup(object owner) {
            var lookup=Dict(owner,"m_compositeBindingLookup");lookup.Clear();foreach(var map in PlayerInput(Primary).actions.actionMaps)foreach(var action in map.actions){Guid current=Guid.Empty;foreach(var binding in action.bindings){if(binding.isComposite){current=binding.id;lookup[current]=new List<Guid>();}else if(binding.isPartOfComposite&&current!=Guid.Empty)((IList)lookup[current]).Add(binding.id);else current=Guid.Empty;}}
        }
        public static void InputPostInit(object owner) {
            var type=R.Type("Core.Options.EOptionsKeys");var delegateType=typeof(Action<>).MakeGenericType(type);
            BootOptions.AddEventListener(Enum.Parse(type,"invert_ab"),MethodDelegate(owner,"EVENT_OnInvertAB",delegateType));BootOptions.AddEventListener(Enum.Parse(type,"clear_binds"),MethodDelegate(owner,"EVENT_OnResetBinds",delegateType));
        }
        public static void ApplyBindings(object owner){foreach(var wrapper in Dict(Players,"m_localPlayers").Values)ApplyPlayerBindings(owner,wrapper);}
        public static void ApplyPlayerBindings(object owner,object wrapper) {
            var parameters=Dict(BootOptions.Options(),"m_keyToParam");foreach(var p in parameters.Values) {
                if(!R.Type("Core.Options.ParamTypes.OptionParam_RebindBase").IsInstanceOfType(p))continue;
                var value=BootOptions.ParamValue(p) as string;if(string.IsNullOrEmpty(value))continue;
                var reference=p.GetType().GetProperties(R.All).FirstOrDefault(x=>x.PropertyType==typeof(InputActionReference))?.GetValue(p) as InputActionReference;
                if(reference==null)reference=p.GetType().GetFields(R.All).FirstOrDefault(x=>x.FieldType==typeof(InputActionReference))?.GetValue(p) as InputActionReference;
                if(reference==null)throw new InvalidOperationException("Rebinding option lacks its original action reference: "+R.Get(p,"Key"));
                var action=PlayerInput(wrapper).actions.FindAction(reference.action.id);if(action==null)throw new InvalidOperationException("Player action GUID not found for binding option");action.LoadBindingOverridesFromJson(value);
            }
        }
        public static void ApplyBinding(object owner,object json,object reference) {var action=((InputActionReference)reference)?.action;if(action!=null&&!string.IsNullOrEmpty((string)json))action.LoadBindingOverridesFromJson((string)json);}
        public static bool AddActionListener(object owner,object action,object callback,object flags,object enable) {
            var local=ActionsGetAction(owner,action) as InputAction;if(local==null||callback==null)return false;
            var map=Dict(owner,"m_callbacks");if(!map.Contains(local.id))map[local.id]=Activator.CreateInstance(map.GetType().GetGenericArguments()[1]);var list=(IList)map[local.id];
            if(list.Cast<object>().Any(x=>Equals(R.Get(x,"Callback"),callback)&&Equals(R.Get(x,"TypeFlags"),flags)))return false;
            var entry=Activator.CreateInstance(list.GetType().GetGenericArguments()[0]);R.Set(entry,"Callback",callback);R.Set(entry,"TypeFlags",flags);list.Add(entry);if((bool)enable)local.Enable();return true;
        }
        public static void RemoveActionListener(object owner,object action,object callback,object flags,object disable) {
            var local=ActionsGetAction(owner,action) as InputAction;if(local==null)return;var map=Dict(owner,"m_callbacks");if(!map.Contains(local.id))return;var list=(IList)map[local.id];
            for(int i=list.Count-1;i>=0;i--)if(Equals(R.Get(list[i],"Callback"),callback)&&Equals(R.Get(list[i],"TypeFlags"),flags))list.RemoveAt(i);if(list.Count==0&&(bool)disable)local.Disable();
        }
        public static void Dispatch(object owner,object value) {
            var context=(InputAction.CallbackContext)value;var input=R.Get(Source(owner),"m_inputModule");if(R.Flag(input,"<IsBlocked>k__BackingField"))return;var data=R.Get(input,"Data");if(ControlBlocked(data,context))return;
            var callbacks=Dict(owner,"m_callbacks");if(context.action==null||!callbacks.Contains(context.action.id))return;
            foreach(var entry in ((IList)callbacks[context.action.id]).Cast<object>().ToArray())if(IsEvent(entry,context)&&((Delegate)R.Get(entry,"Callback")).DynamicInvoke(context) is bool handled&&handled){BlockControl(data,context);break;}
        }
        public static bool IsEvent(object owner,object value){var c=(InputAction.CallbackContext)value;uint f=Convert.ToUInt32(R.Get(owner,"TypeFlags"));return f==0||(c.started&&(f&2)!=0)||(c.performed&&(f&4)!=0)||(c.canceled&&(f&8)!=0);}
        public static void EnableMap(object owner,object id)=>PlayerInput(Source(owner)).actions.FindActionMap((Guid)id).Enable();
        public static void DisableMap(object owner,object id)=>PlayerInput(Source(owner)).actions.FindActionMap((Guid)id).Disable();
        public static void SubManagerInit(object owner)=>R.Set(R.Type("Core.Player.PlayerInputSubManager"),"Instance",owner);
        public static object GetInputData(object owner,object id){var wrapper=GetLocalWrapper(Players,id);return wrapper==null?null:R.Get(R.Get(wrapper,"m_inputModule"),"Data");}
        public static void SetMove(object owner,object value) {var v=(Vector2)value;if(Convert.ToSingle(R.Get(owner,"<MoveBlocked>k__BackingField"))>0){ClearMove(owner);return;}R.Set(owner,"m_moveVal",v);if(v!=Vector2.zero)R.Set(owner,"<LastMoveValue>k__BackingField",v);}
        public static void ClearMove(object owner)=>R.Set(owner,"m_moveVal",Vector2.zero);
        public static object MoveValue(object owner)=>R.Get(owner,"m_moveVal");
        public static void BlockMovement(object owner,object duration)=>R.Set(owner,"<MoveBlocked>k__BackingField",duration);
        public static bool ControlBlocked(object owner,object value) {var c=(InputAction.CallbackContext)value;var control=R.Get(owner,"m_blockedControl");if(control==null)return false;if(!ReferenceEquals(control,c.control))return false;if(c.time-Convert.ToDouble(R.Get(owner,"m_blockedTime"))<.25)return true;R.Set(owner,"m_blockedControl",null);return false;}
        public static void BlockControl(object owner,object value){var c=(InputAction.CallbackContext)value;BlockControlAt(owner,c.control,c.time);}
        public static void BlockControlAt(object owner,object control,object time){R.Set(owner,"m_blockedControl",control);R.Set(owner,"m_blockedTime",time);}
        public static object SetPlayerComponent(object owner,object localId,object component) {R.Set(component,"PlayerName",string.Empty);R.Set(component,"UniqueOffset",Convert.ToInt32(localId));R.Set(component,"UniqueId",SystemInfo.deviceUniqueIdentifier);R.Set(component,"Type",Enum.ToObject(R.Field(component.GetType(),"Type").FieldType,2));R.Set(component,"ExtraIdInformation",string.Empty);return component;}
        public static string SerializationFilename(object component)=>string.Format("{0}_{1}_{2}",R.Get(component,"UniqueId"),R.Get(component,"ExtraIdInformation"),R.Get(component,"UniqueOffset"));
        public static void IdentityFromLocal(object owner,object id){var component=Activator.CreateInstance(R.Type("Core.Actors.Types.PlayerActorType+Component"));SetPlayerComponent(null,id,component);R.Set(owner,"m_serializationFilename",SerializationFilename(component));}
    }
}
