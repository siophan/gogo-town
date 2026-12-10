using Core.Cinematics;using Core.Localization;using Core.Managers.Common;
namespace GGT.Recovery.States {public static class RestoredCinematicControllerLifecycleCodex {
 [Restores("Core.Cinematics.CinematicController","SetSource")]
 public static void Source(CinematicController self,ICinematicSource source,ICinematicData data){CinematicController.__f_m_source(self)=source;CinematicController.__bf_Data(self)=data;var captured=CinematicController.__f_m_source(self);System.Action<ICinematicSequence> ready=self.OnSequenceReady;captured.RequestSequence(ready,CinematicController.__bf_Data(self));}
 [Restores("Core.Cinematics.CinematicController","OnSequenceReady")]
 public static void Ready(CinematicController self,ICinematicSequence sequence){CinematicController.__f_m_sequence(self)=sequence;CinematicController.__f_m_sequence(self).BeginSequence(self);if(CinematicController.__f_m_source(self) is DialogueSO)NetworkMessage_Cinematic.Dispatch(self);else if(CinematicController.__bf_Data(self) is CinematicSequence.Data data)NetworkMessage_Cinematic.Dispatch(data);}
 [Restores("Core.Cinematics.CinematicController","TickSequence")]
 public static void Tick(CinematicController self,float delta){if(CinematicController.__f_m_sequence(self)!=null)CinematicController.__f_m_sequence(self).Tick(self,delta);}
 [Restores("Core.Cinematics.CinematicController","DestroySequence")]
 public static void Destroy(CinematicController self){if(CinematicController.__f_m_sequence(self)!=null){CinematicController.__f_m_source(self).DestroySequence(CinematicController.__f_m_sequence(self));CinematicController.__f_m_sequence(self)=null;}}
 [Restores("Core.Cinematics.CinematicController","OnSequenceEnd")]
 public static void End(CinematicController self){self.DestroySequence();CinematicManager.Instance.OnComplete(CinematicController.__f_m_source(self),true);CinematicManager.Instance.RemoveController(self);}
 [Restores("Core.Managers.Common.CinematicManager","OnComplete")]
 public static void Complete(CinematicManager self,ICinematicSource source,bool completed){self.OnCinematicComplete?.Invoke(source,completed);}
}}
