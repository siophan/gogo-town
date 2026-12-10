using Core.Actors.Modules;
using Core.Audio;
using Core.Common;

namespace GGT.Recovery.States
{
    public static class RestoredObjectSoundDataCodex
    {
        [Restores("Core.Audio.SoundData_Item", "GetSFXByType")]
        public static SoundData GetItemSound(SoundData_Item self, SoundData_Item.ItemSoundType type)
        {
            switch (type)
            {
                case SoundData_Item.ItemSoundType.PICKUP:
                    return self.m_genericPickup;
                case SoundData_Item.ItemSoundType.DROP:
                    return self.m_genericDrop;
                case SoundData_Item.ItemSoundType.HIT_SURFACE:
                    return self.m_genericHitSurface;
                case SoundData_Item.ItemSoundType.HIT_BACKPACK:
                    return self.m_genericHitBackpack;
                default:
                    return null;
            }
        }

        [Restores("Core.Actors.Modules.AudioEventModule", "GetOrElse")]
        public static SoundData GetMappedSound(AudioEventModule self, Tag tag, SoundData fallback)
        {
            var entries = AudioEventModule.__f_m_audioEventMap(self);
            for (int index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                if (entry.m_tag == tag)
                    return entry.m_sound;
            }
            return fallback;
        }
    }
}
