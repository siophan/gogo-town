using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Calendar;
using Core.Debugging;
using Core.Recipes;
using Core.Serialization;
using UnityEngine;
using RP_Progress = Core.Recipes.RecipeProgressComponent.RecipeProgress;
using RP_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States {
    // RecipeProgressComponent: per-maker recipe state (current / last completed recipe, one RecipeProgress entry per recipe that
    // has been started, and the TimeCounter that drives the progress bar), plus its nested RecipeProgress entry.
    public static class RestoredRecipeProgress {
        const string RPC = "Core.Recipes.RecipeProgressComponent";
        const string RP = "Core.Recipes.RecipeProgressComponent/RecipeProgress";

        // ---------------------------------------------------------------- nested RecipeProgress

        [Restores(RP, "Serialize")]
        public static void RP_Serialize(ref RP_Progress self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(RP, "SerializeChild")]
        public static void RP_SerializeChild(ref RP_Progress self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.QuantityProduced, 0);
            a_serializer.AddSO(14, ref self.Recipe, null);
            a_serializer.AddBool(14, ref self.IngredientsConsumed, false);
        }

        [Restores(RP, "SetDefaultValues")]
        public static void RP_SetDefaultValues(ref RP_Progress self) {
            self.QuantityProduced = 0;
            self.IngredientsConsumed = false;
            self.Recipe = null;
        }

        // ---------------------------------------------------------------- component plumbing

        [Restores(RPC, "Add")]
        public static void Add(ref RecipeProgressComponent self, int a_actorId, bool a_replaceIfExists) =>
            RecipeProgressComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(RPC, "Commit")]
        public static void Commit(ref RecipeProgressComponent self, bool a_triggerChangeEvent) =>
            RecipeProgressComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(RPC, "TryGetInChildren")]
        public static bool TryGetInChildren(ref RecipeProgressComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = RecipeProgressComponent.Components.TryGetInChildren(a_parentId, out RecipeProgressComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(RPC, "Dispose")]
        public static void Dispose(ref RecipeProgressComponent self) => self.Commit(true);

        [Restores(RPC, "Serialize")]
        public static void Serialize(ref RecipeProgressComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(RPC, "SerializeChild")]
        public static void SerializeChild(ref RecipeProgressComponent self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.LastCompletedRecipe, null);
            a_serializer.AddSO(14, ref self.CurrentRecipe, null);
            a_serializer.RemoveFloat(14, 68);
            a_serializer.AddChildList(14, ref self.m_progress, new List<RP_Progress>());
            a_serializer.AddChildSerialize(68, ref self.ProgressCounter);
        }

        [Restores(RPC, "SetDefaultValues")]
        public static void SetDefaultValues(ref RecipeProgressComponent self) { }

        // ---------------------------------------------------------------- progress queries

        [Restores(RPC, "GetProgress")]
        public static float GetProgress(ref RecipeProgressComponent self, CalendarTime a_time) {
            if (self.CurrentRecipe != null) return self.ProgressCounter.GetPercentComplete(a_time);
            return 0f;
        }

        [Restores(RPC, "SetLockedPercent")]
        public static void SetLockedPercent(ref RecipeProgressComponent self, float a_percent) => self.ProgressCounter.SetLockedPercent(a_percent);

        [Restores(RPC, "SetPlayerProgress")]
        public static void SetPlayerProgress(int a_agentId, int a_ownerId, float a_percent) {
            if (!RecipeProgressComponent.Components.TryGet(a_ownerId, out RecipeProgressComponent c)) return;
            Recipe recipe = c.CurrentRecipe;
            if (!c.TryGetRecipeProgress(recipe, out RP_Progress _, out int index)) return;
            c.TryConsumeIngredients(a_agentId, a_ownerId, index, recipe);
            c.ProgressCounter.SetLockedPercent(a_percent);
            if (a_percent >= 1f) {
                c.EndRecipe(recipe, false);
                RecipeInventoryModule.CreateOutput(a_ownerId, recipe);
            }
            c.Commit(true);
        }

        [Restores(RPC, "TryGetRecipeProgress")]
        public static bool TryGetRecipeProgress(ref RecipeProgressComponent self, Recipe a_recipe, out RP_Progress a_recipeProgress, out int a_index) {
            if (self.m_progress != null) {
                for (int i = 0; i < self.m_progress.Count; i++) {
                    RP_Progress progress = self.m_progress[i];
                    if (progress.Recipe == a_recipe) {
                        a_recipeProgress = progress;
                        a_index = i;
                        return true;
                    }
                }
            }
            a_index = -1;
            a_recipeProgress = default;
            return false;
        }

        [Restores(RPC, "TryGetRecipeProgress")]
        public static bool TryGetRecipeProgress(ref RecipeProgressComponent self, Recipe a_recipe, out RP_Progress a_recipeProgress) {
            if (self.m_progress != null) {
                foreach (RP_Progress progress in self.m_progress) {
                    if (progress.Recipe != a_recipe) continue;
                    a_recipeProgress = progress;
                    return true;
                }
            }
            a_recipeProgress = default;
            return false;
        }

        [Restores(RPC, "HasProgress")]
        public static bool HasProgress(ref RecipeProgressComponent self, Recipe a_recipe) {
            if (self.m_progress != null) {
                for (int i = 0; i < self.m_progress.Count; i++) {
                    RP_Progress progress = self.m_progress[i];
                    if (progress.Recipe == a_recipe && progress.QuantityProduced < progress.Recipe.m_quantity) return true;
                }
            }
            return false;
        }

        [Restores(RPC, "GetOrCreateProgress")]
        public static RP_Progress GetOrCreateProgress(ref RecipeProgressComponent self, Recipe a_recipe, out int a_index) {
            if (self.m_progress == null) self.m_progress = new List<RP_Progress>();
            for (int i = 0; i < self.m_progress.Count; i++) {
                RP_Progress progress = self.m_progress[i];
                if (!(progress.Recipe == a_recipe)) continue;
                // A finished batch starts over: its ingredients have to be paid again.
                if (progress.QuantityProduced >= progress.Recipe.m_quantity) {
                    progress.IngredientsConsumed = false;
                    progress.QuantityProduced = 0;
                }
                self.m_progress[i] = progress;
                a_index = i;
                return progress;
            }
            RP_Progress created = default;
            created.Recipe = a_recipe;
            self.m_progress.Add(created);
            a_index = self.m_progress.Count - 1;
            return created;
        }

        [Restores(RPC, "HasOutputSpace")]
        public static bool HasOutputSpace(int a_agentId, int a_ownerId, Recipe a_recipe) {
            RecipeProgressComponent.Components.Get(a_ownerId);
            if (a_recipe.m_output is ItemActorType item) {
                int outputStorage = InventoryModuleHelper.GetOutputStorage(a_ownerId);
                if (RP_StorageC.Components.TryGet(outputStorage, out RP_StorageC storage))
                    return storage.CanAdd(item, out RP_StorageC.EAddStatus _, true);
            }
            return false;
        }

        [Restores(RPC, "HasIngredientsFor")]
        public static bool HasIngredientsFor(int a_agentId, int a_ownerId, Recipe a_recipe) {
            RecipeProgressComponent c = RecipeProgressComponent.Components.Get(a_ownerId);
            if (c.TryGetRecipeProgress(a_recipe, out RP_Progress progress) && progress.QuantityProduced < a_recipe.m_quantity) return true;
            return RecipeHelper.CanProcessRecipe(a_agentId, a_ownerId, a_recipe);
        }

        [Restores(RPC, "CanProgress")]
        public static bool CanProgress(int a_agentId, int a_ownerId, Recipe a_recipe, bool a_checkOutputStorage) {
            RecipeProgressComponent c = RecipeProgressComponent.Components.Get(a_ownerId);
            if (a_checkOutputStorage) {
                if (!(a_recipe.m_output is ItemActorType item)) return false;
                int outputStorage = InventoryModuleHelper.GetOutputStorage(a_ownerId);
                if (!RP_StorageC.Components.TryGet(outputStorage, out RP_StorageC storage)) return false;
                if (!storage.CanAdd(item, out RP_StorageC.EAddStatus _, true)) return false;
            }
            // A batch that is already paid for keeps going; a new one needs its ingredients.
            if (c.TryGetRecipeProgress(a_recipe, out RP_Progress progress) && progress.QuantityProduced < a_recipe.m_quantity) return true;
            return RecipeHelper.CanProcessRecipe(a_agentId, a_ownerId, a_recipe);
        }

        // ---------------------------------------------------------------- recipe life cycle

        [Restores(RPC, "BeginRecipe")]
        public static bool BeginRecipe(int a_agentId, int a_ownerId, Recipe a_recipe, bool a_consumeIngredientsIfNew) {
            RecipeProgressComponent c = RecipeProgressComponent.Components.Get(a_ownerId);
            RP_Progress progress = c.GetOrCreateProgress(a_recipe, out int index);
            c.ProgressCounter.SetTimeRemaining(a_recipe.m_baseTime);
            c.CurrentRecipe = a_recipe;
            if (a_agentId >= 1 && a_agentId <= 4) c.ProgressCounter.SetLockedPercent(0f);
            if (a_consumeIngredientsIfNew && !progress.IngredientsConsumed) c.TryConsumeIngredients(a_agentId, a_ownerId, index, a_recipe);
            RecipeProgressComponent.Components.Commit(c, true);
            return !progress.IngredientsConsumed;
        }

        [Restores(RPC, "IsComplete", IsStatic = false)]
        public static bool IsComplete(ref RecipeProgressComponent self, Recipe a_recipe, CalendarTime a_time) {
            if (!self.TryGetRecipeProgress(a_recipe, out RP_Progress _)) return false;
            return self.ProgressCounter.IsComplete(a_time);
        }

        [Restores(RPC, "IsComplete", IsStatic = true)]
        public static bool IsComplete(int a_ownerId, Recipe a_recipe, CalendarTime a_time) {
            RecipeProgressComponent c = RecipeProgressComponent.Components.Get(a_ownerId);
            if (!c.TryGetRecipeProgress(a_recipe, out RP_Progress _)) return false;
            return c.ProgressCounter.IsComplete(a_time);
        }

        [Restores(RPC, "TryConsumeRecipeIngredients")]
        public static void TryConsumeRecipeIngredients(int a_agentId, int a_ownerId, Recipe a_recipe) {
            if (!RecipeProgressComponent.Components.TryGet(a_ownerId, out RecipeProgressComponent c)) return;
            if (a_recipe == null) return;
            for (int i = 0; i < c.m_progress.Count; i++) {
                if (!(c.m_progress[i].Recipe == a_recipe)) continue;
                c.TryConsumeIngredients(a_agentId, a_ownerId, i, a_recipe);
                return;
            }
            Log.Error("Unable to consume ingredients for a recipe that has not begun");
        }

        [Restores(RPC, "TryConsumeIngredients")]
        public static void TryConsumeIngredients(ref RecipeProgressComponent self, int a_agentId, int a_ownerId, int a_progressIndex, Recipe a_recipe) {
            if (self.m_progress == null || a_progressIndex < 0 || a_progressIndex > self.m_progress.Count - 1) {
                string count = self.m_progress == null ? "null" : self.m_progress.Count.ToString();
                Debug.LogException(new Exception(string.Format("progress index out of bounds. index:{0}, progress:{1} owner:{2}, agent:{3}",
                    a_progressIndex, count, a_ownerId, a_agentId)));
                return;
            }
            RP_Progress progress = self.m_progress[a_progressIndex];
            if (!(progress.Recipe == a_recipe)) {
                Debug.LogException(new Exception(string.Format("Progress recipe did not match expected.  Got {0}, expected: {1} on owner:{2}",
                    progress.Recipe, a_recipe, a_ownerId)));
                return;
            }
            if (progress.IngredientsConsumed) return;
            a_recipe.ConsumeIngredientsFromStorage(a_agentId, InventoryModuleHelper.GetInputStorage(a_ownerId));
            progress.IngredientsConsumed = true;
            self.m_progress[a_progressIndex] = progress;
        }

        [Restores(RPC, "RemoveRecipe")]
        public static void RemoveRecipe(int a_ownerId, Recipe a_recipe) {
            if (!RecipeProgressComponent.Components.TryGet(a_ownerId, out RecipeProgressComponent c)) return;
            for (int i = 0; i < c.m_progress.Count; i++) {
                if (!(c.m_progress[i].Recipe == a_recipe)) continue;
                c.m_progress.RemoveAt(i);
                RecipeProgressComponent.Components.Commit(c, true);
                return;
            }
        }

        // Returns true when the recipe is finished for good (batch complete, or suspended), false when more units of the batch remain.
        [Restores(RPC, "EndRecipe", IsStatic = true)]
        public static bool EndRecipe(int a_ownerId, Recipe a_recipe, bool a_suspendRecipe) {
            RecipeProgressComponent c = RecipeProgressComponent.Components.Get(a_ownerId);
            for (int i = 0; i < c.m_progress.Count; i++) {
                RP_Progress progress = c.m_progress[i];
                if (!(progress.Recipe == a_recipe)) continue;
                progress.QuantityProduced++;
                c.m_progress[i] = progress;
                int quantity = progress.Recipe.m_quantity;
                bool ended = progress.QuantityProduced >= quantity || a_suspendRecipe;
                if (ended) c.CurrentRecipe = null;
                c.ProgressCounter.Clear();
                c.LastCompletedRecipe = a_recipe;
                RecipeProgressComponent.Components.Commit(c, true);
                return ended;
            }
            Log.Error(LogFilters.Recipes, string.Format("Unable to find progress for {0} on {1}", a_recipe, a_ownerId), null);
            return false;
        }

        // The instance form works on this copy only (the caller commits) and reports whether an entry was found.
        [Restores(RPC, "EndRecipe", IsStatic = false)]
        public static bool EndRecipe(ref RecipeProgressComponent self, Recipe a_recipe, bool a_suspendRecipe) {
            for (int i = 0; i < self.m_progress.Count; i++) {
                RP_Progress progress = self.m_progress[i];
                if (!(progress.Recipe == a_recipe)) continue;
                progress.QuantityProduced++;
                self.m_progress[i] = progress;
                if (progress.QuantityProduced >= progress.Recipe.m_quantity || a_suspendRecipe) self.CurrentRecipe = null;
                self.ProgressCounter.Clear();
                self.LastCompletedRecipe = a_recipe;
                return true;
            }
            Log.Error(LogFilters.Recipes, string.Format("Unable to find progress for {0} on {1}", a_recipe, self.ActorId), null);
            return false;
        }

        [Restores(RPC, "SuspendRecipe")]
        public static void SuspendRecipe(int a_ownerId, Recipe a_recipe) {
            RecipeProgressComponent c = RecipeProgressComponent.Components.Get(a_ownerId);
            if (c.m_progress == null) return;
            for (int i = 0; i < c.m_progress.Count; i++) {
                if (!(c.m_progress[i].Recipe == a_recipe)) continue;
                c.ProgressCounter.Clear();
                c.CurrentRecipe = null;
                RecipeProgressComponent.Components.Commit(c, true);
                return;
            }
            Log.Error(LogFilters.Recipes, string.Format("Unable to find progress for {0} on {1}", a_recipe, a_ownerId), null);
        }
    }
}
