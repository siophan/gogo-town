using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules.Spawning;
using Core.Assets;
using Core.Calendar.Agenda.Events;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Seeds;
using Core.Sim.Systems.Agenda;
using Core.Utils;
using UnityEngine;
using S_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using S_HubC = Core.Actors.Modules.Spawning.SpawnHubModule.Component;

namespace GGT.Recovery.States {
    // LogicElement_TryEnqueueSpawnEvent and LogicElement_TryDiscoverSeed (ISIL LogicElement_*.txt). The bodies read are
    // the LogicComponent instantiations (Owner +44, Agent +48, Blackboard +32).
    public static class R7LogicDSpawnSeed {
        const string TES = "Core.GameLogic.Logic.Elements.LogicElement_TryEnqueueSpawnEvent";
        const string TDS = "Core.GameLogic.Logic.Elements.LogicElement_TryDiscoverSeed";

        // ================================================================ LogicElement_TryEnqueueSpawnEvent

        [Restores(TES, ".ctor")]
        public static void Enqueue_Ctor(LogicElement_TryEnqueueSpawnEvent self) { }

        // The owner hub has a spawn event, none running, and the agenda does not hold it yet.
        // approx: the agenda check is an interface call through slot 6 of IAgendaSystem with the spawn event, returning
        // bool; read as IsEnqueuedOrActive (the interface getter IAgendaSystem.Get supplies the instance).
        [Restores(TES, "CanExecute")]
        public static bool Enqueue_CanExecute<T>(LogicElement_TryEnqueueSpawnEvent self, T a_owner) where T : ILogicOwner {
            if (!S_HubC.Components.TryGet(a_owner.Owner, out S_HubC hub)) return false;
            if (hub.Source.SpawnEvent == null) return false;
            if (hub.ActiveSpawnEvent != null) return false;
            IAgendaSystem agenda = IAgendaSystem.Get;
            if (agenda == null) return false;
            return !agenda.IsEnqueuedOrActive(hub.Source.SpawnEvent);
        }

        // Host only: puts the hub's spawn event on the agenda (now, or at the next free time in its day range) and drops
        // the owner's agenda event marker.
        [Restores(TES, "Execute")]
        public static bool Enqueue_Execute<T>(LogicElement_TryEnqueueSpawnEvent self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            S_HubC hub = S_HubC.Components.Get(a_owner.Owner);
            if (IAgendaSystem.Get is AgendaSystem_Host host) {
                if (!self.Immediate) a_success = host.AddEventToNextAvailableTime(hub.Source.SpawnEvent, hub.Source.SpawnRangeInDays);
                else a_success = host.AddEventImmediately(hub.Source.SpawnEvent);
                if (a_success && AgendaEventActorComponent.Components.Has(a_owner.Owner)) {
                    AgendaEventActorComponent.Components.Remove(a_owner.Owner, false);
                }
            } else {
                a_success = false;
            }
            return true;
        }

        // ================================================================ LogicElement_TryDiscoverSeed

        [Restores(TDS, ".ctor")]
        public static void Seed_Ctor(LogicElement_TryDiscoverSeed self) {
            LogicElement_TryDiscoverSeed.__f_m_quantity(self) = new Vector2Int(1, 3);
            LogicElement_TryDiscoverSeed.__f_m_successOut(self) = new VariableBool.Ref();
            LogicElement_TryDiscoverSeed.__f_m_seedCache(self) = new List<SeedType>();
        }

        [Restores(TDS, "CanExecute")]
        public static bool Seed_CanExecute<T>(LogicElement_TryDiscoverSeed self, T a_owner) where T : ILogicOwner => true;

        [Restores(TDS, "CanTerminateInternal")]
        public static bool Seed_CanTerminateInternal<T>(LogicElement_TryDiscoverSeed self, T a_owner, S_ExecState a_state) where T : ILogicOwner => true;

        // Every seed type that is ready to be discovered is added to a_results.
        [Restores(TDS, "GetAvailableToDiscover")]
        public static int Seed_GetAvailableToDiscover(LogicElement_TryDiscoverSeed self, ref List<SeedType> a_results) {
            if (!GameDataManager.Instance.TryGetData<GameData_Inventory_SeedType>(out GameData_Inventory_SeedType inventory)) return 0;
            foreach (SeedType seed in AssetManager.Instance.GetAssetsOfType<SeedType>()) {
                if (inventory.IsReadyToDiscover(seed)) a_results.Add(seed);
            }
            return a_results.Count;
        }

        // With the player's or the NPC's chance (x in y) a random discoverable seed is added to the seed inventory
        // (m_quantity range, inclusive); m_successOut tells whether that happened.
        [Restores(TDS, "Execute")]
        public static bool Seed_Execute<T>(LogicElement_TryDiscoverSeed self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            bool found = false;
            List<SeedType> cache = LogicElement_TryDiscoverSeed.__f_m_seedCache(self);
            cache.Clear();
            if (self.GetAvailableToDiscover(ref LogicElement_TryDiscoverSeed.__f_m_seedCache(self)) > 0) {
                int agent = a_owner.Agent;
                Vector2Int chance = (agent >= 1 && agent <= 4)
                    ? LogicElement_TryDiscoverSeed.__f_m_playerChance(self)
                    : LogicElement_TryDiscoverSeed.__f_m_npcChance(self);
                if (Rando.transitory.Next(0, chance.y) + 1 <= chance.x) {
                    Rando.transitory.TryGetRandomElement(LogicElement_TryDiscoverSeed.__f_m_seedCache(self), out SeedType seed);
                    GameDataManager.Instance.TryGetData<GameData_Inventory_SeedType>(out GameData_Inventory_SeedType inventory);
                    Vector2Int quantity = LogicElement_TryDiscoverSeed.__f_m_quantity(self);
                    int amount = Rando.transitory.Next(quantity.x, quantity.y + 1);
                    inventory.Add(-1, true, seed, amount, false); // inlined in native
                    found = true;
                }
            }
            // inlined Blackboard.Instance.SetValue(VariableRef<bool>, bool)
            a_owner.Blackboard.SetValue<bool>(VariableRef.__f_m_guid(LogicElement_TryDiscoverSeed.__f_m_successOut(self)), found);
            a_success = true;
            return true;
        }
    }
}
