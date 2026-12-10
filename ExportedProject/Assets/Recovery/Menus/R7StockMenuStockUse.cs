using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Commands;
using Core.Common;
using Core.Conditions;
using Core.Data;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using Core.Stock;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types.Components;
using Core.Tools.Extensions;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus
{
    // Native: ActorVisual_StockDisplay.txt (objdis 0x18089dd90..0x18089f120), Condition_StockDisplayHasItem.txt,
    // LogicElement_BuyStock.txt (objdis 0x1811d9060 / 0x1811d9440), CMD_PurchaseStockItem.txt.
    public static class R7StockMenuStockUse
    {
        const string Vis = "Core.Stock.ActorVisual_StockDisplay";
        const string Cmd = "Core.Stock.CMD_PurchaseStockItem";

        // ================================================================ ActorVisual_StockDisplay

        [Restores(Vis, "InitInternal")]
        public static void Vis_InitInternal(ActorVisual_StockDisplay self)
        {
            self.m_abstractDisplay = new List<AbstractActorItemDisplay>();
            self.m_abstractContainer.transform.GetComponentsInChildren(false, self.m_abstractDisplay);
        }

        [Restores(Vis, "SetActorBindInternal")]
        public static void Vis_SetActorBindInternal(ActorVisual_StockDisplay self, bool a_isFreshlyCreated)
        {
            self.m_hasStockContainer.SetActive(false);
            self.m_outOfStockContainer.SetActive(false);
            self.RegisterEventListeners(); // inlined natively
            self.RefreshStockDisplay(a_isFreshlyCreated);
        }

        [Restores(Vis, "ReturnVisualInternal")]
        public static void Vis_ReturnVisualInternal(ActorVisual_StockDisplay self)
        {
            self.m_hasStockContainer.SetActive(false);
            self.m_outOfStockContainer.SetActive(false);
            self.m_activeItem = null;
            self.DeregisterEventListeners(); // inlined natively
        }

        [Restores(Vis, "RegisterEventListeners")]
        public static void Vis_RegisterEventListeners(ActorVisual_StockDisplay self)
        {
            if (!StockDisplayModule.Component.Components.Has(self.Id)) return;
            ComponentManager.Instance.Events.AddEventListener<StockDisplayModule.Component>(self.Id,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStockDisplay));
        }

        [Restores(Vis, "DeregisterEventListeners")]
        public static void Vis_DeregisterEventListeners(ActorVisual_StockDisplay self)
        {
            if (!StockDisplayModule.Component.Components.Has(self.Id)) return;
            ComponentManager.Instance.Events.RemoveEventListener<StockDisplayModule.Component>(self.Id,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStockDisplay));
        }

        [Restores(Vis, "EVENT_OnStockDisplay")]
        public static void Vis_EVENT_OnStockDisplay(ActorVisual_StockDisplay self, int a_actorId) =>
            self.RefreshStockDisplay(true);

        [Restores(Vis, "RefreshStockDisplay")]
        public static void Vis_RefreshStockDisplay(ActorVisual_StockDisplay self, bool a_withFX)
        {
            StockDisplayModule.Component display = StockDisplayModule.Component.Components.Get(self.Id);
            if (!display.IsOutOfStock)
            {
                self.m_outOfStockContainer.SetActive(false);
                self.m_hasStockContainer.SetActive(true);
                if (display.Item != self.m_activeItem)
                {
                    self.OnItemChanged(display.Item);
                    if (a_withFX) self.TriggerNewStockFX();
                }
                return;
            }
            bool wasOutOfStock = self.m_outOfStockContainer.activeSelf;
            self.m_outOfStockContainer.SetActive(true);
            self.m_hasStockContainer.SetActive(false);
            if (a_withFX && !wasOutOfStock) self.TriggerNewStockFX();
        }

        [Restores(Vis, "TriggerNewStockFX")]
        public static void Vis_TriggerNewStockFX(ActorVisual_StockDisplay self)
        {
            PositionModule.Component position = PositionModule.Component.Components.Get(self.Id);
            PFXHelper.SpawnPFX(self.m_newStockFX, position.UnityWorldPosition);
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            Vector3 soundPosition = self.transform.position;
            audio.PlaySoundPositional(soundPosition, self.m_newStockSound, true, false);
        }

        [Restores(Vis, "OnItemChanged")]
        public static void Vis_OnItemChanged(ActorVisual_StockDisplay self, StockItem a_item)
        {
            self.m_fallbackContainer.SetActive(false);
            self.m_bespokeContainer.SetActive(false);
            self.m_abstractContainer.SetActive(false);
            self.m_activeItem = a_item;
            if (self.TryDisplayAbstract(self.m_activeItem.Item.Produce))
            {
                self.m_abstractContainer.SetActive(true);
                return;
            }
            // TryDisplayFallback / DisplayFallbackNoIcon are inlined natively.
            IconModule.IIconProvider provider = self.m_activeItem.Item.Produce as IconModule.IIconProvider;
            if (provider == null || !self.TryDisplayFallback(provider.GetSpriteRef()))
                self.DisplayFallbackNoIcon();
            self.m_fallbackContainer.SetActive(true);
        }

        [Restores(Vis, "TryDisplayAbstract")]
        public static bool Vis_TryDisplayAbstract(ActorVisual_StockDisplay self, ScriptableObjectWithGUID a_display)
        {
            foreach (AbstractActorItemDisplay display in self.m_abstractDisplay)
            {
                TypeRef[] types = display.Types; // null element throws before the type test, as natively
                if (!(a_display is IconModule.IIconProvider)) continue;
                System.Type type = a_display.GetType();
                for (int i = 0; i < types.Length; i++)
                {
                    if (!type.InheritsFrom(types[i].Type)) continue;
                    display.Set(a_display);
                    self.EnableAbstractDisplay(display);
                    return true;
                }
            }
            return false;
        }

        [Restores(Vis, "EnableAbstractDisplay")]
        public static void Vis_EnableAbstractDisplay(ActorVisual_StockDisplay self, AbstractActorItemDisplay a_display)
        {
            foreach (AbstractActorItemDisplay display in self.m_abstractDisplay)
                display.gameObject.SetActive(display == a_display);
        }

        [Restores(Vis, "TryDisplayFallback")]
        public static bool Vis_TryDisplayFallback(ActorVisual_StockDisplay self, AssetReferenceSprite a_sprite)
        {
            if (a_sprite == null || !a_sprite.RuntimeKeyIsValid()) return false;
            self.m_fallbackItemDisplay.Set(a_sprite);
            return true;
        }

        [Restores(Vis, "DisplayFallbackNoIcon")]
        public static void Vis_DisplayFallbackNoIcon(ActorVisual_StockDisplay self) =>
            self.m_fallbackItemDisplay.SetToEmpty();

        [Restores(Vis, ".ctor")]
        public static void Vis_Ctor(ActorVisual_StockDisplay self) { }

        // ================================================================ Condition_StockDisplayHasItem

        [Restores("Core.Stock.Condition_StockDisplayHasItem", "EvaluateInternal")]
        public static bool Cond_EvaluateInternal(Condition_StockDisplayHasItem self, ConditionElement.StateData a_stateData)
        {
            if (!StockDisplayModule.Component.Components.TryGet(a_stateData.Owner, out StockDisplayModule.Component display))
                return false;
            return !display.IsOutOfStock;
        }

        [Restores("Core.Stock.Condition_StockDisplayHasItem", ".ctor")]
        public static void Cond_Ctor(Condition_StockDisplayHasItem self) { }

        // ================================================================ LogicElement_BuyStock

        [Restores("Core.Stock.LogicElement_BuyStock", "CanExecute")]
        public static bool Buy_CanExecute<T>(LogicElement_BuyStock self, T a_owner) where T : ILogicOwner
        {
            int agent = a_owner.Agent;
            if (agent < 1 || agent > 4) return false; // players only
            if (!StockDisplayModule.Component.Components.TryGet(a_owner.Owner, out StockDisplayModule.Component display))
                return false;
            return !display.IsOutOfStock;
        }

        // Native increments PurchasedQuantity again after TryPurchase (which already counts it) before committing.
        [Restores("Core.Stock.LogicElement_BuyStock", "Execute")]
        public static bool Buy_Execute<T>(LogicElement_BuyStock self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner
        {
            StockDisplayModule.Component display = StockDisplayModule.Component.Components.Get(a_owner.Owner);
            if (display.TryPurchase(1, a_owner.Agent))
            {
                display.PurchasedQuantity++;
                display.Commit(true);
            }
            a_success = true;
            return true;
        }

        [Restores("Core.Stock.LogicElement_BuyStock", ".ctor")]
        public static void Buy_Ctor(LogicElement_BuyStock self) { }

        // ================================================================ CMD_PurchaseStockItem

        [Restores(Cmd, "Run")]
        public static void Cmd_Run(int a_playerId, int a_walletBindId, int a_sourceRef, UID a_itemId)
        {
            using (CommandPool<CMD_PurchaseStockItem>.Get(a_playerId, out CMD_PurchaseStockItem command))
            {
                command.WalletBindId = a_walletBindId;
                command.SourceActor = a_sourceRef;
                command.ItemId = a_itemId;
                command.Execute();
            }
        }

        [Restores(Cmd, "CanPurchase")]
        public static bool Cmd_CanPurchase(int a_walletBindId, StockItem.SourceRef a_sourceRef, UID a_itemId, out StockItem a_stockItem)
        {
            a_stockItem = null;
            IStockItemCollection collection = a_sourceRef.StockCollection;
            if (collection == null) return false;
            a_stockItem = collection.GetStockItem(a_itemId);
            if (a_stockItem == null) return false;
            int cost = a_sourceRef.GetCost(a_stockItem); // inlined natively
            return a_stockItem.CanPurchase(a_walletBindId, cost);
        }

        [Restores(Cmd, "SerializeInternal")]
        public static void Cmd_SerializeInternal(CMD_PurchaseStockItem self, ref SerializerNetworkWrite a_writer)
        {
            BinaryExtensions.WriteUID(Serializer.__f_m_bw(a_writer), self.ItemId);
            BinaryWriter writer = Serializer.__f_m_bw(a_writer);
            int value = self.WalletBindId;
            if (value >= -1 && value < 254)
            {
                writer.Write((byte)(value + 1));
            }
            else
            {
                writer.Write((byte)0xFF);
                writer.Write(value);
            }
            Serializer.__f_m_bw(a_writer).Write(self.SourceActor);
        }

        // BinaryExtensions.ReadUID and the compact int read are inlined natively.
        [Restores(Cmd, "DeserializeMessageInternal")]
        public static void Cmd_DeserializeMessageInternal(CMD_PurchaseStockItem self, ref SerializerNetworkRead a_reader)
        {
            BinaryReader reader = Serializer.__f_m_br(a_reader);
            long a = reader.ReadInt64();
            long b = reader.ReadInt64();
            self.ItemId = UID.Create(a, b);
            reader = Serializer.__f_m_br(a_reader);
            int value = reader.ReadByte() - 1;
            if (value == 254) value = reader.ReadInt32();
            self.WalletBindId = value;
            self.SourceActor = Serializer.__f_m_br(a_reader).ReadInt32();
        }

        [Restores(Cmd, "ValidateInternal")]
        public static bool Cmd_ValidateInternal(CMD_PurchaseStockItem self)
        {
            if (!self.ItemId.IsValid()) return false;
            return SingletonManager<ActorManager>.Instance.HasActor(self.SourceActor, true);
        }

        [Restores(Cmd, "CanExecute")]
        public static bool Cmd_CanExecute(CMD_PurchaseStockItem self) =>
            PlayerPermissionSO.HasPermission(self.PlayerId, PlayerPermissionSO.EMPPermission.Purchase_Traders);

        [Restores(Cmd, "ExecuteInternal")]
        public static void Cmd_ExecuteInternal(CMD_PurchaseStockItem self)
        {
            StockItem.SourceRef sourceRef = CMD_PurchaseStockItem.__f_s_sourceRef();
            sourceRef.FromBind(self.SourceActor);
            // CanPurchase and SourceRef.GetCost / SpawnTarget are inlined natively.
            if (!CMD_PurchaseStockItem.CanPurchase(self.WalletBindId, CMD_PurchaseStockItem.__f_s_sourceRef(), self.ItemId, out StockItem item))
                return;
            sourceRef = CMD_PurchaseStockItem.__f_s_sourceRef();
            int cost = sourceRef.GetCost(item);
            item.TryPurchase(self.WalletBindId, cost, CMD_PurchaseStockItem.__f_s_sourceRef().SpawnTarget);
        }

        [Restores(Cmd, ".ctor")]
        public static void Cmd_Ctor(CMD_PurchaseStockItem self) { }

        [Restores(Cmd, ".cctor")]
        public static void Cmd_Cctor() => CMD_PurchaseStockItem.__f_s_sourceRef() = new StockItem.SourceRef();
    }
}
