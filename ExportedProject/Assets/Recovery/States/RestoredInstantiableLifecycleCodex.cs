using Core.Common;
namespace GGT.Recovery.States {public static class RestoredInstantiableLifecycleCodex {
 [Restores("Core.Common.InstantiableSO`2/_Instance","OnCreated")]
 public static void Created<TSource,TInstance>(InstantiableSO<TSource,TInstance>._Instance self) where TSource:InstantiableSO<TSource,TInstance> where TInstance:InstantiableSO<TSource,TInstance>._Instance,new()=>self.OnCreatedInternal();
 [Restores("Core.Common.InstantiableSO`2/_Instance","Dispose")]
 public static void Dispose<TSource,TInstance>(InstantiableSO<TSource,TInstance>._Instance self) where TSource:InstantiableSO<TSource,TInstance> where TInstance:InstantiableSO<TSource,TInstance>._Instance,new()=>self.OnDisposeInternal();
}}
