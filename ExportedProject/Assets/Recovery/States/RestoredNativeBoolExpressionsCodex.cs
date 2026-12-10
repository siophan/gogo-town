// Complete native cmp/setcc/ret leaves; typed storage, no Unity lifecycle assumptions.
// Evidence: Recovery/codex-validation/native-bool-expression-audit/verified-fields.json
namespace GGT.Recovery.States { public static class RestoredNativeBoolExpressionsCodex {
 // cmp byte ptr [rcx+0D8h],0; sete al; ret at field offset 0xd8
 [Restores("Core.UI.UIManager","get_IsCoopIndicatorAllowed")]
 public static bool Read000(global::Core.UI.UIManager self)=>!self.@m_hideCoopIndicator;
 // cmp dword ptr [rcx+58h],1; setne al; ret at field offset 0x58
 [Restores("Core.UI.Inventory.Modes.InventoryMode_Generic_Terrain","CanExitGroup")]
 public static bool Read001(global::Core.UI.Inventory.Modes.InventoryMode_Generic_Terrain self)=>unchecked((int)self.@m_selectionMode) != 1;
 // cmp dword ptr [rcx+60h],1; sete al; ret at field offset 0x60
 [Restores("Core.UI.Inventory.Modes.InventoryMode_Paint","get_HideHover")]
 public static bool Read002(global::Core.UI.Inventory.Modes.InventoryMode_Paint self)=>unchecked((int)self.@m_mode) == 1;
 // cmp dword ptr [rcx+68h],0; setg al; ret at field offset 0x68
 [Restores("Core.UI.Inventory.Modes.InventoryMode_Generic_Zones/Item","get_IsInstance")]
 public static bool Read003(global::Core.UI.Inventory.Modes.InventoryMode_Generic_Zones.Item self)=>unchecked((int)self.@ActorId) > 0;
 // cmp dword ptr [rcx+0A0h],2; sete al; ret at field offset 0xa0
 [Restores("Core.UI.Menus.Storage.UIV_UIFloater","get_IsActiveState")]
 public static bool Read004(global::Core.UI.Menus.Storage.UIV_UIFloater self)=>unchecked((int)self.@m_state) == 2;
 // cmp dword ptr [rcx+160h],0; sete al; ret at field offset 0x160
 [Restores("Core.UI.Menus.Storage.UIV_StorageListItem","get_IsEmpty")]
 public static bool Read005(global::Core.UI.Menus.Storage.UIV_StorageListItem self)=>unchecked((int)self.@m_quantity) == 0;
 // cmp dword ptr [rcx+128h],2; setne al; ret at field offset 0x128
 [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Jailbreak","get_CanProcessInput")]
 public static bool Read006(global::Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Jailbreak self)=>unchecked((int)self.@m_mode) != 2;
 // cmp dword ptr [rcx+0D8h],0; seta al; ret at field offset 0xd8
 [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoSearch","get_IsOpen")]
 public static bool Read007(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoSearch self)=>unchecked((uint)self.@m_mode) > 0;
 // cmp dword ptr [rcx+28h],0; sete al; ret at field offset 0x28
 [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_RoutedLocationWidget/PlayerLocationCache/CacheItem","get_HasPosition")]
 public static bool Read008(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_RoutedLocationWidget.PlayerLocationCache.CacheItem self)=>unchecked((int)self.@m_pendingPathCount) == 0;
 // cmp dword ptr [rcx+0C8h],0; setg al; ret at field offset 0xc8
 [Restores("Core.UI.Menus.Manage.UIV_ManageInfo","IsMorePrev")]
 public static bool Read009(global::Core.UI.Menus.Manage.UIV_ManageInfo self)=>unchecked((int)self.@m_currentPage) > 0;
 // cmp byte ptr [rcx+0E8h],0; sete al; ret at field offset 0xe8
 [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem","get_CanDelete")]
 public static bool Read010(global::Core.UI.Menus.TownSelect.UIV_TownSelectItem self)=>!self.@m_isActiveProfile;
 // cmp byte ptr [rcx+148h],0; sete al; ret at field offset 0x148
 [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical","get_CanDelete")]
 public static bool Read011(global::Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical self)=>!self.@m_isActiveProfile;
 // cmp dword ptr [rcx+28h],0; setg al; ret at field offset 0x28
 [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect","get_HasTarget")]
 public static bool Read012(global::Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect self)=>unchecked((int)self.@m_actorId) > 0;
 // cmp byte ptr [rcx+80h],0; sete al; ret at field offset 0x80
 [Restores("Core.Options.UI.UIV_OptionsPanel","get_UseProvider")]
 public static bool Read013(global::Core.Options.UI.UIV_OptionsPanel self)=>!self.@m_combineAllOptions;
 // cmp dword ptr [rcx+80h],0; sete al; ret at field offset 0x80
 [Restores("Core.Managers.Common.GameManager","UserPerformedQuit")]
 public static bool Read014(global::Core.Managers.Common.GameManager self)=>unchecked((int)self.@m_quitPhase) == 0;
 // cmp byte ptr [rcx+4Ah],0; sete al; ret at field offset 0x4a
 [Restores("Core.Audio.AudioManager/AudioEvent_Global","CulledByListener")]
 public static bool Read015(global::Core.Audio.AudioManager.AudioEvent_Global self)=>!global::Core.Audio.AudioManager.AudioEvent.__f_m_isVolumeAudible(self);
 // cmp dword ptr [rcx+18h],2; sete al; ret at field offset 0x18
 [Restores("Core.GameEvents.GameEventCollection/Data","get_HasTargetPlayer")]
 public static bool Read016(global::Core.GameEvents.GameEventCollection.Data self)=>unchecked((int)global::Core.GameEvents.GameEventCollection.Data.__f_m_eventType(self)) == 2;
 // cmp dword ptr [rcx+130h],0; seta al; ret at field offset 0x130
 [Restores("Core.Saving.LoadSaveManager","get_HasPendingSaveCommit")]
 public static bool Read017(global::Core.Saving.LoadSaveManager self)=>unchecked((uint)self.@m_saveCommitState) > 0;
 // cmp dword ptr [rcx+6Ch],1; sete al; ret at field offset 0x6c
 [Restores("Core.Level.TerrainType","get_IsWater")]
 public static bool Read018(global::Core.Level.TerrainType self)=>unchecked((int)self.@m_category) == 1;
 // cmp dword ptr [rcx+20h],1; sete al; ret at field offset 0x20
 [Restores("Core.Localization.LocalizedStringPathAttribute","get_AbsolutePath")]
 public static bool Read019(global::Core.Localization.LocalizedStringPathAttribute self)=>unchecked((int)global::Core.Localization.LocalizedStringPathAttribute.__bf_PathType(self)) == 1;
}}
