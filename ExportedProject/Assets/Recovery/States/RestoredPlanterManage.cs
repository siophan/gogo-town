using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Assets;
using Core.Commands;
using Core.Common;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Seeds;
using Core.Serialization;
using Core.UI.Menus.Manage;
using Core.Utils;
using UnityEngine.AddressableAssets;
using UnityEngine.Pool;

namespace GGT.Recovery.States {
    // Farm-plot seed selection (manage menu) side of PlanterModule, plus the equip command that the
    // manage menu sends (CMD_EquipManagedItem_Planter and its generic bases).
    // Translated from objdump of GameAssembly.dll (addresses per method below).
    public static class RestoredPlanterManage {
        const string PC = "Core.Actors.Modules.PlanterModule/Component";
        const string DI = "Core.Actors.Modules.PlanterModule/Component/DisplayItem";
        const string CP = "Core.Commands.CMD_EquipManagedItem_Planter";
        const string C3 = "Core.Commands.CMD_EquipManagedItem`3";
        const string SO = "Core.Commands.CMD_EquipManagedItem_SO`2";

        // ---------------- PlanterModule.Component ----------------

        // 0x180e00270. IChildSerializer: seed (added in version 14) then HasTakenRoot.
        [Restores(PC, "SerializeChild")]
        public static void SerializeChild(ref PlanterModule.Component self, Serializer a_serializer) {
            a_serializer.AddSO<SeedType>(14, ref self.PlantedSeed, null);
            a_serializer.AddBool(14, ref self.HasTakenRoot, false);
        }

        // 0x180e004f0. The index is ignored: a planter has a single slot and it is "managed" once a seed is set.
        [Restores(PC, "IsSlotManaged")]
        public static bool IsSlotManaged(ref PlanterModule.Component self, int a_index) => self.PlantedSeed;

        // 0x180e005c0. Always succeeds; boxes a DisplayItem around PlantedSeed even when it is null.
        [Restores(PC, "TryGetEquippedItem")]
        public static bool TryGetEquippedItem(ref PlanterModule.Component self, int a_guid, out IManageItem a_item) {
            a_item = new PlanterModule.Component.DisplayItem(self.PlantedSeed);
            return true;
        }

        // 0x180e006c0. GrowDefSO.m_displayName (+0x30) of the planted seed, else LocalizedString.Empty.
        [Restores(PC, "GetEquippedLabel")]
        public static LocalizedString GetEquippedLabel(ref PlanterModule.Component self, int a_index) {
            if (self.PlantedSeed) return self.PlantedSeed.m_displayName;
            return LocalizedString.Empty;
        }

        // 0x180e00800.
        [Restores(PC, "GetEquippedSubLabel")]
        public static LocalizedString GetEquippedSubLabel(ref PlanterModule.Component self, int a_guid) => LocalizedString.Empty;

        // 0x180e00870. SeedType.m_icon (+0xA0).
        [Restores(PC, "GetEquippedIcon")]
        public static AssetReferenceSprite GetEquippedIcon(ref PlanterModule.Component self, int a_index) {
            if (self.PlantedSeed) return self.PlantedSeed.m_icon;
            return null;
        }

        // 0x180e00960.
        [Restores(PC, "GetSlotHeaderLabel")]
        public static LocalizedString GetSlotHeaderLabel(ref PlanterModule.Component self, int a_guid) =>
            new LocalizedString("UI/Manage/Slots/Planter");

        // 0x180e009c0 (2256 bytes). Builds the seed list for the manage menu:
        //   - nothing at all unless the seed inventory game data exists;
        //   - when a seed is planted: an empty item (clear the plot) followed by the planted seed;
        //   - DebugOptions.InfiniteSeeds: every SeedType asset, else the inventory's available seeds
        //     (GetAvailable(true): hide zero counts), skipping the one already planted.
        [Restores(PC, "PopulateDisplayItems")]
        public static void PopulateDisplayItems(ref PlanterModule.Component self, int a_guid, ref List<IManageItem> a_results) {
            GameData_Inventory_SeedType inventory = null;
            // Native reads SingletonManager<GameDataManager>'s static instance directly (NRE when null).
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out inventory)) return;

            if (self.PlantedSeed) {
                a_results.Add(new PlanterModule.Component.DisplayItem(null));
                a_results.Add(new PlanterModule.Component.DisplayItem(self.PlantedSeed));
            }

            if (DebugOptions.InfiniteSeeds) {
                foreach (SeedType seed in SingletonManager<AssetManager>.Instance.GetAssetsOfType<SeedType>()) {
                    // Native dereferences seed.GUID without a null check (NRE on a null list entry).
                    if (self.PlantedSeed && self.PlantedSeed.GUID == seed.GUID) continue;
                    a_results.Add(new PlanterModule.Component.DisplayItem(seed));
                }
                return;
            }

