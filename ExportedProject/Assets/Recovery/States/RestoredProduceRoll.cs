using System.Collections.Generic;
using Core.Actors.Types;
using Core.Common;
using Core.Items;
using Core.KeyItems;
using Core.Level;
using Core.Produce;
using Core.Recipes;
using Core.Utils;
using RNG;

namespace GGT.Recovery.States {
    // Weighted produce roll used by most seed GrowDefs: WeightedProduceBase.GetProduce / AddWeights and the static
    // IProduce helpers RollProduce / IsOneOff / CanProduce (objdis 0x18090b7d0, 0x18090b8c0, 0x180908c20,
    // 0x180908e20, 0x180909fd0). RNG.WeightedOptionTable`1 itself is restored by the Codex RestoredWeightedTable*.cs files.
    public static class RestoredProduceRoll {
        const string WP = "Core.Produce.WeightedProduceBase";
        const string IP = "Core.Produce.IProduce";

        [Restores(WP, "GetProduce")]
        public static void WeightedProduceBase_GetProduce(WeightedProduceBase self, int a_agent, ref List<IProduce> a_outputs, int a_quantity) {
            if (self.m_produce == null) return;
            var table = new WeightedOptionTable<IProduce>();
            self.AddWeights(a_agent, ref table);
            if (table.Options.Count > 0) IProduce.RollProduce(a_outputs, a_quantity, table);
        }

        // PlayerOnly entries are skipped for non-player agents (id > 4) and in the tutorial world.
        // A null output still adds a (null) option with the entry's weight, as native does.
        [Restores(WP, "AddWeights")]
        public static void WeightedProduceBase_AddWeights(WeightedProduceBase self, int a_agent, ref WeightedOptionTable<IProduce> a_weights) {
            WeightedProduceBase.Produce[] entries = self.m_produce;
            for (int i = 0; i < entries.Length; i++) {
                WeightedProduceBase.Produce entry = entries[i];
                if (entry.PlayerOnly && (a_agent > 4 || GameModeData.ExpectedWorldData.m_isTutorial)) continue;
                for (int j = 0; j < entry.Output.Length; j++) {
                    ScriptableObjectWithGUID output = entry.Output[j];
                    if (output != null) {
                        if (output is IProduce produce && IProduce.CanProduce(produce))
                            a_weights.AddOption(produce, entry.Weight);
                    } else {
                        a_weights.AddOption(null, entry.Weight);
                    }
                }
            }
        }

        // Rolls a_quantity times with Rando.transitory; one-off produce (props, terrain, key items, customisation
        // items, recipes) is removed from the table after it is rolled.
        [Restores(IP, "RollProduce", IsStatic = true)]
        public static void IProduce_RollProduce(List<IProduce> a_output, int a_quantity, WeightedOptionTable<IProduce> a_wot) {
            Rando rando = Rando.transitory;
            for (int i = 0; i < a_quantity; i++) {
                if (!a_wot.TryRoll(rando, out IProduce result)) continue;
                a_output.Add(result);
                if (!IProduce.IsOneOff(result)) continue;
                for (int j = a_wot.Options.Count - 1; j >= 0; j--) {
                    IProduce option = a_wot.Options[j].Option;
                    // Inlined EqualityComparer<IProduce>.Default.Equals.
                    bool equal = option == null ? result == null : option.Equals(result);
                    if (equal) a_wot.Options.RemoveAt(j);
                }
            }
        }

        [Restores(IP, "IsOneOff", IsStatic = true)]
        public static bool IProduce_IsOneOff(IProduce a_produce) =>
            a_produce is PropActorType || a_produce is TerrainType || a_produce is KeyItem
            || a_produce is ICustomisationItem || a_produce is Recipe;

        // Hidden game content never produces; otherwise ask the produce itself (interface slot 0 = CanProduce()).
        [Restores(IP, "CanProduce", IsStatic = true)]
        public static bool IProduce_CanProduce(IProduce a_produce) {
            if (a_produce is IGameContent content && content.IsHiddenContent) return false;
            return a_produce.CanProduce();
        }
    }
}
