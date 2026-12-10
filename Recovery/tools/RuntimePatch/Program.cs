using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.Json;
var patchedMethods=new Dictionary<string,string>();
var resolver=new DefaultAssemblyResolver();resolver.AddSearchDirectory("AuxiliaryFiles/GameAssemblies");resolver.AddSearchDirectory("ExportedProject/Library/ScriptAssemblies");
var a=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters{AssemblyResolver=resolver});var mod=a.MainModule;
var pub=Typed.Publicize(mod);Console.WriteLine($"PUBLICIZE types={pub.types} methods={pub.methods} fields={pub.fields} nonSerializedAdded={pub.nonSerialized}");
Console.WriteLine("BACKING FIELD ACCESSORS "+Typed.AddBackingFieldAccessors(mod));
Console.WriteLine("BASE CALL THUNKS "+Typed.AddBaseCallThunks(mod));
// Stage A of the two-stage build: emit the publicized assembly only, so GGT.Recovery can compile against it.
if(args[1]=="--publicize-only"){
 // same IPlayerOwnedUIBehaviour redirect the full patch applies (the type lives in GGT.Recovery)
 var recRef=mod.AssemblyReferences.FirstOrDefault(r=>r.Name=="GGT.Recovery")??new AssemblyNameReference("GGT.Recovery",new Version(0,0,0,0));
 if(!mod.AssemblyReferences.Contains(recRef))mod.AssemblyReferences.Add(recRef);
 foreach(var r in mod.GetTypeReferences().Where(r=>r.FullName=="UnityEngine.EventSystems.IPlayerOwnedUIBehaviour"))r.Scope=recRef;
 a.Write(args[2]);Console.WriteLine("PUBLICIZE-ONLY written "+args[2]);return;}
