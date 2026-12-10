using Core.Common;
using Core.Utils;
namespace GGT.Recovery.States {
    // UIDTypeCollection`1.txt and _NestedType_Data.txt. Native unsigned jbe checks
    // zero UID halves only: negative Int64 halves remain valid through UID.IsValid().
    public static class RestoredUIDTypeCollectionCodex {
        const string C="Core.Common.UIDTypeCollection`1",D="Core.Common.UIDTypeCollection`1/Data";
        [Restores(C,"GetOrElse")]
        public static T GetOrElse<T>(UIDCollectionBase<UIDTypeCollection<T>.Data>.Ref reference,T fallback) {
            if(reference.CollectionId.IsValid()&&reference.ItemId.IsValid()&&reference.TryResolve(out var data))return data.Value;
            return fallback;
        }
        [Restores(D,"get_ID")]
        public static UID ID<T>(UIDTypeCollection<T>.Data self)=>UIDTypeCollection<T>.Data.__f_m_uid(self);
        [Restores(D,"set_ID")]
        public static void SetID<T>(UIDTypeCollection<T>.Data self,UID value)=>UIDTypeCollection<T>.Data.__f_m_uid(self)=value;
        [Restores(D,"get_DebugName")]
        public static string DebugName<T>(UIDTypeCollection<T>.Data self)=>string.Concat(self.Name,": ",self.Value.ToString());
    }
}
