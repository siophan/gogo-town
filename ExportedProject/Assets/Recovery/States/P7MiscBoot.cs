using System;
using Unity.Jobs;

namespace GGT.Recovery.States
{
    // Unity-generated assembly-load code of DWC.Core (EarlyInit is [RuntimeInitializeOnLoadMethod]): kept apart for staged merging.
    public static class P7MiscBoot
    {
        const string T = "__JobReflectionRegistrationOutput__4820445508638062402";

        // Registers the job reflection data of the only IJobParallelFor job of DWC.Core.
        [Restores(T, "CreateJobReflectionData")]
        public static void CreateJobReflectionData()
        {
            try
            {
                IJobParallelForExtensions.EarlyJobInit<CameraGridCull.UpdateVisibilityJob>();
            }
            catch (Exception ex)
            {
                EarlyInitHelpers.JobReflectionDataCreationFailed(ex);
            }
        }

        [Restores(T, "EarlyInit")]
        public static void EarlyInit()
        {
            __JobReflectionRegistrationOutput__4820445508638062402.CreateJobReflectionData();
        }
    }
}
