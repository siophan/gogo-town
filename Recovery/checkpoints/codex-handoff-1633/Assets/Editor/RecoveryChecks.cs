using System;
using System.IO;
using System.Reflection;
using System.Threading;
using UnityEditor;
using UnityEngine;
using GGT.Recovery;
public static class RecoveryChecks {
    public static void Extended() {
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Recovery/extended-checks.txt"));
        try {
            BootFoundation.DispatcherInit();
            var type=Type.GetType("Core.Utils.Callback`2, DWC.Core",true).MakeGenericType(typeof(int),typeof(string));
            var callback=Activator.CreateInstance(type);int called=0,thread=0;string text=null;Action<int,string> listener=(n,s)=>{called+=n;text=s;thread=Thread.CurrentThread.ManagedThreadId;};
            type.GetMethod("AddListener").Invoke(callback,new object[]{listener});Exception failure=null;
            var worker=new Thread(()=>{try{type.GetMethod("Invoke").Invoke(callback,new object[]{7,"queued"});}catch(Exception e){failure=e;}});worker.Start();worker.Join();
            if(failure!=null)throw failure;if(called!=0)throw new Exception("Generic callback executed outside main thread");
            BootFoundation.DispatcherUpdate();if(called!=7||text!="queued"||thread!=Thread.CurrentThread.ManagedThreadId)throw new Exception("Generic callback arguments/thread were not preserved");
            var collection=AssetDatabase.LoadMainAssetAtPath("Assets/MonoBehaviour/OptionsCollection.asset");BootOptions.Init(collection);
            var key=Enum.Parse(Type.GetType("Core.Options.EOptionsKeys, DWC.Core",true),"lodquality");var options=BootOptions.Options();int old=(int)BootOptions.GetOption(options,key,2),value=old==0?1:0,changes=0;
            BootOptions.Listen(key,_=>changes++);
            if(!BootOptions.SetOption(options,key,value)||BootOptions.SetOption(options,key,value))throw new Exception("Option change detection failed");
            if(changes!=0)throw new Exception("Option key callback fired before commit");BootOptions.TriggerChanges(options);BootOptions.TriggerChanges(options);
            if(changes!=1||(int)BootOptions.GetOption(options,key,-1)!=value)throw new Exception("Option callback batching/readback failed");
            BootOptions.SetOption(options,key,old);BootOptions.TriggerChanges(options);
            File.WriteAllText(path,"PASS: generic callback boxes value/reference arguments and dispatches on the main thread; options detect changes, batch notifications, and clear pending keys.\n");
        }catch(Exception e){File.WriteAllText(path,"FAIL: "+e);throw;}
    }
}
