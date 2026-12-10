using Core.UI.Map;using Core.UI.Menus.Phone.AppMenus;using UnityEngine;using UnityEngine.EventSystems;
namespace GGT.Recovery.States {public static class RestoredMapAppInteractionsCodex {
 const string T="Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Map";
 [Restores(T,".ctor")]public static void Constructor(UIMenu_PhoneApp_Map self)=>self.m_panSpeed=10f;
 [Restores(T,"get_Map")]public static UIV_Map Map(UIMenu_PhoneApp_Map self)=>self.m_map;
 [Restores(T,"INPUT_OnJumpToPlayer")]public static void Jump(UIMenu_PhoneApp_Map self)=>self.m_map.m_trackMode=0;
 [Restores(T,"INPUT_OnZoomIn")]public static void ZoomIn(UIMenu_PhoneApp_Map self,bool a_down){if(a_down)self.m_zoomMode=(UIMenu_PhoneApp_Map.EZoomMode)1;else if((int)self.m_zoomMode==1)self.m_zoomMode=0;}
 [Restores(T,"INPUT_OnZoomOut")]public static void ZoomOut(UIMenu_PhoneApp_Map self,bool a_down){if(a_down)self.m_zoomMode=(UIMenu_PhoneApp_Map.EZoomMode)2;else if((int)self.m_zoomMode==2)self.m_zoomMode=0;}
 [Restores(T,"StartDrag")]public static void Start(UIMenu_PhoneApp_Map self,Vector2 a_eventDataPosition){if(self.m_dragging)return;self.m_dragging=true;self.m_startScreenPosition=a_eventDataPosition;self.m_startDragPosition=self.m_map.m_currentPosition;self.m_startDragDelta=(Vector2)self.m_map.m_rawImage.rectTransform.position-a_eventDataPosition;self.m_map.m_trackMode=(UIV_Map.ETrackMode)1;}
 [Restores(T,"StopDrag")]public static void Stop(UIMenu_PhoneApp_Map self){if(self.m_dragging)self.m_dragging=false;}
 [Restores(T,"OnPointerDown")]public static void Down(UIMenu_PhoneApp_Map self,PointerEventData eventData)=>self.StartDrag(eventData.position);
 [Restores(T,"OnPointerUp")]public static void Up(UIMenu_PhoneApp_Map self,PointerEventData eventData)=>self.StopDrag();
}}
