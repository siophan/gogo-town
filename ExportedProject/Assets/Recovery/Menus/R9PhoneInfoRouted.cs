using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using UnityEngine;
using CacheItem = Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_RoutedLocationWidget.PlayerLocationCache.CacheItem;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PathResult = Core.Grids.Pathing.PathFindingManager.PathResult;
using PlayerLocationCache = Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_RoutedLocationWidget.PlayerLocationCache;
using PositionC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.Menus
{
    // Native: UIV_RoutedLocationWidget.txt (+ _NestedType_PlayerLocationCache, + _NestedType_CacheItem),
    // objdis 0x1806e0e60 (RefreshPosition), 0x1806e1a90 .. 0x1806e23c1 (CacheItem).
    public static class R9PhoneInfoRouted
    {
        const string W = "Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_RoutedLocationWidget";
        const string CACHE = W + "/PlayerLocationCache";
        const string ITEM = CACHE + "/CacheItem";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // ---------------------------------------------------------------- UIV_RoutedLocationWidget

        [Restores(W, "AddBinds")]
        public static void AddBinds(UIV_RoutedLocationWidget self)
        {
            PlayerLocationCache.StartListen(self.OwnerActorId, self.BindTarget, out self.m_cacheItem);
            self.RefreshPosition();
        }

        [Restores(W, "RemoveBinds")]
        public static void RemoveBinds(UIV_RoutedLocationWidget self)
        {
            if (self.m_cacheItem == null) return;
            self.m_cacheItem.StopListen();
            self.m_cacheItem = null;
        }

        [Restores(W, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIV_RoutedLocationWidget self, float a_deltaTime)
        {
            self.RefreshPosition();
        }

        [Restores(W, "SetHasPosition")]
        public static void SetHasPosition(UIV_RoutedLocationWidget self, bool a_hasPosition)
        {
            self.m_hasPositionContainer.SetActive(a_hasPosition);
            self.m_noPositionContainer.SetActive(!a_hasPosition);
        }

        [Restores(W, "RefreshPosition")]
        public static void RefreshPosition(UIV_RoutedLocationWidget self)
        {
            if (self.m_cacheItem == null || !PositionC.Components.TryGet(self.OwnerActorId, out PositionC ownerC))
            {
                self.m_hasPositionContainer.SetActive(false); // inlined SetHasPosition(false)
                self.m_noPositionContainer.SetActive(true);
                return;
            }

            float dz = self.m_cacheItem.TargetUnityPosition.z - ownerC.UnityWorldPosition.z;
            float dx = self.m_cacheItem.TargetUnityPosition.x - ownerC.UnityWorldPosition.x;
            float angle = Mathf.Atan2(dz, dx);

            PlayerWrapper_Local owner = self.OwnerPlayer;
            float yaw = owner.m_cameraModule.Solver.Rotation.eulerAngles.y;
            RectTransform arrow = self.m_arrow;
            arrow.localRotation = Quaternion.Euler(0f, 0f, (yaw * Mathf.Deg2Rad + angle) * Mathf.Rad2Deg);

            bool hasPosition = self.m_cacheItem.m_pendingPathCount == 0; // inlined CacheItem.HasPosition + SetHasPosition
            self.m_hasPositionContainer.SetActive(hasPosition);
            self.m_noPositionContainer.SetActive(!hasPosition);
        }

        [Restores(W, ".ctor")]
        public static void Ctor(UIV_RoutedLocationWidget self)
        {
        }

        // ---------------------------------------------------------------- PlayerLocationCache

        [Restores(CACHE, ".cctor")]
        public static void Cache_Cctor()
        {
            PlayerLocationCache.m_cacheItems = new HashSet<CacheItem>();
        }

        [Restores(CACHE, "StartListen")]
        public static void Cache_StartListen(int a_from, int a_to, out CacheItem a_item)
        {
            a_item = PlayerLocationCache.GetOrCreate(a_from, a_to);
            a_item.StartListen(); // inlined natively
        }

        [Restores(CACHE, "GetOrCreate")]
        public static CacheItem Cache_GetOrCreate(int a_from, int a_to)
        {
            foreach (CacheItem item in PlayerLocationCache.m_cacheItems)
            {
                if (item.m_from == a_from && item.m_to == a_to) return item; // inlined CacheItem.Is
            }
            CacheItem created = new CacheItem(a_from, a_to);
            PlayerLocationCache.m_cacheItems.Add(created);
            return created;
        }

        // ---------------------------------------------------------------- CacheItem

        [Restores(ITEM, ".cctor")]
        public static void Item_Cctor()
        {
            CacheItem.s_resultsPool = new Stack<PathResult>();
        }

        [Restores(ITEM, ".ctor")]
        public static void Item_Ctor(CacheItem self, int a_from, int a_to)
        {
            self.m_from = a_from;
            self.m_to = a_to;
        }

        [Restores(ITEM, "StartListen")]
        public static void Item_StartListen(CacheItem self)
        {
            if (self.m_listenCount == 0)
            {
                Events.AddEventListener<PositionC>(self.m_from, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnUpdated));
                Events.AddEventListener<PositionC>(self.m_to, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnUpdated));
            }
            self.m_listenCount++;
            self.Update();
        }

        [Restores(ITEM, "StopListen")]
        public static void Item_StopListen(CacheItem self)
        {
            self.m_listenCount--;
            if (self.m_listenCount > 0) return;
            self.m_pendingPathCount = 0;
            Events.RemoveEventListener<PositionC>(self.m_from, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnUpdated));
            Events.RemoveEventListener<PositionC>(self.m_to, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnUpdated));
        }

        [Restores(ITEM, "EVENT_OnUpdated")]
        public static void Item_EVENT_OnUpdated(CacheItem self, int a_actorId)
        {
            self.Update();
        }

        [Restores(ITEM, "Is")]
        public static bool Item_Is(CacheItem self, int a_from, int a_to)
        {
            if (self.m_from != a_from) return false;
            return self.m_to == a_to;
        }

        static int LevelIndexOf(ref PositionC a_component)
        {
            return LevelPosition.__f_m_level(ref PositionC.__f_m_levelPosition(ref a_component)).LevelIndex;
        }

        [Restores(ITEM, "Update")]
        public static void Item_Update(CacheItem self)
        {
            if (!PositionC.Components.TryGet(self.m_from, out PositionC fromC)) return;
            if (!PositionC.Components.TryGet(self.m_to, out PositionC toC)) return;

            int toLevel = LevelIndexOf(ref toC);
            int fromLevel = LevelIndexOf(ref fromC);
            if (toLevel != self.m_lastCheckedToLevel.LevelIndex || fromLevel != self.m_lastCheckedFromLevel.LevelIndex)
            {
                self.m_isOnSameLevel = toLevel == fromLevel;
                if (!self.m_isOnSameLevel)
                {
                    self.RefreshPathfinding(ref fromC, ref toC);
                    fromLevel = LevelIndexOf(ref fromC);
                    toLevel = LevelIndexOf(ref toC);
                }
            }
            self.m_lastCheckedFromLevel.LevelIndex = fromLevel;
            self.m_lastCheckedToLevel.LevelIndex = toLevel;
            if (!self.m_isOnSameLevel) return;
            self.TargetUnityPosition = toC.UnityWorldPosition;
        }

        [Restores(ITEM, "TakePathfindingResult")]
        public static PathResult Item_TakePathfindingResult(CacheItem self)
        {
            if (CacheItem.s_resultsPool.TryPop(out PathResult result)) return result;
            return new PathResult(-1);
        }

        [Restores(ITEM, "RefreshPathfinding")]
        public static void Item_RefreshPathfinding(CacheItem self, ref PositionC a_fromC, ref PositionC a_toC)
        {
            self.m_pendingPathCount++;
            PathFindingManager pathFinding = SingletonManager<GridManager>.Instance.m_pathFinding;
            LevelPosition from = PositionC.__f_m_levelPosition(ref a_fromC);
            LevelPosition to = PositionC.__f_m_levelPosition(ref a_toC);
            if (!CacheItem.s_resultsPool.TryPop(out PathResult result)) result = new PathResult(-1); // inlined TakePathfindingResult
            Action<PathResult> onComplete = new Action<PathResult>(self.OnPathComplete);
            pathFinding.AsyncCalculatePath(from, to, result, onComplete, PathFilter.WALKABLE, PathFilter.WALKABLE, false, 0f);
        }

        [Restores(ITEM, "OnPathComplete")]
        public static void Item_OnPathComplete(CacheItem self, PathResult a_obj)
        {
            int pending = self.m_pendingPathCount - 1;
            if (pending <= 0) pending = 0;
            self.m_pendingPathCount = pending;

            if (!self.m_isOnSameLevel && PositionC.Components.TryGet(self.m_from, out PositionC fromC))
            {
                int fromLevel = LevelIndexOf(ref fromC);
                int index = 0;
                bool found = false;
                while (index < a_obj.Path.Count)
                {
                    PathNode node = a_obj.Path[index];
                    if (LevelPosition.__f_m_level(ref node.LevelPosition).LevelIndex != fromLevel) { found = true; break; }
                    index++;
                }
                if (found && index != 0)
                {
                    PathNode last = a_obj.Path[index - 1];
                    GridManager.Grid grid = fromC.GetGridRef();
                    // inlined LevelPosition.WorldPosition
                    Vector3 position = LevelPosition.__f_m_localOffsetRotation(ref last.LevelPosition) == 0
                        ? LevelPosition.__bf_RawWorldPosition(ref last.LevelPosition)
                        : LevelPosition.__bf_RotatedWorldPosition(ref last.LevelPosition);
                    self.TargetUnityPosition = grid.GridToUnityWorldSpace(position);
                }
            }
            CacheItem.s_resultsPool.Push(a_obj);
        }
    }
}
