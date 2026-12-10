using UnityEngine;using Core.UI.Components;using Core.Utils;using Core.Tools.Extensions;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorAreaCodex {
 [Restores("Core.Utils.UIHelper","GetLocalCorners")]
 public static Vector3[] Local(Rect a_rect){return new[]{new Vector3(a_rect.x,a_rect.y,0),new Vector3(a_rect.x,a_rect.y+a_rect.height,0),new Vector3(a_rect.x+a_rect.width,a_rect.y+a_rect.height,0),new Vector3(a_rect.x+a_rect.width,a_rect.y,0)};}
 [Restores("Core.Utils.UIHelper","GetWorldCorners")]
 public static Vector3[] World(Rect a_rect,RectTransform a_rectTransform){var corners=UIHelper.GetLocalCorners(a_rect);var matrix=a_rectTransform.localToWorldMatrix;for(int i=0;i<4;i++)corners[i]=matrix.MultiplyPoint(corners[i]);return corners;}
 [Restores("Core.Tools.Extensions.RectExtensions","Encapsulate")]
 public static Rect Encapsulate(Rect a_rect,RectTransform a_transform){var corners=UIHelper.GetWorldCorners(a_transform.rect,a_transform);foreach(var corner in corners)a_rect=RectExtensions.Encapsulate(a_rect,(Vector2)corner);return a_rect;}
 [Restores("Core.UI.Components.UIV_ScreenCursor","CacheArea")]
 public static Rect Cache(UIV_ScreenCursor self){Rect area=default;for(int i=0;i<self.m_panContainer.childCount;i++)area=RectExtensions.Encapsulate(area,(RectTransform)self.m_panContainer.GetChild(i));area.xMin-=50f;area.xMax+=50f;area.yMin-=50f;area.yMax+=50f;return area;}
}}
