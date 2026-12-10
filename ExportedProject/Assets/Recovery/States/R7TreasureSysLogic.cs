using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Actors.Treasure;
using Core.Calendar;
using Core.Common;
using Core.Conditions;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Types;
using Core.UI.Visuals.Notifications;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;
using ProxyC = Core.Actors.Treasure.TreasureProxyActorType.Component;
using TreasureCategoryRef = Core.Common.UIDCollectionBase<Core.Actors.Treasure.ActorCategoryCollection_Treasure.Data>.Ref;

namespace GGT.Recovery.States {
    // Treasure logic elements (LogicElement_PresentTreasure, LogicElement_SpawnTreasureFromSource), Condition_HasDisplayedTreasure,
    // TreasureActorType getters, category collections, TreasureProxyData, TreasureVariableRangeModule.Component, TreasureNotification
    // and UIV_TreasureNotificationItem. Translated from their isil-annotated dumps (objdis for PresentTreasure.Execute floats).
    // LogicComponent owner layout: Owner +44, Agent +48 (ILogicOwner.Owner / Agent).
    public static class R7TreasureSysLogic {
        const string PT = "Core.Actors.Treasure.LogicElement_PresentTreasure";
        const string SF = "Core.Actors.Treasure.LogicElement_SpawnTreasureFromSource";
        const string CD = "Core.Actors.Treasure.Condition_HasDisplayedTreasure";
        const string TA = "Core.Actors.Treasure.TreasureActorType";
        const string CT = "Core.Actors.Treasure.ActorCategoryCollection_Treasure";
        const string CTD = "Core.Actors.Treasure.ActorCategoryCollection_Treasure/Data";
        const string CG = "Core.Actors.Treasure.ActorCategoryCollection_TreasureGroup";
        const string CGD = "Core.Actors.Treasure.ActorCategoryCollection_TreasureGroup/Data";
        const string VS = "Core.Actors.Treasure.TreasureVariableSO";
        const string PD = "Core.Actors.Treasure.TreasureProxyData";
        const string PDC = "Core.Actors.Treasure.TreasureProxyData/Component";
        const string VRC = "Core.Actors.Treasure.TreasureVariableRangeModule/Component";
        const string TN = "Core.Actors.Treasure.TreasureNotification";
        const string NI = "Core.Actors.Treasure.UIV_TreasureNotificationItem";

        static ref LevelPosition LP(ref PosC a_posC) => ref PosC.__f_m_levelPosition(ref a_posC);

        // ======================= LogicElement_PresentTreasure =======================

        [Restores(PT, ".ctor")]
        public static void Present_Ctor(LogicElement_PresentTreasure self) =>
            LogicElement_PresentTreasure.__f_m_customTarget(self) = new VariableActor.Ref();

        [Restores(PT, "GetTargetId")]
        public static int Present_GetTargetId<T>(LogicElement_PresentTreasure self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_PresentTreasure.__f_m_customTarget(self).GetValue(a_owner);
            if (target > 0) return target;
            return a_owner.Owner;
        }

        // Not while the treasure is already being presented.
        [Restores(PT, "CanExecute")]
        public static bool Present_CanExecute<T>(LogicElement_PresentTreasure self, T a_owner) where T : ILogicOwner {
            int target = self.GetTargetId(a_owner);
            if (!ProxyC.Components.TryGet(target, out ProxyC proxyC)) return true;
            return !proxyC.IsPresenting;
        }

        [Restores(PT, "CanExecuteInternal")]
        public static bool Present_CanExecuteInternal<T>(LogicElement_PresentTreasure self, T a_owner) where T : ILogicOwner =>
            TreasureInventory.CanCollect(a_owner.Agent, self.GetTargetId(a_owner), out TreasureActorType _, out int _);

        // Native inlines ActorManager.TryGetActor.
        [Restores(PT, "ExecuteOnTerminate")]
        public static void Present_ExecuteOnTerminate<T>(LogicElement_PresentTreasure self, T a_owner, LogicElementBase.ExecutionState a_state) where T : ILogicOwner {
            if (a_state != LogicElementBase.ExecutionState.AlreadyExecuted) return;
            int target = self.GetTargetId(a_owner);
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(target, out Actor _))
                TreasureInventory.TryCollect(a_owner.Agent, target);
        }

