using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Items;
using Core.Networking;
using Core.Utils;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // ActorVisual_GarbageBin: shows the fill-level GameObject whose MinItemCount is the highest one reached by the stored
    // item count (skipped while an incoming item is still being fluxed in), and plays the garbage-in VisTriggers when
    // OnGarbageIn fires for this actor. Translated from ActorVisual_GarbageBin.txt.
    public static class R8VisMiscGarbageBin {
        const string VG = "Core.Visuals.Types.ActorVisual_GarbageBin";

        // Native .ctor only chains to ActorVisual..ctor.
        [Restores(VG, ".ctor")]
        public static void Ctor(ActorVisual_GarbageBin self) { }

        [Restores(VG, ".cctor")]
        public static void Cctor() {
            ActorVisual_GarbageBin.OnGarbageIn = new NetworkCallback<int>((NetworkMessage.MessageType)115, NetworkSerializers.Int);
        }

        // Native does not call base.SetActorBindInternal; it ends with a virtual SetSampledYPos(true) (slot 30).
        [Restores(VG, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_GarbageBin self, bool a_isFreshlyCreated) {
            ActorVisual_GarbageBin.OnGarbageIn.AddListener(new Action<int>(self.EVENT_OnGarbageIn));
            self.SetSampledYPos(true);
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VG, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_GarbageBin self) {
            ActorVisual_GarbageBin.OnGarbageIn.RemoveListener(new Action<int>(self.EVENT_OnGarbageIn));
        }

        // Native inlines base.DoUpdate (PreUpdateInternal, SyncTransformWithMode, PostUpdateInternal).
        [Restores(VG, "DoUpdate")]
        public static void DoUpdate(ActorVisual_GarbageBin self) {
            self.__base_DoUpdate();
            self.OnUpdated(self.Id);
        }

        // Native inlines TriggerOnGarbageIn.
        [Restores(VG, "EVENT_OnGarbageIn")]
        public static void EVENT_OnGarbageIn(ActorVisual_GarbageBin self, int a_actorId) {
            if (a_actorId != self.Id) return;
            VisTrigger[] triggers = self.m_onGarbageInVisTriggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
        }

        [Restores(VG, "TriggerOnGarbageIn")]
        public static void TriggerOnGarbageIn(ActorVisual_GarbageBin self) {
            VisTrigger[] triggers = self.m_onGarbageInVisTriggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
        }

        // Native inlines ItemStorage.Count (0 when the item list is null).
        [Restores(VG, "OnUpdated")]
        public static void OnUpdated(ActorVisual_GarbageBin self, int a_actorid) {
            if (!StorageModule.Component.Components.TryGet(a_actorid, out StorageModule.Component storageC)) return;
            if (!GarbageBinModule.Component.Components.TryGet(a_actorid, out GarbageBinModule.Component binC)) return;
            if ((int)binC.TransferState == 2) {
                if (binC.TransferItemId <= 0) return;
                if (FluxModule.Component.Components.Has(binC.TransferItemId)) return;
            }
            int best = -1;
            float bestCount = -1f;
            List<ItemStorage<ItemActorType>.Item> items = storageC.StoredItems.Items;
            float count = items != null ? items.Count : 0;
            ActorVisual_GarbageBin.VisualState[] states = self.m_visualStates;
            for (int i = 0; i < states.Length; i++) {
                int min = states[i].MinItemCount;
                if (count < (float)min) continue;
                if ((float)min < bestCount) continue;
                bestCount = min;
                best = i;
            }
            if (best < 0) return;
            for (int i = 0; i < self.m_visualStates.Length; i++)
                self.m_visualStates[i].ActiveGO.SetActive(i == best);
        }
    }
}
