using System;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Recipes;

namespace GGT.Recovery.States
{
    public static class RestoredMakerRecipeSelectionCodex
    {
        private const string Type = "Core.Actors.Makers.MakerSystem";

        [Restores(Type, "GetRecipe")]
        public static Recipe GetRecipe(MakerSystem self, int actorId,
            out StorageModule.Component input, out StorageModule.Component output)
        {
            input = default;
            output = default;
            if (!InventoryModuleBase<Recipe>.Components.TryGet(actorId, out var inventory)
                || !(inventory.Source is RecipeInventoryModule source))
                return null;

            if (source.Slots.Length != 1)
                throw new Exception("Makers only support single slots Owners");

            if (inventory.ManagedSlots.Count != 1)
                return null;

            if (!RecipeInventoryModule.TryGetSource(actorId, source.StorageIn, out input))
                return null;
            if (!RecipeInventoryModule.TryGetSource(actorId, source.StorageOut, out output))
                return null;

            return inventory.ManagedSlots[source.Slots[0].GUID];
        }

        [Restores(Type, "CanMake")]
        public static bool CanMake(MakerSystem self, ref MakerModule.Component maker,
            out Recipe recipe, out StorageModule.Component input)
        {
            input = default;
            recipe = self.GetRecipe(maker.ActorId, out input, out var output);
            return recipe != null && RecipeProgressComponent.CanProgress(-1, maker.ActorId, recipe, true);
        }
    }
}