        // Marks the proxy as presenting, optionally jumps the agent to the owner, and lifts the treasure above the agent's head.
        [Restores(PT, "Execute")]
        public static bool Present_Execute<T>(LogicElement_PresentTreasure self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            int target = self.GetTargetId(a_owner);
            bool canCollect = TreasureInventory.CanCollect(a_owner.Agent, target, out TreasureActorType _, out int _);
            a_success = false;
            if (!canCollect) return true;
            int proxyId = self.GetTargetId(a_owner);
            if (!ProxyC.Components.TryGet(proxyId, out ProxyC proxyC)) return true;
            proxyC.IsPresenting = true;
            proxyC.Commit(true);
            if (self.IsLargestAndRarest(proxyC.TreasureType, proxyC.Seed)
                && proxyC.TreasureType.TreasureCategory.TryResolve(out ActorCategoryCollection_Treasure.Data category)
                && category.Achievement != 0)
                Singleton<AchievementStats>.Instance.AddValue(a_owner.Agent, category.Achievement, 1, 1);
            MoveSystem.ClearPathingAndMovement(a_owner.Agent);
            if (LogicElement_PresentTreasure.__f_m_fluxToTarget(self)) {
                PosC ownerPos = PosC.Components.Get(a_owner.Owner);
                FluxOp_Jump.Create(a_owner.Agent);
                PosC.SetPosition(a_owner.Agent, LP(ref ownerPos), true, false, true);
            }
            PosC agentPos = PosC.Components.Get(a_owner.Agent);
            LevelPosition lifted = LP(ref agentPos);
            lifted.Set(LevelPosition.__f_m_position(ref lifted) + new Vector3(0f, 1.2f, 0f));
            PosC.SetPosition(proxyId, lifted, true, false, true);
            a_success = true;
            return true;
        }

        [Restores(PT, "IsLargestAndRarest")]
        public static bool Present_IsLargestAndRarest(LogicElement_PresentTreasure self, TreasureActorType a_treasure, int a_seed) {
            if (a_treasure.Rarity != (ETreasureRarity)4) return false;
            if (!a_treasure.HasModule<TreasureVariableRangeModule>(out TreasureVariableRangeModule module)) return false;
            return TreasureVariableRangeModule.GetSize(a_seed, module.Range, module.RarityCurve) >= module.CutoffForBestValue;
        }

        // ======================= LogicElement_SpawnTreasureFromSource =======================

        [Restores(SF, ".ctor")]
        public static void Spawn_Ctor(LogicElement_SpawnTreasureFromSource self) { }

        [Restores(SF, "CanExecute")]
        public static bool Spawn_CanExecute<T>(LogicElement_SpawnTreasureFromSource self, T a_owner) where T : ILogicOwner => true;

        [Restores(SF, "CanTerminateInternal")]
        public static bool Spawn_CanTerminateInternal<T>(LogicElement_SpawnTreasureFromSource self, T a_owner, LogicElementBase.ExecutionState a_state) where T : ILogicOwner => true;

