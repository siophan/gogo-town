using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Debugging;
using Core.Items;
using Core.Managers;
using Core.Tools.Extensions;
using Core.Visuals;
using Core.Visuals.Types;
using Unity.Profiling;
using UnityEngine;
using Info = Core.Visuals.Types.VisualItemSorting.StorageCachedInfo;
using SItem = Core.Items.ItemStorage<Core.Actors.Types.ItemActorType>.Item;

namespace GGT.Recovery.States {
    // VisualItemSorting (+StorageCachedInfo): packs the items of a storage into a height map on a thread-pool worker
    // (ProcessThread) and hands the resulting cell positions to the ActorVisual_Item visuals. Translated from
    // VisualItemSorting.txt / VisualItemSorting_NestedType_StorageCachedInfo.txt (+ objdis for the float math).
    public static class R8VisMiscSorting {
        const string VS = "Core.Visuals.Types.VisualItemSorting";
        const string SC = "Core.Visuals.Types.VisualItemSorting/StorageCachedInfo";

        // ======================= VisualItemSorting =======================

        [Restores(VS, ".ctor")]
        public static void Vis_Ctor(VisualItemSorting self) {
            VisualItemSorting.__f_m_storages(self) = new Dictionary<int, Info>();
        }

        [Restores(VS, ".cctor")]
        public static void Vis_Cctor() {
            VisualItemSorting.__f_s_profileMarkerStartSortingStorage() = new ProfilerMarker("VisualItemSorting.StartSortingStorage");
            VisualItemSorting.__f_s_profileMarkerWaitForJobsToComplete() = new ProfilerMarker("VisualItemSorting.WaitForJobsToComplete");
        }

        [Restores(VS, "StartSortingStorage")]
        public static void Vis_StartSortingStorage(VisualItemSorting self, int a_storageId) {
            if (!VisualItemSorting.__f_m_storages(self).TryGetValue(a_storageId, out Info info)) {
                if (StorageModule.Component.Components.TryGet(a_storageId, out StorageModule.Component storageC)) {
                    info = new Info(a_storageId, storageC.StoredItems.Size);
                    VisualItemSorting.__f_m_storages(self)[a_storageId] = info;
                }
            }
            if (info != null) info.StartJob();
        }

        [Restores(VS, "Reset")]
        public static void Vis_Reset(VisualItemSorting self, int a_storageId) {
            VisualItemSorting.__f_m_storages(self).Remove(a_storageId);
        }

        // Native inlines StorageCachedInfo.OnExit.
        [Restores(VS, "Exit")]
        public static void Vis_Exit(VisualItemSorting self) {
            self.WaitForJobsToComplete();
            Info.__f_s_quitting() = true;
            VisualItemSorting.__f_m_storages(self).Clear();
        }

        [Restores(VS, "WaitForJobsToComplete")]
        public static void Vis_WaitForJobsToComplete(VisualItemSorting self) {
            using (VisualItemSorting.__f_s_profileMarkerWaitForJobsToComplete().Auto()) {
                bool waiting = true;
                while (waiting) {
                    waiting = false;
                    foreach (KeyValuePair<int, Info> pair in VisualItemSorting.__f_m_storages(self)) {
                        Info info = pair.Value;
                        if (Info.__f_m_startedJob(info) && !Info.__f_m_finishedJob(info)) { waiting = true; break; }
                    }
                }
                foreach (KeyValuePair<int, Info> pair in VisualItemSorting.__f_m_storages(self)) {
                    Info info = pair.Value;
                    if (!Info.__f_m_startedJob(info) || !Info.__f_m_finishedJob(info)) continue;
                    info.UpdateOutput();
                    Info.__f_m_startedJob(info) = false;
                    Info.__f_m_finishedJob(info) = false;
                }
            }
        }

        // Native inlines StorageCachedInfo.GetStoragePosition.
        [Restores(VS, "GetStoragePosition")]
        public static Vector3 Vis_GetStoragePosition(VisualItemSorting self, ref StorageModule.Component a_component, int a_itemId) {
            if (!VisualItemSorting.__f_m_storages(self).TryGetValue(a_component.ActorId, out Info info)) return -Vector3Int.one;
            if (!info.m_outputPositions.TryGetValue(a_itemId, out Vector3Int pos)) pos = -Vector3Int.one;
            return pos;
        }

        // The native code accumulates into one vector: each offset axis is scaled by the already-offset component.
        [Restores(VS, "GetStoredItemBottomLeftOffset")]
        public static Vector3 Vis_GetStoredItemBottomLeftOffset(VisualItemSorting self, ref StorageModule.Component a_component, int a_actorId) {
            Vector3 pos = self.GetStoragePosition(ref a_component, a_actorId);
            StorageModule source = a_component.Source;
            pos += StorageModule.__f_m_itemVisualXOffset(source) * pos.x;
            pos += StorageModule.__f_m_itemVisualYOffset(source) * pos.y;
            pos += StorageModule.__f_m_itemVisualZOffset(source) * pos.z;
            return pos;
        }

