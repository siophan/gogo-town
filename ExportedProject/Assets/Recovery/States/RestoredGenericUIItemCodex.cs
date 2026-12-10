using Core.UI.Selectables;
using Core.UI.Visuals.ItemList;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredGenericUIItemCodex
    {
        private const string Target = "Core.UI.Visuals.ItemList.UIV_Item`1";

        [Restores(Target, ".ctor")]
        public static void Construct<T>(UIV_Item<T> self) where T : class
        {
            self.OnSubmitted = new Callback<UIV_Item<T>>();
            self.OnSelected = new Callback<UIV_Item<T>>();
        }

        [Restores(Target, "Awake")]
        public static void Awake<T>(UIV_Item<T> self) where T : class
        {
            self.Button = self.GetComponent<UIS_Button>();
        }

        [Restores(Target, "OnEnableInternal")]
        public static void Enable<T>(UIV_Item<T> self) where T : class
        {
            self.Button.OnSubmitted.AddListener(self.HandleOnSubmit);
            self.Button.OnSelected.AddListener(self.HandleOnSelect);
        }

        [Restores(Target, "OnDisableInternal")]
        public static void Disable<T>(UIV_Item<T> self) where T : class
        {
            self.Button.OnSubmitted.RemoveListener(self.HandleOnSubmit);
            self.Button.OnSelected.RemoveListener(self.HandleOnSelect);
        }

        [Restores(Target, "HandleOnSubmit")]
        public static void Submit<T>(UIV_Item<T> self, UIS_Button button) where T : class
        {
            self.OnSubmitted?.Invoke(self);
        }

        [Restores(Target, "HandleOnSelect")]
        public static void Select<T>(UIV_Item<T> self, UIS_Button button, bool isSelected) where T : class
        {
            if (isSelected)
            {
                self.OnSelected?.Invoke(self);
            }
            self.OnSelectInternal(isSelected);
        }

        [Restores(Target, "Bind")]
        public static void Bind<T>(UIV_Item<T> self, T target) where T : class
        {
            if (ReferenceEquals(self.BindTarget, target))
            {
                return;
            }
            if (self.BindTarget != null)
            {
                self.RemoveBinds();
            }
            self.BindTarget = target;
            if (self.BindTarget != null)
            {
                self.AddBinds();
                self.BindsChanged();
            }
        }

        [Restores(Target, "Clear")]
        public static void Clear<T>(UIV_Item<T> self) where T : class
        {
            self.Bind(null);
        }

        [Restores(Target, "OnDeactivateInternal")]
        public static void Deactivate<T>(UIV_Item<T> self, bool saveDesiredState) where T : class
        {
            GGT.Recovery.UI.RestoredUIVisualBase.OnDeactivateInternal(self, saveDesiredState);
            self.Bind(null);
        }
    }
}
