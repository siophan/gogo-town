using Core.Audio;
using Core.Cinematics;
using Core.Cinematics.Events;
using Instance = Core.Cinematics.Events.CE_PlaySound.Instance;
using BaseInstance = Core.Cinematics.CinematicEventBase<Core.Cinematics.Events.CE_PlaySound, Core.Cinematics.Events.CE_PlaySound.Instance>._Instance;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicPlaySoundCodex
    {
        [Restores("Core.Cinematics.CinematicEvent_PlaySound", ".ctor")]
        public static void ConstructComponent(CinematicEvent_PlaySound self)
        {
            self.m_maxPlayTime = -1f;
        }

        [Restores("Core.Cinematics.CinematicEvent_PlaySound", "GetEventInternal")]
        public static ICinematicEvent GetEvent(CinematicEvent_PlaySound self, CinematicController controller)
        {
            return new CE_PlaySound(self.m_soundToPlay, self.m_maxPlayTime).GetEvent(controller);
        }

        [Restores("Core.Cinematics.Events.CE_PlaySound", ".ctor")]
        public static void Construct(CE_PlaySound self)
        {
            CE_PlaySound.__f_m_maxPlayTime(self) = -1f;
        }

        [Restores("Core.Cinematics.Events.CE_PlaySound", ".ctor")]
        public static void Construct(CE_PlaySound self, SoundData sound, float maxPlayTime)
        {
            CE_PlaySound.__f_m_maxPlayTime(self) = -1f;
            CE_PlaySound.__f_m_soundToPlay(self) = sound;
            CE_PlaySound.__f_m_maxPlayTime(self) = maxPlayTime;
        }

        [Restores("Core.Cinematics.Events.CE_PlaySound/Instance", "InternalTriggerEvent")]
        public static bool Trigger(Instance self)
        {
            if (CE_PlaySound.__f_m_soundToPlay(self.Source))
            {
                Instance.__f_m_activeEvent(self) = AudioManager.Instance.PlaySoundGlobal(
                    CE_PlaySound.__f_m_soundToPlay(self.Source), true, false);
                float duration = AudioManager.AudioEvent.__f_m_clip(Instance.__f_m_activeEvent(self)).length;
                Instance.__f_m_endTimer(self) = duration;
                float maximum = CE_PlaySound.__f_m_maxPlayTime(self.Source);
                if (maximum > 0f)
                    Instance.__f_m_endTimer(self) = duration > maximum ? maximum : duration;
            }

            if (BaseInstance.__f_m_waitUntilEnded(self))
                return false;
            return !(BaseInstance.__f_m_triggerDelay(self) > 0f);
        }

        [Restores("Core.Cinematics.Events.CE_PlaySound/Instance", "TickInternal")]
        public static bool Tick(Instance self, float delta)
        {
            Instance.__f_m_endTimer(self) -= delta;
            if (!BaseInstance.__f_m_waitUntilEnded(self))
                return true;
            return Instance.__f_m_endTimer(self) <= 0f;
        }

        [Restores("Core.Cinematics.Events.CE_PlaySound/Instance", "OnEventComplete")]
        public static void Complete(Instance self)
        {
            if (Instance.__f_m_activeEvent(self) == null)
                return;
            if (CE_PlaySound.__f_m_maxPlayTime(self.Source) > 0f)
            {
                AudioManager.Instance.TerminateEvent(Instance.__f_m_activeEvent(self));
                Instance.__f_m_activeEvent(self) = null;
            }
        }
    }
}
