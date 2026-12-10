using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Visuals.Types;
using UnityEngine;
using Info = Core.Visuals.Types.ActorVisual_MiningResource.ShowHideInfo;

namespace GGT.Recovery.States {
    // ActorVisual_MiningResource: picks the ShowHide entry with the highest MinResourceCount not above the number of
    // items already mined (forage Total - Count) and applies its show / hide lists and VisTriggers.
    // Translated from ActorVisual_MiningResource.txt.
    public static class R8VisMiscMining {
        const string VM = "Core.Visuals.Types.ActorVisual_MiningResource";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // Native .ctor only chains to ActorVisual..ctor.
        [Restores(VM, ".ctor")]
        public static void Ctor(ActorVisual_MiningResource self) { }

        // Native does not call base.SetActorBindInternal.
        [Restores(VM, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_MiningResource self, bool a_isFreshlyCreated) {
            if (!FootprintModule.Component.Components.TryGet(self.Id, out FootprintModule.Component _)) return;
            if (!ForageModule.Component.Components.TryGetInChildren(self.Id, out ForageModule.Component forageC, out self.m_forageActorId)) return;
            int mined = forageC.Total - forageC.Count;
            self.m_numItems = mined < 0 ? 0 : mined;
            self.UpdateVisual(self.GetShowHideIndex(), true);
            Events.AddEventListener<ForageModule.Component>(self.m_forageActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnForageUpdated));
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VM, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_MiningResource self) {
            self.m_numItems = -1;
            Events.RemoveEventListener<ForageModule.Component>(self.m_forageActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnForageUpdated));
            self.m_forageActorId = -1;
        }

        [Restores(VM, "OnForageUpdated")]
        public static void OnForageUpdated(ActorVisual_MiningResource self, int a_actorid) {
            if (!ForageModule.Component.Components.TryGet(self.m_forageActorId, out ForageModule.Component forageC)) return;
            int mined = forageC.Total - forageC.Count;
            if (self.m_numItems == (mined < 0 ? 0 : mined)) return;
            self.m_numItems = mined < 0 ? 0 : mined;
            self.UpdateVisual(self.GetShowHideIndex(), false);
        }

        [Restores(VM, "GetShowHideIndex")]
        public static int GetShowHideIndex(ActorVisual_MiningResource self) {
            int best = -1;
            int bestMin = int.MinValue;
            for (int i = 0; i < self.ShowHide.Count; i++) {
                int min = self.ShowHide[i].MinResourceCount;
                if (self.m_numItems < min || min <= bestMin) continue;
                bestMin = min;
                best = i;
            }
            return best;
        }

        [Restores(VM, "UpdateVisual")]
        public static void UpdateVisual(ActorVisual_MiningResource self, int a_showHideIndex, bool a_isRectify) {
            if (a_showHideIndex == -1) return;
            Info info = self.ShowHide[a_showHideIndex];
            foreach (GameObject go in info.Show) go.SetActive(true);
            foreach (GameObject go in info.Hide) go.SetActive(false);
            VisTrigger[] triggers = info.VisTrigger;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(a_isRectify);
        }
    }
}
