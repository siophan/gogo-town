using System;
using RNG;
using Core.Utils;
namespace GGT.Recovery.States {
    // Native million-step roulette. Empty/zero/negative weights, inclusive thresholds and
    // RemoveOnRoll buffer semantics are retained; no game spawning or global RNG use.
    public static class RestoredWeightedTableSelectionCodex {
        const string W="RNG.WeightedOptionTable`1";
        internal static int FloorNative(float input) {
            double value=Math.Floor((double)input);
            return double.IsNaN(value)||value<int.MinValue||value>int.MaxValue?int.MinValue:(int)value;
        }
        static int Select<T>(WeightedOptionTable<T> self,int sample) {
            float total=0;foreach(var option in self.Options)total+=option.Weight;
            float accumulated=0;
            for(int i=0;i<self.Options.Count;i++) {
                accumulated+=(self.Options[i].Weight/total)*1000000f;
                if(accumulated>=sample)return i;
            }
            return self.Options.Count-1;
        }
        static bool Complete<T>(WeightedOptionTable<T> self,int sample,out T result) {
            int index=Select(self,sample);var item=self.Options[index];
            if(self.RemoveOnRoll) {
                WeightedOptionTable<T>.__f_removedOptions(self).Add(self.Options[index]);self.Options.RemoveAt(index);
            }
            result=item.Option;return true;
        }
        [Restores(W,"Get")]
        public static T Get<T>(WeightedOptionTable<T> self,float normalized) {
            int sample=FloorNative(normalized*1000000f);int index=Select(self,sample);return self.Options[index].Option;
        }
        [Restores(W,"TryRoll")]
        public static bool Roll<T>(WeightedOptionTable<T> self,Rando rando,out T result) {
            if(self.Options.Count==0){result=default;return false;}
            int sample=rando.Next(1000000);return Complete(self,sample,out result);
        }
        [Restores(W,"TryRoll")]
        public static bool Roll<T>(WeightedOptionTable<T> self,Random rando,out T result) {
            if(self.Options.Count==0){result=default;return false;}
            int sample=rando.Next(1000000);return Complete(self,sample,out result);
        }
    }
}
