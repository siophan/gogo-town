using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Sim.Systems;
using Core.Actors.Components;
using Core.Grids;
using UnityEngine;
using NPCComponent = Core.Actors.Modules.NPCDefinitionModule.Component;
using VehicleC = Core.Actors.Modules.VehicleModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using DriverC = Core.Actors.Modules.VehicleDriverModule.Component;
using GarageC = Core.Actors.Modules.GarageModule.Component;

namespace GGT.Recovery.States {
    // VehicleSystem (reservation, garages, drivers) and the leftovers of NPCDefinitionModule.Component. Translated from
    // native code.
    public static class RestoredVehicle {
        const string VS = "Core.Sim.Systems.VehicleSystem";
        const string NPCC = "Core.Actors.Modules.NPCDefinitionModule/Component";

        // =====================================================================================
        // NPCDefinitionModule.Component
        // =====================================================================================

        // True when the stack holds the definition itself or another definition with the same visual data.
        [Restores(NPCC, "ContainsVisualDefinition")]
        public static bool Component_ContainsVisualDefinition(ref NPCComponent self, NPCVisualDefinition_Outfit_BaseSO a_visDef) {
            if (self.m_visualDefinitionStack == null) return false;
            foreach (var def in self.m_visualDefinitionStack) {
                if (def == a_visDef) return true;
                if (def.GetVisualData == a_visDef.GetVisualData) return true;
            }
            return false;
        }

        [Restores(NPCC, "PushAddPendingVisualDefinitionToStack")]
        public static void Component_PushAddPendingVisualDefinitionToStack(ref NPCComponent self, NPCVisualDefinition_Outfit_BaseSO a_visDefIn) {
            if (self.m_visualDefinitionStack.Contains(a_visDefIn)) return;
            var pending = NPCComponent.__f_m_visualDefinitionStackPending(ref self);
            if (pending.Contains(a_visDefIn)) return;
            NPCComponent.__f_m_visualDefinitionStackPending(ref self).Add(a_visDefIn);
        }

        [Restores(NPCC, "PushRemovePendingVisualDefinitionToStack")]
        public static void Component_PushRemovePendingVisualDefinitionToStack(ref NPCComponent self, NPCVisualDefinition_Outfit_BaseSO a_visDefIn) =>
            NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self).Add(a_visDefIn);

