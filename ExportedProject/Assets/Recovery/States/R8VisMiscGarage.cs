using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // ActorVisualGarage: moves / rotates the door between its closed and open pose by the garage's DoorOpenPercentage.
    // Translated from ActorVisualGarage.txt.
    public static class R8VisMiscGarage {
        const string VG = "Core.Visuals.Types.ActorVisualGarage";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        [Restores(VG, ".ctor")]
        public static void Ctor(ActorVisualGarage self) { }

        // Native does not call base.SetActorBindInternal.
        [Restores(VG, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisualGarage self, bool a_isFreshlyCreated) {
            Events.AddEventListener<GarageModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnGarageUpdated));
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VG, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisualGarage self) {
            Events.RemoveEventListener<GarageModule.Component>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.OnGarageUpdated));
        }

        // Native inlines Vector3.Lerp (clamped) and Quaternion.Slerp.
        [Restores(VG, "OnGarageUpdated")]
        public static void OnGarageUpdated(ActorVisualGarage self, int a_actorid) {
            GarageModule.Component garageC = GarageModule.Component.Components.Get(a_actorid);
            Transform door = self.m_doorGo.transform;
            Vector3 closedPos = self.m_closedPos.localPosition;
            Vector3 openPos = self.m_openPos.localPosition;
            door.localPosition = Vector3.Lerp(closedPos, openPos, garageC.DoorOpenPercentage);
            Transform doorRot = self.m_doorGo.transform;
            Quaternion closedRot = self.m_closedPos.localRotation;
            Quaternion openRot = self.m_openPos.localRotation;
            doorRot.localRotation = Quaternion.Slerp(closedRot, openRot, garageC.DoorOpenPercentage);
        }
    }
}
