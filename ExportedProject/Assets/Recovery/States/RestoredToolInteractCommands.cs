using System.IO;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Assets;
using Core.Commands;
using Core.Common;
using Core.Common.Data;
using Core.Managers;
using Core.Recipes;
using Core.Serialization;
using Core.UserIcons;
using Core.Utils;

namespace GGT.Recovery.States {
    // Manage-menu equip commands: CMD_EquipManagedItem_{Owner,Item,Recipe,Fitout,Treasure,UserIcon} and the
    // rest of the generic bases (the Planter command and the shared base logic live in RestoredPlanterManage.cs).
    // Translated from the annotated ISIL of GameAssembly.dll.
    public static class RestoredToolInteractCommands {
        const string C3 = "Core.Commands.CMD_EquipManagedItem`3";
        const string CI = "Core.Commands.CMD_EquipManagedItem_Int`1";
        const string SO = "Core.Commands.CMD_EquipManagedItem_SO`2";
        const string OWNER = "Core.Commands.CMD_EquipManagedItem_Owner";
        const string ITEM = "Core.Commands.CMD_EquipManagedItem_Item";
        const string RECIPE = "Core.Commands.CMD_EquipManagedItem_Recipe";
        const string FITOUT = "Core.Commands.CMD_EquipManagedItem_Fitout";
        const string TREASURE = "Core.Commands.CMD_EquipManagedItem_Treasure";
        const string USERICON = "Core.Commands.CMD_EquipManagedItem_UserIcon";
        const string PLANTER = "Core.Commands.CMD_EquipManagedItem_Planter";

        // ---------------- CMD_EquipManagedItem<TIn, TOut, TComponent> ----------------

        // Native .ctor only chains to CommandBase..ctor (which is empty).
        [Restores(C3, ".ctor")]
        public static void C3_Ctor<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<TOut> { }

