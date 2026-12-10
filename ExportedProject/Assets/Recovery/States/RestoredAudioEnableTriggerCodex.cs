using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredAudioEnableTriggerCodex
    {
        [Restores("Core.Audio.OnEnableAudioTrigger", ".ctor")]
        public static void Construct(OnEnableAudioTrigger self)
        {
            self.m_preventDuplicates = true;
        }

        [Restores("Core.Audio.OnEnableAudioTrigger", "OnEnable")]
        public static void Enable(OnEnableAudioTrigger self)
        {
            AudioManager.Instance.PlaySoundPositional(
                self.transform.position, self.m_soundData, self.m_preventDuplicates, false);
        }
    }
}