var helper=AssemblyDefinition.ReadAssembly(args[1]);var ht=helper.MainModule.GetType("GGT.Recovery.BootFoundation");
var mapping=new (string type,string method,string helper)[]{
("UnityMainThreadDispatcher","Init","DispatcherInit"),("UnityMainThreadDispatcher","OnUpdate","DispatcherUpdate"),("UnityMainThreadDispatcher","Enqueue","Enqueue"),("UnityMainThreadDispatcher","Subscribe","Subscribe"),("UnityMainThreadDispatcher","IsMainThread","IsMainThread"),
("CustomPlayerLoopSystem","InjectCustomLoop","InjectLoop"),("CustomPlayerLoopSystem","RunBeforeEverything","BeforeEverything"),("CustomPlayerLoopSystem","RunPostLate","PostLate"),
("Core.Utils.CallbackBase`1","get_ListenerCount","ListenerCount"),("Core.Utils.CallbackBase`1","GetListenersCopy","CopyListeners"),("Core.Utils.CallbackBase`1","AddListenerInsert","InsertListener"),("Core.Utils.CallbackBase`1","AddListener","AddListener"),("Core.Utils.CallbackBase`1","SetListener","SetListener"),("Core.Utils.CallbackBase`1","Clear","ClearListeners"),("Core.Utils.CallbackBase`1","RemoveListener","RemoveListener"),("Core.Utils.Callback","Invoke","InvokeCallback")};
foreach(var (type,name,hname) in mapping){
 var t=mod.GetType(type);var m=t.Methods.Single(m=>m.Name==name);var h=ht.Methods.Single(m=>m.Name==hname);
 m.Body=new MethodBody(m);var il=m.Body.GetILProcessor();
 if(m.HasThis){il.Emit(OpCodes.Ldarg_0);if(m.DeclaringType.IsValueType){il.Emit(OpCodes.Ldobj,m.DeclaringType);il.Emit(OpCodes.Box,m.DeclaringType);}}
 foreach(var p in m.Parameters){il.Emit(OpCodes.Ldarg,p);if(p.ParameterType.IsGenericParameter||p.ParameterType.IsValueType)il.Emit(OpCodes.Box,p.ParameterType);}
 il.Emit(OpCodes.Call,mod.ImportReference(h));il.Emit(OpCodes.Ret);patchedMethods[m.FullName]=h.FullName;Console.WriteLine("RESTORED "+m.FullName+" => "+h.FullName);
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
 il.Emit(OpCodes.Call,mod.ImportReference(h));il.Emit(OpCodes.Ret);patchedMethods[m.FullName]=h.FullName;Console.WriteLine("STARTUP ORCHESTRATION "+m.FullName+" => "+h.FullName);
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
patchedMethods[getter.FullName]="direct static field getter";patchedMethods[setter.FullName]="checked static field setter";
Console.WriteLine("RESTORED SingletonManager<T>.Instance get/set with duplicate-instance diagnostic");
// Stage 2: box value parameters and adapt object-returning reflection helpers explicitly.
void Patch(MethodDefinition m,TypeDefinition helperType,string helperName) {
 var h=helperType.Methods.Single(x=>x.Name==helperName);m.Body=new MethodBody(m);var il=m.Body.GetILProcessor();
 if(m.HasThis){il.Emit(OpCodes.Ldarg_0);if(m.DeclaringType.IsValueType){il.Emit(OpCodes.Ldobj,m.DeclaringType);il.Emit(OpCodes.Box,m.DeclaringType);}}
 foreach(var p in m.Parameters){il.Emit(OpCodes.Ldarg,p);if(p.ParameterType.IsGenericParameter||p.ParameterType.IsValueType)il.Emit(OpCodes.Box,p.ParameterType);}
 MethodReference call=mod.ImportReference(h);if(h.HasGenericParameters){var g=new GenericInstanceMethod(call);foreach(var gp in m.GenericParameters)g.GenericArguments.Add(gp);call=g;}
 il.Emit(OpCodes.Call,call);
 if(h.ReturnType.FullName=="System.Object"&&m.ReturnType.FullName!="System.Object")il.Emit(m.ReturnType.IsValueType||m.ReturnType.IsGenericParameter?OpCodes.Unbox_Any:OpCodes.Castclass,m.ReturnType);
 il.Emit(OpCodes.Ret);patchedMethods[m.FullName]=h.FullName;Console.WriteLine("STAGE2 "+m.FullName+" => "+helperName);
}
var options=helper.MainModule.GetType("GGT.Recovery.BootOptions");
foreach(var (name,target) in new[]{("Init","Init"),("Load","Load"),("get_Options","Options")})Patch(mod.GetType("Core.Options.GameOptions").Methods.Single(m=>m.Name==name),options,target);
var po=mod.GetType("Core.Options.PlatformOptions");
foreach(var m in po.Methods){var target=m.Name switch{"Init"=>"PlatformInit","Load"=>"PlatformLoad","SetDefault"=>"SetDefault","GetOption"=>"GetOption","LoadOption"=>"LoadOption","IsReadOnly"=>"ReadOnly",_=>null};if(target!=null)Patch(m,options,target);}
var param=mod.GetType("Core.Options.ParamTypes.OptionParam`1");
foreach(var (name,target) in new[]{("GetDefault","Default"),("IsHiddenInternal","IsHidden"),("IsReadOnly","IsReadOnlyParam")})Patch(param.Methods.Single(m=>m.Name==name),options,target);
foreach(var name in new[]{"OptionParam_Bool","OptionParam_Float","OptionParam_Int","OptionParam_IntLabels","OptionParam_RebindBase"}) {
 var type=mod.GetType("Core.Options.ParamTypes."+name);
 foreach(var m in type.Methods)if(m.Name=="StoreDefaultValue")Patch(m,options,"StoreDefault");else if(m.Name=="get_Value")Patch(m,options,"ParamValue");
}
foreach(var t in mod.GetTypes().Where(t=>t.Namespace=="Core.Options.ParamTypes"&&!t.IsInterface))t.IsSerializable=true;
var platform=helper.MainModule.GetType("GGT.Recovery.BootPlatform");
foreach(var (type,name,target) in new[]{
("Core.Platform.PlatformController","Init","Init"),("Core.Platform.PlatformController","GetPlatform","GetPlatform"),
("Core.Platform.PC.GenericPCPlatform","GetPrimaryPlayerInfo","PrimaryUser"),("Core.Platform.PC.GenericPCPlatform/UserInfo","get_Name","UserName"),
("Core.States.GameState_Init","OnEnterState","EnterInit"),("Core.States.GameState_Init","LoadScene","LoadScene")})Patch(mod.GetType(type).Methods.Single(m=>m.Name==name),platform,target);
var lazy=mod.GetType("Core.Managers.Singleton`1");var lazyGet=lazy.Methods.Single(m=>m.Name=="get_Instance");
var lazyHelper=new GenericInstanceMethod(mod.ImportReference(platform.Methods.Single(m=>m.Name=="Singleton")));lazyHelper.GenericArguments.Add(lazy.GenericParameters[0]);
lazyGet.Body=new MethodBody(lazyGet);var lazyIl=lazyGet.Body.GetILProcessor();lazyIl.Emit(OpCodes.Call,lazyHelper);lazyIl.Emit(OpCodes.Ret);patchedMethods[lazyGet.FullName]=lazyHelper.FullName;
var preload=helper.MainModule.GetType("GGT.Recovery.BootPreload");
Patch(mod.GetType("Core.Managers.MonoManager").Methods.Single(m=>m.Name=="DoPreload"),preload,"Manager");
Patch(mod.GetType("Core.Managers.MonoManager").Methods.Single(m=>m.Name=="DoPreloadInternal"),preload,"Empty");
Patch(mod.GetType("Core.Managers.Common.GameManager").Methods.Single(m=>m.Name=="DoPreloadInternal"),preload,"GameManager");
var assets=helper.MainModule.GetType("GGT.Recovery.BootAssets");
var uid=mod.GetType("Core.Utils.UID");
foreach(var m in uid.Methods){var target=m.Name switch{"Equals"=>"UidEquals","op_Equality"=>"UidEquals","op_Inequality"=>"UidNotEquals","op_LessThan"=>"UidLess","op_GreaterThan"=>"UidGreater","IsValid"=>"UidValid","GetHashCode"=>"UidHash","CompareTo"=>"UidCompare",_=>null};if(m.Name=="Equals"&&m.Parameters[0].ParameterType.FullName=="System.Object")target="UidEqualsObject";if(target!=null)Patch(m,assets,target);}
var assetManager=mod.GetType("Core.Assets.AssetManager");
foreach(var m in assetManager.Methods){var target=m.Name switch{"DoPreloadInternal"=>"Preload","Sort"=>"Sort","GetFirstAssetOfType"=>"FirstTyped","GetAssetWithGuid"=>"GuidTyped",_=>null};if(m.Name=="GetAssetsOfType"&&m.Parameters.Count==0)target="GetTyped";if(target!=null)Patch(m,assets,target);}
var services=helper.MainModule.GetType("GGT.Recovery.BootServices");
foreach(var (type,target) in new[]{("Core.UI.UIManager","UI"),("Core.Localization.LocalizationManager","Localization"),("Core.Audio.AudioManager","Audio")}) {
    // The native audio preload manifest supplies its original factory and iterator body.
    if (type == "Core.Audio.AudioManager" && helper.MainModule.GetType("GGT.Recovery.States.RestoredAudioPreloadIteratorsCodex") != null)
        continue;
    Patch(mod.GetType(type).Methods.Single(m=>m.Name=="DoPreloadInternal"),services,target);
}
var gfx=helper.MainModule.GetType("GGT.Recovery.BootGraphics");
Patch(mod.GetType("Core.GFX.GFXManager").Methods.Single(m=>m.Name=="DoPreloadInternal"),gfx,"Preload");
foreach(var name in new[]{"AddEventListener","RemoveEventListener"})Patch(mod.GetType("Core.Options.GameOptions").Methods.Single(m=>m.Name==name),options,name);
var completion=helper.MainModule.GetType("GGT.Recovery.BootCompletion");
Patch(mod.GetType("Core.SKUData.SKUDataSetup").Methods.Single(m=>m.Name=="GetSKU"),completion,"SKU");
Patch(mod.GetType("Core.Managers.MonoManager").Methods.Single(m=>m.Name=="PostInit"),completion,"PostInit");
Patch(mod.GetType("Core.Managers.Common.GameManager").Methods.Single(m=>m.Name=="OnPreloadComplete"),completion,"PreloadComplete");
Patch(mod.GetType("Core.Managers.Common.GameManager").Methods.Single(m=>m.Name=="PostInitInternal"),completion,"GamePostInit");
var flow=helper.MainModule.GetType("GGT.Recovery.BootFlow");
Patch(mod.GetType("Core.States.GameState_Splash").Methods.Single(m=>m.Name=="OnEnterState"),flow,"Splash");
Patch(mod.GetType("Core.States.GameState_TownProfileInit").Methods.Single(m=>m.Name=="OnEnterState"),flow,"TownProfile");
var menus=helper.MainModule.GetType("GGT.Recovery.BootMenus");
Patch(mod.GetType("Core.States.GameState_FrontEnd").Methods.Single(m=>m.Name=="OnEnterState"),menus,"FrontEnd");
var town=helper.MainModule.GetType("GGT.Recovery.RecoveryTown");
Patch(mod.GetType("Core.States.GameState_Run_In").Methods.Single(m=>m.Name=="OnEnterState"),town,"RunIn");
for(int n=1;n<=5;n++)Patch(mod.GetType("Core.Utils.Callback`"+n).Methods.Single(m=>m.Name=="Invoke"),ht,"Invoke"+n);
foreach(var m in po.Methods){var target=m.Name switch{"SetOption"=>"SetOption","MarkOptionAsChanged"=>"MarkChanged","OnOptionChanged"=>"OptionChanged","TriggerChangeEvent"=>"TriggerChanges","Save"=>"PlatformSave",_=>null};if(target!=null)Patch(m,options,target);}
foreach(var (name,target) in new[]{("Save","Save"),("TriggerOptionChanged","TriggerKey"),("TriggerOptionsChanged","TriggerKeys"),("TriggerGenericChange","TriggerGeneric")})Patch(mod.GetType("Core.Options.GameOptions").Methods.Single(m=>m.Name==name),options,target);
// Agent batches are applied last so refined implementations replace earlier Editor adapters.
foreach(var file in new[]{"Recovery/menu-profile-mappings.json","Recovery/town-visual-mappings.json","Recovery/player-runtime-mappings.json"}) {
 if(!File.Exists(file))continue;
 using var doc=JsonDocument.Parse(File.ReadAllText(file));
 foreach(var row in doc.RootElement.EnumerateArray()) {
  var type=mod.GetType(row.GetProperty("type").GetString());var name=row.GetProperty("method").GetString();
  var candidates=type.Methods.Where(m=>m.Name==name);
  if(row.TryGetProperty("parameterCount",out var count))candidates=candidates.Where(m=>m.Parameters.Count==count.GetInt32());
  if(row.TryGetProperty("parameterTypes",out var types)){var expected=types.EnumerateArray().Select(x=>x.GetString()).ToArray();candidates=candidates.Where(m=>m.Parameters.Select(p=>p.ParameterType.FullName).SequenceEqual(expected));}
  var method=candidates.Single();var targetType=helper.MainModule.GetType(row.GetProperty("helperType").GetString());
  if(row.TryGetProperty("refReturnParameter",out var refIndex)) {
   var target=method.Parameters[refIndex.GetInt32()];var valueType=((ByReferenceType)target.ParameterType).ElementType;
   var h=targetType.Methods.Single(x=>x.Name==row.GetProperty("helperMethod").GetString());
   method.Body=new MethodBody(method);var il=method.Body.GetILProcessor();il.Emit(OpCodes.Ldarg,target);
   if(method.HasThis)il.Emit(OpCodes.Ldarg_0);
   foreach(var p in method.Parameters){il.Emit(OpCodes.Ldarg,p);if(p.ParameterType is ByReferenceType byref){il.Emit(OpCodes.Ldobj,byref.ElementType);il.Emit(OpCodes.Box,byref.ElementType);}else if(p.ParameterType.IsValueType||p.ParameterType.IsGenericParameter)il.Emit(OpCodes.Box,p.ParameterType);}
   il.Emit(OpCodes.Call,mod.ImportReference(h));il.Emit(OpCodes.Unbox_Any,valueType);il.Emit(OpCodes.Stobj,valueType);il.Emit(OpCodes.Ret);
   patchedMethods[method.FullName]=h.FullName;Console.WriteLine("REF WRITEBACK "+method.FullName+" => "+h.FullName);
  }else Patch(method,targetType,row.GetProperty("helperMethod").GetString());
 }
}
var ui=mod.ImportReference(helper.MainModule.GetType("UnityEngine.EventSystems.IPlayerOwnedUIBehaviour"));
foreach(var r in mod.GetTypeReferences().Where(r=>r.FullName==ui.FullName))r.Scope=ui.Scope;
// Typed [Restores] bindings are applied last so they supersede earlier reflection adapters.
var typedCount=Typed.BindAttributed(mod,helper.MainModule,patchedMethods,Console.Out);Console.WriteLine("TYPED BINDINGS "+typedCount);
// The old-Mono export has private explicit copies of default interface bodies.
// These table entries have no concrete original override. The native default is true.
var cleanupHelpers = helper.MainModule.GetType("GGT.Recovery.States.RestoredComponentCleanupEntriesCodex");
if (cleanupHelpers != null)
{
    var ifaceMethod = mod.GetType("Core.Actors.IActorComponent").Methods.Single(m => m.Name == "IsValidComponent");
    var forwardedDefault = ifaceMethod.Body.Instructions.Single(i => i.OpCode == OpCodes.Call);
    var defaultTarget = (MethodReference)forwardedDefault.Operand;
    var nativeDefault = helper.MainModule.GetType(defaultTarget.DeclaringType.FullName).Methods.Single(m => m.FullName == defaultTarget.FullName);
    if (!nativeDefault.Body.Instructions.Where(i=>i.OpCode!=OpCodes.Nop).Select(i=>i.OpCode.Code).SequenceEqual(new[]{Code.Ldc_I4_1,Code.Ret}))
        throw new InvalidOperationException("Unexpected restored IActorComponent validity default");
    var owners = ((string)cleanupHelpers.Fields.Single(f=>f.Name=="DefaultValidityOwners").Constant).Split('|');
    foreach (var owner in owners)
    {
        var entry = mod.GetType(owner).Methods.Single(m => m.Name == "Core.Actors.IActorComponent.IsValidComponent");
        if (!entry.IsVirtual || !entry.IsFinal || entry.Overrides.Count!=1 || entry.Overrides[0].FullName!=ifaceMethod.FullName ||
            !entry.Body.Instructions.Select(i=>i.OpCode.Code).SequenceEqual(new[]{Code.Ldc_I4_0,Code.Ret}))
            throw new InvalidOperationException($"Unexpected default-interface copy: {entry.FullName} ({entry.Attributes}), overrides={string.Join(",",entry.Overrides.Select(o=>o.FullName))}, body={string.Join(",",entry.Body.Instructions)}");
        entry.Body.Instructions[0].OpCode=OpCodes.Ldc_I4_1;
    }
    Console.WriteLine($"Restored {owners.Length} synthetic default-interface copies for component cleanup");
}
a.Write(args[2]);
// Use the unpatched exported DLL as the denominator. Interface compatibility bridges
// receive mappings too and are retained in the legacy ledger for rebuild consumers.
using var originalGameAssembly = AssemblyDefinition.ReadAssembly("AuxiliaryFiles/GameAssemblies/DWC.Core.dll");
var originalSignatures = originalGameAssembly.MainModule.GetTypes()
    .SelectMany(type => type.Methods).Select(method => method.FullName).ToHashSet();
var compatibilityOnly = patchedMethods.Keys.Where(name => !originalSignatures.Contains(name)).OrderBy(name => name).ToArray();
var originalMappedCount = patchedMethods.Count - compatibilityOnly.Length;
File.WriteAllText("Recovery/method-recovery-progress.json", JsonSerializer.Serialize(new {
    generatedUtc = DateTime.UtcNow,
    originalMethods = originalSignatures.Count,
    recoveredOrAdaptedOriginalMethods = patchedMethods.Count,
    mappedOriginalMethods = originalMappedCount,
    remainingOriginalMethods = originalSignatures.Count - originalMappedCount,
    mappedCompatibilityOnly = compatibilityOnly.Length,
    compatibilityOnlySignatures = compatibilityOnly,
    compatibilityMethodsAdded = 3614,
    percent = 100.0 * originalMappedCount / originalSignatures.Count,
    verification = "Patch built; consult boot-verification.json for runtime result",
    methods = patchedMethods
}, new JsonSerializerOptions { WriteIndented = true }));
