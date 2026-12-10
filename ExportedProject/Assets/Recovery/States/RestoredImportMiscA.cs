using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common.Data;
using Core.Data;
using Core.GameData;
using Core.GameEvents.Collections;
using Core.ImportExport;
using Core.Managers;
using Core.Serialization;
using Core.Spawning;
using Core.Utils;
using UnityEngine;
using IntRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<int>.Data>.Ref;
using MiniExportC = Core.ImportExport.MiniExportModule.Component;

namespace GGT.Recovery.States {
    // NPC join requests (NPCJoinRequest, NPCJoinRequestManager, NPCJoinRequestSO) and the mini exporter / disposal bin
    // (MiniExportModule + Component). Translated from Ghidra pseudocode + ISIL of GameAssembly.dll.
    public static class RestoredImportMiscA {
        const string JR = "Core.Spawning.NPCJoinRequest";
        const string JRR = "Core.Spawning.NPCJoinRequest/Request";
        const string JRM = "Core.Spawning.NPCJoinRequestManager";
        const string ME = "Core.ImportExport.MiniExportModule";
        const string MEC = "Core.ImportExport.MiniExportModule/Component";

        // ================================================================ NPCJoinRequest

        [Restores(JR, ".ctor")]
        public static void JoinRequest_Ctor(NPCJoinRequest self) {
        }

        [Restores(JR, "TryComplete")]
        public static void TryComplete(NPCJoinRequest self, int a_player, int a_owner, CalendarTime a_time) {
            if (!self.CanComplete(a_player, a_owner, a_time)) return;
            NPCJoinRequestManager mgr = SingletonManager<NPCJoinRequestManager>.Instance;
            self.OnComplete(a_player, a_owner, a_time);
            mgr.m_activeRequests.Remove(a_owner);
            mgr.OnRequestComplete?.Invoke(a_owner);
        }

        [Restores(JR, "OnComplete")]
        public static void OnComplete(NPCJoinRequest self, int a_playerId, int a_ownerId, CalendarTime a_time) {
            NPCJoinRequest.Request worldOverride =
                GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_overrideJoinRequest;
            if (worldOverride != null) {
                GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_overrideJoinRequest
                    .OnCompleteRequest(a_playerId, a_ownerId);
                return;
            }
            if (self.Requests == null) return;
            foreach (NPCJoinRequest.Request request in self.Requests) {
                request.OnCompleteRequest(a_playerId, a_ownerId);
            }
        }

        // ---------------------------------------------------------------- NPCJoinRequest.Request (base virtuals)

        [Restores(JRR, ".ctor")]
        public static void Request_Ctor(NPCJoinRequest.Request self) {
        }

        [Restores(JRR, "get_IsHidden")]
        public static bool Request_get_IsHidden(NPCJoinRequest.Request self) => false;

        [Restores(JRR, "OnStartRequest")]
        public static void Request_OnStartRequest(NPCJoinRequest.Request self) {
        }

        [Restores(JRR, "OnCompleteRequest")]
        public static void Request_OnCompleteRequest(NPCJoinRequest.Request self, int a_playerId, int a_ownerId) {
        }

        // ================================================================ NPCJoinRequestManager

        [Restores(JRM, ".ctor")]
        public static void JoinRequestManager_Ctor(NPCJoinRequestManager self) {
            self.m_activeRequests = new List<int>();
            self.OnRequestComplete = new Callback<int>();
        }

        [Restores(JRM, "OnGameExitInternal")]
        public static void JoinRequestManager_OnGameExitInternal(NPCJoinRequestManager self) {
            self.m_activeRequests.Clear();
        }

