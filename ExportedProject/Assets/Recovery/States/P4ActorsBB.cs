using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.PlayerModules;
using Core.Actors.Types;
using Core.Assets;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Pooling;
using Core.Todo;
using Core.UI.Customisation;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PlayerC = Core.Actors.Types.PlayerActorType.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // par4 / actorsB: Core.Actors.Types.StoredPlayerActorType (the "bag" actor that keeps an offline player's
    // components and storage). Source: objdump of StoredPlayerActorType (0x180d66dc0 .. 0x180d6a0a0),
    // StoredPlayerActorType+<>c (0x180d6a1b0 ..) and the shared CloneComponent<ActorComponent> body (0x1813a29b0).
    public static class P4ActorsBB {
        const string SP = "Core.Actors.Types.StoredPlayerActorType";

        // Empties a stored-player bag into the world: storage is dropped, stored tool / vehicle are withdrawn.
        [Restores(SP, "DumpContents")]
        public static bool DumpContents(int a_targetId) {
            if (!SingletonManager<ActorManager>.Instance.TryGetActor(a_targetId, out Actor actor)) // approx: inlined TryGetActor (m_actors.TryGetValue)
                return false;
            if (!(actor.ActorType is StoredPlayerActorType)) return false;
            StorageModule.Component.DropAll(Actor.__f_m_id(actor), true);
            int id = Actor.__f_m_id(actor);
            if (PersonalItemModule.Component.Components.TryGet(id, out PersonalItemModule.Component personal)) {
                int vehicle = personal.StoredVehicleId;
                if (personal.StoredToolId > 0) PersonalItemModule.WithdrawItem(id, PersonalItemModule.EPersonalItemType.Tool, false);
                if (vehicle > 0) PersonalItemModule.WithdrawItem(id, PersonalItemModule.EPersonalItemType.Vehicle, false);
            }
            return true;
        }

        // The nine copy delegates native keeps in <>c (<TryLoadPlayer>b__1_N and <TryStorePlayer>b__2_N have identical bodies).
        static ActorComponent CopyActor(ActorComponent a_toCommit, ActorComponent a_toReplace) {
            a_toCommit.IsDestroyed = false;
            return a_toCommit;
        }

        static NPCDefinitionModule.Component CopyNpcDef(NPCDefinitionModule.Component a_toCommit, NPCDefinitionModule.Component a_toReplace) {
            a_toCommit.Source = a_toReplace.Source;
            return a_toCommit;
        }

        static PersonalItemModule.Component CopyPersonal(PersonalItemModule.Component a_toCommit, PersonalItemModule.Component a_toReplace) {
            a_toCommit.Source = a_toReplace.Source;
            return a_toCommit;
        }

        static WidgetDataModule.Component CopyWidget(WidgetDataModule.Component a_toCommit, WidgetDataModule.Component a_toReplace) {
            a_toCommit.Source = a_toReplace.Source;
            return a_toCommit;
        }

        static MapFilterDataModule.Component CopyMapFilter(MapFilterDataModule.Component a_toCommit, MapFilterDataModule.Component a_toReplace) {
            a_toCommit.Source = a_toReplace.Source;
            return a_toCommit;
        }

        static SeenDataModule.Component CopySeen(SeenDataModule.Component a_toCommit, SeenDataModule.Component a_toReplace) {
            a_toCommit.Source = a_toReplace.Source;
            return a_toCommit;
        }

        static TodoPinModule.Component CopyTodoPin(TodoPinModule.Component a_toCommit, TodoPinModule.Component a_toReplace) => a_toCommit;

        static AchievementModule.Component CopyAchievement(AchievementModule.Component a_toCommit, AchievementModule.Component a_toReplace) => a_toCommit;

        static PlayerLocationHistoryModule.Component CopyLocationHistory(PlayerLocationHistoryModule.Component a_toCommit,
            PlayerLocationHistoryModule.Component a_toReplace) => a_toCommit;

        static readonly Func<ActorComponent, ActorComponent, ActorComponent> s_copyActor = CopyActor;
        static readonly Func<NPCDefinitionModule.Component, NPCDefinitionModule.Component, NPCDefinitionModule.Component> s_copyNpcDef = CopyNpcDef;
        static readonly Func<PersonalItemModule.Component, PersonalItemModule.Component, PersonalItemModule.Component> s_copyPersonal = CopyPersonal;
        static readonly Func<WidgetDataModule.Component, WidgetDataModule.Component, WidgetDataModule.Component> s_copyWidget = CopyWidget;
        static readonly Func<MapFilterDataModule.Component, MapFilterDataModule.Component, MapFilterDataModule.Component> s_copyMapFilter = CopyMapFilter;
        static readonly Func<SeenDataModule.Component, SeenDataModule.Component, SeenDataModule.Component> s_copySeen = CopySeen;
        static readonly Func<TodoPinModule.Component, TodoPinModule.Component, TodoPinModule.Component> s_copyTodoPin = CopyTodoPin;
        static readonly Func<AchievementModule.Component, AchievementModule.Component, AchievementModule.Component> s_copyAchievement = CopyAchievement;
        static readonly Func<PlayerLocationHistoryModule.Component, PlayerLocationHistoryModule.Component, PlayerLocationHistoryModule.Component>
            s_copyLocationHistory = CopyLocationHistory;

        static void CloneAll(int a_from, int a_to) {
            StoredPlayerActorType.CloneComponent(a_from, a_to, ActorComponent.Components, s_copyActor);
            StoredPlayerActorType.CloneComponent(a_from, a_to, NPCDefinitionModule.Component.Components, s_copyNpcDef);
            StoredPlayerActorType.CloneComponent(a_from, a_to, PersonalItemModule.Component.Components, s_copyPersonal);
            StoredPlayerActorType.CloneComponent(a_from, a_to, WidgetDataModule.Component.Components, s_copyWidget);
            StoredPlayerActorType.CloneComponent(a_from, a_to, MapFilterDataModule.Component.Components, s_copyMapFilter);
            StoredPlayerActorType.CloneComponent(a_from, a_to, SeenDataModule.Component.Components, s_copySeen);
            StoredPlayerActorType.CloneComponent(a_from, a_to, TodoPinModule.Component.Components, s_copyTodoPin);
            StoredPlayerActorType.CloneComponent(a_from, a_to, AchievementModule.Component.Components, s_copyAchievement);
            StoredPlayerActorType.CloneComponent(a_from, a_to, PlayerLocationHistoryModule.Component.Components, s_copyLocationHistory);
        }

        // Bag -> player: copies the stored components onto the player actor, moves the storage, sends the bag to limbo.
        [Restores(SP, "TryLoadPlayer")]
        public static bool TryLoadPlayer(int a_bagActor, int a_playerId) {
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client) return false;

            CloneAll(a_bagActor, a_playerId);

            if (NetworkState.IsOnlineCoopHost) {
                SingletonManager<ServerManager>.Instance.ComponentCommit(a_playerId, SerializedComponentId.WidgetDataModule);
                SingletonManager<ServerManager>.Instance.ComponentCommit(a_playerId, SerializedComponentId.MapFilterDataModule);
                SingletonManager<ServerManager>.Instance.ComponentCommit(a_playerId, SerializedComponentId.SeenDataModule);
                SingletonManager<ServerManager>.Instance.ComponentCommit(a_playerId, SerializedComponentId.TodoPinModule);
                SingletonManager<ServerManager>.Instance.ComponentCommit(a_playerId, SerializedComponentId.AchievementModule);
            }

            StorageModule.Component.TransferAll(a_bagActor, a_playerId);

            NPCDefinitionModule.Component npcDef = NPCDefinitionModule.Component.Components.Get(a_playerId);
            npcDef.ForceRegeneration();
            npcDef.Commit(true);

            LimboComponent.SendToLimbo(a_bagActor, false);
            return true;
        }

        // Player -> bag: finds (or creates) the player's bag actor at the player's cell, copies the player's
        // components and storage into it and names it after the player.
        [Restores(SP, "TryStorePlayer")]
        public static bool TryStorePlayer(int a_playerId, out int a_bagActor, bool a_isLoad) {
            a_bagActor = -1;
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client) return false;
            if (!a_isLoad) {
                if (!SingletonManager<PlayerManager>.Instance.ActiveActorIds.Contains(a_playerId)) return false;
                if (!NetworkState.IsHostMachine) return false;
            }
            if (CustomisationSequenceHelper.IsOnCustomisationLevel(a_playerId)) return false;

            PosC playerPos = PosC.Components.Get(a_playerId);
            RotC playerRot = RotC.Components.Get(a_playerId);

            // Inlined LevelPosition.get_WorldPosition, then the (Vector3, Level) constructor on the floored cell.
            ref LevelPosition source = ref PosC.__f_m_levelPosition(ref playerPos);
            Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref source) == 0 ? source.RawWorldPosition : source.RotatedWorldPosition;
            float x = Mathf.FloorToInt(world.x);
            float z = Mathf.FloorToInt(world.z);
            LevelPosition position = new LevelPosition(new Vector3(x, 0f, z), LevelPosition.__f_m_level(ref source));

            if (!StoredPlayerActorType.TryGetStoredTarget(a_playerId, out a_bagActor)) {
                ActorType bagType = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActorType>("ActorType_StoredPlayer", false);
                if (bagType == null) return false;
                // approx: inlined CreateActorWithPosition (all optional arguments at their defaults)
                Actor bag = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(bagType, position);
                a_bagActor = Actor.__f_m_id(bag);
            } else {
                LimboComponent.ReturnFromLimbo(a_bagActor, position, false);
            }

            RotC.SetRotation(a_bagActor, playerRot.Rotation);

            PlayerC stored = PlayerC.Components.Get(a_playerId);
            stored.ActorId = a_bagActor;
            PlayerC.Components.Add(a_bagActor, stored, false, false);

            CloneAll(a_playerId, a_bagActor);

            StorageModule.Component.TransferAll(a_playerId, a_bagActor);
            PersonalItemModule.ClearAll(a_playerId); // approx: inlined ClearAll (TryGet, both stored ids = -1, Commit(true))

            ActorComponent bagActorC = ActorComponent.Components.Get(a_bagActor);
            LocalizedString displayName = new LocalizedString("Data/Actors/ActorType_StoredPlayer/DisplayName");
            string playerName = stored.DisplayedName;
            if (string.IsNullOrEmpty(playerName)) playerName = string.Format("P{0}", a_playerId);
            displayName.SetParameter("VALUE", playerName);
            bagActorC.CustomName = displayName;
            bagActorC.Commit(true);
            return true;
        }

        // The stored bag of a player: another PlayerActorType component (not one of the four live player ids)
        // with the same serialization file name.
        [Restores(SP, "TryGetStoredTarget")]
        public static bool TryGetStoredTarget(int a_playerId, out int a_storedId) {
            a_storedId = -1;
            if (!PlayerC.Components.TryGet(a_playerId, out PlayerC player)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                PlayerC.Components.GetActors(actors);
                foreach (int id in actors) {
                    if (id == a_playerId) continue;
                    if (!PlayerC.Components.TryGet(id, out PlayerC other)) continue;
                    if (id >= 1 && id <= 4) continue;
                    if (other.SerializationFilename == player.SerializationFilename) {
                        a_storedId = id;
                        return true;
                    }
                }
                a_storedId = -1;
                return false;
            }
        }

        // Same search for a wrapper that has no actor yet: the first non-player actor whose stored identity matches.
        [Restores(SP, "TryGetStoredTarget")]
        public static bool TryGetStoredTarget(PlayerWrapperBase a_wrapper, out int a_storedId) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                PlayerC.Components.GetActors(actors);
                foreach (int id in actors) {
                    if (!SingletonManager<ActorManager>.Instance.TryGetActor(id, out Actor actor)) continue; // approx: inlined TryGetActor
                    if (actor.ActorType is PlayerActorType) continue;
                    if (id == a_wrapper.ActorId) continue;
                    if (!PlayerC.Components.TryGet(id, out PlayerC component)) continue;
                    if (a_wrapper.m_identity.Matches(component)) {
                        a_storedId = id;
                        return true;
                    }
                }
                a_storedId = -1;
                return false;
            }
        }

        // toCommit = the source actor's component re-targeted at a_to; the delegate may keep data of the
        // component it replaces (argument order: toCommit, toReplace).
        [Restores(SP, "CloneComponent")]
        public static void CloneComponent<TComponent>(int a_from, int a_to, ComponentCollection<TComponent> a_collection,
            Func<TComponent, TComponent, TComponent> a_copyRelevantData) where TComponent : struct, IActorComponent {
            TComponent toReplace = a_collection.Get(a_to);
            TComponent toCommit = a_collection.Get(a_from);
            toCommit.ActorId = a_to;
            if (a_copyRelevantData != null) toCommit = a_copyRelevantData(toCommit, toReplace);
            toCommit.Commit(true);
        }
    }
}
