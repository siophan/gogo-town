using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.PlayerModules;
using Core.Commands;
using Core.Common;
using Core.Debugging;
using Core.Grids;
using Core.Items;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Mascot;
using Core.Networking;
using Core.Networking.Messages;
using Core.NPC;
using Core.Player;
using Core.Tools.Extensions;
using Core.UI.Customisation;
using Core.Utils;
using Core.Visuals;
using UnityEngine.Pool;
using DSO = Core.UI.Customisation.CustomisationDataSO;
using SeenObjects = System.Collections.Generic.Dictionary<Core.Utils.UID, System.Collections.Generic.HashSet<Core.Common.ScriptableObjectWithGUID>>;
using SwatchRef = Core.Common.UIDCollectionBase<Core.GFX.Colours.ColourSwatchCollectionSO.Swatch>.Ref;

namespace GGT.Recovery.Menus {
    // The command layer under the customisation menu, translated from native code
    // (Recovery/native-analysis/IsilDump/DWC.Core/Core/Commands/{CommandBase,CommandPool`1,CMD_Customisation_Apply,
    // CMD_Customisation_Colour,CMD_Customisation_ClearCustomClothing,CMD_OnCustomisationComplete,CMD_MarkAsSeen}.txt).
    //
    // A command is taken from CommandPool<T>, filled in by its static Run, and executed: CommandBase.Execute checks
    // the player id (1..4, actor exists), ValidateInternal and CanExecute, then either sends the command to the
    // server (online co-op client) or runs ExecuteInternal locally; disposing the PooledObject returns it to the pool.
    //
    // Not restored on purpose:
    // - methods whose native body equals the placeholder: every .ctor here (CommandBase..ctor is empty, the CMD_*
    //   constructors only chain to it), CommandPool`1.Pool_OnGet / Pool_OnRelease / Pool_OnDestroy (empty),
    //   CommandBase.get_OnePerTick (false), CommandBase.LogMsg (empty);
    // - the network side: Serialize / DeserializeMessage / SerializeInternal / DeserializeMessageInternal /
    //   ExecuteServerCommand, and CommandBase.LogCommand / IsOnCooldown (+ CommandHistory), which Execute only
    //   reaches on an online co-op client.
    public static class RestoredCustomisationMenu5 {
        // ================= CommandPool<TCommand> =================
        const string T_Pool = "Core.Commands.CommandPool`1";

        [Restores(T_Pool, ".cctor")]
        public static void CommandPool_Cctor<TCommand>() where TCommand : CommandBase, new() {
            CommandPool<TCommand>.__f_s_pool() = new ObjectPool<TCommand>(
                CommandPool<TCommand>.Pool_OnCreate, CommandPool<TCommand>.Pool_OnGet,
                CommandPool<TCommand>.Pool_OnRelease, CommandPool<TCommand>.Pool_OnDestroy,
                true, 10, 10000);
        }

        [Restores(T_Pool, "Pool_OnCreate")]
        public static TCommand CommandPool_OnCreate<TCommand>() where TCommand : CommandBase, new() => new TCommand();

        [Restores(T_Pool, "Get")]
        public static TCommand CommandPool_Get<TCommand>() where TCommand : CommandBase, new() =>
            CommandPool<TCommand>.__f_s_pool().Get();

        // Native inlines ObjectPool<T>.Get(out T): the pooled handle wraps the instance and the pool.
        [Restores(T_Pool, "Get")]
        public static PooledObject<TCommand> CommandPool_GetPooled<TCommand>(int a_playerId, out TCommand a_value) where TCommand : CommandBase, new() {
            PooledObject<TCommand> pooled = CommandPool<TCommand>.__f_s_pool().Get(out a_value);
            a_value.PlayerId = a_playerId;
            return pooled;
        }

        [Restores(T_Pool, "Release")]
        public static void CommandPool_Release<TCommand>(TCommand a_value) where TCommand : CommandBase, new() =>
            CommandPool<TCommand>.__f_s_pool().Release(a_value);

        // ================= CommandBase =================
        const string T_Base = "Core.Commands.CommandBase";

