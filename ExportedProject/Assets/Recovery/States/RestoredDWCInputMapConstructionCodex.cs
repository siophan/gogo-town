namespace GGT.Recovery.States
{
    public static class RestoredDWCInputMapConstructionCodex
    {

        [Restores("DWC_Input", "get_Player")]
        public static DWC_Input.PlayerActions Player(DWC_Input self)
        {
            return new DWC_Input.PlayerActions(self);
        }

        [Restores("DWC_Input/PlayerActions", ".ctor")]
        public static void PlayerConstructor(ref DWC_Input.PlayerActions self, DWC_Input wrapper)
        {
            DWC_Input.PlayerActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_PlayerVehicle")]
        public static DWC_Input.PlayerVehicleActions PlayerVehicle(DWC_Input self)
        {
            return new DWC_Input.PlayerVehicleActions(self);
        }

        [Restores("DWC_Input/PlayerVehicleActions", ".ctor")]
        public static void PlayerVehicleConstructor(ref DWC_Input.PlayerVehicleActions self, DWC_Input wrapper)
        {
            DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_UI")]
        public static DWC_Input.UIActions UI(DWC_Input self)
        {
            return new DWC_Input.UIActions(self);
        }

        [Restores("DWC_Input/UIActions", ".ctor")]
        public static void UIConstructor(ref DWC_Input.UIActions self, DWC_Input wrapper)
        {
            DWC_Input.UIActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_UI_Phone")]
        public static DWC_Input.UI_PhoneActions UI_Phone(DWC_Input self)
        {
            return new DWC_Input.UI_PhoneActions(self);
        }

        [Restores("DWC_Input/UI_PhoneActions", ".ctor")]
        public static void UI_PhoneConstructor(ref DWC_Input.UI_PhoneActions self, DWC_Input wrapper)
        {
            DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_Tool")]
        public static DWC_Input.ToolActions Tool(DWC_Input self)
        {
            return new DWC_Input.ToolActions(self);
        }

        [Restores("DWC_Input/ToolActions", ".ctor")]
        public static void ToolConstructor(ref DWC_Input.ToolActions self, DWC_Input wrapper)
        {
            DWC_Input.ToolActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_UI_PlaceStructure")]
        public static DWC_Input.UI_PlaceStructureActions UI_PlaceStructure(DWC_Input self)
        {
            return new DWC_Input.UI_PlaceStructureActions(self);
        }

        [Restores("DWC_Input/UI_PlaceStructureActions", ".ctor")]
        public static void UI_PlaceStructureConstructor(ref DWC_Input.UI_PlaceStructureActions self, DWC_Input wrapper)
        {
            DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_UI_LoadSave")]
        public static DWC_Input.UI_LoadSaveActions UI_LoadSave(DWC_Input self)
        {
            return new DWC_Input.UI_LoadSaveActions(self);
        }

        [Restores("DWC_Input/UI_LoadSaveActions", ".ctor")]
        public static void UI_LoadSaveConstructor(ref DWC_Input.UI_LoadSaveActions self, DWC_Input wrapper)
        {
            DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_Game")]
        public static DWC_Input.GameActions Game(DWC_Input self)
        {
            return new DWC_Input.GameActions(self);
        }

        [Restores("DWC_Input/GameActions", ".ctor")]
        public static void GameConstructor(ref DWC_Input.GameActions self, DWC_Input wrapper)
        {
            DWC_Input.GameActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_Common")]
        public static DWC_Input.CommonActions Common(DWC_Input self)
        {
            return new DWC_Input.CommonActions(self);
        }

        [Restores("DWC_Input/CommonActions", ".ctor")]
        public static void CommonConstructor(ref DWC_Input.CommonActions self, DWC_Input wrapper)
        {
            DWC_Input.CommonActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_UI_Minigame")]
        public static DWC_Input.UI_MinigameActions UI_Minigame(DWC_Input self)
        {
            return new DWC_Input.UI_MinigameActions(self);
        }

        [Restores("DWC_Input/UI_MinigameActions", ".ctor")]
        public static void UI_MinigameConstructor(ref DWC_Input.UI_MinigameActions self, DWC_Input wrapper)
        {
            DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_UI_Inventory")]
        public static DWC_Input.UI_InventoryActions UI_Inventory(DWC_Input self)
        {
            return new DWC_Input.UI_InventoryActions(self);
        }

        [Restores("DWC_Input/UI_InventoryActions", ".ctor")]
        public static void UI_InventoryConstructor(ref DWC_Input.UI_InventoryActions self, DWC_Input wrapper)
        {
            DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_Camera")]
        public static DWC_Input.CameraActions Camera(DWC_Input self)
        {
            return new DWC_Input.CameraActions(self);
        }

        [Restores("DWC_Input/CameraActions", ".ctor")]
        public static void CameraConstructor(ref DWC_Input.CameraActions self, DWC_Input wrapper)
        {
            DWC_Input.CameraActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_Chat")]
        public static DWC_Input.ChatActions Chat(DWC_Input self)
        {
            return new DWC_Input.ChatActions(self);
        }

        [Restores("DWC_Input/ChatActions", ".ctor")]
        public static void ChatConstructor(ref DWC_Input.ChatActions self, DWC_Input wrapper)
        {
            DWC_Input.ChatActions.__f_m_Wrapper(ref self) = wrapper;
        }

        [Restores("DWC_Input", "get_HeldItems")]
        public static DWC_Input.HeldItemsActions HeldItems(DWC_Input self)
        {
            return new DWC_Input.HeldItemsActions(self);
        }

        [Restores("DWC_Input/HeldItemsActions", ".ctor")]
        public static void HeldItemsConstructor(ref DWC_Input.HeldItemsActions self, DWC_Input wrapper)
        {
            DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self) = wrapper;
        }
    }
}
