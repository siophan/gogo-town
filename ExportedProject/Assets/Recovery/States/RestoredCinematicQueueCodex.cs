using Core.Cinematics;using Core.Localization;using Core.Managers.Common;
namespace GGT.Recovery.States {public static class RestoredCinematicQueueCodex {
 [Restores("Core.Managers.Common.CinematicManager/QueuedCinematic",".ctor")]
 public static void Ctor(CinematicManager.QueuedCinematic self,ICinematicSource source){self.Source=source;}
 [Restores("Core.Managers.Common.CinematicManager/QueuedCinematic",".ctor")]
 public static void Ctor(CinematicManager.QueuedCinematic self,ICinematicSource source,ICinematicData data){self.Source=source;self.Data=data;}
 [Restores("Core.Managers.Common.CinematicManager","get_HasQueuedCinematic")]
 public static bool Has(CinematicManager self)=>self.m_queuedCinematics.Count>0;
 [Restores("Core.Managers.Common.CinematicManager","DropQueuedCinematic")]
 public static void Drop(CinematicManager self){if(self.m_queuedCinematics.Count>0)self.m_queuedCinematics.Dequeue();}
 [Restores("Core.Managers.Common.CinematicManager","IsQueued")]
 public static bool Contains(CinematicManager self,ICinematicSource source){if(source==null)return false;foreach(var item in self.m_queuedCinematics)if(object.ReferenceEquals(item.Source,source))return true;return false;}
 [Restores("Core.Managers.Common.CinematicManager","QueuePlayCinematic")]
 public static bool Enqueue(CinematicManager self,ICinematicSource source,ICinematicData data){if(source==null)return false;var queue=self.m_queuedCinematics;var item=new CinematicManager.QueuedCinematic(source,data);queue.Enqueue(item);return true;}
 [Restores("Core.Managers.Common.CinematicManager","QueueDialogue")]
 public static void Dialogue(CinematicManager self,DialogueSO source,DialogueCinematic.Sequence.Data data){self.QueuePlayCinematic(source,data);}
 [Restores("Core.Managers.Common.CinematicManager","DequeueNextCinematic")]
 public static void Dequeue(CinematicManager self){var item=self.m_queuedCinematics.Dequeue();var controller=new CinematicController();controller.SetSource(item.Source,item.Data);self.m_activeCinematic=controller;}
 [Restores("Core.Managers.Common.CinematicManager","ClearAllActiveControllers")]
 public static void Clear(CinematicManager self){if(self.m_activeCinematic!=null){self.m_activeCinematic.DestroySequence();self.m_activeCinematic=null;}}
}}
