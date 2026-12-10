using System.Collections.Generic;
using System.Linq;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.NPC;
using Core.Recipes;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using RecipeInventory = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>;

namespace GGT.Recovery.States {
    // Round 8 (visbindB): MannequinBind (dresses a mannequin in the clothing recipes slotted in its inventory).
    public static class R8VisBindBMannequin {
        const string MB = "Core.Visuals.Types.Components.MannequinBind";

        [Restores(MB, ".ctor")]
        public static void MB_Ctor(MannequinBind self) {
            self.m_customClothing = new NPCVisualData(true);
            self.m_visualDefStack = new List<NPCVisualData>();
        }

        [Restores(MB, "OnSetBindsInternal")]
        public static void MB_OnSetBindsInternal(MannequinBind self, bool a_isFreshlyCreated) {
            self.m_index = self.AddListener<RecipeInventory.Component>(new EventDelegate(self.EVENT_OnRecipeUpdated));
            if (self.m_mannequinVisual != null) {
                ActorVisual.__bf_FromPoolType(self.m_mannequinVisual) = (ActorVisual.PoolType)0;
                ActorVisual.__bf_IsPooled(self.m_mannequinVisual) = false;
            }
            self.Regenerate();
            ActorVisual.__bf_FromPoolType(self.m_mannequinVisual) = (ActorVisual.PoolType)0;
            ActorVisual.__bf_IsPooled(self.m_mannequinVisual) = false;
            self.m_mannequinVisual.gameObject.SetActive(true);
            self.m_mannequinVisual.RectifyVisualInternal();
        }

        [Restores(MB, "OnClearBindsInternal")]
        public static void MB_OnClearBindsInternal(MannequinBind self) {
            self.RemoveListener<RecipeInventory.Component>(self.m_index, new EventDelegate(self.EVENT_OnRecipeUpdated));
            // Inlined ClearData.
            self.m_customClothing = new NPCVisualData(true);
            self.m_visualDefStack.Clear();
            if (self.m_mannequinVisual != null) self.m_mannequinVisual.ReturnVisual();
        }

        [Restores(MB, "EVENT_OnRecipeUpdated")]
        public static void MB_EVENT_OnRecipeUpdated(MannequinBind self, int a_actorId) => self.Regenerate();

        [Restores(MB, "ClearData")]
        public static void MB_ClearData(MannequinBind self) {
            self.m_customClothing = new NPCVisualData(true);
            self.m_visualDefStack.Clear();
        }

        static void ApplyClothing(MannequinBind self, Recipe recipe) {
            if (recipe == null) return;
            if (recipe.m_output is ClothingItemActorType clothing) self.m_customClothing.SetClothingTemplate(clothing.Template);
        }

        // Every slotted clothing recipe (or only the configured slot) is layered over the mannequin's base outfit stack.
        [Restores(MB, "Regenerate")]
        public static void MB_Regenerate(MannequinBind self) {
            if (self.m_visDef == null) return;
            if (self.m_mannequinVisual == null) return;
            self.m_customClothing.Clear();
            RecipeInventory.Component inventory = RecipeInventory.Components.Get(self.m_actorId);
            Dictionary<int, Recipe> slots = RecipeInventory.Component.__f_m_slots(ref inventory);
            if (!self.m_specificSlotIndex.Override) {
                foreach (KeyValuePair<int, Recipe> pair in slots) ApplyClothing(self, pair.Value);
            } else {
                int index = Core.Common.OverrideValue<int>.__f_m_value(ref self.m_specificSlotIndex);
                RecipeInventory.Slot[] slotDefs = RecipeInventory.__f_m_slots(inventory.Source);
                if (index >= 0 && index < slotDefs.Length && slots.TryGetValue(slotDefs[index].GUID, out Recipe recipe))
                    ApplyClothing(self, recipe);
            }
            List<NPCVisualDefinition_Outfit_BaseSO> defs = self.m_visDef.m_visualDefinitionStack.ToList();
            NPCDefinitionModule.RebuildOpStack(ref self.m_visualDefStack, defs, self.m_customClothing);
            self.m_mannequinVisual.RegenerateHumanVisual(self.m_actorId, self.m_visDef, null, self.m_visualDefStack.ToArray());
            int pose = self.m_specificAnimationIndex.Override
                ? Core.Common.OverrideValue<int>.__f_m_value(ref self.m_specificAnimationIndex) : -1;
            self.m_mannequinVisual.SetMannequinPose(self.m_actorId, pose);
        }
    }
}
