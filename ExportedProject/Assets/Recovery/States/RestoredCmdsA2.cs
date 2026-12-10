using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Calendar;
using Core.Commands;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.ImportExport;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Spawning;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.States {
    // Commands A..L (part 2): storage, items, tools, dialogue, driver, import drone, join request, look-at, customisation ctors.
    // Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredCmdsA2 {
        const string ADDSTORAGE = "Core.Commands.CMD_AddToStorage";
        const string DROPITEM = "Core.Commands.CMD_DropItem";
        const string DROPTOOL = "Core.Commands.CMD_DropOrDockTool";
        const string DLGBEGIN = "Core.Commands.CMD_Dialogue_Begin";
        const string DLGEND = "Core.Commands.CMD_Dialogue_End";
        const string DETACH = "Core.Commands.CMD_DetachDriver";
        const string DRONE = "Core.Commands.CMD_Import_TrySpawnDrone";
        const string JOIN = "Core.Commands.CMD_JoinRequest";
        const string LOOKAT = "Core.Commands.CMD_LookAt";
        const string CUSTAPPLY = "Core.Commands.CMD_Customisation_Apply";
        const string CUSTCLEAR = "Core.Commands.CMD_Customisation_ClearCustomClothing";
        const string CUSTCOLOUR = "Core.Commands.CMD_Customisation_Colour";

        // Compact int encoding inlined by the game's serializer: -1..253 as one byte (value + 1), else 0xFF + int.
        internal static void WriteCompactInt(BinaryWriter a_writer, int a_value) {
            if (a_value >= -1 && a_value < 254) {
                a_writer.Write((byte)(a_value + 1));
            } else {
                a_writer.Write((byte)0xFF);
                a_writer.Write(a_value);
            }
        }

        internal static int ReadCompactInt(BinaryReader a_reader) {
            int value = a_reader.ReadByte() - 1;
            if (value == 254) value = a_reader.ReadInt32();
            return value;
        }

        // ---------------- CMD_AddToStorage (MsgType 20) ----------------

        [Restores(ADDSTORAGE, "Run")]
        public static void AddToStorage_Run(int a_playerId, int a_storageId, int a_itemId) {
            using (CommandPool<CMD_AddToStorage>.Get(a_playerId, out CMD_AddToStorage command)) {
                command.StorageId = a_storageId;
                command.ItemId = a_itemId;
                command.Execute();
            }
        }

        [Restores(ADDSTORAGE, "SerializeInternal")]
        public static void AddToStorage_SerializeInternal(CMD_AddToStorage self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.StorageId);
            WriteCompactInt(a_writer.BinaryWriter, self.ItemId);
        }

        [Restores(ADDSTORAGE, "DeserializeMessageInternal")]
        public static void AddToStorage_DeserializeMessageInternal(CMD_AddToStorage self, ref SerializerNetworkRead a_reader) {
            self.StorageId = ReadCompactInt(a_reader.BinaryReader);
            self.ItemId = ReadCompactInt(a_reader.BinaryReader);
        }

        [Restores(ADDSTORAGE, "ValidateInternal")]
        public static bool AddToStorage_ValidateInternal(CMD_AddToStorage self) => self.StorageId > 0 && self.ItemId > 0;

        [Restores(ADDSTORAGE, "ExecuteInternal")]
        public static void AddToStorage_ExecuteInternal(CMD_AddToStorage self) =>
            StorageModule.Component.Add(self.StorageId, self.ItemId);

        [Restores(ADDSTORAGE, "CanExecute")]
        public static bool AddToStorage_CanExecute(CMD_AddToStorage self) {
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(self.ItemId) is ItemActorType item)) return false;
            return StorageModule.Component.CanAdd(self.StorageId, item, out StorageModule.Component.EAddStatus _);
        }

        [Restores(ADDSTORAGE, ".ctor")]
        public static void AddToStorage_Ctor(CMD_AddToStorage self) { }

        // ---------------- CMD_DropItem ----------------

        [Restores(DROPITEM, "Run")]
        public static void DropItem_Run(int a_playerId, int a_storageId, ItemActorType a_itemType) {
            using (CommandPool<CMD_DropItem>.Get(a_playerId, out CMD_DropItem command)) {
                command.StorageId = a_storageId;
                command.ItemType = a_itemType;
                command.Execute();
            }
        }

        [Restores(DROPITEM, "ExecuteInternal")]
        public static void DropItem_ExecuteInternal(CMD_DropItem self) =>
            StorageModule.Component.DropItem(self.StorageId, self.ItemType, true);

        [Restores(DROPITEM, "SerializeInternal")]
        public static void DropItem_SerializeInternal(CMD_DropItem self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.StorageId);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.ItemType);
        }

        [Restores(DROPITEM, "DeserializeMessageInternal")]
        public static void DropItem_DeserializeMessageInternal(CMD_DropItem self, ref SerializerNetworkRead a_reader) {
            self.StorageId = ReadCompactInt(a_reader.BinaryReader);
            self.ItemType = BinaryExtensions.ReadSO<ItemActorType>(a_reader.BinaryReader);
        }

        [Restores(DROPITEM, "ValidateInternal")]
        public static bool DropItem_ValidateInternal(CMD_DropItem self) {
            if (self.StorageId <= 0) return false;
            return self.ItemType != null;
        }

        [Restores(DROPITEM, ".ctor")]
        public static void DropItem_Ctor(CMD_DropItem self) { }

        // ---------------- CMD_DropOrDockTool (MsgType 75) ----------------

        [Restores(DROPTOOL, "Run")]
        public static void DropOrDockTool_Run(int a_playerId) {
            using (CommandPool<CMD_DropOrDockTool>.Get(a_playerId, out CMD_DropOrDockTool command)) {
                command.Execute();
            }
        }

        [Restores(DROPTOOL, "SerializeInternal")]
        public static void DropOrDockTool_SerializeInternal(CMD_DropOrDockTool self, ref SerializerNetworkWrite a_writer) { }

        [Restores(DROPTOOL, "DeserializeMessageInternal")]
        public static void DropOrDockTool_DeserializeMessageInternal(CMD_DropOrDockTool self, ref SerializerNetworkRead a_reader) { }

        [Restores(DROPTOOL, "CanExecute")]
        public static bool DropOrDockTool_CanExecute(CMD_DropOrDockTool self) =>
            ToolInteractorModule.Component.Components.Has(self.PlayerId);

        [Restores(DROPTOOL, "ExecuteInternal")]
        public static void DropOrDockTool_ExecuteInternal(CMD_DropOrDockTool self) => self.PerformCommand();

        // Docks the tool into the first tool station that owns a logic the player (or one of its children) runs; else drops it.
        [Restores(DROPTOOL, "PerformCommand")]
        public static void DropOrDockTool_PerformCommand(CMD_DropOrDockTool self) {
            List<int> actors = new List<int>();
            actors.Add(self.PlayerId);
            Actor.GetChildrenNested(self.PlayerId, ref actors);
            foreach (int actorId in actors) {
                if (!LogicComponent.Components.TryGet(actorId, out LogicComponent logic)) continue;
                if (!ToolStationModule.Component.Components.Has(logic.OwnerId)) continue;
                int station = logic.OwnerId;
                if (station > 0) {
                    ToolInteractorModule.Component.DockTool(self.PlayerId, station);
                    return;
                }
                break;
            }
            ToolInteractorModule.Component.DropTool(self.PlayerId, true);
        }

        [Restores(DROPTOOL, ".ctor")]
        public static void DropOrDockTool_Ctor(CMD_DropOrDockTool self) { }

        // ---------------- CMD_Dialogue_Begin ----------------

        [Restores(DLGBEGIN, "Run")]
        public static void DialogueBegin_Run(int a_playerId, int a_ownerId) {
            using (CommandPool<CMD_Dialogue_Begin>.Get(a_playerId, out CMD_Dialogue_Begin command)) {
                command.OwnerId = a_ownerId;
                command.Execute();
            }
        }

        [Restores(DLGBEGIN, "SerializeInternal")]
        public static void DialogueBegin_SerializeInternal(CMD_Dialogue_Begin self, ref SerializerNetworkWrite a_writer) =>
            a_writer.BinaryWriter.Write(self.OwnerId);

        [Restores(DLGBEGIN, "DeserializeMessageInternal")]
        public static void DialogueBegin_DeserializeMessageInternal(CMD_Dialogue_Begin self, ref SerializerNetworkRead a_reader) =>
            self.OwnerId = a_reader.BinaryReader.ReadInt32();

        // BeginDialogue(OwnerId, PlayerId) inlined natively.
        [Restores(DLGBEGIN, "ExecuteInternal")]
        public static void DialogueBegin_ExecuteInternal(CMD_Dialogue_Begin self) =>
            CMD_Dialogue_Begin.BeginDialogue(self.OwnerId, self.PlayerId);

        [Restores(DLGBEGIN, "BeginDialogue")]
        public static void DialogueBegin_BeginDialogue(int a_ownerId, int a_agentId) {
            if (!DialogueModule.Component.Components.TryGet(a_ownerId, out DialogueModule.Component ownerC)) return;
            if (!DialogueModule.Component.Components.TryGet(a_agentId, out DialogueModule.Component agentC)) return;
            ownerC.OwnerId = a_ownerId;
            ownerC.AgentId = a_agentId;
            agentC.OwnerId = a_ownerId;
            agentC.AgentId = a_agentId;
            DialogueModule.Component.Components.Commit(ownerC, true);
            DialogueModule.Component.Components.Commit(agentC, true);
        }

        [Restores(DLGBEGIN, ".ctor")]
        public static void DialogueBegin_Ctor(CMD_Dialogue_Begin self) { }

        // ---------------- CMD_Dialogue_End ----------------

        [Restores(DLGEND, "Run")]
        public static void DialogueEnd_Run(int a_playerId, int a_ownerId, bool a_markAsSeen) {
            using (CommandPool<CMD_Dialogue_End>.Get(a_playerId, out CMD_Dialogue_End command)) {
                command.OwnerId = a_ownerId;
                command.MarkAsSeen = a_markAsSeen;
                command.Execute();
            }
        }

        [Restores(DLGEND, "SerializeInternal")]
        public static void DialogueEnd_SerializeInternal(CMD_Dialogue_End self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.OwnerId);
            a_writer.BinaryWriter.Write(self.MarkAsSeen);
        }

        [Restores(DLGEND, "DeserializeMessageInternal")]
        public static void DialogueEnd_DeserializeMessageInternal(CMD_Dialogue_End self, ref SerializerNetworkRead a_reader) {
            self.OwnerId = a_reader.BinaryReader.ReadInt32();
            self.MarkAsSeen = a_reader.BinaryReader.ReadBoolean();
        }

        [Restores(DLGEND, "ExecuteInternal")]
        public static void DialogueEnd_ExecuteInternal(CMD_Dialogue_End self) =>
            CMD_Dialogue_End.EndDialogue(self.OwnerId, self.MarkAsSeen);

        // GameData_ConversationHistory.MarkConversationAsSeen is inlined natively (HasSeen, list add, callback).
        [Restores(DLGEND, "EndDialogue")]
        public static void DialogueEnd_EndDialogue(int a_ownerId, bool a_markAsSeen) {
            if (!DialogueModule.Component.Components.TryGet(a_ownerId, out DialogueModule.Component ownerC)) return;
            if (ownerC.OwnerId <= 0) return;
            int agentId = ownerC.AgentId;
            if (a_markAsSeen) {
                if (ownerC.CurrentDialogue != null) {
                    SingletonManager<GameDataManager>.Instance.TryGetData<GameData_ConversationHistory>(out GameData_ConversationHistory history);
                    DialogueSO dialogue = ownerC.CurrentDialogue;
                    if (!history.HasSeen(dialogue, a_ownerId)) {
                        GameData_ConversationHistory.Conversation conversation = new GameData_ConversationHistory.Conversation(dialogue, a_ownerId);
                        GameData_ConversationHistory.__f_m_seenConversations(history).Add(conversation);
                        if (history.OnConversationSeen != null) history.OnConversationSeen.Invoke(conversation);
                    }
                }
                ownerC = DialogueModule.Component.Components.Get(a_ownerId);
                ownerC.OwnerId = 0;
                ownerC.AgentId = 0;
                ownerC.NextDialogue();
            }
            DialogueModule.Component agentC = DialogueModule.Component.Components.Get(agentId);
            agentC.OwnerId = 0;
            if (a_markAsSeen) DialogueModule.Component.Components.Commit(ownerC, true);
            DialogueModule.Component.Components.Commit(agentC, true);
            if (a_markAsSeen) GameEvent_Actor.Trigger("TALKED_TO", a_ownerId);
        }

        [Restores(DLGEND, ".ctor")]
        public static void DialogueEnd_Ctor(CMD_Dialogue_End self) { }

        // ---------------- CMD_DetachDriver ----------------

        [Restores(DETACH, "Run")]
        public static void DetachDriver_Run(int a_playerId) {
            using (CommandPool<CMD_DetachDriver>.Get(a_playerId, out CMD_DetachDriver command)) {
                command.Execute();
            }
        }

        [Restores(DETACH, "SerializeInternal")]
        public static void DetachDriver_SerializeInternal(CMD_DetachDriver self, ref SerializerNetworkWrite a_writer) { }

        [Restores(DETACH, "DeserializeMessageInternal")]
        public static void DetachDriver_DeserializeMessageInternal(CMD_DetachDriver self, ref SerializerNetworkRead a_reader) { }

        [Restores(DETACH, "CanExecute")]
        public static bool DetachDriver_CanExecute(CMD_DetachDriver self) =>
            VehicleDriverModule.Component.Components.Has(self.PlayerId);

        [Restores(DETACH, "ExecuteInternal")]
        public static void DetachDriver_ExecuteInternal(CMD_DetachDriver self) =>
            VehicleSystem.DetachDriver(self.PlayerId, false, false, true);

        [Restores(DETACH, ".ctor")]
        public static void DetachDriver_Ctor(CMD_DetachDriver self) { }

        // ---------------- CMD_Import_TrySpawnDrone ----------------

        [Restores(DRONE, "Run")]
        public static void TrySpawnDrone_Run(int a_playerId) {
            using (CommandPool<CMD_Import_TrySpawnDrone>.Get(a_playerId, out CMD_Import_TrySpawnDrone command)) {
                command.Execute();
            }
        }

        [Restores(DRONE, "SerializeInternal")]
        public static void TrySpawnDrone_SerializeInternal(CMD_Import_TrySpawnDrone self, ref SerializerNetworkWrite a_writer) { }

        [Restores(DRONE, "DeserializeMessageInternal")]
        public static void TrySpawnDrone_DeserializeMessageInternal(CMD_Import_TrySpawnDrone self, ref SerializerNetworkRead a_reader) { }

        [Restores(DRONE, "ExecuteInternal")]
        public static void TrySpawnDrone_ExecuteInternal(CMD_Import_TrySpawnDrone self) {
            if (!(SingletonManager<GameDataManager>.Instance.m_importExport is ImportExportSO.HostInstance host)) return;
            if (host.TryGetActiveDrone(self.PlayerId, out int _)) return;
            if (!host.HasPendingOrders(self.PlayerId)) return;
            host.SpawnImportDrone(self.PlayerId);
        }

        [Restores(DRONE, ".ctor")]
        public static void TrySpawnDrone_Ctor(CMD_Import_TrySpawnDrone self) { }

        // ---------------- CMD_JoinRequest (MsgType 104) ----------------

        // The bind target is an NPC (its definition's join request) or a zone unlocker (the zone blocker's removal request).
        [Restores(JOIN, "get_Request")]
        public static NPCJoinRequest JoinRequest_get_Request(CMD_JoinRequest self) {
            if (NPCDefinitionModule.Component.Components.TryGet(self.BindId, out NPCDefinitionModule.Component npcC)) {
                return npcC.m_npcDef.m_joinRequest;
            }
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData<ZoneBlockerCache>(out ZoneBlockerCache cache)) return null;
            if (!cache.IsZoneUnlocker(self.BindId, out int zoneId)) return null;
            if (!ZoneBlockerModule.Component.Components.TryGet(zoneId, out ZoneBlockerModule.Component blockerC)) return null;
            return blockerC.CostToRemove.Request;
        }

        [Restores(JOIN, "Run")]
        public static void JoinRequest_Run(int a_playerId, int a_bindTarget) {
            using (CommandPool<CMD_JoinRequest>.Get(a_playerId, out CMD_JoinRequest command)) {
                command.BindId = a_bindTarget;
                command.Execute();
            }
        }

        [Restores(JOIN, "SerializeInternal")]
        public static void JoinRequest_SerializeInternal(CMD_JoinRequest self, ref SerializerNetworkWrite a_writer) =>
            a_writer.BinaryWriter.Write(self.BindId);

        [Restores(JOIN, "DeserializeMessageInternal")]
        public static void JoinRequest_DeserializeMessageInternal(CMD_JoinRequest self, ref SerializerNetworkRead a_reader) =>
            self.BindId = a_reader.BinaryReader.ReadInt32();

        [Restores(JOIN, "ValidateInternal")]
        public static bool JoinRequest_ValidateInternal(CMD_JoinRequest self) => self.Request != null;

        // CalendarManager.Time inlined (m_time read).
        [Restores(JOIN, "CanExecute")]
        public static bool JoinRequest_CanExecute(CMD_JoinRequest self) {
            NPCJoinRequest request = self.Request;
            CalendarTime time = SingletonManager<CalendarManager>.Instance.m_time;
            return request.CanComplete(self.PlayerId, self.BindId, time);
        }

        [Restores(JOIN, "ExecuteInternal")]
        public static void JoinRequest_ExecuteInternal(CMD_JoinRequest self) {
            NPCJoinRequest request = self.Request;
            CalendarTime time = SingletonManager<CalendarManager>.Instance.m_time;
            if (!request.CanComplete(self.PlayerId, self.BindId, time)) return;
            NPCJoinRequestManager manager = SingletonManager<NPCJoinRequestManager>.Instance;
            request.OnComplete(self.PlayerId, self.BindId, time);
            manager.m_activeRequests.Remove(self.BindId);
            if (manager.OnRequestComplete != null) manager.OnRequestComplete.Invoke(self.BindId);
        }

        [Restores(JOIN, ".ctor")]
        public static void JoinRequest_Ctor(CMD_JoinRequest self) { }

        // ---------------- CMD_LookAt (MsgType 66) ----------------

        [Restores(LOOKAT, "Run")]
        public static void LookAt_Run(int a_playerId, int a_agent, Quaternion a_lookAt) {
            using (CommandPool<CMD_LookAt>.Get(a_playerId, out CMD_LookAt command)) {
                command.Agent = a_agent;
                command.Target = a_lookAt;
                command.Execute();
            }
        }

        [Restores(LOOKAT, "SerializeInternal")]
        public static void LookAt_SerializeInternal(CMD_LookAt self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.Agent);
            a_writer.AddQuaternion(0, ref self.Target, Quaternion.identity);
        }

        [Restores(LOOKAT, "DeserializeMessageInternal")]
        public static void LookAt_DeserializeMessageInternal(CMD_LookAt self, ref SerializerNetworkRead a_reader) {
            self.Agent = ReadCompactInt(a_reader.BinaryReader);
            a_reader.AddQuaternion(0, ref self.Target, Quaternion.identity);
        }

        [Restores(LOOKAT, "ExecuteInternal")]
        public static void LookAt_ExecuteInternal(CMD_LookAt self) =>
            RotationModule.Component.SetRotation(self.Agent, self.Target);

        [Restores(LOOKAT, ".ctor")]
        public static void LookAt_Ctor(CMD_LookAt self) { }

        // ---------------- CMD_Customisation_* (serialisation + ctors) ----------------

        // Only an item that is a ScriptableObjectWithGUID is written.
        [Restores(CUSTAPPLY, "SerializeInternal")]
        public static void CustomisationApply_SerializeInternal(CMD_Customisation_Apply self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.Target);
            if (self.CustomisationItem is ScriptableObjectWithGUID so) BinaryExtensions.WriteSO(a_writer.BinaryWriter, so);
        }

        // The field is only assigned when the read asset is an ICustomisationItem.
        [Restores(CUSTAPPLY, "DeserializeMessageInternal")]
        public static void CustomisationApply_DeserializeMessageInternal(CMD_Customisation_Apply self, ref SerializerNetworkRead a_reader) {
            self.Target = ReadCompactInt(a_reader.BinaryReader);
            if (BinaryExtensions.ReadSO<ScriptableObjectWithGUID>(a_reader.BinaryReader) is ICustomisationItem item) {
                self.CustomisationItem = item;
            }
        }

        [Restores(CUSTAPPLY, ".ctor")]
        public static void CustomisationApply_Ctor(CMD_Customisation_Apply self) { }

        [Restores(CUSTCLEAR, ".ctor")]
        public static void CustomisationClear_Ctor(CMD_Customisation_ClearCustomClothing self) { }

        [Restores(CUSTCOLOUR, ".ctor")]
        public static void CustomisationColour_Ctor(CMD_Customisation_Colour self) { }
    }
}