            foreach (UID uid in inventory.GetAvailable(true)) {
                if (self.PlantedSeed && self.PlantedSeed.GUID == uid) continue;
                a_results.Add(new PlanterModule.Component.DisplayItem(AssetManager.GetAssetWithUID<SeedType>(uid)));
            }
        }

        // 0x180e01610. Unity == between the item's seed and the planted seed (null == null is "equipped":
        // the empty item counts as equipped on an empty plot). A null item NREs on GetType natively too.
        [Restores(PC, "IsEquipped")]
        public static bool IsEquipped(ref PlanterModule.Component self, int a_guid, IManageItem a_item) {
            if (a_item is PlanterModule.Component.DisplayItem displayItem)
                return displayItem.Item == self.PlantedSeed;
            throw new Exception(string.Format("Invalid manage item type. Got {0}, expected {1}",
                a_item.GetType(), typeof(PlanterModule.Component.DisplayItem)));
        }

        // 0x180e01840 + d__43::MoveNext (0x180d2c4c0, shared with the Fitout / UserIcon slot iterators).
        // approx: the native getter returns the compiler-generated <get_AllSlotGuids>d__43 (copy of `this`,
        // state -2); that class cannot be named from C#, so a local iterator with the same sequence is
        // returned instead. Native MoveNext yields exactly one slot guid, 0, and never reads the copy.
        [Restores(PC, "get_AllSlotGuids")]
        public static IEnumerable<int> get_AllSlotGuids(ref PlanterModule.Component self) => AllSlotGuidsIterator();

        static IEnumerable<int> AllSlotGuidsIterator() {
            yield return 0;
        }

        // ---------------- PlanterModule.Component.DisplayItem ----------------

        // Item = a_item (inlined at every native call site).
        [Restores(DI, ".ctor")]
        public static void DisplayItem_Ctor(ref PlanterModule.Component.DisplayItem self, SeedType a_item) => self.Item = a_item;

        // 0x180e019e0.
        [Restores(DI, "get_DisplayName")]
        public static LocalizedString DisplayItem_get_DisplayName(ref PlanterModule.Component.DisplayItem self) {
            if (self.Item) return self.Item.m_displayName;
            return LocalizedString.Empty;
        }

        // 0x180e01b20.
        [Restores(DI, "get_Icon")]
        public static AssetReferenceSprite DisplayItem_get_Icon(ref PlanterModule.Component.DisplayItem self) {
            if (self.Item) return self.Item.m_icon;
            return null;
        }

        // 0x180e01c10. -1 for the empty item, 1 with infinite seeds, else the inventory count
        // (virtual GameData_Inventory<SeedType>.GetCount(UID)). The TryGetData result is ignored natively:
        // a missing inventory NREs.
        [Restores(DI, "get_Quantity")]
        public static int DisplayItem_get_Quantity(ref PlanterModule.Component.DisplayItem self) {
            if (!self.Item) return -1;
            if (DebugOptions.InfiniteSeeds) return 1;
            GameData_Inventory_SeedType inventory = null;
            SingletonManager<GameDataManager>.Instance.TryGetData(out inventory);
            return inventory.GetCount(self.Item.GUID);
        }

        // 0x180e01de0.
        [Restores(DI, "get_IsEmpty")]
        public static bool DisplayItem_get_IsEmpty(ref PlanterModule.Component.DisplayItem self) => self.Item == null;

        // 0x180e01eb0: tail call.
        [Restores(DI, "EquipItem")]
        public static void DisplayItem_EquipItem(ref PlanterModule.Component.DisplayItem self, int a_target, int a_slotId, int a_agentId) =>
            CMD_EquipManagedItem_Planter.Run(a_target, a_slotId, a_agentId, self.Item);

        // ---------------- CMD_EquipManagedItem_Planter ----------------

        // 0x180c9dac0. PlayerId (CommandBase +0x10) is passed as the agent id.
        [Restores(CP, "EquipInternal")]
        public static void Planter_EquipInternal(CMD_EquipManagedItem_Planter self, ref PlanterModule.Component a_component) =>
            a_component.EquipItem(self.SlotId, self.PlayerId, self.Data);

        // 0x180c9db50. Set(target, slot) and the Data store are inlined natively.
        [Restores(CP, "Run")]
        public static void Planter_Run(int a_target, int a_slotId, int a_agentId, SeedType a_value) {
            using (CommandPool<CMD_EquipManagedItem_Planter>.Get(a_agentId, out CMD_EquipManagedItem_Planter command)) {
                command.Set(a_target, a_slotId);
                command.Data = a_value;
                command.Execute();
            }
        }

        // ---------------- CMD_EquipManagedItem_SO<T, TComponent> ----------------

        // 0x181ba72b0.
        [Restores(SO, "SerializeData")]
        public static void SO_SerializeData<T, TComponent>(CMD_EquipManagedItem_SO<T, TComponent> self, ref SerializerNetworkWrite a_writer)
            where T : ScriptableObjectWithGUID where TComponent : struct, IActorComponent, IManaged<T> =>
            BinaryExtensions.WriteSO(Serializer.__f_m_bw(a_writer), self.Data);

        // 0x181ba72f0. BinaryReader.ReadInt32 (vslot 15) then AssetManager.GetSOByNetworkIndex(index, null).
        [Restores(SO, "DeserializeData")]
        public static void SO_DeserializeData<T, TComponent>(CMD_EquipManagedItem_SO<T, TComponent> self, ref SerializerNetworkRead a_reader)
            where T : ScriptableObjectWithGUID where TComponent : struct, IActorComponent, IManaged<T> {
            int index = Serializer.__f_m_br(a_reader).ReadInt32();
            self.Data = SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<T>(index, null);
        }

        // ---------------- CMD_EquipManagedItem<TIn, TOut, TComponent> ----------------

        // 0x181ba7490.
        [Restores(C3, "Set")]
        public static void C3_Set<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self, int a_targetId, int a_slotId)
            where TComponent : struct, IActorComponent, IManaged<TOut> {
            self.TargetId = a_targetId;
            self.SlotId = a_slotId;
        }

        // 0x181ba74a0. Ids use the inlined compact int encoding: -1..253 as one byte (value + 1),
        // anything else as 0xFF followed by the full int.
        [Restores(C3, "SerializeInternal")]
        public static void C3_SerializeInternal<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self, ref SerializerNetworkWrite a_writer)
            where TComponent : struct, IActorComponent, IManaged<TOut> {
            WriteCompactInt(Serializer.__f_m_bw(a_writer), self.TargetId);
            WriteCompactInt(Serializer.__f_m_bw(a_writer), self.SlotId);
            self.SerializeData(ref a_writer);
        }

        static void WriteCompactInt(System.IO.BinaryWriter a_writer, int a_value) {
            if (a_value >= -1 && a_value < 254) {
                a_writer.Write((byte)(a_value + 1));
            } else {
                a_writer.Write((byte)0xFF);
                a_writer.Write(a_value);
            }
        }

        static int ReadCompactInt(System.IO.BinaryReader a_reader) {
            int value = a_reader.ReadByte() - 1;
            if (value == 254) value = a_reader.ReadInt32();
            return value;
        }

        // 0x181ba75f0.
        [Restores(C3, "DeserializeMessageInternal")]
        public static void C3_DeserializeMessageInternal<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self, ref SerializerNetworkRead a_reader)
            where TComponent : struct, IActorComponent, IManaged<TOut> {
            self.TargetId = ReadCompactInt(Serializer.__f_m_br(a_reader));
            self.SlotId = ReadCompactInt(Serializer.__f_m_br(a_reader));
            self.DeserializeData(ref a_reader);
        }

        // 0x180c9ae10 (shared body).
        [Restores(C3, "ValidateInternal")]
        public static bool C3_ValidateInternal<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<TOut> => self.TargetId > 0;

        // 0x180c86670 (shared body): tail call to the abstract MsgType.
        [Restores(C3, "get_NetworkMessageType")]
        public static NetworkMessage.MessageType C3_get_NetworkMessageType<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<TOut> => self.MsgType;

        // 0x180ca1590 (shared with CMD_Manage_SetManagedOutput).
        [Restores(C3, "CanExecute")]
        public static bool C3_CanExecute<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<TOut> =>
            PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Manage);

        // Core.Networking.PlayerPermissionSO::HasPermission(int, EMPPermission) @ 0x180979680. The base
        // CanExecute above needs it (it was a placeholder returning false, which blocked every equip command).
        // Outside co-op, and always for player 1 (the host), everything is permitted; otherwise the player's
        // actor component must have a PermissionType asset and contain every requested flag.
        [Restores("Core.Networking.PlayerPermissionSO", "HasPermission", IsStatic = true)]
        public static bool PlayerPermission_HasPermission(int a_playerId, PlayerPermissionSO.EMPPermission a_permission) {
            if (!SingletonManager<Core.Player.PlayerManager>.Instance.IsCoop || a_playerId == 1) return true;
            if (!Core.Actors.Types.PlayerActorType.Component.Components.TryGet(a_playerId, out Core.Actors.Types.PlayerActorType.Component player))
                return false;
            if (!player.PermissionType) return false;
            return (player.Permissions & a_permission) == a_permission;
        }

        // 0x181ba8040 (PlanterModule.Component instantiation; the other instantiations have the same shape).
        [Restores(C3, "ExecuteInternal")]
        public static void C3_ExecuteInternal<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<TOut> {
            TComponent component = default;
            // Native inlines ActorManager's m_actors.TryGetValue (no HasActor call).
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.TargetId, out Actor _)) return;
            if (!self.ComponentCollection.TryGet(self.TargetId, out component)) return;
            self.EquipInternal(ref component);
            component.Commit(true);
            self.PostEquip();
        }
    }
}
