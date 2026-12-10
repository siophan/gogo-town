using Core.Story;using Core.Widgets;
namespace GGT.Recovery.States {public static class RestoredWidgetHUDDefinitionCodex {
 [Restores("Core.Widgets.WidgetHUDDef",".ctor")]public static void Init(WidgetHUDDef self){self.Size=1;}
 [Restores("Core.Widgets.WidgetHUDDef","get_CanDelete")]public static bool Delete(WidgetHUDDef self)=>self.m_canDelete||self.CanDeleteIfFlagTrue&&StoryManager.Instance.IsFlagActive(self.CanDeleteFlag);
}}