        // Virtual no-op (a single ret).
        [Restores(C3, "PostEquip")]
        public static void C3_PostEquip<TIn, TOut, TComponent>(CMD_EquipManagedItem<TIn, TOut, TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<TOut> { }

        // ---------------- CMD_EquipManagedItem_Int<TComponent> ----------------

        // Compact int encoding (inlined): -1..253 as one byte (value + 1), anything else 0xFF + full int.
        [Restores(CI, "SerializeData")]
        public static void Int_SerializeData<TComponent>(CMD_EquipManagedItem_Int<TComponent> self, ref SerializerNetworkWrite a_writer)
            where TComponent : struct, IActorComponent, IManaged<int> {
            BinaryWriter writer = Serializer.__f_m_bw(a_writer);
            int value = self.Data;
            if (value >= -1 && value < 254) {
                writer.Write((byte)(value + 1));
            } else {
                writer.Write((byte)0xFF);
                writer.Write(value);
            }
        }

        [Restores(CI, "DeserializeData")]
        public static void Int_DeserializeData<TComponent>(CMD_EquipManagedItem_Int<TComponent> self, ref SerializerNetworkRead a_reader)
            where TComponent : struct, IActorComponent, IManaged<int> {
            BinaryReader reader = Serializer.__f_m_br(a_reader);
            int value = reader.ReadByte() - 1;
            if (value == 254) value = reader.ReadInt32();
            self.Data = value;
        }

        [Restores(CI, ".ctor")]
        public static void Int_Ctor<TComponent>(CMD_EquipManagedItem_Int<TComponent> self)
            where TComponent : struct, IActorComponent, IManaged<int> { }

        // ---------------- CMD_EquipManagedItem_SO<T, TComponent> ----------------

        [Restores(SO, ".ctor")]
        public static void SO_Ctor<T, TComponent>(CMD_EquipManagedItem_SO<T, TComponent> self)
            where T : ScriptableObjectWithGUID where TComponent : struct, IActorComponent, IManaged<T> { }

        // ---------------- CMD_EquipManagedItem_Owner (MsgType 30) ----------------

        [Restores(OWNER, "get_ComponentCollection")]
        public static ComponentCollection<OwnerModule.Component> Owner_get_ComponentCollection(CMD_EquipManagedItem_Owner self) =>
            OwnerModule.Component.Components;

        // PlayerId (CommandBase +0x10) is passed as the agent id.
        [Restores(OWNER, "EquipInternal")]
        public static void Owner_EquipInternal(CMD_EquipManagedItem_Owner self, ref OwnerModule.Component a_component) =>
            a_component.EquipItem(self.SlotId, self.PlayerId, self.Data);

        // Set(target, slot) and the Data store are inlined natively.
        [Restores(OWNER, "Run")]
        public static void Owner_Run(int a_target, int a_slotId, int a_agentId, int a_value) {
            using (CommandPool<CMD_EquipManagedItem_Owner>.Get(a_agentId, out CMD_EquipManagedItem_Owner command)) {
                command.TargetId = a_target;
                command.SlotId = a_slotId;
                command.Data = a_value;
                command.Execute();
            }
        }

        [Restores(OWNER, ".ctor")]
        public static void Owner_Ctor(CMD_EquipManagedItem_Owner self) { }

        // ---------------- CMD_EquipManagedItem_Item (MsgType 27) ----------------

        [Restores(ITEM, "get_ComponentCollection")]
        public static ComponentCollection<InventoryModuleBase<ItemActorType>.Component> Item_get_ComponentCollection(CMD_EquipManagedItem_Item self) =>
            InventoryModuleBase<ItemActorType>.Components;

        [Restores(ITEM, "EquipInternal")]
        public static void Item_EquipInternal(CMD_EquipManagedItem_Item self, ref InventoryModuleBase<ItemActorType>.Component a_component) =>
            a_component.EquipItem(self.SlotId, self.PlayerId, self.Data);

        [Restores(ITEM, "Run")]
        public static void Item_Run(int a_target, int a_slotId, int a_agentId, ItemActorType a_value) {
            using (CommandPool<CMD_EquipManagedItem_Item>.Get(a_agentId, out CMD_EquipManagedItem_Item command)) {
                command.TargetId = a_target;
                command.SlotId = a_slotId;
                command.Data = a_value;
                command.Execute();
            }
        }

        [Restores(ITEM, ".ctor")]
        public static void Item_Ctor(CMD_EquipManagedItem_Item self) { }

        // ---------------- CMD_EquipManagedItem_Recipe (MsgType 26) ----------------

        [Restores(RECIPE, "get_ComponentCollection")]
        public static ComponentCollection<InventoryModuleBase<Recipe>.Component> Recipe_get_ComponentCollection(CMD_EquipManagedItem_Recipe self) =>
            InventoryModuleBase<Recipe>.Components;

        [Restores(RECIPE, "EquipInternal")]
        public static void Recipe_EquipInternal(CMD_EquipManagedItem_Recipe self, ref InventoryModuleBase<Recipe>.Component a_component) =>
            a_component.EquipItem(self.SlotId, self.PlayerId, self.Data);

        [Restores(RECIPE, "Run")]
        public static void Recipe_Run(int a_target, int a_slotId, int a_agentId, Recipe a_value) {
            using (CommandPool<CMD_EquipManagedItem_Recipe>.Get(a_agentId, out CMD_EquipManagedItem_Recipe command)) {
                command.TargetId = a_target;
                command.SlotId = a_slotId;
                command.Data = a_value;
                command.Execute();
            }
        }

        [Restores(RECIPE, ".ctor")]
        public static void Recipe_Ctor(CMD_EquipManagedItem_Recipe self) { }

        // ---------------- CMD_EquipManagedItem_Fitout (MsgType 28) ----------------

        [Restores(FITOUT, "SerializeData")]
        public static void Fitout_SerializeData(CMD_EquipManagedItem_Fitout self, ref SerializerNetworkWrite a_writer) =>
            BinaryExtensions.WriteSO(Serializer.__f_m_bw(a_writer), self.Data);

        // BinaryExtensions.ReadSO<T> inlined: ReadInt32 then AssetManager.GetSOByNetworkIndex(index, null).
        [Restores(FITOUT, "DeserializeData")]
        public static void Fitout_DeserializeData(CMD_EquipManagedItem_Fitout self, ref SerializerNetworkRead a_reader) {
            int index = Serializer.__f_m_br(a_reader).ReadInt32();
            self.Data = SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<BuildingFitoutActorType>(index, null);
        }

        [Restores(FITOUT, "get_ComponentCollection")]
        public static ComponentCollection<FitoutModule.Component> Fitout_get_ComponentCollection(CMD_EquipManagedItem_Fitout self) =>
            FitoutModule.Component.Components;

        [Restores(FITOUT, "EquipInternal")]
        public static void Fitout_EquipInternal(CMD_EquipManagedItem_Fitout self, ref FitoutModule.Component a_component) =>
            a_component.EquipItem(self.SlotId, self.PlayerId, self.Data);

        [Restores(FITOUT, "Run")]
        public static void Fitout_Run(int a_target, int a_slotId, int a_agentId, BuildingFitoutActorType a_value) {
            using (CommandPool<CMD_EquipManagedItem_Fitout>.Get(a_agentId, out CMD_EquipManagedItem_Fitout command)) {
                command.TargetId = a_target;
                command.SlotId = a_slotId;
                command.Data = a_value;
                command.Execute();
            }
        }

        [Restores(FITOUT, ".ctor")]
        public static void Fitout_Ctor(CMD_EquipManagedItem_Fitout self) { }

        // ---------------- CMD_EquipManagedItem_Treasure (MsgType 33) ----------------

        [Restores(TREASURE, "get_ComponentCollection")]
        public static ComponentCollection<TreasureDisplayModule.Component> Treasure_get_ComponentCollection(CMD_EquipManagedItem_Treasure self) =>
            TreasureDisplayModule.Component.Components;

        [Restores(TREASURE, "EquipInternal")]
        public static void Treasure_EquipInternal(CMD_EquipManagedItem_Treasure self, ref TreasureDisplayModule.Component a_component) =>
            a_component.EquipItem(self.SlotId, self.PlayerId, self.Data);

        // Stat code 49 = filled treasure displays; always takes the latest value.
        [Restores(TREASURE, "PostEquip")]
        public static void Treasure_PostEquip(CMD_EquipManagedItem_Treasure self) =>
            Singleton<AchievementStats>.Instance.SetValue(-1, (AchievementStatUnlock.ECode)49,
                TreasureInventory.GetTotalFilledTreasureDisplays(), true);

        [Restores(TREASURE, "Run")]
        public static void Treasure_Run(int a_target, int a_slotId, int a_agentId, int a_value) {
            using (CommandPool<CMD_EquipManagedItem_Treasure>.Get(a_agentId, out CMD_EquipManagedItem_Treasure command)) {
                command.TargetId = a_target;
                command.SlotId = a_slotId;
                command.Data = a_value;
                command.Execute();
            }
        }

        [Restores(TREASURE, ".ctor")]
        public static void Treasure_Ctor(CMD_EquipManagedItem_Treasure self) { }

        // ---------------- CMD_EquipManagedItem_UserIcon (MsgType 29) ----------------

        // Only the two UIDs of the ref travel (Name at +0 is not sent).
        [Restores(USERICON, "SerializeData")]
        public static void UserIcon_SerializeData(CMD_EquipManagedItem_UserIcon self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteUID(Serializer.__f_m_bw(a_writer), self.Data.CollectionId);
            BinaryExtensions.WriteUID(Serializer.__f_m_bw(a_writer), self.Data.ItemId);
        }

        // BinaryExtensions.ReadUID inlined twice: two ReadInt64 + UID.Create(a, b) each.
        [Restores(USERICON, "DeserializeData")]
        public static void UserIcon_DeserializeData(CMD_EquipManagedItem_UserIcon self, ref SerializerNetworkRead a_reader) {
            BinaryReader reader = Serializer.__f_m_br(a_reader);
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            UID collectionId = UID.Create(a, b);
            reader = Serializer.__f_m_br(a_reader);
            a = reader.ReadInt64();
            b = reader.ReadInt64();
            UID itemId = UID.Create(a, b);
            self.Data = new DataSource<UserIconCollection.Data>.Ref(collectionId, itemId);
        }

        [Restores(USERICON, "get_ComponentCollection")]
        public static ComponentCollection<UserIconModule.Component> UserIcon_get_ComponentCollection(CMD_EquipManagedItem_UserIcon self) =>
            UserIconModule.Component.Components;

        // Native stores the ref straight into Component.IconRef (+0x10); no EquipItem call.
        [Restores(USERICON, "EquipInternal")]
        public static void UserIcon_EquipInternal(CMD_EquipManagedItem_UserIcon self, ref UserIconModule.Component a_component) =>
            a_component.IconRef = self.Data;

        [Restores(USERICON, "Run")]
        public static void UserIcon_Run(int a_target, int a_slotId, int a_agentId, DataSource<UserIconCollection.Data>.Ref a_value) {
            using (CommandPool<CMD_EquipManagedItem_UserIcon>.Get(a_agentId, out CMD_EquipManagedItem_UserIcon command)) {
                command.TargetId = a_target;
                command.SlotId = a_slotId;
                command.Data = a_value;
                command.Execute();
            }
        }

        [Restores(USERICON, ".ctor")]
        public static void UserIcon_Ctor(CMD_EquipManagedItem_UserIcon self) { }

        // ---------------- CMD_EquipManagedItem_Planter ----------------

        [Restores(PLANTER, ".ctor")]
        public static void Planter_Ctor(CMD_EquipManagedItem_Planter self) { }
    }
}
