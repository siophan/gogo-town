using System;
using Core.UI.Menus.WhatsNew;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredWhatsNewPersistenceCodex
    {
        private const string Target = "Core.UI.Menus.WhatsNew.WhatsNewSO";

        [Restores(Target, "OnGameStart")]
        public static void BeginGame()
        {
            WhatsNewSO.s_seenThisRun.Seen.Clear();
        }

        [Restores(Target, "OnGameExit")]
        public static void EndGame()
        {
            WhatsNewSO.s_seenThisRun.Seen.Clear();
        }

        [Restores(Target, "TrySave")]
        public static void TrySave()
        {
            if (WhatsNewSO.s_isDirty)
            {
                WhatsNewSO.SaveWhatsNewSeenState();
                WhatsNewSO.s_isDirty = false;
            }
        }

        [Restores(Target, "SaveWhatsNewSeenState")]
        public static void Save()
        {
            string text = string.Empty;
            try
            {
                text = JsonUtility.ToJson(WhatsNewSO.s_seen);
            }
            catch (Exception error)
            {
                Debug.LogError(string.Format("Failed encoding seen state: {0}", error));
            }
            SerializationManager.Instance.SaveOptionsAsync(WhatsNewSO.FileName, text, null, null);
        }

        [Restores(Target, "LoadWhatsNewSeenState")]
        public static void Load()
        {
            WhatsNewSO.Loaded = false;
            SerializationManager.Instance.LoadOptionsAsync(WhatsNewSO.FileName, WhatsNewSO.EVENT_OnFailed, WhatsNewSO.EVENT_OnSuccess);
        }

        [Restores(Target, "EVENT_OnFailed")]
        public static void Failed(bool result)
        {
            WhatsNewSO.s_seen.Seen.Clear();
            WhatsNewSO.Loaded = true;
        }

        [Restores(Target, "EVENT_OnSuccess")]
        public static void Succeeded(string text)
        {
            WhatsNewSO.s_seen.Seen.Clear();
            try
            {
                WhatsNewSO.s_seen = JsonUtility.FromJson<WhatsNewSO.SeenState>(text);
            }
            catch (Exception error)
            {
                Debug.LogError(string.Format("Failed decoding seen state: {0}", error));
            }
            WhatsNewSO.Loaded = true;
        }
    }
}
