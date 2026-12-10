using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredInputMapLifecycleCodex
    {
        [Restores("DWC_Input/CameraActions", "Enable")]
        public static void Enable(ref global::DWC_Input.CameraActions self) => self.Get().Enable();

        [Restores("DWC_Input/CameraActions", "Disable")]
        public static void Disable(ref global::DWC_Input.CameraActions self) => self.Get().Disable();

        [Restores("DWC_Input/CameraActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.CameraActions self) => self.Get().enabled;

        [Restores("DWC_Input/CameraActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.CameraActions self) => self.Get();

        [Restores("DWC_Input/ChatActions", "Enable")]
        public static void Enable(ref global::DWC_Input.ChatActions self) => self.Get().Enable();

        [Restores("DWC_Input/ChatActions", "Disable")]
        public static void Disable(ref global::DWC_Input.ChatActions self) => self.Get().Disable();

        [Restores("DWC_Input/ChatActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.ChatActions self) => self.Get().enabled;

        [Restores("DWC_Input/ChatActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.ChatActions self) => self.Get();

        [Restores("DWC_Input/CommonActions", "Enable")]
        public static void Enable(ref global::DWC_Input.CommonActions self) => self.Get().Enable();

        [Restores("DWC_Input/CommonActions", "Disable")]
        public static void Disable(ref global::DWC_Input.CommonActions self) => self.Get().Disable();

        [Restores("DWC_Input/CommonActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.CommonActions self) => self.Get().enabled;

        [Restores("DWC_Input/CommonActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.CommonActions self) => self.Get();

        [Restores("DWC_Input/GameActions", "Enable")]
        public static void Enable(ref global::DWC_Input.GameActions self) => self.Get().Enable();

        [Restores("DWC_Input/GameActions", "Disable")]
        public static void Disable(ref global::DWC_Input.GameActions self) => self.Get().Disable();

        [Restores("DWC_Input/GameActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.GameActions self) => self.Get().enabled;

        [Restores("DWC_Input/GameActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.GameActions self) => self.Get();

        [Restores("DWC_Input/HeldItemsActions", "Enable")]
        public static void Enable(ref global::DWC_Input.HeldItemsActions self) => self.Get().Enable();

        [Restores("DWC_Input/HeldItemsActions", "Disable")]
        public static void Disable(ref global::DWC_Input.HeldItemsActions self) => self.Get().Disable();

        [Restores("DWC_Input/HeldItemsActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.HeldItemsActions self) => self.Get().enabled;

        [Restores("DWC_Input/HeldItemsActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.HeldItemsActions self) => self.Get();

        [Restores("DWC_Input/PlayerActions", "Enable")]
        public static void Enable(ref global::DWC_Input.PlayerActions self) => self.Get().Enable();

        [Restores("DWC_Input/PlayerActions", "Disable")]
        public static void Disable(ref global::DWC_Input.PlayerActions self) => self.Get().Disable();

        [Restores("DWC_Input/PlayerActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.PlayerActions self) => self.Get().enabled;

        [Restores("DWC_Input/PlayerActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.PlayerActions self) => self.Get();

        [Restores("DWC_Input/PlayerVehicleActions", "Enable")]
        public static void Enable(ref global::DWC_Input.PlayerVehicleActions self) => self.Get().Enable();

        [Restores("DWC_Input/PlayerVehicleActions", "Disable")]
        public static void Disable(ref global::DWC_Input.PlayerVehicleActions self) => self.Get().Disable();

        [Restores("DWC_Input/PlayerVehicleActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.PlayerVehicleActions self) => self.Get().enabled;

        [Restores("DWC_Input/PlayerVehicleActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.PlayerVehicleActions self) => self.Get();

        [Restores("DWC_Input/ToolActions", "Enable")]
        public static void Enable(ref global::DWC_Input.ToolActions self) => self.Get().Enable();

        [Restores("DWC_Input/ToolActions", "Disable")]
        public static void Disable(ref global::DWC_Input.ToolActions self) => self.Get().Disable();

        [Restores("DWC_Input/ToolActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.ToolActions self) => self.Get().enabled;

        [Restores("DWC_Input/ToolActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.ToolActions self) => self.Get();

        [Restores("DWC_Input/UIActions", "Enable")]
        public static void Enable(ref global::DWC_Input.UIActions self) => self.Get().Enable();

        [Restores("DWC_Input/UIActions", "Disable")]
        public static void Disable(ref global::DWC_Input.UIActions self) => self.Get().Disable();

        [Restores("DWC_Input/UIActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.UIActions self) => self.Get().enabled;

        [Restores("DWC_Input/UIActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.UIActions self) => self.Get();

        [Restores("DWC_Input/UI_InventoryActions", "Enable")]
        public static void Enable(ref global::DWC_Input.UI_InventoryActions self) => self.Get().Enable();

        [Restores("DWC_Input/UI_InventoryActions", "Disable")]
        public static void Disable(ref global::DWC_Input.UI_InventoryActions self) => self.Get().Disable();

        [Restores("DWC_Input/UI_InventoryActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.UI_InventoryActions self) => self.Get().enabled;

        [Restores("DWC_Input/UI_InventoryActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.UI_InventoryActions self) => self.Get();

        [Restores("DWC_Input/UI_LoadSaveActions", "Enable")]
        public static void Enable(ref global::DWC_Input.UI_LoadSaveActions self) => self.Get().Enable();

        [Restores("DWC_Input/UI_LoadSaveActions", "Disable")]
        public static void Disable(ref global::DWC_Input.UI_LoadSaveActions self) => self.Get().Disable();

        [Restores("DWC_Input/UI_LoadSaveActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.UI_LoadSaveActions self) => self.Get().enabled;

        [Restores("DWC_Input/UI_LoadSaveActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.UI_LoadSaveActions self) => self.Get();

        [Restores("DWC_Input/UI_MinigameActions", "Enable")]
        public static void Enable(ref global::DWC_Input.UI_MinigameActions self) => self.Get().Enable();

        [Restores("DWC_Input/UI_MinigameActions", "Disable")]
        public static void Disable(ref global::DWC_Input.UI_MinigameActions self) => self.Get().Disable();

        [Restores("DWC_Input/UI_MinigameActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.UI_MinigameActions self) => self.Get().enabled;

        [Restores("DWC_Input/UI_MinigameActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.UI_MinigameActions self) => self.Get();

        [Restores("DWC_Input/UI_PhoneActions", "Enable")]
        public static void Enable(ref global::DWC_Input.UI_PhoneActions self) => self.Get().Enable();

        [Restores("DWC_Input/UI_PhoneActions", "Disable")]
        public static void Disable(ref global::DWC_Input.UI_PhoneActions self) => self.Get().Disable();

        [Restores("DWC_Input/UI_PhoneActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.UI_PhoneActions self) => self.Get().enabled;

        [Restores("DWC_Input/UI_PhoneActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.UI_PhoneActions self) => self.Get();

        [Restores("DWC_Input/UI_PlaceStructureActions", "Enable")]
        public static void Enable(ref global::DWC_Input.UI_PlaceStructureActions self) => self.Get().Enable();

        [Restores("DWC_Input/UI_PlaceStructureActions", "Disable")]
        public static void Disable(ref global::DWC_Input.UI_PlaceStructureActions self) => self.Get().Disable();

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_enabled")]
        public static bool IsEnabled(ref global::DWC_Input.UI_PlaceStructureActions self) => self.Get().enabled;

        [Restores("DWC_Input/UI_PlaceStructureActions", "op_Implicit")]
        public static InputActionMap AsActionMap(global::DWC_Input.UI_PlaceStructureActions self) => self.Get();

    }
}
