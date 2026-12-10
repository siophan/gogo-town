using Core.Input.Wrapper;
using Core.Localization;
using Core.UI.Visuals;
using Core.UI.Components;
using TMPro;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredUILabelFitCodex {
        const string F="Core.UI.Components.UIC_FitToText";
        [Restores("Core.UI.Visuals.UIV_Label","CreateInternal")]
        public static void CreateLabel(UIV_Label self) {
            self.__base_CreateInternal();
            if(!self.m_fitToText)self.m_fitToText=self.GetComponent<UIC_FitToText>();
        }
        [Restores("Core.UI.Visuals.UIV_Label","Set")]
        public static void SetLabel(UIV_Label self,LocalizedString a_value) {
            self.m_textComponent.Set(a_value,ELocalPlayerId.None);
            if(self.m_fitToText)self.m_fitToText.Refresh();
        }
        [Restores(F,"Refresh")]
        public static void Refresh(UIC_FitToText self) {
            if(!self.m_label)return;
            var preferred=self.m_label.GetPreferredValues();
            if(self.m_horizontal)self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,(self.m_horizontalPadding+self.m_horizontalPadding)+preferred.x);
            if(self.m_vertical)self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,(self.m_verticalPadding+self.m_verticalPadding)+preferred.y);
            self.m_refreshNextFrame=false;
        }
        [Restores(F,"CreateInternal")]
        public static void Create(UIC_FitToText self)=>self.Refresh();
        [Restores(F,"OnActivateInternal")]
        public static void Activate(UIC_FitToText self,bool a_saveDesiredState)=>self.Refresh();
        [Restores(F,"DoUpdateInternal")]
        public static void Update(UIC_FitToText self,float a_deltaTime) {if(self.m_refreshNextFrame)self.Refresh();}
        [Restores(F,"HandleOnTextChanged")]
        public static void TextChanged(UIC_FitToText self,Object a_obj) {if(a_obj==self.m_label)self.m_refreshNextFrame=true;}
        [Restores(F,"RegisterEventsInternal")]
        public static void Register(UIC_FitToText self)=>TMPro_EventManager.TEXT_CHANGED_EVENT.Add(self.HandleOnTextChanged);
        [Restores(F,"DeregisterEventsInternal")]
        public static void Deregister(UIC_FitToText self)=>TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(self.HandleOnTextChanged);
    }
}
