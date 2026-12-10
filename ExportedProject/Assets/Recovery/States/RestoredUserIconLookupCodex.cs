using System;
using Core.Common.Data;
using Core.UserIcons;
using Core.Utils;
using UnityEngine.AddressableAssets;
using UserIconData=Core.UserIcons.UserIconCollection.Data;
namespace GGT.Recovery.States {
    public static class RestoredUserIconLookupCodex {
        const string DT="Core.UserIcons.UserIconCollection/Data",CT="Core.UserIcons.UserIconCollection",MT="Core.UserIcons.UserIconModule";
        [Restores(DT,"get_ID")] public static UID ID(UserIconData self)=>UserIconData.__f_m_id(self);
        [Restores(DT,"set_ID")] public static void SetID(UserIconData self,UID value)=>UserIconData.__f_m_id(self)=value;
        [Restores(DT,"get_DebugName")] public static string Name(UserIconData self)=>UserIconData.__f_m_name(self);
        [Restores(CT,"GetInstanceType")] public static Type InstanceType(UserIconCollection self)=>typeof(AssetReferenceSprite);
        [Restores(CT,"GetEmpty")]
        public static DataSource<UserIconData>.Ref Empty()=>GlobalDataCollection.Get().GetFirstSource<UserIconCollection>().Empty;
        // Native GetOrElse explicitly validates both IDs before the resolver and requests exceptions
        // for a missing collection (freakOut:true). Module lookups below use false instead.
        [Restores(CT,"GetOrElse")]
        public static AssetReferenceSprite Else(DataSource<UserIconData>.Ref a_ref,AssetReferenceSprite a_else) {
            if(a_ref.CollectionId.IsValid()&&a_ref.ItemId.IsValid()&&a_ref.TryResolve(out var data,true)) return data.Value;
            return a_else;
        }
        [Restores(MT,"GetIconIgnoreEmpty")]
        public static bool IgnoreEmpty(int a_actorId,out AssetReferenceSprite a_sprite) {
            if(a_actorId>0&&UserIconModule.Components.TryGet(a_actorId,out var component)) {
                if(component.IconRef.TryResolve(out var data,false)||
                    (component.Source!=null&&component.Source.DefaultIconRef.TryResolve(out data,false))) {
                    a_sprite=data.Value;
                    return true;
                }
            }
            a_sprite=null;
            return false;
        }
        [Restores(MT,"GetIcon")]
        public static AssetReferenceSprite Icon(int a_actorId) {
            if(a_actorId>0&&UserIconModule.Components.TryGet(a_actorId,out var component)) {
                if(component.IconRef.TryResolve(out var data,false)||
                    (component.Source!=null&&component.Source.DefaultIconRef.TryResolve(out data,false))) return data.Value;
            }
            return UserIconCollection.GetOrElse(UserIconCollection.GetEmpty(),null);
        }
    }
}
