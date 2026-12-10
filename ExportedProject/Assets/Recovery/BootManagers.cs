using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using Unity.Profiling;
namespace GGT.Recovery
{
    // Startup orchestration reconstructed from the original native GameManager/MonoStateMachine.
    // Manager-specific internals and platform startup remain original stubs; report them rather than synthesize game data.
    public static class BootManagers
    {
        const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        static Type Core(string n)=>Type.GetType(n+", DWC.Core",true);
        static FieldInfo Field(Type t,string n){for(;t!=null;t=t.BaseType){var f=t.GetField(n,All|BindingFlags.DeclaredOnly);if(f!=null)return f;}throw new MissingFieldException(n);}
        static object Get(object o,string n)=>Field(o.GetType(),n).GetValue(o);
        static void Set(object o,string n,object v)=>Field(o.GetType(),n).SetValue(o,v);
        static MethodInfo Method(object o,string n,int count)=>o.GetType().GetMethods(All).First(m=>m.Name==n&&!m.IsGenericMethod&&m.GetParameters().Length==count);
        static object Call(object o,string n,params object[] args)=>Method(o,n,args.Length).Invoke(o,args);
        static object Ensure(object o,string n){var f=Field(o.GetType(),n);var v=f.GetValue(o);if(v==null){v=Activator.CreateInstance(f.FieldType);f.SetValue(o,v);}return v;}
        public static void ManagerAwake(object owner){if((bool)Get(owner,"m_autoInit"))ManagerInit(owner);}
        public static void ManagerInit(object owner)
        {
            Ensure(owner,"m_modules");Ensure(owner,"m_profileMarkersDoUpdates");Ensure(owner,"m_profileMarkersDoLateUpdates");Ensure(owner,"m_profileMarkersDoUnscaledUpdates");
            Call(owner,"InitInternal");
            if(Get(owner,"m_subManagers") is IEnumerable subs)foreach(var item in subs)Call(owner,"AddModule",item);
            Call(owner,"AddModulesInternal");
            foreach(var item in (IList)Get(owner,"m_modules"))Core("Core.Managers.IManager").GetMethod("Init").Invoke(item,null);
        }
        public static void BindSingleton(object owner)
        {
            for(var t=owner.GetType();t!=null;t=t.BaseType)
                if(t.IsGenericType && t.GetGenericTypeDefinition().FullName=="Core.Managers.SingletonManager`1") { t.GetProperty("Instance",All|BindingFlags.DeclaredOnly).SetValue(null,owner);return; }
        }
        public static void BindSingletonIfUnbound(object owner)
        {
            for(var t=owner.GetType();t!=null;t=t.BaseType)
                if(t.IsGenericType && t.GetGenericTypeDefinition().FullName=="Core.Managers.SingletonManager`1") {
                    var p=t.GetProperty("Instance",All|BindingFlags.DeclaredOnly);
                    if(p.GetValue(null)==null)p.SetValue(null,owner);
                    return;
                }
        }
        public static void CheckSingletonAssignment(object oldValue,object newValue)
        {
            if(oldValue!=null && newValue!=null && !ReferenceEquals(oldValue,newValue))Debug.LogError("Trying to set an instance of "+oldValue.GetType().Name+" when an instance has already been set");
        }
        public static void AddModule(object owner,object module)
        {
            ((IList)Ensure(owner,"m_modules")).Add(module);
            ((IList)Ensure(owner,"m_profileMarkersDoUpdates")).Add(new ProfilerMarker("DoUpdate MODULE "+module));
            ((IList)Ensure(owner,"m_profileMarkersDoLateUpdates")).Add(new ProfilerMarker("DoLateUpdate MODULE "+module));
            ((IList)Ensure(owner,"m_profileMarkersDoUnscaledUpdates")).Add(new ProfilerMarker("DoUnscaledUpdate MODULE "+module));
        }
        public static void GameManagerInit(object owner)
        {
            Application.quitting += (Action)Delegate.CreateDelegate(typeof(Action), owner, Method(owner, "EVENT_OnQuitting", 0));
            var mono=(MonoBehaviour)owner;BindSingleton(owner);
            var session=Guid.NewGuid();Set(owner,"m_sessionId",session);
            // Editor recovery session identity; the original Rando implementation is still unimplemented.
            Set(owner,"m_sessionInstanceID",session.GetHashCode());
            var time=mono.GetComponent(Core("Core.Managers.Common.TimeManager"));Set(owner,"m_timeManager",time);
            var machine=mono.GetComponent(Core("Core.States.MonoStateMachine"));Set(owner,"<StateMachine>k__BackingField",machine);
            var managers=(IList)Ensure(owner,"m_managers");managers.Clear();if(time!=null)managers.Add(time);
            var container=(Transform)Get(owner,"m_managerContainer");
            foreach(Transform child in container){var m=child.GetComponent(Core("Core.Managers.MonoManager"));if(m!=null&&m!=mono)managers.Add(m);}
            if(Get(owner,"m_managerPrefabs") is IEnumerable prefabs)foreach(Component prefab in prefabs)managers.Add(UnityEngine.Object.Instantiate(prefab,container,true));
            int unresolved=0;
            foreach(var manager in managers) {
                var code=Method(manager,"InitInternal",0).GetMethodBody()?.GetILAsByteArray();
                if(code!=null&&code.Length==1&&code[0]==0x2a)unresolved++;
                Call(manager,"Init");
                // A manager whose InitInternal is still a placeholder never reaches SingletonManager<T>.InitInternal:
                // bind it here so Instance is valid for restored code that runs during boot.
                BindSingletonIfUnbound(manager);
            }
            MachineInit(machine);RunFirstState(machine);

            Debug.Log("[Recovery] GameManager orchestration reached first state; managers="+managers.Count+", ret-only InitInternal="+unresolved);
            var preload=Call(owner,"DoPreload") as IEnumerator;
            if(preload==null)Debug.LogError("[Recovery] BOOT BLOCKED: MonoManager.DoPreload returns null; resource/UI/game-data preload has not been recovered.");
            else mono.StartCoroutine(preload);
        }
        public static void MachineInit(object owner)
        {
            var states=(IDictionary)Ensure(owner,"m_states");states.Clear();
            Ensure(owner,"OnStateChanged");
            var container=(Transform)Get(owner,"m_stateContainer");
            var stateType=Core("Core.States.IState");
            foreach(var state in container.GetComponentsInChildren<Component>().Where(c=>c!=null&&stateType.IsInstanceOfType(c)))states.Add(state.GetType(),state);
            foreach(var state in states.Values)stateType.GetMethod("Init").Invoke(state,new[]{owner});
        }
        public static void RunFirstState(object owner){var first=Get(owner,"m_firstState");if(first!=null)SwitchState(owner,null,first);}
        public static void StateInit(object owner,object parent)=>Set(owner,"<Parent>k__BackingField",parent);
        public static void EnterState(object owner,object previous)
        {
            var method=Method(owner,"OnEnterState",1);var code=method.GetMethodBody()?.GetILAsByteArray();
            // Native GameState_Cinematic inherits the intentionally empty MonoState hook.
            // Exact evidence is frozen in cinematic-empty-hook-evidence; other ret-only hooks remain diagnostic.
            var parameters=method.GetParameters();
            bool nativeEmptyCinematicHook=owner.GetType()==Core("Core.States.GameState_Cinematic")
                && method.DeclaringType==Core("Core.States.MonoState") && method.Name=="OnEnterState"
                && method.ReturnType==typeof(void) && parameters.Length==1
                && parameters[0].ParameterType==Core("Core.States.IState");
            if(code!=null&&code.Length==1&&code[0]==0x2a&&!nativeEmptyCinematicHook)
                Debug.LogError("[Recovery] STATE BLOCKED: "+owner.GetType().FullName+".OnEnterState is still a native-code placeholder.");
            method.Invoke(owner,new[]{previous});
        }
        public static void ExitState(object owner,object next)=>Call(owner,"OnExitState",next);
        public static void SwitchState(object owner,object previous,object next)
        {
            var stateType=Core("Core.States.IState");
            if(previous!=null)stateType.GetMethod("ExitState").Invoke(previous,new[]{next});
            Set(owner,"<CurrentState>k__BackingField",next);if(next==null)return;
            object[] args={previous,null};
            if((bool)stateType.GetMethod("ShouldRedirectState").Invoke(next,args))next=args[1];
            Set(owner,"<CurrentState>k__BackingField",next);Set(owner,"m_stateEnterTime",InputState.currentTime);
            stateType.GetMethod("EnterState").Invoke(next,new[]{previous});
            // Original UI OnStateChange and generic callback are still placeholders; do not claim UI readiness.
        }
    }
}
