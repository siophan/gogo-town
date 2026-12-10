using Core.Managers;
using Core.Managers.Common;

namespace GGT.Recovery.States
{
    public static class RestoredSKUTutorialCodex
    {
        [Restores("Core.SKUData.SKUDataSetup", "get_HasTutorial")]
        public static bool HasTutorial()
        {
            var worlds = SingletonManager<GameManager>.Instance.SKU.AvailableGameModes.m_availableWorlds;
            for (int i = 0; i < worlds.Length; i++)
                if (worlds[i].m_isTutorial) return true;
            return false;
        }
    }
}
