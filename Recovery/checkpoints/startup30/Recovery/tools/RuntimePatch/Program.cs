using Mono.Cecil;
using Mono.Cecil.Cil;
var resolver=new DefaultAssemblyResolver();resolver.AddSearchDirectory("AuxiliaryFiles/GameAssemblies");resolver.AddSearchDirectory("ExportedProject/Library/ScriptAssemblies");
var a=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters{AssemblyResolver=resolver});var mod=a.MainModule;
var helper=AssemblyDefinition.ReadAssembly(args[1]);var ht=helper.MainModule.GetType("GGT.Recovery.BootFoundation");
var mapping=new (string type,string method,string helper)[]{
("UnityMainThreadDispatcher","Init","DispatcherInit"),("UnityMainThreadDispatcher","OnUpdate","DispatcherUpdate"),("UnityMainThreadDispatcher","Enqueue","Enqueue"),("UnityMainThreadDispatcher","Subscribe","Subscribe"),("UnityMainThreadDispatcher","IsMainThread","IsMainThread"),
("CustomPlayerLoopSystem","InjectCustomLoop","InjectLoop"),("CustomPlayerLoopSystem","RunBeforeEverything","BeforeEverything"),("CustomPlayerLoopSystem","RunPostLate","PostLate"),
("Core.Utils.CallbackBase`1","get_ListenerCount","ListenerCount"),("Core.Utils.CallbackBase`1","GetListenersCopy","CopyListeners"),("Core.Utils.CallbackBase`1","AddListenerInsert","InsertListener"),("Core.Utils.CallbackBase`1","AddListener","AddListener"),("Core.Utils.CallbackBase`1","SetListener","SetListener"),("Core.Utils.CallbackBase`1","Clear","ClearListeners"),("Core.Utils.CallbackBase`1","RemoveListener","RemoveListener"),("Core.Utils.Callback","Invoke","InvokeCallback")};
foreach(var (type,name,hname) in mapping){
 var t=mod.GetType(type);var m=t.Methods.Single(m=>m.Name==name);var h=ht.Methods.Single(m=>m.Name==hname);
 m.Body=new MethodBody(m);var il=m.Body.GetILProcessor();
 if(m.HasThis)il.Emit(OpCodes.Ldarg_0);
 foreach(var p in m.Parameters){il.Emit(OpCodes.Ldarg,p);if(p.ParameterType.IsGenericParameter||p.ParameterType.IsValueType)il.Emit(OpCodes.Box,p.ParameterType);}
 il.Emit(OpCodes.Call,mod.ImportReference(h));il.Emit(OpCodes.Ret);Console.WriteLine("RESTORED "+m.FullName+" => "+h.FullName);
}
var managers=helper.MainModule.GetType("GGT.Recovery.BootManagers");
var managerMapping=new (string type,string method,string helper)[]{
("Core.Managers.MonoManager","AddModule","AddModule"),("Core.Managers.MonoManager","Awake","ManagerAwake"),("Core.Managers.MonoManager","Init","ManagerInit"),
("Core.Managers.SingletonManager`1","InitInternal","BindSingleton"),("Core.Managers.SingletonManager`1","BindThisInstance","BindSingleton"),
("Core.Managers.Common.GameManager","InitInternal","GameManagerInit"),
("Core.States.MonoStateMachine","Init","MachineInit"),("Core.States.MonoStateMachine","RunFirstState","RunFirstState"),("Core.States.MonoStateMachine","SwitchState","SwitchState"),
("Core.States.MonoState","Init","StateInit"),("Core.States.MonoState","EnterState","EnterState"),("Core.States.MonoState","ExitState","ExitState")};
foreach(var (type,name,hname) in managerMapping){
 var m=mod.GetType(type).Methods.Single(m=>m.Name==name);var h=managers.Methods.Single(m=>m.Name==hname);
 m.Body=new MethodBody(m);var il=m.Body.GetILProcessor();il.Emit(OpCodes.Ldarg_0);
 foreach(var p in m.Parameters)il.Emit(OpCodes.Ldarg,p);
 il.Emit(OpCodes.Call,mod.ImportReference(h));il.Emit(OpCodes.Ret);Console.WriteLine("STARTUP ORCHESTRATION "+m.FullName+" => "+h.FullName);
}
var singleton=mod.GetType("Core.Managers.SingletonManager`1");
var host=new GenericInstanceType(singleton);host.GenericArguments.Add(singleton.GenericParameters[0]);
var field=singleton.Fields.Single(f=>f.Name=="s_instance");var fieldRef=new FieldReference(field.Name,field.FieldType,host);
var getter=singleton.Methods.Single(m=>m.Name=="get_Instance");getter.Body=new MethodBody(getter);
var gi=getter.Body.GetILProcessor();gi.Emit(OpCodes.Ldsfld,fieldRef);gi.Emit(OpCodes.Ret);
var setter=singleton.Methods.Single(m=>m.Name=="set_Instance");setter.Body=new MethodBody(setter);
var si=setter.Body.GetILProcessor();si.Emit(OpCodes.Ldsfld,fieldRef);si.Emit(OpCodes.Box,singleton.GenericParameters[0]);
si.Emit(OpCodes.Ldarg_0);si.Emit(OpCodes.Box,singleton.GenericParameters[0]);
si.Emit(OpCodes.Call,mod.ImportReference(managers.Methods.Single(m=>m.Name=="CheckSingletonAssignment")));
si.Emit(OpCodes.Ldarg_0);si.Emit(OpCodes.Stsfld,fieldRef);si.Emit(OpCodes.Ret);
Console.WriteLine("RESTORED SingletonManager<T>.Instance get/set with duplicate-instance diagnostic");
var ui=mod.ImportReference(helper.MainModule.GetType("UnityEngine.EventSystems.IPlayerOwnedUIBehaviour"));
foreach(var r in mod.GetTypeReferences().Where(r=>r.FullName==ui.FullName))r.Scope=ui.Scope;
a.Write(args[2]);
