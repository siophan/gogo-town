using Core.Actors;
using Core.Actors.Modules;
using Core.Commands;
using Core.Localization;
using Core.Seeds;

namespace GGT.Recovery.States {
    // Core.Actors.Modules.PlanterModule+Component planting entry points (objdump 0x180e00320 / 0x180e01290).
    // The only native callers of GrowModule.Component.SetGrowth / ClearGrowth outside GrowSystem itself.
    public static class RestoredPlanterPlant {
        const string PC = "Core.Actors.Modules.PlanterModule/Component";

        [Restores(PC, "Plant")]
        public static void Plant(int a_actorId, SeedType a_seedType) {
            if (!PlanterModule.Component.Components.TryGet(a_actorId, out PlanterModule.Component planterC)) return;
            planterC.PlantedSeed = a_seedType;
            GrowModule.Component.SetGrowth(a_actorId, a_seedType);
            PlanterModule.Component.Components.Commit(planterC, true);
        }

        // Equip from the manage menu (CMD_EquipManagedItem_Planter). Records the seed as the LASTPLANTED global
        // variable (LocalizationVariables.Set inlined). Native only commits the component in the clear branch;
        // the set branch writes PlantedSeed through `this` and leaves committing to the caller.
        [Restores(PC, "EquipItem")]
        public static void EquipItem(ref PlanterModule.Component self, int a_guid, int a_agentId, SeedType a_item) {
            if (self.PlantedSeed == a_item) return;
            self.PlantedSeed = a_item;
            if (self.PlantedSeed != null) {
                LocalizationVariables.__f_m_uidVariables(LocalizationManager.Instance.m_globalVariables)[PlanterModule.GLOBALVAR_LASTPLANTED] = self.PlantedSeed.GUID;
                GrowModule.Component.SetGrowth(self.ActorId, self.PlantedSeed);
            } else {
                GrowModule.Component.ClearGrowth(self.ActorId, false, GrowModule.Component.EState.Empty, true);
                self.Commit(true);
            }
        }

        // Core.Commands.CMD_EquipManagedItem_Planter::get_ComponentCollection (0x180975b00).
        [Restores("Core.Commands.CMD_EquipManagedItem_Planter", "get_ComponentCollection")]
        public static ComponentCollection<PlanterModule.Component> Cmd_get_ComponentCollection(CMD_EquipManagedItem_Planter self) =>
            PlanterModule.Component.Components;
    }
}
