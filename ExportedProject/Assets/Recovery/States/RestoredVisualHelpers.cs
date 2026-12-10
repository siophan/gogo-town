using System.Collections.Generic;
using Core.Actors;
using Core.Player;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.States {
    // Small helpers the ActorVisuals update loop calls: per-player LOD camera cone, occlusion
    // visibility lookup and nested child enumeration.
    public static class RestoredVisualHelpers {
        [Restores("Core.Visuals.VisualLODCamera", ".cctor")]
        public static void VisualLODCamera_Cctor() {
            VisualLODCamera.__f_s_cameras() = new List<VisualLODCamera.CachedCamera>();
            VisualLODCamera.LODEnabled = true;
        }

        [Restores("Core.Visuals.VisualLODCamera", "Rebuild")]
        public static void VisualLODCamera_Rebuild() {
            var cameras = VisualLODCamera.__f_s_cameras();
            cameras.Clear();
            var players = PlayerManager.Instance;
            if (players == null) return;
            foreach (var wrapper in players.m_localPlayers.Values) {
                var camera = wrapper?.m_cameraModule?.Camera;
                if (camera == null) continue;
                var t = camera.transform;
                float tanHalf = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float aspect = camera.aspect;
                if (!(aspect > 1f)) aspect = 1f;
                cameras.Add(new VisualLODCamera.CachedCamera {
                    Position = t.position, Forward = t.forward, SideExtentPerDepth = aspect * tanHalf,
                });
            }
        }

        [Restores("Core.Visuals.VisualLODCamera", "IsPositionInView")]
        public static bool VisualLODCamera_IsPositionInView(Vector3 worldPos) {
            if (!VisualLODCamera.LODEnabled) return true;
            var cameras = VisualLODCamera.__f_s_cameras();
            if (cameras.Count == 0) return true;
            for (int i = 0; i < cameras.Count; i++) {
                var cam = cameras[i];
                Vector3 d = worldPos - cam.Position;
                float depth = Vector3.Dot(d, cam.Forward);
                if (-2f > depth) continue;                       // k_behindBuffer
                float side = Mathf.Max(depth, 0f) * cam.SideExtentPerDepth + 3f; // k_sideBuffer
                Vector3 perp = d - cam.Forward * depth;
                if (side * side >= perp.sqrMagnitude) return true;
            }
            return false;
        }

        // Only the CPU-side lookup; the GPU query path (Register/Dispatch/readback) is still a placeholder,
        // so nothing is ever registered and every actor reports visible.
        [Restores("Core.Visuals.OcclusionQuerySystem", "IsVisible")]
        public static bool OcclusionQuerySystem_IsVisible(int a_actorId) {
            if (!OcclusionQuerySystem.Enabled) return true;
            var map = OcclusionQuerySystem.__f_s_actorToSlot();
            if (map == null || !map.TryGetValue(a_actorId, out int slot)) return true;
            return OcclusionQuerySystem.__f_s_slotVisible()[slot];
        }

        [Restores("Core.Actors.Actor", "GetChildrenNested")]
        public static void Actor_GetChildrenNested(int a_owner, ref List<int> a_list) {
            if (!ActorManager.Instance.m_actors.TryGetValue(a_owner, out var actor) || actor == null) return;
            var children = Actor.__f_m_children(actor);
            if (children == null) return;
            foreach (int child in children) {
                a_list.Add(child);
                Actor.GetChildrenNested(child, ref a_list);
            }
        }
    }
}