        // Only a player agent shakes a treasure out of the owner (a foragable source).
        [Restores(SF, "Execute")]
        public static bool Spawn_Execute<T>(LogicElement_SpawnTreasureFromSource self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (agent >= 1 && agent <= 4)
                TreasureSpawnSourceModule.TrySpawn(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), a_owner.Owner, a_owner.Agent);
            a_success = true;
            return true;
        }

        // ======================= Condition_HasDisplayedTreasure =======================

        [Restores(CD, ".ctor")]
        public static void Cond_Ctor(Condition_HasDisplayedTreasure self) { }

        [Restores(CD, "EvaluateInternal")]
        public static bool Cond_EvaluateInternal(Condition_HasDisplayedTreasure self, int a_target, ConditionElement.StateData a_data) {
            if (!TreasureDisplayModule.Component.Components.TryGet(a_target, out TreasureDisplayModule.Component displayC)) return false;
            return displayC.HasTreasure;
        }

        // ======================= TreasureActorType =======================

        // Native inlines the ActorType field initialisers.
        [Restores(TA, ".ctor")]
        public static void Type_Ctor(TreasureActorType self) {
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = (ActorType.VisiblityPriority)1;
        }

        [Restores(TA, "get_BaseWeight")]
        public static int Type_BaseWeight(TreasureActorType self) => GlobalVars_Treasures.Instance.RarityWeights[(int)self.Rarity];

        [Restores(TA, "get_DefaultModules")]
        public static Type[] Type_DefaultModules(TreasureActorType self) => new Type[] {
            typeof(PositionModule), typeof(RotationModule), typeof(FootprintModule), typeof(VisualModule), typeof(IconModule)
        };

        [Restores(TA, "get_Pivot")]
        public static Vector2 Type_Pivot(TreasureActorType self) => Vector2.zero;

        [Restores(TA, "get_IconName")]
        public static string Type_IconName(TreasureActorType self) => "ObjIcon_" + self.m_threadSafeName;

        // ======================= category collections / SOs =======================

        [Restores(CT, "MatchesCategory")]
        public static bool Category_MatchesCategory(TreasureCategoryRef[] a_itemCategories, TreasureCategoryRef a_itemCategory) {
            foreach (TreasureCategoryRef category in a_itemCategories) {
                if (category.Equals(a_itemCategory)) return true;
            }
            return false;
        }

        [Restores(CT, ".ctor")]
        public static void Category_Ctor(ActorCategoryCollection_Treasure self) { }

        [Restores(CTD, ".ctor")]
        public static void CategoryData_Ctor(ActorCategoryCollection_Treasure.Data self) { }

        [Restores(CG, ".ctor")]
        public static void Group_Ctor(ActorCategoryCollection_TreasureGroup self) { }

        [Restores(CGD, ".ctor")]
        public static void GroupData_Ctor(ActorCategoryCollection_TreasureGroup.Data self) { }

        [Restores(VS, ".ctor")]
        public static void VariableSO_Ctor(TreasureVariableSO self) { }

        // ======================= TreasureProxyData (+Component) =======================

        [Restores(PD, ".ctor")]
        public static void ProxyData_Ctor(TreasureProxyData self) => self.Name = "Treasure Proxy Data";

        // Native does not call base.InitInternal.
        [Restores(PD, "InitInternal")]
        public static void ProxyData_InitInternal(TreasureProxyData self, Actor a_actor) =>
            TreasureProxyData.Component.Components.Add(a_actor.Id, new TreasureProxyData.Component { Source = self }, false, false);

        [Restores(PDC, "Serialize")]
        public static void ProxyDataC_Serialize(ref TreasureProxyData.Component self, Serializer a_serializer) { }

        [Restores(PDC, "SerializeChild")]
        public static void ProxyDataC_SerializeChild(ref TreasureProxyData.Component self, Serializer a_serializer) { }

        [Restores(PDC, "SetDefaultValues")]
        public static void ProxyDataC_SetDefaultValues(ref TreasureProxyData.Component self) { }

        [Restores(PDC, "GetValue")]
        public static TValue ProxyDataC_GetValue<TValue>(ref TreasureProxyData.Component self, string a_command, TValue a_default) => a_default;

        // ======================= TreasureVariableRangeModule.Component =======================

        [Restores(VRC, "SerializeChild")]
        public static void RangeC_SerializeChild(ref TreasureVariableRangeModule.Component self, Serializer a_serializer) =>
            a_serializer.AddInt(74, ref self.Size, 0);

        [Restores(VRC, "FromSeed")]
        public static void RangeC_FromSeed(ref TreasureVariableRangeModule.Component self, int a_seed) =>
            self.Size = TreasureVariableRangeModule.GetSize(a_seed, self.Source.Range, self.Source.RarityCurve);

        // Native inlines ToWorldSize(Size, Source.Range).
        [Restores(VRC, "ToWorldSize", IsStatic = false)]
        public static Vector3 RangeC_ToWorldSize(ref TreasureVariableRangeModule.Component self) =>
            TreasureVariableRangeModule.Component.ToWorldSize(self.Size, self.Source.Range);

        // 0.5 .. 1 times Vector3.one (the size is not offset by Range.Min natively).
        [Restores(VRC, "ToWorldSize", IsStatic = true)]
        public static Vector3 RangeC_ToWorldSize(int a_size, IntRange a_sizeRange) {
            float scale = (float)a_size / (float)(a_sizeRange.Max - a_sizeRange.Min) * 0.5f + 0.5f;
            return Vector3.one * scale;
        }

        // ======================= TreasureNotification / UIV_TreasureNotificationItem =======================

        [Restores(TN, ".ctor")]
        public static void Notification_Ctor(ref TreasureNotification self, NotificationStyleSO a_style, int a_playerId, int a_treasureId) {
            self.Style = a_style;
            self.PlayerId = a_playerId;
            self.TreasureId = a_treasureId;
            self.CustomDisplayTime = -1;
            self.OverrideSoundData = null;
            self.TriggerTime = SingletonManager<CalendarManager>.Instance.m_time.MinuteCount;
        }

        [Restores(NI, ".ctor")]
        public static void NotificationItem_Ctor(UIV_TreasureNotificationItem self) { }

        // "<PLAYER> found <ITEM>" (or the variable type's notification string with its VALUE), plus the treasure's icon.
        // Native inlines ActorManager.TryGetActor and LocalizedTextComponent.Set(text, -1).
        [Restores(NI, "SetInternal")]
        public static void NotificationItem_SetInternal(UIV_TreasureNotificationItem self) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Notification.TreasureId, out Actor actor)) return;
            if (!(Actor.__f_m_actorType(actor) is TreasureActorType treasureType)) return;
            LocalizedString text;
            if (!TreasureVariableRangeModule.Component.Components.TryGet(self.Notification.TreasureId, out TreasureVariableRangeModule.Component rangeC)) {
                text = new LocalizedString("UI/Notifications/Treasure");
            } else {
                text = rangeC.Source.GetVariableType().NotificationString;
                text.SetParameter("VALUE", rangeC.Size);
            }
            PlayerManager players = SingletonManager<PlayerManager>.Instance;
            LocalizedString playerName = players.GetPlayerName(self.Notification.PlayerId);
            text.SetParameter("PLAYER", playerName);
            text.SetParameter("ITEM", treasureType.m_displayName);
            self.m_text.Set(text);
            self.m_addressableImage.Load(IconModule.GetIcon(Actor.__f_m_actorType(actor)));
        }
    }
}
