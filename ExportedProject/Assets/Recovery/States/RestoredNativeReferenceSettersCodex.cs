// Native reference assignment plus inline collector write barrier; C# typed assignment supplies managed GC barrier.
// Evidence: Recovery/codex-validation/native-reference-setter-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeReferenceSettersCodex {
        // mov [rcx+70h],rdx; inline write barrier; Core.Audio.SoundData field offset 0x70
        [Restores("Core.UI.Typewriter","SetWriteSound")]
        public static void Write000(global::Core.UI.Typewriter self,global::Core.Audio.SoundData value)=>self.@m_writeSound=value;
        // mov [rcx+18h],rdx; inline write barrier; Core.UI.WorldSpace.PlacementVisual field offset 0x18
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation","Create")]
        public static void Write001(global::Core.UI.WorldSpace.Validation.PlacementValidation self,global::Core.UI.WorldSpace.PlacementVisual value)=>global::Core.UI.WorldSpace.Validation.PlacementValidation.__bf_Parent(self)=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Debugging.UI.QuickInfo.DebugQuickInfo field offset 0x10
        [Restores("Core.Debugging.UI.QuickInfo.DebugQuickInfoBase","SetSource")]
        public static void Write002(global::Core.Debugging.UI.QuickInfo.DebugQuickInfoBase self,global::Core.Debugging.UI.QuickInfo.DebugQuickInfo value)=>global::Core.Debugging.UI.QuickInfo.DebugQuickInfoBase.__f_m_source(self)=value;
        // mov [rcx+10h],rdx; inline write barrier; Core.Level.WorldData field offset 0x10
        [Restores("Core.Level.GameModeData/Instance","set_ActiveWorldData")]
        public static void Write003(global::Core.Level.GameModeData.Instance self,global::Core.Level.WorldData value)=>global::Core.Level.GameModeData.Instance.__f_m_activeWorldData(self)=value;
        // mov [rcx+18h],rdx; inline write barrier; Core.Level.LevelData field offset 0x18
        [Restores("Core.Level.GameModeData/Instance","set_PrimaryLevelData")]
        public static void Write004(global::Core.Level.GameModeData.Instance self,global::Core.Level.LevelData value)=>global::Core.Level.GameModeData.Instance.__f_m_primaryLevelData(self)=value;
    }
}