        // Drops every pending addition and queues every current definition for removal.
        [Restores(NPCC, "PushRemoveAllVisualDefinitionsToStack")]
        public static void Component_PushRemoveAllVisualDefinitionsToStack(ref NPCComponent self) {
            NPCComponent.__f_m_visualDefinitionStackPending(ref self).Clear();
            NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self).Clear();
            foreach (var def in self.m_visualDefinitionStack)
                NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self).Add(def);
        }

        // Applies the queued removals, then the queued additions, re-sorting the stack after each batch.
        [Restores(NPCC, "ProcessPendingDefinitions")]
        public static void Component_ProcessPendingDefinitions(ref NPCComponent self) {
            var pendingRemove = NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self);
            if (pendingRemove != null && pendingRemove.Count > 0) {
                foreach (var def in pendingRemove) self.RemoveVisualDefinitionFromStack(def);
                self.SortVisualStack();
                NPCComponent.__f_m_visualDefinitionStackPendingRemove(ref self).Clear();
            }
            var pending = NPCComponent.__f_m_visualDefinitionStackPending(ref self);
            if (pending != null && pending.Count > 0) {
                foreach (var def in pending) {
                    if (!self.m_visualDefinitionStack.Contains(def)) self.m_visualDefinitionStack.Add(def);
                }
                self.SortVisualStack();
                NPCComponent.__f_m_visualDefinitionStackPending(ref self).Clear();
            }
        }

        // False when any worn outfit (the op stack, or the NPC definition's stack before it is built) restricts the
        // body slot of this clothing item.
        [Restores(NPCC, "CanWear")]
        public static bool Component_CanWear(ref NPCComponent self, Core.Actors.Types.ClothingItemActorType a_clothing) {
            if (a_clothing.Template == null) return false;
            if (self.m_visualOpStack == null) {
                foreach (var def in self.m_npcDef.m_visualDefinitionStack) {
                    if (def == null || def.GetVisualData == null) continue;
                    if (System.Linq.Enumerable.Contains(def.GetVisualData.RuntimeClothingRestrictions,
                            a_clothing.Template.m_bodyItemType)) return false;
                }
                return true;
            }
            foreach (var data in self.m_visualOpStack) {
                if (data == null || data.RuntimeClothingRestrictions == null) continue;
                if (System.Linq.Enumerable.Contains(data.RuntimeClothingRestrictions,
                        a_clothing.Template.m_bodyItemType)) return false;
            }
            return true;
        }

        // =====================================================================================
        // VehicleSystem: reservation
        // =====================================================================================

        [Restores(VS, "ReserveVehicle")]
        public static void VehicleSystem_ReserveVehicle(int a_driverId, int a_vehicleId) {
            DriverC driverC = DriverC.Components.Get(a_driverId);
            VehicleC vehicleC = VehicleC.Components.Get(a_vehicleId);
            vehicleC.ReservedById = a_driverId;
            driverC.ReservedVehicleId = a_vehicleId;
            DriverC.Components.Commit(driverC, true);
            VehicleC.Components.Commit(vehicleC, true);
        }

        [Restores(VS, "ResetSystemInternal")]
        public static void VehicleSystem_ResetSystemInternal(VehicleSystem self) {
            VehicleSystem.Instance = null;
            VehicleSystem.__f_s_previousDistanceTravelled().Clear();
            VehicleSystem.__f_s_previousDriftValue().Clear();
            VehicleSystem.__f_m_obstacles(self).Clear();
            VehicleSystem.__f_m_obstaclesToDeleteScratch(self).Clear();
            VehicleSystem.__f_m_activeClientSideHits(self).Clear();
            VehicleSystem.__f_m_activeClientSideHitsWaitingForServerAck(self).Clear();
            VehicleSystem.__f_s_gridCellCache().Clear();
            VehicleSystem.__f_s_gridCellActorCache().Clear();
            VehicleSystem.__f_m_waitForHitOnHostToBegin(self).Clear();
            VehicleSystem.__f_m_sendVehicleHitAckWhenComplete(self).Clear();
        }

        // Clears the driver's reservation, drops whoever sits in the vehicle and parks it in the first garage.
        [Restores(VS, "ReturnReservedVehicle")]
        public static void VehicleSystem_ReturnReservedVehicle(int a_driverId) {
            if (!DriverC.Components.TryGet(a_driverId, out DriverC driverC) || driverC.ReservedVehicleId <= 0) return;
            if (!VehicleC.Components.TryGet(driverC.ReservedVehicleId, out VehicleC vehicleC)) return;
            int vehicleId = driverC.ReservedVehicleId;
            driverC.ReservedVehicleId = -1;
            vehicleC.ReservedById = -1;
            DriverC.Components.Commit(driverC, true);
            VehicleC.Components.Commit(vehicleC, true);
            if (vehicleC.DriverActorId > 0) VehicleSystem.DetachDriver(vehicleC.DriverActorId, false, false, true);
            VehicleSystem.DetachAllPassengers(vehicleId);
            DriverC.Components.TryGet(a_driverId, out driverC);
            VehicleC.Components.TryGet(vehicleId, out vehicleC);
            foreach (var pair in GarageC.Components.Actors) {
                GarageC garageC = pair.Value;
                VehicleSystem.ReturnVehicleToGarage(ref vehicleC, ref garageC);
                break;
            }
        }

        // Only for the garage that reserved this vehicle: park it on the garage's vehicle spot.
        [Restores(VS, "ReturnVehicleToGarage", IsStatic = true)]
        public static void VehicleSystem_ReturnVehicleToGarage(ref VehicleC a_vehicleC, ref GarageC a_garageC) {
            if (a_garageC.ReservedVehicleActorId != a_vehicleC.ActorId) return;
            a_garageC.VehicleActorId = a_vehicleC.ActorId;
            a_garageC.Commit(true);
            PosC posC = PosC.Components.Get(a_vehicleC.ActorId);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            levelPos.Set(a_garageC.GetVehicleWorldPosition());
            PosC.SetPosition(a_vehicleC.ActorId, levelPos, true, false, false);
            a_vehicleC.InitialPositionSet = false;
            a_vehicleC.InitialRotationSet = false;
            a_vehicleC.Commit(true);
            VehicleSystem.Instance.SetInitPosition(a_vehicleC.ActorId);
            a_vehicleC.GarageId = a_garageC.ActorId;
            a_vehicleC.Commit(true);
        }

        [Restores(VS, "ReturnVehicleToGarage", IsStatic = false)]
        public static void VehicleSystem_ReturnVehicleToGarage(VehicleSystem self, int a_vehicleId, int a_garageId) {
            if (!GarageC.Components.TryGetInChildren(a_garageId, out GarageC garageC, out int _)) return;
            if (VehicleC.Components.TryGet(a_vehicleId, out VehicleC vehicleC))
                VehicleSystem.ReturnVehicleToGarage(ref vehicleC, ref garageC);
        }

        // =====================================================================================
        // VehicleSystem: drivers and passengers
        // =====================================================================================

        // Client-side detach: only clears the seat flags on both components (no position, visual or logic work).
        [Restores(VS, "DetachClientDriver")]
        public static void VehicleSystem_DetachClientDriver(int a_driverActorId) {
            DriverC driverC = DriverC.Components.Get(a_driverActorId);
            bool wasDriving = DriverC.__f_m_isDriving(ref driverC);
            if (!wasDriving && !DriverC.__f_m_isPassenger(ref driverC)) return;
            VehicleC vehicleC = VehicleC.Components.Get(driverC.VehicleActorId);
            if (!wasDriving) {
                vehicleC.PassengersActorInfo.Remove(a_driverActorId);
            } else {
                vehicleC.DriverActorId = 0;
                vehicleC.IsDriving = false;
                vehicleC.Accelerate = false;
                vehicleC.Brake = false;
            }
            DriverC.__f_m_isDriving(ref driverC) = false;
            DriverC.__f_m_isPassenger(ref driverC) = false;
            driverC.VehicleActorId = 0;
            if (wasDriving && MoveableModule.Component.Components.TryGet(driverC.VehicleActorId, out MoveableModule.Component moveC)) {
                moveC.ClearMovement();
                MoveableModule.Component.__f_m_braking(ref moveC) = false;
                VehicleSystem.Instance.ClearBoost(ref moveC, ref vehicleC);
                moveC.Commit(true);
            }
            vehicleC.Commit(true);
            DriverC.Components.Commit(driverC, true);
        }

        [Restores(VS, "TryRemoveVisDefInjection")]
        public static void VehicleSystem_TryRemoveVisDefInjection(VehicleModule a_vehicleSource, int a_driverActorId) {
            if (a_vehicleSource.DriverVisualDefinitionInject == null) return;
            if (!NPCComponent.Components.TryGet(a_driverActorId, out NPCComponent npcC)) return;
            npcC.RemoveVisualDefinitionFromStack(a_vehicleSource.DriverVisualDefinitionInject);
            npcC.Commit(true);
        }

        [Restores(VS, "DetachAllPassengers")]
        public static void VehicleSystem_DetachAllPassengers(int a_vehicleId) {
            if (!VehicleC.Components.TryGet(a_vehicleId, out VehicleC vehicleC)) return;
            int[] passengers = System.Linq.Enumerable.ToArray(vehicleC.PassengersActorInfo.Keys);
            for (int i = 0; i < passengers.Length; i++) VehicleSystem.DetachDriver(passengers[i], false, false, true);
        }

        [Restores(VS, "RemoveMovement")]
        public static void VehicleSystem_RemoveMovement(int a_vehicleActorId, bool a_immediateStop) {
            if (!MoveableModule.Component.Components.TryGet(a_vehicleActorId, out MoveableModule.Component moveC)) return;
            if (!a_immediateStop) moveC.SetHeadingCollidable(Vector3.zero);
            else moveC.ClearMovement();
            MoveableModule.Component.Components.Commit(moveC, true);
        }

        [Restores(VS, "AttachDriver", IsStatic = true)]
        public static void VehicleSystem_AttachDriver(int a_vehicleActorId, int a_driverActorId) =>
            VehicleSystem.AttachDriver(a_vehicleActorId, a_driverActorId, false);

        // Backpack items of the driver are shown or hidden as the vehicle type wants.
        [Restores(VS, "UpdateBackpackItemVisibility")]
        public static void VehicleSystem_UpdateBackpackItemVisibility(int a_vehicleActorId, int a_driverActorId) {
            if (!Core.Actors.Modules.Interaction.StorageModule.Component.Components.TryGet(a_driverActorId,
                    out Core.Actors.Modules.Interaction.StorageModule.Component storageC)) return;
            bool visible = VehicleModule.ShouldBackpackBeVisible(a_vehicleActorId, a_driverActorId);
            foreach (int itemId in storageC.StoredItems.Values) VisualModule.Component.ShowHide(itemId, visible, true);
        }

        // Launches every stored item of the driver, staggering speed and arc height by the item's index.
        [Restores(VS, "FluxBackpackItems")]
        public static void VehicleSystem_FluxBackpackItems(int a_driverId) {
            if (!Core.Actors.Modules.Interaction.StorageModule.Component.Components.TryGet(a_driverId,
                    out Core.Actors.Modules.Interaction.StorageModule.Component storageC)) return;
            var storage = storageC.StoredItems;
            float step = 1f / (float)(storage.Items != null ? storage.Items.Count : 0);
            float speedStep = step * 0.1575f;
            float arcStep = step * 0.2f;
            for (int i = 0; i < (storage.Items != null ? storage.Items.Count : 0); i++) {
                FluxOp_ItemLaunch op = FluxOp_ItemLaunch.From(storage.Items[i].Value, true);
                op.m_params.MoveSpeed = (float)i * speedStep + 0.45f;
                op.m_params.StartArcHeight = (float)i * arcStep + 1.5f;
            }
        }

        [Restores(VS, "Drift")]
        public static void VehicleSystem_Drift(int a_driverActorId, bool a_drift) {
            if (!DriverC.Components.TryGet(a_driverActorId, out DriverC driverC)) return;
            if (!DriverC.__f_m_isDriving(ref driverC)) return;
            if (!MoveableModule.Component.Components.TryGet(driverC.VehicleActorId, out MoveableModule.Component moveC)) return;
            MoveableModule.Component.__f_m_drift(ref moveC) = a_drift;
            MoveableModule.Component.Components.Commit(moveC, true);
        }

        [Restores(VS, "Brake")]
        public static void VehicleSystem_Brake(int a_driverActorId, bool a_brake) {
            if (!DriverC.Components.TryGet(a_driverActorId, out DriverC driverC)) return;
            if (!DriverC.__f_m_isDriving(ref driverC)) return;
            int vehicleId = driverC.VehicleActorId;
            VehicleC vehicleC = VehicleC.Components.Get(vehicleId);
            vehicleC.Brake = a_brake;
            if (MoveableModule.Component.Components.TryGet(vehicleId, out MoveableModule.Component moveC)) {
                MoveableModule.Component.__f_m_braking(ref moveC) = a_brake;
                MoveableModule.Component.Components.Commit(moveC, true);
            }
            VehicleC.Components.Commit(vehicleC, true);
        }

        [Restores(VS, "ClearBoost")]
        public static void VehicleSystem_ClearBoost(VehicleSystem self, ref MoveableModule.Component a_moveC, ref VehicleC a_vehicleComp) {
            if (a_vehicleComp.SpeedBoostHandle <= 0) return;
            a_moveC.RemoveSpeedMultiplier(a_vehicleComp.SpeedBoostHandle);
            a_moveC.RemoveAccelerationMultiplier(a_vehicleComp.SpeedBoostAccelerationHandle);
            a_vehicleComp.SpeedBoostHandle = 0;
            a_vehicleComp.SpeedBoostTimeRemaining = 0f;
            a_vehicleComp.SpeedBoostAccelerationHandle = 0;
        }

        // Seats a driver (or a passenger) in the vehicle: achievements, a squish on the vehicle, the hop-in jump (skipped
        // for couriers whose vehicle stands on a garage), parenting + visual attach, the vehicle's action map, the
        // on-drive logic and the pathing flags of both actors.
        [Restores(VS, "AttachDriver", IsStatic = true)]
        public static void VehicleSystem_AttachDriver(int a_vehicleActorId, int a_driverActorId, bool a_isPassenger) {
            VehicleC vehicleC = VehicleC.Components.Get(a_vehicleActorId);
            if (!a_isPassenger) {
                if (!vehicleC.CanAttachDriver(a_driverActorId)) return;
            } else if (!vehicleC.CanAttachPassenger(a_driverActorId)) return;

            VehicleModule source = vehicleC.Source;
            if (source.DriverAttachAchievementApply != null)
                Singleton<AchievementStats>.Instance.AddValue(a_driverActorId, source.DriverAttachAchievementApply, a_vehicleActorId, 1);
            if (a_isPassenger) {
                Singleton<AchievementStats>.Instance.AddValue(a_driverActorId, Core.Achievements.AchievementStatUnlock.ECode.PASSENGER_ATTACH, a_vehicleActorId, 1);
            } else {
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_vehicleActorId, out Actor _)) {
                    FluxModule.Component fluxC = default;
                    fluxC.FluxId = FluxModule.NEXT_FLUX_ID++;
                    FluxOp_GenericTouchSquish squish = new FluxOp_GenericTouchSquish();
                    squish.Init(0.37f);
                    fluxC.ActivateFluxOperator(squish, a_vehicleActorId);
                    FluxModule.Component.Components.Add(a_vehicleActorId, fluxC, true, false);
                }
                if (MoveableModule.Component.Components.TryGet(a_vehicleActorId, out MoveableModule.Component moveC)) {
                    moveC.ClearMovement();
                    MoveableModule.Component.Components.Commit(moveC, true);
                }
            }

            bool atGarage = false;
            if (Core.Couriers.CourierComponent.Components.Has(a_driverActorId)) {
                PosC posC = PosC.Components.Get(a_vehicleActorId);
                LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
                HashSet<int> actors = SingletonManager<GridManager>.Instance.GetActorsAtPos(levelPos.WorldPosition, grid);
                if (actors != null) {
                    foreach (int actorId in actors) {
                        if (GarageC.Components.Has(actorId)) { atGarage = true; break; }
                    }
                }
            }
            if (!atGarage) {
                Core.Actors.Modules.FluxOperations.FluxOp_Jump.Create(a_driverActorId);
                VehicleSystem.FluxBackpackItems(a_driverActorId);
            }

            if (!a_isPassenger) vehicleC.AttachDriver(a_driverActorId);
            else vehicleC.AttachPassenger(a_driverActorId);
            Actor.AddChild(a_vehicleActorId, a_driverActorId, true, false, false);
            Core.Common.Tag attachTag = vehicleC.GetAttachTag(a_driverActorId);
            Actor.SetVisualTransformAttach(a_driverActorId, a_vehicleActorId, attachTag);

            if (ActionMapModule.Component.Components.TryGet(a_driverActorId, out ActionMapModule.Component actionMapC) &&
                ActionMapProviderModule.Component.Components.TryGet(a_vehicleActorId, out ActionMapProviderModule.Component providerC)) {
                actionMapC.PushMap(providerC.Source.ActionMap, a_vehicleActorId, true);
                ActionMapModule.Component.Components.Commit(actionMapC, true);
            }

            DriverC driverC = DriverC.Components.Get(a_driverActorId);
            DriverC.__f_m_isDriving(ref driverC) = !a_isPassenger;
            DriverC.__f_m_isPassenger(ref driverC) = a_isPassenger;
            driverC.VehicleActorId = a_vehicleActorId;
            var onDrive = driverC.GetOnDriveLogic(a_driverActorId, ref vehicleC, attachTag);
            if (onDrive != null) LogicSystem.Execute(0, a_vehicleActorId, a_driverActorId, onDrive.VariableGroup);

            if (!a_isPassenger && PathingComponent.Components.TryGet(a_vehicleActorId, out PathingComponent vehiclePathC)) {
                vehiclePathC.PathFinding = a_driverActorId < 1 || a_driverActorId > 4;
                PathingComponent.Components.Commit(vehiclePathC, true);
            }
            if (PathingComponent.Components.TryGet(a_driverActorId, out PathingComponent driverPathC)) {
                driverPathC.PathFinding = false;
                PathingComponent.Components.Commit(driverPathC, true);
            }
            VehicleC.Components.Commit(vehicleC, true);
            DriverC.Components.Commit(driverC, true);
        }

        // VehicleDriverModule.Component.GetOnExitLogic, inlined natively: the driver's exit logic, or the passenger
        // logic whose attach tag matches.
        static Core.GameLogic.VariableGroupSO OnExitLogicInline(ref DriverC a_driverC, int a_driverId, ref VehicleC a_vehicleC, Core.Common.Tag a_attachTag) {
            if (a_vehicleC.DriverActorId == a_driverId) return a_driverC.Source.OnExitCarLogic;
            var infos = a_driverC.Source.PassengerLogic;
            for (int i = 0; i < infos.Length; i++)
                if (infos[i].AttachTag == a_attachTag) return infos[i].OnExitLogic;
            return null;
        }

        // Takes a driver or passenger out of its vehicle: jump + launched backpack items (skipped for couriers whose
        // vehicle stands on a garage), stop the vehicle, exit logic, unparent, then place the actor next to the vehicle
        // (or its garage) on the same pathing island and restore its pathing / action map.
        [Restores(VS, "DetachDriver")]
        public static void VehicleSystem_DetachDriver(int a_driverActorId, bool a_ignorePassengerEjection, bool a_removeVisDefInjection, bool a_placeOnWalkableTerrain) {
            DriverC driverC = DriverC.Components.Get(a_driverActorId);
            bool isDriving = DriverC.__f_m_isDriving(ref driverC);
            bool isPassenger = DriverC.__f_m_isPassenger(ref driverC);
            if (!isDriving && !isPassenger) return;
            VehicleC vehicleC = VehicleC.Components.Get(driverC.VehicleActorId);
            int vehicleId = vehicleC.ActorId;
            PosC vehiclePosC = PosC.Components.Get(vehicleId);

            bool atGarage = false;
            if (Core.Couriers.CourierComponent.Components.Has(a_driverActorId)) {
                LevelPosition vehiclePos = PosC.__f_m_levelPosition(ref vehiclePosC);
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref vehiclePos).LevelIndex];
                HashSet<int> actors = SingletonManager<GridManager>.Instance.GetActorsAtPos(vehiclePos.WorldPosition, grid);
                if (actors != null) {
                    foreach (int actorId in actors) {
                        if (GarageC.Components.Has(actorId)) { atGarage = true; break; }
                    }
                }
            }
            if (!atGarage) {
                VehicleSystem.FluxBackpackItems(a_driverActorId);
                Core.Actors.Modules.FluxOperations.FluxOp_Jump.Create(a_driverActorId);
            }

            VehicleModule vehicleSource = vehicleC.Source;
            if (isDriving) {
                if (MoveableModule.Component.Components.TryGet(driverC.VehicleActorId, out MoveableModule.Component vehicleMoveC)) {
                    vehicleMoveC.ClearMovement();
                    VehicleSystem.Instance.ClearBoost(ref vehicleMoveC, ref vehicleC);
                    vehicleMoveC.Commit(true);
                }
                VehicleSystem.Brake(a_driverActorId, false);
                if (a_removeVisDefInjection && vehicleSource.DriverVisualDefinitionInject != null &&
                    NPCComponent.Components.TryGet(a_driverActorId, out NPCComponent npcC)) {
                    npcC.RemoveVisualDefinitionFromStack(vehicleSource.DriverVisualDefinitionInject);
                    npcC.Commit(true);
                }
            }

            Core.Common.Tag attachTag = vehicleC.GetAttachTag(a_driverActorId);
            var exitLogic = OnExitLogicInline(ref driverC, a_driverActorId, ref vehicleC, attachTag);
            if (exitLogic != null) LogicSystem.Execute(0, vehicleId, a_driverActorId, exitLogic.VariableGroup);
            Actor.DetachChild(a_driverActorId, false, false);
            Actor.ClearVisualTransformAttach(a_driverActorId);

            if (!isDriving) {
                vehicleC.PassengersActorInfo.Remove(a_driverActorId);
            } else {
                vehicleC.DriverActorId = 0;
                vehicleC.IsDriving = false;
                vehicleC.Accelerate = false;
                vehicleC.Brake = false;
            }
            DriverC.__f_m_isDriving(ref driverC) = false;
            DriverC.__f_m_isPassenger(ref driverC) = false;
            driverC.VehicleActorId = 0;
            vehicleC.Commit(true);
            DriverC.Components.Commit(driverC, true);

            if (RotationModule.Component.Components.TryGet(a_driverActorId, out RotationModule.Component rotC)) {
                rotC = RotationModule.Component.Components.Get(vehicleId);
                RotationModule.Component.SetRotation(a_driverActorId, rotC.Rotation);
            }

            if (PosC.Components.TryGet(a_driverActorId, out PosC driverPosC)) {
                LevelPosition fromPos = PosC.__f_m_levelPosition(ref driverPosC);
                int garageId = vehicleC.GarageId;
                if (garageId > 0 && !isPassenger) {
                    PosC garagePosC = PosC.Components.Get(garageId);
                    fromPos.Set(PosC.__f_m_levelPosition(ref garagePosC).WorldPosition);
                }
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref fromPos).LevelIndex];
                if (grid != null) {
                    int ignoreActor = isDriving ? 0 : (vehicleId > 0 && garageId > 0 ? garageId : vehicleId);
                    grid.GetNearestPosWithSamePathingIsland(fromPos, out LevelPosition placePos, Vector3.zero, ignoreActor, 5);
                    Vector3 worldPos = placePos.WorldPosition;
                    GridManager.Grid placeGrid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref placePos).LevelIndex];
                    if (placeGrid != null && SingletonManager<GridManager>.Instance.TryGetCellForWorldPosition(placeGrid, worldPos, out GridCell cell))
                        worldPos.y = cell.Terrain.m_heightBasis;
                    placePos.Set(worldPos);

                    if (MoveableModule.Component.Components.TryGet(a_driverActorId, out MoveableModule.Component driverMoveC)) {
                        driverMoveC.ClearMovement();
                        MoveableModule.Component.Components.Commit(driverMoveC, true);
                    }
                    if (ActionMapModule.Component.Components.TryGet(a_driverActorId, out ActionMapModule.Component actionMapC) &&
                        ActionMapProviderModule.Component.Components.TryGet(vehicleId, out ActionMapProviderModule.Component providerC)) {
                        actionMapC.PopMap(providerC.Source.ActionMap);
                        ActionMapModule.Component.Components.Commit(actionMapC, true);
                    }
                    if (a_placeOnWalkableTerrain) PosC.SetPosition(a_driverActorId, placePos, true, false, true);
                    if (a_driverActorId >= 1 && a_driverActorId <= 4) {
                        SingletonManager<GridManager>.Instance.m_ignoreCollisionPairs.Add(new KeyValuePair<int, int>(
                            Math.Min(a_driverActorId, vehicleId), Math.Max(a_driverActorId, vehicleId)));
                    }
                }
            }

            if (isDriving) {
                // Native reads driverC.VehicleActorId here, after it was cleared above, so these lookups use actor 0.
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(driverC.VehicleActorId, out Actor vehicleActor)) {
                    FluxOp_GenericTouchSquish squish = new FluxOp_GenericTouchSquish();
                    squish.Init(0f);
                    FluxSystem.DoFlux(squish, vehicleActor.Id, false, false);
                }
                if (PathingComponent.Components.TryGet(driverC.VehicleActorId, out PathingComponent vehiclePathC)) {
                    vehiclePathC.PathFinding = true;
                    PathingComponent.Components.Commit(vehiclePathC, true);
                }
                if (RoutingSystem.Component.Components.TryGet(driverC.VehicleActorId, out RoutingSystem.Component routeC)) {
                    RoutingSystem.Component.Terminate(ref routeC);
                    routeC.Commit(true);
                }
            }
            if (PathingComponent.Components.TryGet(a_driverActorId, out PathingComponent driverPathC)) {
                driverPathC.PathFinding = true;
                PathingComponent.Components.Commit(driverPathC, true);
            }
            if (isDriving) {
                vehicleC.IsEngineStarted = false;
                VehicleSystem.RemoveMovement(vehicleId, true);
            }
            VehicleC.Components.Commit(vehicleC, true);
            DriverC.Components.Commit(driverC, true);

            if (!a_ignorePassengerEjection && isDriving && vehicleSource.EjectPassengersWhenDriverExits) {
                int[] passengers = System.Linq.Enumerable.ToArray(vehicleC.PassengersActorInfo.Keys);
                for (int i = 0; i < passengers.Length; i++) VehicleSystem.DetachDriver(passengers[i], false, false, true);
            }
            VehicleSystem.UpdateBackpackItemVisibility(vehicleId, a_driverActorId);
        }

        // =====================================================================================
        // VehicleSystem: tick
        // =====================================================================================

        // Ticks every vehicle (host / offline) or only the vehicles local players drive (online client), then the
        // distance achievement of local drivers, hits, obstacles and drivers.
        [Restores(VS, "TickInternal")]
        public static void VehicleSystem_TickInternal(VehicleSystem self) {
            self.UpdateTricks(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);
            self.UpdateVehicleHitTargetActionMaps();
            self.Data.ActorCache.Clear();
            if (!Core.Networking.NetworkState.IsOnlineCoop || Core.Networking.NetworkState.IsHostMachine) {
                VehicleC.Components.GetActors(self.Data.ActorCache);
            } else {
                foreach (var pair in SingletonManager<Core.Player.PlayerManager>.Instance.m_localPlayers) {
                    var player = pair.Value;
                    if (player.ActorId == -1) continue;
                    if (DriverC.Components.TryGet(player.ActorId, out DriverC localDriverC) && DriverC.__f_m_isDriving(ref localDriverC))
                        self.Data.ActorCache.Add(localDriverC.VehicleActorId);
                }
            }
            foreach (int vehicleId in self.Data.ActorCache)
                self.TickActor(vehicleId, SingletonManager<TimeManager>.Instance.AppTime_LastDelta);
            foreach (var player in SingletonManager<Core.Player.PlayerManager>.Instance.m_localPlayers.Values) {
                if (!DriverC.Components.TryGet(player.ActorId, out DriverC driverC) || !DriverC.__f_m_isDriving(ref driverC)) continue;
                var achievements = Core.Data.GlobalVariableManager.Get<GlobalVars_Achievements>();
                VehicleSystem.TrySendAchievement(achievements.DriverDistanceTravelled, player.ActorId,
                    VehicleSystem.__f_s_previousDistanceTravelled(), (int)driverC.DistanceTravelled);
            }
            self.UpdateHitsOnClient();
            self.SendAckWhenDeferredHitComplete();
            self.UpdateObstacles();
            self.UpdateDrivers();
        }

        [Restores(VS, "TrySendAchievement")]
        public static void VehicleSystem_TrySendAchievement(Core.Achievements.AchievementSO a_achievement, int a_playerId, Dictionary<int, int> a_values, int a_newValue) {
            if (System.Collections.Generic.CollectionExtensions.GetValueOrDefault(a_values, a_playerId, 0) == a_newValue) return;
            a_values[a_playerId] = a_newValue;
            var stats = Singleton<AchievementStats>.Instance;
            Actor primary = SingletonManager<Core.Player.PlayerManager>.Instance.LocalPrimaryPlayer;
            stats.SetValue(a_playerId, a_achievement, primary.Id, a_newValue, true);
        }

        [Restores(VS, "UpdateDrivers")]
        public static void VehicleSystem_UpdateDrivers(VehicleSystem self) {
            foreach (var pair in DriverC.Components.Actors) {
                DriverC driverC = pair.Value;
                if (DriverC.__f_m_isDriving(ref driverC) || DriverC.__f_m_isPassenger(ref driverC))
                    VehicleSystem.UpdateBackpackItemVisibility(driverC.VehicleActorId, pair.Key);
            }
        }

        [Restores(VS, "TickActor")]
        public static void VehicleSystem_TickActor(VehicleSystem self, int a_vehicleActorId, float a_timeDelta) {
            if (!VehicleC.Components.TryGet(a_vehicleActorId, out VehicleC vehicleC)) return;
            self.FixUpOutOfBoundsVehicles(ref vehicleC, a_vehicleActorId);
            if (Actor.ActorHasParent(a_vehicleActorId)) return;
            if (!vehicleC.IsDriving) {
                if (!MoveableModule.Component.Components.TryGet(a_vehicleActorId, out MoveableModule.Component moveC)) return;
                if ((int)moveC.m_moveType != 0) {
                    moveC.ClearMovement();
                    moveC.Commit(true);
                }
                if (!vehicleC.InitialPositionSet) self.SetInitPosition(a_vehicleActorId);
                self.ProcessDeferredHit();
            } else if ((uint)(vehicleC.DriverActorId - 1) < 4u) {
                self.TickPlayerDrive(ref vehicleC, a_vehicleActorId, a_timeDelta);
            } else {
                self.TickNPCDrive(ref vehicleC, a_vehicleActorId, a_timeDelta);
            }
        }

        // =====================================================================================
        // VehicleSystem: road queries
        // =====================================================================================

        [Restores(VS, "GetPathNodeAtPosition")]
        public static Core.Grids.Pathing.PathNode VehicleSystem_GetPathNodeAtPosition(VehicleSystem self, int a_vehicleActorId) {
            PosC.Components.TryGet(a_vehicleActorId, out PosC posC);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            return SingletonManager<GridManager>.Instance.GetPathNodeFromLevelPosition(ref levelPos);
        }

        // True while the vehicle follows a path but stands on a node that is neither road nor garage path.
        [Restores(VS, "IsVehicleStrandedOffRoad")]
        public static bool VehicleSystem_IsVehicleStrandedOffRoad(VehicleSystem self, int a_vehicleActorId) {
            if (!PathingComponent.Components.TryGet(a_vehicleActorId, out PathingComponent pathC)) return false;
            if (!pathC.IsMoveInProgress || pathC.Path == null || pathC.Path.Count == 0) return false;
            var node = self.GetPathNodeAtPosition(a_vehicleActorId);
            if (node == null) return true;
            return (node.AllowedPathingAgents & (Core.Grids.Pathing.PathFilter.ROAD | Core.Grids.Pathing.PathFilter.GARAGE_PATH)) == 0;
        }

        // The road node one step along a_heading, if it is road (not a loading zone) and connected to the current node.
        // allowUTurns is not read natively.
        [Restores(VS, "GetValidRoadPathNodeAtHeading")]
        public static Core.Grids.Pathing.PathNode VehicleSystem_GetValidRoadPathNodeAtHeading(VehicleSystem self, Core.Grids.Pathing.PathNode a_currentNode, Vector2Int a_heading, bool allowUTurns) {
            if (a_currentNode == null || a_currentNode.RoadNetwork == null) return null;
            var grid = a_currentNode.Grid;
            int x = a_currentNode.GridCoord.x + a_heading.x;
            int y = a_currentNode.GridCoord.y + a_heading.y;
            if (x < 0 || x >= grid.Width || y < 0 || y >= grid.Height) return null;
            var next = Core.Grids.Pathing.PathGrid.__f_m_nodes(grid)[y * grid.Width + x];
            if (next == null || next.RoadNetwork == null) return null;
            if ((next.AllowedPathingAgents & (Core.Grids.Pathing.PathFilter.ROAD | Core.Grids.Pathing.PathFilter.GARAGE_PATH)) == 0) return null;
            if ((next.AllowedPathingAgents & Core.Grids.Pathing.PathFilter.LOADING_ZONES) != 0) return null;
            return a_currentNode.HasRoadNeighbour(next) ? next : null;
        }

        // AI driving step: engine/accelerate flags from the current speed, garage arrival, speed mods and obstacle
        // avoidance; stops the vehicle while its driver is fluxing or on arrival at a garage (which ejects the
        // passengers) and nudges a stalled vehicle that left the road.
        [Restores(VS, "TickNPCDrive")]
        public static void VehicleSystem_TickNPCDrive(VehicleSystem self, ref VehicleC a_vehicleComp, int a_vehicleActorId, float a_timeDelta) {
            if (!a_vehicleComp.InitialPositionSet) {
                self.SetInitPosition(a_vehicleActorId);
                VehicleC.Components.TryGet(a_vehicleActorId, out a_vehicleComp);
            }
            if (MoveableModule.Component.Components.TryGet(a_vehicleActorId, out MoveableModule.Component moveC)) {
                bool accelerate = a_vehicleComp.IsDriving && moveC.Speed > 0f;
                if (a_vehicleComp.Accelerate != accelerate) {
                    a_vehicleComp.Accelerate = accelerate;
                    if (accelerate) a_vehicleComp.IsEngineStarted = true;
                }
            }
            if (!a_vehicleComp.IsDriving && (int)moveC.m_moveType == 0) {
                VehicleC.Components.Commit(a_vehicleComp, true);
                return;
            }
            bool atGarage = self.UpdateVehicleGarageState(ref a_vehicleComp, a_vehicleActorId);
            VehicleC.Components.Commit(a_vehicleComp, true);
            bool detachPassengers = false;
            if (a_vehicleComp.IsDriving) {
                self.UpdateSpeedMods(ref a_vehicleComp, a_timeDelta);
                if (!atGarage) self.UpdateObstacleAvoidance(a_vehicleActorId);
                if (MoveableModule.Component.Components.TryGet(a_vehicleActorId, out moveC)) {
                    if (a_vehicleComp.DriverActorId > 0 && FluxModule.Component.Components.Has(a_vehicleComp.DriverActorId)) {
                        moveC.Speed = 0f;
                        moveC.Commit(true);
                    } else if (atGarage && moveC.Speed > 0f && !self.IsVehicleStrandedOffRoad(a_vehicleActorId)) {
                        moveC.Speed = 0f;
                        MoveableModule.Component.Components.Commit(moveC, true);
                        detachPassengers = true;
                    } else if (moveC.Speed < 1f && self.IsVehicleStrandedOffRoad(a_vehicleActorId)) {
                        moveC.Speed = 1f;
                        MoveableModule.Component.Components.Commit(moveC, true);
                        if (PathingComponent.Components.TryGet(a_vehicleActorId, out PathingComponent pathC) && pathC.TimeStalled > 0f) {
                            pathC.TimeStalled = 0f;
                            PathingComponent.Components.Commit(pathC, true);
                        }
                    }
                }
            }
            VehicleC.__bf_CurrentPathNode(ref a_vehicleComp) = self.GetPathNodeAtPosition(a_vehicleActorId);
            a_vehicleComp.Commit(true);
            if (detachPassengers) VehicleSystem.DetachAllPassengers(a_vehicleComp.ActorId);
        }

        // =====================================================================================
        // VehicleSystem: garages
        // =====================================================================================

        // Claims the reserved garage the vehicle stands on; true while that garage's door is not open/opening.
        [Restores(VS, "UpdateVehicleGarageState")]
        public static bool VehicleSystem_UpdateVehicleGarageState(VehicleSystem self, ref VehicleC a_vehicleComp, int a_vehicleActorId) {
            if (!a_vehicleComp.Source.CanParkInGarage) return false;
            if (!self.IsMyGarageNearby(a_vehicleActorId, out int garageId)) {
                if (a_vehicleComp.GarageId > 0) {
                    a_vehicleComp.GarageId = 0;
                    a_vehicleComp.IsArrivingAtGarage = false;
                }
                return false;
            }
            GarageC garageC = GarageC.Components.Get(garageId);
            if (a_vehicleComp.GarageId == 0 &&
                (garageC.VehicleActorId == 0 || garageC.VehicleActorId == a_vehicleComp.ActorId) &&
                (garageC.ReservedVehicleActorId <= 0 || garageC.ReservedVehicleActorId == a_vehicleComp.ActorId)) {
                a_vehicleComp.IsArrivingAtGarage = true;
                a_vehicleComp.GarageId = garageId;
            }
            int state = (int)garageC.GarageState;
            if ((uint)(state - 3) < 2u) return false;
            return state != 5;
        }

        // The garage reserved for this vehicle, and whether the vehicle stands on its tiles.
        [Restores(VS, "IsMyGarageNearby")]
        public static bool VehicleSystem_IsMyGarageNearby(VehicleSystem self, int a_vehicleId, out int a_garageId) {
            foreach (var pair in GarageC.Components.Actors) {
                if (pair.Value.ReservedVehicleActorId != a_vehicleId) continue;
                a_garageId = pair.Key;
                return self.IsVehicleOnGarageTiles(a_vehicleId, pair.Key);
            }
            a_garageId = -1;
            return false;
        }

        [Restores(VS, "IsVehicleOnGarageTiles")]
        public static bool VehicleSystem_IsVehicleOnGarageTiles(VehicleSystem self, int a_vehicleId, int a_garageId) {
            PosC vehiclePosC = PosC.Components.Get(a_vehicleId);
            PosC garagePosC = PosC.Components.Get(a_garageId);
            LevelPosition vehiclePos = PosC.__f_m_levelPosition(ref vehiclePosC);
            LevelPosition garagePos = PosC.__f_m_levelPosition(ref garagePosC);
            if (LevelPosition.__f_m_level(ref vehiclePos).LevelIndex != LevelPosition.__f_m_level(ref garagePos).LevelIndex) return false;
            int rootId = Actor.GetRootActor(a_garageId);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref garagePos).LevelIndex];
            using (ThreadSafeListPool<int>.Get(out List<int> cells)) {
                SingletonManager<GridManager>.Instance.GetActorCellIndexes(rootId, ref cells);
                foreach (int cellIndex in cells) {
                    if (!grid.TryGetCellAtIndex(cellIndex, out GridCell cell)) continue;
                    if (cell.Actors.Contains(a_vehicleId)) return true;
                }
            }
            return false;
        }

        // Id of the garage whose actor stands in the vehicle's cell (0 if none or the vehicle cannot park).
        [Restores(VS, "GetGarageAt")]
        public static int VehicleSystem_GetGarageAt(VehicleSystem self, int a_vehicleActorId) {
            if (!VehicleC.Components.TryGet(a_vehicleActorId, out VehicleC vehicleC)) return 0;
            if (!vehicleC.Source.CanParkInGarage) return 0;
            PosC posC = PosC.Components.Get(a_vehicleActorId);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            var node = SingletonManager<GridManager>.Instance.GetPathNodeFromLevelPosition(ref levelPos);
            if (node == null) return 0;
            if (!node.Grid.Grid.TryGetCellAtCoord(node.GridCoord, out GridCell cell)) return 0;
            foreach (int actorId in cell.Actors) {
                int rootId = Actor.GetRootActor(actorId);
                if (GarageC.Components.TryGetInChildren(rootId, out GarageC _, out int garageId)) return garageId;
            }
            return 0;
        }

        // Snaps a vehicle onto its path node (or the spot of the garage it stands in), faces it along a connected road
        // (or the garage heading) and resets its headings.
        [Restores(VS, "SetInitPosition")]
        public static void VehicleSystem_SetInitPosition(VehicleSystem self, int a_vehicleActorId) {
            if (!MoveableModule.Component.Components.Has(a_vehicleActorId)) return;
            if (!VehicleC.Components.TryGet(a_vehicleActorId, out VehicleC vehicleC)) return;
            PosC.Components.TryGet(a_vehicleActorId, out PosC posC);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            var node = SingletonManager<GridManager>.Instance.GetPathNodeFromLevelPosition(ref levelPos);
            if (node == null) {
                Core.Debugging.Log.Error(Core.Debugging.LogFilters.Vehicles,
                    string.Format("Vehicle {0} position is invalid {1}", a_vehicleActorId, levelPos));
                return;
            }
            int garageId = self.GetGarageAt(a_vehicleActorId);
            if (garageId >= 1 && GarageC.Components.TryGet(garageId, out GarageC garageC)) {
                LevelPosition garagePos = new LevelPosition(node.LevelPosition);
                garagePos.Set(garageC.GetVehicleWorldPosition());
                PosC.SetPosition(a_vehicleActorId, garagePos, true, false, false);
            } else {
                PosC.SetPosition(a_vehicleActorId, node.LevelPosition, true, false, false);
            }
            if (!vehicleC.InitialRotationSet) {
                vehicleC.InitialRotationSet = true;
                Quaternion rotation = Quaternion.identity;
                if (garageId < 1) {
                    if (self.GetValidRoadPathNodeAtHeading(node, Vector2Int.up, false) != null) rotation = Quaternion.identity;
                    else if (self.GetValidRoadPathNodeAtHeading(node, Vector2Int.down, false) != null) rotation = Quaternion.Euler(0f, 180f, 0f);
                    else if (self.GetValidRoadPathNodeAtHeading(node, Vector2Int.left, false) != null) rotation = Quaternion.Euler(0f, -90f, 0f);
                    else if (self.GetValidRoadPathNodeAtHeading(node, Vector2Int.right, false) != null) rotation = Quaternion.Euler(0f, 90f, 0f);
                } else {
                    GarageC headingGarageC = GarageC.Components.Get(garageId);
                    rotation = headingGarageC.GetHeading();
                }
                RotationModule.Component.SetRotation(a_vehicleActorId, rotation);
            }
            vehicleC.CurrentHeading = new Vector2Int(0, -1);
            vehicleC.NextHeading = new Vector2Int(0, -1);
            vehicleC.InitialPositionSet = true;
            vehicleC.GarageId = self.GetGarageAt(a_vehicleActorId);
            VehicleC.Components.Commit(vehicleC, true);
        }

        // A vehicle that fell below the world (y < -10) is put back on the garage that holds or reserved it.
        [Restores(VS, "FixUpOutOfBoundsVehicles")]
        public static void VehicleSystem_FixUpOutOfBoundsVehicles(VehicleSystem self, ref VehicleC a_vehicleComp, int a_vehicleActorId) {
            if (!PosC.Components.TryGet(a_vehicleActorId, out PosC posC)) return;
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            if (!(levelPos.WorldPosition.y < -10f)) return;
            foreach (var pair in GarageC.Components.Actors) {
                GarageC garageC = pair.Value;
                if (garageC.ReservedVehicleActorId != a_vehicleActorId && garageC.VehicleActorId != a_vehicleActorId) continue;
                if (!PosC.Components.TryGet(garageC.ActorId, out PosC garagePosC)) continue;
                PosC.SetPosition(a_vehicleActorId, PosC.__f_m_levelPosition(ref garagePosC), true, false, false);
                PosC vehiclePosC = PosC.Components.Get(posC.ActorId);
                LevelPosition parkPos = PosC.__f_m_levelPosition(ref vehiclePosC);
                parkPos.Set(garageC.GetVehicleWorldPosition());
                PosC.SetPosition(posC.ActorId, parkPos, true, false, false);
                a_vehicleComp.InitialPositionSet = false;
                a_vehicleComp.InitialRotationSet = false;
                a_vehicleComp.Commit(true);
                VehicleSystem.Instance.SetInitPosition(a_vehicleActorId);
                a_vehicleComp.GarageId = garageC.ActorId;
                a_vehicleComp.Commit(true);
            }
        }

        // Terrain speed modifier of the cell under the vehicle, speed-boost pads in that cell and the boost timer.
        [Restores(VS, "UpdateSpeedMods")]
        public static void VehicleSystem_UpdateSpeedMods(VehicleSystem self, ref VehicleC a_vehicleComp, float a_deltaTime) {
            int vehicleId = a_vehicleComp.ActorId;
            if (!MoveableModule.Component.Components.TryGet(vehicleId, out MoveableModule.Component moveC)) return;
            if (!PosC.Components.TryGet(vehicleId, out PosC posC)) return;
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            bool changed = false;
            Vector3 worldPos = levelPos.WorldPosition;
            Vector2Int coords = new Vector2Int(Mathf.FloorToInt(worldPos.x), Mathf.FloorToInt(worldPos.z));
            if (grid.TryGetCellAtCoord(coords, out GridCell cell)) {
                HashSet<int> actors = cell.Actors;
                Core.Level.TerrainType terrain = cell.Terrain;
                if (a_vehicleComp.TerrainSpeedBoostHandle > 0 && a_vehicleComp.TerrainSpeedBoostCellIndex != cell.Index) {
                    moveC.RemoveSpeedMultiplier(a_vehicleComp.TerrainSpeedBoostHandle);
                    a_vehicleComp.TerrainSpeedBoostCellIndex = 0;
                    a_vehicleComp.TerrainSpeedBoostHandle = 0;
                    changed = true;
                }
                if (terrain.VehicleSpeedMod.Override && a_vehicleComp.TerrainSpeedBoostHandle < 1) {
                    int handle = moveC.AddSpeedMultiplier(Core.Common.OverrideValue<float>.__f_m_value(ref terrain.VehicleSpeedMod));
                    changed = true;
                    a_vehicleComp.TerrainSpeedBoostHandle = handle;
                    a_vehicleComp.TerrainSpeedBoostCellIndex = cell.Index;
                }
                foreach (int actorId in actors) {
                    int rootId = Actor.GetRootActor(actorId);
                    if (!SpeedBoostModule.Component.Components.TryGet(rootId, out SpeedBoostModule.Component boostC)) continue;
                    if (a_vehicleComp.SpeedBoostHandle < 1) {
                        int speedHandle = moveC.AddSpeedMultiplier(boostC.Source.BoostMultiplier);
                        int accelHandle = moveC.AddAccelerationMultiplier(boostC.Source.BoostAcceration);
                        changed = true;
                        a_vehicleComp.SpeedBoostHandle = speedHandle;
                        a_vehicleComp.SpeedBoostTimeRemaining = boostC.Source.BoostTime;
                        a_vehicleComp.SpeedBoostAccelerationHandle = accelHandle;
                    } else {
                        a_vehicleComp.SpeedBoostTimeRemaining = boostC.Source.BoostTime;
                    }
                    break;
                }
            }
            if (a_vehicleComp.SpeedBoostHandle >= 1 && a_vehicleComp.SpeedBoostTimeRemaining > 0f) {
                a_vehicleComp.SpeedBoostTimeRemaining -= a_deltaTime;
                if (!(a_vehicleComp.SpeedBoostTimeRemaining > 0f)) {
                    self.ClearBoost(ref moveC, ref a_vehicleComp);
                    moveC.Commit(true);
                    return;
                }
            }
            if (changed) moveC.Commit(true);
        }

        // Stops an AI vehicle while an obstacle blocks the cell of its next path step and counts the stall time.
        [Restores(VS, "UpdateObstacleAvoidance")]
        public static void VehicleSystem_UpdateObstacleAvoidance(VehicleSystem self, int a_vehicleActorId) {
            if (!MoveableModule.Component.Components.TryGet(a_vehicleActorId, out MoveableModule.Component moveC)) return;
            if (!PathingComponent.Components.TryGet(a_vehicleActorId, out PathingComponent pathC)) return;
            if (!PosC.Components.TryGet(a_vehicleActorId, out PosC posC)) return;
            if (!pathC.IsMoveInProgress && pathC.PathFinding) return;
            Vector3 target = pathC.CurrentStep_To.WorldPosition;
            LevelPosition vehiclePos = PosC.__f_m_levelPosition(ref posC);
            Vector3 current = vehiclePos.WorldPosition;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref pathC.CurrentStep_To).LevelIndex];
            if (grid == null) return;
            Vector2Int targetCoords = new Vector2Int(Mathf.FloorToInt(target.x), Mathf.FloorToInt(target.z));
            if (targetCoords.x < 0 || targetCoords.x >= grid.Width || targetCoords.y < 0 || targetCoords.y >= grid.Height) return;
            int cx = Mathf.FloorToInt(current.x);
            int cy = Mathf.FloorToInt(current.z);
            cx = cx < 0 ? 0 : (cx > grid.Width - 1 ? grid.Width - 1 : cx);
            cy = cy < 0 ? 0 : (cy > grid.Height - 1 ? grid.Height - 1 : cy);
            moveC.Speed = 1f;
            if (cx != targetCoords.x || cy != targetCoords.y) {
                if (self.UpdateVehicleObstacleInfo(a_vehicleActorId, grid, targetCoords) > 0) {
                    moveC.Speed = 0f;
                    pathC.TimeStalled = pathC.TimeStalled + Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
                    PathingComponent.Components.Commit(pathC, true);
                } else if (pathC.TimeStalled > 0f) {
                    pathC.TimeStalled = 0f;
                    PathingComponent.Components.Commit(pathC, true);
                }
            }
            MoveableModule.Component.Components.Commit(moveC, true);
        }

        // Counts (and records via AddObstacle) the obstacles in the cell a vehicle drives into: actors other than the
        // vehicle and its driver whose ObstacleModule collides with vehicles and, for custom footprints, whose
        // footprint covers that cell.
        [Restores(VS, "UpdateVehicleObstacleInfo")]
        public static int VehicleSystem_UpdateVehicleObstacleInfo(VehicleSystem self, int a_vehicleActorId, GridManager.Grid a_grid, Vector2Int a_vehiclePos) {
            int count = 0;
            VehicleC.Components.TryGet(a_vehicleActorId, out VehicleC vehicleC);
            if (!a_grid.TryGetCellAtCoord(a_vehiclePos, out GridCell cell)) return 0;
            foreach (int actorId in cell.Actors) {
                if (actorId == a_vehicleActorId || actorId == vehicleC.DriverActorId) continue;
                int rootId = Actor.GetRootActor(actorId);
                if (rootId == a_vehicleActorId || rootId == vehicleC.DriverActorId) continue;
                if (!ObstacleModule.Component.Components.TryGet(rootId, out ObstacleModule.Component obstacleC)) continue;
                if ((ObstacleModule.__f_m_collidesWith(obstacleC.Source) & ObstacleModule.CollisionType.VECHICLES) == 0) continue;
                if (obstacleC.Source.BlockCustomFootprint) {
                    PosC posC = PosC.Components.Get(rootId);
                    FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(rootId);
                    LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
                    SingletonManager<GridManager>.Instance.TryGetCellForWorldPosition(a_grid, levelPos.WorldPosition, out GridCell originCell);
                    Vector2Int origin = originCell.Coordinates;
                    int rotation = footprintC.LocalRotation;
                    bool covered = false;
                    foreach (Vector2Int coord in obstacleC.Source.Footprint) {
                        Vector2Int c = coord;
                        if (rotation != 0) c = FootprintModule.Component.RotateCoordAround(c, rotation, Vector2Int.zero);
                        if (c.x + origin.x == a_vehiclePos.x && c.y + origin.y == a_vehiclePos.y) { covered = true; break; }
                    }
                    if (!covered) continue;
                }
                self.AddObstacle(obstacleC.ActorId, a_grid, a_vehiclePos);
                count++;
            }
            return count;
        }

        // Records an obstacle in a cell (moving the record and releasing the old node when it changed cell) and
        // accumulates how long it has been an obstacle.
        [Restores(VS, "AddObstacle")]
        public static void VehicleSystem_AddObstacle(VehicleSystem self, int a_obstacleId, GridManager.Grid a_grid, Vector2Int a_coords) {
            int frame = Core.Sim.SimThreadSafeVars.FrameCount;
            var obstacles = VehicleSystem.__f_m_obstacles(self);
            bool reset = true;
            if (obstacles.TryGetValue(a_obstacleId, out VehicleSystem.ObstacleInfo info)) {
                if (info.Grid == a_grid && info.Coords == a_coords) {
                    reset = false;
                } else {
                    var node = info.Grid.PathGrid.GetNode(info.Coords);
                    if (node != null) node.RemoveObstacle(info.ObstacleId);
                }
            }
            if (reset) {
                info.ObstacleId = a_obstacleId;
                info.Grid = a_grid;
                info.Coords = a_coords;
                info.TimeAsObstacle = 0f;
            }
            info.Frame = frame;
            info.TimeAsObstacle = info.TimeAsObstacle + Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
            obstacles[a_obstacleId] = info;
        }

        // Obstacles not refreshed this frame are dropped once they left their cell (or lost their position); those that
        // stayed long enough block their path node. Dropped records release their node.
        [Restores(VS, "UpdateObstacles")]
        public static void VehicleSystem_UpdateObstacles(VehicleSystem self) {
            int frame = Core.Sim.SimThreadSafeVars.FrameCount;
            var obstacles = VehicleSystem.__f_m_obstacles(self);
            var toDelete = VehicleSystem.__f_m_obstaclesToDeleteScratch(self);
            foreach (var pair in obstacles) {
                VehicleSystem.ObstacleInfo info = pair.Value;
                if (info.Frame < frame) {
                    if (PosC.Components.TryGet(info.ObstacleId, out PosC posC)) {
                        LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
                        GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
                        if (grid == null) continue;
                        Vector3 worldPos = levelPos.WorldPosition;
                        int x = Mathf.FloorToInt(worldPos.x);
                        int y = Mathf.FloorToInt(worldPos.z);
                        x = x < 0 ? 0 : (x > grid.Width - 1 ? grid.Width - 1 : x);
                        y = y < 0 ? 0 : (y > grid.Height - 1 ? grid.Height - 1 : y);
                        if (x == info.Coords.x && y == info.Coords.y) continue;
                    }
                    toDelete.Add(info);
                    continue;
                }
                if (info.TimeAsObstacle > VehicleSystem.__f_ObstacleTimeUntilUpdatePath()) {
                    var node = info.Grid.PathGrid.GetNode(info.Coords);
                    if (node != null) node.AddObstacle(info.ObstacleId);
                }
            }
            foreach (VehicleSystem.ObstacleInfo info in toDelete) {
                var pathGrid = info.Grid.PathGrid;
                if (info.Coords.x >= 0 && info.Coords.x < pathGrid.Width && info.Coords.y >= 0 && info.Coords.y < pathGrid.Height) {
                    var node = Core.Grids.Pathing.PathGrid.__f_m_nodes(pathGrid)[info.Coords.y * pathGrid.Width + info.Coords.x];
                    if (node != null) node.RemoveObstacle(info.ObstacleId);
                }
                obstacles.Remove(info.ObstacleId);
            }
            toDelete.Clear();
        }

        // =====================================================================================
        // VehicleSystem: hits (small queries)
        // =====================================================================================

        // A hit target is done once it neither plays the fall / fall-exit events nor has a flux running.
        [Restores(VS, "IsHitFinished")]
        public static bool VehicleSystem_IsHitFinished(VehicleSystem self, int a_actorId) {
            if (!ActorEventModule.Component.Components.TryGet(a_actorId, out ActorEventModule.Component eventC)) return true;
            var logicVars = Core.Data.GlobalVariableManager.Get<Core.GameLogic.GlobalVars_Logic>();
            if (eventC.HasEvent(logicVars.FallAnim)) return false;
            if (eventC.HasEvent(logicVars.FallExitAnim)) return false;
            return !FluxModule.Component.Components.Has(a_actorId);
        }

        [Restores(VS, "HasActiveHitInProgress")]
        public static bool VehicleSystem_HasActiveHitInProgress(VehicleSystem self, int a_actorId) =>
            VehicleSystem.__f_m_activeClientSideHits(self).ContainsKey(a_actorId);

        [Restores(VS, "ClearVehicleHit")]
        public static void VehicleSystem_ClearVehicleHit(VehicleSystem self, int a_actorId) {
            VehicleSystem.__f_m_activeClientSideHits(self).Remove(a_actorId);
            VehicleSystem.__f_m_activeClientSideHitsWaitingForServerAck(self).Remove(a_actorId);
        }

        [Restores(VS, "AddClientVehicleHitComplete")]
        public static void VehicleSystem_AddClientVehicleHitComplete(VehicleSystem self, int a_actorId, int a_sourceId) =>
            VehicleSystem.__f_m_sendVehicleHitAckWhenComplete(self)[a_actorId] = a_sourceId;

        // Client: once a hit target has finished its fall, acknowledge the hit to the host (once).
        [Restores(VS, "UpdateHitsOnClient")]
        public static void VehicleSystem_UpdateHitsOnClient(VehicleSystem self) {
            foreach (var pair in VehicleSystem.__f_m_activeClientSideHits(self)) {
                var waiting = VehicleSystem.__f_m_activeClientSideHitsWaitingForServerAck(self);
                if (waiting.Contains(pair.Key)) continue;
                if (!self.IsHitFinished(pair.Key)) continue;
                var msg = new Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ClientAck();
                msg.TargetId = pair.Key;
                msg.SourceId = pair.Value;
                Core.Networking.Messages.INetworkMessage.SendToServer((NetworkMessage.MessageType)0x50, msg, false, -1);
                VehicleSystem.__f_m_activeClientSideHitsWaitingForServerAck(self).Add(pair.Key);
            }
        }

        // Host of an online game: the interpolated snapshot of a vehicle driven by a remote player (synced to that
        // player's connection clock); otherwise the vehicle's world position.
        [Restores(VS, "GetLatestSnapshotPosition")]
        public static Vector3 VehicleSystem_GetLatestSnapshotPosition(int a_actorId) {
            if (Core.Networking.NetworkState.IsOnlineCoopHost && VehicleC.Components.TryGet(a_actorId, out VehicleC vehicleC) && vehicleC.DriverActorId > 0) {
                var connection = SingletonManager<Core.Networking.ServerManager>.Instance.GetConnectionInfo(vehicleC.DriverActorId);
                if (connection != null) {
                    Interpolator interpolator = SingletonManager<Core.Networking.ServerManager>.Instance.m_interpolator;
                    interpolator.RemoteTime = connection.RemoteTime;
                    interpolator.StartingLocalTime = connection.StartingLocalTime;
                    interpolator.StartingRemoteTime = connection.StartingRemoteTime;
                    return SingletonManager<Core.Networking.ServerManager>.Instance.m_interpolator.GetLatestSnapshotPosition(a_actorId);
                }
            }
            PosC posC = PosC.Components.Get(a_actorId);
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            return levelPos.WorldPosition;
        }

        // =====================================================================================
        // Leaves outside the area (VehicleModule.Component), needed by AttachDriver / DetachDriver
        // =====================================================================================
        const string VMC = "Core.Actors.Modules.VehicleModule/Component";

        [Restores(VMC, "CanAttachDriver")]
        public static bool VehicleComponent_CanAttachDriver(ref VehicleC self, int a_actorId) {
            if (VehicleModule.__f_m_allowedToDrive(self.Source) == null) return false;
            if (self.ReservedById > 0 && a_actorId != self.ReservedById) return false;
            return VehicleModule.__f_m_allowedToDrive(self.Source).CheckPermissions(a_actorId);
        }

        // Driver seated: flags, then for a local player the vehicle's story and its discovery entry.
        [Restores(VMC, "AttachDriver")]
        public static void VehicleComponent_AttachDriver(ref VehicleC self, int a_driverActorId) {
            Actor actor = null;
            if (!self.CanAttachDriver(a_driverActorId)) return;
            self.DriverActorId = a_driverActorId;
            self.HasBeenDriven = true;
            self.IsDriving = true;
            if (a_driverActorId < 1 || a_driverActorId > 4) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.ActorId, out actor)) return;
            Core.Story.StoryProviderModule.TryExecuteStory(self.ActorId, a_driverActorId);
            Core.GameData.Data.GameData_Inventory_GenericCollection.Instance.Discover(a_driverActorId, Actor.__f_m_actorType(actor), false);
        }

        [Restores(VMC, "DetachDriver")]
        public static void VehicleComponent_DetachDriver(ref VehicleC self) {
            self.DriverActorId = 0;
            self.IsDriving = false;
            self.Accelerate = false;
        }

        [Restores(VMC, "GetAttachTag")]
        public static Core.Common.Tag VehicleComponent_GetAttachTag(ref VehicleC self, int a_actorId) {
            if (a_actorId == self.DriverActorId) return self.Source.VehicleAttachTag;
            if (self.PassengersActorInfo.TryGetValue(a_actorId, out VehicleModule.PassengerInfo info)) return info.VehicleAttachTag;
            return null;
        }

        // Counts down every vehicle's trick cooldown and ends the trick when it runs out.
        [Restores(VS, "UpdateTricks")]
        public static void VehicleSystem_UpdateTricks(VehicleSystem self, float a_deltaTime) {
            self.Data.ActorCache.Clear();
            VehicleC.Components.GetActors(self.Data.ActorCache);
            foreach (int vehicleId in self.Data.ActorCache) {
                if (!VehicleC.Components.TryGet(vehicleId, out VehicleC vehicleC) || !(vehicleC.TrickCooldownTimer > 0f)) continue;
                vehicleC.TrickCooldownTimer -= a_deltaTime;
                vehicleC.Commit(true);
                if (vehicleC.TrickCooldownTimer <= 0f) VehicleC.EndTrick(vehicleId);
            }
        }

        // Pops the vehicle-hit action map from every actor that has finished its hit fall.
        [Restores(VS, "UpdateVehicleHitTargetActionMaps")]
        public static void VehicleSystem_UpdateVehicleHitTargetActionMaps(VehicleSystem self) {
            var logicVars = Core.Data.GlobalVariableManager.Get<Core.GameLogic.GlobalVars_Logic>();
            using (ThreadSafeListPool<int>.Get(out List<int> finished)) {
                foreach (var pair in ActionMapModule.Component.Components.Actors) {
                    ActionMapModule.Component actionMapC = pair.Value;
                    if (!actionMapC.HasMap(logicVars.VehicleHitTargetActionMap)) continue;
                    if (ActorEventModule.Component.Components.TryGet(pair.Key, out ActorEventModule.Component eventC)) {
                        if (eventC.HasEvent(logicVars.FallAnim)) continue;
                        if (eventC.HasEvent(logicVars.FallExitAnim)) continue;
                    }
                    finished.Add(pair.Key);
                }
                foreach (int actorId in finished) {
                    if (!ActionMapModule.Component.Components.TryGet(actorId, out ActionMapModule.Component actionMapC)) continue;
                    actionMapC.PopMap(logicVars.VehicleHitTargetActionMap);
                    actionMapC.Commit(true);
                    if (Core.Networking.NetworkState.IsOnlineCoopClient && SingletonManager<Core.Player.PlayerManager>.Instance.IsLocalPlayer(actorId))
                        SingletonManager<Core.Networking.ClientNetworking>.Instance.EndSyncActorUpdate(actorId);
                }
            }
        }

        // Host: once a deferred hit target has finished (and no hit on it is still pending), send the final position
        // back to the client that caused the hit.
        [Restores(VS, "SendAckWhenDeferredHitComplete")]
        public static void VehicleSystem_SendAckWhenDeferredHitComplete(VehicleSystem self) {
            using (ThreadSafeListPool<int>.Get(out List<int> sent)) {
                foreach (var pair in VehicleSystem.__f_m_sendVehicleHitAckWhenComplete(self)) {
                    if (VehicleSystem.__f_m_waitForHitOnHostToBegin(self).ContainsKey(pair.Key)) continue;
                    if (!self.IsHitFinished(pair.Key)) continue;
                    PosC posC = PosC.Components.Get(pair.Key);
                    var msg = new Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ServerAck();
                    msg.TargetId = pair.Key;
                    msg.TargetPos = PosC.__f_m_levelPosition(ref posC);
                    Core.Networking.Messages.INetworkMessage.Send(pair.Value, (NetworkMessage.MessageType)0x51, msg, true);
                    sent.Add(pair.Key);
                }
                foreach (int actorId in sent) VehicleSystem.__f_m_sendVehicleHitAckWhenComplete(self).Remove(actorId);
            }
        }

        // Host: applies hits reported by clients once the host clock has caught up with the client's report time
        // (minus the interpolation delay); hits whose source or target vanished are dropped.
        [Restores(VS, "ProcessDeferredHit")]
        public static void VehicleSystem_ProcessDeferredHit(VehicleSystem self) {
            using (ThreadSafeListPool<int>.Get(out List<int> done)) {
                foreach (VehicleSystem.HitInfo hit in VehicleSystem.__f_m_waitForHitOnHostToBegin(self).Values) {
                    if (!SingletonManager<ActorManager>.Instance.HasActor(hit.SourceDriverId, true)) { done.Add(hit.TargetId); continue; }
                    if (!SingletonManager<ActorManager>.Instance.HasActor(hit.TargetId, true)) { done.Add(hit.TargetId); continue; }
                    var connection = SingletonManager<Core.Networking.ServerManager>.Instance.GetConnectionInfo(hit.SourceDriverId);
                    float remoteElapsed = hit.RemoteTime - connection.StartingRemoteTime;
                    if (remoteElapsed <= Core.Sim.SimThreadSafeVars.UnscaledTime - connection.StartingLocalTime - Interpolator.__f_s_interpDelay()) {
                        if (VehicleSystem.IsValidHitTarget(hit.SourceId, hit.TargetId, false))
                            self.HitActor(hit.SourceDriverId, hit.TargetId, hit.HitPos);
                        done.Add(hit.TargetId);
                    }
                }
                foreach (int targetId in done) VehicleSystem.__f_m_waitForHitOnHostToBegin(self).Remove(targetId);
            }
        }

        // Player driving step: drift achievement, speed gate, steering from the vehicle's Movement input (forced
        // forward while arriving at a garage, backward out of a garage in state 3), speed mods, engine/accelerate flags
        // for local players, garage state and host-side hits.
        [Restores(VS, "TickPlayerDrive")]
        public static void VehicleSystem_TickPlayerDrive(VehicleSystem self, ref VehicleC a_vehicleComp, int a_vehicleActorId, float a_timeDelta) {
            if (!MoveableModule.Component.Components.TryGet(a_vehicleActorId, out MoveableModule.Component moveC)) return;
            if (!a_vehicleComp.IsDriving && (int)moveC.m_moveType == 0) return;
            if (a_vehicleComp.IsDriving && a_vehicleComp.DriverActorId > 0 && a_vehicleComp.DriverActorId < 5) {
                var achievements = Core.Data.GlobalVariableManager.Get<GlobalVars_Achievements>();
                VehicleSystem.TrySendAchievement(achievements.DriftTime, a_vehicleComp.DriverActorId,
                    VehicleSystem.__f_s_previousDriftValue(), (int)moveC.DriftingTime);
            }
            moveC.Speed = a_vehicleComp.IsDriving ? 1f : 0f;
            if (a_vehicleComp.DriverActorId > 0 && FluxModule.Component.Components.Has(a_vehicleComp.DriverActorId)) moveC.Speed = 0f;
            float headingX = a_vehicleComp.Movement.x;
            float headingZ = a_vehicleComp.Movement.y;
            if (a_vehicleComp.IsArrivingAtGarage) {
                headingX = 0f;
                headingZ = 1f;
            } else if (a_vehicleComp.GarageId > 0 && a_vehicleComp.IsDriving) {
                GarageC garageC = GarageC.Components.Get(a_vehicleComp.GarageId);
                if ((int)garageC.GarageState == 3) {
                    headingX = 0f;
                    headingZ = -1f;
                }
            }
            if (a_vehicleComp.DriverActorId < 1) moveC.ClearMovement();
            else moveC.SetHeadingCollidable(new Vector3(headingX, 0f, headingZ));
            MoveableModule.Component.Components.Commit(moveC, true);
            self.UpdateSpeedMods(ref a_vehicleComp, a_timeDelta);
            if (SingletonManager<Core.Player.PlayerManager>.Instance.IsLocalPlayer(a_vehicleComp.DriverActorId)) {
                Vector3 input = MoveableModule.Component.__f_m_moveInput(ref moveC);
                bool accelerate = input.y * input.y + input.x * input.x + input.z * input.z > 0f;
                if (a_vehicleComp.Accelerate != accelerate) {
                    a_vehicleComp.Accelerate = accelerate;
                    if (accelerate) a_vehicleComp.IsEngineStarted = true;
                }
            }
            self.UpdateVehicleGarageState(ref a_vehicleComp, a_vehicleActorId);
            self.UpdateHitsOnHost(ref a_vehicleComp);
            VehicleC.Components.Commit(a_vehicleComp, true);
        }

        // The vehicle held (or reserved) by the garage a_actorId belongs to, if it stands on the garage tiles
        // (a_includeDriveway) or anywhere on the garage footprint; -1 otherwise.
        [Restores(VS, "GetVehicleAtGarageOrDriveway")]
        public static int VehicleSystem_GetVehicleAtGarageOrDriveway(VehicleSystem self, int a_actorId, bool a_includeDriveway) {
            if (!GarageC.Components.TryGetInChildren(a_actorId, out GarageC garageC, out int _)) return -1;
            int vehicleId = garageC.VehicleActorId;
            if (vehicleId <= 0) {
                vehicleId = garageC.ReservedVehicleActorId;
                if (vehicleId <= 0) return -1;
            }
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)) return -1;
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return -1;
            if (a_includeDriveway) return self.IsVehicleOnGarageTiles(vehicleId, a_actorId) ? vehicleId : -1;
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> footprint)) {
                footprint.AddRange(footprintC.Footprint);
                using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                    SingletonManager<GridManager>.Instance.GetActorsAtFootprint(PosC.__f_m_levelPosition(ref posC), footprint, ref actors);
                    foreach (int actorId in actors) {
                        if (actorId == vehicleId) return vehicleId;
                    }
                }
            }
            return -1;
        }

        // Whether a vehicle driven by a_srcActorId may knock a_targetId over: a live player or non-story agent tagged
        // CanBeHitByVehicles, not related to the source, interruptible, not fluxing / falling / seated (a_checkDriver),
        // not under the hit action map or a map that disables vehicle hits, able to act, and not standing on terrain
        // that ignores hits.
        [Restores(VS, "IsValidHitTarget")]
        public static bool VehicleSystem_IsValidHitTarget(int a_srcActorId, int a_targetId, bool a_checkDriver) {
            var actorManager = SingletonManager<ActorManager>.Instance;
            if (a_targetId <= 0) return false;
            if (!actorManager.m_actors.ContainsKey(a_targetId)) return false;
            if (actorManager.m_actorsToDestroy.Contains(a_targetId)) return false;
            if (!Core.Actors.Components.ActorComponent.Components.TryGet(a_targetId, out Core.Actors.Components.ActorComponent actorC)) return false;
            if (actorC.IsDestroyed) return false;
            ActorType actorType = SingletonManager<ActorManager>.Instance.GetActorType(a_targetId);
            bool tagged = false;
            foreach (var tag in actorType.m_tags) {
                if ((int)tag == 0x11) { tagged = true; break; }
            }
            if (!tagged) return false;
            if (actorType is Core.Actors.Types.StoryAgentActorType) return false;
            if (!(actorType is Core.Actors.Types.PlayerActorType) && !(actorType is Core.Actors.Types.AgentActorType)) return false;
            if (a_srcActorId == a_targetId) return false;
            if (Actor.GetRootActor(a_srcActorId) == Actor.GetRootActor(a_targetId)) return false;
            if (FluxModule.Component.Components.Has(a_targetId)) return false;
            if (!LogicSystem.CanInterrupt(a_targetId)) return false;
            if (!ActorEventModule.Component.Components.TryGet(a_targetId, out ActorEventModule.Component eventC)) return false;
            if (a_checkDriver && DriverC.Components.TryGet(a_targetId, out DriverC driverC)) {
                if (DriverC.__f_m_isDriving(ref driverC)) return false;
                if (DriverC.__f_m_isPassenger(ref driverC)) return false;
            }
            var logicVars = Core.Data.GlobalVariableManager.Get<Core.GameLogic.GlobalVars_Logic>();
            if (eventC.HasEvent(logicVars.FallAnim)) return false;
            if (eventC.HasEvent(logicVars.FallExitAnim)) return false;
            if (ActionMapModule.Component.Components.TryGet(a_targetId, out ActionMapModule.Component actionMapC)) {
                var activeMap = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC).Map;
                if (activeMap == logicVars.VehicleHitTargetActionMap) return false;
                if (activeMap != null && activeMap.DisableVehicleHit) return false;
            }
            if (!DisabledActors.CanProcessActions(a_targetId, false)) return false;
            if (PosC.Components.TryGet(a_targetId, out PosC posC)) {
                LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
                if (grid == null) return false;
                Vector3 worldPos = levelPos.WorldPosition;
                if (grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(worldPos.x), Mathf.FloorToInt(worldPos.z)), out GridCell cell) &&
                    cell.Terrain.IgnoreHitIfStandingOn) return false;
            }
            return true;
        }
    }
}
