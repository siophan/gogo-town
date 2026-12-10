using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExportDroneCleanupCodex
    {
        const string Native = "ExportDroneSequence";

        [Restores(Native, "ReturnVisual")]
        public static void ReturnVisual(ExportDroneSequence self)
        {
            self.InternalDeactivate();
            self.m_timer = 0f;
            self.m_currentState = 0;
        }

        [Restores(Native, "SetDroneVisible")]
        public static void Visible(ExportDroneSequence self, bool visible)
        {
            // The standalone export-drone prop ships without a rig reference.
            if (self.m_jigRigRef != null)
                self.m_jigRigRef.enabled = visible;
            self.m_droneTransform.gameObject.SetActive(visible);
        }

        [Restores(Native, "InternalDeactivate")]
        public static void Deactivate(ExportDroneSequence self)
        {
            self.SetDroneVisible(false);
            self.EndDroneAudio();
            self.SetBayDoorMove(0f);
            self.m_droneTransform.localScale = Vector3.one;
            self.m_requests = 0;
            self.DisableTicking();
        }

        [Restores(Native, "EndDroneAudio")]
        public static void EndAudio(ExportDroneSequence self)
        {
            if (self.m_activeDroneLooping == null)
                return;
            self.m_activeDroneLooping.FadeDownAndRemove(1.5f);
            self.m_activeDroneLooping = null;
        }

        [Restores(Native, "SetBayDoorMove")]
        public static void MoveBayDoors(ExportDroneSequence self, float alpha)
        {
            if (self.m_cachedBayDoorLocalPos == null)
                return;
            float distance = self.m_flyAwayBayDoorTiming.Evaluate(alpha) * self.m_bayDoorMoveDist;
            for (int i = 0; i < self.m_bayDoors.Length; i++)
            {
                Transform door = self.m_bayDoors[i];
                if (door == null)
                    continue;
                door.localPosition = self.m_cachedBayDoorLocalPos[i] + door.right * distance;
            }
        }

        [Restores(Native, "DisableTicking")]
        public static void Disable(ExportDroneSequence self)
        {
            if (!self.IsTicking)
                return;
            var updates = UpdateManager.Instance;
            updates.Remove(ref self.HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
            self.IsTicking = false;
        }
    }
}
