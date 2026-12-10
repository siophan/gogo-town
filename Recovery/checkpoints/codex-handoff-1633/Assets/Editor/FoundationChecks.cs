using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.LowLevel;
using GGT.Recovery;
public static class FoundationChecks
{
    const BindingFlags S = BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    public static void Run()
    {
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Recovery/foundation-checks.txt"));
        var oldLoop=PlayerLoop.GetCurrentPlayerLoop();
        try {
            var dispatcher=Type.GetType("UnityMainThreadDispatcher, DWC.Core",true);
            dispatcher.GetMethod("Init",S).Invoke(null,null);
            var cb=Activator.CreateInstance(Type.GetType("Core.Utils.Callback, DWC.Core",true));
            var t=cb.GetType(); var order=new List<int>();
            Action second=()=>order.Add(2);Action first=()=>order.Add(1);
            t.GetMethod("AddListener").Invoke(cb,new object[]{second});
            t.GetMethod("AddListenerInsert").Invoke(cb,new object[]{first});
            t.GetMethod("Invoke").Invoke(cb,null);
            if(string.Join(",",order)!="1,2")throw new Exception("Callback order failed");
            if(!(bool)t.GetMethod("RemoveListener").Invoke(cb,new object[]{first}))throw new Exception("Remove failed");
            if((int)t.GetProperty("ListenerCount").GetValue(cb)!=1)throw new Exception("Count failed");
            var copy=new List<Action>();if(!(bool)t.GetMethod("GetListenersCopy",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(cb,new object[]{copy})||copy.Count!=1)throw new Exception("Copy failed");
            int workerResult=0;
            var worker=new Thread(()=>dispatcher.GetMethod("Enqueue",S).Invoke(null,new object[]{(Action)(()=>workerResult=Thread.CurrentThread.ManagedThreadId)}));
            worker.Start();worker.Join();if(workerResult!=0)throw new Exception("Worker action ran off main thread");
            dispatcher.GetMethod("OnUpdate",S).Invoke(null,null);
            if(workerResult!=Thread.CurrentThread.ManagedThreadId)throw new Exception("Queued action not dispatched");
            var loopType=Type.GetType("CustomPlayerLoopSystem, DWC.Core",true);
            loopType.GetMethod("InjectCustomLoop",S).Invoke(null,null);loopType.GetMethod("InjectCustomLoop",S).Invoke(null,null);
            var current=PlayerLoop.GetCurrentPlayerLoop();
            int Count(PlayerLoopSystem node, string name){int n=node.type?.FullName==name?1:0;if(node.subSystemList!=null)foreach(var child in node.subSystemList)n+=Count(child,name);return n;}
            if(Count(current,"CustomPlayerLoopSystem+BeforeEverything")!=1||Count(current,"CustomPlayerLoopSystem+PostLateUpdate")!=1)throw new Exception("PlayerLoop duplicate/missing callback");
            File.WriteAllText(path,"PASS: callback order, remove/count/copy, worker-to-main dispatch, idempotent PlayerLoop insertion.\n");
        }catch(Exception e){File.WriteAllText(path,"FAIL: "+e);throw;}
        finally {PlayerLoop.SetPlayerLoop(oldLoop);}
    }
}
