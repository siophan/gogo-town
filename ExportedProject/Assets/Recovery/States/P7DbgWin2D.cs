using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Debugging;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Utils;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin2: ActorDebugQuickInfo (actor id overlay drawn through the debug quick info).
    public static class P7DbgWin2D
    {
        [Restores("Core.Actors.Debugging.ActorDebugQuickInfo", "Draw")]
        public static void ActorDebugQuickInfo_Draw(ActorDebugQuickInfo self)
        {
            if (SingletonManager<RuntimeManager>.Instance == null)
                return;
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            if (SingletonManager<global::Core.Visuals.VisualManager>.Instance == null)
                return;
            if (!SingletonManager<global::Core.Player.PlayerManager>.Instance.TryGetActorIdToLocalWrapper(1, out global::Core.Input.Wrapper.PlayerWrapper_Local wrapper))
                return;
            NativeParallelHashMap<int, int> visibleCells = CameraGridCull.__f_m_visibleCells(global::Core.Cameras.PlayerCamera.__f_m_cameraGridCull(wrapper.m_cameraModule));
            if (!visibleCells.IsCreated)
                return;
            if (visibleCells.IsEmpty)
                return;

            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> checkedIds))
            {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance[wrapper.LocalId];
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> drawIds))
                {
                    foreach (KeyValue<int, int> pair in visibleCells)
                    {
                        int cellIndex = pair.Key;
                        // approx: inlined Grid2D.UnsafeGetCellAtIndex (m_cells[index])
                        GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex];
                        foreach (int actorId in cell.Actors)
                        {
                            if (!checkedIds.Add(actorId))
                                continue;
                            // approx: inlined ActorManager.TryGetActor (m_actors.TryGetValue)
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor))
                                continue;
                            if (Actor.__f_m_actorType(actor) is ZonedPropActorType)
                                continue;
                            if (!DisabledActors.CanSelectInBuildMode(actorId, 1, true))
                                continue;
                            drawIds.Add(actorId);
                        }
                    }

                    if (SingletonManager<global::Core.Visuals.VisualManager>.Instance.TryGetModule<global::Core.Visuals.ActorVisuals>(out global::Core.Visuals.ActorVisuals visuals))
                    {
                        foreach (int actorId in drawIds)
                            self.DrawId(actorId);
                    }
                }
            }
        }

        [Restores("Core.Actors.Debugging.ActorDebugQuickInfo", "DrawId")]
        public static void ActorDebugQuickInfo_DrawId(ActorDebugQuickInfo self, int a_actorId)
        {
            // approx: inlined ActorManager.TryGetActor (m_actors.TryGetValue)
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor))
                return;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component position))
                return;
            Camera camera = SingletonManager<global::Core.Cameras.CameraManager>.Instance.PrimaryCamera.Camera;
            Vector3 screen = camera.WorldToScreenPoint(position.UnityWorldPosition);
            float screenY = (float)Screen.height - screen.y;
            int depth = 0;
            ActorDebugQuickInfo.GetDepth(a_actorId, ref depth);

            if (ActorDebugQuickInfo.__f_s_style() == null)
            {
                ActorDebugQuickInfo.__f_s_style() = new GUIStyle("Label");
                ActorDebugQuickInfo.__f_s_style().normal.textColor = Color.white;
                ActorDebugQuickInfo.__f_s_style().hover.textColor = Color.white;
                ActorDebugQuickInfo.__f_s_style().fontSize = 10;
                ActorDebugQuickInfo.__f_s_style().alignment = TextAnchor.MiddleCenter;
                ActorDebugQuickInfo.__f_s_style().wordWrap = false;
            }

            string prefix = "";
            for (int i = 0; i < depth; i++)
                prefix = prefix + "-";
            GUIContent content = new GUIContent(string.Format("{0}{1}", prefix, a_actorId));
            Vector2 size = ActorDebugQuickInfo.__f_s_style().CalcSize(content);
            float width = Mathf.Max(size.x, 15f);
            float height = size.y;
            GUI.BeginGroup(new Rect(screen.x, (float)depth * height + screenY, width, height));

            ActorType type = Actor.__f_m_actorType(actor);
            Color color;
            if (type is PropActorType)
                color = new Color(0.28f, 0.07f, 0.14f, 0.5f);
            else if (type is AgentActorType)
                color = new Color(0.16f, 0.29f, 0.29f, 0.5f);
            else if (type is ModuleActorType)
                color = new Color(0.15f, 0.28f, 0.16f, 0.5f);
            else if (type is global::Core.Actors.Dockable.DockableActorType)
                color = new Color(0.28f, 0.26f, 0.14f, 0.5f);
            else
                color = new Color(0f, 0f, 0f, 0.5f);
            GUIHelper.ColouredBox(new Rect(0f, 0f, width, height), color);
            GUI.Label(new Rect(0f, 0f, width, height), content, ActorDebugQuickInfo.__f_s_style());
            GUI.EndGroup();
        }
    }
}
