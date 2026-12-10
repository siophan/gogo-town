using System.IO;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Commands;
using Core.GameEvents.Collections;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Game commands CMD_M..Z, part 1: storage commands (hold / drop invalid / toggle lock / transfer).
    // Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredCmdsB1 {
        const string HOLD = "Core.Commands.CMD_Storage_HoldItem";
        const string DROPINV = "Core.Commands.CMD_Storage_DropInvalidStorage";
        const string TOGGLELOCK = "Core.Commands.CMD_Storage_ToggleLock";
        const string TRANSFER = "Core.Commands.CMD_TransferStorage";

        // Compact int encoding inlined by the game's serializer: -1..253 as one byte (value + 1), else 0xFF + int.
        internal static void WriteCompactInt(BinaryWriter a_writer, int a_value) {
            if (a_value >= -1 && a_value < 254) {
                a_writer.Write((byte)(a_value + 1));
            } else {
                a_writer.Write((byte)0xFF);
                a_writer.Write(a_value);
            }
        }

        internal static int ReadCompactInt(BinaryReader a_reader) {
            int value = a_reader.ReadByte() - 1;
            if (value == 254) value = a_reader.ReadInt32();
            return value;
        }

        // ---------------- CMD_Storage_HoldItem (MsgType 24) ----------------

        [Restores(HOLD, "Run")]
        public static void HoldItem_Run(int a_playerId, int a_actorId) {
            using (CommandPool<CMD_Storage_HoldItem>.Get(a_playerId, out CMD_Storage_HoldItem command)) {
                command.ActorId = a_actorId;
                command.Execute();
            }
        }

        [Restores(HOLD, "SerializeInternal")]
        public static void HoldItem_SerializeInternal(CMD_Storage_HoldItem self, ref SerializerNetworkWrite a_writer) =>
            a_writer.BinaryWriter.Write(self.ActorId);

        [Restores(HOLD, "DeserializeMessageInternal")]
        public static void HoldItem_DeserializeMessageInternal(CMD_Storage_HoldItem self, ref SerializerNetworkRead a_reader) =>
            self.ActorId = a_reader.BinaryReader.ReadInt32();

        // The player's held-item child must be free (HeldActorId <= 0); the child holder then holds ActorId.
        [Restores(HOLD, "ExecuteInternal")]
        public static void HoldItem_ExecuteInternal(CMD_Storage_HoldItem self) {
            if (HoldModule.Component.Components.TryGetInChildren(self.PlayerId, out HoldModule.Component holdC, out int holderId)) {
                if (holdC.HeldActorId < 1) {
                    HoldModule.Component.HoldActor(holderId, self.ActorId);
                }
            }
        }

        [Restores(HOLD, ".ctor")]
        public static void HoldItem_Ctor(CMD_Storage_HoldItem self) { }

        // ---------------- CMD_Storage_DropInvalidStorage (MsgType 23) ----------------

        [Restores(DROPINV, "Run")]
        public static void DropInvalid_Run(int a_playerId, int a_storageId) {
            using (CommandPool<CMD_Storage_DropInvalidStorage>.Get(a_playerId, out CMD_Storage_DropInvalidStorage command)) {
                command.StorageId = a_storageId;
                command.Execute();
            }
        }

        [Restores(DROPINV, "SerializeInternal")]
        public static void DropInvalid_SerializeInternal(CMD_Storage_DropInvalidStorage self, ref SerializerNetworkWrite a_writer) =>
            a_writer.BinaryWriter.Write(self.StorageId);

        [Restores(DROPINV, "DeserializeMessageInternal")]
        public static void DropInvalid_DeserializeMessageInternal(CMD_Storage_DropInvalidStorage self, ref SerializerNetworkRead a_reader) =>
            self.StorageId = a_reader.BinaryReader.ReadInt32();

        [Restores(DROPINV, "ExecuteInternal")]
        public static void DropInvalid_ExecuteInternal(CMD_Storage_DropInvalidStorage self) {
            if (StorageModule.Component.Components.TryGet(self.StorageId, out StorageModule.Component storageC)) {
                storageC.DumpInvalidStorage();
            }
        }

        [Restores(DROPINV, ".ctor")]
        public static void DropInvalid_Ctor(CMD_Storage_DropInvalidStorage self) { }

        // ---------------- CMD_Storage_ToggleLock (MsgType 25) ----------------

        [Restores(TOGGLELOCK, "Run")]
        public static void ToggleLock_Run(int a_playerId, int a_storageId, ItemActorType a_item) {
            using (CommandPool<CMD_Storage_ToggleLock>.Get(a_playerId, out CMD_Storage_ToggleLock command)) {
                command.StorageId = a_storageId;
                command.Item = a_item;
                command.Execute();
            }
        }

        [Restores(TOGGLELOCK, "SerializeInternal")]
        public static void ToggleLock_SerializeInternal(CMD_Storage_ToggleLock self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.StorageId);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Item);
        }

        [Restores(TOGGLELOCK, "DeserializeMessageInternal")]
        public static void ToggleLock_DeserializeMessageInternal(CMD_Storage_ToggleLock self, ref SerializerNetworkRead a_reader) {
            self.StorageId = a_reader.BinaryReader.ReadInt32();
            self.Item = BinaryExtensions.ReadSO<ItemActorType>(a_reader.BinaryReader);
        }

        [Restores(TOGGLELOCK, "ValidateInternal")]
        public static bool ToggleLock_ValidateInternal(CMD_Storage_ToggleLock self) => self.Item != null;

        [Restores(TOGGLELOCK, "ExecuteInternal")]
        public static void ToggleLock_ExecuteInternal(CMD_Storage_ToggleLock self) {
            if (!StorageModule.Component.Components.TryGet(self.StorageId, out StorageModule.Component storageC)) return;
            if (!StorageLockHelper.ToggleLock(ref storageC, self.Item, out bool isLocked)) return;
            storageC.Commit(true);
            if (isLocked) {
                GameEvent_SOAction.Trigger<ItemActorType>("LOCK_STORAGE", self.PlayerId, self.StorageId, self.Item);
            }
        }

        [Restores(TOGGLELOCK, ".ctor")]
        public static void ToggleLock_Ctor(CMD_Storage_ToggleLock self) { }

        // ---------------- CMD_TransferStorage (MsgType 21) ----------------

        [Restores(TRANSFER, "Run")]
        public static void Transfer_Run(int a_playerId, ItemActorType a_item, int a_from, int a_to, int a_quantity) {
            using (CommandPool<CMD_TransferStorage>.Get(a_playerId, out CMD_TransferStorage command)) {
                command.FromStorageId = a_from;
                command.ToStorageId = a_to;
                command.ItemType = a_item;
                command.Quantity = a_quantity;
                command.Execute();
            }
        }

        [Restores(TRANSFER, "SerializeInternal")]
        public static void Transfer_SerializeInternal(CMD_TransferStorage self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.FromStorageId);
            WriteCompactInt(a_writer.BinaryWriter, self.ToStorageId);
            WriteCompactInt(a_writer.BinaryWriter, self.Quantity);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.ItemType);
        }

        [Restores(TRANSFER, "DeserializeMessageInternal")]
        public static void Transfer_DeserializeMessageInternal(CMD_TransferStorage self, ref SerializerNetworkRead a_reader) {
            self.FromStorageId = ReadCompactInt(a_reader.BinaryReader);
            self.ToStorageId = ReadCompactInt(a_reader.BinaryReader);
            self.Quantity = ReadCompactInt(a_reader.BinaryReader);
            self.ItemType = BinaryExtensions.ReadSO<ItemActorType>(a_reader.BinaryReader);
        }

        [Restores(TRANSFER, "ValidateInternal")]
        public static bool Transfer_ValidateInternal(CMD_TransferStorage self) {
            if (self.FromStorageId < 1 || self.ToStorageId < 1) return false;
            return self.ItemType != null;
        }

        [Restores(TRANSFER, "ExecuteInternal")]
        public static void Transfer_ExecuteInternal(CMD_TransferStorage self) =>
            StorageModule.Component.Transfer(self.ItemType, self.FromStorageId, self.ToStorageId, self.Quantity);

        [Restores(TRANSFER, "CanExecute")]
        public static bool Transfer_CanExecute(CMD_TransferStorage self) =>
            StorageModule.Component.CanAdd(self.ToStorageId, self.ItemType, out StorageModule.Component.EAddStatus _);

        [Restores(TRANSFER, ".ctor")]
        public static void Transfer_Ctor(CMD_TransferStorage self) { }
    }
}
