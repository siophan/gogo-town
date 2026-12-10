using System;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Debugging;
using Core.Grids;
using Core.Items;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using UnityEngine;
using DockC = Core.Actors.Dockable.DockModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Docking (ISIL DockHelper.txt, DockModule_NestedType_Component.txt; Ghidra for the GetItemDockSize /
    // GetItemSizeInDock / GetRaycastBoundsInUnitySpace / ToRotation / GetHeading family and DockItem).
    public static class RestoredBuildUtilsB {
        const string DH = "Core.Actors.Dockable.DockHelper";
        const string DMC = "Core.Actors.Dockable.DockModule/Component";

        // ---------------- DockModule.Component ----------------

        [Restores(DMC, "SerializeChild")]
        public static void DMC_SerializeChild(ref DockC self, Serializer a_serializer) {
            if ((object)self.Source == null) return;
            a_serializer.AddChildSerialize(43, ref self.Grid, self.Source.CreateGrid);
        }

        [Restores(DMC, "SetDefaultValues")]
        public static void DMC_SetDefaultValues(ref DockC self) { }

        [Restores(DMC, "GetDockHeading")]
        public static Vector3 DMC_GetDockHeading(ref DockC self) {
            Quaternion rotation = PositionUtils.GetRotation(self.ActorId);
            return DockHelper.GetHeading(self.Source.DockType, rotation);
        }

        [Restores(DMC, "GetRaycastBoundsInUnitySpace")]
        public static Bounds DMC_GetRaycastBoundsInUnitySpace(ref DockC self) {
            PosC posC = PosC.Components.Get(self.ActorId);
            Quaternion rotation = PositionUtils.GetRotation(self.ActorId);
            float unit = GlobalVars_Items.GetDockableUnitSize();
            Vector3 storage = self.Source.StorageSizeVec3;
            Vector3 size = new Vector3(storage.x * unit, storage.y * unit, storage.z * unit);
            PositionUtils.GetPosition(self.ActorId);
            Vector3 center = PositionUtils.LocalToWorld(new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f), self.ActorId);
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            center = gridManager.GridToUnityWorldSpace(LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC)), center);
            return BoundsExtensions.RotateBounds(new Bounds(center, size), rotation);
        }

        [Restores(DMC, "DockItem")]
        public static void DMC_DockItem(int a_dockableId, int a_itemId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_itemId, out Actor actor)) return;
            if (!DockC.CanDock(a_dockableId, a_itemId)) return;
            if (!DockC.Components.TryGet(a_dockableId, out DockC dockC)) return;
            Actor.__f_m_actorType(actor).HasModule(out DockableModule dockable);
            if ((object)dockable == null) return;
            if (!dockC.Grid.AddAtFirstAvailableIndex(a_itemId)) return;
            int parentId = Actor.__f_m_parentId(actor);
            if (parentId > 0 && StorageModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out StorageModule.Component storageC)) {
                FluxOp_ItemLaunch.From(a_itemId, Actor.__f_m_parentId(actor), a_dockableId, true);
                storageC.Take(a_itemId);
            }
            dockC.Commit(true);
            Actor.AddChild(dockC.ActorId, a_itemId, true, true, false);
            Vector3 position = dockC.GetItemPosition(a_itemId);
            PosC.SetLocalPosition(a_itemId, position, false);
        }

        [Restores(DMC, "TryDockItem")]
        public static bool DMC_TryDockItem(int a_dockId, int a_actorId, int a_index) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!DockC.CanDock(a_dockId, a_actorId, a_index)) return false;
            if (!DockC.Components.TryGet(a_dockId, out DockC dockC)) return false;
            Actor.__f_m_actorType(actor).HasModule(out DockableModule dockable);
            if ((object)dockable == null) return false;
            if (!dockC.Grid.Add(a_actorId, a_index)) return false;
            if (Actor.__f_m_parentId(actor) > 0 && StorageModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out StorageModule.Component storageC)) {
                FluxOp_ItemLaunch.From(a_actorId, Actor.__f_m_parentId(actor), a_dockId, true);
                storageC.Take(a_actorId);
            }
            dockC.Commit(true);
            Actor.AddChild(dockC.ActorId, a_actorId, true, false, false);
            Vector3 position = dockC.GetItemPosition(a_actorId);
            PosC.SetLocalPosition(a_actorId, position, true);
            return true;
        }

        [Restores(DMC, "TryMoveItem")]
        public static bool DMC_TryMoveItem(int a_dockId, int a_prevDockId, int a_actorId, int a_index) {
            DockC.RemoveDockedItem(a_prevDockId, a_actorId);
            return DockC.TryDockItem(a_dockId, a_actorId, a_index);
        }

        [Restores(DMC, "TryDockItem")]
        public static bool DMC_TryDockItem5(int a_actorId, int a_rotation, int a_previousDockId, int a_newDockId, int a_newDockIndex) {
            if (a_previousDockId > 0) {
                Actor.DetatchDockable(a_actorId);
                DockC.RemoveDockedItem(a_previousDockId, a_actorId);
            }
            DockC.SetRotation(a_actorId, a_newDockId, a_rotation);
            return DockC.TryDockItem(a_newDockId, a_actorId, a_newDockIndex);
        }

        [Restores(DMC, "SetRotation")]
        public static void DMC_SetRotation(int a_dockable, int a_dock, int a_rotation) {
            if (!DockC.Components.TryGet(a_dock, out DockC dockC)) return;
            int dockRotation = PositionUtils.GetFootprintRotation(a_dock);
            if (dockC.Source.DockType != DockGrid.EDockType.Floor) {
                ActorUtils.SetRotation(a_dockable, a_rotation, true);
                return;
            }
            int relative = a_rotation - dockRotation;
            int rotation = ((1 - relative / 360) * 360 + relative) % 360;
            ActorUtils.SetRotation(a_dockable, rotation, true);
        }

        [Restores(DMC, "RemoveDockedItem")]
        public static bool DMC_RemoveDockedItem(int a_dock, int a_dockableId) {
            if (a_dock <= 0) return false;
            if (!DockC.Components.TryGet(a_dock, out DockC dockC)) return false;
            if (!dockC.Grid.RemoveActorFromGrid(a_dockableId, out Vector2Int _)) return false;
            dockC.Commit(true);
            return true;
        }

        [Restores(DMC, "GetItemPosition")]
        public static Vector3 DMC_GetItemPosition(ref DockC self, int a_itemId) {
            if (self.Grid == null) return Vector3.zero;
            float unit = GlobalVars_Items.GetDockableUnitSize();
            if (!self.Grid.TryGetActorLocalPosition(a_itemId, unit, out Vector3 localPosition)) return Vector3.zero;
            RotationModule.Component rotationC = RotationModule.Component.Components.Get(self.ActorId);
            return localPosition.RotatePointAroundPivot(Vector3.zero, rotationC.LocalRotation);
        }

        [Restores(DMC, "CanDock")]
        public static bool DMC_CanDock(int a_dockId, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            ActorType type = Actor.__f_m_actorType(actor);
            if (!(type is DockableActorType)) return false;
            Actor.__f_m_actorType(actor).HasModule(out DockableModule dockable);
            if ((object)dockable == null) return false;
            if (!DockC.Components.TryGet(a_dockId, out DockC dockC)) return false;
            DockGrid grid = dockC.Grid;
            return grid.CanAdd(DockGrid.GetSizeForActor(DockGrid.__f_m_dockType(grid), a_actorId));
        }

        [Restores(DMC, "CanDock")]
        public static bool DMC_CanDockAt(int a_dockId, int a_actor, int a_index) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return false;
            if (!(Actor.__f_m_actorType(actor) is DockableActorType)) return false;
            if (!DockC.Components.TryGet(a_dockId, out DockC dockC)) return false;
            DockGrid grid = dockC.Grid;
            Vector2Int size = DockGrid.GetSizeForActor(DockGrid.__f_m_dockType(grid), a_actor);
            int width = DockGrid.__f_m_realWidth(grid) * 2;
            int y = Mathf.FloorToInt((float)a_index / (float)width);
            int x = a_index - y * DockGrid.__f_m_realWidth(grid) * 2;
            return grid.CanFitAtCoord(size, x, y, a_actor);
        }

        [Restores(DMC, "TempTake")]
        public static void DMC_TempTake(ref DockC self, int a_targetId) {
            if (DockGrid.__f_m_storedActorPositions(self.Grid).TryGetValue(a_targetId, out Vector2Int _))
                Actor.DetatchDockable(a_targetId);
        }

        [Restores(DMC, "TempReturn")]
        public static void DMC_TempReturn(ref DockC self, int a_targetId) {
            if (!DockGrid.__f_m_storedActorPositions(self.Grid).TryGetValue(a_targetId, out Vector2Int _)) return;
            Actor.AddChild(self.ActorId, a_targetId, true, true, false);
            Vector3 position = self.GetItemPosition(a_targetId);
            PosC.SetLocalPosition(a_targetId, position, false);
        }

        // ---------------- DockHelper ----------------

        [Restores(DH, "GetDockType")]
        public static DockGrid.EDockType DH_GetDockType(int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return DockGrid.EDockType.Floor;
            Actor.__f_m_actorType(actor).HasModule(out DockableModule dockable);
            if ((object)dockable == null) return DockGrid.EDockType.Floor;
            return dockable.DockableType;
        }

        [Restores(DH, "GetDockType")]
        public static DockGrid.EDockType DH_GetDockTypeOfType(DockableActorType a_type) {
            a_type.HasModule(out DockableModule dockable);
            if ((object)dockable == null) return DockGrid.EDockType.Floor;
            return dockable.DockableType;
        }

        [Restores(DH, "GetItemDockSize")]
        public static bool DH_GetItemDockSizeOfType(DockableActorType a_type, int a_localRotation, out Vector3Int a_rawSize, out DockGrid.EDockType a_dockType, out Vector2Int a_size2D, out int a_height, out Vector3Int a_size3D) {
            a_dockType = DockGrid.EDockType.Floor;
            a_size2D = Vector2Int.zero;
            a_size3D = Vector3Int.zero;
            a_rawSize = Vector3Int.zero;
            a_height = 0;
            a_type.HasModule(out DockableModule dockable);
            if ((object)dockable == null) return false;
            a_rawSize = dockable.GetSize();
            a_dockType = DockHelper.GetDockType(a_type);
            DockHelper.GetItemDockSize(a_rawSize, a_dockType, a_localRotation, out a_size2D, out a_height, out a_size3D);
            return true;
        }

        [Restores(DH, "GetItemDockSize")]
        public static bool DH_GetItemDockSizeOfActor(int a_actorId, out Vector3Int a_rawSize, out DockGrid.EDockType a_dockType, out Vector2Int a_size2D, out int a_height, out Vector3Int a_size3D) {
            a_dockType = DockGrid.EDockType.Floor;
            a_size2D = Vector2Int.zero;
            a_size3D = Vector3Int.zero;
            a_rawSize = Vector3Int.zero;
            a_height = 0;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            Actor.__f_m_actorType(actor).HasModule(out DockableModule dockable);
            if ((object)dockable == null) return false;
            a_rawSize = dockable.GetSize();
            a_dockType = DockHelper.GetDockType(a_actorId);
            int rotation = 0;
            if (FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC))
                rotation = footprintC.LocalRotation;
            DockHelper.GetItemDockSize(a_rawSize, a_dockType, rotation, out a_size2D, out a_height, out a_size3D);
            return true;
        }

        [Restores(DH, "GetItemDockSize")]
        public static void DH_GetItemDockSize(Vector3Int a_itemSize, DockGrid.EDockType a_dockType, int a_rotation, out Vector2Int a_size2D, out int a_height, out Vector3Int a_size3D) {
            bool quarterTurn = a_rotation == 90 || a_rotation == 270;
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: {
                    int a = quarterTurn ? a_itemSize.z : a_itemSize.x;
                    int b = quarterTurn ? a_itemSize.x : a_itemSize.z;
                    a_height = a_itemSize.y;
                    a_size3D = new Vector3Int(a, a_itemSize.y, b);
                    a_size2D = new Vector2Int(a, b);
                    return;
                }
                case DockGrid.EDockType.Wall: {
                    int a = quarterTurn ? a_itemSize.y : a_itemSize.x;
                    int b = quarterTurn ? a_itemSize.x : a_itemSize.y;
                    a_height = a_itemSize.z;
                    a_size3D = new Vector3Int(a, b, a_itemSize.z);
                    a_size2D = new Vector2Int(a, b);
                    return;
                }
                default:
                    throw new ArgumentOutOfRangeException("a_dockType", a_dockType, null);
            }
        }

        [Restores(DH, "GetItemSizeInDock")]
        public static Vector3Int DH_GetItemSizeInDock(int a_actorId, int a_dockId) {
            if (!DockHelper.GetItemDockSize(a_actorId, out Vector3Int raw, out DockGrid.EDockType dockType, out Vector2Int _, out int _, out Vector3Int size3D))
                return Vector3Int.zero;
            if (!DockC.Components.Has(a_dockId) || dockType != DockGrid.EDockType.Floor) return size3D;
            int dockRotation = PositionUtils.GetFootprintRotation(a_dockId);
            int actorRotation = PositionUtils.GetFootprintRotation(a_actorId);
            int relative = actorRotation - dockRotation;
            int rotation = ((1 - relative / 360) * 360 + relative) % 360;
            if (rotation == 90 || rotation == 270) return new Vector3Int(raw.z, raw.y, raw.x);
            return raw;
        }

        [Restores(DH, "GetItemSizeInDock")]
        public static Vector3Int DH_GetItemSizeInDockOfType(DockableActorType a_dockable, int a_rotation, int a_dockId) {
            if (!DockHelper.GetItemDockSize(a_dockable, a_rotation, out Vector3Int raw, out DockGrid.EDockType dockType, out Vector2Int _, out int _, out Vector3Int size3D))
                return Vector3Int.zero;
            if (!DockC.Components.Has(a_dockId) || dockType != DockGrid.EDockType.Floor) return size3D;
            int dockRotation = PositionUtils.GetFootprintRotation(a_dockId);
            int relative = a_rotation - dockRotation;
            int rotation = ((1 - relative / 360) * 360 + relative) % 360;
            if (rotation == 90 || rotation == 270) return new Vector3Int(raw.z, raw.y, raw.x);
            return raw;
        }

        [Restores(DH, "GetRawItemSize")]
        public static Vector3Int DH_GetRawItemSize(DockableActorType a_type, int a_localRotation) {
            if (DockHelper.GetItemDockSize(a_type, a_localRotation, out Vector3Int raw, out DockGrid.EDockType _, out Vector2Int _, out int _, out Vector3Int _))
                return raw;
            return Vector3Int.zero;
        }

        [Restores(DH, "GetItemSize")]
        public static Vector3Int DH_GetItemSize(int a_actorId) {
            if (DockHelper.GetItemDockSize(a_actorId, out Vector3Int _, out DockGrid.EDockType _, out Vector2Int _, out int _, out Vector3Int size3D))
                return size3D;
            return Vector3Int.zero;
        }

        [Restores(DH, "GetVisualOffset")]
        public static Vector3 DH_GetVisualOffset(Vector3Int a_size, DockGrid.EDockType a_dockType) {
            float unit = GlobalVars_Items.GetDockableUnitSize();
            Vector3 offset = new Vector3(a_size.x * unit * 0.5f, a_size.y * unit * 0.5f, a_size.z * unit * 0.5f);
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: offset.z = 0f; break;
                case DockGrid.EDockType.Wall: offset.y = 0f; break;
                default: throw new ArgumentOutOfRangeException();
            }
            offset.x = 0f;
            return offset;
        }

        [Restores(DH, "SetUnusedAxis")]
        public static Vector3 DH_SetUnusedAxis(Vector3 a_vector3, DockGrid.EDockType a_dockType, float a_value) {
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: a_vector3.y = a_value; break;
                case DockGrid.EDockType.Wall: a_vector3.z = a_value; break;
                default: throw new ArgumentOutOfRangeException();
            }
            return a_vector3;
        }

        [Restores(DH, "StripUnusedAxis")]
        public static Vector3 DH_StripUnusedAxis(Vector3 a_vector3, DockGrid.EDockType a_dockType) {
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: return new Vector3(a_vector3.x, 0f, a_vector3.z);
                case DockGrid.EDockType.Wall: return new Vector3(a_vector3.x, a_vector3.y, 0f);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(DH, "StripUnusedAxisToVec2Int")]
        public static Vector2Int DH_StripUnusedAxisToVec2Int(Vector3Int a_vector3, DockGrid.EDockType a_dockType) {
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: return new Vector2Int(a_vector3.x, a_vector3.z);
                case DockGrid.EDockType.Wall: return new Vector2Int(a_vector3.x, a_vector3.y);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(DH, "DockIntToDockFloat")]
        public static Vector3 DH_DockIntToDockFloat(Vector3Int a_size, DockGrid.EDockType a_dockType) {
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: a_size.y = 0; break;
                case DockGrid.EDockType.Wall: a_size.z = 0; break;
                default: throw new ArgumentOutOfRangeException("a_dockType", a_dockType, null);
            }
            return new Vector3(a_size.x, a_size.y, a_size.z);
        }

        [Restores(DH, "GetRaycastBoundsInUnitySpace")]
        public static Bounds DH_GetRaycastBounds(int a_actorId) {
            int parent = Actor.GetParentActor(a_actorId);
            int dock = -1;
            if (parent != a_actorId && DockC.Components.Has(parent)) dock = parent;
            return DockHelper.GetRaycastBoundsInUnitySpace(a_actorId, dock);
        }

        [Restores(DH, "GetRaycastBoundsInUnitySpace")]
        public static Bounds DH_GetRaycastBoundsInDock(int a_actorId, int a_dockId) {
            DockC.Components.TryGet(a_dockId, out DockC _);
            if (!DockHelper.GetItemDockSize(a_actorId, out Vector3Int raw, out DockGrid.EDockType dockType, out Vector2Int _, out int _, out Vector3Int _))
                Log.Error((object)string.Format("Actor {0} ({1}) is not a valid dockable", a_actorId, ActorUtils.GetActorName(a_actorId, false)));
            PosC posC = PosC.Components.Get(a_actorId);
            float unit = GlobalVars_Items.GetDockableUnitSize();
            Vector3 size = new Vector3(raw.x * unit, raw.y * unit, raw.z * unit);
            Quaternion rotation = PositionUtils.CalculateRotation(a_actorId);
            Vector3 center = PositionUtils.LocalToWorld(Vector3.zero, a_actorId);
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            center = gridManager.GridToUnityWorldSpace(LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC)), center);
            size = DockHelper.SetUnusedAxis(size, dockType, 0.01f);
            return BoundsExtensions.RotateBounds(new Bounds(center, size), rotation);
        }

        [Restores(DH, "GetRaycastBoundsInUnitySpace")]
        public static Bounds DH_GetRaycastBoundsOfType(DockableActorType a_type, Vector3 a_position, int a_worldFootprintRotation, int a_localFootprintRotation) {
            if (!DockHelper.GetItemDockSize(a_type, a_localFootprintRotation, out Vector3Int raw, out DockGrid.EDockType dockType, out Vector2Int _, out int _, out Vector3Int _))
                Log.Error((object)string.Format("{0} is not a valid dockable", a_type));
            float unit = GlobalVars_Items.GetDockableUnitSize();
            Vector3 size = new Vector3(raw.x * unit, raw.y * unit, raw.z * unit);
            size = DockHelper.SetUnusedAxis(size, dockType, 0.01f);
            float yRotation, zRotation;
            if (dockType == DockGrid.EDockType.Wall) {
                yRotation = a_worldFootprintRotation;
                zRotation = a_localFootprintRotation;
            } else {
                yRotation = a_localFootprintRotation;
                zRotation = 0f;
            }
            Quaternion rotation = Quaternion.Euler(0f, yRotation, zRotation);
            return BoundsExtensions.RotateBounds(new Bounds(a_position, size), rotation);
        }

        [Restores(DH, "ToRotation")]
        public static Quaternion DH_ToRotation(DockGrid.EDockType a_dockType, int a_rotation) {
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: return Quaternion.Euler(0f, a_rotation, 0f);
                case DockGrid.EDockType.Wall: return Quaternion.Euler(0f, 0f, a_rotation);
                default: throw new ArgumentOutOfRangeException("a_dockType", a_dockType, null);
            }
        }

        [Restores(DH, "GetHeading")]
        public static Vector3 DH_GetHeading(DockGrid.EDockType a_dockType, Quaternion a_rotation) {
            switch (a_dockType) {
                case DockGrid.EDockType.Floor: return a_rotation * Vector3.up;
                case DockGrid.EDockType.Wall: return a_rotation * Vector3.back;
                default: throw new ArgumentOutOfRangeException();
            }
        }
    }
}
