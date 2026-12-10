// Native UID assignment plus inline collector write barrier; C# typed assignment supplies managed GC barrier.
// Evidence: Recovery/codex-validation/native-uid-setter-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeUIDSettersCodex {
        // mov [rcx+30h],rdx; inline write barrier; Core.Utils.UID field offset 0x30
        [Restores("Core.ResearchTree.ResearchTreeSO/TreeEntry","set_ID")]
        public static void Write000(global::Core.ResearchTree.ResearchTreeSO.TreeEntry self,global::Core.Utils.UID value)=>global::Core.ResearchTree.ResearchTreeSO.TreeEntry.__f_m_id(self)=value;
        // mov [rcx+48h],rdx; inline write barrier; Core.Utils.UID field offset 0x48
        [Restores("Core.ResearchTree.ResearchTreeSO/ResearchStream","set_ID")]
        public static void Write001(global::Core.ResearchTree.ResearchTreeSO.ResearchStream self,global::Core.Utils.UID value)=>global::Core.ResearchTree.ResearchTreeSO.ResearchStream.__f_m_id(self)=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Utils.UID field offset 0x10
        [Restores("Core.ResearchTree.ResearchStreamCategories/Category","set_ID")]
        public static void Write002(global::Core.ResearchTree.ResearchStreamCategories.Category self,global::Core.Utils.UID value)=>global::Core.ResearchTree.ResearchStreamCategories.Category.__f_m_id(self)=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Utils.UID field offset 0x10
        [Restores("Core.Equations.Elements.EquationElementBase","set_ID")]
        public static void Write003(global::Core.Equations.Elements.EquationElementBase self,global::Core.Utils.UID value)=>global::Core.Equations.Elements.EquationElementBase.__f_m_id(self)=value;
        // mov [rcx+20h],rdx; inline write barrier; Core.Utils.UID field offset 0x20
        [Restores("Core.SpawnZoning.SpawnZoneData","set_ID")]
        public static void Write004(global::Core.SpawnZoning.SpawnZoneData self,global::Core.Utils.UID value)=>global::Core.SpawnZoning.SpawnZoneData.__f_m_uid(self)=value;
        // mov [rcx+18h],rdx; inline write barrier; Core.Utils.UID field offset 0x18
        [Restores("Core.SpawnZoning.Rules.SpawnZoneRulesSO/Rule","set_ID")]
        public static void Write005(global::Core.SpawnZoning.Rules.SpawnZoneRulesSO.Rule self,global::Core.Utils.UID value)=>self.@Id=value;
        // mov [rcx+18h],rdx; inline write barrier; Core.Utils.UID field offset 0x18
        [Restores("Core.Common.ScriptableObjectWithGUID","set_ID")]
        public static void Write006(global::Core.Common.ScriptableObjectWithGUID self,global::Core.Utils.UID value)=>self.@GUID=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Utils.UID field offset 0x10
        [Restores("Core.TechTree.TechTreeSO/Package","set_ID")]
        public static void Write007(global::Core.TechTree.TechTreeSO.Package self,global::Core.Utils.UID value)=>global::Core.TechTree.TechTreeSO.Package.__f_m_id(self)=value;
        // mov [rcx+18h],rdx; inline write barrier; Core.Utils.UID field offset 0x18
        [Restores("Core.TechTree.TechTreeRebuySO/Entry","set_ID")]
        public static void Write008(global::Core.TechTree.TechTreeRebuySO.Entry self,global::Core.Utils.UID value)=>global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_id(self)=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Utils.UID field offset 0x10
        [Restores("Core.TechTree.TechTreeSO/Tier","set_ID")]
        public static void Write009(global::Core.TechTree.TechTreeSO.Tier self,global::Core.Utils.UID value)=>global::Core.TechTree.TechTreeSO.Tier.__f_m_id(self)=value;
        // mov [rcx+18h],rdx; inline write barrier; Core.Utils.UID field offset 0x18
        [Restores("Core.TownSettings.TownSettingElementCollection/TownSettingElement","set_ID")]
        public static void Write010(global::Core.TownSettings.TownSettingElementCollection.TownSettingElement self,global::Core.Utils.UID value)=>global::Core.TownSettings.TownSettingElementCollection.TownSettingElement.__f_m_id(self)=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Utils.UID field offset 0x10
        [Restores("Core.TownSettings.TownSettingOperation","set_ID")]
        public static void Write011(global::Core.TownSettings.TownSettingOperation self,global::Core.Utils.UID value)=>global::Core.TownSettings.TownSettingOperation.__f_m_id(self)=value;
    }
}
