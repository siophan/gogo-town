using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Currency;
using Core.GameData;
using Core.GameData.Data;
using Core.Level;
using Core.Localization;
using Core.Networking;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using WC = Core.Actors.Modules.WalletModule.Component;
using EC = Core.Actors.Modules.EGOWalletModule.Component;
using GD = Core.GameData.Data.GameData_Currency;

namespace GGT.Recovery.States {
    // Evidence: Recovery/native-analysis/IsilDump/DWC.Core/Core/{Actors/Modules/WalletModule_NestedType_Component,
    // Actors/Modules/EGOWalletModule_NestedType_Component,Currency/CurrencyValue,Currency/CurrencyType,
    // Currency/Currency_GameData,GameData/Data/GameData_Currency}.txt. Fields cross-checked with typeinfo.sh.
    // IMPORTANT: SpendEgo preserves the original binary's surprising assignment (not subtraction):
    // 0x180DBB3DF cmp ebx,eax; 0x180DBB3E1 cmovg ebx,eax; 0x180DBB3EB mov [rsp+30h],ebx;
    // 0x180DBB407 Commit(ref component,true); 0x180DBB40C return ebx. Component starts at rsp+20h,
    // m_count is +0x10. Verified again against objdump of GameAssembly.dll, full function 0x180DBB330..42B.
    // No transaction/Purchase, Stats, interaction, inventory or generic GameDataManager methods are restored here.
    // Currency lookup still requires GameDataManager.TryGetData<T>(Type,out T). NetworkStatusMessage and
    // serialization infrastructure are called as original dependencies, not claimed restored by this file.
    public static class RestoredWalletCodex {
        const string W = "Core.Actors.Modules.WalletModule/Component";
        const string E = "Core.Actors.Modules.EGOWalletModule/Component";
        const string C = "Core.Currency.CurrencyType";
        const string V = "Core.Currency.CurrencyValue";
        const string CG = "Core.Currency.Currency_GameData";
        const string G = "Core.GameData.Data.GameData_Currency";

        static int ClampAmount(int amount, int cap) => amount < 0 ? 0 : cap > 0 && amount > cap ? cap : amount;

        [Restores(W, "get_Count")]
        public static int WalletCount(ref WC self) => WC.__f_m_count(ref self);
        [Restores(W, "get_Cap")]
        public static int WalletCap(ref WC self) => WC.__f_m_cap(ref self);
        [Restores(W, "get_PercentSpent")]
        public static float WalletPercentSpent(ref WC self) {
            int spent = WC.__f_m_spent(ref self), cap = WC.__f_m_cap(ref self);
            float value = (float)spent / (cap != 0 ? cap : unchecked(WC.__f_m_count(ref self) + spent));
            // Native COMISS/JBE preserves NaN (zero / zero); do not coerce an empty wallet to 0%.
            if (value < 0f) return 0f;
            return value > 1f ? 1f : value;
        }
        [Restores(W, "SetCap")]
        public static void WalletSetCap(ref WC self, int a_cap) {
            WC.__f_m_cap(ref self) = a_cap;
            if (a_cap > 0) WC.__f_m_count(ref self) = ClampAmount(WC.__f_m_count(ref self), a_cap);
        }
        [Restores(W, "SetCount")]
        public static void WalletSetCount(ref WC self, int a_value, int a_cap) {
            WC.__f_m_count(ref self) = a_value;
            WC.__f_m_cap(ref self) = a_cap;
        }
        [Restores(W, "Add")]
        public static void WalletAdd(int a_actor, int a_amount) {
            if (!WC.Components.TryGet(a_actor, out var wallet)) return;
            WC.__f_m_count(ref wallet) = ClampAmount(unchecked(WC.__f_m_count(ref wallet) + a_amount), WC.__f_m_cap(ref wallet));
            WC.Components.Commit(wallet, true);
        }
        [Restores(W, "CanAfford")]
        public static bool WalletCanAfford(int a_actorId, int a_cost) {
            var wallet = WC.Components.Get(a_actorId);
            return WC.__f_m_count(ref wallet) >= a_cost;
        }
        [Restores(W, "SerializeChild")]
        public static void WalletSerializeChild(ref WC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref WC.__f_m_count(ref self), -1);
            a_serializer.AddListSO(14, ref self.PurchaseHistory, new List<ItemActorType>());
            a_serializer.AddInt(14, ref WC.__f_m_spent(ref self), 0);
            a_serializer.AddInt(69, ref WC.__f_m_cap(ref self), 0);
        }
        [Restores(E, "SetCount")]
        public static void EgoSetCount(ref EC self, int a_count) => EC.__f_m_count(ref self) = a_count;
        [Restores(E, "SerializeChild")]
        public static void EgoSerializeChild(ref EC self, Serializer a_serializer) => a_serializer.AddInt(79, ref EC.__f_m_count(ref self), -1);
        [Restores(E, "SpendEgo")]
        public static int SpendEgo(int a_actorId, int a_amount) {
            if (!EC.Components.TryGet(a_actorId, out var wallet)) return a_amount;
            if (wallet.Source != null && EGOWalletModule.__f_m_defaultStartingAmount(wallet.Source) == -1) return a_amount;
            int count = EC.__f_m_count(ref wallet);
            if (count == -1) return a_amount;
            if (count == 0) return 0;
            int spent = a_amount > count ? count : a_amount;
            EC.__f_m_count(ref wallet) = spent; // Exact native assignment; see evidence above.
            wallet.Commit(true);
            return spent;
        }

