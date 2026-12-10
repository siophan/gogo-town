using Core.Cinematics;using Core.Debugging;
namespace GGT.Recovery.States {public static class RestoredCinematicParticleEventCodex {
 [Restores("Core.Cinematics.CinematicEvent_PlayPFX","InternalTriggerEvent")]
 public static bool Trigger(CinematicEvent_PlayPFX self){if(self.m_particleSysRoot)self.m_particleSysRoot.Play(true);else Log.Error("Error: no defined PFX data on "+self.gameObject.name,null);return !self.m_waitUntilEnded&&!self.m_isDelayWaiting;}
 [Restores("Core.Cinematics.CinematicEvent_PlayPFX","Tick")]
 public static bool Tick(CinematicEvent_PlayPFX self,float delta){if(self.m_isDelayWaiting)return false;if(!self.m_waitUntilEnded)return true;return !self.m_particleSysRoot.IsAlive(true);}
}}
