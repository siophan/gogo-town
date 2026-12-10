using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Types;
using Core.Grids;
using Core.Managers;
using Core.Tools.Extensions;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.WorldSpace;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // ComponentRaycastTargets<T> (ISIL ComponentRaycastTargets`1.txt + objdis): picks actors carrying component T under the cursor.
    // ActorRaycastTargets fields: +0x30 m_activeTargets, +0x38 m_raycastTarget, +0x50 m_potentialTargets, +0x60 Inventory,
    // +0x68 ValidationFunction, +0x70 SortFunction, +0x78 Level.
    public static class R8InvRestRaycast {
        const string C = "Core.UI.Inventory.Modes.ComponentRaycastTargets`1";

        [Restores(C, ".ctor")]
        public static void Ctor<T>(ComponentRaycastTargets<T> self) where T : IActorComponent {
            // native: base .ctor only
        }

        [Restores(C, "ShouldIgnore")]
        public static bool ShouldIgnore<T>(int a_id, Actor a_actor) where T : IActorComponent {
            ActorType type = Actor.__f_m_actorType(a_actor);
            if (type is DockableActorType) return Actor.__f_m_parentId(a_actor) > 0;
            return !(type is PropActorType);
        }

        [Restores(C, "HasSameTargets")]
        public static bool HasSameTargets<T>(List<int> a_targetListA, List<int> a_targetListB) where T : IActorComponent {
            if (a_targetListA.Count != a_targetListB.Count) return false;
            for (int i = 0; i < a_targetListA.Count; i++) {
                if (a_targetListA[i] != a_targetListB[i]) return false;
            }
            return true;
        }

        [Restores(C, "RefreshPotentialTargets")]
        public static bool RefreshPotentialTargets<T>(ComponentRaycastTargets<T> self) where T : IActorComponent {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> visible)) {
                VisualRaycastHelper.TryGetVisibleActorsWithComponent<T>(self.Inventory.OwnerActorId, ref visible, self.ValidationFunction);
                if (visible.SetEquals(self.m_potentialTargets)) return false;
                self.m_potentialTargets.Clear();
                self.m_potentialTargets.AddAll(visible);
                return true;
            }
        }

        [Restores(C, "RefreshTarget")]
        public static bool RefreshTarget<T>(ComponentRaycastTargets<T> self) where T : IActorComponent {
            Camera camera = self.Inventory.OwnerPlayer.m_cameraModule.Camera;
            UIMenu_PlaceStructure menu = (UIMenu_PlaceStructure)self.Inventory.m_parent;
            Vector2 cursor = menu.m_cursorScreenPos;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[self.Level.LevelIndex];
            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                bool hitRaycast = false;
                bool changed;
                bool onlyRaycast = false;
                if (VisualRaycastHelper.DoRaycast(camera, new Vector3(cursor.x, cursor.y, 0f), self.m_potentialTargets, out int target, out string targetName)) {
                    hitRaycast = true;
                    changed = self.SetRaycastTarget(target, targetName); // inlined in native
                    if (self.OnlyShowRaycastTarget(target)) {
                        targets.Add(target);
                        onlyRaycast = true;
                    }
                } else {
                    changed = self.SetRaycastTarget(-1, string.Empty);
                }
                if (!onlyRaycast) {
                    GridManager gridManager = SingletonManager<GridManager>.Instance;
                    PlacementVisual visual = self.Inventory.ValidVisual;
                    int offsetX = Mathf.FloorToInt(visual.PosOffset.x);
                    int offsetZ = Mathf.FloorToInt(visual.PosOffset.z);
                    Vector3 raw = visual.RawGridPosition;
                    Vector3 cell = new Vector3(raw.x - offsetX, 0f, raw.z - offsetZ);
                    HashSet<int> actors = gridManager.GetActorsAtPos(cell, grid);
                    if (actors != null) {
                        foreach (int id in actors) {
                            if (id == target) continue;
                            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                            if (ComponentRaycastTargets<T>.ShouldIgnore(id, actor)) continue; // inlined in native
                            if (Actor.__f_m_actorType(actor) is PropActorType prop && prop.AdditivePropTag == EAdditivePropTag.Wall) continue;
                            if (!actor.HasComponent(typeof(T))) continue;
                            targets.Add(id);
                        }
                    }
                    if (self.SortFunction != null) targets.Sort(self.SortFunction);
                    if (hitRaycast) targets.Insert(0, target);
                }
                if (ComponentRaycastTargets<T>.HasSameTargets(self.m_activeTargets, targets) && !changed) return false; // inlined in native
                self.m_activeTargets.Clear();
                self.m_activeTargets.AddRange(targets);
                return true;
            }
        }
    }
}
