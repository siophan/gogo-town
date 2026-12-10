using System.Collections.Generic;
using Core.Actors.Types;
using Core.Common.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.ImportExport;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.NPC;
using Core.Sandbox;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using Inst = Core.ImportExport.ImportExportSO.Instance;
using Host = Core.ImportExport.ImportExportSO.HostInstance;
using ImportItem = Core.ImportExport.ImportCatalogueSO.ImportItem;
using DroneC = Core.ImportExport.ImportDroneModule.Component;

namespace GGT.Recovery.States {
    // ImportExportSO.Instance / HostInstance / ClientInstance (part B: lifecycle, serialization, pricing, network reads)
    // and ImportItemRequirements. Translated from the Ghidra pseudocode + annotated ISIL of GameAssembly.dll.
    public static class RestoredImportExportB {
        const string INST = "Core.ImportExport.ImportExportSO/Instance";
        const string HOST = "Core.ImportExport.ImportExportSO/HostInstance";
        const string CLIENT = "Core.ImportExport.ImportExportSO/ClientInstance";

        // Natively cached in <>c (b__1_0 / b__1_1).
        static Serializer.ActionRefT<UID, int> s_serializeImportData;
        static Serializer.ActionRefT<int, List<UID>> s_serializeDroneOrders;

        // ---------------- constructors ----------------
        [Restores(INST, ".ctor")]
        public static void InstCtor(Inst self) {
            Inst.__f_m_seenImportItems(self) = new HashSet<UID>();
            Inst.__f_m_currentImportData(self) = new Dictionary<UID, int>();
            Inst.__f_m_pendingDroneOrdersPerPlayer(self) = new Dictionary<int, List<UID>>();
            Inst.__f_m_pendingDroneOrders_old(self) = new List<UID>();
        }

        // Natively only the base (Instance) constructor call.
        [Restores(HOST, ".ctor")]
        public static void HostCtor(Host self) { }

        [Restores(CLIENT, ".ctor")]
        public static void ClientCtor(ImportExportSO.ClientInstance self) { }

        // ---------------- serialization ----------------
        [Restores(INST, "Serialize")]
        public static void Serialize(Inst self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(INST, "SetDefaultValues")]
        public static void SetDefaultValues(Inst self) { }

        [Restores(INST, "SerializeChild")]
        public static void SerializeChild(Inst self, Serializer a_serializer) {
            // RemoveChildList<ExportSlot>(14, 90) twice (inlined: only acts while reading).
            if (a_serializer.IsReading) a_serializer.RemoveChildListRead<ExportSlot>(14, 90);
            if (a_serializer.IsReading) a_serializer.RemoveChildListRead<ExportSlot>(14, 90);
            a_serializer.AddInt(14, ref Inst.__f_m_nextRefreshHour(self), 0);
            a_serializer.RemoveInt(14, 64);
            a_serializer.AddInt(14, ref Inst.__f_m_pendingTickets(self), 0);
            Inst.__f_m_currentImportSaleItem(self).AddSerialize(a_serializer, 14);
            Dictionary<UID, int> importDefault = new Dictionary<UID, int>();
            if (s_serializeImportData == null) s_serializeImportData = SerializeImportDataEntry;
            a_serializer.AddDictionary(14, ref Inst.__f_m_currentImportData(self), importDefault, s_serializeImportData);
            a_serializer.AddInt(14, ref Inst.__f_m_currentImportDroneID_old(self), 0);
            a_serializer.AddFloat(14, ref Inst.__f_m_importDroneTimer_old(self), 0f);
            a_serializer.AddList(14, ref Inst.__f_m_pendingDroneOrders_old(self), new List<UID>());
            a_serializer.AddEnum(14, ref Inst.__f_m_droneState_old(self), ImportDroneModule.EDroneState.Init);
            a_serializer.AddFloat(14, ref Inst.__f_m_droneProgress_old(self), 0f);
            a_serializer.AddFloat(22, ref Inst.__f_m_minutesUntilMiniExport(self), 0f);
            if (a_serializer.IsReading && Inst.__f_m_droneState_old(self) == ImportDroneModule.EDroneState.Init
                && Inst.__f_m_currentImportDroneID_old(self) > 0) {
                Inst.__f_m_droneState_old(self) = ImportDroneModule.EDroneState.Waiting;
            }
            a_serializer.AddHashSet(38, ref Inst.__f_m_seenImportItems(self), new HashSet<UID>());
            Dictionary<int, List<UID>> ordersDefault = new Dictionary<int, List<UID>>();
            if (s_serializeDroneOrders == null) s_serializeDroneOrders = SerializeDroneOrdersEntry;
            a_serializer.AddDictionary(64, ref Inst.__f_m_pendingDroneOrdersPerPlayer(self), ordersDefault, s_serializeDroneOrders);
            if (a_serializer.IsReading && a_serializer.Version < 64 && !a_serializer.IsNetworking) self.DoV4Upgrade();
        }

