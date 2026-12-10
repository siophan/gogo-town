namespace GGT.Recovery.States
{
    public static class RestoredGameplayConstructorDefaultsCodex
    {
        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/EmoteTrigger", ".ctor")]
        public static void Construct(global::Core.Actors.Events.ActorEvent_BasicTimedSO.EmoteTrigger self)
        {
            self.@m_audioChance = -1f;
            self.@m_holdTime = -1f;
        }

        [Restores("Core.Cinematics.CinematicSequenceSO/SequenceEvent", ".ctor")]
        public static void Construct(global::Core.Cinematics.CinematicSequenceSO.SequenceEvent self)
        {
            self.@WaitUntilEnded = true;
        }

        [Restores("Core.Feelings.ExitChecks.ExitCheckDefault", ".ctor")]
        public static void Construct(global::Core.Feelings.ExitChecks.ExitCheckDefault self)
        {
            global::Core.Feelings.ExitChecks.ExitCheckDefault.__f_m_threshold(self) = 0.5f;
        }

        [Restores("Core.Feelings.ExitChecks.ExitCheckHunger", ".ctor")]
        public static void Construct(global::Core.Feelings.ExitChecks.ExitCheckHunger self)
        {
            global::Core.Feelings.ExitChecks.ExitCheckHunger.__f_m_moneySpentThreshold(self) = 0.5f;
            global::Core.Feelings.ExitChecks.ExitCheckHunger.__f_m_minStatTally(self) = 1;
        }

        [Restores("Core.Feelings.ExitChecks.ExitCheckShop", ".ctor")]
        public static void Construct(global::Core.Feelings.ExitChecks.ExitCheckShop self)
        {
            global::Core.Feelings.ExitChecks.ExitCheckShop.__f_m_minBagFillPercent(self) = 1f;
        }

        [Restores("Core.ImportExport.ImportCatalogueSO/ImportItem", ".ctor")]
        public static void Construct(global::Core.ImportExport.ImportCatalogueSO.ImportItem self)
        {
            self.@RequireSelfDiscovery = true;
        }

        [Restores("Core.Loot.LootableModule/LootData", ".ctor")]
        public static void Construct(global::Core.Loot.LootableModule.LootData self)
        {
            self.@SpawnAsCollectableIfPossible = true;
        }

        [Restores("Core.NPC.NPCDefLibrarySO/NPCDefGroup", ".ctor")]
        public static void Construct(global::Core.NPC.NPCDefLibrarySO.NPCDefGroup self)
        {
            self.@m_chance = 0.5f;
        }

        [Restores("Core.Produce.WeightedQuantityProduce/ProduceItem", ".ctor")]
        public static void Construct(global::Core.Produce.WeightedQuantityProduce.ProduceItem self)
        {
            self.@QuantityPerItem = -1;
        }

        [Restores("Core.ResearchTree.ResearchTreeSO/TreeEntry", ".ctor")]
        public static void Construct(global::Core.ResearchTree.ResearchTreeSO.TreeEntry self)
        {
            self.@NumPurchases = -1;
        }

        [Restores("Core.SpawnZoning.SpawnZoneTimingRule", ".ctor")]
        public static void Construct(global::Core.SpawnZoning.SpawnZoneTimingRule self)
        {
            global::Core.SpawnZoning.SpawnZoneTimingRule.__f_m_spawnTick(self) = 60;
        }

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_GameFlags/FlagValue", ".ctor")]
        public static void Construct(global::Core.Story.Elements.Triggers.StoryElement_Trigger_GameFlags.FlagValue self)
        {
            self.@Value = true;
        }

        [Restores("Core.TechTree.TechTreeRebuySO/Entry", ".ctor")]
        public static void Construct(global::Core.TechTree.TechTreeRebuySO.Entry self)
        {
            global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_amountToUnlock(self) = 1;
            global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_maxPurchaseCount(self) = -1;
        }

    }
}
