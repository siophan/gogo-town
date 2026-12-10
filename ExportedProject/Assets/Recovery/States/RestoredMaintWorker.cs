using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Grids;
using Core.Managers;
using Core.Recipes;
using MW_Instance = Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager.Instance;
using MW_PosC = Core.Actors.Modules.PositionModule.Component;
using MW_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MW_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using MW_MakerC = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;

namespace GGT.Recovery.States {
    // MaintWorkerScheduleManager.Instance: lifetime, event handlers and actor tracking (managed actors split into tool
    // docks, tools, floor garbage, floor items, stored garbage, garbage bins and blood moon storage), plus the maker /
    // storage queries. Everything else of the type is called through the game methods.
    public static class RestoredMaintWorker {
        const string MW = "Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager/Instance";

        // PositionModule.Component.m_levelPosition.m_level, read directly as native does.
        static int LevelIndexOf(ref MW_PosC a_posC) =>
            MW_LevelPosition.__f_m_level(ref MW_PosC.__f_m_levelPosition(ref a_posC)).LevelIndex;

        // ================================================================ lifetime

        [Restores(MW, "OnCreatedInternal")]
        public static void OnCreatedInternal(MW_Instance self) {
            self.RegisterEventListeners();
        }

        [Restores(MW, "OnDisposeInternal")]
        public static void OnDisposeInternal(MW_Instance self) {
            self.DeregisterEventListeners();
        }

        // ================================================================ tracking

        [Restores(MW, "IsManagedActor")]
        public static bool IsManagedActor(MW_Instance self, int a_actorId) {
            return MW_Instance.__f_m_managedActors(self).Contains(a_actorId);
        }

