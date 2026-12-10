using Core.GameData.Data;using Core.UI;using Core.UI.Map;using UnityEngine;using UnityEngine.UI;
namespace GGT.Recovery.States {
 public static class RestoredMapFilterBuildCodex {
  [Restores("Core.UI.Map.UIV_MapFilters","Build")]
  public static void Build(UIV_MapFilters self,MapFiltersSO a_filters,Sprite a_defaultSprite){self.m_defaultSprite=a_defaultSprite;self.m_filters=a_filters;self.CreateButtons();}
  [Restores("Core.UI.Map.UIV_MapFilters","CreateButtons")]
  public static void Create(UIV_MapFilters self){
   self.m_parent.ReturnAllChildren(self.m_togglePrefab,ref self.m_toggleList);self.m_filterList.Clear();var active=GameData_MapFilters.ActiveFilters;
   foreach(var filter in self.m_filters.m_filters){
    if(filter.IsHidden)continue;
    var toggle=self.m_parent.CreatePooledChild(self.m_togglePrefab,(Transform)self.m_toggleContainer);self.m_toggleList.Add(toggle);self.m_filterList.Add(filter);
    toggle.SetLabel(filter.DisplayName);toggle.SetToggle(active.GetFilterState(self.OwnerActorId,filter),true);
    if(!filter.ShowIcon)toggle.SetToggleSprite(null);else{var sprite=filter.IconSprite;if(!sprite)sprite=self.m_defaultSprite;toggle.SetToggleSprite(sprite);}
    if(!filter.ShowMap)toggle.SetColour(filter.GetIconColour(-1));else toggle.SetColour(filter.GetMapColour(-1));
    toggle.SetToggleMaterial((int)filter.VisualType==1?self.m_hashedTreatment:null);toggle.OnSubmitted.AddListener(self.EVENT_OnSubmitted);
   }
   UILayoutHelper.AlignVertically(self.m_toggleContainer,self.m_spacing,self.m_padding,false,true);
   UINavigationHelper.VerticalNavigation<Selectable>(self.m_toggleList.ConvertAll(toggle=>(Selectable)toggle.Button),1,true);
  }
 }
}