        [Restores(V, "CanAfford")]
        public static bool ValueCanAfford(ref CurrencyValue self) => !self.Currency || self.Currency.CanAfford(self.Value);
        [Restores(V, "SubtractCost")]
        public static void ValueSubtractCost(ref CurrencyValue self) => self.Currency.SubtractCost(self.Value);
        [Restores(C, "get_Colour")]
        public static Color CurrencyColour(CurrencyType self) => self.m_colour;
        [Restores(C, "get_DisplayName")]
        public static LocalizedString CurrencyDisplayName(CurrencyType self) => self.m_title;
        [Restores(C, "TryGetSprite")]
        public static bool CurrencyTryGetSprite(CurrencyType self, out AssetReferenceSprite a_sprite) { a_sprite = self.m_icon; return true; }
        [Restores(C, "GetCostString")]
        public static string CurrencyCostString(CurrencyType self, int a_cost) => "<sprite name=" + self.m_iconName + "> " + LocalizationUtils.FormatNumber(a_cost);
        [Restores(C, "CanProduce")]
        public static bool CurrencyCanProduce(CurrencyType self) => true; // Actual native mov al,1; ret.

        // Native dereferences DataType, checks its resolved Type, then calls TryGetData<GameData_Currency>.
        static bool FindCurrency(Currency_GameData self, out GD data) {
            var type = self.DataType.Type;
            data = null;
            return type != null && GameDataManager.Instance.TryGetData(type, out data);
        }
        [Restores(CG, "Collect")]
        public static void Collect(Currency_GameData self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            a_actualQuantity = 0;
            a_uid = self.GUID;
            if (!FindCurrency(self, out var data)) return;
            data.Value = unchecked(GD.__f_m_amount(data) + a_quantity);
            // Native reports the requested quantity even when the cap limited the actual increase.
            a_actualQuantity = a_quantity;
        }
        [Restores(CG, "GetCurrentQuantity")]
        public static int CurrentQuantity(Currency_GameData self, int a_actorId) => FindCurrency(self, out var data) ? GD.__f_m_amount(data) : 0;
        [Restores(CG, "CanAfford")]
        public static bool CanAfford(Currency_GameData self, int a_cost) => FindCurrency(self, out var data) && GD.__f_m_amount(data) >= a_cost;
        [Restores(CG, "SubtractCost")]
        public static void SubtractCost(Currency_GameData self, int a_cost) { if (FindCurrency(self, out var data)) data.Value = unchecked(GD.__f_m_amount(data) - a_cost); }
        [Restores(CG, "AddOnChangedListener")]
        public static void AddOnChanged(Currency_GameData self, Action<int, int> a_eventOnChanged) { if (FindCurrency(self, out var data)) data.OnChanged.AddListener(a_eventOnChanged); }
        [Restores(CG, "RemoveOnChangedListener")]
        public static void RemoveOnChanged(Currency_GameData self, Action<int, int> a_eventOnChanged) { if (FindCurrency(self, out var data)) data.OnChanged.RemoveListener(a_eventOnChanged); }
        [Restores(CG, "GetCount")]
        public static int CurrencyCount(Currency_GameData self) => FindCurrency(self, out var data) ? GD.__f_m_amount(data) : 0;
        [Restores(CG, "TryGetCap")]
        public static bool CurrencyTryGetCap(Currency_GameData self, out int a_cap) {
            a_cap = -1;
            if (!FindCurrency(self, out var data)) return false;
            a_cap = GD.__f_m_cap(data);
            return a_cap > 0;
        }