        [Restores(MW, "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated(MW_Instance self, Actor a_obj) {
            self.TryAddActor(a_obj);
        }

        [Restores(MW, "EVENT_OnPropMoved")]
        public static void EVENT_OnPropMoved(MW_Instance self, int a_actorId, MW_LevelPosition a_newPos) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _))
                self.OnZoneChange(a_actorId);
        }

        // Garbage held by an agent is ignored; garbage inside any other parent is stored garbage, the rest lies on the floor.
        [Restores(MW, "AddGarbage")]
        public static void AddGarbage(MW_Instance self, int a_actorId) {
            int parent = Actor.GetParentActor(a_actorId);
            if (parent != a_actorId && parent >= 1) {
                ActorType parentType = SingletonManager<ActorManager>.Instance.GetActorType(parent);
                if (parentType is AgentActorType) return;
                MW_Instance.__f_m_storedGarbage(self).Add(a_actorId);
            } else {
                MW_Instance.__f_m_floorGarbage(self).Add(a_actorId);
            }
            MW_Instance.__f_m_managedActors(self).Add(a_actorId);
        }

        [Restores(MW, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(MW_Instance self, int a_obj) {
            MW_Instance.__f_m_availableToolDocks(self).Remove(a_obj);
            MW_Instance.__f_m_availableTools(self).Remove(a_obj);
            MW_Instance.__f_m_floorItems(self).Remove(a_obj);
            MW_Instance.__f_m_floorGarbage(self).Remove(a_obj);
            MW_Instance.__f_m_storedGarbage(self).Remove(a_obj);
            MW_Instance.__f_m_garbageBins(self).Remove(a_obj);
            MW_Instance.__f_m_makers(self).Remove(a_obj);
            MW_Instance.__f_m_makerOverflowStorage(self).Remove(a_obj);
            MW_Instance.__f_m_managedActors(self).Remove(a_obj);
        }

        // Items (not garbage) picked up / dropped: garbage moves between floor and stored garbage, other items enter or
        // leave the floor items (and the managed set), dropped items only when they land outside every zone.
        [Restores(MW, "EVENT_OnParentChanged")]
        public static void EVENT_OnParentChanged(MW_Instance self, Actor a_actor, int a_oldParent, int a_newParent) {
            if (!(Actor.__f_m_actorType(a_actor) is ItemActorType)) return;
            if (!self.IsValidZone(a_actor, out MW_PosC posC)) return;
            GarbageItemActorType garbage = Actor.__f_m_actorType(a_actor) as GarbageItemActorType;
            int id = Actor.__f_m_id(a_actor);
            if (a_newParent < 1) {
                if (garbage == null) {
                    if (!self.IsOutsideZone(ref posC)) return;
                    MW_Instance.__f_m_floorItems(self).Add(id);
                    MW_Instance.__f_m_managedActors(self).Add(id);
                    return;
                }
                MW_Instance.__f_m_floorGarbage(self).Add(id);
                MW_Instance.__f_m_storedGarbage(self).Remove(id);
                return;
            }
            if (garbage != null) {
                MW_Instance.__f_m_floorGarbage(self).Remove(id);
                MW_Instance.__f_m_storedGarbage(self).Add(id);
                return;
            }
            MW_Instance.__f_m_floorItems(self).Remove(id);
            MW_Instance.__f_m_managedActors(self).Remove(id);
        }

        [Restores(MW, "OnZoneChange")]
        public static void OnZoneChange(MW_Instance self, int a_id) {
            bool valid = self.IsValidZone(a_id);
            bool managed = MW_Instance.__f_m_managedActors(self).Contains(a_id);
            if (valid && managed) return;
            if (managed) {
                // native inlines EVENT_OnActorDestroyed here
                self.EVENT_OnActorDestroyed(a_id);
                return;
            }
            if (!valid) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_id, out Actor actor)) return;
            self.TryAddActor(actor);
        }

        // Native leaves m_floorItems and m_bloodMoonStorage untouched.
        [Restores(MW, "Clear")]
        public static void Clear(MW_Instance self) {
            MW_Instance.__f_m_availableToolDocks(self).Clear();
            MW_Instance.__f_m_availableTools(self).Clear();
            MW_Instance.__f_m_floorGarbage(self).Clear();
            MW_Instance.__f_m_storedGarbage(self).Clear();
            MW_Instance.__f_m_garbageBins(self).Clear();
            MW_Instance.__f_m_makers(self).Clear();
            MW_Instance.__f_m_makerOverflowStorage(self).Clear();
            MW_Instance.__f_m_managedActors(self).Clear();
        }

        // Sorts an actor in the owner's level into its bucket: garbage (AddGarbage, inlined natively), garbage bins,
        // the cleaner / charge station / blood moon storage types, or loose items lying outside every zone.
        [Restores(MW, "TryAddActor")]
        public static void TryAddActor(MW_Instance self, Actor a_obj) {
            if (!self.IsValidZone(a_obj, out MW_PosC posC)) return;
            ActorType type = Actor.__f_m_actorType(a_obj);
            int id = Actor.__f_m_id(a_obj);
            if (type is GarbageItemActorType) {
                self.AddGarbage(id);
                return;
            }
            HashSet<int> set;
            if (!(type is ItemActorType)) {
                if (type.HasModule<GarbageBinModule>(out GarbageBinModule bin)) {
                    self.AddGarbageBin(id, bin);
                    return;
                }
                if (type == self.Source.m_cleanerActorType) set = MW_Instance.__f_m_availableTools(self);
                else if (type == self.Source.m_cleanerChargeStation) set = MW_Instance.__f_m_availableToolDocks(self);
                else if (type == self.Source.m_bloodMoonStorage) set = MW_Instance.__f_m_bloodMoonStorage(self);
                else return;
            } else {
                if (Actor.__f_m_parentId(a_obj) > 0) return;
                if (!self.IsOutsideZone(ref posC)) return;
                set = MW_Instance.__f_m_floorItems(self);
            }
            set.Add(id);
            MW_Instance.__f_m_managedActors(self).Add(id);
        }

        // ================================================================ zone checks

        [Restores(MW, "IsValidZone")]
        public static bool IsValidZone(MW_Instance self, Actor a_actor, out MW_PosC a_posC) {
            if (!MW_PosC.Components.TryGet(Actor.__f_m_id(a_actor), out a_posC)) return false;
            return LevelIndexOf(ref a_posC) == MW_Instance.__f_m_ownerLevel(self).LevelIndex;
        }

        [Restores(MW, "IsValidZone")]
        public static bool IsValidZone(MW_Instance self, int a_actor) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return false;
            if (!MW_PosC.Components.TryGet(Actor.__f_m_id(actor), out MW_PosC posC)) return false;
            return LevelIndexOf(ref posC) == MW_Instance.__f_m_ownerLevel(self).LevelIndex;
        }

        // True when the cell under the actor belongs to no zone (native inlines Grid2D.TryGetCellAtWorldPos and
        // LevelPosition.WorldPosition).
        [Restores(MW, "IsOutsideZone")]
        public static bool IsOutsideZone(MW_Instance self, ref MW_PosC a_posC) {
            GridManager.Grid grid = a_posC.GetGridRef();
            if (grid == null) return false;
            if (!grid.TryGetCellAtWorldPos(MW_PosC.__f_m_levelPosition(ref a_posC).WorldPosition, out GridCell cell)) return false;
            return cell.HasNoZones();
        }

        // ================================================================ queries

        [Restores(MW, "GetItemStorageOptions")]
        public static bool GetItemStorageOptions(MW_Instance self, int a_actorId, ref List<int> a_sortedStorage) {
            a_sortedStorage.AddRange(MW_Instance.__f_m_bloodMoonStorage(self));
            ActorUtils.SortByDistance(a_actorId, ref a_sortedStorage);
            return a_sortedStorage.Count > 0;
        }

        [Restores(MW, "AnyMakersAreFull")]
        public static bool AnyMakersAreFull(MW_Instance self) {
            foreach (KeyValuePair<int, MakerModule.Ref> maker in MW_Instance.__f_m_makers(self)) {
                if (MW_StorageC.Components.TryGet(maker.Value.OutputId, out MW_StorageC storageC) && storageC.IsFull) return true;
            }
            return false;
        }

        [Restores(MW, "GetNearbyGarbageOnFloor")]
        public static bool GetNearbyGarbageOnFloor(MW_Instance self, int a_actorId, int a_minDistance, ref List<int> a_garbageItems, out float a_closest) {
            foreach (int garbageId in MW_Instance.__f_m_floorGarbage(self)) {
                if (GridHelper.TryGetDistance(a_actorId, garbageId, out int distance) && distance < a_minDistance)
                    a_garbageItems.Add(garbageId);
            }
            a_closest = ActorUtils.SortByDistance(a_actorId, ref a_garbageItems);
            return a_garbageItems.Count > 0;
        }

        // Adds every item output of the maker's recipes that the storage holds.
        [Restores(MW, "TryGetMakerOutput")]
        public static bool TryGetMakerOutput(MW_Instance self, ref MW_MakerC a_maker, ref MW_StorageC a_storage, ref HashSet<ItemActorType> a_items) {
            bool found = false;
            foreach (KeyValuePair<int, Recipe> slot in a_maker.ManagedSlots) {
                Recipe recipe = slot.Value;
                if (recipe == null) continue;
                if (!(recipe.m_output is ItemActorType item)) continue;
                if (!a_storage.Contains(item)) continue;
                a_items.Add(item);
                found = true;
            }
            return found;
        }

        [Restores(MW, "HasOutputInStorage")]
        public static bool HasOutputInStorage(MW_Instance self, MW_MakerC a_maker, MW_StorageC a_storage, out ItemActorType a_item) {
            foreach (KeyValuePair<int, Recipe> slot in a_maker.ManagedSlots) {
                Recipe recipe = slot.Value;
                if (recipe == null) continue;
                if (!(recipe.m_output is ItemActorType item)) continue;
                if (!a_storage.Contains(item)) continue;
                a_item = item;
                return true;
            }
            a_item = null;
            return false;
        }
    }
}
