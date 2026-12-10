using System;
using Core.Actors.Types;
using Core.Assets;
using Core.Debugging;
using Core.Managers;
using Core.Networking;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Player;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // Core.Networking.PlayerPermissionSO (pass 10, area "server"). Translated from objdump of GameAssembly.dll
    // (addresses per method). HasPermission x2 / GetKey / get_DisplayName were restored by earlier passes.
    public static class R10ServerPermissions {
        const string T = "Core.Networking.PlayerPermissionSO";

        // xor eax,eax; ret
        [Restores(T, "GetSpriteRef")]
        public static AssetReferenceSprite GetSpriteRef(PlayerPermissionSO self) => null;

        // 0x1809794b0
        [Restores(T, "TryGetPlayerPermissions")]
        public static bool TryGetPlayerPermissions(int a_playerId, out PlayerPermissionSO a_permission) {
            a_permission = null;
            if (!SingletonManager<PlayerManager>.Instance.IsCoop || a_playerId == 1) return false;
            if (!PlayerActorType.Component.Components.TryGet(a_playerId, out PlayerActorType.Component comp)) return false;
            a_permission = comp.PermissionType;
            return a_permission;
        }

        // 0x1809798d0 (tail-calls GetDefaultPermissionsOrElse)
        [Restores(T, "GetDefaultPermissions")]
        public static PlayerPermissionSO GetDefaultPermissions(bool a_isLocalPlayer) {
            if (!PlayerPermissionSO.s_defaultPermission)
                PlayerPermissionSO.s_defaultPermission =
                    SingletonManager<AssetManager>.Instance.GetAssetWithName<PlayerPermissionSO>("GGT_PlayerPermissions_Low", false);
            if (!PlayerPermissionSO.s_defaultPermission)
                throw new Exception("Unable to find default permission");
            return PlayerPermissionSO.GetDefaultPermissionsOrElse(PlayerPermissionSO.s_defaultPermission, a_isLocalPlayer);
        }

        // 0x180979b90. Key = 0x7a + 4 * a_isLocalPlayer (122 default_mp_permissions / 126 default_local_permissions).
        [Restores(T, "GetDefaultPermissionsOrElse")]
        public static PlayerPermissionSO GetDefaultPermissionsOrElse(PlayerPermissionSO a_default, bool a_isLocalPlayer) {
            EOptionsKeys key = a_isLocalPlayer ? EOptionsKeys.default_local_permissions : EOptionsKeys.default_mp_permissions;
            int index = GameOptions.Options.GetOption(key, 0);
            if (GameOptions.Options.TryGetParam(key, out OptionParam_SO param)) {
                // approx: inlined OptionParam_SO.TryGetResult<PlayerPermissionSO> (index range check + type check of m_values[index])
                if (param.TryGetResult(index, out PlayerPermissionSO result)) return result;
            }
            return a_default;
        }

        // 0x180979d40. Native ORs the parsed EOptionsKeys value itself into the permission mask and tests the
        // asset's DefaultPermissions against that same value (one stack slot, one Enum.TryParse<EOptionsKeys>).
        // Evidence (objdump): 0x180979fa8 loads MethodRef Enum.TryParse<Core.Options.EOptionsKeys> (slot 0x184d05600, the same
        // slot PlatformOptions uses), out value at 0x50(%rsp); 0x180979ff9 ebx = that value; 0x180979ffd edi = DefaultPermissions
        // & ebx; 0x18097a02e GetOption(key = ebx, default = edi == ebx); 0x18097a03a r12d |= ebx; 0x18097a0a7 Permissions = r12d.
        [Restores(T, "SetPermissions")]
        public static void SetPermissions(ref PlayerActorType.Component a_playerComponent, PlayerPermissionSO a_permissions) {
            a_playerComponent.PermissionType = a_permissions;
            int mask = 0;
            string[] names = Enum.GetNames(typeof(PlayerPermissionSO.EMPPermission));
            for (int i = 0; i < names.Length; i++) {
                string name = names[i];
                if (name == "None") continue;
                string keyName = a_permissions.name + "_" + name; // inlined GetKey
                if (!Enum.TryParse(keyName, false, out EOptionsKeys key)) {
                    Log.Error((object)("Unable to find options key for " + keyName +
                        ", Did you add a new permission and not set up the optionscollection?"), (UnityEngine.Object)null);
                    continue;
                }
                int keyValue = (int)key;
                int def = ((int)a_permissions.DefaultPermissions & keyValue) == keyValue ? 1 : 0;
                if (GameOptions.Options.GetOption(key, def) != 1) continue;
                mask |= keyValue;
            }
            a_playerComponent.Permissions = (PlayerPermissionSO.EMPPermission)mask;
        }

        // 0x18097a110
        [Restores(T, "OnPermissionChanged")]
        public static void OnPermissionChanged(PlayerPermissionSO a_permission, PlayerPermissionSO.EMPPermission a_valuePermission, bool a_value) {
            if (!SingletonManager<PlayerManager>.Instance.IsCoop) return;
            if (!NetworkState.IsOnlineCoopHost) return;
            foreach (int id in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                if (id == 1) continue;
                if (!PlayerActorType.Component.Components.TryGet(id, out PlayerActorType.Component comp)) continue;
                if (comp.PermissionType) {
                    if (comp.PermissionType != a_permission) continue;
                }
                comp.PermissionType = a_permission;
                if (!a_value) comp.Permissions = comp.Permissions & ~a_valuePermission;
                else comp.Permissions = comp.Permissions | a_valuePermission;
                comp.Commit(true);
            }
        }
    }
}
