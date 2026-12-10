using Core.Interfaces;
using Core.Localization;
using Core.Networking;
using Core.Options.ParamTypes;

namespace GGT.Recovery.States
{
    public static class RestoredOptionsPermissionCodex
    {
        [Restores("Core.Options.ParamTypes.OptionParam_Permission", ".ctor")]
        public static void Construct(OptionParam_Permission self, PlayerPermissionSO permissions, PlayerPermissionSO.EMPPermission permission)
        {
            self.Source = permissions;
            self.Permission = permission;
            self.DisplayText = new LocalizedString(string.Format("MP/Permission/{0}", permission));
        }

        [Restores("Core.Options.ParamTypes.OptionParam_Permission", "GetDefault")]
        public static bool GetDefault(OptionParam_Permission self)
        {
            return (self.Source.DefaultPermissions & self.Permission) == self.Permission;
        }

        [Restores("Core.Networking.PlayerPermissionSO", "HasPermission")]
        public static bool HasPermission(PlayerPermissionSO self, PlayerPermissionSO.EMPPermission permission)
        {
            return (self.DefaultPermissions & permission) == permission;
        }

        [Restores("Core.Networking.PlayerPermissionSO", "GetKey")]
        public static string GetKey(PlayerPermissionSO permission, string keyName)
        {
            return string.Concat(permission.name, "_", keyName);
        }

        [Restores("Core.Options.ParamTypes.OptionParam_SO", "get_Labels")]
        public static LocalizedString[] GetLabels(OptionParam_SO self)
        {
            var result = new LocalizedString[OptionParam_SO.__f_m_values(self).Length];
            for (int i = 0; i < OptionParam_SO.__f_m_values(self).Length; i++)
            {
                if (OptionParam_SO.__f_m_values(self)[i] is IDisplayItem display)
                    result[i] = display.DisplayName;
            }
            return result;
        }

        [Restores("Core.Options.ParamTypes.OptionParam_SO", "TryGetResult")]
        public static bool TryGetResult<T>(OptionParam_SO self, int value, out T result) where T : IDisplayItem
        {
            result = default;
            if (value < 0 || value >= OptionParam_SO.__f_m_values(self).Length)
                return false;
            if (!(OptionParam_SO.__f_m_values(self)[value] is T match))
                return false;
            result = match;
            return true;
        }
    }
}
