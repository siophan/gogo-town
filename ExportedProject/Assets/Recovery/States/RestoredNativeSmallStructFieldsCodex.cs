// Exact native two-instruction 8-byte struct loads; native layout and typed field-offset evidence.
// Evidence: Recovery/codex-validation/native-small-struct-field-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeSmallStructFieldsCodex {
        // mov rax,[rcx+30h]; ret; Core.Utils.UID 8-byte struct, offset 0x30
        [Restores("Core.ResearchTree.ResearchTreeSO/TreeEntry","get_ID")]
        public static global::Core.Utils.UID Read000(global::Core.ResearchTree.ResearchTreeSO.TreeEntry self)=>global::Core.ResearchTree.ResearchTreeSO.TreeEntry.__f_m_id(self);
        // mov rax,[rcx+48h]; ret; Core.Utils.UID 8-byte struct, offset 0x48
        [Restores("Core.ResearchTree.ResearchTreeSO/ResearchStream","get_ID")]
        public static global::Core.Utils.UID Read001(global::Core.ResearchTree.ResearchTreeSO.ResearchStream self)=>global::Core.ResearchTree.ResearchTreeSO.ResearchStream.__f_m_id(self);
        // mov rax,[rcx+10h]; ret; Core.Utils.UID 8-byte struct, offset 0x10
        [Restores("Core.ResearchTree.ResearchStreamCategories/Category","get_ID")]
        public static global::Core.Utils.UID Read002(global::Core.ResearchTree.ResearchStreamCategories.Category self)=>global::Core.ResearchTree.ResearchStreamCategories.Category.__f_m_id(self);
        // mov rax,[rcx+80h]; ret; UnityEngine.Vector2Int 8-byte struct, offset 0x80
        [Restores("Core.UI.WorldSpace.PlacementCell","get_Coordinates")]
        public static global::UnityEngine.Vector2Int Read003(global::Core.UI.WorldSpace.PlacementCell self)=>self.@m_coordinates;
        // mov rax,[rcx+58h]; ret; Core.Utils.UID 8-byte struct, offset 0x58
        [Restores("Core.Achievements.AchievementManager","get_SerializationId")]
        public static global::Core.Utils.UID Read004(global::Core.Achievements.AchievementManager self)=>self.@m_serializationGUID;
        // mov rax,[rcx+10h]; ret; Core.Utils.UID 8-byte struct, offset 0x10
        [Restores("Core.Equations.Elements.EquationElementBase","get_ID")]
        public static global::Core.Utils.UID Read005(global::Core.Equations.Elements.EquationElementBase self)=>global::Core.Equations.Elements.EquationElementBase.__f_m_id(self);
        // mov rax,[rcx+50h]; ret; Core.Utils.UID 8-byte struct, offset 0x50
        [Restores("Core.Managers.Common.MascotManager","get_SerializationId")]
        public static global::Core.Utils.UID Read006(global::Core.Managers.Common.MascotManager self)=>self.@m_serializationGUID;
        // mov rax,[rcx+20h]; ret; Core.Utils.UID 8-byte struct, offset 0x20
        [Restores("Core.SpawnZoning.SpawnZoneData","get_ID")]
        public static global::Core.Utils.UID Read007(global::Core.SpawnZoning.SpawnZoneData self)=>global::Core.SpawnZoning.SpawnZoneData.__f_m_uid(self);
        // mov rax,[rcx+18h]; ret; Core.Utils.UID 8-byte struct, offset 0x18
        [Restores("Core.SpawnZoning.Rules.SpawnZoneRulesSO/Rule","get_ID")]
        public static global::Core.Utils.UID Read008(global::Core.SpawnZoning.Rules.SpawnZoneRulesSO.Rule self)=>self.@Id;
        // mov rax,[rcx+50h]; ret; Core.Utils.UID 8-byte struct, offset 0x50
        [Restores("Core.Grids.GridManager","get_SerializationId")]
        public static global::Core.Utils.UID Read009(global::Core.Grids.GridManager self)=>self.@m_serializationGUID;
        // mov rax,[rcx+18h]; ret; Core.Utils.UID 8-byte struct, offset 0x18
        [Restores("Core.Common.ScriptableObjectWithGUID","get_ID")]
        public static global::Core.Utils.UID Read010(global::Core.Common.ScriptableObjectWithGUID self)=>self.@GUID;
        // mov rax,[rcx+10h]; ret; Core.Utils.UID 8-byte struct, offset 0x10
        [Restores("Core.TechTree.TechTreeSO/Package","get_ID")]
        public static global::Core.Utils.UID Read011(global::Core.TechTree.TechTreeSO.Package self)=>global::Core.TechTree.TechTreeSO.Package.__f_m_id(self);
        // mov rax,[rcx+18h]; ret; Core.Utils.UID 8-byte struct, offset 0x18
        [Restores("Core.TechTree.TechTreeRebuySO/Entry","get_ID")]
        public static global::Core.Utils.UID Read012(global::Core.TechTree.TechTreeRebuySO.Entry self)=>global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_id(self);
        // mov rax,[rcx+10h]; ret; Core.Utils.UID 8-byte struct, offset 0x10
        [Restores("Core.TechTree.TechTreeSO/Tier","get_ID")]
        public static global::Core.Utils.UID Read013(global::Core.TechTree.TechTreeSO.Tier self)=>global::Core.TechTree.TechTreeSO.Tier.__f_m_id(self);
        // mov rax,[rcx+18h]; ret; Core.Utils.UID 8-byte struct, offset 0x18
        [Restores("Core.TownSettings.TownSettingElementCollection/TownSettingElement","get_ID")]
        public static global::Core.Utils.UID Read014(global::Core.TownSettings.TownSettingElementCollection.TownSettingElement self)=>global::Core.TownSettings.TownSettingElementCollection.TownSettingElement.__f_m_id(self);
        // mov rax,[rcx+10h]; ret; Core.Utils.UID 8-byte struct, offset 0x10
        [Restores("Core.TownSettings.TownSettingOperation","get_ID")]
        public static global::Core.Utils.UID Read015(global::Core.TownSettings.TownSettingOperation self)=>global::Core.TownSettings.TownSettingOperation.__f_m_id(self);
    }
}
