using Core.Actors.Modules;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
 public static class RestoredActorIconFallbackCodex {
  // Native 0x180DDA1C0: NPC icon bypasses validity checks; otherwise walk PARENTS.
  // MethodRef 0x184D26960 is ComponentCollection<IconModule.Component>.TryGetInParents.
  [Restores("Core.Actors.Modules.IconModule","GetIconOrElse")]
  public static AssetReferenceSprite Get(int a_actorId,AssetReferenceSprite a_fallback) {
   if(NPCDefinitionModule.Component.Components.TryGet(a_actorId,out var npc)) return npc.m_npcDef.Icon;
   if(IconModule.Components.TryGetInParents(a_actorId,out var icon,out _)&&icon.Source.m_iconSprite!=null&&icon.Source.m_iconSprite.RuntimeKeyIsValid()) return icon.Source.m_iconSprite;
   return a_fallback;
  }
  [Restores("Core.Actors.Modules.IconModule/Component","GetSpriteRef")]
  public static AssetReferenceSprite Sprite(ref IconModule.Component self)=>self.Source.m_iconSprite;
 }
}
