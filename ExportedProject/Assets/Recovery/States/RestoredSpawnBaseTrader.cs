using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Common;
using Core.Debugging;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Produce;
using Core.Sandbox;
using Core.Stock;
using Core.Trader;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Native: TraderHelper.txt (0x18082dcf0..), TraderDataSO.txt (0x18082cde0..), NPCVIPSO.txt (0x180941280..),
    // TraderAreaModule_NestedType_Component.txt get_IsFree (0x18082cba0).
    public static class RestoredSpawnBaseTrader
    {
        const string Helper = "Core.Trader.TraderHelper";
        const string Data = "Core.Trader.TraderDataSO";
        const string Vip = "Core.NPC.NPCVIPSO";

        // ---------------------------------------------------------------- TraderAreaModule.Component.IsFree (leaf)

        // Free = no stall, no trader on the way, and the area actor has no children.
        [Restores("Core.Trader.TraderAreaModule/Component", "get_IsFree")]
        public static bool Area_get_IsFree(ref TraderAreaModule.Component self)
        {
            if (self.CurrentStallId > 0) return false;
            if (self.CurrentTraderId > 0) return false;
            // inlined ActorManager.TryGetActor
            if (!ActorManager.Instance.m_actors.TryGetValue(self.ActorId, out Actor actor)) return true;
            return Actor.__f_m_children(actor).Count == 0;
        }

        // ---------------------------------------------------------------- StockItem.CanSpawn / ProduceGroup.CanProduce (leaves)

        // Native: StockItem.txt CanSpawn (0x1808a1920), ProduceGroup.txt CanProduce (0x1809083d0).
        [Restores("Core.Stock.StockItem", "CanSpawn")]
        public static bool StockItem_CanSpawn(StockItem self, CalendarTime a_time)
        {
            if (self.ShowCondition != null)
            {
                // inlined ConditionSO.Evaluate(CalendarTime, CalendarData)
                if (!self.ShowCondition.Condition.Group.Evaluate(a_time, CalendarManager.Instance.m_data)) return false;
            }
            int cap = 0;
            if (self.Currency != null && self.Currency.TryGetCap(out cap) && cap < StockItem.__f_Cost(self)) return false;
            return self.Item.CanProduce();
        }

        [Restores("Core.Produce.ProduceGroup", "CanProduce")]
        public static bool ProduceGroup_CanProduce(ref ProduceGroup self)
        {
            if (self.Produce != null && self.Produce is IProduce produce) return IProduce.CanProduce(produce);
            return false;
        }

        // ---------------------------------------------------------------- TraderHelper

        [Restores(Helper, "GetFreeTradingAreas")]
        public static bool GetFreeTradingAreas(out int a_quantity)
        {
            a_quantity = 0;
            using (ThreadSafeListPool<int>.Get(out List<int> areas))
            {
                TraderAreaModule.Component.Components.GetActors(areas);
                foreach (int areaId in areas)
                {
                    if (!TraderAreaModule.Component.Components.TryGet(areaId, out TraderAreaModule.Component areaC)) continue;
                    if (!DisabledActors.IsActionsModuleActive(areaId, false)) continue;
                    if (!areaC.IsFree) continue;
                    a_quantity++;
                }
                return a_quantity > 0;
            }
        }

        [Restores(Helper, "GetFreeTradingAreas")]
        public static void GetFreeTradingAreaIds(ref HashSet<int> a_areaIds)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> areas))
            {
                TraderAreaModule.Component.Components.GetActors(areas);
                foreach (int areaId in areas)
                {
                    if (!TraderAreaModule.Component.Components.TryGet(areaId, out TraderAreaModule.Component areaC)) continue;
                    if (!areaC.IsFree) continue;
                    a_areaIds.Add(areaId);
                }
            }
        }

        [Restores(Helper, "CanOpenStall")]
        public static bool CanOpenStall(int a_agent, int a_areaId)
        {
            if (!TraderModule.Component.Components.TryGet(a_agent, out TraderModule.Component traderC)) return false;
            if (!TraderAreaModule.Component.Components.TryGet(a_areaId, out TraderAreaModule.Component areaC)) return false;
            if (traderC.TraderData == null) return false;
            if (!areaC.IsFree) return false;
            if (traderC.TraderAreaId > 0) return false;
            return true;
        }

        [Restores(Helper, "IsAreaFreeOrUsedBy")]
        public static bool IsAreaFreeOrUsedBy(int a_agent, int a_areaId)
        {
            if (!TraderModule.Component.Components.TryGet(a_agent, out TraderModule.Component traderC)) return false;
            if (!TraderAreaModule.Component.Components.TryGet(a_areaId, out TraderAreaModule.Component areaC)) return false;
            if (areaC.IsFree) return traderC.TraderAreaId > 0; // as native (0x18082ea38: cmp TraderAreaId, 0; setg)
            if (traderC.TraderAreaId != a_areaId) return false;
            return areaC.CurrentTraderId == a_agent;
        }

        [Restores(Helper, "AssignTrader")]
        public static bool AssignTrader(ref TraderModule.Component a_traderC, int a_areaId, int a_timeInMinutes)
        {
            if (!TraderHelper.CanOpenStall(a_traderC.ActorId, a_areaId)) return false;
            TraderAreaModule.Component areaC = TraderAreaModule.Component.Components.Get(a_areaId);
            a_traderC.TraderAreaId = a_areaId;
            areaC.CurrentTraderId = a_traderC.ActorId;
            areaC.TraderArriveTimeMinutes = a_timeInMinutes;
            areaC.Commit(true);
            return true;
        }

        // Spawns the trader's stall prop as a child of the trading area and links area <-> stall.
        [Restores(Helper, "CreateStall")]
        public static bool CreateStall(int a_agent, int a_areaId)
        {
            TraderModule.Component traderC = TraderModule.Component.Components.Get(a_agent);
            TraderAreaModule.Component areaC = TraderAreaModule.Component.Components.Get(a_areaId);
            if (traderC.TraderData == null) return false;
            // inlined ActorManager.TryGetActor
            if (!ActorManager.Instance.m_actors.TryGetValue(a_areaId, out Actor areaActor)) return false;
            ActorType stallType = TraderHelper.GetStall(Actor.__f_m_actorType(areaActor), areaC.Source, traderC.TraderData);
            if (stallType == null) return false;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_areaId);
            ActorManager actorManager = ActorManager.Instance;
            ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            // inlined LevelPosition.WorldPosition
            Vector3 worldPosition = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref lp);
            Actor stall = actorManager.CreateChildActorWithPosition(stallType, worldPosition, Vector3.zero,
                LevelPosition.__f_m_level(ref lp), a_areaId, null, "", -1, false, false, false);
            if (!TraderStallModule.Component.Components.TryGet(stall.Id, out TraderStallModule.Component stallC))
            {
                Debug.LogException(new Exception(string.Format("Stall {0} is missing trader stall component", stallType)));
                return false;
            }
            areaC.CurrentStallId = stall.Id;
            areaC.Commit(true);
            stallC.TraderAreaId = a_areaId;
            stallC.Commit(true);
            GridManager.Instance.m_bootFootprintActorId = stall.Id;
            return true;
        }

        // The trader's own stall for this kind of area when it has one, else the area's default stall.
        [Restores(Helper, "GetStall")]
        public static ActorType GetStall(ActorType a_areaType, TraderAreaModule a_source, TraderDataSO a_traderData)
        {
            TraderDataSO.Stall[] stalls = a_traderData.AlternativeStalls;
            for (int i = 0; i < stalls.Length; i++)
            {
                TraderDataSO.Stall stall = stalls[i];
                if (stall.Area == a_areaType && stall.Override != null)
                    return stall.Override;
            }
            return a_source.DefaultStall;
        }

        [Restores(Helper, "IsOnSaleAtStall")]
        public static bool IsOnSaleAtStall(int a_traderStallId, StockItem a_stockItem)
        {
            if (a_traderStallId <= 0) return true;
            if (!TraderStallModule.Component.Components.TryGet(a_traderStallId, out TraderStallModule.Component stallC)) return false;
            if (stallC.AvailableStock == null) return false;
            UID uid = StockItem.__f_m_uid(a_stockItem);
            if (stallC.AvailableStock.Count == 0) return false;
            return stallC.AvailableStock.Contains(uid);
        }

        [Restores(Helper, "IsOnSaleAtArea")]
        public static bool IsOnSaleAtArea(int a_traderAreaId, StockItem a_stockItem)
        {
            if (a_traderAreaId <= 0) return true;
            if (!TraderAreaModule.Component.Components.TryGet(a_traderAreaId, out TraderAreaModule.Component areaC)) return false;
            return IsOnSaleAtStall(areaC.CurrentStallId, a_stockItem); // inlined natively
        }

        [Restores(Helper, "TryGetArea")]
        public static bool TryGetArea(int a_actorId, out int a_traderAreaId)
        {
            int root = Actor.GetRootActor(a_actorId);
            if (TraderAreaModule.Component.Components.Has(root))
            {
                a_traderAreaId = root;
                return true;
            }
            a_traderAreaId = -1;
            return false;
        }

        [Restores(Helper, "IsAtMaxPurchase")]
        public static bool IsAtMaxPurchase(StockItem a_item)
        {
            if (SandboxModeHelper.IsSandboxMode) return true;
            return !a_item.Item.CanProduce();
        }

        [Restores(Helper, "CanSpawn")]
        public static bool Helper_CanSpawn(StockItem a_stockItem)
        {
            if (SandboxModeHelper.IsSandboxMode) return false;
            return a_stockItem.CanSpawn(CalendarManager.Instance.m_time);
        }

        // True when any stall in town currently stocks the item.
        [Restores(Helper, "IsAvailableNow")]
        public static bool IsAvailableNow(StockItem a_item)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> stalls))
            {
                TraderStallModule.Component.Components.GetActors(stalls);
                foreach (int stallId in stalls)
                {
                    TraderStallModule.Component stallC = TraderStallModule.Component.Components.Get(stallId);
                    if (stallC.AvailableStock != null && stallC.AvailableStock.Contains(StockItem.__f_m_uid(a_item)))
                        return true;
                }
                return false;
            }
        }

        // ---------------------------------------------------------------- TraderDataSO

        [Restores(Data, ".ctor")]
        public static void Data_Ctor(TraderDataSO self) { }

        [Restores(Data + "/Stall", ".ctor")]
        public static void Stall_Ctor(TraderDataSO.Stall self) { }

        [Restores(Data, "get_IsValid")]
        public static bool Data_get_IsValid(TraderDataSO self) =>
            self.TraderActorType != null && self.NPCDef != null && self.Inventory != null;

        [Restores(Data, "get_SpawnableSourceSO")]
        public static ScriptableObjectWithGUID Data_get_SpawnableSourceSO(TraderDataSO self) => self;

        [Restores(Data, "Spawn")]
        public static Actor Data_Spawn(TraderDataSO self, LevelPosition a_levelPosition)
        {
            // inlined with its default arguments
            Actor actor = ActorManager.Instance.CreateActorWithPosition(self.TraderActorType, a_levelPosition);
            if (!TraderModule.Component.Components.TryGet(actor.Id, out TraderModule.Component traderC))
                Log.Error(LogFilters.Traders, string.Format("Missing TraderModule on {0}", actor));
            else
            {
                traderC.TraderData = self;
                traderC.Commit(true);
            }
            if (!NPCDefinitionModule.Component.Components.TryGet(actor.Id, out NPCDefinitionModule.Component defC))
                Log.Error(LogFilters.Traders, string.Format("Missing NPCDefinitionModule on {0}", actor));
            else
            {
                defC.Init(actor.Id, null, self.NPCDef, true);
                defC.Commit(true);
            }
            if (DialogueModule.Component.Components.TryGet(actor.Id, out DialogueModule.Component dialogueC))
            {
                dialogueC.AddDialogue(self.Dialogue);
                dialogueC.SetRepeatable(true);
                dialogueC.Commit(true);
            }
            return actor;
        }

        [Restores(Data, "CanSpawn")]
        public static bool Data_CanSpawn(TraderDataSO self, CalendarTime a_time)
        {
            if (!self.IsValid) return false;
            if (self.HasSpawned()) return false;
            if (self.Inventory == null) return false;
            StockItem[] items = self.Inventory.m_inventory;
            for (int i = 0; i < items.Length; i++)
                if (items[i].CanSpawn(a_time))
                    return true;
            return false;
        }

        // True while an actor of the trader's type carrying this data is alive.
        [Restores(Data, "HasSpawned")]
        public static bool Data_HasSpawned(TraderDataSO self)
        {
            if (!ActorManager.Instance.m_actorsByType.TryGetValue(self.TraderActorType, out HashSet<int> actors)) return false;
            if (actors.Count == 0) return false;
            foreach (int actorId in actors)
                if (TraderModule.Component.Components.TryGet(actorId, out TraderModule.Component traderC) && traderC.TraderData == self)
                    return true;
            return false;
        }

        // ---------------------------------------------------------------- NPCVIPSO

        [Restores(Vip, ".ctor")]
        public static void Vip_Ctor(NPCVIPSO self) { }

        [Restores(Vip, "get_SpawnableSourceSO")]
        public static ScriptableObjectWithGUID Vip_get_SpawnableSourceSO(NPCVIPSO self) => self;

        [Restores(Vip, "get_IsValid")]
        public static bool Vip_get_IsValid(NPCVIPSO self) => self.Def != null && self.Archetype != null;

        // Uses the id reserved for this VIP when there is one, so the same actor id comes back on every visit.
        [Restores(Vip, "Spawn")]
        public static Actor Vip_Spawn(NPCVIPSO self, LevelPosition a_levelPosition)
        {
            if (self.Def == null || self.Archetype == null)
                throw new Exception("VIPs need Defs _AND_ Archetypes");
            ActorManager actorManager = ActorManager.Instance;
            if (!actorManager.m_reservedIds.TryGetValue(self.GUID, out int id))
                id = actorManager.GetNextFreeId();
            Actor actor = ActorManager.Instance.CreateActorWithPosition(self.Archetype.ActorType, a_levelPosition, -1, null, "", id,
                false, false, false, 0);
            if (NPCDefinitionModule.Component.Components.TryGet(actor.Id, out NPCDefinitionModule.Component defC))
            {
                defC.Init(actor.Id, null, self.Def, false);
                NPCDefinitionModule.Component.Components.Commit(defC, true);
            }
            self.Archetype.InitSpawnedActor(actor);
            return actor;
        }

        [Restores(Vip, "HasSpawned")]
        public static bool Vip_HasSpawned(NPCVIPSO self)
        {
            if (!ActorManager.Instance.m_actorsByType.TryGetValue(self.Archetype.ActorType, out HashSet<int> actors)) return false;
            if (actors.Count == 0) return false;
            foreach (int actorId in actors)
                if (NPCDefinitionModule.Component.Components.TryGet(actorId, out NPCDefinitionModule.Component defC) && defC.m_npcDef == self.Def)
                    return true;
            return false;
        }

        [Restores(Vip, "CanSpawn")]
        public static bool Vip_CanSpawn(NPCVIPSO self, CalendarTime a_time) => self.IsValid && !self.HasSpawned();
    }
}
