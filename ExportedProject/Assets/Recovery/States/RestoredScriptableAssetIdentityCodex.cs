using Core.Common;

namespace GGT.Recovery.States
{
    public static class RestoredScriptableAssetIdentityCodex
    {
        [Restores("Core.Common.ScriptableObjectWithGUID", "OnEnable")]
        public static void Enable(ScriptableObjectWithGUID self)
        {
            self.m_cachedHashCode = self.GUID.GetHashCode();
            self.m_hashCached = true;
            self.UpdateName();
        }

        [Restores("Core.Common.ScriptableObjectWithGUID", "UpdateName")]
        public static void UpdateName(ScriptableObjectWithGUID self)
        {
            self.m_threadSafeName = self.name;
        }
    }
}