        [Restores(T_Base, ".cctor")]
        public static void CommandBase_Cctor() => CommandBase.__f_s_commandHistory() = new Dictionary<int, CommandHistory>();

        [Restores(T_Base, "get_CanRunLocally")]
        public static bool CommandBase_get_CanRunLocally() => !NetworkState.IsOnlineCoopClient;

        [Restores(T_Base, "CanExecute")]
        public static bool CommandBase_CanExecute(CommandBase self) => true;

        [Restores(T_Base, "Validate")]
        public static bool CommandBase_Validate(CommandBase self) {
            if (self.PlayerId < 1 || self.PlayerId > 4) return false;
            if (!SingletonManager<ActorManager>.Instance.HasActor(self.PlayerId, true)) return false;
            return self.ValidateInternal();
        }

        [Restores(T_Base, "Execute")]
        public static bool CommandBase_Execute(CommandBase self) {
            if (self.PlayerId >= 1 && self.PlayerId <= 4
                && SingletonManager<ActorManager>.Instance.HasActor(self.PlayerId, true)
                && self.ValidateInternal()) {
                if (!self.CanExecute()) return false;
                if (NetworkState.IsOnlineCoopClient) {
                    INetworkMessage.SendToServer(self.NetworkMessageType, self, self.OnePerTick, self.PlayerId);
                    CommandBase.LogCommand(self.PlayerId, self.NetworkMessageType);
                    return true;
                }
                self.ExecuteInternal();
                return true;
            }
            Log.Error(LogFilters.NetworkCommand, "Failed validation for " + TypeExtensions.GetFriendlyName(self.GetType()), null);
            return false;
        }

        // ================= CMD_Customisation_Apply =================
        const string T_Apply = "Core.Commands.CMD_Customisation_Apply";

        [Restores(T_Apply, "Run")]
        public static void Apply_Run(int a_playerId, int a_target, ICustomisationItem a_item) {
            using (CommandPool<CMD_Customisation_Apply>.Get(a_playerId, out CMD_Customisation_Apply command)) {
                command.Target = a_target;
                command.CustomisationItem = a_item;
                command.Execute();
            }
        }

        [Restores(T_Apply, "get_NetworkMessageType")]
        public static NetworkMessage.MessageType Apply_get_NetworkMessageType(CMD_Customisation_Apply self) =>
            NetworkMessage.MessageType.CUSTOMISATION_APPLY;

        [Restores(T_Apply, "ValidateInternal")]
        public static bool Apply_ValidateInternal(CMD_Customisation_Apply self) => self.CustomisationItem is ScriptableObjectWithGUID;

        [Restores(T_Apply, "ExecuteInternal")]
        public static void Apply_ExecuteInternal(CMD_Customisation_Apply self) => self.CustomisationItem.Apply(self.Target);

        // ================= CMD_Customisation_Colour =================
        const string T_Colour = "Core.Commands.CMD_Customisation_Colour";

        [Restores(T_Colour, "Run")]
        public static void Colour_Run(int a_playerId, int a_targetId, SwatchRef a_colour, DSO.ColourSection a_colourSection) {
            using (CommandPool<CMD_Customisation_Colour>.Get(a_playerId, out CMD_Customisation_Colour command)) {
                command.TargetId = a_targetId;
                command.Colour = a_colour;
                command.IsClear = false;
                command.ColourType = a_colourSection.m_colourInfo.ColourType;
                command.ColouredElement = a_colourSection.m_colourInfo.ColouredElement;
                command.PaletteIndex = a_colourSection.m_colourInfo.PaletteIndex;
                command.Execute();
            }
        }

        [Restores(T_Colour, "Run")]
        public static void Colour_RunClear(int a_playerId, int a_targetId, DSO.ColourSection a_colourSection) {
            using (CommandPool<CMD_Customisation_Colour>.Get(a_playerId, out CMD_Customisation_Colour command)) {
                command.TargetId = a_targetId;
                command.IsClear = true;
                command.ColourType = a_colourSection.m_colourInfo.ColourType;
                command.ColouredElement = a_colourSection.m_colourInfo.ColouredElement;
                command.PaletteIndex = a_colourSection.m_colourInfo.PaletteIndex;
                command.Execute();
            }
        }

