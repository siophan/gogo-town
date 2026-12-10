using System.Collections.Generic;
using RNG;
namespace GGT.Recovery.States {
    // Floating totals and exact-pair removals, reconstructed from native specialization.
    public static class RestoredWeightedTableQueriesCodex {
        const string W="RNG.WeightedOptionTable`1";
        [Restores(W,"GetNormalizedWeight")]
        public static float NormalizedValue<T>(WeightedOptionTable<T> self,T value) {
            int matched=0;float total=0;
            foreach(var option in self.Options) {
                if(self.WeightedOptionEquals(option,value))matched=unchecked(matched+option.Weight);
                total+=option.Weight;
            }
            return matched/total;
        }
        [Restores(W,"GetNormalized")]
        public static float Normalized<T>(WeightedOptionTable<T> self,int weight) {
            float total=0;foreach(var option in self.Options)total+=option.Weight;return weight/total;
        }
        [Restores(W,"RemoveOption")]
        public static bool RemoveExact<T>(WeightedOptionTable<T> self,T value,int weight,List<WeightedOption<T>> table,out WeightedOption<T> removed) {
            for(int i=0;i<table.Count;i++) {
                if(self.WeightedOptionEquals(table[i],value)&&table[i].Weight==weight) {
                    removed=table[i];table.RemoveAt(i);return true;
                }
            }
            removed=default;return false;
        }
        [Restores(W,"RemoveOption")]
        public static bool Remove<T>(WeightedOptionTable<T> self,T value,int weight,bool moveToTemp) {
            bool removed=self.RemoveOption(value,weight,self.Options,out var item);
            if(moveToTemp&&removed)WeightedOptionTable<T>.__f_removedOptions(self).Add(item);
            if(!moveToTemp)removed|=self.RemoveOption(value,weight,WeightedOptionTable<T>.__f_removedOptions(self),out _);
            return removed;
        }
    }
}