        // <>c.<SerializeChild>b__1_0
        static void SerializeImportDataEntry(ref UID a_key, ref int a_value, Serializer a_dictSerializer) {
            a_key.AddSerialize(a_dictSerializer, 14);
            a_dictSerializer.AddInt(14, ref a_value, 0);
        }

        // <>c.<SerializeChild>b__1_1
        static void SerializeDroneOrdersEntry(ref int a_key, ref List<UID> a_value, Serializer a_dictSerializer) {
            a_dictSerializer.AddInt(64, ref a_key, 0);
            a_dictSerializer.AddList(64, ref a_value, new List<UID>());
        }

        // Pre-v64 saves: the single-player drone queue moves to player 1, the old drone gets the per-player component data.
        [Restores(INST, "DoV4Upgrade")]
        public static void DoV4Upgrade(Inst self) {
            List<UID> oldOrders = Inst.__f_m_pendingDroneOrders_old(self);
            if (oldOrders != null && oldOrders.Count > 0) {
                Inst.__f_m_pendingDroneOrdersPerPlayer(self).TryAdd(1, new List<UID>());
                foreach (UID id in Inst.__f_m_pendingDroneOrders_old(self)) {
                    Inst.__f_m_pendingDroneOrdersPerPlayer(self)[1].Add(id);
                }
            }
            if (Inst.__f_m_currentImportDroneID_old(self) > 0) {
                if (DroneC.Components.TryGet(Inst.__f_m_currentImportDroneID_old(self), out DroneC droneC)) {
                    droneC.OwnerPlayerId = 1;
                    droneC.DroneSpawnTime = Inst.__f_m_importDroneTimer_old(self);
                    droneC.DroneState = Inst.__f_m_droneState_old(self);
                    Core.Calendar.TimeCounter counter = default;
                    counter.SetTimeRemaining(1);
                    droneC.DroneTimeCounter = counter;
                    droneC.Commit(true);
                }
            }
        }

        // ---------------- properties ----------------
        [Restores(INST, "set_CurrentImportSaleItem")]
        public static void SetCurrentImportSaleItem(Inst self, UID value) {
            Inst.__f_m_currentImportSaleItem(self) = value;
            self.NetworkWrite_ImportReRolled();
        }

        [Restores(INST, "set_PendingTickets")]
        public static void SetPendingTickets(Inst self, int value) {
            Inst.__f_m_pendingTickets(self) = value;
            self.NetworkWrite_PendingTicketsChanged();
        }

        [Restores(INST, "set_NextRefreshHour")]
        public static void SetNextRefreshHour(Inst self, int value) {
            Inst.__f_m_nextRefreshHour(self) = value;
            self.NetworkWrite_RefreshHourChanged();
        }

        [Restores(INST, "ClearPurchaseHistory")]
        public static void ClearPurchaseHistory(Inst self) => Inst.__f_m_currentImportData(self).Clear();

        // ---------------- lifecycle ----------------
        [Restores(INST, "OnCreatedInternal")]
        public static void OnCreatedInternal(Inst self) {
            self.InitNetworking();
            GameEventManager manager = SingletonManager<GameEventManager>.Instance;
            UID eventId = self.Source.OnTicketCollectedEvent.ItemId;
            manager.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(eventId,
                new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.EVENT_OnTicketCollected));
        }

