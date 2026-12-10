using Core.UI.Visuals;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoGenericBindCodex
    {
        private const string Type = "Core.UI.Visuals.UIV_GenericBind`1";

        [Restores(Type, "Bind")]
        public static void Bind<T>(UIV_GenericBind<T> self, T target) where T : class
        {
            if (ReferenceEquals(self.BindTarget, target))
                return;
            if (self.BindTarget != null)
                self.RemoveBinds();
            self.BindTarget = target;
            if (self.BindTarget != null)
            {
                self.AddBinds();
                self.BindsChanged();
            }
        }

        [Restores(Type, "Clear")]
        public static void Clear<T>(UIV_GenericBind<T> self) where T : class
        {
            self.Bind(null);
        }

        [Restores(Type, "OnDeactivateInternal")]
        public static void Deactivate<T>(UIV_GenericBind<T> self, bool saveDesiredState) where T : class
        {
            self.Bind(null);
        }

        [Restores(Type, "CanBind")]
        public static bool CanBind<T>(UIV_GenericBind<T> self, T value) where T : class
        {
            return true;
        }

        [Restores(Type, "TryBind")]
        public static bool TryBind<T, TValue>(UIV_GenericBind<T> self, TValue target)
            where T : class where TValue : class
        {
            if (target is T value && self.CanBind(value))
            {
                self.Bind(value);
                self.Activate(true);
                return true;
            }
            self.Deactivate(true);
            return false;
        }
    }
}
