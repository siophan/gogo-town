using System;
using System.Collections.Generic;
using System.Text;
using Core.Audio;
using Core.Common;
using Core.Common.Data;
using Core.Common.UIDValidation;
using Core.Items;
using Core.Logic.Elements;
using Core.Maintenance.Logic;
using Core.Pooling;
using Core.Reactions;
using Core.Serialization;
using Core.Types;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // par6 "dirty" area, part B: small real members (DataSource`1 UID validator, Core.Types statics, PriorityQueue items
    // collection) and natively empty methods.
    public static class P6DirtyB {
        // ------------------------------------------------------------------ Core.Common.Data.DataSource`1 (IUIDValidator)

        // Native: tail call to virtual get_NumItems (slot 18).
        [Restores("Core.Common.Data.DataSource`1", "UIDSourceCount")]
        public static int DataSource_UIDSourceCount<T>(DataSource<T> self, int a_validatorIndex) where T : IData => self.NumItems;

        // Native: tail call to virtual GetItemAt(a_index) (slot 21).
        [Restores("Core.Common.Data.DataSource`1", "GetUIDSourceAt")]
        public static IUIDSource DataSource_GetUIDSourceAt<T>(DataSource<T> self, int a_validatorIndex, int a_index) where T : IData =>
            self.GetItemAt(a_index);

        // Native: item = GetItemAt(a_index); IUIDSource.set_ID (interface slot 1) on it; tail call SetItemAt(a_index, item).
        [Restores("Core.Common.Data.DataSource`1", "SetUIDSourceAt")]
        public static void DataSource_SetUIDSourceAt<T>(DataSource<T> self, int a_validatorIndex, int a_index, UID a_uid) where T : IData {
            IData item = self.GetItemAt(a_index);
            ((IUIDSource)item).ID = a_uid;
            self.SetItemAt(a_index, item);
        }

        // Native: only the null check of this (inlined empty base call).
        [Restores("Core.Common.Data.DataSource`1", "OnBeforeSerializeInternal")]
        public static void DataSource_OnBeforeSerializeInternal<T>(DataSource<T> self, bool a_isNewOrDupe) where T : IData { }

        [Restores("Core.Common.UIDCollectionBase`1", "OnBeforeSerializeInternal")]
        public static void UIDCollectionBase_OnBeforeSerializeInternal<T>(UIDCollectionBase<T> self, bool a_isNewOrDupe) where T : IUIDCollectionData { }

        // ------------------------------------------------------------------ Core.Types

        [Restores("Core.Types.IntRange", ".cctor")]
        public static void IntRange_Cctor() {
            // static readonly: stored through reflection (the helper is not the type's own .cctor)
            typeof(IntRange).GetField("zero").SetValue(null, default(IntRange));
        }

        [Restores("Core.Types.FloatRange", ".cctor")]
        public static void FloatRange_Cctor() {
            typeof(FloatRange).GetField("zero").SetValue(null, default(FloatRange));
        }

        // Native throws System.ArgumentNullException() (parameterless) when o is null.
        [Restores("Core.Types.ArgumentNullException", "ThrowIfNull")]
        public static void ArgumentNullException_ThrowIfNull(object o) {
            if (o == null) throw new System.ArgumentNullException();
        }

        [Restores("Core.Types.PriorityQueue`2/UnorderedItemsCollection", "System.Collections.ICollection.get_IsSynchronized")]
        public static bool UnorderedItems_get_IsSynchronized<TElement, TPriority>(PriorityQueue<TElement, TPriority>.UnorderedItemsCollection self) => false;

        [Restores("Core.Types.PriorityQueue`2/UnorderedItemsCollection/Enumerator", "Dispose")]
        public static void UnorderedItemsEnumerator_Dispose<TElement, TPriority>(ref PriorityQueue<TElement, TPriority>.UnorderedItemsCollection.Enumerator self) { }

        // ------------------------------------------------------------------ natively empty methods (native body: Return)

        [Restores("Core.Items.ItemStorage`1", "SetDefaultValues")]
        public static void ItemStorage_SetDefaultValues<TQuantityKey>(ItemStorage<TQuantityKey> self) { }

        [Restores("Core.Types.IntRange", "SetDefaultValues")]
        public static void IntRange_SetDefaultValues(ref IntRange self) { }

        [Restores("Core.Types.FloatRange", "SetDefaultValues")]
        public static void FloatRange_SetDefaultValues(ref FloatRange self) { }

        [Restores("Core.Types.DecimalInt", "SetDefaultValues")]
        public static void DecimalInt_SetDefaultValues(ref DecimalInt self) { }

        [Restores("Core.Audio.AudioManager/AudioEvent_Global", "CheckBestVirtualListener")]
        public static void AudioEventGlobal_CheckBestVirtualListener(AudioManager.AudioEvent_Global self, int a_playerId, Vector3 a_lPos, Transform a_lTransform) { }

        [Restores("Core.Audio.AudioManager/AudioEvent", "UpdateAssignedAudioObject")]
        public static void AudioEvent_UpdateAssignedAudioObject(AudioManager.AudioEvent self) { }

        [Restores("Core.Common.ScriptableObjectWithGUID", "OnValidateInternal")]
        public static void SOWithGUID_OnValidateInternal(ScriptableObjectWithGUID self) { }

        [Restores("Core.Common.ScriptableObjectWithGUID", "OnBeforeSerializeInternal")]
        public static void SOWithGUID_OnBeforeSerializeInternal(ScriptableObjectWithGUID self, bool a_isNewOrDupe) { }

        [Restores("Core.Common.ScriptableObjectWithGUID", "OnAfterDeserializeInternal")]
        public static void SOWithGUID_OnAfterDeserializeInternal(ScriptableObjectWithGUID self) { }

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition/LogicStateData", "SetDefaultValues")]
        public static void GetClosestDirtyState_SetDefaultValues(ref LogicElement_GetClosestDirtyPosition.LogicStateData self) { }

        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition/LogicStateData", "SerializeChild")]
        public static void GetClosestDirtyState_SerializeChild(ref LogicElement_GetClosestDirtyPosition.LogicStateData self, Serializer a_serializer) { }

        [Restores("Core.Common.Data.DataSource`1/Ref", "SetDefaultValues")]
        public static void DataSourceRef_SetDefaultValues<T>(ref DataSource<T>.Ref self) where T : IData { }

        [Restores("Core.Common.UIDCollectionBase`1/Ref", "SetDefaultValues")]
        public static void UIDCollectionRef_SetDefaultValues<T>(ref UIDCollectionBase<T>.Ref self) where T : IUIDCollectionData { }

        [Restores("Core.Pooling.GenericObjectPool/Item", "OnGet")]
        public static void GenericObjectPoolItem_OnGet(GenericObjectPool.Item self) { }

        [Restores("Core.Common.Data.GlobalDataCollection/Instance", "OnCreatedInternal")]
        public static void GlobalDataCollectionInstance_OnCreatedInternal(GlobalDataCollection.Instance self) { }

        [Restores("Core.Items.ItemTemplateClothing", "OnDiscovered")]
        public static void ItemTemplateClothing_OnDiscovered(ItemTemplateClothing self, int a_discoveredBy) { }

        [Restores("Core.Logic.Elements.LogicElement_InteractWithTarget/LogicStateData", "SetDefaultValues")]
        public static void InteractWithTargetState_SetDefaultValues(ref LogicElement_InteractWithTarget.LogicStateData self) { }

        [Restores("LogicElement_NPC_Wander/StateData", "SetDefaultValues")]
        public static void NPCWanderState_SetDefaultValues(ref LogicElement_NPC_Wander.StateData self) { }

        [Restores("Core.Reactions.ReactionsModule/Component", "SetDefaultValues")]
        public static void ReactionsComponent_SetDefaultValues(ref ReactionsModule.Component self) { }

        [Restores("Core.Pooling.StringBuilderPool", "Pool_OnDestroy")]
        public static void StringBuilderPool_Pool_OnDestroy(StringBuilder a_builder) { }

        [Restores("Core.Types.TypeFactory", "SerializeTypeList")]
        public static void TypeFactory_SerializeTypeList(Serializer a_serializer, int a_version) { }
    }
}
