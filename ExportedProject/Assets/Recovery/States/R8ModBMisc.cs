using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.Actors.Modules.PlayerModules;
using Core.Actors.Modules.Souvenirs;
using Core.Actors.Modules.Types;
using Core.Actors.Types;
using Core.Audio;
using Core.Events;
using Core.Feelings;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.NPC.Traits;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States
{
    // Native: the remaining Core.Actors.Modules.* (M-Z) types of round 8 area modB.
    public static class R8ModBMisc
    {
        const string M = "Core.Actors.Modules.";

        // ================================================================ empty natively (single ret)

        [Restores(M + "Types.ChildRef", ".ctor")]
        public static void ChildRef_Ctor(ChildRef self) { }

        [Restores(M + "ProducerModule", ".ctor")]
        public static void ProducerModule_Ctor(ProducerModule self) { }

        [Restores(M + "ProducerOutputModule", ".ctor")]
        public static void ProducerOutputModule_Ctor(ProducerOutputModule self) { }

        [Restores(M + "RemoteLogicModule", ".ctor")]
        public static void RemoteLogicModule_Ctor(RemoteLogicModule self) { }

        // Only the LevelInitData base constructor runs natively.
        [Restores(M + "RemoteLogicModule/InitData", ".ctor")]
        public static void RemoteLogicInitData_Ctor(RemoteLogicModule.InitData self) { }

        [Restores(M + "Souvenirs.SouvenirModule", ".ctor")]
        public static void SouvenirModule_Ctor(SouvenirModule self) { }

        [Restores(M + "SpawnZoneModule", ".ctor")]
        public static void SpawnZoneModule_Ctor(SpawnZoneModule self) { }

        // Only the LogicElementBase base constructor runs natively.
        [Restores(M + "Souvenirs.LogicElement_GetSouvenir", ".ctor")]
        public static void GetSouvenir_Ctor(LogicElement_GetSouvenir self) { }

        [Restores(M + "VisualModule/VisualMode", ".ctor")]
        public static void VisualMode_Ctor(VisualModule.VisualMode self) { }

        [Restores(M + "VisualModule/VisualModeNone", ".ctor")]
        public static void VisualModeNone_Ctor(VisualModule.VisualModeNone self) { }

        [Restores(M + "VisualModule/VisualModeRandom", ".ctor")]
        public static void VisualModeRandom_Ctor(VisualModule.VisualModeRandom self) { }

        [Restores(M + "VisualModule/VisualModeRandomWeighted", ".ctor")]
        public static void VisualModeRandomWeighted_Ctor(VisualModule.VisualModeRandomWeighted self) { }

        [Restores(M + "VisualModule/VisualModeSelectable", ".ctor")]
        public static void VisualModeSelectable_Ctor(VisualModule.VisualModeSelectable self) { }

        [Restores(M + "VisualModule/VisualModeSelectable/Data", ".ctor")]
        public static void VisualModeSelectableData_Ctor(VisualModule.VisualModeSelectable.Data self) { }

        [Restores(M + "VisualModule/VisualModeSingle", ".ctor")]
        public static void VisualModeSingle_Ctor(VisualModule.VisualModeSingle self) { }

        [Restores(M + "MaintenanceModule/Component", "SetDefaultValues")]
        public static void Maintenance_SetDefaultValues(ref MaintenanceModule.Component self) { }

        [Restores(M + "MaintenanceRepairModule/Component", "SetDefaultValues")]
        public static void MaintenanceRepair_SetDefaultValues(ref MaintenanceRepairModule.Component self) { }

        [Restores(M + "PlayerModules.MapFilterDataModule/Component", "SetDefaultValues")]
        public static void MapFilter_SetDefaultValues(ref MapFilterDataModule.Component self) { }

        [Restores(M + "MoveableModule/Component", "SetDefaultValues")]
        public static void Moveable_SetDefaultValues(ref MoveableModule.Component self) { }

        [Restores(M + "MoveableModule/Component/SpeedMultiplierInfo", "SetDefaultValues")]
        public static void SpeedMultiplierInfo_SetDefaultValues(ref MoveableModule.Component.SpeedMultiplierInfo self) { }

        [Restores(M + "ObstacleModule/Component", "Serialize")]
        public static void Obstacle_Serialize(ref ObstacleModule.Component self, Serializer a_serializer) { }

        [Restores(M + "ObstacleModule/Component", "SerializeChild")]
        public static void Obstacle_SerializeChild(ref ObstacleModule.Component self, Serializer a_serializer) { }

        [Restores(M + "ObstacleModule/Component", "SetDefaultValues")]
        public static void Obstacle_SetDefaultValues(ref ObstacleModule.Component self) { }

        [Restores(M + "OpenDoorModule/Component", "SerializeChild")]
        public static void OpenDoor_SerializeChild(ref OpenDoorModule.Component self, Serializer a_serializer) { }

        [Restores(M + "OpenDoorModule/Component", "SetDefaultValues")]
        public static void OpenDoor_SetDefaultValues(ref OpenDoorModule.Component self) { }

        [Restores(M + "PathCollisionModule/Component", "Serialize")]
        public static void PathCollision_Serialize(ref PathCollisionModule.Component self, Serializer a_serializer) { }

        [Restores(M + "PathCollisionModule/Component", "SerializeChild")]
        public static void PathCollision_SerializeChild(ref PathCollisionModule.Component self, Serializer a_serializer) { }

        [Restores(M + "PathCollisionModule/Component", "SetDefaultValues")]
        public static void PathCollision_SetDefaultValues(ref PathCollisionModule.Component self) { }

        [Restores(M + "PlayerLocationHistoryModule/Component", "SetDefaultValues")]
        public static void LocationHistory_SetDefaultValues(ref PlayerLocationHistoryModule.Component self) { }

        [Restores(M + "ProgressModule/Component", "SetDefaultValues")]
        public static void Progress_SetDefaultValues(ref ProgressModule.Component self) { }

        [Restores(M + "RemoteLogicModule/Component", "SetDefaultValues")]
        public static void RemoteLogic_SetDefaultValues(ref RemoteLogicModule.Component self) { }

        [Restores(M + "ScareWildlifeModule/Component", "Serialize")]
        public static void ScareWildlife_Serialize(ref ScareWildlifeModule.Component self, Serializer a_serializer) { }

        [Restores(M + "ScareWildlifeModule/Component", "SerializeChild")]
        public static void ScareWildlife_SerializeChild(ref ScareWildlifeModule.Component self, Serializer a_serializer) { }

        [Restores(M + "ScareWildlifeModule/Component", "SetDefaultValues")]
        public static void ScareWildlife_SetDefaultValues(ref ScareWildlifeModule.Component self) { }

        [Restores(M + "ScheduleModule/Component", "SetDefaultValues")]
        public static void Schedule_SetDefaultValues(ref ScheduleModule.Component self) { }

        [Restores(M + "ScheduleModule/Component/HistoryInfo", "SetDefaultValues")]
        public static void HistoryInfo_SetDefaultValues(ref ScheduleModule.Component.HistoryInfo self) { }

        [Restores(M + "PlayerModules.SeenDataModule/Component", "SetDefaultValues")]
        public static void SeenData_SetDefaultValues(ref SeenDataModule.Component self) { }

        [Restores(M + "SpeedBoostModule/Component", "Serialize")]
        public static void SpeedBoost_Serialize(ref SpeedBoostModule.Component self, Serializer a_serializer) { }

        [Restores(M + "SpeedBoostModule/Component", "SerializeChild")]
        public static void SpeedBoost_SerializeChild(ref SpeedBoostModule.Component self, Serializer a_serializer) { }

        [Restores(M + "SpeedBoostModule/Component", "SetDefaultValues")]
        public static void SpeedBoost_SetDefaultValues(ref SpeedBoostModule.Component self) { }

        [Restores(M + "SprinklerModule/Component", "SerializeChild")]
        public static void Sprinkler_SerializeChild(ref SprinklerModule.Component self, Serializer a_serializer) { }

        [Restores(M + "StinkProviderModule/Component", "Serialize")]
        public static void StinkProvider_Serialize(ref StinkProviderModule.Component self, Serializer a_serializer) { }

        [Restores(M + "StinkProviderModule/Component", "SerializeChild")]
        public static void StinkProvider_SerializeChild(ref StinkProviderModule.Component self, Serializer a_serializer) { }

        [Restores(M + "StinkProviderModule/Component", "SetDefaultValues")]
        public static void StinkProvider_SetDefaultValues(ref StinkProviderModule.Component self) { }

        [Restores(M + "TutorialStateModule/Component", "SerializeChild")]
        public static void TutorialState_SerializeChild(ref TutorialStateModule.Component self, Serializer a_serializer) { }

        [Restores(M + "TutorialStateModule/Component", "SetDefaultValues")]
        public static void TutorialState_SetDefaultValues(ref TutorialStateModule.Component self) { }

        [Restores(M + "VisBlockerModule/Component", "SerializeChild")]
        public static void VisBlocker_SerializeChild(ref VisBlockerModule.Component self, Serializer a_serializer) { }

        [Restores(M + "VisBlockerModule/Component", "SetDefaultValues")]
        public static void VisBlocker_SetDefaultValues(ref VisBlockerModule.Component self) { }

        [Restores(M + "WalletModule/Component", "SetDefaultValues")]
        public static void Wallet_SetDefaultValues(ref WalletModule.Component self) { }

        [Restores(M + "WetModule/Component", "SetDefaultValues")]
        public static void Wet_SetDefaultValues(ref WetModule.Component self) { }

        [Restores(M + "PlayerModules.WidgetDataModule/Component", "SetDefaultValues")]
        public static void WidgetData_SetDefaultValues(ref WidgetDataModule.Component self) { }

        [Restores(M + "ZoneAnchorModule/Component", "SetDefaultValues")]
        public static void ZoneAnchor_SetDefaultValues(ref ZoneAnchorModule.Component self) { }

        [Restores(M + "ZoneModule/Component", "Serialize")]
        public static void Zone_Serialize(ref ZoneModule.Component self, Serializer a_serializer) { }

        [Restores(M + "ZoneModule/Component", "SerializeChild")]
        public static void Zone_SerializeChild(ref ZoneModule.Component self, Serializer a_serializer) { }

        [Restores(M + "ZoneModule/Component", "SetDefaultValues")]
        public static void Zone_SetDefaultValues(ref ZoneModule.Component self) { }

        // ================================================================ GetValue<T> (shared generic body: returns a_default)

        [Restores(M + "PlayerModules.MapFilterDataModule/Component", "GetValue")]
        public static T MapFilter_GetValue<T>(ref MapFilterDataModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "RPSStageModule/Component", "GetValue")]
        public static T RPS_GetValue<T>(ref RPSStageModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "ScareWildlifeModule/Component", "GetValue")]
        public static T ScareWildlife_GetValue<T>(ref ScareWildlifeModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "PlayerModules.SeenDataModule/Component", "GetValue")]
        public static T SeenData_GetValue<T>(ref SeenDataModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "SprinklerModule/Component", "GetValue")]
        public static T Sprinkler_GetValue<T>(ref SprinklerModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "VisBlockerModule/Component", "GetValue")]
        public static T VisBlocker_GetValue<T>(ref VisBlockerModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "PlayerModules.WidgetDataModule/Component", "GetValue")]
        public static T WidgetData_GetValue<T>(ref WidgetDataModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "ZoneAnchorModule/Component", "GetValue")]
        public static T ZoneAnchor_GetValue<T>(ref ZoneAnchorModule.Component self, string a_command, T a_default) => a_default;

        [Restores(M + "ZoneModule/Component", "GetValue")]
        public static T Zone_GetValue<T>(ref ZoneModule.Component self, string a_command, T a_default) => a_default;

        // ================================================================ small members

        // PropertyAttribute's constructor (applyToCollection = false) is inlined natively.
        [Restores(M + "Types.ChildRefAttribute", ".ctor")]
        public static void ChildRefAttribute_Ctor(ChildRefAttribute self, Type a_type) => self.Type = a_type;

        [Restores(M + "ObstacleModule/Component", "CanCollideWith")]
        public static bool Obstacle_CanCollideWith(ref ObstacleModule.Component self, ObstacleModule.CollisionType collisionType) =>
            (ObstacleModule.__f_m_collidesWith(self.Source) & collisionType) != 0;

        [Restores(M + "PlanterModule/Component", "IsSlotLocked")]
        public static bool Planter_IsSlotLocked(ref PlanterModule.Component self, int a_index) => false;

        [Restores(M + "OwnerModule", "<ValidateModule>b__14_0")]
        public static int Owner_ValidateGetGuid(OwnerModule self, int a_index) => self.AssignableSlots[a_index].GUID;

        [Restores(M + "OwnerModule", "<ValidateModule>b__14_1")]
        public static void Owner_ValidateSetGuid(OwnerModule self, int a_index, int a_guid) => self.AssignableSlots[a_index].GUID = a_guid;

        [Restores(M + "MaintenanceModule/Component", "OnInteract")]
        public static void Maintenance_OnInteract(ref MaintenanceModule.Component self)
        {
            if (!self.Source.DamageActorOnInteract) return;
            if (MaintenanceSystem.Instance == null) return;
            if (MaintenanceSystem.Instance.ApplyActorDamage(self.ActorId, self.MaintenanceInfo)) self.Commit(true);
        }

        // ================================================================ OwnerScheduleModule

        [Restores(M + "OwnerScheduleModule", ".ctor")]
        public static void OwnerSchedule_Ctor(OwnerScheduleModule self) => self.Name = "Owner Schedule";

        [Restores(M + "OwnerScheduleModule", "OnCreatedInternal")]
        public static void OwnerSchedule_OnCreatedInternal(OwnerScheduleModule self, Actor a_actor) =>
            self.Process(true, Actor.GetRootActor(Actor.__f_m_id(a_actor)));

        [Restores(M + "OwnerScheduleModule", "OnDestroyedInternal")]
        public static void OwnerSchedule_OnDestroyedInternal(OwnerScheduleModule self, Actor a_actor) =>
            self.Process(false, Actor.GetRootActor(Actor.__f_m_id(a_actor)));

        // ================================================================ PlayerLocationHistoryModule

        [Restores(M + "PlayerLocationHistoryModule/Component", "SerializeChild")]
        public static void LocationHistory_SerializeChild(ref PlayerLocationHistoryModule.Component self, Serializer a_serializer) =>
            a_serializer.AddHashSet(14, ref PlayerLocationHistoryModule.Component.__f_m_levelHistory(ref self),
                Serializer.__f_m_isReading(a_serializer) ? new HashSet<int>() : null);

        // First visit of a level counts towards its achievement stat.
        [Restores(M + "PlayerLocationHistoryModule/Component", "OnEnterLevel")]
        public static void LocationHistory_OnEnterLevel(int a_actorId, LevelData.Level a_level, AchievementStatUnlock.ECode a_levelCode)
        {
            if (!PlayerLocationHistoryModule.Component.Components.TryGet(a_actorId, out PlayerLocationHistoryModule.Component component)) return;
            ref HashSet<int> history = ref PlayerLocationHistoryModule.Component.__f_m_levelHistory(ref component);
            if (history == null) history = new HashSet<int>();
            if (!history.Add(a_level.LevelIndex)) return;
            Singleton<AchievementStats>.Instance.AddValue(a_actorId, a_levelCode, -1, 1);
            component.Commit(true);
        }

        // ================================================================ ProgressModule

        [Restores(M + "ProgressModule/Component", "SerializeChild")]
        public static void Progress_SerializeChild(ref ProgressModule.Component self, Serializer a_serializer) =>
            a_serializer.AddInt(88, ref self.Value, 0);

        [Restores(M + "ProgressModule/Component", "get_Progress")]
        public static float Progress_get_Progress(ref ProgressModule.Component self) => (float)self.Value / (float)self.Source.Max;

        [Restores(M + "ProgressModule/Component", "get_IsComplete")]
        public static bool Progress_get_IsComplete(ref ProgressModule.Component self) => self.Value >= self.Source.Max;

        // ================================================================ RemoteLogicModule

        [Restores(M + "RemoteLogicModule/InitData", "Apply")]
        public static void RemoteLogicInitData_Apply(RemoteLogicModule.InitData self, int a_targetId)
        {
            int target = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(self.Target.StaticTarget);
            if (target <= -1) return;
            RemoteLogicModule.Component component = RemoteLogicModule.Component.Components.Get(a_targetId);
            component.Target = target;
            component.Commit(true);
        }

        // ================================================================ ScheduleModule.HistoryInfo

        [Restores(M + "ScheduleModule/Component/HistoryInfo", "SerializeChild")]
        public static void HistoryInfo_SerializeChild(ref ScheduleModule.Component.HistoryInfo self, Serializer a_serializer)
        {
            a_serializer.AddChildSerialize(14, ref self.Action);
            a_serializer.AddInt(14, ref self.CompletionTimeInMinutes, 0);
            a_serializer.AddEnum(14, ref self.State, default(LogicComponent.ECompleteState));
        }

        // ================================================================ TutorialStateModule

        [Restores(M + "TutorialStateModule", "SetState")]
        public static void TutorialState_SetState(int a_actorId, TutorialStateModule.EState a_state)
        {
            if (!TutorialStateModule.Component.Components.TryGet(a_actorId, out TutorialStateModule.Component component)) return;
            component.State = a_state;
            TutorialStateModule.Component.Components.Commit(component, true);
        }

        [Restores(M + "TutorialStateModule", "IsState")]
        public static bool TutorialState_IsState(int a_actorId, TutorialStateModule.EState a_state)
        {
            if (!TutorialStateModule.Component.Components.TryGet(a_actorId, out TutorialStateModule.Component component)) return false;
            return a_state == component.State;
        }

        // ================================================================ ZoneAnchor / VisBlocker / RPS serialisation

        [Restores(M + "ZoneAnchorModule/Component", "SerializeChild")]
        public static void ZoneAnchor_SerializeChild(ref ZoneAnchorModule.Component self, Serializer a_serializer) =>
            a_serializer.AddInt(32, ref self.AnchoredZone, -1);

        // Serializer.SerializeStruct inlined natively.
        [Restores(M + "VisBlockerModule/Component", "Serialize")]
        public static void VisBlocker_Serialize(ref VisBlockerModule.Component self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(M + "RPSStageModule/Component", "SerializeChild")]
        public static void RPS_SerializeChild(ref RPSStageModule.Component self, Serializer a_serializer) =>
            a_serializer.AddBool(14, ref self.m_beatLoopActive, false);

        // ================================================================ RPSStageModule (rock-paper-scissors stage)

        static Dictionary<int, AudioManager.AudioEvent_Positional> BeatLoops => RPSStageModule.__f_s_beatLoops();

        [Restores(M + "RPSStageModule", "OnPostLoadInternal")]
        public static void RPS_OnPostLoadInternal(RPSStageModule self, Actor a_actor)
        {
            if (!RPSStageModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out RPSStageModule.Component component)) return;
            if (component.m_beatLoopActive) self.EnableBeatLoop(Actor.__f_m_id(a_actor));
        }

        [Restores(M + "RPSStageModule", "IsBeatLoopEnabled")]
        public static bool RPS_IsBeatLoopEnabled(int a_actorId) => BeatLoops.ContainsKey(a_actorId);

        [Restores(M + "RPSStageModule", "EnableBeatLoop")]
        public static void RPS_EnableBeatLoop(RPSStageModule self, int a_actorId)
        {
            if (BeatLoops.ContainsKey(a_actorId)) return;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component position)) return;
            AudioManager.AudioEvent_Positional loop = SingletonManager<AudioManager>.Instance.PlaySoundPositional(position.UnityWorldPosition,
                RPSStageModule.__f_m_beatLoopAudio(self), false, true);
            if (loop == null) return;
            AudioManager.AudioEvent.__f_m_IsAutoDuckingMusic(loop) = true;
            BeatLoops.Add(a_actorId, loop);
        }

        // FadeDownAndRemove(0.5f) inlined natively.
        [Restores(M + "RPSStageModule", "DisableBeatLoop")]
        public static void RPS_DisableBeatLoop(RPSStageModule self, int a_actorId)
        {
            if (!BeatLoops.TryGetValue(a_actorId, out AudioManager.AudioEvent_Positional loop)) return;
            if (loop != null)
            {
                AudioManager.AudioEvent.__f_m_fadeSpeed(loop) = 2f;
                AudioManager.AudioEvent.__f_m_IsFadeDirUp(loop) = false;
            }
            BeatLoops.Remove(a_actorId);
        }

        [Restores(M + "RPSStageModule", "OnShoot")]
        public static void RPS_OnShoot(RPSStageModule self, int a_actorId)
        {
            if (PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component position))
            {
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(position.UnityWorldPosition, RPSStageModule.__f_m_shootAudio(self), true, false);
                return;
            }
            SingletonManager<AudioManager>.Instance.PlaySoundGlobal(RPSStageModule.__f_m_shootAudio(self), true, false);
        }

        // 0 rock, 1 paper, 2 scissors.
        [Restores(M + "RPSStageModule", "GetRevealEvents")]
        public static void RPS_GetRevealEvents(RPSStageModule self, int a_choice, out ActorEventProxy a_begin, out ActorEventProxy a_loop)
        {
            switch (a_choice)
            {
                case 0:
                    a_begin = RPSStageModule.__f_m_rockBegin(self);
                    a_loop = RPSStageModule.__f_m_rockLoop(self);
                    return;
                case 1:
                    a_begin = RPSStageModule.__f_m_paperBegin(self);
                    a_loop = RPSStageModule.__f_m_paperLoop(self);
                    return;
                case 2:
                    a_begin = RPSStageModule.__f_m_scissorBegin(self);
                    a_loop = RPSStageModule.__f_m_scissorLoop(self);
                    return;
                default:
                    a_begin = null;
                    a_loop = null;
                    return;
            }
        }

        [Restores(M + "RPSStageModule", "PlayRevealAnim")]
        public static bool RPS_PlayRevealAnim(RPSStageModule self, int a_performerId, int a_choice)
        {
            self.GetRevealEvents(a_choice, out ActorEventProxy begin, out ActorEventProxy loop);
            if (!begin && !loop) return false;
            if (!ActorEventModule.Component.Components.TryGet(a_performerId, out ActorEventModule.Component events)) return false;
            events.ClearAll(a_performerId, false, false);
            if (begin) events.EnqueueNewAction(a_performerId, begin);
            if (loop) events.EnqueueNewAction(a_performerId, loop);
            events.Commit(true);
            return true;
        }

        [Restores(M + "RPSStageModule", "SendRevealBeginToClients")]
        public static void RPS_SendRevealBeginToClients(RPSStageModule self, int a_performerId, int a_choice)
        {
            self.GetRevealEvents(a_choice, out ActorEventProxy begin, out ActorEventProxy _);
            if (begin) self.SendRevealProxyToClients(a_performerId, begin);
        }

        [Restores(M + "RPSStageModule", "SendRevealLoopToClients")]
        public static void RPS_SendRevealLoopToClients(RPSStageModule self, int a_performerId, int a_choice)
        {
            self.GetRevealEvents(a_choice, out ActorEventProxy _, out ActorEventProxy loop);
            if (loop) self.SendRevealProxyToClients(a_performerId, loop);
        }

        [Restores(M + "RPSStageModule", "SendRevealProxyToClients")]
        public static void RPS_SendRevealProxyToClients(RPSStageModule self, int a_performerId, ActorEventProxy a_proxy)
        {
            if (!NetworkState.IsOnlineCoopHost) return;
            if (!a_proxy) return;
            if (!ActorEventModule.Component.Components.TryGet(a_performerId, out ActorEventModule.Component events)) return;
            ActorEventSO action = events.GetAction(a_proxy);
            if (!action) return;
            SingletonManager<ServerManager>.Instance.SendAnimEventBind(a_performerId, action, action.DefaultFadeValue, false);
        }

        [Restores(M + "RPSStageModule/Component", "ComponentEnableBeatLoop")]
        public static void RPS_ComponentEnableBeatLoop(ref RPSStageModule.Component self)
        {
            self.m_beatLoopActive = true;
            self.Source.EnableBeatLoop(self.ActorId);
        }

        [Restores(M + "RPSStageModule/Component", "ComponentDisableBeatLoop")]
        public static void RPS_ComponentDisableBeatLoop(ref RPSStageModule.Component self)
        {
            self.m_beatLoopActive = false;
            self.Source.DisableBeatLoop(self.ActorId);
        }

        // OnShoot inlined natively.
        [Restores(M + "RPSStageModule/Component", "ComponentShoot")]
        public static void RPS_ComponentShoot(ref RPSStageModule.Component self) => self.Source.OnShoot(self.ActorId);

        // ================================================================ SprinklerModule

        [Restores(M + "SprinklerModule", "IsSprinklerWetCell")]
        public static bool Sprinkler_IsSprinklerWetCell(SprinklerModule self, ActorType a_source, Vector2Int a_offset, int a_rotation)
        {
            if ((Vector2)a_offset == Vector2.zero) return false;
            Vector2Int[] cells = self.Cells;
            for (int i = 0; i < cells.Length; i++)
            {
                if (FootprintModule.Component.RotateCoordAround(cells[i], a_rotation, Vector2Int.zero) == a_offset) return true;
            }
            return false;
        }

        [Restores(M + "SprinklerModule", "GetRuleCells")]
        public static void Sprinkler_GetRuleCells(SprinklerModule self, ref HashSet<Vector2Int> a_rootCoordinates,
            ref HashSet<Vector2Int> a_allCoordinates, int a_rotation)
        {
            Vector2Int[] cells = self.Cells;
            for (int i = 0; i < cells.Length; i++)
            {
                Vector2Int cell = FootprintModule.Component.RotateCoordAround(cells[i], a_rotation, Vector2Int.zero);
                a_rootCoordinates.Add(cell);
                a_allCoordinates.Add(cell);
            }
        }

        // ================================================================ Souvenirs

        // Quantity.Min souvenirs plus one per successful extra-item roll (the loop runs quantity - Min + 1 times natively).
        [Restores(M + "Souvenirs.SouvenirModule", "GetSouvenirs")]
        public static void Souvenir_GetSouvenirs(SouvenirModule self, int a_actor, ref List<ISouvenir> a_results)
        {
            int quantity = self.Quantity.Min;
            for (int i = self.Quantity.Max - self.Quantity.Min; i > 0; i--)
            {
                if (self.ChanceOfExtraItems.GetTransitoryChance()) quantity++;
            }
            for (int i = self.Quantity.Min; i <= quantity; i++) self.GetSouvenir(a_actor, ref a_results);
        }

        // Random start, first souvenir not yet picked that can be given.
        [Restores(M + "Souvenirs.SouvenirModule", "GetSouvenir")]
        public static bool Souvenir_GetSouvenir(SouvenirModule self, int a_actor, ref List<ISouvenir> a_results)
        {
            int start = Rando.transitory.Next(0, self.Souvenirs.Length);
            for (int i = 0; i < self.Souvenirs.Length; i++)
            {
                ISouvenir souvenir = self.Souvenirs[(i + start) % self.Souvenirs.Length] as ISouvenir;
                if (souvenir == null) continue;
                if (a_results.Contains(souvenir)) continue;
                if (!souvenir.CanGive(a_actor)) continue;
                a_results.Add(souvenir);
                return true;
            }
            return false;
        }

        [Restores(M + "Souvenirs.LogicElement_GetSouvenir", "CanExecute")]
        public static bool GetSouvenir_CanExecute<T>(LogicElement_GetSouvenir self, T a_owner) where T : ILogicOwner
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor actor)) return false;
            return Actor.__f_m_actorType(actor).HasModule(out SouvenirModule _);
        }

        // Gives every rolled souvenir the agent can receive.
        [Restores(M + "Souvenirs.LogicElement_GetSouvenir", "Execute")]
        public static bool GetSouvenir_Execute<T>(LogicElement_GetSouvenir self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor actor)
                || !Actor.__f_m_actorType(actor).HasModule(out SouvenirModule module))
            {
                a_success = false;
                return true;
            }
            using (ThreadSafeListPool<ISouvenir>.Get(out List<ISouvenir> souvenirs))
            {
                module.GetSouvenirs(a_owner.Agent, ref souvenirs);
                foreach (ISouvenir souvenir in souvenirs)
                {
                    if (souvenir.CanGive(a_owner.Agent)) souvenir.GiveSouvenir(a_owner.Agent);
                }
                a_success = true;
                return true;
            }
        }

        // ================================================================ WalletModule

        [Restores(M + "WalletModule/Component", "Purchase")]
        public static void Wallet_Purchase(int a_actorId, int a_day, ItemActorType a_target, int a_from)
        {
            int cost = a_target.PurchaseCost;
            if (Trait_PurchaseCostModifier.TryModify(a_actorId, a_target, out float modifier)) cost = Mathf.CeilToInt(cost * modifier);
            WalletModule.Component.Add(a_actorId, -cost);
            if (WalletModule.Component.Components.TryGet(a_actorId, out WalletModule.Component wallet))
            {
                if (wallet.PurchaseHistory == null) wallet.PurchaseHistory = new List<ItemActorType>();
                wallet.PurchaseHistory.Add(a_target);
                WalletModule.Component.__f_m_spent(ref wallet) += a_target.PurchaseCost;
                wallet.Commit(true);
            }
            GlobalEvents.OnItemPurchased?.Invoke(a_actorId, a_from, cost, a_target);
            Singleton<AchievementStats>.Instance.AddValue(-1, (AchievementStatUnlock.ECode)17, a_target, 1);
            GameEvent_SOAction.Trigger("PURCHASE", a_actorId, a_from, a_target);
            GameEvent_Tally.Trigger(((GameEventTypes.GGT_GameEvents_Tally)0).ToString(), 1, cost, a_target.GUID);
            DailyStats.GetOrCreateStats(a_day).MoneyTally += cost;
            GameData_Feelings.Data.OnDailyStatsChanged?.Invoke(a_day);
        }

        // ================================================================ VisualModule

        // Copies the selected visual variation between a construction actor and the built actor.
        [Restores(M + "VisualModule", "ConstructionVisualVariationCopy")]
        public static void ConstructionVisualVariationCopy(int a_from, int a_to, bool a_isConstructionFrom, ConstructionActorType a_conActor)
        {
            int constructionId = a_isConstructionFrom ? a_from : a_to;
            int visualId = a_isConstructionFrom ? a_to : a_from;
            if (!VisualModule.Component.Components.TryGet(constructionId, out VisualModule.Component _)) return;
            if (!VisualModule.Component.Components.TryGet(visualId, out VisualModule.Component visual)) return;
            if (!(visual.Source.VisualModeType is VisualModule.VisualModeSelectable)) return;
            ConstructionActorType.Component construction = ConstructionActorType.Component.Components.Get(constructionId);
            if (!a_isConstructionFrom)
            {
                construction.VisualSelectionOverrideRef = visual.Override;
                construction.Commit(true);
                return;
            }
            if (!(visual.Source.VisualModeType is VisualModule.VisualModeSelectable selectable)) return;
            AssetReference selection = construction.VisualSelectionOverrideRef;
            if (selection == null) return;
            if (!selection.RuntimeKeyIsValid()) return;
            VisualModule.VisualModeSelectable.Data[] visuals = selectable.Visuals;
            for (int i = 0; i < visuals.Length; i++)
            {
                if (visuals[i].Visual.AssetGUID != construction.VisualSelectionOverrideRef.AssetGUID) continue;
                visual.Override = construction.VisualSelectionOverrideRef;
                visual.Commit(true);
                return;
            }
        }
    }
}
