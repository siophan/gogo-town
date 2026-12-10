using System;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Events;
using Core.Managers.Common;
using Core.Recipes;

namespace GGT.Recovery.States
{
    public static class RestoredMakerExecutionRuntimeCodex
    {
        private const string Type = "Core.Actors.Makers.MakerSystem";

        [Restores(Type, "ProduceOutputs")]
        public static void ProduceOutputs(MakerSystem self, int actorId, Recipe recipe)
        {
            var inventory = InventoryModuleBase<Recipe>.Components.Get(actorId);
            var source = (RecipeInventoryModule)inventory.Source;
            RecipeInventoryModule.TryGetSource(actorId, source.StorageOut, out var storage);
            var produced = recipe.CreateOutput(storage.ActorId, true, true);
            var callback = GlobalEvents.OnMakerOutputProduced;
            if (callback != null)
                callback.Invoke(actorId, produced.ActorType);
        }

        [Restores(Type, "UpdateMaker")]
        public static void UpdateMaker(MakerSystem self, int actorId)
        {
            if (!RecipeProgressComponent.Components.TryGet(actorId, out var progress))
                throw new Exception("Makers must have a RecipeInventoryModule");

            var maker = MakerModule.Components.Get(actorId);
            var recipe = progress.CurrentRecipe;
            if (recipe != null)
            {
                if (!self.CanStoreOutput(actorId, recipe))
                {
                    RecipeProgressComponent.SuspendRecipe(actorId, recipe);
                    MakerSystem.SetWorkingState(actorId, false);
                    return;
                }

                if (RecipeProgressComponent.IsComplete(actorId, recipe, TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime)))
                {
                    self.ProduceOutputs(actorId, recipe);
                    if (RecipeProgressComponent.EndRecipe(actorId, recipe, false))
                        MakerSystem.SetWorkingState(actorId, false);
                }
                return;
            }

            if (self.CanMake(ref maker, out recipe, out var input))
            {
                RecipeProgressComponent.BeginRecipe(actorId, actorId, recipe, true);
                MakerSystem.SetWorkingState(actorId, true);
            }
        }
    }
}
