using System.Collections.Generic;using Core.Map;using Core.UI.Map;using Core.Player;using Core.Utils;using Core.Actors.Modules;using Core.UserIcons;using Core.Addressable;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererCollectCodex {
  const string T="Core.Map.MapIconRTRenderer";
  // AddressableLoad remains the existing exported-Editor resource adapter. This recovers
  // native renderer cache/listener ordering, not the missing original Addressables catalog.
  [Restores(T,"GetIconSprite")]
  public static Sprite GetIconSprite(MapIconRTRenderer self,int a_actorId,MapFiltersSO.Filter a_filter){
   if(a_filter.TryUseIconModule&&MapIconRTRenderer.__f_m_loadedSprites(self).TryGetValue(a_actorId,out var sprite))return sprite;
   if(a_filter.TryUseIconModule&&!MapIconRTRenderer.__f_m_spriteLoaders(self).ContainsKey(a_actorId)){
    var reference=UserIconModule.Components.Has(a_actorId)?UserIconModule.GetIcon(a_actorId):IconModule.GetIconOrElse(a_actorId,null);
    if(reference!=null&&reference.RuntimeKeyIsValid()){
     var loader=new SpriteLoader();loader.OnLoadComplete.AddListener(s=>MapIconRTRenderer.__f_m_loadedSprites(self)[a_actorId]=s);
     loader.Load(reference);MapIconRTRenderer.__f_m_spriteLoaders(self)[a_actorId]=loader;
    }
   }
   return a_filter.IconSprite?a_filter.IconSprite:MapIconRTRenderer.__f_m_defaultSprite(self);
  }
  [Restores(T,"CollectIcon")]
  public static void CollectIcon(MapIconRTRenderer self,int a_actorId,MapFiltersSO.Filter a_filter,Vector2 a_gridPos,float a_zoomPercent){
   if(MapIconRTRenderer.__f_m_collectedActors(self).Contains(a_actorId))return;
   bool distant=a_zoomPercent<=.2f;var abstraction=a_filter.DistanceAbstraction;if(distant&&(int)abstraction==2)return;
   Color colour=a_filter.GetIconColour(a_actorId);bool player=a_actorId>=1&&a_actorId<=4;
   if(player){var colours=PlayerManager.Instance.m_playerColourData.Colours;int index=a_actorId-1;colour=index<colours.Length?colours[index].BaseColour:ColourUtils.GetRandomColour(index,0f,1f);}
   Sprite sprite;
   if(distant&&(int)abstraction==0)sprite=a_filter.IconSprite??MapIconRTRenderer.__f_m_defaultSprite(self);
   else{sprite=self.GetIconSprite(a_actorId,a_filter);if(a_filter.TryUseIconModule&&MapIconRTRenderer.__f_m_loadedSprites(self).ContainsKey(a_actorId))colour=Color.white;}
   var entry=new MapIconRTRenderer.IconEntry{color=colour,gridPosition=a_gridPos};
   if(player)MapIconRTRenderer.__f_m_playerEntries(self).Add(entry);
   if(!MapIconRTRenderer.__f_m_iconBatches(self).TryGetValue(sprite,out var batch)){batch=new List<MapIconRTRenderer.IconEntry>();MapIconRTRenderer.__f_m_iconBatches(self)[sprite]=batch;}
   batch.Add(entry);MapIconRTRenderer.__f_m_collectedActors(self).Add(a_actorId);
  }
 }
}
