using Core.Commands;
using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.TechTree;
using Core.Utils;

namespace GGT.Recovery.States {
    // The two player commands that spend EGO in the tech tree app (ISIL CMD_TechTree_UnlockPackage.txt,
    // CMD_TechMode_Rebuy.txt): buy a package, buy another copy of a rebuy entry.
    public static class RestoredTechTreeCommands {
        const string UNLOCK = "Core.Commands.CMD_TechTree_UnlockPackage";
        const string REBUY = "Core.Commands.CMD_TechMode_Rebuy";

        // ---- CMD_TechTree_UnlockPackage ----

        [Restores(UNLOCK, ".ctor")]
        public static void Unlock_Ctor(CMD_TechTree_UnlockPackage self) { }

        [Restores(UNLOCK, "Run")]
        public static void Unlock_Run(int a_playerId, UID a_packageId) {
            using (CommandPool<CMD_TechTree_UnlockPackage>.Get(a_playerId, out CMD_TechTree_UnlockPackage command)) {
                command.PackageId = a_packageId;
                command.Execute();
            }
        }

        [Restores(UNLOCK, "SerializeInternal")]
        public static void Unlock_SerializeInternal(CMD_TechTree_UnlockPackage self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteUID(a_writer.BinaryWriter, self.PackageId);
        }

        [Restores(UNLOCK, "DeserializeMessageInternal")]
        public static void Unlock_DeserializeMessageInternal(CMD_TechTree_UnlockPackage self, ref SerializerNetworkRead a_reader) {
            self.PackageId = BinaryExtensions.ReadUID(a_reader.BinaryReader);
        }

        [Restores(UNLOCK, "ValidateInternal")]
        public static bool Unlock_ValidateInternal(CMD_TechTree_UnlockPackage self) => UID.IsValid(self.PackageId);

        [Restores(UNLOCK, "CanExecute")]
        public static bool Unlock_CanExecute(CMD_TechTree_UnlockPackage self) =>
            PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Purchase_EGO);

        [Restores(UNLOCK, "ExecuteInternal")]
        public static void Unlock_ExecuteInternal(CMD_TechTree_UnlockPackage self) {
            CMD_TechTree_UnlockPackage.PurchasePackage(self.PackageId, true);
        }

        // The package cost is taken from the wallet whenever the purchase is allowed; a_subtractCost only decides
        // whether CanPurchasePackage compares the cost with the wallet first.
        [Restores(UNLOCK, "PurchasePackage")]
        public static void Unlock_PurchasePackage(UID a_packageId, bool a_subtractCost) {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null) return;
            if (!techTree.CanPurchasePackage(a_packageId, a_subtractCost, out TechTreeSO.Package package, out GameData_EGO wallet)) return;
            wallet.Value = wallet.Value - package.EGOCost;
            techTree.UnlockPackage(package, false);
        }

        // ---- CMD_TechMode_Rebuy ----

        [Restores(REBUY, ".ctor")]
        public static void Rebuy_Ctor(CMD_TechMode_Rebuy self) { }

        [Restores(REBUY, "Run")]
        public static void Rebuy_Run(int a_playerId, TechTreeRebuySO.Entry a_data) {
            using (CommandPool<CMD_TechMode_Rebuy>.Get(a_playerId, out CMD_TechMode_Rebuy command)) {
                CMD_TechMode_Rebuy.__f_m_dataId(command) = a_data.ID;
                command.Execute();
            }
        }

        [Restores(REBUY, "SerializeInternal")]
        public static void Rebuy_SerializeInternal(CMD_TechMode_Rebuy self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteUID(a_writer.BinaryWriter, CMD_TechMode_Rebuy.__f_m_dataId(self));
        }

        [Restores(REBUY, "DeserializeMessageInternal")]
        public static void Rebuy_DeserializeMessageInternal(CMD_TechMode_Rebuy self, ref SerializerNetworkRead a_reader) {
            CMD_TechMode_Rebuy.__f_m_dataId(self) = BinaryExtensions.ReadUID(a_reader.BinaryReader);
        }

        [Restores(REBUY, "ValidateInternal")]
        public static bool Rebuy_ValidateInternal(CMD_TechMode_Rebuy self) => UID.IsValid(CMD_TechMode_Rebuy.__f_m_dataId(self));

        [Restores(REBUY, "CanExecute")]
        public static bool Rebuy_CanExecute(CMD_TechMode_Rebuy self) =>
            PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Purchase_EGO);

        [Restores(REBUY, "ExecuteInternal")]
        public static void Rebuy_ExecuteInternal(CMD_TechMode_Rebuy self) {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.TechTree;
            if (techTree == null) return;
            TechTreeRebuySO.Instance rebuy = techTree.TechTreeRebuy;
            if (rebuy == null) return;
            rebuy.TryPurchaseEntry(CMD_TechMode_Rebuy.__f_m_dataId(self));
        }
    }
}