        // Native inlines GetStoredItemBottomLeftOffset, OverrideValue<Vector3>.GetOrElse and ItemSize lookups.
        [Restores(VS, "GetStoredPositionOffset")]
        public static Vector3 Vis_GetStoredPositionOffset(VisualItemSorting self, int a_itemId, int a_storageId, float a_itemUnitSize, bool a_useRotatedValues) {
            if (!StorageModule.Component.Components.TryGet(a_storageId, out StorageModule.Component storageC)) return Vector3.zero;
            if (!ItemSizeModule.Component.Components.TryGet(a_itemId, out ItemSizeModule.Component sizeC)) return Vector3.zero;
            Vector3Int itemSize = ItemSizeModule.__f_m_itemSize(sizeC.Source).m_itemSize;
            Vector3 pos = self.GetStoredItemBottomLeftOffset(ref storageC, a_itemId);
            StorageModule source = storageC.Source;
            Vector3 result = pos * a_itemUnitSize + StorageModule.__f_m_itemVisualPosition(source) + (Vector3)itemSize * a_itemUnitSize * 0.5f;
            if (a_useRotatedValues
                && FootprintModule.Component.Components.TryGet(a_storageId, out FootprintModule.Component footprintC)
                && footprintC.LocalRotation != 0) {
                Core.Common.OverrideValue<Vector3> pivotOverride = StorageModule.__f_m_visualPivotOverride(source);
                Vector3 center = footprintC.GetFootprintCenter();
                Vector3 pivot = pivotOverride.Override ? Core.Common.OverrideValue<Vector3>.__f_m_value(ref pivotOverride) : center;
                Vector2 rotated = Vector2Extensions.RotateAroundPoint(new Vector2(result.x, result.z), new Vector2(pivot.x, pivot.z), footprintC.LocalRotation);
                result.x = rotated.x;
                result.z = rotated.y;
            }
            return result;
        }

        // ======================= StorageCachedInfo =======================

        [Restores(SC, ".cctor")]
        public static void Info_Cctor() {
            Info.__f_s_toDeleteScratch() = new List<int>();
        }

        [Restores(SC, ".ctor")]
        public static void Info_Ctor(Info self, int a_storageId, Vector3Int a_storageSize) {
            self.m_positions = new Dictionary<int, Vector3Int>();
            self.m_positions2 = new Dictionary<int, Vector3Int>();
            self.m_outputPositions = new Dictionary<int, Vector3Int>();
            int area = self.XZStorageArea(a_storageSize);
            self.m_cellHeights = new int[area];
            self.m_cellHeights2 = new int[area];
            self.m_storageSize = a_storageSize;
            self.m_storageId = a_storageId;
        }

        [Restores(SC, "OnExit")]
        public static void Info_OnExit() => Info.__f_s_quitting() = true;

        [Restores(SC, "get_FinishedJob")]
        public static bool Info_GetFinishedJob(Info self) => Info.__f_m_finishedJob(self);
        [Restores(SC, "set_FinishedJob")]
        public static void Info_SetFinishedJob(Info self, bool value) => Info.__f_m_finishedJob(self) = value;
        [Restores(SC, "set_StartedJob")]
        public static void Info_SetStartedJob(Info self, bool value) => Info.__f_m_startedJob(self) = value;

        [Restores(SC, "XZStorageArea")]
        public static int Info_XZStorageArea(Info self, Vector3Int a_storageSize) {
            int x = a_storageSize.x == 0 ? 2 : a_storageSize.x;
            int z = a_storageSize.z == 0 ? 2 : a_storageSize.z;
            return z * x;
        }

        [Restores(SC, "XStorageArea")]
        public static int Info_XStorageArea(Info self, Vector3Int a_storageSize) => a_storageSize.x == 0 ? 2 : a_storageSize.x;

        [Restores(SC, "ZStorageArea")]
        public static int Info_ZStorageArea(Info self, Vector3Int a_storageSize) => a_storageSize.z == 0 ? 2 : a_storageSize.z;

        [Restores(SC, "SetStorageSize")]
        public static void Info_SetStorageSize(Info self, Vector3Int a_storageSize) {
            if (self.m_storageSize == a_storageSize) return;
            int area = self.XZStorageArea(a_storageSize);
            self.m_cellHeights = new int[area];
            self.m_cellHeights2 = new int[area];
            self.m_storageSize = a_storageSize;
        }

