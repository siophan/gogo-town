using Core.Input.Wrapper;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Options.UI;
using Core.Options.UI.Controls;
using Core.UISelection;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsControlCodex
    {
        private const string Target = "Core.Options.UI.Controls.UIV_OptionsControl";

        [Restores(Target, "get_HasFocus")]
        public static bool HasFocus(UIV_OptionsControl self)
        {
            var selection = SelectionManager.Instance.Get(self.OwnerPlayerId);
            var selected = selection.CurrentSelectedObject;
            return selected == self.Selectable.gameObject;
        }

        [Restores(Target, "RegisterOptionEventListeners")]
        public static void RegisterOptionListeners(UIV_OptionsControl self)
        {
            GameOptions.OnAnyValueChanged.AddListener(self.EVENT_OnAnyValueChanged);
            self.AddControlListeners();
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_OptionsControl self)
        {
            GameOptions.OnAnyValueChanged.RemoveListener(self.EVENT_OnAnyValueChanged);
            self.RemoveControlListeners();
        }

        [Restores(Target, "CreateInternal")]
        public static void Create(UIV_OptionsControl self)
        {
            GGT.Recovery.UI.RestoredUIVisualBase.CreateInternal(self);
            if (!self.Selectable)
            {
                UIV_OptionsControl.__bf_Selectable(self) = self.GetComponent<Selectable>();
            }
        }

        [Restores(Target, "Set")]
        public static void Set(UIV_OptionsControl self, IOptionsContainer options, OptionParamBase option)
        {
            self.OptionsMenu = options;
            self.m_option = option;
            self.m_title.Set(option.DisplayText, ELocalPlayerId.None);
            self.SetInternal();
            self.RegisterOptionEventListeners();
        }

        [Restores(Target, "EVENT_OnAnyValueChanged")]
        public static void AnyValueChanged(UIV_OptionsControl self, EOptionsKeys key)
        {
            if (self.m_option != null && self.m_option.Key == key)
            {
                self.OnChanged();
            }
        }

        [Restores(Target, "Select")]
        public static void Select(UIV_OptionsControl self)
        {
            var manager = SelectionManager.Instance;
            var playerId = self.OwnerPlayerId;
            var selected = self.Selectable.gameObject;
            manager.Get(playerId).SetSelectedObject(selected, true);
        }
    }
}
