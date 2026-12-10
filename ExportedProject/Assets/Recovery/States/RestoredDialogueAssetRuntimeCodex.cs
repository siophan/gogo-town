using Core.Actors;
using Core.Actors.Modules;
using Core.Cinematics;
using Core.Dialogue;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.Managers.Common;
using Core.Serialization;
using Core.UI.Menus.Dialogue;
using Core.Utils;
using UnityEngine;
using Data = Core.Cinematics.DialogueCinematic.Sequence.Data;

namespace GGT.Recovery.States
{
    public static class RestoredDialogueAssetRuntimeCodex
    {
        private const string SequenceData = "Core.Cinematics.DialogueCinematic/Sequence/Data";

        [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue", "ShowDialogue")]
        public static void ShowActor(UIV_StandaloneDialogue self, LocalizedString[] lines, int actorId)
        {
            self.m_activeDialogue = lines;
            var speaker = ActorUtils.GetActorName(actorId, false);
            DialogueStyle style = null;
            if (DialogueModule.Component.Components.TryGet(actorId, out var dialogue))
            {
                style = dialogue.Source.Style;
                var position = PositionModule.Component.Components.Get(actorId).UnityWorldPosition;
                self.m_dialogue.SetWorldAttach(position + dialogue.Source.UIOffset + Vector3.up);
            }
            else
            {
                self.m_dialogue.SetScreenAttach();
            }
            self.ShowDialogueInternal(lines, speaker, style);
        }

        [Restores("Core.Dialogue.DialogueSO_Random", "GetStrings")]
        public static LocalizedString[] Choose(DialogueSO_Random self)
        {
            if (!GameDataManager.Instance.TryGetData<GameData_ConversationHistory>(out var history) ||
                !history.HasSeen(self) || self.AlternativeStrings.Length == 0) return self.Strings;
            return self.AlternativeStrings[Rando.global.Next(self.AlternativeStrings.Length)].Strings;
        }

        [Restores(SequenceData, "WriteNetworkData")]
        public static void Write(ICinematicData data, SerializerNetworkWrite writer)
        {
            if (data is Data dialogue)
            {
                writer.BinaryWriter.Write(dialogue.SourceActor);
                writer.BinaryWriter.WriteUID(dialogue.Speaker.GUID);
            }
        }

        [Restores(SequenceData, "ReadNetworkData")]
        public static Data Read(SerializerNetworkRead reader)
        {
            return new Data {
                SourceActor = reader.BinaryReader.ReadInt32(),
                Speaker = new LocalizedString(reader.BinaryReader.ReadUID())
            };
        }

        [Restores("DialogueSO", "WriteNetworkData")]
        public static void WriteAsset(DialogueSO self, ICinematicData data, SerializerNetworkWrite writer)
        {
            Data.WriteNetworkData(data, writer);
        }

        [Restores("DialogueSO", "ReadNetworkData")]
        public static ICinematicData ReadAsset(DialogueSO self, SerializerNetworkRead reader)
        {
            return Data.ReadNetworkData(reader);
        }

        [Restores("DialogueSO", "DEBUG_TriggerAsCinematic")]
        public static void Queue(DialogueSO self)
        {
            var data = new Data { SourceActor = -1, Speaker = new LocalizedString("NPCNames/Boss") };
            CinematicManager.Instance.QueuePlayCinematic(self, data);
        }
    }
}
