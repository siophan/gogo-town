using System.Collections.Generic;
using RNG;
namespace GGT.Recovery.States {
    // Native RNG/WeightedOptionTable<T> container semantics. Random draws stay separate.
    public static class RestoredWeightedTableDataCodex {
        const string W="RNG.WeightedOptionTable`1",O="RNG.WeightedOption`1";
        [Restores(O,".ctor")]
        public static void Option<T>(ref WeightedOption<T> self,T value,int weight){self.Option=value;self.Weight=weight;}
        [Restores(W,".ctor")]
        public static void Construct<T>(WeightedOptionTable<T> self){WeightedOptionTable<T>.__f_removedOptions(self)=new List<WeightedOption<T>>();self.Options=new List<WeightedOption<T>>();}
        [Restores(W,".ctor")]
        public static void Construct<T>(WeightedOptionTable<T> self,IEnumerable<T> list,WeightedOptionTable<T>.GetIntDelegate<T> getWeight) {
            Construct(self);foreach(var value in list)self.AddOption(value,getWeight(value));
        }
        [Restores(W,"get_NumOptions")]
        public static int Count<T>(WeightedOptionTable<T> self)=>self.Options.Count;
        [Restores(W,"WeightedOptionEquals")]
        public static bool EqualsOption<T>(WeightedOptionTable<T> self,WeightedOption<T> option,T value)=>option.Option.Equals(value);
        [Restores(W,"AddOption")]
        public static void Add<T>(WeightedOptionTable<T> self,T value,int weight) {
            if(weight==0)return;
            for(int i=0;i<self.Options.Count;i++) {
                var option=self.Options[i];
                if(self.WeightedOptionEquals(option,value)) {
                    option.Weight=unchecked(option.Weight+weight);self.Options[i]=option;return;
                }
            }
            self.Options.Add(new WeightedOption<T>(value,weight));
        }
        [Restores(W,"RemoveOption")]
        public static void Remove<T>(WeightedOptionTable<T> self,T value) {
            for(int i=self.Options.Count-1;i>=0;i--)if(self.WeightedOptionEquals(self.Options[i],value))self.Options.RemoveAt(i);
        }
        [Restores(W,"GetOptions")]
        public static void Options<T>(WeightedOptionTable<T> self,ref List<T> output) {
            foreach(var option in self.Options)if(!output.Contains(option.Option))output.Add(option.Option);
        }
        [Restores(W,"GetOptions")]
        public static void Options<T>(WeightedOptionTable<T> self,ref HashSet<T> output) {
            foreach(var option in self.Options)output.Add(option.Option);
        }
        [Restores(W,"Clone")]
        public static WeightedOptionTable<T> Clone<T>(WeightedOptionTable<T> self) {
            var result=new WeightedOptionTable<T>();self.CloneInto(ref result);return result;
        }
        [Restores(W,"CloneInto")]
        public static void CloneInto<T>(WeightedOptionTable<T> self,ref WeightedOptionTable<T> target) {
            foreach(var option in self.Options)target.AddOption(option.Option,option.Weight);
        }
        [Restores(W,"Clear")]
        public static void Clear<T>(WeightedOptionTable<T> self) {
            self.Options.Clear();WeightedOptionTable<T>.__f_removedOptions(self).Clear();self.RemoveOnRoll=false;
        }
        [Restores(W,"ReturnRolledResults")]
        public static void Return<T>(WeightedOptionTable<T> self) {
            if(!self.RemoveOnRoll)return;
            self.Options.AddRange(WeightedOptionTable<T>.__f_removedOptions(self));WeightedOptionTable<T>.__f_removedOptions(self).Clear();
        }
        [Restores(W,"DisposeRolledResults")]
        public static void Dispose<T>(WeightedOptionTable<T> self)=>WeightedOptionTable<T>.__f_removedOptions(self).Clear();
    }
}
