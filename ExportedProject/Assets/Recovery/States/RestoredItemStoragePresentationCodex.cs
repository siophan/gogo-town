using Core.Items;
namespace GGT.Recovery.States {
    public static class RestoredItemStoragePresentationCodex {
        [Restores("Core.Items.ItemStorage`1","ToString")]
        public static string Format<T>(ItemStorage<T> self)=>string.Format("{0} -> {1}/{2} ({3})",self.Size,self.Count,self.AvailableStorage,string.Join(", ",self.Items));
    }
}
