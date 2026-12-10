using Core.Actors.Modules;
using Core.Assets;
using Core.Collectables;
using Core.Currency;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers.Common;

namespace GGT.Recovery.States
{
    public static class RestoredWalletCoinDropCodex
    {
        const string NativeType = "Core.GameLogic.Logic.Elements.LogicElement_DropMoney";

        [Restores(NativeType, ".ctor")]
        public static void Construct(LogicElement_DropMoney self)
        {
            LogicElement_DropMoney.__f_m_amount(self) = new VariableInt.Ref();
        }

        [Restores(NativeType, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_DropMoney self, T owner) where T : ILogicOwner
        {
            if (!LogicElement_DropMoney.__f_m_useWallet(self))
                return true;
            int amount = LogicElement_DropMoney.__f_m_amount(self).GetValue(owner);
            return WalletModule.Component.Components.TryGet(owner.Owner, out var wallet) && wallet.Count > amount;
        }

        [Restores(NativeType, "Execute")]
        public static bool Execute<T>(LogicElement_DropMoney self, T owner, TimeManager.LocalTimeTicker time, out bool success)
            where T : ILogicOwner
        {
            success = false;
            if (!LogicElement_DropMoney.__f_m_chance(self).GetTransitoryChance())
                return true;
            if (!LogicElement_DropMoney.__f_s_coinCurrency())
                LogicElement_DropMoney.__f_s_coinCurrency() = AssetManager.GetAssetWithName<Currency_GameData>("Currency_Coins");
            var currency = LogicElement_DropMoney.__f_s_coinCurrency();
            if (!currency)
                return true;
            int amount = LogicElement_DropMoney.__f_m_amount(self).GetValue(owner);
            if (LogicElement_DropMoney.__f_m_useWallet(self))
                WalletModule.Component.Add(owner.Owner, -amount);
            CollectableSystem.CreateCollectableForType(owner.Owner, currency, amount);
            success = true;
            return true;
        }
    }
}
