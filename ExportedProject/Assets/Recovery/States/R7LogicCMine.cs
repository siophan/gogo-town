using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Common;
using Core.Data;
using Core.Events;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Produce;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_MineResources (ISIL LogicElement_MineResources.txt, _NestedType_MineStateData.txt).
    // The generic Execute / CanExecute bodies read are the LogicComponent instantiations (Owner +44, Agent +48).
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (ForageModule.Components, ToolModule.Components, AudioEventModule.Components, ...) the component's own static
    // `Components` field is used: the getters return that same object.
    public static class R7LogicCMine {
        const string MR = "Core.GameLogic.Logic.Elements.LogicElement_MineResources";
        const string MRSD = MR + "/MineStateData";

        [Restores(MR, ".ctor")]
        public static void Ctor(LogicElement_MineResources self) {
            LogicElement_MineResources.__f_m_actorFrom(self) = new VariableActor.Ref();
            LogicElement_MineResources.__f_m_actorTo(self) = new VariableActor.Ref();
        }

        [Restores(MR, "GetLogicData")]
        public static ILogicStateData GetLogicData(LogicElement_MineResources self) => default(LogicElement_MineResources.MineStateData);

        [Restores(MR, "TrySetup")]
        public static bool TrySetup<T>(LogicElement_MineResources self, T a_owner) where T : ILogicOwner => true;

        // The source (m_actorFrom) must be forageable and not used up, and the miner (m_actorTo) must have battery.
        [Restores(MR, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_MineResources self, T a_owner) where T : ILogicOwner {
            int from = LogicElement_MineResources.__f_m_actorFrom(self).GetValue(a_owner);
            if (from <= 0) return false;
            int to = LogicElement_MineResources.__f_m_actorTo(self).GetValue(a_owner);
            if (to <= 0) return false;
            if (!ForageModule.Component.Components.TryGet(from, out ForageModule.Component forageC)) return false;
            if (forageC.Count >= forageC.Total && forageC.Total != 0) return false;
            return self.HasBattery(to);
        }

        // Next collection in Min..Max seconds (Rando.global.NextFloat inlined in native).
        [Restores(MR, "ResetTimer")]
        public static void ResetTimer(LogicElement_MineResources self, ref LogicElement_MineResources.MineStateData data) {
            data.TimeUntilNextResourceCollection = Rando.global.NextFloat(LogicElement_MineResources.__f_MinResourceCollectionTime(self),
                LogicElement_MineResources.__f_MaxResourceCollectionTime(self));
        }

        // A tool actor with battery left, or an actor holding such a tool.
        [Restores(MR, "HasBattery")]
        public static bool HasBattery(LogicElement_MineResources self, int a_target) {
            if (ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC)) return toolC.BatteryProgress > 0f;
            if (!ToolInteractorModule.Component.Components.TryGet(a_target, out ToolInteractorModule.Component interactorC)) return false;
            if (interactorC.ToolActorId <= 0) return false;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component heldC)) return false;
            return heldC.BatteryProgress > 0f;
        }

        // Counts down the timer; when it runs out, one forage of the source's produce is spawned for the owner
        // (OnForageComplete per spawned actor type), the gather / consumed audio is played on the source and the timer
        // restarts. A collection finishes the element: stat apply on the source, and for a player miner the
        // MineResources achievement and a treasure roll.
        [Restores(MR, "Execute")]
        public static bool Execute<T>(LogicElement_MineResources self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = false;
            if (!self.CanExecute(a_owner)) return true;
            int from = LogicElement_MineResources.__f_m_actorFrom(self).GetValue(a_owner);
            if (from <= 0) return true;
            int to = LogicElement_MineResources.__f_m_actorTo(self).GetValue(a_owner);
            if (to <= 0) return true;
            if (!ForageModule.Component.Components.TryGet(from, out ForageModule.Component forageC)) return true;
            bool collected = false;
            ref LogicElement_MineResources.MineStateData data = ref self.GetStateDataRef(a_owner);
            if (!data.Started) {
                data.Started = true;
                self.ResetTimer(ref data);
            }
            if (data.TimeUntilNextResourceCollection <= 0f) {
                ForageModule source = forageC.Source;
                int amount = Rando.transitory.Next(ForageModule.__f_m_amountPerForage(source).Min, ForageModule.__f_m_amountPerForage(source).Max + 1);
                using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> produced)) {
                    IProduce.SpawnProduce(ForageModule.__f_m_forageProduce(source), a_owner.Owner, a_owner.Agent, a_owner.Agent, amount, ref produced,
                        IProduce.EProduceFlux.ItemLaunch, false);
                    ForageModule.Component.OnForage(-1, a_owner.Owner);
                    foreach (IProduce produce in produced) {
                        if (produce is ActorType actorType && GlobalEvents.OnForageComplete != null) {
                            GlobalEvents.OnForageComplete.Invoke(a_owner.Owner, actorType);
                        }
                    }
                    ForageModule.Component.Components.TryGet(from, out forageC);
                    if (forageC.Count >= forageC.Total && forageC.Total != 0) {
                        Tag consumed = LogicElement_MineResources.__f_m_AudioEventOnConsumed(self);
                        if (consumed && AudioEventModule.Component.Components.TryGet(from, out AudioEventModule.Component audioC)) {
                            audioC.TriggerEvent(LogicElement_MineResources.__f_m_AudioEventOnConsumed(self));
                        }
                    } else {
                        Tag gather = LogicElement_MineResources.__f_m_AudioEventOnGather(self);
                        if (gather && AudioEventModule.Component.Components.TryGet(from, out AudioEventModule.Component audioC)) {
                            audioC.TriggerEvent(LogicElement_MineResources.__f_m_AudioEventOnGather(self));
                        }
                    }
                    collected = true;
                    self.ResetTimer(ref data);
                }
            } else {
                data.TimeUntilNextResourceCollection -= Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
            }
            if (collected) {
                LogicElement_MineResources.__f_OnCompletionStatApply(self).Apply(from);
                if (to <= 4) {
                    GlobalVars_Achievements achievements = GlobalVariableManager.Get<GlobalVars_Achievements>();
                    Singleton<AchievementStats>.Instance.AddValue(to, achievements.MineResources, from, 1);
                    TreasureSpawnSourceModule.TrySpawn(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), from, to);
                }
            }
            a_success = true;
            return collected;
        }

        // ---------------------------------------------------------------- MineStateData

        [Restores(MRSD, "Serialize")]
        public static void State_Serialize(ref LogicElement_MineResources.MineStateData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(MRSD, "SerializeChild")]
        public static void State_SerializeChild(ref LogicElement_MineResources.MineStateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddFloat(14, ref self.TimeUntilNextResourceCollection, 0f);
        }

        [Restores(MRSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref LogicElement_MineResources.MineStateData self) { }
    }
}
