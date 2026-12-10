using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Tools.Extensions;
using Core.UI.WorldSpace;
using Core.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Zone name labels shown while placing (ISIL PlacementVisualLabels.txt, PlacementVisualLabels_NestedType_ZoneShape.txt,
    // floats/branches read from objdis).
    public static class R8PlaceModsLabels {
        const string PVL = "Core.UI.WorldSpace.PlacementVisualLabels";
        const string ZS = "Core.UI.WorldSpace.PlacementVisualLabels/ZoneShape";

        [Restores(PVL, ".ctor")]
        public static void PVL_Ctor(PlacementVisualLabels self) {
            self.m_labelPool = new List<TextMeshPro>();
            self.m_zoneDistances = new Dictionary<int, float>();
            self.m_zoneShapes = new Dictionary<int, PlacementVisualLabels.ZoneShape>();
            self.m_zoneNames = new Dictionary<int, TextMeshPro>();
            self.m_zoneCache = new HashSet<int>();
        }

        [Restores(PVL, "SetVisible")]
        public static void PVL_SetVisible(PlacementVisualLabels self, bool a_isVisible) {
            using (ThreadSafeListPool<MeshRenderer>.Get(out List<MeshRenderer> renderers)) {
                foreach (TextMeshPro label in self.m_zoneNames.Values) {
                    renderers.Clear();
                    label.gameObject.GetComponentsInChildren(false, renderers); // inlined Component.GetComponentsInChildren
                    foreach (MeshRenderer renderer in renderers) renderer.forceRenderingOff = !a_isVisible;
                }
            }
        }

        [Restores(PVL, "Clear")]
        public static void PVL_Clear(PlacementVisualLabels self) {
            self.m_zoneCache.Clear();
            self.m_zoneShapes.Clear();
        }

        [Restores(PVL, "TryAdd")]
        public static void PVL_TryAdd(PlacementVisualLabels self, Vector2Int a_rootPosition, Vector2Int a_gridPosition, LevelData.Level a_level) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                ZonedPropActorType.GetZonesAtPosition(a_gridPosition, a_level, false, ref zones, false);
                foreach (int zoneId in zones) {
                    if (!self.m_zoneShapes.TryGetValue(zoneId, out PlacementVisualLabels.ZoneShape shape)) {
                        shape = default;
                        self.m_zoneShapes[zoneId] = new PlacementVisualLabels.ZoneShape { Cells = new List<Vector2Int>() };
                    }
                    self.m_zoneShapes[zoneId].Cells.Add(a_gridPosition);
                }
                self.m_zoneCache.AddAll(zones);
            }
        }

        [Restores(PVL, "RemoveCurrentZones")]
        public static void PVL_RemoveCurrentZones(PlacementVisualLabels self, HashSet<int> a_validZones) {
            if (a_validZones == null) return;
            foreach (int zoneId in a_validZones) self.m_zoneCache.Remove(zoneId);
        }

        [Restores(PVL, "TryShowZoneNames")]
        public static void PVL_TryShowZoneNames(PlacementVisualLabels self, ELocalPlayerId a_boundPlayerId, Vector2Int a_targetPosition) {
            using (ThreadSafeListPool<TextMeshPro>.Get(out List<TextMeshPro> newLabels))
            using (ThreadSafeListPool<int>.Get(out List<int> staleZones)) {
                staleZones.AddRange(self.m_zoneNames.Keys);
                foreach (int zoneId in self.m_zoneCache) {
                    // Native ignores the TryGetValue result and dereferences the actor directly.
                    SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(zoneId, out Actor actor);
                    ActorType type = actor.ActorType;
                    if (!(type is ZonedPropActorType zoned)) continue;
                    if (!zoned.ShowToastOnEntry) continue;
                    if (self.m_zoneNames.ContainsKey(zoneId)) {
                        staleZones.Remove(zoneId);
                        continue;
                    }
                    TextMeshPro label;
                    if (self.m_labelPool.Count > 0) {
                        label = self.m_labelPool[0];
                        self.m_labelPool.RemoveAt(0);
                        label.gameObject.SetActive(true);
                        label.text = zoned.m_displayName.GetTranslation(ELocalPlayerId.None);
                    } else {
                        label = UnityEngine.Object.Instantiate(self.m_labelPrefab, self.m_textContainer);
                        label.text = zoned.m_displayName.GetTranslation(ELocalPlayerId.None);
                        label.color = new Color(2f, 2f, 2f, 1f);
                    }
                    self.m_zoneNames.Add(zoneId, label);
                    newLabels.Add(label);
                }

                foreach (int zoneId in staleZones) {
                    TextMeshPro label = self.m_zoneNames[zoneId];
                    label.gameObject.SetActive(false);
                    self.m_labelPool.Add(label);
                    self.m_zoneNames.Remove(zoneId);
                }

                foreach (KeyValuePair<int, TextMeshPro> pair in self.m_zoneNames) {
                    if (!self.m_zoneShapes.TryGetValue(pair.Key, out PlacementVisualLabels.ZoneShape shape)) continue;
                    TextMeshPro label = pair.Value;
                    shape.SetBestPosition(a_boundPlayerId, a_targetPosition, newLabels.Contains(label), ref label);
                }
            }
        }

        // ---------------- ZoneShape ----------------

        [Restores(ZS, "SetBestPosition")]
        public static void ZS_SetBestPosition(ref PlacementVisualLabels.ZoneShape self, ELocalPlayerId a_boundPlayerId, Vector2Int a_targetPosition,
                                              bool a_lerp, ref TextMeshPro a_textField) {
            int closest = 0;
            Vector2Int[] corners = self.GetCorners();
            self.GetCornerDistances(corners, a_targetPosition, out closest);
            Vector2Int corner = corners[closest];
            switch (closest) {
                case 0: // top left
                    a_textField.rectTransform.pivot = new Vector2(0f, 1f);
                    a_textField.horizontalAlignment = HorizontalAlignmentOptions.Left;
                    a_textField.verticalAlignment = VerticalAlignmentOptions.Top;
                    corner.y++;
                    break;
                case 1: // top right
                    a_textField.rectTransform.pivot = new Vector2(1f, 1f);
                    a_textField.horizontalAlignment = HorizontalAlignmentOptions.Right;
                    a_textField.verticalAlignment = VerticalAlignmentOptions.Top;
                    corner.y++;
                    corner.x++;
                    break;
                case 2: // bottom right
                    a_textField.rectTransform.pivot = new Vector2(1f, 0f);
                    a_textField.horizontalAlignment = HorizontalAlignmentOptions.Right;
                    a_textField.verticalAlignment = VerticalAlignmentOptions.Bottom;
                    corner.x++;
                    break;
                case 3: // bottom left
                    a_textField.rectTransform.pivot = new Vector2(0f, 0f);
                    a_textField.horizontalAlignment = HorizontalAlignmentOptions.Left;
                    a_textField.verticalAlignment = VerticalAlignmentOptions.Bottom;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[a_boundPlayerId];
            Vector3 world = grid.GridToUnityWorldSpace(new Vector3(corner.x, 0f, corner.y));
            a_textField.transform.position = new Vector3(world.x, 0.1f, world.z);
            if (!a_lerp) return;
            Color color = a_textField.color;
            color.a = 0f;
            a_textField.color = color;
            ((UnityEngine.UI.Graphic)a_textField).DOFade(1f, 0.3f); // DOTweenModuleUI.DOFade(Graphic, ...)
        }

        [Restores(ZS, "GetCornerDistances")]
        public static float[] ZS_GetCornerDistances(ref PlacementVisualLabels.ZoneShape self, Vector2Int[] a_corners, Vector2Int a_position,
                                                    out int a_closestIndex) {
            float[] distances = new float[4];
            float best = float.PositiveInfinity;
            a_closestIndex = -1;
            for (int i = 0; i < a_corners.Length; i++) {
                Vector2Int corner = a_corners[i];
                float dx = corner.x - a_position.x;
                float dy = corner.y - a_position.y;
                distances[i] = (float)Math.Sqrt(dy * dy + dx * dx);
                if (distances[i] < best) {
                    best = distances[i];
                    a_closestIndex = i;
                }
            }
            // A single-cell-wide shape has coincident corners: pick the side by the x of corner 0 (native uses corner 0 for both).
            if (a_corners[0] == a_corners[1]) a_closestIndex = a_corners[0].x <= a_position.x ? 1 : 0;
            if (a_corners[2] == a_corners[3]) a_closestIndex = a_corners[0].x > a_position.x ? 3 : 2;
            return distances;
        }

        [Restores(ZS, "GetCorners")]
        public static Vector2Int[] ZS_GetCorners(ref PlacementVisualLabels.ZoneShape self) {
            Vector2Int[] corners = new Vector2Int[4];
            corners[0] = new Vector2Int(self.Cells[0].x, self.Cells[0].y);
            corners[1] = new Vector2Int(self.Cells[0].x, self.Cells[0].y);
            corners[2] = new Vector2Int(self.Cells[0].x, self.Cells[0].y);
            corners[3] = new Vector2Int(self.Cells[0].x, self.Cells[0].y);
            foreach (Vector2Int cell in self.Cells) {
                if (cell.x <= corners[0].x && cell.y >= corners[0].y) corners[0] = cell; // top left
                if (cell.x >= corners[1].x && cell.y >= corners[1].y) corners[1] = cell; // top right
                if (cell.x >= corners[2].x && cell.y <= corners[2].y) corners[2] = cell; // bottom right
                if (cell.x <= corners[3].x && cell.y <= corners[3].y) corners[3] = cell; // bottom left
            }
            return corners;
        }
    }
}
