using System;using Core.Cinematics;using Core.Localization;using Core.Managers;using Core.GameData;using Core.GameData.Data;using Seq=Core.Cinematics.DialogueCinematic.Sequence;
namespace GGT.Recovery.States {public static class RestoredDialogueSequenceFoundationCodex {
 [Restores("DialogueSO","GetStrings")]
 public static LocalizedString[] Strings(DialogueSO self)=>self.Strings;
 [Restores("DialogueSO","RequestSequence")]
 public static void Request(DialogueSO self,Action<ICinematicSequence> ready,ICinematicData data){var instance=new Seq(self,data);ready?.Invoke(instance);}
 [Restores("Core.Cinematics.DialogueCinematic/Sequence",".ctor")]
 public static void Init(Seq self,DialogueSO source,ICinematicData data){Seq.__f_m_strings(self)=source.GetStrings();if(data is Seq.Data payload)Seq.__f_m_data(self)=payload;}
 [Restores("Core.Cinematics.DialogueCinematic/Sequence",".ctor")]
 public static void Init(Seq self,LocalizedString[] strings,ICinematicData data){Seq.__f_m_strings(self)=strings;if(data is Seq.Data payload)Seq.__f_m_data(self)=payload;}
 [Restores("Core.Cinematics.DialogueCinematic/Sequence","get_Speaker")]
 public static LocalizedString Speaker(Seq self)=>Seq.__f_m_data(self)!=null?Seq.__f_m_data(self).Speaker:new LocalizedString("NPCNames/Boss");
 [Restores("Core.Cinematics.DialogueCinematic/Sequence","BeginSequence")]
 public static void BeginAsset(Seq self,CinematicSequenceSO source){if(ReferenceEquals(source,null))throw new NullReferenceException();Seq.__f_m_activeSequence(self)=source.CreateInstance();Seq.__f_m_activeSequence(self).Begin(Seq.__f_m_controller(self));}
 [Restores("Core.Cinematics.DialogueCinematic/Sequence","MarkAsSeen")]
 public static void Seen(Seq self){if(Seq.__f_m_source(self)&&GameDataManager.Instance.TryGetData<GameData_ConversationHistory>(out var history))history.MarkCinematicDialogueAsSeen(Seq.__f_m_source(self));}
}}
