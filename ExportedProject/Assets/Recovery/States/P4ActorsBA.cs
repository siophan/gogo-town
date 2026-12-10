using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Networking;
using Core.Platform;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using GrowC = Core.Actors.Types.GrowChildActorType.Component;
using PlayerC = Core.Actors.Types.PlayerActorType.Component;

namespace GGT.Recovery.States {
    // par4 / actorsB: constructors and small members of Core.Actors.Types.*, Core.Actors.Categories.*,
    // GrowChildActorType(+Component), PlayerActorType(+Component), TreasureDisplayModule validation delegates.
    // Sources: isil-annotated/<Type>.txt, objdump of PlayerActorType (0x180d62600) and PlayerActorType+Component.
    public static class P4ActorsBA {
        const string TYPES = "Core.Actors.Types.";
        const string CATS = "Core.Actors.Categories.";

        // Every ActorType-derived constructor inlines the ActorType field initialisers
        // (+49 m_showInCollections = true, +172 m_radiositySingleHeight = -1f, +176 VisPriority = 1).
        static void ActorTypeInit(ActorType self) {
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = ActorType.VisiblityPriority.MEDIUM;
        }

        // PropActorType-derived: additionally +280 WholeFootprintMustBeWalkable = true (written first).
        static void PropTypeInit(PropActorType self) {
            self.WholeFootprintMustBeWalkable = true;
            ActorTypeInit(self);
        }

        // ---------------- Core.Actors.Types: constructors ----------------
        [Restores(TYPES + "ActorTypeSelector", ".ctor")]
        public static void ActorTypeSelector_Ctor(ActorTypeSelector self) { }

