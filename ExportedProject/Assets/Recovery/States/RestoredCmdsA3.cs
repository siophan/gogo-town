using System.Collections.Generic;
using Core.Achievements;
using Core.Commands;
using Core.Common.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.ImportExport;
using Core.Managers;
using Core.Networking;
using Core.Sandbox;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States {
    // Commands A..L (part 3): CMD_Import_Purchase (MsgType 92).
    // Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredCmdsA3 {
        const string PURCHASE = "Core.Commands.CMD_Import_Purchase";

        // ImportExportSO.Instance.GetPrice(item, out _, false) as inlined natively.
        static int GetPriceInline(ImportExportSO.Instance a_instance, ImportCatalogueSO.ImportItem a_item) {
            if (SandboxModeHelper.IsSandboxMode) return 0;
            int price = DataSourceValue<int>.GetOrElse(a_item.Cost, 0);
            if (ImportCatalogueSO.ImportItem.__f_m_id(a_item) == ImportExportSO.Instance.__f_m_currentImportSaleItem(a_instance)) {
                price = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.FloorToInt(price * a_instance.Source.ImportSaleDiscountPercent));
            }
            return price;
        }

        // ImportExportSO.Instance.IsInStock(item) as inlined natively.
        static bool IsInStockInline(ImportExportSO.Instance a_instance, ImportCatalogueSO.ImportItem a_item) {
            if (SandboxModeHelper.IsSandboxMode || !a_item.HasLimitedQuantityBeforeRestock) return true;
            int limit = DataSourceValue<int>.GetOrElse(a_item.QuantityBeforeRestock, 0);
            return a_instance.GetPurchaseHistoryCount(ImportCatalogueSO.ImportItem.__f_m_id(a_item)) < limit;
        }

        [Restores(PURCHASE, "Run")]
        public static void ImportPurchase_Run(int a_playerId, ImportCatalogueSO.ImportItem a_target) {
            using (CommandPool<CMD_Import_Purchase>.Get(a_playerId, out CMD_Import_Purchase command)) {
                CMD_Import_Purchase.__f_m_target(command) = ImportCatalogueSO.ImportItem.__f_m_id(a_target);
                command.Execute();
            }
        }

        [Restores(PURCHASE, "SerializeInternal")]
        public static void ImportPurchase_SerializeInternal(CMD_Import_Purchase self, ref SerializerNetworkWrite a_writer) =>
            BinaryExtensions.WriteUID(a_writer.BinaryWriter, CMD_Import_Purchase.__f_m_target(self));

        // BinaryExtensions.ReadUID inlined: two Int64 reads into UID.Create.
        [Restores(PURCHASE, "DeserializeMessageInternal")]
        public static void ImportPurchase_DeserializeMessageInternal(CMD_Import_Purchase self, ref SerializerNetworkRead a_reader) {
            long a = a_reader.BinaryReader.ReadInt64();
            long b = a_reader.BinaryReader.ReadInt64();
            CMD_Import_Purchase.__f_m_target(self) = UID.Create(a, b);
        }

        [Restores(PURCHASE, "ValidateInternal")]
        public static bool ImportPurchase_ValidateInternal(CMD_Import_Purchase self) =>
            SingletonManager<GameDataManager>.Instance.m_importExport.TryGetImportItem(CMD_Import_Purchase.__f_m_target(self), out ImportCatalogueSO.ImportItem _);

        // Instance.CanPurchase(item) inlined: affordable price and in stock.
        [Restores(PURCHASE, "CanExecute")]
        public static bool ImportPurchase_CanExecute(CMD_Import_Purchase self) {
            if (!SingletonManager<GameDataManager>.Instance.m_importExport.TryGetImportItem(CMD_Import_Purchase.__f_m_target(self), out ImportCatalogueSO.ImportItem item)) return false;
            if (!PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Purchase_Import)) return false;
            ImportExportSO.Instance instance = SingletonManager<GameDataManager>.Instance.m_importExport;
            if (!GameData_Coins.CanAfford(GetPriceInline(instance, item))) return false;
            return IsInStockInline(instance, item);
        }

        // HostInstance.Purchase inlined: CanPurchase, MarkAsSeen, purchase history, coins, achievement stat, drone spawn timer
        // reset (ResetDroneSpawnTimer inlined) and the player's pending drone order.
        [Restores(PURCHASE, "ExecuteInternal")]
        public static void ImportPurchase_ExecuteInternal(CMD_Import_Purchase self) {
            if (!(SingletonManager<GameDataManager>.Instance.m_importExport is ImportExportSO.HostInstance host)) return;
            if (!host.TryGetImportItem(CMD_Import_Purchase.__f_m_target(self), out ImportCatalogueSO.ImportItem item)) return;
            if (!GameData_Coins.CanAfford(GetPriceInline(host, item))) return;
            if (!IsInStockInline(host, item)) return;
            int playerId = self.PlayerId;
            ImportExportSO.Instance.__f_m_seenImportItems(host).Add(ImportCatalogueSO.ImportItem.__f_m_id(item));
            host.AddToPurchaseHistory(ImportCatalogueSO.ImportItem.__f_m_id(item));
            GameData_Coins.AddCoins(-GetPriceInline(host, item));
            Singleton<AchievementStats>.Instance.AddValue(playerId, AchievementStatUnlock.ECode.IMPORT, -1, 1);
            if (host.TryGetActiveDrone(playerId, out int droneId)) {
                ImportDroneModule.Component droneC = ImportDroneModule.Component.Components.Get(droneId);
                droneC.DroneSpawnTime = host.Source.ImportDroneSpawnTime;
                ImportDroneModule.Component.Components.Commit(droneC, true);
            }
            UID id = ImportCatalogueSO.ImportItem.__f_m_id(item);
            Dictionary<int, List<UID>> orders = ImportExportSO.Instance.__f_m_pendingDroneOrdersPerPlayer(host);
            orders.TryAdd(playerId, new List<UID>());
            ImportExportSO.Instance.__f_m_pendingDroneOrdersPerPlayer(host)[playerId].Add(id);
        }

        [Restores(PURCHASE, ".ctor")]
        public static void ImportPurchase_Ctor(CMD_Import_Purchase self) { }
    }
}
