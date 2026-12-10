using System;
using System.Text;
using Core.Achievements;
using Core.Calendar;
using Core.GameData;
using Core.Level;
using Core.Managers;
using Core.Saving;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredLiveSaveMetadataCodex
    {
        private const string Target = "Core.Saving.SaveMetaData";

        [Restores(Target, "Generate")]
        public static void Populate(ref SaveMetaData meta)
        {
            meta.Date = DateTime.Now.ToFileTimeUtc();
            var data = GameDataManager.Instance;
            meta.WorldDataGUID = GameModeData.Instance.__f_m_activeWorldData(data.m_worldInstanceData).GUID;
            var time = CalendarManager.Instance.m_time;
            meta.Day = time.DayCount;
            meta.Hour = time.Hour;
            meta.Minute = time.Minute;
            meta.TownieCount = Singleton<AchievementStats>.Instance.GetCount((AchievementStatUnlock.ECode)25, null);
            // The native interface call uses slot zero (GlobalScore) for the persisted leaderboard field.
            meta.LeaderboardPosition = GameDataManager.Instance.m_leaderboard.GlobalScore;
        }

        [Restores(Target, "GenerateMetaData")]
        public static byte[] Encode(out SaveMetaData data)
        {
            var meta = new SaveMetaData();
            meta.Generate();
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(meta));
            data = meta;
            return bytes;
        }
    }
}
