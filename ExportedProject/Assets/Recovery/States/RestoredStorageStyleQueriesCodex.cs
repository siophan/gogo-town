using Core.UI.Menus.Storage;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
 public static class RestoredStorageStyleQueriesCodex {
  // Native mov rax,[rcx+130h]; ret. Outer m_storageStyle @0x128 + value-type Style.Sprite @0x8.
  [Restores("Core.UI.Menus.Storage.UIV_StorageList","get_DefaultStorageSprite")]
  public static AssetReferenceSprite Storage(UIV_StorageList self)=>self.m_storageStyle.Sprite;
  // Native mov rax,[rcx+190h]; ret. Outer m_groundStyle @0x188 + value-type Style.Sprite @0x8.
  [Restores("Core.UI.Menus.Storage.UIV_StorageList","get_DefaultGroundSprite")]
  public static AssetReferenceSprite Ground(UIV_StorageList self)=>self.m_groundStyle.Sprite;
 }
}
