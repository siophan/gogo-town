using Core.Level.InitData;

namespace GGT.Recovery.States
{
    public static class RestoredLevelInitGroupCodex
    {
        [Restores("Core.Level.InitData.LevelInitData/Group", "GetOrCreate")]
        public static T GetOrCreate<T>(LevelInitData.Group self) where T : LevelInitData, new()
        {
            if (self.Has<T>(out var existing)) return existing;
            var created = new T();
            self.Data.Add(created);
            return created;
        }
    }
}
