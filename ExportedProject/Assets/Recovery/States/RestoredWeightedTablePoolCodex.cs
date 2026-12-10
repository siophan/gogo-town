using Core.RNG;
using RNG;
using UnityEngine.Pool;
namespace GGT.Recovery.States {
    public static class RestoredWeightedTablePoolCodex {
        const string P="Core.RNG.WeightedOptionTablePool`1";
        [Restores(P,".cctor")]
        public static void Initialize<T>() {
            WeightedOptionTablePool<T>.__f_s_pool()=new ObjectPool<WeightedOptionTable<T>>(
                ()=>new WeightedOptionTable<T>(),null,table=>table.Clear(),null,true,10,10000);
        }
        [Restores(P,"Get")]
        public static WeightedOptionTable<T> Get<T>()=>WeightedOptionTablePool<T>.__f_s_pool().Get();
        [Restores(P,"Get")]
        public static PooledObject<WeightedOptionTable<T>> Get<T>(out WeightedOptionTable<T> value)=>WeightedOptionTablePool<T>.__f_s_pool().Get(out value);
        [Restores(P,"Release")]
        public static void Release<T>(WeightedOptionTable<T> value)=>WeightedOptionTablePool<T>.__f_s_pool().Release(value);
    }
}
