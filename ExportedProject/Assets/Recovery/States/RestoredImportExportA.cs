using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Pathing;
using Core.ImportExport;
using Core.Managers;
using Core.Networking;
using Core.Common.Data;
using Core.GameEvents.Collections;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using IESO = Core.ImportExport.ImportExportSO;
using Inst = Core.ImportExport.ImportExportSO.Instance;
using Host = Core.ImportExport.ImportExportSO.HostInstance;
using ImportItem = Core.ImportExport.ImportCatalogueSO.ImportItem;
using DroneC = Core.ImportExport.ImportDroneModule.Component;

namespace GGT.Recovery.States {
    // ImportExportSO, ImportExportSO.Instance / HostInstance (part A: purchase / drone / refresh path).
    // Translated from the Ghidra pseudocode + annotated ISIL of GameAssembly.dll.
    public static class RestoredImportExportA {
        const string SO = "Core.ImportExport.ImportExportSO";
        const string INST = "Core.ImportExport.ImportExportSO/Instance";
        const string HOST = "Core.ImportExport.ImportExportSO/HostInstance";

        // ---------------- ImportExportSO ----------------
        [Restores(SO, "GetSalePrice")]
        public static int GetSalePrice(IESO self, int a_price) => Mathf.Max(1, Mathf.FloorToInt(a_price * self.ImportSaleDiscountPercent));

        [Restores(SO, ".ctor")]
        public static void SOCtor(IESO self) {
            self.ImportDroneSpawnTime = 5;
            self.DroneEnterDuration = 2;
            self.DroneDropDuration = 2;
            self.DroneExitDuration = 2;
            self.NumExportSlots = 3;
            self.NumActiveExportSlots = 3;
            self.NumImportSaleSlots = 1;
            self.ImportSaleDiscountPercent = 0.5f;
        }

        // ---------------- Instance: purchase history ----------------
        [Restores(INST, "GetPurchaseHistoryCount")]
        public static int GetPurchaseHistoryCount(Inst self, UID a_id) {
            Dictionary<UID, int> data = Inst.__f_m_currentImportData(self);
            return data.TryGetValue(a_id, out int count) ? count : 0;
        }

        // TryAdd(0), then [id] += 1, then the ItemOrdered network write (inlined natively).
        [Restores(INST, "AddToPurchaseHistory")]
        public static void AddToPurchaseHistory(Inst self, UID a_id) {
            Inst.__f_m_currentImportData(self).TryAdd(a_id, 0);
            Dictionary<UID, int> data = Inst.__f_m_currentImportData(self);
            data[a_id] = data[a_id] + 1;
            NetworkWrite_ItemOrdered(self, a_id);
        }

        // Natively the guard tests ExportCatalogue, then the loop walks ImportCatalogue.Values.
        [Restores(INST, "TryGetImportItem")]
        public static bool TryGetImportItem(Inst self, UID a_uid, out ImportItem a_item) {
            a_item = null;
            if (self.Source.ExportCatalogue == null) return false;
            foreach (ImportItem item in self.Source.ImportCatalogue.m_values) {
                if (ImportCatalogueSO.ImportItem.__f_m_id(item) == a_uid) {
                    a_item = item;
                    return true;
                }
            }
            return false;
        }

        [Restores(INST, "TryGetExportItem")]
        public static bool TryGetExportItem(Inst self, UID a_uid, out ExportCatalogueSO.ExportItem a_item) {
            a_item = default;
            if (self.Source.ExportCatalogue == null) return false;
            foreach (ExportCatalogueSO.ExportItem entry in self.Source.ExportCatalogue.m_values) {
                ExportCatalogueSO.ExportItem item = entry;
                if (ExportCatalogueSO.ExportItem.__f_m_id(ref item) == a_uid) {
                    a_item = item;
                    return true;
                }
            }
            return false;
        }

        [Restores(INST, "TryGetPrice")]
        public static bool TryGetPrice(Inst self, ActorType a_actorType, out int a_price) {
            a_price = 0;
            if (self.Source == null) return false;
            if (self.Source.ImportCatalogue == null) return false;
            foreach (ImportItem item in self.Source.ImportCatalogue.m_values) {
                if (item.Contents.Contains(a_actorType)) {
                    a_price = self.GetPrice(item, out bool _, true);
                    return true;
                }
            }
            return false;
        }

