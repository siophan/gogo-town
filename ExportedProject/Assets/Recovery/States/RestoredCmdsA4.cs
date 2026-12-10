using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Treasure;
using Core.Commands;
using Core.Data;
using Core.GameData;
using Core.GFX;
using Core.ImportExport;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.States {
    // Commands A..L (part 4): CMD_DisposeActors (MsgType 134), the disposal bin that turns accepted items into coins.
    // Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredCmdsA4 {
        const string DISPOSE = "Core.Commands.CMD_DisposeActors";

        [Restores(DISPOSE, "Run")]
        public static void DisposeActors_Run(int a_playerId, int a_owner, HashSet<int> a_actors) {
            using (CommandPool<CMD_DisposeActors>.Get(a_playerId, out CMD_DisposeActors command)) {
                CMD_DisposeActors.__f_m_owner(command) = a_owner;
                CMD_DisposeActors.__f_m_actors(command).Clear();
                CMD_DisposeActors.__f_m_actors(command).AddAll(a_actors);
                command.Execute();
            }
        }

        [Restores(DISPOSE, "SerializeInternal")]
        public static void DisposeActors_SerializeInternal(CMD_DisposeActors self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(CMD_DisposeActors.__f_m_owner(self));
            a_writer.AddHashSet(0, ref CMD_DisposeActors.__f_m_actors(self), new HashSet<int>());
        }

        [Restores(DISPOSE, "DeserializeMessageInternal")]
        public static void DisposeActors_DeserializeMessageInternal(CMD_DisposeActors self, ref SerializerNetworkRead a_reader) {
            CMD_DisposeActors.__f_m_owner(self) = a_reader.BinaryReader.ReadInt32();
            a_reader.AddHashSet(0, ref CMD_DisposeActors.__f_m_actors(self), new HashSet<int>());
        }

        // Accepted actors: type listed in the owner's ActorDisposalModule, not parented, and (vehicles) without driver or passengers;
        // with m_onlyAcceptItemsInFootprint only those standing in the owner's footprint (plus an appear FX each).
        [Restores(DISPOSE, "ExecuteInternal")]
        public static void DisposeActors_ExecuteInternal(CMD_DisposeActors self) {
            int ownerId = CMD_DisposeActors.__f_m_owner(self);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(ownerId, out Actor owner)) return;
            ActorDisposalModule disposal = Actor.__f_m_actorType(owner).GetModule<ActorDisposalModule>();
            if (disposal == null) return;
            using (ThreadSafeListPool<int>.Get(out List<int> accepted)) {
                foreach (int actorId in CMD_DisposeActors.__f_m_actors(self)) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    TypeRef[] acceptedTypes = ActorDisposalModule.__f_m_acceptedTypes(disposal);
                    for (int i = 0; i < acceptedTypes.Length; i++) {
                        // TypeRef.Type getter inlined natively (m_type read).
                        if (acceptedTypes[i].Type != Actor.__f_m_actorType(actor).GetType()) continue;
                        if (Actor.__f_m_parentId(actor) > 0) break;
                        if (VehicleModule.Component.Components.TryGet(actor.Id, out VehicleModule.Component vehicleC)) {
                            if (vehicleC.DriverActorId != 0) break;
                            if (vehicleC.PassengersActorInfo.Count > 0) break;
                        }
                        accepted.Add(actorId);
                        break;
                    }
                }
                if (ActorDisposalModule.__f_m_onlyAcceptItemsInFootprint(disposal)) {
                    if (!PositionModule.Component.Components.TryGet(ownerId, out PositionModule.Component ownerPos)) return;
                    if (!FootprintModule.Component.Components.TryGet(ownerId, out FootprintModule.Component ownerFootprint)) return;
                    using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> inFootprint)) {
                        ActorUtils.GetActorsInFootprint(PositionModule.Component.__f_m_levelPosition(ref ownerPos), ownerFootprint.Footprint, ref inFootprint);
                        for (int i = accepted.Count - 1; i >= 0; i--) {
                            if (!inFootprint.Contains(accepted[i])) accepted.RemoveAt(i);
                        }
                    }
                }
                bool hasFx = GlobalVariableManager.TryGet<GlobalVars_FX>(out GlobalVars_FX fx);
                int reward = 0;
                foreach (int actorId in accepted) {
                    if (StorageModule.Component.Components.TryGetInChildren(actorId, out StorageModule.Component _, out int storageId)) {
                        StorageModule.Component.DropAll(storageId, true);
                    }
                    if (ActorDisposalModule.__f_m_onlyAcceptItemsInFootprint(disposal)
                        && PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component pos) && hasFx) {
                        // LevelPosition.WorldPosition inlined natively.
                        ref PositionModule.Component.LevelPosition level = ref PositionModule.Component.__f_m_levelPosition(ref pos);
                        Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref level) == 0
                            ? level.RawWorldPosition
                            : level.RotatedWorldPosition;
                        PFXHelper.TriggerAtGridPosition(fx.GenericAppearFX, pos.GetGridRef(), world, true);
                    }
                    reward += CMD_DisposeActors.GetRewardForItem(actorId);
                    SingletonManager<ActorManager>.Instance.DestroyActor(actorId, false);
                }
                if (reward > 0) MiniExportModule.Component.TriggerCoins(reward, ownerId);
            }
        }

        // Treasure pays 2 + 2 * rarity; anything else pays its import price.
        [Restores(DISPOSE, "GetRewardForItem")]
        public static int DisposeActors_GetRewardForItem(int a_item) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_item, out Actor actor)) return 0;
            if (Actor.__f_m_actorType(actor) is TreasureActorType treasure) return (int)treasure.Rarity * 2 + 2;
            if (SingletonManager<GameDataManager>.Instance.m_importExport == null) return 0;
            if (SingletonManager<GameDataManager>.Instance.m_importExport.TryGetPrice(Actor.__f_m_actorType(actor), out int price)) return price;
            return 0;
        }

        [Restores(DISPOSE, ".ctor")]
        public static void DisposeActors_Ctor(CMD_DisposeActors self) {
            CMD_DisposeActors.__f_m_actors(self) = new HashSet<int>();
        }
    }
}
