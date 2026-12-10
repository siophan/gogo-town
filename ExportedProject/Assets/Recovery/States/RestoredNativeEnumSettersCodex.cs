// Exact native two-instruction enum stores; typed metadata and native field-offset evidence.
// Evidence: Recovery/codex-validation/native-enum-setter-audit/verified-fields.json
namespace GGT.Recovery.States {
    public static class RestoredNativeEnumSettersCodex {
        // mov [rcx+54h],edx; ret; System.Int32 enum, offset 0x54
        [Restores("Core.UI.Alignment.UIC_Alignable","Core.UI.Alignment.IAlignable.set_Horizontal")]
        public static void Write000(global::Core.UI.Alignment.UIC_Alignable self,global::Core.UI.Alignment.IAlignable.EHorizontal value)=>global::Core.UI.Alignment.UIC_Alignable.__bf_Core_UI_Alignment_IAlignable_Horizontal(self)=value;
        // mov [rcx+58h],edx; ret; System.Int32 enum, offset 0x58
        [Restores("Core.UI.Alignment.UIC_Alignable","Core.UI.Alignment.IAlignable.set_Vertical")]
        public static void Write001(global::Core.UI.Alignment.UIC_Alignable self,global::Core.UI.Alignment.IAlignable.EVertical value)=>global::Core.UI.Alignment.UIC_Alignable.__bf_Core_UI_Alignment_IAlignable_Vertical(self)=value;
        // mov [rcx+0C0h],edx; ret; System.Int32 enum, offset 0xc0
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectPanel","SetMode")]
        public static void Write002(global::Core.UI.Menus.TownSelect.UIV_TownSelectPanel self,global::Core.UI.Menus.TownSelect.UIV_TownSelectPanel.EMode value)=>self.@m_mode=value;
        // mov [rcx+10h],edx; ret; System.Int32 enum, offset 0x10
        [Restores("Core.Alerts.DynamicDynamicAlert","SetSource")]
        public static void Write003(global::Core.Alerts.DynamicDynamicAlert self,global::Core.Alerts.DynamicDynamicAlert.ESource value)=>global::Core.Alerts.DynamicDynamicAlert.__bf_Source(self)=value;
    }
}