        [Restores(G, ".ctor")]
        public static void CurrencyDataCtor(GD self) => self.OnChanged = new Callback<int, int>();
        [Restores(G, "GetStartingData")]
        public static GameData.IStartingData StartingData() => new GD.StartingData();
        [Restores(G, "InitStartingDataInternal")]
        public static void InitStartingData(GD self, bool a_isNewGame, GameData.IStartingData a_data) {
            if (a_isNewGame && a_data is GD.StartingData data) self.Value = data.StartingAmount;
        }
        [Restores(G, "OnNewGame")]
        public static void OnNewGame(GD self, WorldData a_data) => self.SetDefaultValues();
        [Restores(G, "Serialize")]
        public static void CurrencyDataSerialize(GD self, Serializer a_serializer) { self.__base_Serialize(a_serializer); a_serializer.SerializeClass(self); }
        [Restores(G, "SerializeChild")]
        public static void CurrencyDataSerializeChild(GD self, Serializer a_serializer) {
            self.UID.AddSerialize(a_serializer, 14);
            a_serializer.AddInt(14, ref GD.__f_m_amount(self), 0);
        }
        [Restores(G, "SetValueIgnoringCap")]
        public static void SetValueIgnoringCap(GD self, int a_value) => GD.__f_m_amount(self) = a_value;
        [Restores(G, "get_Cap")]
        public static int CurrencyDataCap(GD self) => GD.__f_m_cap(self);
        [Restores(G, "get_Value")]
        public static int CurrencyDataValue(GD self) => GD.__f_m_amount(self);
        [Restores(G, "set_Value")]
        public static void SetValue(GD self, int value) {
            int previous = GD.__f_m_amount(self), cap = GD.__f_m_cap(self);
            int amount = ClampAmount(value, cap);
            GD.__f_m_amount(self) = amount;
            if (amount != previous) self.TriggerOnChanged(amount, unchecked(amount - previous), cap);
        }
        [Restores(G, "SetCap")]
        public static void SetCap(GD self, int a_value) {
            GD.__f_m_cap(self) = a_value;
            if (a_value > 0) GD.__f_m_amount(self) = ClampAmount(GD.__f_m_amount(self), a_value);
            // Changing a cap always notifies, with delta zero even if balance was clamped.
            self.TriggerOnChanged(GD.__f_m_amount(self), 0, a_value);
        }
        [Restores(G, "TriggerOnChanged")]
        public static void TriggerOnChanged(GD self, int a_value, int a_changed, int a_cap) {
            self.OnChanged?.Invoke(a_value, a_changed);
            WriteChanged(self, a_value, a_changed, a_cap);
        }
        [Restores(G, "InitNetworking")]
        public static void InitNetworking(GD self) {
            var messages = new NetworkStatusMessage<GD.ENetworkEvent>((NetworkMessage.MessageType)45, self.GetType());
            GD.__f_m_networkMessages(self) = messages;
            messages.Register(GD.ENetworkEvent.OnChanged, self.NetworkRead_OnChanged);
            messages.Subscribe();
        }
        [Restores(G, "DisposeNetworking")]
        public static void DisposeNetworking(GD self) {
            var messages = GD.__f_m_networkMessages(self);
            if (messages == null) return;
            messages.Unsubscribe();
            GD.__f_m_networkMessages(self) = null;
        }
        [Restores(G, "NetworkRead_OnChanged")]
        public static void ReadChanged(GD self, SerializerNetworkRead a_obj) {
            var reader = Serializer.__f_m_br(a_obj);
            int amount = reader.ReadInt32(), delta = reader.ReadInt32(), cap = reader.ReadInt32();
            GD.__f_m_amount(self) = amount;
            GD.__f_m_cap(self) = cap;
            self.TriggerOnChanged(amount, delta, cap);
        }
        [Restores(G, "NetworkWrite_OnChanged")]
        public static void WriteChanged(GD self, int a_value, int a_changed, int a_cap) {
            var messages = GD.__f_m_networkMessages(self);
            if (!NetworkStatusMessage.CanSend(messages)) return;
            var packet = messages.PrepareSend((int)GD.ENetworkEvent.OnChanged);
            var writer = Serializer.__f_m_bw(packet);
            writer.Write(a_value);
            writer.Write(a_changed);
            writer.Write(a_cap);
            messages.Send(packet);
        }
    }
}
