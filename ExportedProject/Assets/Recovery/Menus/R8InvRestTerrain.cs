using Core.Level;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Prompts;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_Terrain.OnCursorPositionChanged (ISIL InventoryMode_Generic_Terrain.txt).
    // Fields: +0x38 m_list, +0x40 CurrentItem, +0x68 m_lastTerrainType, +0x70 m_hasTerrain, +0x78 m_promptData.
    public static class R8InvRestTerrain {
        const string T = "Core.UI.Inventory.Modes.InventoryMode_Generic_Terrain";

        [Restores(T, "OnCursorPositionChanged")]
        public static void OnCursorPositionChanged(InventoryMode_Generic_Terrain self, UIV_PromptGroup a_promptGroup) {
            if (self.CurrentItem == null) return;
            if (self.m_promptData == null) {
                self.m_promptData = new UIV_Prompt.Data[2];
                self.m_promptData[0] = self.Inventory.m_terraformDef;
                self.m_promptData[1] = self.Inventory.m_eyeDropDef;
            }
            if (self.HasTerrainTypeChanged(out TerrainType terrainType)) {
                self.m_lastTerrainType = terrainType;
                // Inlined HasData(m_lastTerrainType, null).
                self.m_hasTerrain = self.m_lastTerrainType != null && self.HasData(self.m_lastTerrainType, null);
                if (self.m_lastTerrainType != null)
                    self.m_promptData[1].Label.SetParameter("TerrainType", self.m_lastTerrainType.DisplayName);
            }
            if (self.m_lastTerrainType != null && self.m_hasTerrain && !(self.CurrentItem.Data == self.m_lastTerrainType)) {
                a_promptGroup.Set(self.m_promptData);
                return;
            }
            UIV_Prompt.Data[] single = new UIV_Prompt.Data[1];
            single[0] = self.Inventory.m_terraformDef;
            a_promptGroup.Set(single);
        }
    }
}
