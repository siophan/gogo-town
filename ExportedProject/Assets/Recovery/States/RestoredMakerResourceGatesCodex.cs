using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Recipes;

namespace GGT.Recovery.States
{
    public static class RestoredMakerResourceGatesCodex
    {
        private const string Type = "Core.Actors.Makers.MakerSystem";

        [Restores(Type, "CanStoreOutput")]
        public static bool CanStoreOutput(MakerSystem self, int ownerId, Recipe recipe)
        {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(ownerId, out var inventory)
                || !(inventory.Source is RecipeInventoryModule source))
                return false;

            var output = source.StorageOut.GetActor(ownerId);
            if (output == null || !StorageModule.Component.Components.TryGet(output.Id, out var storage))
                return false;

            return self.CanStoreOutput(recipe, ref storage);
        }

        [Restores(Type, "CanStoreOutput")]
        public static bool CanStoreOutput(MakerSystem self, Recipe recipe, ref StorageModule.Component storage)
        {
            if (!(recipe.m_output is ItemActorType item))
                return false;

            return storage.CanAdd(item, out StorageModule.Component.EAddStatus reason, true);
        }

        [Restores(Type, "HasRequiredInputs")]
        public static bool HasRequiredInputs(MakerSystem self, Recipe recipe, ref StorageModule.Component storage)
        {
            return recipe.HasIngredients(storage.ActorId, storage.ActorId);
        }
    }
}