        [Restores(JRM, "TryBegin")]
        public static bool TryBegin(NPCJoinRequestManager self, int a_targetActor) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_targetActor, out NPCDefinitionModule.Component npcDefC))
                return false;
            if (npcDefC.m_npcDef == null) return false;
            if (npcDefC.m_npcDef.m_joinRequest == null) return false;
            if (!self.m_activeRequests.Contains(a_targetActor)) self.m_activeRequests.Add(a_targetActor);
            return true;
        }

        [Restores(JRM, "CompleteRequest")]
        public static void CompleteRequest(NPCJoinRequestManager self, NPCJoinRequest a_request, int a_agentId,
            int a_ownerId, CalendarTime a_time) {
            if (a_request == null) return;
            a_request.OnComplete(a_agentId, a_ownerId, a_time);
            self.m_activeRequests.Remove(a_ownerId);
            self.OnRequestComplete?.Invoke(a_ownerId);
        }

        [Restores(JRM, "Serialize")]
        public static void JoinRequestManager_Serialize(NPCJoinRequestManager self, Serializer a_serializer) {
            a_serializer.AddListInt(14, ref self.m_activeRequests, new List<int>());
        }

        // ================================================================ NPCJoinRequestSO

        [Restores("Core.Spawning.NPCJoinRequestSO", ".ctor")]
        public static void JoinRequestSO_Ctor(NPCJoinRequestSO self) {
        }

        // ================================================================ MiniExportModule

        [Restores(ME, ".ctor")]
        public static void MiniExport_Ctor(MiniExportModule self) {
        }

        [Restores(ME, "GetOrElse")]
        public static int GetOrElse(MiniExportModule self, IntRef a_ref, int a_default) {
            if (!a_ref.TryResolve(out DataSourceValue<int>.Data data, true)) return a_default;
            return data.Value;
        }

        [Restores(ME, "GetRewardForItem")]
        public static int GetRewardForItem(MiniExportModule self, ActorType a_item) {
            if (!(a_item is ItemActorType)) return 0;
            // inlined GetOrElse(DefaultItemReward, 1)
            int defaultReward = self.DefaultItemReward.TryResolve(out DataSourceValue<int>.Data data, true) ? data.Value : 1;
            if (!a_item.HasModule(out ItemSizeModule sizeModule)) return defaultReward;
            MiniExportModule.ItemSizeReward[] rewards = MiniExportModule.__f_m_rewards(self);
            for (int i = 0; i < rewards.Length; i++) {
                MiniExportModule.ItemSizeReward reward = rewards[i];
                if (reward.Size == ItemSizeModule.__f_m_itemSize(sizeModule)) return self.GetOrElse(reward.Reward, defaultReward);
            }
            return defaultReward;
        }

        // ================================================================ MiniExportModule.Component

        [Restores(MEC, "SerializeChild")]
        public static void MiniExportC_SerializeChild(ref MiniExportC self, Serializer a_serializer) {
            a_serializer.RemoveInt(22, 90);
            a_serializer.AddInt(22, ref self.ExcessRewardCount, 0);
            a_serializer.AddBool(22, ref self.IsAutoMode, false);
        }

        [Restores(MEC, "CanConsume")]
        public static bool CanConsume(ref MiniExportC self) {
            Actor storageActor = self.Source.MiniExportStorage.GetActor(self.ActorId);
            if (storageActor == null ||
                !StorageModule.Component.Components.TryGet(Actor.__f_m_id(storageActor), out StorageModule.Component storageC)) {
                throw new Exception(string.Format(
                    "{0} is set up as a ImportExport.MiniExporter, but is missing a storage module on {1}",
                    self.ActorId, storageActor));
            }
            int rewards = MiniExportC.CalculateRewards(self.Source, ref storageC, out int _);
            int excess = self.ExcessRewardCount;
            // inlined Source.GetOrElse(RewardToTickets, 1)
            int rewardToTickets = self.Source.RewardToTickets.TryResolve(out DataSourceValue<int>.Data data, true) ? data.Value : 1;
            return rewardToTickets <= excess + rewards;
        }

        [Restores(MEC, "ConsumeAndReward")]
        public static void ConsumeAndReward(int a_playerId, int a_actor) {
            if (!MiniExportC.Components.TryGet(a_actor, out MiniExportC exportC)) return;
            Actor storageActor = exportC.Source.MiniExportStorage.GetActor(a_actor);
            if (storageActor == null ||
                !StorageModule.Component.Components.TryGet(Actor.__f_m_id(storageActor), out StorageModule.Component storageC)) {
                throw new Exception(string.Format(
                    "{0} is set up as a ImportExport.MiniExporter, but is missing a storage module on {1}",
                    a_actor, storageActor));
            }
            int rewards = MiniExportC.CalculateRewards(exportC.Source, ref storageC, out int numConsumed);
            int excess = exportC.ExcessRewardCount;
            StorageModule.Component.ConsumeAll(storageC.ActorId);
            if (a_playerId >= 1 && a_playerId <= 4) {
                Singleton<AchievementStats>.Instance.AddValue(a_playerId, AchievementStatUnlock.ECode.DEPOSIT_COINOMATIC,
                    a_actor, numConsumed);
            }
            // inlined Source.GetOrElse(RewardToTickets, 1)
            int rewardToTickets = exportC.Source.RewardToTickets.TryResolve(out DataSourceValue<int>.Data data, true) ? data.Value : 1;
            int tickets = Mathf.FloorToInt((float)(rewards + excess) / (float)rewardToTickets);
            exportC.ExcessRewardCount = rewards + excess - rewardToTickets * tickets;
            exportC.Commit(true);
            MiniExportC.TriggerCoins(tickets, exportC.ActorId);
            GameEvent_Actor.Trigger("MINI_EXPORT", a_actor);
        }

        [Restores(MEC, "CalculateRewards")]
        public static int CalculateRewards(MiniExportModule a_exportModuleSource, ref StorageModule.Component a_storageModule,
            out int a_numConsumed) {
            int total = 0;
            a_numConsumed = 0;
            foreach (int itemId in a_storageModule.StoredItems.Values) {
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(itemId, out Actor item)) {
                    total += a_exportModuleSource.GetRewardForItem(Actor.__f_m_actorType(item));
                    a_numConsumed++;
                }
            }
            return total;
        }

        [Restores(MEC, "TriggerCoins")]
        public static void TriggerCoins(int a_ticketAmount, int a_sourceActor) {
            if (!GlobalVariableManager.TryGet(out GlobalVars_Actors actorVars)) return;
            if (!PositionModule.Component.Components.TryGet(a_sourceActor, out PositionModule.Component posC)) return;
            int largeCoins = 0;
            if (a_ticketAmount >= 10) {
                largeCoins = Mathf.FloorToInt((float)a_ticketAmount / 10f);
                a_ticketAmount -= largeCoins * 10;
            }
            SingletonManager<ActorManager>.Instance.CreateAndLaunchActors(a_sourceActor, actorVars.LargeCoin,
                PositionModule.Component.__f_m_levelPosition(ref posC), largeCoins, 0.75f, 1.5f, true, 0f);
            SingletonManager<ActorManager>.Instance.CreateAndLaunchActors(a_sourceActor, actorVars.SmallCoin,
                PositionModule.Component.__f_m_levelPosition(ref posC), a_ticketAmount, 0.75f, 1.5f, true, 0f);
        }
    }
}
