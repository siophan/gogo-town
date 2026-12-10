using System;
using Core.Common;
using Core.Assets;
using Core.Managers;
namespace GGT.Recovery.States {
    public static class RestoredCachedValuesCodex {
        const string C="Core.Common.CachedAsset`1", O="Core.Common.OverrideValue`1";
        [Restores(C,".ctor")]
        public static void CacheCtor<T>(CachedAsset<T> self,string name)where T:ScriptableObjectWithGUID => CachedAsset<T>.__f_m_name(self)=name;
        [Restores(C,"get_Value")]
        public static T CacheValue<T>(CachedAsset<T> self)where T:ScriptableObjectWithGUID {
            ref T value=ref CachedAsset<T>.__f_m_value(self);
            if(value==null)value=AssetManager.GetAssetWithName<T>(CachedAsset<T>.__f_m_name(self));
            // Native format literal 0x184CD9820 resolved from original metadata.
            if(value==null)throw new Exception(string.Format("Unable to find {0} : {1}",typeof(T),CachedAsset<T>.__f_m_name(self)));
            return value;
        }
        [Restores(C,"op_Implicit")]
        public static T Implicit<T>(CachedAsset<T> self)where T:ScriptableObjectWithGUID=>self.Value;
        [Restores("Core.Assets.AssetManager","GetAssetWithName")]
        public static T Find<T>(string name)where T:ScriptableObjectWithGUID=>SingletonManager<AssetManager>.Instance.GetAssetWithName<T>(name,false);
        [Restores(O,"get_Value")]
        public static T Value<T>(ref OverrideValue<T> self)=>OverrideValue<T>.__f_m_value(ref self);
        [Restores(O,"set_Value")]
        public static void SetValue<T>(ref OverrideValue<T> self,T value){OverrideValue<T>.__f_m_value(ref self)=value;self.Override=true;}
        [Restores(O,".ctor")]
        public static void OverrideCtor<T>(ref OverrideValue<T> self,T value){self.Override=true;OverrideValue<T>.__f_m_value(ref self)=value;}
        [Restores(O,"Get")]
        public static T Get<T>(ref OverrideValue<T> self,OverrideValue<T> fallback)=>self.Override?OverrideValue<T>.__f_m_value(ref self):OverrideValue<T>.__f_m_value(ref fallback);
    }
}
