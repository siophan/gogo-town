using Core.Debugging;
using Core.Level;

namespace GGT.Recovery.States
{
    public static class RestoredWorldModeValidationCodex
    {
        [Restores("Core.Level.GameModeData/Instance", "ValidateExpected")]
        public static void ValidateExpected(GameModeData.Instance self, GameModeData.Instance expected)
        {
            if (self.ActiveWorldData != expected.ActiveWorldData)
                Log.Error(string.Format("GameModeMismatch!  WorldData: {0} != {1}", self.ActiveWorldData, expected.ActiveWorldData), null);
            if (self.PrimaryLevelData != expected.PrimaryLevelData)
                Log.Error(string.Format("GameModeMismatch!  LevelData: {0} != {1}", self.PrimaryLevelData, expected.PrimaryLevelData), null);
        }
    }
}