        [Restores(T_Colour, "get_NetworkMessageType")]
        public static NetworkMessage.MessageType Colour_get_NetworkMessageType(CMD_Customisation_Colour self) =>
            NetworkMessage.MessageType.CUSTOMISATION_COLOUR;

        [Restores(T_Colour, "ValidateInternal")]
        public static bool Colour_ValidateInternal(CMD_Customisation_Colour self) => true;

        [Restores(T_Colour, "ExecuteInternal")]
        public static void Colour_ExecuteInternal(CMD_Customisation_Colour self) {
            if (self.IsClear) self.Clear();
            else self.Apply();
        }

        // Targets 1..4 are players (their NPCDefinitionModule custom clothing data); anything else is the mascot.
        [Restores(T_Colour, "Apply")]
        public static void Colour_Apply(CMD_Customisation_Colour self) {
            NPCDefinitionModule.Component component = default;
            NPCVisualData data;
            if (self.TargetId >= 1 && self.TargetId <= 4) {
                component = NPCDefinitionModule.Component.Components.Get(self.TargetId);
                data = NPCDefinitionModule.Component.__f_m_customClothing(ref component);
            } else {
                data = SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit().GetVisualData;
            }
            // Native has the body of Apply(NPCVisualData) inlined here.
            self.Apply(data);
            if (self.TargetId >= 1 && self.TargetId <= 4) {
                component.RebuildOpStack();
                component.Commit(true);
            } else {
                SingletonManager<MascotManager>.Instance.PostColourChange();
            }
        }

