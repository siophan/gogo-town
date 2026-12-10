// Exact native two-instruction enum loads; typed metadata and native field-offset evidence.
// Evidence: Recovery/codex-validation/native-enum-field-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeEnumFieldsCodex {
        // mov eax,[rcx+60h]; ret; System.Int32 enum, offset 0x60
        [Restores("Core.UI.Inventory.Modes.InventoryMode_Move","get_MoveState")]
        public static global::Core.UI.Inventory.Modes.InventoryMode_Move.EMoveState Read000(global::Core.UI.Inventory.Modes.InventoryMode_Move self)=>self.@m_state;
        // mov eax,[rcx+54h]; ret; System.Int32 enum, offset 0x54
        [Restores("Core.UI.Alignment.UIC_Alignable","Core.UI.Alignment.IAlignable.get_Horizontal")]
        public static global::Core.UI.Alignment.IAlignable.EHorizontal Read001(global::Core.UI.Alignment.UIC_Alignable self)=>global::Core.UI.Alignment.UIC_Alignable.__bf_Core_UI_Alignment_IAlignable_Horizontal(self);
        // mov eax,[rcx+58h]; ret; System.Int32 enum, offset 0x58
        [Restores("Core.UI.Alignment.UIC_Alignable","Core.UI.Alignment.IAlignable.get_Vertical")]
        public static global::Core.UI.Alignment.IAlignable.EVertical Read002(global::Core.UI.Alignment.UIC_Alignable self)=>global::Core.UI.Alignment.UIC_Alignable.__bf_Core_UI_Alignment_IAlignable_Vertical(self);
        // mov eax,[rcx+1F8h]; ret; System.Int32 enum, offset 0x1f8
        [Restores("Core.UI.Menus.Storage.UIV_StorageList","get_Type")]
        public static global::Core.UI.Menus.Storage.UIV_StorageList.EType Read003(global::Core.UI.Menus.Storage.UIV_StorageList self)=>self.@m_type;
        // mov eax,[rcx+0A8h]; ret; System.Int32 enum, offset 0xa8
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSavePanel","get_Mode")]
        public static global::Core.UI.Menus.LoadSave.UIV_LoadSavePanel.EMode Read004(global::Core.UI.Menus.LoadSave.UIV_LoadSavePanel self)=>self.@m_mode;
        // mov eax,[rcx+0B8h]; ret; System.Int32 enum, offset 0xb8
        [Restores("Core.UI.Visuals.Actions.UIV_Action_PromptGroup","get_Mode")]
        public static global::Core.UI.Visuals.Actions.UIV_Action_PromptGroup.EMode Read005(global::Core.UI.Visuals.Actions.UIV_Action_PromptGroup self)=>self.@m_mode;
        // mov eax,[rcx+38h]; ret; System.Int32 enum, offset 0x38
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect","get_Mapping")]
        public static global::VisualSpiceBind.SpiceBindMapping Read006(global::Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect self)=>self.@m_mapping;
        // mov eax,[rcx+78h]; ret; System.Int32 enum, offset 0x78
        [Restores("Core.Mascot.MascotElementSO","get_Type")]
        public static global::Core.Mascot.MascotElementType Read007(global::Core.Mascot.MascotElementSO self)=>self.@m_mascotElementType;
        // mov eax,[rcx+78h]; ret; System.Int32 enum, offset 0x78
        [Restores("Core.Mascot.MascotElementSO","get_TypeEnum")]
        public static global::Core.Mascot.MascotElementType Read008(global::Core.Mascot.MascotElementSO self)=>self.@m_mascotElementType;
        // mov eax,[rcx+20h]; ret; System.Int32 enum, offset 0x20
        [Restores("Core.Progression.LeaderboardSO/Instance","get_ChallengeState")]
        public static global::Core.Progression.LeaderboardSO.Instance.EChallengeState Read009(global::Core.Progression.LeaderboardSO.Instance self)=>global::Core.Progression.LeaderboardSO.Instance.__f_m_currentChallengeState(self);
        // mov eax,[rcx+88h]; ret; System.Int32 enum, offset 0x88
        [Restores("Core.Level.TerrainType","get_SurfaceType")]
        public static global::Core.Level.TerrainType.SurfaceID Read010(global::Core.Level.TerrainType self)=>self.@m_surfaceType;
        // mov eax,[rcx+6Ch]; ret; System.Int32 enum, offset 0x6c
        [Restores("Core.Level.TerrainType","get_Category")]
        public static global::Core.Level.TerrainType.ECategory Read011(global::Core.Level.TerrainType self)=>self.@m_category;
        // mov eax,[rcx+74h]; ret; System.UInt32 enum, offset 0x74
        [Restores("Core.Level.TerrainType","get_AllowedPathingAgents")]
        public static global::Core.Grids.Pathing.PathFilter Read012(global::Core.Level.TerrainType self)=>self.@m_allowedPathingAgents;
    }
}