        // An axis the storage does not use (size 0) counts as 1.
        [Restores(SC, "GetItemArea")]
        public static int Info_GetItemArea(Info self, Vector3Int a_size) {
            int x = self.m_storageSize.x == 0 ? 1 : a_size.x;
            int y = self.m_storageSize.y == 0 ? 1 : a_size.y;
            int z = self.m_storageSize.z == 0 ? 1 : a_size.z;
            return z * y * x;
        }

        // Largest area first; equal area with a different height compares equal; then by actor type, then by name.
        [Restores(SC, "CompareAreas")]
        public static int Info_CompareAreas(Info self, SItem a_itemA, SItem a_itemB) {
            int areaA = self.GetItemArea(a_itemA.Size);
            int areaB = self.GetItemArea(a_itemB.Size);
            if (areaB < areaA) return -1;
            if (areaB > areaA) return 1;
            if (a_itemB.Size.y != a_itemA.Size.y) return 0;
            if (a_itemA.ActorType == a_itemB.ActorType) return 0;
            if (a_itemA.ActorType == null) return 1;
            if (a_itemB.ActorType == null) return -1;
            return string.CompareOrdinal(a_itemA.Name, a_itemB.Name);
        }

        // Places every item not yet in a_positions at the lowest cell; returns the lowest base height used (-1 if none or
        // if an item did not fit).
        [Restores(SC, "AddItemPositions")]
        public static int Info_AddItemPositions(Info self, Dictionary<int, Vector3Int> a_positions, int[] a_cellHeights) {
            int sizeX = self.XStorageArea(self.m_storageSize);
            int sizeZ = self.ZStorageArea(self.m_storageSize);
            int minHeight = int.MaxValue;
            for (int i = 0; i < self.m_storageItems.Count; i++) {
                SItem item = self.m_storageItems[i];
                if (a_positions.ContainsKey(item.Value)) continue;
                int bestX = 0, bestZ = 0, bestHeight = int.MaxValue;
                bool found = false;
                for (int z = 0; z < sizeZ; z++) {
                    for (int x = 0; x < sizeX; x++) {
                        int height = self.GetBestHeightAt(x, z, item.Size.x, item.Size.z, a_cellHeights);
                        if (height < 0 || height >= bestHeight) continue;
                        bestZ = z;
                        bestX = x;
                        bestHeight = height;
                        found = true;
                    }
                }
                if (!found) return -1;
                minHeight = Math.Min(minHeight, bestHeight);
                int top = item.Size.y + bestHeight;
                for (int z = bestZ; z < bestZ + item.Size.z; z++)
                    for (int x = bestX; x < bestX + item.Size.x; x++)
                        a_cellHeights[z * sizeX + x] = top;
                a_positions.Add(item.Value, new Vector3Int(bestX, bestHeight, bestZ));
            }
            return minHeight == int.MaxValue ? -1 : minHeight;
        }

        [Restores(SC, "GetBestHeightAt")]
        public static int Info_GetBestHeightAt(Info self, int areaX, int areaZ, int itemWidth, int itemDepth, int[] cells) {
            int sizeX = self.XStorageArea(self.m_storageSize);
            int sizeZ = self.ZStorageArea(self.m_storageSize);
            if (areaX + itemWidth > sizeX) return -1;
            if (areaZ + itemDepth > sizeZ) return -1;
            int best = -1;
            for (int x = 0; x < itemWidth; x++)
                for (int z = 0; z < itemDepth; z++)
                    best = Math.Max(cells[(areaZ + z) * sizeX + areaX + x], best);
            return best;
        }

        [Restores(SC, "HasStorageChanged")]
        public static bool Info_HasStorageChanged(Info self) {
            if (self.m_storageItems.Count != self.m_positions.Count) return true;
            foreach (SItem item in self.m_storageItems)
                if (!self.m_positions.ContainsKey(item.Value)) return true;
            return false;
        }

        // Drops the positions of removed items, then settles the remaining items onto the rebuilt height map in item order.
        [Restores(SC, "ProcessDeletedItem")]
        public static void Info_ProcessDeletedItem(Info self) {
            Info.__f_s_toDeleteScratch().Clear();
            foreach (KeyValuePair<int, Vector3Int> pair in self.m_positions) {
                int id = pair.Key;
                bool stillStored = false;
                for (int i = 0; i < self.m_storageItems.Count; i++) {
                    if (self.m_storageItems[i].Value == id) { stillStored = true; break; }
                }
                if (!stillStored) Info.__f_s_toDeleteScratch().Add(id);
            }
            if (Info.__f_s_toDeleteScratch().Count <= 0) return;
            int sizeX = self.XStorageArea(self.m_storageSize);
            foreach (int id in Info.__f_s_toDeleteScratch()) self.m_positions.Remove(id);
            for (int i = 0; i < self.m_cellHeights.Length; i++) self.m_cellHeights[i] = 0;
            for (int i = 0; i < self.m_storageItems.Count; i++) {
                SItem item = self.m_storageItems[i];
                if (!self.m_positions.TryGetValue(item.Value, out Vector3Int pos)) continue;
                int height = -1;
                for (int z = pos.z; z < pos.z + item.Size.z; z++)
                    for (int x = pos.x; x < pos.x + item.Size.x; x++)
                        height = Math.Max(self.m_cellHeights[z * sizeX + x], height);
                pos.y = height;
                self.m_positions[item.Value] = pos;
                for (int z = pos.z; z < pos.z + item.Size.z; z++)
                    for (int x = pos.x; x < pos.x + item.Size.x; x++)
                        self.m_cellHeights[z * sizeX + x] = item.Size.y + height;
            }
        }

