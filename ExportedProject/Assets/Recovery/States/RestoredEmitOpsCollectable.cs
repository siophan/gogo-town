using Core.Actors.Modules;
using Core.Collectables;
using Core.Common;
using Core.Serialization;
using UnityEngine.AddressableAssets;
using CollectC = Core.Actors.Modules.CollectableModule.Component;

namespace GGT.Recovery.States {
    // Core.Actors.Modules.CollectableModule.Component (contents of a collectable pickup), translated from
    // isil-annotated/CollectableModule_NestedType_Component.txt.
    public static class RestoredEmitOpsCollectable {
        const string T = "Core.Actors.Modules.CollectableModule/Component";

        [Restores(T, "SetContents")]
        public static void SetContents(int a_target, ICollectable a_collectable, int a_quantity) {
            if (!CollectC.Components.TryGet(a_target, out CollectC collectC)) return;
            collectC.Item = a_collectable;
            collectC.Quantity = a_quantity;
            collectC.Commit(true);
        }

        [Restores(T, "GetSpriteRef")]
        public static AssetReferenceSprite GetSpriteRef(ref CollectC self) {
            if (self.Item == null) return null;
            self.Item.TryGetSprite(out AssetReferenceSprite sprite);
            return sprite;
        }

        [Restores(T, "GetValue")]
        public static TValue GetValue<TValue>(ref CollectC self, string a_command, TValue a_default) => a_default;

        // The item is stored as its ScriptableObject (every ICollectable is one); SpawnTime since version 85.
        [Restores(T, "SerializeChild")]
        public static void SerializeChild(ref CollectC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.Quantity, 0);
            ScriptableObjectWithGUID item = self.Item as ScriptableObjectWithGUID;
            a_serializer.AddSO(14, ref item, null);
            if (Serializer.__f_m_isReading(a_serializer))
                self.Item = (ICollectable)item;
            a_serializer.RemoveFloat(56, 85);
            a_serializer.AddInt(85, ref self.SpawnTime, 0);
        }
    }
}
