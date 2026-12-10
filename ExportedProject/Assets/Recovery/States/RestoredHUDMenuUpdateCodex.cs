using Core.UI.Menus;
namespace GGT.Recovery.States {public static class RestoredHUDMenuUpdateCodex {
 [Restores("Core.UI.Menus.UIMenu_HUD","DoUpdateInternal")]
 public static void Update(UIMenu_HUD self,float delta){self.__base_DoUpdateInternal(delta);self.RefreshActions(self.OwnerActorId);}
}}