        // ---------------- HostInstance: drones ----------------
        [Restores(HOST, "TryGetActiveDrone")]
        public static bool TryGetActiveDrone(Host self, int a_playerId, out int a_droneId) {
            foreach (int id in DroneC.Components.Actors.Keys) {
                DroneC droneC = DroneC.Components.Get(id);
                if (droneC.OwnerPlayerId == a_playerId && droneC.DroneState != ImportDroneModule.EDroneState.Exiting) {
                    a_droneId = id;
                    return true;
                }
            }
            a_droneId = -1;
            return false;
        }

        [Restores(HOST, "HasPendingOrders")]
        public static bool HasPendingOrders(Host self, int a_playerId) {
            if (!Inst.__f_m_pendingDroneOrdersPerPlayer(self).TryGetValue(a_playerId, out List<UID> orders)) return false;
            return orders.Count > 0;
        }

        // Drone spawned at the nearest walkable cell to the player; the actor creation is the inlined generic
        // ActorManager creation sequence (same steps as ItemActorType.CreateInstance).
        [Restores(HOST, "SpawnImportDrone")]
        public static void SpawnImportDrone(Host self, int a_playerId) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_playerId);
            LevelPosition playerPos = PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref playerPos).LevelIndex];
            if (!grid.TryGetNearestPathablePos(playerPos, out LevelPosition spawnPos, PathFilter.WALKABLE, -1, null, false, -1, false, Array.Empty<Type>())) {
                Log.Error((object)"Unable to find a safe place to spawn the drone....what should we do?", null);
                spawnPos = playerPos;
            }

            ActorManager manager = SingletonManager<ActorManager>.Instance;
            ActorType type = self.Source.ImportDroneActorType;
            string name = type.m_threadSafeName;
            int id = manager.GetNextFreeId();
            type.BeforeCreateInternal(spawnPos, false, 0);
            Actor actor = new Actor(name, id);
            manager.AddActor(actor);
            manager.RegisterActorType(type, actor);
            actor.Init(type, -1, null);
            PositionModule.Component.SetPosition(Actor.__f_m_id(actor), spawnPos, false, false, false);
            actor.OnCreated(true, true);
            Actor.__f_m_actorType(actor).InitChildren(actor, false, false, 0);
            manager.OnActorCreated?.Invoke(actor);

            DroneC droneC = DroneC.Components.Get(Actor.__f_m_id(actor));
            droneC.OwnerPlayerId = a_playerId;
            droneC.DroneSpawnTime = self.Source.ImportDroneSpawnTime;
            droneC.DroneState = ImportDroneModule.EDroneState.Waiting;
            DroneC.Components.Commit(droneC, true);
        }

        [Restores(HOST, "ResetDroneSpawnTimer")]
        public static void ResetDroneSpawnTimer(Host self, int a_droneId) {
            DroneC droneC = DroneC.Components.Get(a_droneId);
            droneC.DroneSpawnTime = self.Source.ImportDroneSpawnTime;
            DroneC.Components.Commit(droneC, true);
        }

        // Applies every pending order of the player at the drone, then clears the player's order list.
        [Restores(HOST, "SpawnDroneContents")]
        public static void SpawnDroneContents(Host self, int a_playerId, int a_droneId) {
            if (!Inst.__f_m_pendingDroneOrdersPerPlayer(self).TryGetValue(a_playerId, out List<UID> orders)) return;
            foreach (UID id in orders) {
                if (self.TryGetImportItem(id, out ImportItem item)) item.OnApply(a_playerId, a_droneId);
            }
            Inst.__f_m_pendingDroneOrdersPerPlayer(self)[a_playerId].Clear();
        }

        [Restores(HOST, "DestroyDrone")]
        public static void DestroyDrone(Host self, int a_droneId) {
            int owner = 1;
            if (DroneC.Components.TryGet(a_droneId, out DroneC droneC) && droneC.OwnerPlayerId != 0) owner = droneC.OwnerPlayerId;
            SingletonManager<ActorManager>.Instance.DestroyActor(a_droneId, false);
            if (self.HasPendingOrders(owner)) self.SpawnImportDrone(owner);
        }

        // MarkAsSeen, GetPrice and ResetDroneSpawnTimer inlined natively; no CanPurchase check here (the command does it).
        [Restores(HOST, "Purchase")]
        public static void Purchase(Host self, int a_playerId, ImportItem a_target) {
            Inst.__f_m_seenImportItems(self).Add(ImportCatalogueSO.ImportItem.__f_m_id(a_target));
            self.AddToPurchaseHistory(ImportCatalogueSO.ImportItem.__f_m_id(a_target));
            int price = self.GetPrice(a_target, out bool _, false);
            Core.GameData.Data.GameData_Coins.AddCoins(-price);
            Core.Managers.Singleton<AchievementStats>.Instance.AddValue(a_playerId, Core.Achievements.AchievementStatUnlock.ECode.IMPORT, -1, 1);
            if (self.TryGetActiveDrone(a_playerId, out int droneId)) {
                DroneC droneC = DroneC.Components.Get(droneId);
                droneC.DroneSpawnTime = self.Source.ImportDroneSpawnTime;
                DroneC.Components.Commit(droneC, true);
            }
            UID id = ImportCatalogueSO.ImportItem.__f_m_id(a_target);
            Inst.__f_m_pendingDroneOrdersPerPlayer(self).TryAdd(a_playerId, new List<UID>());
            Inst.__f_m_pendingDroneOrdersPerPlayer(self)[a_playerId].Add(id);
        }

        // ThreadSafeListPool + Rando.transitory.TryGetRandomElement (inlined natively) over GetPotentialImports.
        [Restores(HOST, "RollImport")]
        public static ImportItem RollImport(Host self) {
            using (ThreadSafeListPool<ImportItem>.Get(out List<ImportItem> imports)) {
                self.GetPotentialImports(ref imports);
                Rando.transitory.TryGetRandomElement(imports, out ImportItem item);
                return item;
            }
        }

        // ---------------- HostInstance: refresh / tickets ----------------
        [Restores(HOST, "IsTimeForRefresh")]
        public static bool IsTimeForRefresh(Host self, int a_totalTimeInHours) {
            int next = Inst.__f_m_nextRefreshHour(self);
            if (next < 1 || next <= a_totalTimeInHours) {
                self.CalculateNextRefreshTime(a_totalTimeInHours);
                return true;
            }
            return false;
        }

        [Restores(HOST, "GetNextHour")]
        public static int GetNextHour(Host self, int a_hour) {
            self.Source.RefreshHour.TryResolve(out DataSourceValue<int>.Data data, true);
            int hours = data.Value;
            return hours == 0 ? a_hour + 1 : hours + a_hour;
        }

        // GetNextHour + NetworkWrite_RefreshHourChanged inlined natively.
        [Restores(HOST, "CalculateNextRefreshTime")]
        public static void CalculateNextRefreshTime(Host self, int a_hour) {
            self.Source.RefreshHour.TryResolve(out DataSourceValue<int>.Data data, true);
            int hours = data.Value;
            Inst.__f_m_nextRefreshHour(self) = (hours == 0 ? 1 : hours) + a_hour;
            NetworkWrite_RefreshHourChanged(self);
        }

        // RollImportSaleSlot, then ClearPurchaseHistory (inlined: m_currentImportData.Clear()).
        [Restores(HOST, "RollImportData")]
        public static void RollImportData(Host self) {
            self.RollImportSaleSlot();
            Inst.__f_m_currentImportData(self).Clear();
        }

        // Field write + NetworkWrite_ImportReRolled inlined natively.
        [Restores(HOST, "RollImportSaleSlot")]
        public static void RollImportSaleSlot(Host self) {
            ImportItem item = self.RollImport();
            Inst.__f_m_currentImportSaleItem(self) = item != null ? ImportCatalogueSO.ImportItem.__f_m_id(item) : UID.Invalid;
            NetworkWrite_ImportReRolled(self);
        }

        // Collects every pending ticket into the export reward currency; the remainder stays pending.
        [Restores(HOST, "ClaimTickets")]
        public static void ClaimTickets(Host self) {
            int pending = Inst.__f_m_pendingTickets(self);
            int remaining = 0;
            Core.Currency.CurrencyType currency = self.Source.ExportCatalogue.ExportRewardCurrency;
            if (currency != null) {
                currency.Collect(1, 1, pending, out int claimed, out UID _);
                GameEvent_Tally.Trigger(self.Source.OnTicketCollectedEvent, 1, claimed, self.Source.GUID);
                remaining = pending - claimed;
            }
            Inst.__f_m_pendingTickets(self) = remaining;
            NetworkWrite_PendingTicketsChanged(self);
        }

        [Restores(HOST, "ClaimTicketQuantity")]
        public static int ClaimTicketQuantity(Host self, int a_quantity) {
            Core.Currency.CurrencyType currency = self.Source.ExportCatalogue.ExportRewardCurrency;
            if (currency == null) return 0;
            currency.Collect(1, 1, a_quantity, out int claimed, out UID _);
            GameEvent_Tally.Trigger(self.Source.OnTicketCollectedEvent, 1, claimed, self.Source.GUID);
            return a_quantity - claimed;
        }

        // ---------------- Instance: network writes ----------------
        [Restores(INST, "NetworkWrite_ItemOrdered")]
        public static void NetworkWrite_ItemOrdered(Inst self, UID a_id) {
            NetworkStatusMessage<Inst.ENetworkEvent> messages = Inst.__f_m_networkMessages(self);
            if (!NetworkStatusMessage.CanSend(messages)) return;
            SerializerNetworkWrite packet = Inst.__f_m_networkMessages(self).PrepareSend((int)Inst.ENetworkEvent.ItemOrdered);
            BinaryExtensions.WriteUID(Serializer.__f_m_bw(packet), a_id);
            Inst.__f_m_networkMessages(self).Send(packet);
        }

        [Restores(INST, "NetworkWrite_RefreshHourChanged")]
        public static void NetworkWrite_RefreshHourChanged(Inst self) {
            NetworkStatusMessage<Inst.ENetworkEvent> messages = Inst.__f_m_networkMessages(self);
            if (!NetworkStatusMessage.CanSend(messages)) return;
            SerializerNetworkWrite packet = Inst.__f_m_networkMessages(self).PrepareSend((int)Inst.ENetworkEvent.RefreshHourChanged);
            Serializer.__f_m_bw(packet).Write(Inst.__f_m_nextRefreshHour(self));
            Inst.__f_m_networkMessages(self).Send(packet);
        }

        [Restores(INST, "NetworkWrite_PendingTicketsChanged")]
        public static void NetworkWrite_PendingTicketsChanged(Inst self) {
            NetworkStatusMessage<Inst.ENetworkEvent> messages = Inst.__f_m_networkMessages(self);
            if (!NetworkStatusMessage.CanSend(messages)) return;
            SerializerNetworkWrite packet = Inst.__f_m_networkMessages(self).PrepareSend((int)Inst.ENetworkEvent.PendingTicketsChanged);
            Serializer.__f_m_bw(packet).Write(Inst.__f_m_pendingTickets(self));
            Inst.__f_m_networkMessages(self).Send(packet);
        }

        [Restores(INST, "NetworkWrite_ImportReRolled")]
        public static void NetworkWrite_ImportReRolled(Inst self) {
            NetworkStatusMessage<Inst.ENetworkEvent> messages = Inst.__f_m_networkMessages(self);
            if (!NetworkStatusMessage.CanSend(messages)) return;
            SerializerNetworkWrite packet = Inst.__f_m_networkMessages(self).PrepareSend((int)Inst.ENetworkEvent.ImportReRolled);
            BinaryExtensions.WriteUID(Serializer.__f_m_bw(packet), Inst.__f_m_currentImportSaleItem(self));
            Inst.__f_m_networkMessages(self).Send(packet);
        }
    }
}
