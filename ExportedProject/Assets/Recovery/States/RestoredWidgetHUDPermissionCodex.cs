using Core.Story;using Core.Widgets;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDPermissionCodex {
 [Restores("Core.Widgets.WidgetHUDDef","get_CanMove")]public static bool CanMove(WidgetHUDDef self)=>self.m_canMove||self.CanMoveIfFlagTrue&&StoryManager.Instance.IsFlagActive(self.CanMoveFlag);
}}
