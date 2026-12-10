using Core.UI.Menus;
namespace GGT.Recovery.States {public static class RestoredHUDMenuActivationCodex {
 // Native UIMenu_HUD::OnActivateInternal calls base before required Todo.Activate(false).
 [Restores("Core.UI.Menus.UIMenu_HUD","OnActivateInternal")]
 public static void Activate(UIMenu_HUD self,bool save){self.__base_OnActivateInternal(save);self.m_todoList.Activate(false);}
}}
