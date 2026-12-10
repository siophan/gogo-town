using System.Collections.Generic;
using System.Linq;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;

namespace GGT.Recovery.States
{
    public static class RestoredBuildingFitoutShellCodex
    {
        [Restores("Core.Actors.Types.BuildingFitoutActorType", "FindShellForFitout")]
        public static BuildingShellActorType FindShell(BuildingFitoutActorType fitout)
        {
            using (ThreadSafeListPool<BuildingShellActorType>.Get(out List<BuildingShellActorType> shells))
            {
                AssetManager.Instance.GetAssetsOfType(ref shells);
                foreach (var shell in shells)
                    if (shell.HasModule<FitoutModule>(out var module) && module.Fitouts.Contains(fitout))
                        return shell;
            }
            return null;
        }
    }
}
