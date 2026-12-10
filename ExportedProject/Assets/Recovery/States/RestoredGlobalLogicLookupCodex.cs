using System.Collections.Generic;
using Core.Assets;
using Core.Actors.Modules;
using Core.GameLogic;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Native GlobalVars_Logic cache and UID resolution, 0x180B4A980..0x180B4B73D.
    // Preserve lookup order and required references; missing entries are not silently skipped.
    public static class RestoredGlobalLogicLookupCodex
    {
        [Restores("Core.GameLogic.GlobalVars_Logic", "BuildCache")]
        public static void Build(GlobalVars_Logic self)
        {
            if (self.m_cache == null || self.m_cache.Count == 0)
                self.m_cache = AssetManager.Instance.GetAssetsOfType<VariableGroupSO>();
            if (self.m_standaloneActions == null || self.m_standaloneActions.Count == 0)
                self.m_standaloneActions = AssetManager.Instance.GetAssetsOfType<StandaloneActionSO>();
            self.BuildGlobalActionDefinitionCache();
            if (self.m_actionDefHolders == null || self.m_actionDefHolders.Count == 0)
            {
                self.m_actionDefHolders = AssetManager.Instance.GetAssetsWithInterface<IActionDefinitionHolder>();
                self.m_actionDefHolders.Add(self);
            }
        }

        [Restores("Core.GameLogic.GlobalVars_Logic", "BuildGlobalActionDefinitionCache")]
        public static void BuildDefinitions(GlobalVars_Logic self)
        {
            if (self.m_globalActionDefinitions != null && self.m_globalActionDefinitions.Count != 0) return;
            var list = new List<ActionsModule.ActionDefinition>();
            Append(self, list);
            self.m_globalActionDefinitions = list;
        }

        [Restores("Core.GameLogic.GlobalVars_Logic", "GetDefinitions")]
        public static void Definitions(GlobalVars_Logic self, ref List<ActionsModule.ActionDefinition> definitions)
        {
            Append(self, definitions);
        }

        private static void Append(GlobalVars_Logic self, List<ActionsModule.ActionDefinition> list)
        {
            list.Add(self.PickUpAction);
            list.Add(self.Storage_Take);
            list.Add(self.Storage_Place);
            list.Add(self.Storage_Sort);
            list.Add(self.ForageAction);
            list.Add(self.LootAction);
            list.Add(self.ManageAction);
            list.Add(self.Maker_Place);
            list.Add(self.Maker_Take);
            list.Add(self.ActionStage_Join);
            list.Add(self.ActionStage_Cancel);
            list.Add(self.ActionStage_Begin);
            list.Add(self.CollectTreasureAction);
        }

        [Restores("Core.GameLogic.GlobalVars_Logic", "GetLogicGroup")]
        public static LogicGroup.VariableGroup Lookup(GlobalVars_Logic self, UID guid)
        {
            if (self.Courier_Collect.GUID == guid) return self.Courier_Collect;
            if (self.Courier_Deliver.GUID == guid) return self.Courier_Deliver;
            if (self.Teleport.GUID == guid) return self.Teleport;
            if (self.ProcessFeelings.GUID == guid) return self.ProcessFeelings;
            if (self.LeaveTown.GUID == guid) return self.LeaveTown;
            if (self.InitialTouristSpawn.GUID == guid) return self.InitialTouristSpawn;
            if (self.SpawnPlayer.GUID == guid) return self.SpawnPlayer;
            if (self.SpawnIn.GUID == guid) return self.SpawnIn;
            if (self.SpawnOut.GUID == guid) return self.SpawnOut;
            if (self.ItemHit.GUID == guid) return self.ItemHit;
            if (self.StinkGross.GUID == guid) return self.StinkGross;
            if (self.StinkVomit.GUID == guid) return self.StinkVomit;
            if (self.CleanReaction.GUID == guid) return self.CleanReaction;
            if (self.Garbird_Bins.GUID == guid) return self.Garbird_Bins;
            if (self.Garbird_Scare.GUID == guid) return self.Garbird_Scare;
            self.BuildCache();
            foreach (var group in self.m_cache)
                if (group.VariableGroup.GUID == guid) return group.VariableGroup;
            foreach (var standalone in self.m_standaloneActions)
                if (standalone.Logic.VariableGroup.GUID == guid) return standalone.Logic.VariableGroup;
            return null;
        }
    }
}
