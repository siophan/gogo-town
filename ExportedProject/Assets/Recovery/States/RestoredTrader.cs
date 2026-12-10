using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Calendar;
using Core.Common.Data;
using Core.Data;
using Core.Dialogue;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Stock;
using Core.Trader;
using Core.UI.Prompts;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Native: DialogueModule_NestedType_Component.txt (0x180db9e30..), Trader*Module_NestedType_Component.txt SerializeChild,
    // TraderState.txt (0x180832a60..), TraderSystem.txt (0x1808333f0..0x180836d80), TraderNotification.txt .ctor (0x180830890).
    public static class RestoredTrader
    {
        const string Dlg = "Core.Actors.Modules.DialogueModule/Component";
        const string State = "Core.Trader.TraderState";
        const string Sys = "Core.Trader.TraderSystem";

        // ================================================================ DialogueModule.Component

        [Restores(Dlg, "set_Dialogues")]
        public static void Dlg_set_Dialogues(ref DialogueModule.Component self, List<DialogueSO> value) =>
            DialogueModule.Component.__f_m_dialogues(ref self) = value;

        [Restores(Dlg, "SetDefaultValues")]
        public static void Dlg_SetDefaultValues(ref DialogueModule.Component self) { }

        [Restores(Dlg, "SerializeChild")]
        public static void Dlg_SerializeChild(ref DialogueModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddBool(14, ref self.ReadyToTalk, false);
            a_serializer.AddInt(14, ref self.OwnerId, 0);
            a_serializer.AddInt(14, ref self.AgentId, 0);
            a_serializer.AddInt(14, ref self.DialoguesIndex, 0);
            a_serializer.RemoveInt(14, 41);
            a_serializer.AddInt(14, ref self.RepeatableIndex, 0);
            a_serializer.AddListSO(14, ref DialogueModule.Component.__f_m_dialogues(ref self), new List<DialogueSO>());
        }

        [Restores(Dlg, "AddDialogue")]
        public static void Dlg_AddDialogue(ref DialogueModule.Component self, DialogueSO a_dialogue)
        {
            DialogueModule.Component.__f_m_dialogues(ref self).Add(a_dialogue);
            self.UpdatePromptState();
        }

        [Restores(Dlg, "ClearAll")]
        public static void Dlg_ClearAll(ref DialogueModule.Component self)
        {
            DialogueModule.Component.__f_m_dialogues(ref self).Clear();
            self.RepeatableIndex = -1;
            self.DialoguesIndex = 0;
        }

        [Restores(Dlg, "RemoveDialogue")]
        public static void Dlg_RemoveDialogue(ref DialogueModule.Component self, DialogueSO a_dialogue)
        {
            DialogueModule.Component.__f_m_dialogues(ref self).Remove(a_dialogue);
            self.UpdatePromptState();
        }

        // Enabling makes the last dialogue the repeating one; disabling skips ahead and clears it.
        [Restores(Dlg, "SetRepeatable")]
        public static void Dlg_SetRepeatable(ref DialogueModule.Component self, bool a_enable)
        {
            if (!a_enable)
            {
                self.DialoguesIndex++;
                DialogueModule.Component.Components.Commit(self, true);
                self.ClearRepeatable();
            }
            else
            {
                self.RepeatableIndex = DialogueModule.Component.__f_m_dialogues(ref self).Count - 1;
                DialogueModule.Component.Components.Commit(self, true);
            }
            self.UpdatePromptState();
        }

        [Restores(Dlg, "ClearRepeatable")]
        public static void Dlg_ClearRepeatable(ref DialogueModule.Component self)
        {
            self.RepeatableIndex = -1;
            DialogueModule.Component.Components.Commit(self, true);
            self.UpdatePromptState();
        }

        [Restores(Dlg, "UpdatePromptState")]
        public static void Dlg_UpdatePromptState(ref DialogueModule.Component self)
        {
            UIPromptManager manager = UIPromptManager.Instance;
            int actorId = self.ActorId;
            manager.OnPromptChange?.Invoke(actorId);
        }

        [Restores(Dlg, "CanTalk")]
        public static bool Dlg_CanTalk(ref DialogueModule.Component self)
        {
            if (!self.ReadyToTalk) return false;
            return self.IsDialogueAvailable;
        }

        [Restores(Dlg, "IsTalking")]
        public static bool Dlg_IsTalking(ref DialogueModule.Component self, int a_agentId) => self.AgentId == a_agentId;

        [Restores(Dlg, "NextDialogue")]
        public static void Dlg_NextDialogue(ref DialogueModule.Component self)
        {
            if (self.DialoguesIndex != self.RepeatableIndex) self.DialoguesIndex++;
            DialogueModule.Component.Components.Commit(self, true);
            if (self.DialoguesIndex > self.RepeatableIndex) self.ClearRepeatable();
            self.UpdatePromptState();
        }

        // ================================================================ trader module components (save data)

        [Restores("Core.Trader.TraderModule/Component", "SerializeChild")]
        public static void Trader_SerializeChild(ref TraderModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddInt(41, ref self.TraderAreaId, 0);
            a_serializer.AddEnum(41, ref self.TraderState, TraderModule.Component.ETraderState.None);
            a_serializer.AddSO(41, ref self.TraderData, null);
        }

        [Restores("Core.Trader.TraderAreaModule/Component", "SerializeChild")]
        public static void Area_SerializeChild(ref TraderAreaModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddInt(41, ref self.TraderArriveTimeMinutes, 0);
            a_serializer.AddInt(41, ref self.CurrentTraderId, 0);
            a_serializer.AddInt(41, ref self.CurrentStallId, 0);
        }

        [Restores("Core.Trader.TraderStallModule/Component", "SerializeChild")]
        public static void Stall_SerializeChild(ref TraderStallModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddInt(41, ref self.TraderAreaId, 0);
            a_serializer.AddEnum(41, ref self.State, TraderStallModule.Component.ETraderStallState.NONE);
            a_serializer.AddList(41, ref self.PurchaseHistory, new List<UID>());
            a_serializer.AddList(41, ref self.AvailableStock, new List<UID>());
        }

        // ================================================================ TraderState

        [Restores(State, ".ctor")]
        public static void State_Ctor(TraderState self) { }

        [Restores(State, "Clear")]
        public static void State_Clear(TraderState self)
        {
            self.TraderId = 0;
            self.TraderAreaId = 0;
            self.TraderStallId = 0;
        }

        [Restores(State, "FromTraderId")]
        public static void State_FromTraderId(TraderState self, int a_traderId)
        {
            self.TraderId = 0;
            self.TraderAreaId = 0;
            self.TraderStallId = 0;
            if (!TraderModule.Component.Components.TryGet(a_traderId, out TraderModule.Component _)) return;
            self.TraderId = a_traderId;
            self.TraderAreaId = TraderState.AreaFromTrader(a_traderId); // inlined natively
            self.TraderStallId = TraderState.StallFromArea(self.TraderAreaId);
        }

        [Restores(State, "FromStallId")]
        public static void State_FromStallId(TraderState self, int a_stallId)
        {
            self.TraderId = 0;
            self.TraderAreaId = 0;
            self.TraderStallId = 0;
            if (!TraderStallModule.Component.Components.TryGet(a_stallId, out TraderStallModule.Component _)) return;
            self.TraderStallId = a_stallId;
            self.TraderAreaId = TraderState.AreaFromStall(a_stallId); // inlined natively
            self.TraderId = TraderState.TraderFromArea(self.TraderAreaId);
        }

        [Restores(State, "FromAreaId")]
        public static void State_FromAreaId(TraderState self, int a_areaId)
        {
            self.TraderId = 0;
            self.TraderAreaId = 0;
            self.TraderStallId = 0;
            if (!TraderAreaModule.Component.Components.TryGet(a_areaId, out TraderAreaModule.Component _)) return;
            self.TraderAreaId = a_areaId;
            self.TraderStallId = TraderState.StallFromArea(self.TraderAreaId);
            self.TraderId = TraderState.TraderFromArea(self.TraderAreaId);
        }

        // Each link only counts when both sides point at each other.
        [Restores(State, "AreaFromTrader")]
        public static int State_AreaFromTrader(int a_traderId)
        {
            if (TraderModule.Component.Components.TryGet(a_traderId, out TraderModule.Component traderC)
                && TraderAreaModule.Component.Components.TryGet(traderC.TraderAreaId, out TraderAreaModule.Component areaC)
                && areaC.CurrentTraderId == a_traderId)
                return traderC.TraderAreaId;
            return -1;
        }

        [Restores(State, "StallFromArea")]
        public static int State_StallFromArea(int a_areaId)
        {
            if (TraderAreaModule.Component.Components.TryGet(a_areaId, out TraderAreaModule.Component areaC)
                && TraderStallModule.Component.Components.TryGet(areaC.CurrentStallId, out TraderStallModule.Component stallC)
                && stallC.TraderAreaId == a_areaId)
                return stallC.ActorId;
            return -1;
        }

        [Restores(State, "TraderFromArea")]
        public static int State_TraderFromArea(int a_areaId)
        {
            if (TraderAreaModule.Component.Components.TryGet(a_areaId, out TraderAreaModule.Component areaC)
                && TraderModule.Component.Components.TryGet(areaC.CurrentTraderId, out TraderModule.Component traderC)
                && traderC.TraderAreaId == a_areaId)
                return traderC.ActorId;
            return -1;
        }

        [Restores(State, "AreaFromStall")]
        public static int State_AreaFromStall(int a_stallId)
        {
            if (TraderStallModule.Component.Components.TryGet(a_stallId, out TraderStallModule.Component stallC)
                && TraderAreaModule.Component.Components.TryGet(stallC.TraderAreaId, out TraderAreaModule.Component areaC)
                && areaC.CurrentStallId == a_stallId)
                return areaC.ActorId;
            return -1;
        }

        // ================================================================ TraderNotification

        [Restores("Core.Trader.TraderNotification", ".ctor")]
        public static void Notif_Ctor(ref TraderNotification self, NotificationStyleSO a_style, int a_traderId)
        {
            TraderNotification.__bf_Style(ref self) = a_style;
            self.TraderId = a_traderId;
            TraderNotification.__bf_CustomDisplayTime(ref self) = -1;
            TraderNotification.__bf_OverrideSoundData(ref self) = null;
            TraderNotification.__bf_TriggerTime(ref self) = CalendarManager.Instance.m_time.MinuteCount;
        }

        // The exported struct carries an empty explicit implementation that hides the default interface method
        // (native has no own body: the slot is NotificationStyleSO.INotification.TrySetTriggerTime).
        [Restores("Core.Trader.TraderNotification", "Core.UI.Visuals.Notifications.NotificationStyleSO.INotification.TrySetTriggerTime")]
        public static void Notif_TrySetTriggerTime(ref TraderNotification self)
        {
            if (self.TriggerTime <= 0) TraderNotification.__bf_TriggerTime(ref self) = CalendarManager.Instance.m_time.MinuteCount;
        }

        // ================================================================ TraderSystem

        [Restores(Sys, ".ctor")]
        public static void Sys_Ctor(TraderSystem self)
        {
            // base("Trader System"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Trader System";
            self.ProfileMarker = new Unity.Profiling.ProfilerMarker("Trader System System");
        }

        [Restores(Sys, ".cctor")]
        public static void Sys_Cctor()
        {
            TraderSystem.__f_s_traderState() = new TraderState();
        }

        static CalendarTime LocalNow(TraderSystem self) => TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime);

        [Restores(Sys, "TickInternal")]
        public static void Sys_TickInternal(TraderSystem self)
        {
            self.Data.ActorCache.Clear();
            TraderStallModule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int stallId in self.Data.ActorCache)
            {
                if (!TraderStallModule.Component.Components.TryGet(stallId, out TraderStallModule.Component stallC)) continue;
                TraderStallModule.Component.ETraderStallState previous = stallC.State;
                if (!self.TryProcessStall(ref stallC)) continue;
                stallC.Commit(true);
                if (stallC.State == TraderStallModule.Component.ETraderStallState.Active
                    && previous == TraderStallModule.Component.ETraderStallState.SettingUp)
                    self.TriggerOpenNotif(stallC.TraderAreaId);
            }
        }

        [Restores(Sys, "TriggerOpenNotif")]
        public static void Sys_TriggerOpenNotif(TraderSystem self, int a_traderAreaId)
        {
            if (!TraderAreaModule.Component.Components.TryGet(a_traderAreaId, out TraderAreaModule.Component areaC)) return;
            if (areaC.CurrentTraderId <= 0) return;
            NotificationData.Add(new TraderNotification(self.TraderNotificationStyle, areaC.CurrentTraderId));
        }

        // Stall life cycle: NONE -> SettingUp -> (OpenStall) Active -> (closing time / sold out) PackingUp -> destroyed.
        [Restores(Sys, "TryProcessStall")]
        public static bool Sys_TryProcessStall(TraderSystem self, ref TraderStallModule.Component a_traderStallC)
        {
            if (ActorManager.Instance.IsAwaitingDestruction(a_traderStallC.ActorId)) return false;
            TraderState state = TraderSystem.__f_s_traderState();
            state.FromStallId(a_traderStallC.ActorId);
            switch (a_traderStallC.State)
            {
                case TraderStallModule.Component.ETraderStallState.NONE:
                    a_traderStallC.State = TraderStallModule.Component.ETraderStallState.SettingUp;
                    return true;
                case TraderStallModule.Component.ETraderStallState.SettingUp:
                    self.OpenStall(TraderSystem.__f_s_traderState(), ref a_traderStallC);
                    return true;
                case TraderStallModule.Component.ETraderStallState.Active:
                {
                    bool result = self.ManageStall(TraderSystem.__f_s_traderState(), ref a_traderStallC, out bool isClosed);
                    if (!isClosed) return result;
                    // inlined CloseStall
                    TraderState closing = TraderSystem.__f_s_traderState();
                    int stallId = closing.TraderStallId;
                    int traderId = closing.TraderId;
                    if (OwnerModule.Component.Components.TryGet(stallId, out OwnerModule.Component ownerC))
                    {
                        ownerC.RemoveActorFromSlot(traderId);
                        ownerC.Commit(true);
                    }
                    self.TrySetTraderState(ref a_traderStallC, TraderModule.Component.ETraderState.Closing);
                    a_traderStallC.State = TraderStallModule.Component.ETraderStallState.PackingUp;
                    return true;
                }
                case TraderStallModule.Component.ETraderStallState.PackingUp:
                    self.DestroyStall(TraderSystem.__f_s_traderState(), ref a_traderStallC);
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Sys, "OpenStall")]
        public static void Sys_OpenStall(TraderSystem self, TraderState a_traderState, ref TraderStallModule.Component a_traderStallC)
        {
            self.RollInitialStock(ref a_traderStallC, a_traderState);
            self.TryCreateStockDisplay(ref a_traderStallC);
            self.TrySetTraderState(ref a_traderStallC, TraderModule.Component.ETraderState.Active);
            AssignTraderToStall(a_traderStallC.ActorId, a_traderState.TraderId); // inlined TryAssignTrader
            a_traderStallC.State = TraderStallModule.Component.ETraderStallState.Active;
        }

        static void AssignTraderToStall(int a_stallId, int a_traderId)
        {
            if (!OwnerModule.Component.Components.TryGet(a_stallId, out OwnerModule.Component ownerC)) return;
            GlobalVariableManager.TryGet<GlobalVars_Permissions>(out GlobalVars_Permissions permissions);
            if (!ownerC.TryGetFreeSlot(permissions.WorkPermission, out int slot)) return;
            ownerC.AssignActorToSlot(a_traderId, slot, true, true, true);
            ownerC.Commit(true);
        }

        [Restores(Sys, "TryAssignTrader")]
        public static void Sys_TryAssignTrader(TraderSystem self, int a_stallId, int a_traderId) =>
            AssignTraderToStall(a_stallId, a_traderId);

        [Restores(Sys, "UnassignTrader")]
        public static void Sys_UnassignTrader(TraderSystem self, int a_stallId, int a_traderId)
        {
            if (!OwnerModule.Component.Components.TryGet(a_stallId, out OwnerModule.Component ownerC)) return;
            ownerC.RemoveActorFromSlot(a_traderId);
            ownerC.Commit(true);
        }

        // One roll per stock position of the stall.
        [Restores(Sys, "RollInitialStock")]
        public static void Sys_RollInitialStock(TraderSystem self, ref TraderStallModule.Component a_traderStallC, TraderState a_state)
        {
            if (!TraderModule.Component.Components.TryGet(a_state.TraderId, out TraderModule.Component traderC)) return;
            if (a_traderStallC.AvailableStock == null) a_traderStallC.AvailableStock = new List<UID>();
            List<UID> stock = a_traderStallC.AvailableStock;
            StockItemCollection inventory = traderC.TraderData.Inventory;
            CalendarTime time = LocalNow(self);
            int count = a_traderStallC.Source.StockPositions.Length;
            inventory.RollInitialStock(time, count, ref stock);
            a_traderStallC.AvailableStock = stock;
        }

        // Makes the number of stock display children match the stall's stock positions, places them, then fills them.
        [Restores(Sys, "TryCreateStockDisplay")]
        public static void Sys_TryCreateStockDisplay(TraderSystem self, ref TraderStallModule.Component a_traderStallC)
        {
            if (self.StockDisplay == null) return;
            using (ThreadSafeListPool<int>.Get(out List<int> displays))
            {
                Actor.GetChildrenOfType(a_traderStallC.ActorId, self.StockDisplay, ref displays);
                int missing = a_traderStallC.Source.StockPositions.Length - displays.Count;
                if (missing > 0)
                {
                    PositionModule.Component posC = PositionModule.Component.Components.Get(a_traderStallC.ActorId);
                    ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                    // inlined LevelPosition.WorldPosition
                    Vector3 worldPosition = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                        ? LevelPosition.__bf_RawWorldPosition(ref lp)
                        : LevelPosition.__bf_RotatedWorldPosition(ref lp);
                    for (int i = 0; i < missing; i++)
                    {
                        Actor display = ActorManager.Instance.CreateChildActorWithPosition(self.StockDisplay, worldPosition, Vector3.zero,
                            LevelPosition.__f_m_level(ref lp), a_traderStallC.ActorId, null, "", -1, false, false, false);
                        displays.Add(display.Id);
                    }
                }
                else if (missing < 0)
                {
                    int last = displays[displays.Count - 1];
                    displays.RemoveAt(displays.Count - 1);
                    ActorManager.Instance.DestroyActor(last, false);
                }
                for (int i = 0; i < a_traderStallC.Source.StockPositions.Length; i++)
                    PositionModule.Component.SetLocalPosition(displays[i], a_traderStallC.Source.StockPositions[i], true);
                self.TryRefreshStock(ref a_traderStallC);
            }
        }

        [Restores(Sys, "IsAllStockExhausted")]
        public static bool Sys_IsAllStockExhausted(TraderSystem self, TraderState a_traderState, ref TraderStallModule.Component a_traderStallC)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> displays))
            {
                Actor.GetChildrenOfType(a_traderStallC.ActorId, self.StockDisplay, ref displays);
                foreach (int displayId in displays)
                {
                    if (!StockDisplayModule.Component.Components.TryGet(displayId, out StockDisplayModule.Component displayC)) continue;
                    if (!displayC.IsOutOfStock) return false;
                }
                return !self.HasValidItemsInBackCatalogue(a_traderState);
            }
        }

        [Restores(Sys, "HasValidItemsInBackCatalogue")]
        public static bool Sys_HasValidItemsInBackCatalogue(TraderSystem self, TraderState a_traderState)
        {
            StockItem.SourceRef source = new StockItem.SourceRef();
            source.FromTrader(a_traderState.TraderId);
            using (ThreadSafeListPool<StockItem>.Get(out List<StockItem> items))
            {
                source.StockCollection.GetAllStockItems(ref items);
                foreach (StockItem item in items)
                {
                    if (!source.GetKnownState(item, out bool _, out bool _)) continue;
                    if (!source.HasStock(item)) continue;
                    return true;
                }
                return false;
            }
        }

        // Restocks every display that is sold out or whose item can no longer be sold today.
        [Restores(Sys, "TryRefreshStock")]
        public static bool Sys_TryRefreshStock(TraderSystem self, ref TraderStallModule.Component a_traderStallC)
        {
            // inlined ActorManager.TryGetActor
            if (!ActorManager.Instance.m_actors.TryGetValue(a_traderStallC.ActorId, out Actor _)) return false;
            bool refreshed = false;
            using (ThreadSafeListPool<int>.Get(out List<int> displays))
            {
                Actor.GetChildrenOfType(a_traderStallC.ActorId, self.StockDisplay, ref displays);
                foreach (int displayId in displays)
                {
                    if (!StockDisplayModule.Component.Components.TryGet(displayId, out StockDisplayModule.Component displayC)) continue;
                    if (!displayC.IsOutOfStock)
                    {
                        StockItem item = displayC.Item;
                        if (item.CanSpawn(LocalNow(self))) continue;
                    }
                    if (self.Restock(ref a_traderStallC, ref displayC)) refreshed = true;
                }
            }
            return refreshed;
        }

        [Restores(Sys, "Restock")]
        public static bool Sys_Restock(TraderSystem self, ref TraderStallModule.Component a_traderStallC, ref StockDisplayModule.Component a_stockDisplayC)
        {
            if (a_stockDisplayC.Item != null)
            {
                if (a_traderStallC.PurchaseHistory == null) a_traderStallC.PurchaseHistory = new List<UID>();
                a_traderStallC.PurchaseHistory.Add(StockItem.__f_m_uid(a_stockDisplayC.Item));
            }
            TraderState state = new TraderState();
            state.FromStallId(a_traderStallC.ActorId);
            if (!TraderModule.Component.Components.TryGet(state.TraderId, out TraderModule.Component traderC)) return false;
            a_stockDisplayC.SetStock(traderC.TraderData.Inventory, null);
            a_stockDisplayC.Commit(true);
            using (ThreadSafeListPool<UID>.Get(out List<UID> current))
            {
                self.GetCurrentStock(ref a_traderStallC, ref current);
                CalendarTime time = LocalNow(self);
                StockItem item = traderC.TraderData.Inventory.RollInventory(a_traderStallC.AvailableStock, current, ref time);
                if (item == null) return false;
                a_stockDisplayC.SetStock(traderC.TraderData.Inventory, item);
                a_stockDisplayC.Commit(true);
                return true;
            }
        }

        [Restores(Sys, "GetCurrentStock")]
        public static void Sys_GetCurrentStock(TraderSystem self, ref TraderStallModule.Component a_traderStallC, ref List<UID> a_value)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> displays))
            {
                Actor.GetChildrenOfType(a_traderStallC.ActorId, self.StockDisplay, ref displays);
                foreach (int displayId in displays)
                {
                    if (!StockDisplayModule.Component.Components.TryGet(displayId, out StockDisplayModule.Component displayC)) continue;
                    if (displayC.Item == null) continue;
                    a_value.Add(StockItem.__f_m_uid(displayC.Item));
                }
            }
        }

        // Closes when the trader is gone, the stay (TraderDurationMinutes after arrival) is over, or nothing is left to sell.
        [Restores(Sys, "ManageStall")]
        public static bool Sys_ManageStall(TraderSystem self, TraderState a_traderState, ref TraderStallModule.Component a_traderStallC, out bool a_isClosed)
        {
            if (!TraderModule.Component.Components.TryGet(a_traderState.TraderId, out TraderModule.Component traderC) && traderC.TraderData == null)
            {
                a_isClosed = true;
                return true;
            }
            if (!TraderAreaModule.Component.Components.TryGet(a_traderState.TraderAreaId, out TraderAreaModule.Component areaC))
            {
                a_isClosed = true;
                return true;
            }
            int closeTime = areaC.TraderArriveTimeMinutes + DataSourceValue<int>.GetOrElse(self.TraderDurationMinutes, 0);
            CalendarTime now = LocalNow(self);
            CalendarData calendarData = CalendarManager.Instance.m_data;
            // inlined CalendarTime.GetTotalTimeInMinutes
            int nowMinutes = (int)Math.Floor(now.TotalTimeInSeconds / (double)calendarData.SecondsPerMinute);
            if (nowMinutes > closeTime)
            {
                a_isClosed = true;
                return true;
            }
            if (self.TryRefreshStock(ref a_traderStallC))
            {
                a_isClosed = false;
                return true;
            }
            a_isClosed = self.IsAllStockExhausted(a_traderState, ref a_traderStallC);
            return false;
        }

        [Restores(Sys, "CloseStall")]
        public static void Sys_CloseStall(TraderSystem self, TraderState a_traderState, ref TraderStallModule.Component a_traderStallC)
        {
            int stallId = a_traderState.TraderStallId;
            int traderId = a_traderState.TraderId;
            if (OwnerModule.Component.Components.TryGet(stallId, out OwnerModule.Component ownerC))
            {
                ownerC.RemoveActorFromSlot(traderId);
                ownerC.Commit(true);
            }
            self.TrySetTraderState(ref a_traderStallC, TraderModule.Component.ETraderState.Closing);
            a_traderStallC.State = TraderStallModule.Component.ETraderStallState.PackingUp;
        }

        [Restores(Sys, "DestroyStall")]
        public static void Sys_DestroyStall(TraderSystem self, TraderState a_traderState, ref TraderStallModule.Component a_traderStallC)
        {
            if (TraderAreaModule.Component.Components.TryGet(a_traderStallC.TraderAreaId, out TraderAreaModule.Component areaC))
            {
                if (TraderModule.Component.Components.TryGet(areaC.CurrentTraderId, out TraderModule.Component traderC))
                {
                    traderC.TraderState = TraderModule.Component.ETraderState.Leaving;
                    traderC.Commit(true);
                }
                areaC.CurrentTraderId = -1;
                areaC.CurrentStallId = -1;
                areaC.Commit(true);
            }
            ActorManager actorManager = ActorManager.Instance;
            int stallId = a_traderStallC.ActorId;
            // inlined ActorManager.TryGetActor
            if (actorManager.m_actors.TryGetValue(stallId, out Actor _))
                actorManager.DestroyActorImmediate(stallId);
        }

        [Restores(Sys, "TrySetTraderState")]
        public static void Sys_TrySetTraderState(TraderSystem self, ref TraderStallModule.Component a_traderStallC, TraderModule.Component.ETraderState a_state)
        {
            if (!TraderAreaModule.Component.Components.TryGet(a_traderStallC.TraderAreaId, out TraderAreaModule.Component areaC)) return;
            if (!TraderModule.Component.Components.TryGet(areaC.CurrentTraderId, out TraderModule.Component traderC)) return;
            traderC.TraderState = a_state;
            traderC.Commit(true);
        }
    }
}
