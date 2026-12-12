using System;
using System.Collections;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.LowLevel;
namespace GGT.Recovery
{
    // Managed reconstructions of the native callback and main-thread dispatch primitives.
    // Reflection keeps this assembly independent of the recovered DWC.Core metadata.
    public static class BootFoundation
    {
        const BindingFlags All = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        static Type Core(string name) => Type.GetType(name+", DWC.Core",true);
        static FieldInfo Field(Type t,string name)
        { for(;t!=null;t=t.BaseType) { var f=t.GetField(name,All|BindingFlags.DeclaredOnly); if(f!=null)return f; } throw new MissingFieldException(name); }
        static IList List(object callback,bool create)
        {
            var field=Field(callback.GetType(),"m_listeners");
            var list=(IList)field.GetValue(callback);
            if(list==null && create) { list=(IList)Activator.CreateInstance(field.FieldType);field.SetValue(callback,list); }
            return list;
        }
        public static int ListenerCount(object callback) => List(callback,false)?.Count ?? 0;
        public static void AddListener(object callback,object listener) => List(callback,true).Add(listener);
        public static void InsertListener(object callback,object listener) => List(callback,true).Insert(0,listener);
        public static void SetListener(object callback, object listener)
        {
            List(callback, false)?.Clear();
            if (listener != null) List(callback, true).Add(listener);
        }
        public static void ClearListeners(object callback) => List(callback,false)?.Clear();
        public static bool RemoveListener(object callback,object listener)
        { var list=List(callback,false); if(list==null||!list.Contains(listener))return false;list.Remove(listener);return true; }
        public static bool CopyListeners(object callback,object destination)
        { var list=List(callback,false);if(list==null)return false;foreach(var item in list)((IList)destination).Add(item);return true; }
        public static void InvokeCallback(object callback)
        {
            var list=List(callback,false); if(list==null)return;
            // Native Invoke copies listeners and dispatches the snapshot to the Unity thread.
            var snapshot=new Action[list.Count];list.CopyTo(snapshot,0);
            Enqueue(()=>{foreach(var listener in snapshot)listener();});
        }
        static void InvokeArgs(object callback,params object[] args) {
            var list=List(callback,false);if(list==null)return;var snapshot=new Delegate[list.Count];list.CopyTo(snapshot,0);
            // Generic native callbacks invoke directly on the main thread. The non-generic
            // Callback follows Enqueue instead and deliberately keeps its separate behavior.
            Action invoke=()=>{foreach(var listener in snapshot) {
                try { listener.DynamicInvoke(args); }
                catch(TargetInvocationException e) when(e.InnerException!=null) {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                    throw;
                }
            }};
            if(IsMainThread()) invoke(); else Enqueue(invoke);
        }
        public static void Invoke1(object callback,object a0)=>InvokeArgs(callback,a0);
        public static void Invoke2(object callback,object a0,object a1)=>InvokeArgs(callback,a0,a1);
        public static void Invoke3(object callback,object a0,object a1,object a2)=>InvokeArgs(callback,a0,a1,a2);
        public static void Invoke4(object callback,object a0,object a1,object a2,object a3)=>InvokeArgs(callback,a0,a1,a2,a3);
        public static void Invoke5(object callback,object a0,object a1,object a2,object a3,object a4)=>InvokeArgs(callback,a0,a1,a2,a3,a4);
        static object StaticObject(Type type,string name)
        { var f=Field(type,name);var value=f.GetValue(null);if(value==null){value=Activator.CreateInstance(f.FieldType);f.SetValue(null,value);}return value; }
        public static void DispatcherInit()
        {
            var dispatcher=Core("UnityMainThreadDispatcher");
            Field(dispatcher,"m_mainThreadId").SetValue(null,Thread.CurrentThread.ManagedThreadId);
            StaticObject(dispatcher,"m_executionQueue"); StaticObject(dispatcher,"m_subscribers");
            var callback=StaticObject(Core("CustomPlayerLoopSystem"),"OnBeforeEverythingUpdate");
            var action=(Action)Delegate.CreateDelegate(typeof(Action),dispatcher.GetMethod("OnUpdate",All));
            // Re-entry can occur when Unity skips domain reload; install one subscription per session.
            var listeners=List(callback,true);if(!listeners.Contains(action))listeners.Add(action);
        }
        public static bool IsMainThread() => Thread.CurrentThread.ManagedThreadId==(int)Field(Core("UnityMainThreadDispatcher"),"m_mainThreadId").GetValue(null);
        public static void Enqueue(Action action)
        {
            if(IsMainThread()) { try{action();}catch(Exception e){Debug.LogException(e);} return; }
            var queue=StaticObject(Core("UnityMainThreadDispatcher"),"m_executionQueue");
            queue.GetType().GetMethod("Enqueue").Invoke(queue,new object[]{action});
        }
        public static void Subscribe(object subscriber)
        { var queue=StaticObject(Core("UnityMainThreadDispatcher"),"m_subscribers");queue.GetType().GetMethod("Enqueue").Invoke(queue,new[]{subscriber}); }
        public static void DispatcherUpdate()
        {
            // Original first processes component changes, then queued actions and subscribers.
            Core("Core.Actors.ComponentManagerEvents").GetMethod("ProcessPendingChanges",All).Invoke(null,null);
            var dispatcher=Core("UnityMainThreadDispatcher");
            Drain(StaticObject(dispatcher,"m_executionQueue"),x=>((Action)x)());
            Drain(StaticObject(dispatcher,"m_subscribers"),x=>Core("IThreadDispatchSubscriber").GetMethod("Process").Invoke(x,null));
        }
        static void Drain(object queue,Action<object> apply)
        {
            var method=queue.GetType().GetMethod("TryDequeue");var args=new object[]{null};
            while((bool)method.Invoke(queue,args))try{apply(args[0]);}catch(Exception e){Debug.LogException(e.InnerException??e);}
        }
        // The two systems stay in the player loop after Play stops, and the Editor keeps ticking the player loop
        // in edit mode: without the isPlaying check, work the game queued during Play ran in edit mode (an NPC
        // visual was instantiated into the open scene). In a player build isPlaying is always true.
        public static void BeforeEverything() { if(!Application.isPlaying)return; var cb=Field(Core("CustomPlayerLoopSystem"),"OnBeforeEverythingUpdate").GetValue(null);if(cb!=null)InvokeCallback(cb); }
        public static void PostLate() { if(!Application.isPlaying)return; var cb=Field(Core("CustomPlayerLoopSystem"),"OnPostLateUpdate").GetValue(null);if(cb!=null)InvokeCallback(cb); }
        public static void InjectLoop()
        {
            StaticObject(Core("CustomPlayerLoopSystem"),"OnBeforeEverythingUpdate");
            StaticObject(Core("CustomPlayerLoopSystem"),"OnPostLateUpdate");
            var loop=PlayerLoop.GetCurrentPlayerLoop();
            var earlyType=Core("CustomPlayerLoopSystem+BeforeEverything");var lateType=Core("CustomPlayerLoopSystem+PostLateUpdate");
            InsertAtBeginning(ref loop,typeof(UnityEngine.PlayerLoop.PreUpdate),new PlayerLoopSystem{type=earlyType,updateDelegate=BeforeEverything});
            InsertAtBeginning(ref loop,typeof(UnityEngine.PlayerLoop.PostLateUpdate),new PlayerLoopSystem{type=lateType,updateDelegate=PostLate});
            PlayerLoop.SetPlayerLoop(loop);
        }
        static bool InsertAtBeginning(ref PlayerLoopSystem parent,Type anchor,PlayerLoopSystem item)
        {
            var children=parent.subSystemList ?? Array.Empty<PlayerLoopSystem>();
            if(parent.type==anchor) {
                foreach(var child in children)if(child.type==item.type)return true;
                var result=new PlayerLoopSystem[children.Length+1];result[0]=item;
                Array.Copy(children,0,result,1,children.Length);parent.subSystemList=result;return true;
            }
            for(int i=0;i<children.Length;i++)if(InsertAtBeginning(ref children[i],anchor,item)){parent.subSystemList=children;return true;}
            return false;
        }
    }
}
