using System.Collections.Generic;
using Core.Actors.Makers;
using Core.Actors.Modules.Inventories;

namespace GGT.Recovery.States
{
    public static class RestoredMakerStorageReferenceCodex
    {
        private const string Type = "Core.Actors.Makers.MakerModule/Ref";

        [Restores(Type, ".ctor")]
        public static void Create(ref MakerModule.Ref self, int makerId)
        {
            self.MakerId = makerId;
            self.InputId = InventoryModuleHelper.GetInputStorage(makerId);
            self.OutputId = InventoryModuleHelper.GetOutputStorage(makerId);
        }

        [Restores(Type, "TryGetMakerFromStorage")]
        public static bool TryGetMakerFromStorage(int storageId, Dictionary<int, MakerModule.Ref> makers, out int makerId)
        {
            foreach (var maker in makers.Values)
            {
                if (maker.OutputId == storageId || maker.InputId == storageId)
                {
                    makerId = maker.MakerId;
                    return true;
                }
            }
            makerId = -1;
            return false;
        }

        [Restores(Type, "IsMakerId")]
        public static bool IsMakerId(ref MakerModule.Ref self, int id)
        {
            return self.MakerId == id || self.InputId == id || self.OutputId == id;
        }

        [Restores(Type, "ToString")]
        public static string Describe(ref MakerModule.Ref self)
        {
            return string.Format("[{0}] In:{1}, Out:{2}", self.MakerId, self.InputId, self.OutputId);
        }
    }
}
