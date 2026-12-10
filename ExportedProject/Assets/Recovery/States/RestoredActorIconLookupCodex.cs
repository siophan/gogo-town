using Core.Actors;
using Core.Actors.Modules;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    public static class RestoredActorIconLookupCodex {
        // Native IconModule.GetIcon overloads: null Actor -> null. ActorType Unity truth test
        // rejects destroyed objects, then first IconModule provides m_iconSprite without key validation.
        [Restores("Core.Actors.Modules.IconModule","GetIcon")]
        public static AssetReferenceSprite ActorIcon(Actor a_target)=>a_target==null?null:IconModule.GetIcon(a_target.ActorType);
        [Restores("Core.Actors.Modules.IconModule","GetIcon")]
        public static AssetReferenceSprite TypeIcon(ActorType a_type) {
            if(!a_type) return null;
            var module=a_type.GetModule<IconModule>();
            return module==null?null:module.m_iconSprite;
        }
    }
}
