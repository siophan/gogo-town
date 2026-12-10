using System.Collections.Generic;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI;
using Core.UI.Visuals.Notifications;
using DG.Tweening;
using UnityEngine;
using N=Core.UI.Visuals.Notifications.NotificationStyleSO.INotification;
namespace GGT.Recovery.States {
public static class RestoredNotificationItemCodex {
 const string T="Core.UI.Visuals.Notifications.UIV_NotificationItemBase";
 [Restores(T,".ctor")]public static void Init(UIV_NotificationItemBase self){self.m_notificationStyles=new List<UIC_NotificationStyle_FX>();}
 [Restores(T,"get_Dead")]public static bool Dead(UIV_NotificationItemBase self)=>self.Exiting&&!DOTween.IsTweening(self.RectTransform,false)&&!DOTween.IsTweening(self.Group,false);
 [Restores(T,"get_TotalTime")]public static float TotalTime(UIV_NotificationItemBase self)=>N.GetDisplayTime(self.m_notification);
 [Restores(T,"get_Style")]public static NotificationStyleSO Style(UIV_NotificationItemBase self)=>self.m_notification.Style;
 [Restores(T,"SetPrefab")]public static void Prefab(UIV_NotificationItemBase self,UIV_NotificationItemBase prefab){self.Prefab=prefab;}
 [Restores(T,"CreateInternal")]public static void Create(UIV_NotificationItemBase self){self.__base_CreateInternal();self.m_notificationStyles.Clear();self.GetComponentsInChildren<UIC_NotificationStyle_FX>(true,self.m_notificationStyles);}
 [Restores(T,"OnReturnToPoolInternal")]public static void Return(UIV_NotificationItemBase self){self.m_desiredActiveState=UIBehaviour.EState.None;self.Clean();}
 [Restores(T,"Enter")]public static void Enter(UIV_NotificationItemBase self){self.Exiting=false;self.Group.alpha=1f;if(self.m_notification.OverrideSoundData)self.PlaySFX(self.m_notification.OverrideSoundData);else if(self.m_notification.Style&&self.m_notification.Style.DefaultSoundData)self.PlaySFX(self.m_notification.Style.DefaultSoundData);foreach(var style in self.m_notificationStyles)style.TryTriggerFX(self.m_notification);}
 [Restores(T,"Clean")]public static void Clean(UIV_NotificationItemBase self){foreach(var style in self.m_notificationStyles)style.gameObject.SetActive(false);}
 [Restores(T,"PlaySFX")]public static void Sound(UIV_NotificationItemBase self,SoundData sound){if(sound)AudioManager.Instance.PlaySoundGlobal(sound,true,false);}
 [Restores(T,"Set")]public static void Set(UIV_NotificationItemBase self,N notification){self.m_notification=notification;self.SetStyle(notification.Style);self.SetInternal();}
 [Restores(T,"SetStyle")]public static void SetStyle(UIV_NotificationItemBase self,NotificationStyleSO style){if(!style)style=self.m_defaultStyle;if(self.m_icon)self.m_icon.sprite=self.GetIconFromStyle(style);self.m_colouredElement.color=style.Colour;}
 [Restores(T,"GetIconFromStyle")]public static Sprite Icon(UIV_NotificationItemBase self,NotificationStyleSO style)=>style.Icon;
 [Restores(T,"SetPosition")]public static void Position(UIV_NotificationItemBase self,float y){self.m_positionTween.Kill(false);self.m_positionTween=self.RectTransform.DOAnchorPosY(y,.5f,false);}
 [Restores(T,"Exit")]public static void Exit(UIV_NotificationItemBase self){self.Exiting=true;}
 [Restores("Core.UI.Visuals.Notifications.UIV_NotificationItemBase`1","get_Notification")]public static TNotification Notification<TNotification>(UIV_NotificationItemBase<TNotification> self)where TNotification:N=>(TNotification)self.m_notification;
 [Restores("Core.UI.Visuals.Notifications.UIV_NotificationItem","SetInternal")]public static void Text(UIV_NotificationItem self){self.m_text.Set(self.Notification.Text.IsEmpty?LocalizedString.Empty:self.Notification.Text,ELocalPlayerId.None);}
}}
