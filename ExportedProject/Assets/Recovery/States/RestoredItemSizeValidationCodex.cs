using Core.Actors.Modules;
using Core.Items;
using Core.Visuals.Types;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredItemSizeValidationCodex {
        // Native 0x1809EE230: active MeshRenderer localBounds, anchored at default Bounds.
        [Restores("Core.Items.ItemSize","ValidateItemSize")]
        public static bool Validate(ItemSizeModule a_module,ActorVisual a_item,out Bounds a_meshBounds,out Vector3 a_itemSize,out ItemSize.BoundsValidation a_validationData) {
            var size=ItemSizeModule.__f_m_itemSize(a_module).GetWorldSize();
            Bounds combined=default;
            foreach(var renderer in a_item.GetComponentsInChildren<MeshRenderer>())combined.Encapsulate(renderer.localBounds);
            a_meshBounds=combined;a_itemSize=size;
            a_validationData=new ItemSize.BoundsValidation(a_meshBounds,a_itemSize);
            return a_validationData.IsValid();
        }
    }
}
