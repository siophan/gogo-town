using System;
using Core.Common.Data;
using Core.GameData;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredDataSourceQueriesCodex {
        const string S="Core.Common.Data.DataSource`1";
        [Restores(S,"GetIDForName")]
        public static UID Name<T>(DataSource<T> self,string name)where T:IData {
            foreach(var item in self.m_values)if(item.DebugName==name)return item.ID;
            Core.Debugging.Log.Error(string.Concat("Unable to find ID for Name ",name," in ",self.name),null,null);
            return UID.Invalid;
        }
        [Restores(S,"TryGetOverride")]
        public static bool Override<T>(DataSource<T> self,DataInstance instance,UID id,out T value)where T:IData {
            if(instance.RootSource!=self)throw new Exception(string.Format("Data override has an incompatible source: {0}",instance));
            if(instance.TryGetOverride(id,out IData result)&&result is T typed){value=typed;return true;}
            value=default;return false;
        }
        [Restores(S,"TryGetValue")]
        public static bool SetupValue<T>(DataSource<T> self,GameDataSetup setup,UID id,out T value)where T:IData {
            foreach(var instance in setup.DataOverrides){
                if(instance.RootSource!=self)continue;
                if(instance.TryGetOverride(id,out IData result)){value=(T)result;return true;}
                break; // Native stops at the first matching source, even when its item is absent.
            }
            return self.TryGetValue(id,out value);
        }
    }
}