        // RemoveEventListener, then DisposeNetworking (inlined natively).
        [Restores(INST, "OnDisposeInternal")]
        public static void OnDisposeInternal(Inst self) {
            GameEventManager manager = SingletonManager<GameEventManager>.Instance;
            UID eventId = self.Source.OnTicketCollectedEvent.ItemId;
            manager.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(eventId,
                new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.EVENT_OnTicketCollected));
            if (Inst.__f_m_networkMessages(self) != null) {
                Inst.__f_m_networkMessages(self).Unsubscribe();
                Inst.__f_m_networkMessages(self) = null;
            }
        }

        // Ticket notification: "<sprite name=ICON> N" as the AMOUNT parameter of TicketNotificationString.
        [Restores(INST, "EVENT_OnTicketCollected")]
        public static void EVENT_OnTicketCollected(Inst self, UID a_eventId, GameEvent_Tally a_data) {
            ImportExportSO source = self.Source;
            LocalizedString text = source.TicketNotificationString;
            Core.Currency.CurrencyType currency = source.ExportCatalogue.ExportRewardCurrency;
            string amount = "<sprite name=" + currency.m_iconName + "> " + LocalizationUtils.FormatNumber(a_data.Quantity);
            text.AddParameter("AMOUNT", amount);
            self.Source.TicketNotification.Trigger(text);
        }

        // ---------------- queries ----------------
        [Restores(INST, "IsSeen")]
        public static bool IsSeen(Inst self, ImportItem a_item) =>
            Inst.__f_m_seenImportItems(self).Contains(ImportCatalogueSO.ImportItem.__f_m_id(a_item));

        [Restores(INST, "MarkAsSeen")]
        public static void MarkAsSeen(Inst self, ImportItem a_item) =>
            Inst.__f_m_seenImportItems(self).Add(ImportCatalogueSO.ImportItem.__f_m_id(a_item));

        // ImportRequirementsMet inlined natively.
        [Restores(INST, "GetPotentialImports")]
        public static void GetPotentialImports(Inst self, ref List<ImportItem> a_uidList) {
            foreach (ImportItem item in self.Source.ImportCatalogue.m_values) {
                if (!RequirementsMet(item)) continue;
                a_uidList.Add(item);
            }
        }

        [Restores(INST, "ImportRequirementsMet")]
        public static bool ImportRequirementsMet(Inst self, ImportItem a_item) => RequirementsMet(a_item);

        static bool RequirementsMet(ImportItem a_item) {
            if (a_item.Contents.IsHidden) return false;
            if (a_item.RequireSelfDiscovery && !a_item.Contents.IsDiscovered) return false;
            if (a_item.Requirements != null) {
                for (int i = 0; i < a_item.Requirements.Length; i++) {
                    ImportItemRequirements requirement = a_item.Requirements[i];
                    if (!requirement.IsMet()) return false;
                }
            }
            return true;
        }

        [Restores(INST, "FormatPriceString")]
        public static string FormatPriceString(Inst self, int a_cost) => "<sprite name=\"UI_Icon_Coin\">" + a_cost.ToString();

        [Restores(INST, "GetPriceString")]
        public static string GetPriceString(Inst self, ImportItem a_target, out int a_price, out bool a_isOnSale, bool a_getNonSalePrice) {
            int price = self.GetPrice(a_target, out a_isOnSale, a_getNonSalePrice);
            a_price = price;
            return "<sprite name=\"UI_Icon_Coin\">" + price.ToString();
        }

        [Restores(INST, "GetPrice")]
        public static int GetPrice(Inst self, ImportItem a_target, out bool a_isOnSale, bool a_getNonSalePrice) {
            if (SandboxModeHelper.IsSandboxMode) {
                a_isOnSale = false;
                return 0;
            }
            int price = DataSourceValue<int>.GetOrElse(a_target.Cost, 0);
            a_isOnSale = ImportCatalogueSO.ImportItem.__f_m_id(a_target) == Inst.__f_m_currentImportSaleItem(self);
            if (a_isOnSale && !a_getNonSalePrice) {
                price = Mathf.Max(1, Mathf.FloorToInt(price * self.Source.ImportSaleDiscountPercent));
            }
            return price;
        }

        // IsInStock inlined natively.
        [Restores(INST, "CanPurchase")]
        public static bool CanPurchase(Inst self, ImportItem a_target) {
            if (!GameData_Coins.CanAfford(self.GetPrice(a_target, out bool _, false))) return false;
            return InStock(self, a_target);
        }

        [Restores(INST, "IsInStock")]
        public static bool IsInStock(Inst self, ImportItem a_target) => InStock(self, a_target);

        static bool InStock(Inst self, ImportItem a_target) {
            if (SandboxModeHelper.IsSandboxMode || !a_target.HasLimitedQuantityBeforeRestock) return true;
            int limit = DataSourceValue<int>.GetOrElse(a_target.QuantityBeforeRestock, 0);
            return self.GetPurchaseHistoryCount(ImportCatalogueSO.ImportItem.__f_m_id(a_target)) < limit;
        }

        [Restores(INST, "AddToPendingOrder")]
        public static void AddToPendingOrder(Inst self, int a_player, UID a_item) {
            Inst.__f_m_pendingDroneOrdersPerPlayer(self).TryAdd(a_player, new List<UID>());
            Inst.__f_m_pendingDroneOrdersPerPlayer(self)[a_player].Add(a_item);
        }

        // ---------------- networking ----------------
        [Restores(INST, "InitNetworking")]
        public static void InitNetworking(Inst self) {
            Inst.__f_m_networkMessages(self) = new NetworkStatusMessage<Inst.ENetworkEvent>((NetworkMessage.MessageType)90, typeof(Inst));
            Inst.__f_m_networkMessages(self).Register(Inst.ENetworkEvent.RefreshHourChanged, self.NetworkRead_RefreshHourChanged);
            Inst.__f_m_networkMessages(self).Register(Inst.ENetworkEvent.PendingTicketsChanged, self.NetworkRead_PendingTicketsChanged);
            Inst.__f_m_networkMessages(self).Register(Inst.ENetworkEvent.ImportReRolled, self.NetworkRead_ImportReRolled);
            Inst.__f_m_networkMessages(self).Register(Inst.ENetworkEvent.ItemOrdered, self.NetworkRead_ItemOrdered);
            Inst.__f_m_networkMessages(self).Subscribe();
        }

        [Restores(INST, "DisposeNetworking")]
        public static void DisposeNetworking(Inst self) {
            if (Inst.__f_m_networkMessages(self) == null) return;
            Inst.__f_m_networkMessages(self).Unsubscribe();
            Inst.__f_m_networkMessages(self) = null;
        }

        [Restores(INST, "NetworkRead_ImportReRolled")]
        public static void NetworkRead_ImportReRolled(Inst self, SerializerNetworkRead a_obj) {
            System.IO.BinaryReader reader = Serializer.__f_m_br(a_obj);
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            Inst.__f_m_currentImportSaleItem(self) = UID.Create(a, b);
            Inst.__f_m_currentImportData(self).Clear();
        }

        [Restores(INST, "NetworkRead_PendingTicketsChanged")]
        public static void NetworkRead_PendingTicketsChanged(Inst self, SerializerNetworkRead a_obj) =>
            Inst.__f_m_pendingTickets(self) = Serializer.__f_m_br(a_obj).ReadInt32();

        [Restores(INST, "NetworkRead_RefreshHourChanged")]
        public static void NetworkRead_RefreshHourChanged(Inst self, SerializerNetworkRead a_obj) =>
            Inst.__f_m_nextRefreshHour(self) = Serializer.__f_m_br(a_obj).ReadInt32();

        [Restores(INST, "NetworkRead_ItemOrdered")]
        public static void NetworkRead_ItemOrdered(Inst self, SerializerNetworkRead a_obj) {
            System.IO.BinaryReader reader = Serializer.__f_m_br(a_obj);
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            self.AddToPurchaseHistory(UID.Create(a, b));
        }

        // ---------------- ImportItemRequirements ----------------
        // Condition requirements are not implemented natively (ArgumentOutOfRangeException).
        [Restores("Core.ImportExport.ImportItemRequirements", "IsMet")]
        public static bool ImportItemRequirements_IsMet(ref ImportItemRequirements self) {
            switch (self.Requirement) {
                case ImportItemRequirements.ERequirement.PropDiscovered:
                    SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Props props);
                    return props.IsDiscovered(self.ActorType);
                case ImportItemRequirements.ERequirement.TownieJoined:
                    return NPCUtils.HasJoinedTown(self.Townie, out int _);
                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }
    }
}
