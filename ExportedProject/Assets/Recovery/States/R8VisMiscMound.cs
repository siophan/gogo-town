using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // ActorVisual_BubbleMound (scales its visual by the eased growth percentage) and ActorVisual_Ribbon (centres its offset
    // container on the front edge of the footprint). Translated from the matching isil-annotated dumps (+ objdis).
    public static class R8VisMiscMound {
        const string VB = "Core.Visuals.Types.ActorVisual_BubbleMound";
        const string VR = "Core.Visuals.Types.ActorVisual_Ribbon";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // ======================= ActorVisual_BubbleMound =======================

        [Restores(VB, ".ctor")]
        public static void Mound_Ctor(ActorVisual_BubbleMound self) { }

        // Native does not call base.SetActorBindInternal.
        [Restores(VB, "SetActorBindInternal")]
        public static void Mound_SetActorBindInternal(ActorVisual_BubbleMound self, bool a_isFreshlyCreated) {
            Events.AddEventListener<BubbleMoundModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnUpdated));
            self.RefreshVisuals(self.Id);
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VB, "ReturnVisualInternal")]
        public static void Mound_ReturnVisualInternal(ActorVisual_BubbleMound self) {
            Events.RemoveEventListener<BubbleMoundModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnUpdated));
        }

        [Restores(VB, "OnUpdated")]
        public static void Mound_OnUpdated(ActorVisual_BubbleMound self, int a_actorid) => self.RefreshVisuals(a_actorid);

        // Native inlines a BaseExtensions quadratic ease-out: y = 1 - (1 - g)^2.
        [Restores(VB, "RefreshVisuals")]
        public static void Mound_RefreshVisuals(ActorVisual_BubbleMound self, int a_actorId) {
            if (!BubbleMoundModule.Component.Components.TryGet(a_actorId, out BubbleMoundModule.Component moundC)) return;
            float inverse = 1f - moundC.GrowthPercentage;
            self.m_visual.transform.localScale = new Vector3(1f, 1f - inverse * inverse, 1f);
        }

        // ======================= ActorVisual_Ribbon =======================

        [Restores(VR, ".ctor")]
        public static void Ribbon_Ctor(ActorVisual_Ribbon self) { }

        // Native does not call base.OnActorBindInternal.
        [Restores(VR, "OnActorBindInternal")]
        public static void Ribbon_OnActorBindInternal(ActorVisual_Ribbon self) {
            self.RefreshPosition();
            Events.AddEventListener<FootprintModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnFootprintUpdated));
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VR, "ReturnVisualInternal")]
        public static void Ribbon_ReturnVisualInternal(ActorVisual_Ribbon self) {
            Events.RemoveEventListener<FootprintModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnFootprintUpdated));
        }

        [Restores(VR, "EVENT_OnFootprintUpdated")]
        public static void Ribbon_EVENT_OnFootprintUpdated(ActorVisual_Ribbon self, int a_actorId) => self.RefreshPosition();

        // Native inlines FootprintModule.Component.Footprint.
        [Restores(VR, "RefreshPosition")]
        public static void Ribbon_RefreshPosition(ActorVisual_Ribbon self) {
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.Id);
            FootprintModule.GetFront(footprintC.Footprint, out Vector2Int _, out Vector2Int _, out Vector2Int centre, out bool isEven);
            self.m_offsetContainer.localPosition = new Vector3(centre.x, 0f, centre.y);
            if (isEven) return;
            Vector3 local = self.m_offsetContainer.localPosition;
            local.x += 0.5f;
            self.m_offsetContainer.localPosition = local;
        }
    }
}
