using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors.Modules;
using Core.Grids.Expandable;
using Core.Utils;
using Core.GLVisuals;
using Core.Grids;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par4, area "grids": Core.Grids.GridHelper outline building / drawing, ExpandableGrid text/debug views,
    // GridColliderShape debug drawing.
    public static class P4GridsD
    {
        const string GH = "Core.Grids.GridHelper";

        [Restores(GH, "DrawOutline")]
        public static void GridHelper_DrawOutline(Vector2Int a_offset, List<GridHelper.Outline> a_outlines, float a_size, float a_thickness, Color a_colour, GridHelper.Vector2IntDelegate a_coordsToScreen) {
            Vector3 offset = new Vector3(a_offset.x, -a_offset.y, 0f) * a_size;
            for (int i = 0; i < a_outlines.Count; i++) {
                GridHelper.Outline outline = a_outlines[i];
                Vector2Int from = a_coordsToScreen(outline.From);
                Vector2Int to = a_coordsToScreen(outline.To);
                GLUtils.DrawLine(new Vector3(from.x, from.y, 0f) * a_size + offset, new Vector3(to.x, to.y, 0f) * a_size + offset,
                    a_thickness, a_colour, false, outline.StartCap, outline.EndCap);
            }
        }

        [Restores(GH, "CacheOutline")]
        public static void GridHelper_CacheOutline(List<Vector2Int> a_cells, ref List<GridHelper.Outline> a_vertices) {
            foreach (Vector2Int cell in a_cells) {
                bool noNorth = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.North);
                bool noSouth = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.South);
                bool noEast = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.East);
                bool noWest = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.West);
                bool northEast = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.NorthEast);
                bool southEast = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.SouthEast);
                bool southWest = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.SouthWest);
                bool northWest = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.NorthWest);
                if (noSouth) {
                    a_vertices.Add(new GridHelper.Outline {
                        From = cell,
                        To = cell + new Vector2Int(1, 0),
                        StartCap = northEast | noEast,
                        EndCap = northWest | noWest
                    });
                }
                if (noNorth) {
                    a_vertices.Add(new GridHelper.Outline {
                        From = cell + new Vector2Int(0, -1),
                        To = cell + new Vector2Int(1, -1),
                        StartCap = southEast | noEast,
                        EndCap = southWest | noWest
                    });
                }
                if (noEast) {
                    a_vertices.Add(new GridHelper.Outline {
                        From = cell + new Vector2Int(1, 0),
                        To = cell + new Vector2Int(1, -1),
                        StartCap = northEast | noNorth,
                        EndCap = southEast | noSouth
                    });
                }
                if (noWest) {
                    a_vertices.Add(new GridHelper.Outline {
                        From = cell,
                        To = cell + new Vector2Int(0, -1),
                        StartCap = northWest | noNorth,
                        EndCap = southWest | noSouth
                    });
                }
            }
        }

        [Restores(GH, "DrawOutline")]
        public static void GridHelper_DrawOutline(List<Vector2Int> a_cells, float a_size, float a_thickness, Color a_colour, GridHelper.Vector2IntDelegate a_coordsToScreen) {
            foreach (Vector2Int cell in a_cells) {
                Vector2Int screen = a_coordsToScreen(cell);
                float x = (float)screen.x * a_size;
                float y = (float)screen.y * a_size;
                bool noNorth = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.North);
                bool noSouth = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.South);
                bool noEast = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.East);
                bool noWest = !GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.West);
                bool northEast = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.NorthEast);
                bool southEast = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.SouthEast);
                bool southWest = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.SouthWest);
                bool northWest = GridHelper.HasNeighbour(a_cells, cell, GridHelper.ECardinalDirection.NorthWest);
                if (noSouth) {
                    GLUtils.DrawLine(new Vector3(x, y, 0f), new Vector3(x + a_size, y + 0f, 0f),
                        a_thickness, a_colour, false, noEast | northEast, noWest | northWest);
                }
                if (noNorth) {
                    GLUtils.DrawLine(new Vector3(x + 0f, y + a_size, 0f), new Vector3(x + a_size, y + a_size, 0f),
                        a_thickness, a_colour, false, noEast | southEast, noWest | southWest);
                }
                if (noEast) {
                    GLUtils.DrawLine(new Vector3(x + a_size, y + 0f, 0f), new Vector3(x + a_size, y + a_size, 0f),
                        a_thickness, a_colour, false, noNorth | northEast, noSouth | southEast);
                }
                if (noWest) {
                    GLUtils.DrawLine(new Vector3(x, y, 0f), new Vector3(x + 0f, y + a_size, 0f),
                        a_thickness, a_colour, false, noNorth | northWest, noSouth | southWest);
                }
            }
        }

        // ---------------- Core.Grids.Expandable.ExpandableGrid<T> (text / debug views) ----------------

        const string EG = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(EG, "Print")]
        public static string ExpandableGrid_Print<T>(ExpandableGrid<T> self) {
            StringBuilder sb = new StringBuilder();
            sb.Append(string.Format("{0}x{1}", ExpandableGrid<T>.__f_m_width(self), ExpandableGrid<T>.__f_m_height(self)));
            sb.Append(Environment.NewLine);
            for (int y = 0; y < ExpandableGrid<T>.__f_m_height(self); y++) {
                for (int x = 0; x < ExpandableGrid<T>.__f_m_width(self); x++) {
                    if (self.TryGetData(y * ExpandableGrid<T>.__f_m_width(self) + x, out T data)) {
                        sb.Append(string.Format("[{0}]", data));
                    } else {
                        sb.Append("[-]");
                    }
                }
                sb.Append(Environment.NewLine);
            }
            return sb.ToString();
        }

        [Restores(EG, "Debug_DrawControls")]
        public static void ExpandableGrid_Debug_DrawControls<T>(ExpandableGrid<T> self) {
            GUILayout.Label(string.Format("Size: {0} x {1}", ExpandableGrid<T>.__f_m_width(self), ExpandableGrid<T>.__f_m_height(self)));
        }

        [Restores(EG, "Debug_ProcessRepaint")]
        public static void ExpandableGrid_Debug_ProcessRepaint<T>(ExpandableGrid<T> self) {
            GL.PushMatrix();
            float left = 0f - (float)ExpandableGrid<T>.__f_m_width(self) * 0.5f;
            float top = 0f - (float)ExpandableGrid<T>.__f_m_height(self) * 0.5f;
            GLUtils.GL_DrawRect_Lines(left, top, (float)ExpandableGrid<T>.__f_m_width(self), (float)ExpandableGrid<T>.__f_m_height(self),
                new Color(0.5f, 0.5f, 0.5f, 1f), true, true);
            for (int y = 1; y < ExpandableGrid<T>.__f_m_height(self); y++) {
                GLUtils.GL_DrawLine(left + 0f, (float)y + top, (float)ExpandableGrid<T>.__f_m_width(self) + left, (float)y + top,
                    new Color(0.5f, 0.5f, 0.5f, 0.5f), true);
            }
            for (int x = 1; x < ExpandableGrid<T>.__f_m_width(self); x++) {
                GLUtils.GL_DrawLine((float)x + left, top + 0f, (float)x + left, (float)ExpandableGrid<T>.__f_m_height(self) + top,
                    new Color(0.5f, 0.5f, 0.5f, 0.5f), true);
            }
            GL.PopMatrix();
        }

        // ---------------- Core.Grids.GridColliderShape_*.DebugDrawShape ----------------

        [Restores("Core.Grids.GridColliderShape_2DCircle", "DebugDrawShape")]
        public static void Circle_DebugDrawShape(GridColliderShape_2DCircle self, Vector2 a_localSpaceOffset) {
            Vector2 centre = a_localSpaceOffset + self.pos;
            DebugDrawLineExtensions.DrawCircle(new Vector3(centre.x, 0f, centre.y), Vector3.up, Vector3.forward, self.radius, 16,
                new Color(0f, 1f, 0f, 1f), 0.01f);
        }

        [Restores("Core.Grids.GridColliderShape_AABB", "DebugDrawShape")]
        public static void AABB_DebugDrawShape(GridColliderShape_AABB self, Vector2 a_localSpaceOffset) {
            Vector2[] offsets = GridColliderShape_AABB.__f_debugDrawPointOffsets();
            float prevX = self.extents.x * offsets[0].x + self.pos.x + a_localSpaceOffset.x;
            float prevY = offsets[0].y * self.extents.y + self.pos.y + a_localSpaceOffset.y;
            for (int i = 1; i < 5; i++) {
                Vector2[] points = GridColliderShape_AABB.__f_debugDrawPointOffsets();
                float x = points[i].x * self.extents.x + self.pos.x + a_localSpaceOffset.x;
                float y = points[i].y * self.extents.y + self.pos.y + a_localSpaceOffset.y;
                Debug.DrawLine(new Vector3(prevX, 0f, prevY), new Vector3(x, 0f, y), new Color(1f, 0f, 0f, 1f));
                prevX = x;
                prevY = y;
            }
        }

        [Restores("Core.Grids.GridColliderShape_CardinalDirection", "DebugDrawShape")]
        public static void Cardinal_DebugDrawShape(GridColliderShape_CardinalDirection self, Vector2 a_cellPos) {
            FootprintModule.FootprintColliderFlag flags = GridColliderShape_CardinalDirection.__f_flags(self);
            if (flags == FootprintModule.FootprintColliderFlag.NONE) return;
            if ((flags & FootprintModule.FootprintColliderFlag.IGNORE_PLAYER) != 0) return;
            if ((flags & FootprintModule.FootprintColliderFlag.ALL) == FootprintModule.FootprintColliderFlag.ALL) {
                GridCell.s_commonCellAABB.pos = a_cellPos + GridCell.s_cellAABBHalfExtentV2;
                GridCell.s_commonCellAABB.DebugDrawShape(Vector2.zero);
                return;
            }
            if ((flags & FootprintModule.FootprintColliderFlag.N) != 0) {
                GridColliderShape_AABB shape = GridColliderShape_CardinalDirection.__f_s_cardinalAABBs()[0];
                shape.pos = a_cellPos + GridColliderShape_CardinalDirection.__f_cardinalWSOffsets()[0];
                shape.DebugDrawShape(Vector2.zero);
            }
            if ((flags & FootprintModule.FootprintColliderFlag.E) != 0) {
                GridColliderShape_AABB shape = GridColliderShape_CardinalDirection.__f_s_cardinalAABBs()[1];
                shape.pos = a_cellPos + GridColliderShape_CardinalDirection.__f_cardinalWSOffsets()[1];
                shape.DebugDrawShape(Vector2.zero);
            }
            if ((flags & FootprintModule.FootprintColliderFlag.S) != 0) {
                GridColliderShape_AABB shape = GridColliderShape_CardinalDirection.__f_s_cardinalAABBs()[2];
                shape.pos = a_cellPos + GridColliderShape_CardinalDirection.__f_cardinalWSOffsets()[2];
                shape.DebugDrawShape(Vector2.zero);
            }
            if ((flags & FootprintModule.FootprintColliderFlag.W) != 0) {
                GridColliderShape_AABB shape = GridColliderShape_CardinalDirection.__f_s_cardinalAABBs()[3];
                shape.pos = a_cellPos + GridColliderShape_CardinalDirection.__f_cardinalWSOffsets()[3];
                shape.DebugDrawShape(Vector2.zero);
            }
        }
    }
}
