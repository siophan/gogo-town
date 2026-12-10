using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Schedules;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Data;
using Core.Items;
using Core.Calendar;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using UnityEngine;
using GarageState = Core.Actors.Modules.GarageModule.GarageState;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.GarageSystem (Ghidra pseudocode 0x180c13090..0x180c14a00, objdis for the component copies).
    // The garage door is a small state machine on GarageModule.Component:
    // NONE -> (InitGarage) CLOSED -> OPENING_START -> OPENING -> OPEN -> CLOSING_START -> CLOSING -> CLOSED.
    public static class P4SimC {
        const string G = "Core.Sim.Systems.GarageSystem";

        static List<int> Scratch(GarageSystem self) => SimSystem<GarageSystem.IData>.__f_m_instanceData(self).GarageVehiclesScratch;

        static float LastDeltaMinutes(GarageSystem self) =>
            TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes;

        [Restores(G, "TickGarages")]
        public static void TickGarages(GarageSystem self) {
            self.Data.ActorCache.Clear();
            GarageModule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int garageId in self.Data.ActorCache) self.TickGarage(garageId);
        }

        [Restores(G, "TickGarage")]
        public static void TickGarage(GarageSystem self, int a_garageActorId) {
            if (VehicleSystem.Instance.IsVehicleMovingInBuildMode(a_garageActorId)) return;
            GarageModule.Component.Components.TryGet(a_garageActorId, out GarageModule.Component garage);
            switch (garage.GarageState) {
                case GarageState.NONE:
                    self.InitGarage(a_garageActorId);
                    return;

                case GarageState.OPENING_START:
                    if (garage.VehicleActorId > 0) {
                        RotationModule.Component rotC = RotationModule.Component.Components.Get(garage.VehicleActorId);
                        rotC.Rotation = garage.GetHeading();
                        RotationModule.Component.Components.Commit(rotC, true);
                        VehicleModule.Component.Components.Get(garage.VehicleActorId); // result unused natively
                        VehicleSystem.Instance.SetInitPosition(garage.VehicleActorId);
                    }
                    garage.GarageState = GarageState.OPENING;
                    break;

                case GarageState.OPENING: {
                    int nearId = self.GetVehicleNearGarage(a_garageActorId);
                    if (nearId > 0) {
                        VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(nearId);
                        if (vehicleC.DriverActorId == 0) {
                            garage.VehicleActorId = nearId;
                            garage.GarageState = GarageState.CLOSING_START;
                            break;
                        }
                    }
                    float door = garage.DoorOpenPercentage;
                    if (!(1f > door)) return;
                    door = Mathf.Max(0f, LastDeltaMinutes(self)) / garage.Source.GarageDoorTime + door;
                    garage.DoorOpenPercentage = door;
                    if (!(door < 1f)) {
                        garage.GarageState = GarageState.OPEN;
                        garage.DoorOpenPercentage = 1f;
                    }
                    break;
                }

                case GarageState.OPEN: {
                    int nearId = self.GetVehicleNearGarage(a_garageActorId);
                    if (nearId != 0) {
                        int insideId = self.GetVehicleInsideGarage(a_garageActorId);
                        VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(nearId);
                        if (!(insideId > 0 && vehicleC.IsArrivingAtGarage)) {
                            if (vehicleC.DriverActorId != 0) return;
                        }
                    }
                    garage.VehicleActorId = nearId;
                    garage.GarageState = GarageState.CLOSING_START;
                    break;
                }

                case GarageState.CLOSING_START:
                    garage.GarageState = GarageState.CLOSING;
                    break;

                case GarageState.CLOSING: {
                    float door = garage.DoorOpenPercentage - Mathf.Max(0f, LastDeltaMinutes(self)) / garage.Source.GarageDoorTime;
                    garage.DoorOpenPercentage = door;
                    if (0f < door) break;
                    int parkedId = self.DetachDriverAtGarage(a_garageActorId, garage.VehicleActorId);
                    garage.VehicleActorId = parkedId;
                    if (parkedId > 0) {
                        VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(parkedId);
                        vehicleC.IsArrivingAtGarage = false;
                        VehicleModule.Component.Components.Commit(vehicleC, true);
                    }
                    garage.GarageState = GarageState.CLOSED;
                    garage.DoorOpenPercentage = 0f;
                    break;
                }

                case GarageState.CLOSED: {
                    int insideId = self.GetVehicleInsideGarage(a_garageActorId);
                    if (insideId > 0) {
                        VehicleModule.Component insideC = VehicleModule.Component.Components.Get(insideId);
                        if (insideC.DriverActorId > 0 && garage.ReservedVehicleActorId > 0 && garage.ReservedVehicleActorId != insideC.ActorId) {
                            VehicleModule.Component.Components.Commit(insideC, true);
                            garage.GarageState = GarageState.OPENING_START;
                            garage.DoorOpenPercentage = 0f;
                            GarageModule.Component.Components.Commit(garage, true);
                        }
                    }
                    int nearId = self.GetVehicleNearGarage(a_garageActorId);
                    if (nearId <= 0) return;
                    VehicleModule.Component nearC = VehicleModule.Component.Components.Get(nearId);
                    if (nearC.DriverActorId <= 0) return;
                    if (garage.ReservedVehicleActorId > 0 && garage.ReservedVehicleActorId != nearC.ActorId) return;
                    VehicleModule.Component.Components.Commit(nearC, true);
                    garage.GarageState = GarageState.OPENING_START;
                    garage.DoorOpenPercentage = 0f;
                    break;
                }

                default:
                    return;
            }
            GarageModule.Component.Components.Commit(garage, true);
        }

        // The vehicle standing on the path node one cell "above" (+y) the garage's own node.
        [Restores(G, "GetVehicleInsideGarage")]
        public static int GetVehicleInsideGarage(GarageSystem self, int a_garageActorId) {
            PositionModule.Component.Components.TryGet(a_garageActorId, out PositionModule.Component posC);
            LevelPosition pos = PositionModule.Component.__f_m_levelPosition(ref posC);
            PathNode node = GridManager.Instance.GetPathNodeFromLevelPosition(ref pos);
            if (node == null) return 0;
            PathNode inside = node.Grid.GetNode(node.GridCoord.x, node.GridCoord.y + 1); // approx: inlined PathGrid.GetNode
            if (inside == null) return 0;
            Scratch(self).Clear();
            GridManager.Instance.GetActorsAtPathNode(inside, Scratch(self), typeof(VehicleModule.Component));
            if (Scratch(self).Count < 1) return 0;
            return Scratch(self)[0];
        }

        // A parkable vehicle on the garage footprint, else on the node one cell "below" (-y) the garage.
        [Restores(G, "GetVehicleNearGarage")]
        public static int GetVehicleNearGarage(GarageSystem self, int a_garageActorId) {
            PositionModule.Component.Components.TryGet(a_garageActorId, out PositionModule.Component posC);
            LevelPosition pos = PositionModule.Component.__f_m_levelPosition(ref posC);
            PathNode node = GridManager.Instance.GetPathNodeFromLevelPosition(ref pos);
            if (node == null) return 0;
            Scratch(self).Clear();
            FootprintModule.Component.Components.TryGet(a_garageActorId, out FootprintModule.Component footC);
            GridManager.Instance.GetActorsAtFootprint(PositionModule.Component.__f_m_levelPosition(ref posC), footC.Footprint, Scratch(self), typeof(VehicleModule.Component));
            if (Scratch(self).Count == 0) {
                PathNode outside = node.Grid.GetNode(node.GridCoord.x, node.GridCoord.y - 1); // approx: inlined PathGrid.GetNode
                if (outside != null) GridManager.Instance.GetActorsAtPathNode(outside, Scratch(self), typeof(VehicleModule.Component));
            }
            if (Scratch(self).Count < 1) return 0;
            int vehicleId = Scratch(self)[0];
            VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(vehicleId);
            if (!vehicleC.Source.CanParkInGarage) vehicleId = 0;
            return vehicleId;
        }

        // Returns the vehicle left on the garage footprint (0 = none / not the expected one); a vehicle that is
        // still being driven gets its driver detached.
        [Restores(G, "DetachDriverAtGarage")]
        public static int DetachDriverAtGarage(GarageSystem self, int a_garageActorId, int a_currentId) {
            PositionModule.Component.Components.TryGet(a_garageActorId, out PositionModule.Component posC);
            LevelPosition pos = PositionModule.Component.__f_m_levelPosition(ref posC);
            PathNode node = GridManager.Instance.GetPathNodeFromLevelPosition(ref pos);
            if (node == null) return 0;
            FootprintModule.Component.Components.TryGet(a_garageActorId, out FootprintModule.Component footC);
            Scratch(self).Clear();
            GridManager.Instance.GetActorsAtFootprint(PositionModule.Component.__f_m_levelPosition(ref posC), footC.Footprint, Scratch(self), typeof(VehicleModule.Component));
            if (Scratch(self).Count < 1) return 0;
            int vehicleId = Scratch(self)[0];
            VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(vehicleId);
            if (!vehicleC.IsDriving) {
                if (a_currentId != vehicleId) vehicleId = 0;
            } else {
                VehicleSystem.DetachDriver(vehicleC.DriverActorId, false, false, true);
            }
            return vehicleId;
        }

        [Restores(G, "InitGarage")]
        public static void InitGarage(GarageSystem self, int a_garageActorId) {
            GarageModule.Component.Components.TryGet(a_garageActorId, out GarageModule.Component garage);
            PositionModule.Component.Components.TryGet(a_garageActorId, out PositionModule.Component posC);
            FootprintModule.Component.Components.TryGet(a_garageActorId, out FootprintModule.Component footC);
            Scratch(self).Clear();
            List<Vector2Int> footprint = footC.Footprint; // approx: inlined FootprintModule.Component.get_Footprint
            if (GridManager.Instance.GetActorsAtFootprint(PositionModule.Component.__f_m_levelPosition(ref posC), footprint, Scratch(self), typeof(VehicleModule.Component))
                && Scratch(self).Count > 0) {
                VehicleModule.Component vehicleC = VehicleModule.Component.Components.Get(Scratch(self)[0]);
                garage.VehicleActorId = vehicleC.ActorId;
                if (vehicleC.Source.ReserveGarage) garage.ReservedVehicleActorId = vehicleC.ActorId;
            }
            garage.GarageState = GarageState.CLOSED;
            GarageModule.Component.Components.Commit(garage, true);
        }

        // ---------------------------------------------------------------- GarbageSystem (0x180c15170)

        // Loose items (no parent) count down MinutesUntilDecompose against the local calendar minute and are
        // replaced by their garbage actor when it runs out; items picked up again get their timer reset.
        [Restores("Core.Sim.Systems.GarbageSystem", "TickInternal")]
        public static void GarbageSystem_TickInternal(GarbageSystem self) {
            self.Data.ActorCache.Clear();
            ItemModule.Component.Components.GetActors(self.Data.ActorCache);
            if (!GlobalVariableManager.TryGet<GlobalVars_Items>(out GlobalVars_Items itemVars))
                throw new Exception("Unable to load GlobalVars_Items");
            CalendarTime now = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime);
            int minute = (int)Math.Floor(now.TotalTimeInSeconds / (double)CalendarManager.Instance.m_data.SecondsPerMinute);
            for (int i = self.Data.ActorCache.Count - 1; i >= 0; i--) {
                int actorId = self.Data.ActorCache[i];
                ItemModule.Component item = ItemModule.Component.Components.Get(actorId);
                if (!item.Source.Decompose) continue;
                if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (Actor.__f_m_parentId(actor) < 1) {
                    if (item.MinutesUntilDecompose > 0 && item.LastMinute < minute) {
                        if (item.LastMinute > 0) item.MinutesUntilDecompose = item.MinutesUntilDecompose - minute + item.LastMinute;
                        item.LastMinute = minute;
                        ItemModule.Component.Components.Commit(item, true);
                        if (item.MinutesUntilDecompose < 1) {
                            if (!PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component posC)) return;
                            ActorManager.Instance.DestroyActor(actorId, false);
                            GarbageItemActorType garbageType = item.Source.GarbageActorType;
                            if (garbageType == null) garbageType = itemVars.DefaultGarbageItemActorType;
                            ActorManager.Instance.CreateActorWithPosition(garbageType, PositionModule.Component.__f_m_levelPosition(ref posC), -1, null, "", -1, false, false, false, 0);
                        }
                    }
                } else if (item.LastMinute > 0) {
                    item.MinutesUntilDecompose = item.Source.GetDecomposeTime();
                    item.LastMinute = 0;
                    ItemModule.Component.Components.Commit(item, true);
                }
            }
        }

        // ---------------------------------------------------------------- ReplenishSystem (0x180c44790)

        // The shipped body only looks every component up and drops the result.
        [Restores("Core.Sim.Systems.ReplenishSystem", "TickInternal")]
        public static void ReplenishSystem_TickInternal(ReplenishSystem self) {
            self.Data.ActorCache.Clear();
            ReplenishComponent.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                ReplenishComponent.Components.TryGet(actorId, out ReplenishComponent _);
            }
        }

        // ---------------------------------------------------------------- PipeTechSystem (0x180c3d8b0, 0x180c3e480)

        [Restores("Core.Sim.Systems.PipeTechSystem", "TickInternal")]
        public static void PipeTechSystem_TickInternal(PipeTechSystem self) {
            PipeTechSystem.IsSimulating = true;
            self.Data.ActorCache.Clear();
            PipeTechModule.Component.Components.GetActors(self.Data.ActorCache);
            float delta = TimeManager.Instance.AppTime_LastDelta;
            foreach (int actorId in self.Data.ActorCache) {
                if (!PipeTechModule.Component.Components.TryGet(actorId, out PipeTechModule.Component pipe)) continue;
                if (!ToolModule.Component.Components.TryGet(actorId, out ToolModule.Component tool)) continue;
                bool changed = false;
                if (tool.State == ToolModule.ToolState.INTERACTING || tool.State == ToolModule.ToolState.HELD) {
                    if (PositionModule.Component.Components.TryGet(tool.LastToolStationId, out PositionModule.Component stationPos)) {
                        pipe.BeginPiping(PositionModule.Component.__f_m_levelPosition(ref stationPos).WorldPosition, tool.LastToolStationId);
                        changed = true;
                    }
                }
                if (tool.State == ToolModule.ToolState.INTERACTING) {
                    if (PipeTechModule.Component.__f_m_isEngaged(ref pipe)) {
                        if (!changed) continue;
                    } else {
                        PipeTechModule.Component.__f_m_isEngaged(ref pipe) = true;
                    }
                } else {
                    if (PipeTechModule.Component.__f_m_isEngaged(ref pipe)) {
                        PipeTechModule.Component.__f_m_isEngaged(ref pipe) = false;
                        changed = true;
                    }
                    bool respooled = false;
                    if (tool.State == ToolModule.ToolState.DOCKED && PipeTechModule.Component.__f_m_IsPiping(ref pipe)) {
                        PositionModule.Component.SetLocalPosition(actorId, ToolModule.DockCellOffset, false);
                        if (!PipeTechSystem.IsSimulating) {
                            pipe.Event_ReSpool();
                            respooled = true;
                        }
                    }
                    if (!respooled && !changed) continue;
                }
                pipe.Commit(true);
            }
            foreach (int actorId in self.Data.ActorCache) {
                if (PipeTechModule.Component.Components.TryGet(actorId, out PipeTechModule.Component pipe)) {
                    pipe.SimUpdate(delta);
                    PipeTechModule.Component.Components.Commit(pipe, true);
                }
            }
            PipeTechSystem.IsSimulating = false;
        }

        [Restores("Core.Sim.Systems.PipeTechSystem", "SimulatePipeTech")]
        public static void PipeTechSystem_SimulatePipeTech(PipeTechSystem self, int a_id, float a_tDelta) {
            if (PipeTechModule.Component.Components.TryGet(a_id, out PipeTechModule.Component pipe)) {
                pipe.SimUpdate(a_tDelta);
                PipeTechModule.Component.Components.Commit(pipe, true);
            }
        }

        // ---------------------------------------------------------------- ScheduleSystem (0x180c51460)

        // Does the action map provided by a_task's owner hold at least one action the agent could perform on
        // somebody else? Results are cached per map in the two collections for the rest of the schedule pass.
        [Restores("Core.Sim.Systems.ScheduleSystem", "MapHasPotentialActions")]
        public static bool ScheduleSystem_MapHasPotentialActions(ScheduleSystem self, int a_actorId, ref Dictionary<ActionMap, int> a_succeededMaps,
            ref HashSet<ActionMap> a_failedMap, ActionLink a_task, ActorSchedule.GoalMatch a_goals, out int a_maxPriority) {
            ActionMapProviderModule.Component provider = ActionMapProviderModule.Component.Components.Get(a_task.OwnerId);
            ActionMap map = provider.Source.ActionMap;
            if (a_succeededMaps.TryGetValue(map, out a_maxPriority)) return true;
            a_maxPriority = int.MinValue;
            if (a_failedMap.Contains(map)) return false;

            bool result = false;
            using (ThreadSafeListPool<ActionLink>.Get(out List<ActionLink> links)) {
                using (ScheduleSystem.__f_s_getValidActionMapMarker().Auto()) {
                    ActionKnowledgeSystem.Instance.GetValidActionsForAgent(a_actorId, ref links, map);
                }
                foreach (ActionLink link in links) {
                    using (ScheduleSystem.__f_s_processMapMarker().Auto()) {
                        if (!ScheduleSystem.CanPerformAction(a_actorId, link, a_goals, out PotentialAction action)) {
                            if (action != null) PotentialAction.Pool.Release(action);
                        } else if (action.OwnerId != a_actorId && !Actor.IsChildOf(a_actorId, action.OwnerId) && action.CanMapExecute(a_actorId)) {
                            // the usable action is not handed back to the pool natively either
                            a_maxPriority = Math.Max(a_maxPriority, action.Priority);
                            result = true;
                        } else {
                            PotentialAction.Pool.Release(action);
                        }
                    }
                }
                if (!result) a_failedMap.Add(provider.Source.ActionMap);
                else a_succeededMaps.Add(provider.Source.ActionMap, a_maxPriority);
            }
            return result;
        }

        // ---------------------------------------------------------------- ActionKnowledgeSystem reports (0x180c04e40, 0x180c05940, 0x180c0a330)

        // The shipped body is empty (the log call is compiled out).
        [Restores("Core.Sim.Systems.ActionKnowledgeSystem", "Log")]
        public static void ActionKnowledgeSystem_Log(ActionKnowledgeSystem self, string a_log, bool a_logOverride) { }

        [Restores("Core.Sim.Systems.ActionKnowledgeSystem/ActionKnowledgeData/ActorKnowledge", "PrintIntList")]
        public static void ActorKnowledge_PrintIntList(List<int> a_list, ActionKnowledgeSystem.ActionKnowledgeData.ActorKnowledge a_knowledge, ref StringBuilder a_builder) {
            foreach (int index in a_list) {
                a_builder.AppendLine("  - " + a_knowledge.AllActions[index].DebugName);
            }
        }

        // Tab separated table of the given links, copied to the clipboard.
        [Restores("Core.Sim.Systems.ActionKnowledgeSystem", "BuildReport")]
        public static void ActionKnowledgeSystem_BuildReport(ActionKnowledgeSystem self, int a_id, List<ActionLink> a_list) {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("ActionGUID\tOwnerId\tLinkType\tIndex\tActionIndex\tAction");
            foreach (ActionLink link in a_list) {
                builder.Append(string.Format("{0}\t{1}\t{2}\t{3}\t{4}\t", link.ActionGUID, link.OwnerId, link.LinkType, link.Index, link.ActionIndex));
                if (!link.GetAction(out ActionsModule.ActionDefinition action)) {
                    builder.Append("Unable to find action");
                } else {
                    Core.GameLogic.LogicGroup.VariableGroup group;
                    switch (action.Mode) {
                        case ActionsModule.ActionDefinition.EMode.Action:
                            group = action.Action.Logic[link.ActionIndex].GetLogic(a_id, true).VariableGroup;
                            break;
                        case ActionsModule.ActionDefinition.EMode.VariableGroup:
                            group = action.VariableGroup;
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                    if (group == null) builder.Append("Unable to find VariableGroup");
                    else builder.Append(group.Group.name);
                }
                builder.AppendLine();
            }
            GUIUtility.systemCopyBuffer = builder.ToString();
        }

        // ---------------------------------------------------------------- GenericPooling (0x180bfae70)

        [Restores("Core.Sim.Systems.GenericPooling", "DebugGUIDraw")]
        public static void GenericPooling_DebugGUIDraw() {
            int pooled = 0;
            foreach (KeyValuePair<GameObject, HashSet<GenericPooling.PoolObject>> entry in GenericPooling.__f_pool()) pooled += entry.Value.Count;
            string text = "Generic Pool:";
            text = text + "\nObject Types: " + GenericPooling.__f_pool().Count.ToString();
            text = text + "\nPooled instances: " + pooled.ToString();
            text = text + "\nTotal instances: " + GenericPooling.__f_totalMemberCount().ToString();
            GUI.Box(new Rect(Screen.width - 128, 0f, 128f, 128f), text);
        }
    }
}