        [Restores(TYPES + "AgentActorType", ".ctor")]
        public static void AgentActorType_Ctor(AgentActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "BubbleMoundActorType", ".ctor")]
        public static void BubbleMoundActorType_Ctor(BubbleMoundActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "BuildingFitoutActorType", ".ctor")]
        public static void BuildingFitoutActorType_Ctor(BuildingFitoutActorType self) => PropTypeInit(self);

        [Restores(TYPES + "BuildingShellActorType", ".ctor")]
        public static void BuildingShellActorType_Ctor(BuildingShellActorType self) => PropTypeInit(self);

        [Restores(TYPES + "EmitActorType", ".ctor")]
        public static void EmitActorType_Ctor(EmitActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "GarageActorType", ".ctor")]
        public static void GarageActorType_Ctor(GarageActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "GrowChildActorType", ".ctor")]
        public static void GrowChildActorType_Ctor(GrowChildActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "LogicActorType", ".ctor")]
        public static void LogicActorType_Ctor(LogicActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "ModuleActorType", ".ctor")]
        public static void ModuleActorType_Ctor(ModuleActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "PlayerActorType", ".ctor")]
        public static void PlayerActorType_Ctor(PlayerActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "PooledAgentActorType", ".ctor")]
        public static void PooledAgentActorType_Ctor(PooledAgentActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "PositionActorType", ".ctor")]
        public static void PositionActorType_Ctor(PositionActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "StoredPlayerActorType", ".ctor")]
        public static void StoredPlayerActorType_Ctor(StoredPlayerActorType self) => PropTypeInit(self);

        [Restores(TYPES + "StoryAgentActorType", ".ctor")]
        public static void StoryAgentActorType_Ctor(StoryAgentActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "SystemActorType", ".ctor")]
        public static void SystemActorType_Ctor(SystemActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "ToolActorType", ".ctor")]
        public static void ToolActorType_Ctor(ToolActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "TransitionActorType", ".ctor")]
        public static void TransitionActorType_Ctor(TransitionActorType self) => ActorTypeInit(self);

        [Restores(TYPES + "VehicleActorType", ".ctor")]
        public static void VehicleActorType_Ctor(VehicleActorType self) => ActorTypeInit(self);

        // ---------------- Core.Actors.Types: constant getters ----------------
        // All six read the first Vector2 static (zeroVector).
        [Restores(TYPES + "AgentActorType", "get_Pivot")]
        public static Vector2 AgentActorType_get_Pivot(AgentActorType self) => Vector2.zero;

        [Restores(TYPES + "BubbleMoundActorType", "get_Pivot")]
        public static Vector2 BubbleMoundActorType_get_Pivot(BubbleMoundActorType self) => Vector2.zero;

        [Restores(TYPES + "EmitActorType", "get_Pivot")]
        public static Vector2 EmitActorType_get_Pivot(EmitActorType self) => Vector2.zero;

        [Restores(TYPES + "PlayerActorType", "get_Pivot")]
        public static Vector2 PlayerActorType_get_Pivot(PlayerActorType self) => Vector2.zero;

        [Restores(TYPES + "PooledAgentActorType", "get_Pivot")]
        public static Vector2 PooledAgentActorType_get_Pivot(PooledAgentActorType self) => Vector2.zero;

        [Restores(TYPES + "ToolActorType", "get_Pivot")]
        public static Vector2 ToolActorType_get_Pivot(ToolActorType self) => Vector2.zero;

        [Restores(TYPES + "ModuleActorType", "get_SampleY")]
        public static bool ModuleActorType_get_SampleY(ModuleActorType self) => false;

        // ---------------- GrowChildActorType ----------------
        [Restores(TYPES + "GrowChildActorType", "get_Components")]
        public static ComponentCollection<GrowC> GrowChild_get_Components() => GrowC.Components;

        [Restores(TYPES + "GrowChildActorType", "InitInternal")]
        public static void GrowChild_InitInternal(GrowChildActorType self, Actor a_actor) =>
            GrowC.Components.Add(Actor.__f_m_id(a_actor), default(GrowC), false, false);

        const string GC = TYPES + "GrowChildActorType/Component";

        [Restores(GC, "Add")]
        public static void GrowC_Add(ref GrowC self, int a_actorId, bool a_replaceIfExists) =>
            GrowC.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(GC, "Commit")]
        public static void GrowC_Commit(ref GrowC self, bool a_triggerChangeEvent) => GrowC.Components.Commit(self, a_triggerChangeEvent);

        [Restores(GC, "TryGetInChildren")]
        public static bool GrowC_TryGetInChildren(ref GrowC self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = GrowC.Components.TryGetInChildren(a_parentId, out GrowC child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(GC, "Dispose")]
        public static void GrowC_Dispose(ref GrowC self) => self.Commit(true);

        // Inlined SerializationExtensions.SerializeStruct<Component>.
        [Restores(GC, "Serialize")]
        public static void GrowC_Serialize(ref GrowC self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(GC, "SerializeChild")]
        public static void GrowC_SerializeChild(ref GrowC self, Serializer a_serializer) { }

        [Restores(GC, "SetDefaultValues")]
        public static void GrowC_SetDefaultValues(ref GrowC self) { }

        // ---------------- PlayerActorType ----------------
        // The platform fills a fresh component for the primary local player, then it is added for the actor.
        [Restores(TYPES + "PlayerActorType", "InitInternal")]
        public static void Player_InitInternal(PlayerActorType self, Actor a_actor) {
            PlayerC component = default;
            PlatformController.__f_m_platform(Singleton<PlatformController>.Instance).SetPlayerComponent(ELocalPlayerId.Primary, ref component);
            PlayerC.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        const string PC = TYPES + "PlayerActorType/Component";

        [Restores(PC, "Add")]
        public static void PlayerC_Add(ref PlayerC self, int a_actorId, bool a_replaceIfExists) =>
            PlayerC.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(PC, "Commit")]
        public static void PlayerC_Commit(ref PlayerC self, bool a_triggerChangeEvent) => PlayerC.Components.Commit(self, a_triggerChangeEvent);

        [Restores(PC, "TryGetInChildren")]
        public static bool PlayerC_TryGetInChildren(ref PlayerC self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = PlayerC.Components.TryGetInChildren(a_parentId, out PlayerC child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(PC, "Dispose")]
        public static void PlayerC_Dispose(ref PlayerC self) => self.Commit(true);

        // Inlined SerializationExtensions.SerializeStruct<Component> (tail call into SerializeChild).
        [Restores(PC, "Serialize")]
        public static void PlayerC_Serialize(ref PlayerC self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Both AddEnum calls are inlined natively (write encoded int / read it when version >= 61 / else default 0).
        [Restores(PC, "SerializeChild")]
        public static void PlayerC_SerializeChild(ref PlayerC self, Serializer a_serializer) {
            a_serializer.AddEnum(61, ref self.Type, PlayerC.EHostRelationship.Unknown);
            a_serializer.AddString(61, ref self.PlayerName, "");
            a_serializer.AddString(61, ref self.UniqueId, "");
            a_serializer.AddString(61, ref self.ExtraIdInformation, "");
            a_serializer.AddInt(61, ref self.UniqueOffset, 0);
            a_serializer.AddSO(61, ref self.PermissionType, null);
            a_serializer.AddEnum(61, ref self.Permissions, PlayerPermissionSO.EMPPermission.None);
        }

        [Restores(PC, "SetDefaultValues")]
        public static void PlayerC_SetDefaultValues(ref PlayerC self) { }

        [Restores(PC, "get_DisplayedName")]
        public static string PlayerC_get_DisplayedName(ref PlayerC self) {
            string name = self.PlayerName;
            if (name != null && name.Length != 0 && self.UniqueOffset > 0)
                return string.Format("{0} ({1})", name, self.UniqueOffset + 1);
            return name;
        }

        [Restores(PC, "CloneFrom")]
        public static void PlayerC_CloneFrom(ref PlayerC self, ref PlayerC a_playerComponent) {
            self.Type = a_playerComponent.Type;
            self.PlayerName = a_playerComponent.PlayerName;
            self.UniqueId = a_playerComponent.UniqueId;
            self.ExtraIdInformation = a_playerComponent.ExtraIdInformation;
            self.UniqueOffset = a_playerComponent.UniqueOffset;
            self.Permissions = a_playerComponent.Permissions;
            self.PermissionType = a_playerComponent.PermissionType;
        }

        [Restores(PC, "SetExtraInfo")]
        public static void PlayerC_SetExtraInfo(ref PlayerC self) => self.ExtraIdInformation = "";

        // ---------------- Core.Actors.Categories ----------------
        [Restores(CATS + "ActorCategory", ".ctor")]
        public static void ActorCategory_Ctor(ActorCategory self) { }

        [Restores(CATS + "ActorCategory", "TryGetParent")]
        public static bool ActorCategory_TryGetParent(ActorCategory self, out UID a_collection, out UID a_element) {
            a_collection = UID.Invalid;
            a_element = UID.Invalid;
            return false;
        }

        [Restores(CATS + "ActorCategoryCollection`1", ".ctor")]
        public static void ActorCategoryCollection_Ctor<T>(ActorCategoryCollection<T> self) where T : ActorCategory { }

        [Restores(CATS + "ActorCategoryCollection`1/Node", ".ctor")]
        public static void ActorCategoryCollection_Node_Ctor<T>(ActorCategoryCollection<T>.Node self) where T : ActorCategory { }

        [Restores(CATS + "ActorCategoryCollection_Dockables", ".ctor")]
        public static void Dockables_Ctor(ActorCategoryCollection_Dockables self) { }

        [Restores(CATS + "ActorCategoryCollection_Dockables/Data", ".ctor")]
        public static void Dockables_Data_Ctor(ActorCategoryCollection_Dockables.Data self) { }

        [Restores(CATS + "ActorCategoryCollection_Props", ".ctor")]
        public static void Props_Ctor(ActorCategoryCollection_Props self) { }

        [Restores(CATS + "ActorCategoryCollection_Props/Data", ".ctor")]
        public static void Props_Data_Ctor(ActorCategoryCollection_Props.Data self) { }

        [Restores(CATS + "ActorCategoryCollection_Terrain", ".ctor")]
        public static void Terrain_Ctor(ActorCategoryCollection_Terrain self) { }

        [Restores(CATS + "ActorCategoryCollection_Terrain/Data", ".ctor")]
        public static void Terrain_Data_Ctor(ActorCategoryCollection_Terrain.Data self) { }

        [Restores(CATS + "PropCategoryGroup", ".ctor")]
        public static void PropCategoryGroup_Ctor(PropCategoryGroup self) { }

        // ---------------- TreasureDisplayModule: ValidateModule delegates ----------------
        [Restores("Core.Actors.Treasure.TreasureDisplayModule", "<ValidateModule>b__11_0")]
        public static int TreasureDisplay_ValidateModule_b__11_0(TreasureDisplayModule self, int a_index) => self.AssignableSlots[a_index].GUID;

        [Restores("Core.Actors.Treasure.TreasureDisplayModule", "<ValidateModule>b__11_1")]
        public static void TreasureDisplay_ValidateModule_b__11_1(TreasureDisplayModule self, int a_index, int a_guid) =>
            self.AssignableSlots[a_index].GUID = a_guid;
    }
}
