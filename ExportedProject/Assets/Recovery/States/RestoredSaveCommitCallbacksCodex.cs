using Core.Saving;

namespace GGT.Recovery.States
{
    // Bodies of the two original captured callbacks. The original closure methods
    // receive a narrow Cecil forwarder because their names cannot be expressed in C#.
    public static class RestoredSaveCommitCallbacksCodex
    {
        public static void Failed(LoadSaveManager self, LoadSaveManager.PendingSaveCommit commit, bool displayMessage)
        {
            self.m_saveCommitState = self.m_saveCommitState == LoadSaveManager.SaveCommitState.WritingQueued
                ? LoadSaveManager.SaveCommitState.Queued
                : LoadSaveManager.SaveCommitState.None;
            commit.onFailed?.Invoke(displayMessage);
        }

        public static void Succeeded(LoadSaveManager self, LoadSaveManager.PendingSaveCommit commit)
        {
            self.m_saveCommitState = self.m_saveCommitState == LoadSaveManager.SaveCommitState.WritingQueued
                ? LoadSaveManager.SaveCommitState.Queued
                : LoadSaveManager.SaveCommitState.None;
            commit.onSuccess?.Invoke();
        }
    }
}
