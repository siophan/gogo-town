using System;
using System.Collections.Generic;
using System.Text;
using RNG;
namespace GGT.Recovery.States {
    public static class RestoredWeightedTableOperationsCodex {
        const string W="RNG.WeightedOptionTable`1";
        [Restores(W,"ModifyOption")]
        public static void Modify<T>(WeightedOptionTable<T> self,T value,float change,WeightedOptionTable<T>.Modification operation) {
            for(int i=0;i<self.Options.Count;i++) {
                var option=self.Options[i];if(!self.WeightedOptionEquals(option,value))continue;
                switch(operation) {
                    case WeightedOptionTable<T>.Modification.Replace:option.Weight=RestoredWeightedTableSelectionCodex.FloorNative(change);break;
                    // Native Add and Multiply enum values share the same ADDSS branch.
                    case WeightedOptionTable<T>.Modification.Add:
                    case WeightedOptionTable<T>.Modification.Multiply:option.Weight=RestoredWeightedTableSelectionCodex.FloorNative((float)option.Weight+change);break;
                    case WeightedOptionTable<T>.Modification.Exp:option.Weight=RestoredWeightedTableSelectionCodex.FloorNative((float)Math.Exp(change)*(float)option.Weight);break;
                }
                self.Options[i]=option;return;
            }
        }
        [Restores(W,"Print")]
        public static string Print<T>(WeightedOptionTable<T> self) {
            var builder=new StringBuilder();var copy=new List<WeightedOption<T>>(self.Options);
            copy.Sort((a,b)=>b.Weight.CompareTo(a.Weight));
            foreach(var option in copy)builder.AppendLine(string.Format("[wt:{0}] {1}",option.Weight,option.Option));
            return builder.ToString();
        }
        [Restores(W,"MultiRoll")]
        public static Dictionary<T,int> MultiRoll<T>(WeightedOptionTable<T> self,int count,Random rando) {
            var result=new Dictionary<T,int>();
            for(int i=0;i<count;i++) {
                if(!self.TryRoll(rando,out T value))break;
                if(!result.ContainsKey(value))result[value]=0;
                result[value]=unchecked(result[value]+1);
            }
            return result;
        }
    }
}
