using Core.UI.Components;using Core.Actors.Types;using Core.Actors.Modules;
namespace GGT.Recovery.States {public static class RestoredUISelectableItemCodex {
 [Restores("Core.UI.Components.UIV_SelectableItemCount","Set")]
 public static void Set(UIV_SelectableItemCount self,ItemActorType a_actorType){self.m_itemActorType=a_actorType;var icon=self.m_itemActorType.GetModule<IconModule>();self.m_image.Load(icon==null?null:icon.m_iconSprite);}
}}
