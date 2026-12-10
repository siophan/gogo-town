using Core.Audio;

namespace GGT.Recovery.States {
    // Radio leftovers and MusicData (ISIL Radio.txt, MusicData.txt). The rest of Radio was restored by earlier passes.
    public static class R10GameDataRadio {
        [Restores("Radio", "EVENT_OnSaveFailed")]
        public static void Radio_EVENT_OnSaveFailed(Radio self, bool a_obj) { }

        [Restores("Radio", "EVENT_OnSaveSuccess")]
        public static void Radio_EVENT_OnSaveSuccess(Radio self) { }

        [Restores("Core.Audio.MusicData", ".ctor")]
        public static void MusicData_Ctor(MusicData self) {
            self.volumeMod = 1f;
        }

        [Restores("Core.Audio.MusicData", "GetArtistString")]
        public static string MusicData_GetArtistString(MusicData self) {
            if (self.Artist != null) {
                if (!string.IsNullOrEmpty(self.Artist.ArtistDisplayName)) return self.Artist.ArtistDisplayName;
                return self.Artist.name;
            }
            return self.name;
        }

        [Restores("Core.Audio.MusicData", "GetTrackString")]
        public static string MusicData_GetTrackString(MusicData self) {
            if (string.IsNullOrEmpty(self.TrackName)) return self.name;
            return self.TrackName;
        }
    }
}