        [Restores(T_Colour, "Apply")]
        public static void Colour_Apply(CMD_Customisation_Colour self, NPCVisualData a_data) {
            switch (self.ColourType) {
                case DSO.ColourSection.EColourType.NPCElement:
                    a_data.SetCustomColour(self.ColouredElement, self.Colour);
                    break;
                case DSO.ColourSection.EColourType.Palette:
                    if (self.PaletteIndex >= 3)
                        throw new ArgumentOutOfRangeException(string.Format("Only 3 colours supported, invalid index:{0}", self.PaletteIndex));
                    a_data.SetCustomColour(self.Colour, self.PaletteIndex);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Native Clear only edits the data: unlike Apply it neither rebuilds the op stack / commits the component
        // nor notifies the mascot manager.
        [Restores(T_Colour, "Clear")]
        public static void Colour_Clear(CMD_Customisation_Colour self) {
            NPCVisualData data;
            if (self.TargetId >= 1 && self.TargetId <= 4) {
                var component = NPCDefinitionModule.Component.Components.Get(self.TargetId);
                data = NPCDefinitionModule.Component.__f_m_customClothing(ref component);
            } else {
                data = SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit().GetVisualData;
            }
            switch (self.ColourType) {
                case DSO.ColourSection.EColourType.NPCElement: {
                    // NPCVisualData.ClearCustomColour(EColouredElement), inlined in native.
                    var colours = NPCVisualData.__f_m_customColours(data);
                    if (colours != null) colours.Remove(self.ColouredElement);
                    break;
                }
                case DSO.ColourSection.EColourType.Palette: {
                    if (self.PaletteIndex >= 3)
                        throw new ArgumentOutOfRangeException(string.Format("Only 3 colours supported, invalid index:{0}", self.PaletteIndex));
                    // NPCVisualData.ClearCustomColour(int), inlined in native.
                    var palette = NPCVisualData.__f_m_customPalette(data);
                    if (palette != null) {
                        palette.Remove(self.PaletteIndex);
                        data.RegenerateCustomPalette();
                    }
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ================= CMD_Customisation_ClearCustomClothing =================
        const string T_Clear = "Core.Commands.CMD_Customisation_ClearCustomClothing";

        [Restores(T_Clear, "Run")]
        public static void Clear_Run(int a_playerId, int a_actorId, ActorVisualHumanBase.BodyItemType a_type) {
            using (CommandPool<CMD_Customisation_ClearCustomClothing>.Get(a_playerId, out CMD_Customisation_ClearCustomClothing command)) {
                command.ActorId = a_actorId;
                CMD_Customisation_ClearCustomClothing.__f_m_type(command) = CMD_Customisation_ClearCustomClothing.EType.BodyType;
                command.BodyType = a_type;
                command.Execute();
            }
        }

        [Restores(T_Clear, "Run")]
        public static void Clear_Run(int a_playerId, int a_actorId, ActorVisualHumanBase.EBodyMaterialType a_type) {
            using (CommandPool<CMD_Customisation_ClearCustomClothing>.Get(a_playerId, out CMD_Customisation_ClearCustomClothing command)) {
                command.ActorId = a_actorId;
                CMD_Customisation_ClearCustomClothing.__f_m_type(command) = CMD_Customisation_ClearCustomClothing.EType.BodyMaterialType;
                command.MaterialType = a_type;
                command.Execute();
            }
        }

        [Restores(T_Clear, "Run")]
        public static void Clear_Run(int a_playerId, int a_actorId, MascotElementType a_type) {
            using (CommandPool<CMD_Customisation_ClearCustomClothing>.Get(a_playerId, out CMD_Customisation_ClearCustomClothing command)) {
                command.ActorId = a_actorId;
                CMD_Customisation_ClearCustomClothing.__f_m_type(command) = CMD_Customisation_ClearCustomClothing.EType.MascotType;
                command.MascotType = a_type;
                command.Execute();
            }
        }

        [Restores(T_Clear, "get_NetworkMessageType")]
        public static NetworkMessage.MessageType Clear_get_NetworkMessageType(CMD_Customisation_ClearCustomClothing self) =>
            NetworkMessage.MessageType.CUSTOMISATION_CLEAR;

        [Restores(T_Clear, "ValidateInternal")]
        public static bool Clear_ValidateInternal(CMD_Customisation_ClearCustomClothing self) => true;

        [Restores(T_Clear, "ExecuteInternal")]
        public static void Clear_ExecuteInternal(CMD_Customisation_ClearCustomClothing self) => self.Apply();

        // Native has the three Apply_* bodies inlined in the switch.
        [Restores(T_Clear, "Apply")]
        public static void Clear_Apply(CMD_Customisation_ClearCustomClothing self) {
            switch (CMD_Customisation_ClearCustomClothing.__f_m_type(self)) {
                case CMD_Customisation_ClearCustomClothing.EType.BodyType: self.Apply_Clothing(); break;
                case CMD_Customisation_ClearCustomClothing.EType.BodyMaterialType: self.Apply_Material(); break;
                case CMD_Customisation_ClearCustomClothing.EType.MascotType: self.Apply_Mascot(); break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(T_Clear, "Apply_Clothing")]
        public static void Clear_Apply_Clothing(CMD_Customisation_ClearCustomClothing self) {
            if (!NPCDefinitionModule.Component.Components.TryGet(self.ActorId, out NPCDefinitionModule.Component component)) return;
            NPCDefinitionModule.Component.__f_m_customClothing(ref component).ClearClothingTemplate(self.BodyType);
            component.RebuildOpStack();
            component.Commit(true);
        }

        [Restores(T_Clear, "Apply_Material")]
        public static void Clear_Apply_Material(CMD_Customisation_ClearCustomClothing self) {
            if (!NPCDefinitionModule.Component.Components.TryGet(self.ActorId, out NPCDefinitionModule.Component component)) return;
            component.ClearMaterialTemplate(self.MaterialType);
            component.Commit(true);
        }

        [Restores(T_Clear, "Apply_Mascot")]
        public static void Clear_Apply_Mascot(CMD_Customisation_ClearCustomClothing self) {
            SingletonManager<MascotManager>.Instance.SetElement(self.MascotType, null);
            SingletonManager<MascotManager>.Instance.RebuildMascot();
        }

        // ================= CMD_OnCustomisationComplete =================
        const string T_Complete = "Core.Commands.CMD_OnCustomisationComplete";

        [Restores(T_Complete, "Run")]
        public static void Complete_Run(int a_playerId) {
            using (CommandPool<CMD_OnCustomisationComplete>.Get(a_playerId, out CMD_OnCustomisationComplete command)) {
                command.Execute();
            }
        }

        [Restores(T_Complete, "get_NetworkMessageType")]
        public static NetworkMessage.MessageType Complete_get_NetworkMessageType(CMD_OnCustomisationComplete self) =>
            NetworkMessage.MessageType.CUSTOMISATION_COMPLETE;

        [Restores(T_Complete, "ValidateInternal")]
        public static bool Complete_ValidateInternal(CMD_OnCustomisationComplete self) => true;

        // Drops the customisation action map and moves the player to a safe spawn on the primary level.
        [Restores(T_Complete, "ExecuteInternal")]
        public static void Complete_ExecuteInternal(CMD_OnCustomisationComplete self) {
            var actionMap = ActionMapModule.Component.Components.Get(self.PlayerId);
            actionMap.PopMap(null);
            actionMap.Commit(true);

            var primary = GameModeData.ExpectedPrimaryLevel;
            if (!SingletonManager<GridManager>.Instance.TryGetFirstLevelGrid(primary, out GridManager.Grid _))
                throw new Exception("Dear god cant find primary level..");
            PositionModule.Component.SetPosition(self.PlayerId, PlayerManager.GetSafePlayerSpawnPosition(), true, true, true);
        }

        // ================= CMD_MarkAsSeen =================
        const string T_Seen = "Core.Commands.CMD_MarkAsSeen";

        [Restores(T_Seen, ".cctor")]
        public static void Seen_Cctor() => CMD_MarkAsSeen.__f_s_pendingSeen() = new Dictionary<int, SeenObjects>();

        [Restores(T_Seen, "AddToPendingSeen")]
        public static void Seen_AddToPendingSeen(int a_playerId, ScriptableObjectWithGUID a_so) =>
            CMD_MarkAsSeen.AddToPendingSeen(a_playerId, UID.Invalid, a_so);

        [Restores(T_Seen, "AddToPendingSeen")]
        public static void Seen_AddToPendingSeen(int a_playerId, UID a_type, ScriptableObjectWithGUID a_so) {
            CMD_MarkAsSeen.__f_s_pendingSeen().TryAdd(a_playerId, new SeenObjects());
            SeenObjects pending = CMD_MarkAsSeen.__f_s_pendingSeen()[a_playerId];
            pending.TryAdd(a_type, new HashSet<ScriptableObjectWithGUID>());
            pending[a_type].Add(a_so);
        }

        [Restores(T_Seen, "SendPendingSeen")]
        public static void Seen_SendPendingSeen(int a_playerId) {
            if (!CMD_MarkAsSeen.__f_s_pendingSeen().TryGetValue(a_playerId, out SeenObjects pending)) return;
            if (pending.Count == 0) return;
            CMD_MarkAsSeen.Run(a_playerId, pending);
            CMD_MarkAsSeen.__f_s_pendingSeen()[a_playerId].Clear();
        }

        [Restores(T_Seen, "Run")]
        public static void Seen_Run(int a_playerId, SeenObjects a_so) {
            using (CommandPool<CMD_MarkAsSeen>.Get(a_playerId, out CMD_MarkAsSeen command)) {
                CMD_MarkAsSeen.__f_m_objects(command) = a_so;
                command.Execute();
            }
        }

        [Restores(T_Seen, "get_NetworkMessageType")]
        public static NetworkMessage.MessageType Seen_get_NetworkMessageType(CMD_MarkAsSeen self) =>
            NetworkMessage.MessageType.MARK_AS_SEEN;

        [Restores(T_Seen, "ValidateInternal")]
        public static bool Seen_ValidateInternal(CMD_MarkAsSeen self) => CMD_MarkAsSeen.__f_m_objects(self) != null;

        [Restores(T_Seen, "ExecuteInternal")]
        public static void Seen_ExecuteInternal(CMD_MarkAsSeen self) =>
            SeenDataModule.Component.MarkAsSeen<ScriptableObjectWithGUID>(self.PlayerId, CMD_MarkAsSeen.__f_m_objects(self));
    }
}
