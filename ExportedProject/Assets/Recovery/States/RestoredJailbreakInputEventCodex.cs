using Core.GameData;
using Core.GameData.Data;
using Core.UI;
using Core.UI.Menus.Phone;
using DG.Tweening;
using Jailbreak;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace GGT.Recovery.States
{
    public static class RestoredJailbreakInputEventCodex
    {
        [Restores("Jailbreak.JailbreakSO/Instance","EVENT_OnInputEvent")]
        public static void Event(JailbreakSO.Instance self,InputEventPtr pointer,InputDevice device)
        {
            if(JailbreakSO.Instance.__f_m_appUnlockListener(self)==null||!pointer.valid
                ||(pointer.type!=StateEvent.Type&&pointer.type!=DeltaStateEvent.Type))return;
            var button=pointer.GetFirstButtonPressOrNull(-1f,true);if(button==null)return;
            if(JailbreakSO.Instance.__f_m_appUnlockListener(self).OnEvent(button,out bool step,out bool all))
            {
                var phone=UIManager.Instance.GetTopInstance<UIMenu_Phone>();
                var app=self.Source.m_jailbreakApp;
                if(object.ReferenceEquals(phone,null))throw new System.NullReferenceException();
                if(GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps))
                {
                    apps.Add(-1,true,app,1,true);
                    phone.AddApp(app);
                    phone.RegenerateNavigation();
                }
                self.DeregisterJailbreakAppActivation();
            }
            else if(step)
            {
                var phone=UIManager.Instance.GetTopInstance<UIMenu_Phone>();
                phone.m_appContainer.DOComplete(false);
                phone.m_appContainer.DOShakeAnchorPos(.3f,5f,10,90f,false,true,ShakeRandomnessMode.Full);
            }
        }
    }
}