        [Restores(SC, "UpdateOutput")]
        public static void Info_UpdateOutput(Info self) {
            self.m_outputPositions.Clear();
            DictionaryExtensions.AddRange(self.m_outputPositions, self.m_positions);
            if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            foreach (KeyValuePair<int, Vector3Int> pair in self.m_positions) {
                if (!visuals.TryGetVisualForActor(pair.Key, out ActorVisual visual)) continue;
                if (!(visual is ActorVisual_Item itemVisual)) continue;
                if (itemVisual.StoragePosCache == pair.Value && itemVisual.StorageIdCache == self.m_storageId) continue;
                itemVisual.StoragePosCache = pair.Value;
                itemVisual.StorageIdCache = self.m_storageId;
                itemVisual.SetDirty(2);
            }
        }

        // Native inlines SetStorageSize.
        [Restores(SC, "StartJob")]
        public static void Info_StartJob(Info self) {
            using (VisualItemSorting.__f_s_profileMarkerStartSortingStorage().Auto()) {
                if (self.m_lastFrameUpdated == Time.frameCount) return;
                if (!StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component storageC)) return;
                ActorItemStorage storage = storageC.StoredItems;
                self.SetStorageSize(storage.Size);
                self.m_lastFrameUpdated = Time.frameCount;
                if (self.m_storageItems == null) self.m_storageItems = new List<SItem>();
                self.m_storageItems.Clear();
                self.m_storageItems.AddRange(storage.Items);
                Info.__f_m_startedJob(self) = true;
                Info.__f_m_finishedJob(self) = false;
                if (Info.__f_s_jobs() == null) {
                    Info.__f_s_quitting() = false;
                    Info.__f_s_jobs() = new ConcurrentQueue<Info>();
                    ThreadPool.QueueUserWorkItem(new WaitCallback(Info.ProcessThread));
                }
                Info.__f_s_jobs().Enqueue(self);
            }
        }

        [Restores(SC, "ProcessThread")]
        public static void Info_ProcessThread(object a_obj) {
            while (!Info.__f_s_quitting()) {
                try {
                    if (Info.__f_s_jobs().TryDequeue(out Info info)) info.ProcessThreadInternal();
                    else Thread.Sleep(1);
                } catch (Exception e) {
                    Log.Error((object)"Error in Visual Item Sorting thread, it's all over boys", (UnityEngine.Object)null);
                    Debug.LogException(e);
                }
            }
            Info.__f_s_jobs() = null;
        }

        // Keeps the incremental layout unless a full re-pack into the second buffers starts lower.
        [Restores(SC, "ProcessThreadInternal")]
        public static void Info_ProcessThreadInternal(Info self) {
            self.m_storageItems.Sort(new Comparison<SItem>(self.CompareAreas));
            if (self.HasStorageChanged()) {
                self.ProcessDeletedItem();
                if (self.HasStorageChanged()) {
                    int height = self.AddItemPositions(self.m_positions, self.m_cellHeights);
                    self.m_positions2.Clear();
                    for (int i = 0; i < self.m_cellHeights2.Length; i++) self.m_cellHeights2[i] = 0;
                    int height2 = self.AddItemPositions(self.m_positions2, self.m_cellHeights2);
                    if (height < 0 || height > height2) {
                        (self.m_positions, self.m_positions2) = (self.m_positions2, self.m_positions);
                        (self.m_cellHeights, self.m_cellHeights2) = (self.m_cellHeights2, self.m_cellHeights);
                    }
                }
            }
            Info.__f_m_finishedJob(self) = true;
        }

        [Restores(SC, "GetStoragePosition")]
        public static Vector3 Info_GetStoragePosition(Info self, int a_itemId) {
            if (!self.m_outputPositions.TryGetValue(a_itemId, out Vector3Int pos)) pos = -Vector3Int.one;
            return pos;
        }
    }
}
