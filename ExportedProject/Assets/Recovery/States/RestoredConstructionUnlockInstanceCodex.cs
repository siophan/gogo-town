using Core.Common;
using Core.Unlockables;
using Core.Unlockables.Types;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionUnlockInstanceCodex
    {
        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "get_Parent")]
        public static UnlockTreeSO Parent(UnlockTreeSO.Instance instance) =>
            SOInstance.__f_m_source(instance) as UnlockTreeSO;

        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "get_InstanceData")]
        public static UnlockTreeSO.Data Data(UnlockTreeSO.Instance instance) =>
            SOInstance.__f_m_data(instance) as UnlockTreeSO.Data;

        [Restores("Core.Unlockables.UnlockTreeSO/Instance", "<SerializeChild>b__5_0")]
        public static UnlockTreeSO.Data CreateMissingData(UnlockTreeSO.Instance instance) =>
            instance.Parent.CreateInstanceData(instance);

        [Restores("Core.Unlockables.Types.UnlockableSlot", "get_DebugContentsText")]
        public static string DescribeSlot(UnlockableSlot slot) =>
            slot.m_slotType.name + " on " + slot.m_prop.name;
    }
}
