using System.Collections.Generic;
using Core.Common;
using Core.Level;
using Core.Produce;
using Core.Tools.Extensions;

namespace GGT.Recovery.States {
    // ProduceBase.GetAllPotentialOutputs overrides (vtable slot 18; ISIL Core/Produce/*.txt): every item a produce
    // definition can yield, used by the Manage menu's seed info panel (UIV_ManageInfo_Storage.Set(SeedType)).
    public static class RestoredProduceOutputs {
        const string M = "GetAllPotentialOutputs";

        [Restores("Core.Produce.BonusProduce", M)]
        public static void Bonus(BonusProduce self, int a_agent, ref List<IProduce> a_list) {
            if (self.m_produce != null) self.m_produce.GetAllPotentialOutputs(a_agent, ref a_list);
            if (self.m_bonus != null) self.m_bonus.GetAllPotentialOutputs(a_agent, ref a_list);
        }

        [Restores("Core.Produce.SeedProduce", M)]
        public static void Seed(SeedProduce self, int a_agent, ref List<IProduce> a_list) { }

        [Restores("Core.Produce.SingleProduceBase", M)]
        public static void Single(SingleProduceBase self, int a_agent, ref List<IProduce> a_list) => a_list.Add(self.m_produce);

        [Restores("Core.Produce.WeightedGroupProduce", M)]
        public static void WeightedGroup(WeightedGroupProduce self, int a_agent, ref List<IProduce> a_list) {
            if (self.m_produce == null) return;
            foreach (WeightedGroupProduce.Produce entry in self.m_produce) {
                if (entry.Output == null) continue;
                foreach (ProduceBase output in entry.Output)
                    if (output != null) output.GetAllPotentialOutputs(a_agent, ref a_list);
            }
        }

        // Same PlayerOnly filter as AddWeights (RestoredProduceRoll): skipped for non-player agents and in the tutorial.
        [Restores("Core.Produce.WeightedProduceBase", M)]
        public static void Weighted(WeightedProduceBase self, int a_agent, ref List<IProduce> a_list) {
            if (self.m_produce == null) return;
            foreach (WeightedProduceBase.Produce entry in self.m_produce) {
                if (entry.PlayerOnly && (a_agent > 4 || GameModeData.ExpectedWorldData.m_isTutorial)) continue;
                if (entry.Output == null) continue;
                foreach (ScriptableObjectWithGUID output in entry.Output)
                    if (output is IProduce produce && IProduce.CanProduce(produce)) a_list.AddUnique(produce);
            }
        }

        // Adds the ProduceItem wrapper itself (it implements IProduce) when its asset is a produce.
        [Restores("Core.Produce.WeightedQuantityProduce", M)]
        public static void WeightedQuantity(WeightedQuantityProduce self, int a_agent, ref List<IProduce> a_list) {
            if (self.m_produce == null) return;
            foreach (WeightedQuantityProduce.ProduceItem item in self.m_produce)
                if (item.Produce is IProduce) a_list.Add(item);
        }
    }
}
