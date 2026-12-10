using Core.UI.Roadmap;using Core.UI.TreasurePresent;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUIRoadmapPipCodex {
 [Restores("Core.UI.Roadmap.UIV_RoadmapSectionItem","Set")]public static void Item(UIV_RoadmapSectionItem self,string a_label){self.m_label.text=a_label;}
 [Restores("Core.UI.Roadmap.UIV_RoadmapSection","Set")]public static void Section(UIV_RoadmapSection self,RoadmapDataSO.RoadmapSection a_section){self.m_title.text=a_section.Title;self.m_bgImage.color=a_section.Colour;foreach(var label in a_section.Items){var item=Object.Instantiate(self.m_itemPrefab,self.m_itemContainer);item.Set(label);}}
 [Restores("Core.UI.TreasurePresent.UIV_TutorialPip","SetState")]public static void Pip(UIV_TutorialPip self,UIV_TutorialPip.EState a_state){self.m_filledImage.gameObject.SetActive(a_state==UIV_TutorialPip.EState.Active||a_state==UIV_TutorialPip.EState.Complete);self.m_completeImage.gameObject.SetActive(a_state==UIV_TutorialPip.EState.Complete);self.m_nextImage.gameObject.SetActive(a_state==UIV_TutorialPip.EState.Next);self.m_activeImage.gameObject.SetActive(a_state==UIV_TutorialPip.EState.Active);}
}}
