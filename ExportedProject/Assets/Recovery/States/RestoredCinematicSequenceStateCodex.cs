using Core.Cinematics;using Core.Actors.Modules;
namespace GGT.Recovery.States {public static class RestoredCinematicSequenceStateCodex {
 [Restores("Core.Cinematics.CinematicSequence","get_CurrentBeat")]
 public static CinematicSequence.SequenceBeat Current(CinematicSequence self)=>self.m_sequenceBeats[self.beatIDX];
 [Restores("Core.Cinematics.CinematicSequence","IsWaiting")]
 public static bool Waiting(CinematicSequence self)=>self.CurrentBeat.IsWaiting();
 [Restores("Core.Cinematics.CinematicSequence","Next")]
 public static void Next(CinematicSequence self){self.beatIDX=unchecked(self.beatIDX+1);}
 [Restores("Core.Cinematics.CinematicSequence","IsEnded")]
 public static bool Ended(CinematicSequence self)=>self.beatIDX>=self.m_sequenceBeats.Length;
 [Restores("Core.Cinematics.CinematicSequence","SetLevelPosition")]
 public static void Position(CinematicSequence self,PositionModule.Component.LevelPosition value){self.m_targetPosition=value;}
}}
