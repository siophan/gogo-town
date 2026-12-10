using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Managed;
using Core.Commands;
using Core.Couriers;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.UI;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Custom;
using Core.UI.Menus.ManageV2.Types;
using Core.UI.Visuals.Buttons;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.Menus {
    // Custom sections of the Manage V2 menu (ISIL Core/UI/Menus/ManageV2/Custom/*.txt, Types/UIV_ManageSection_TextEntry_Item.txt):
    // rename (text entry), courier priority (enum stepper) and managed output (enum stepper over OutputSO.OutputRange).
    // The list / grid / enum item views are in RestoredManageV2Sections.cs, the menu in RestoredManageV2Menu.cs.
    public static class R9ManageV2Sections {
        const string TE = "Core.UI.Menus.ManageV2.Types.UIV_ManageSection_TextEntry_Item";
        const string RN = "Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Rename";
        const string CR = "Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Courier";
        const string OP = "Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Output";

        // Inlined LocalizedTextComponent.Set(LocalizedString, ELocalPlayerId.None).
        static void SetText(LocalizedTextComponent c, LocalizedString text) {
            c.m_ownerIdentifier = ELocalPlayerId.None;
            c.m_text.Set(text);
            c.RefreshText();
        }

        // ================= UIV_ManageSection_TextEntry_Item =================
        // Fields: 0xD8 m_textInput, 0xE0 m_startingName.

        [Restores(TE, "GetNameIfChanged")]
        public static bool TE_GetNameIfChanged(UIV_ManageSection_TextEntry_Item self, out string a_name) {
            a_name = self.m_textInput.m_inputField.text; // approx: inlined TMP_InputField.get_text (return m_Text)
            return self.m_startingName != self.m_textInput.m_inputField.text; // approx: inlined TMP_InputField.get_text
        }

        [Restores(TE, "OnDeactivateInternal")]
        public static void TE_OnDeactivateInternal(UIV_ManageSection_TextEntry_Item self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            UIS_TextInput input = self.m_textInput;
            if (input.m_inputField.isFocused || input.m_activated) input.OnEndEdit(false); // approx: inlined TMP_InputField.get_isFocused (m_AllowInput)
        }

        [Restores(TE, "RegisterEventsInternal")]
        public static void TE_RegisterEventsInternal(UIV_ManageSection_TextEntry_Item self) {
            self.__base_RegisterEventsInternal();
            self.m_textInput.OnEditComplete.AddListener(new Action<bool>(self.EVENT_OnEditComplete));
        }

        [Restores(TE, "DeregisterEventsInternal")]
        public static void TE_DeregisterEventsInternal(UIV_ManageSection_TextEntry_Item self) {
            self.__base_DeregisterEventsInternal();
            self.m_textInput.OnEditComplete.RemoveListener(new Action<bool>(self.EVENT_OnEditComplete));
        }

        [Restores(TE, "INPUT_OnSubmitInternal")]
        public static void TE_INPUT_OnSubmitInternal(UIV_ManageSection_TextEntry_Item self) => self.m_textInput.DoActivate();

        [Restores(TE, "EVENT_OnEditComplete")]
        public static void TE_EVENT_OnEditComplete(UIV_ManageSection_TextEntry_Item self, bool a_obj) => self.Select(true);

        [Restores(TE, "Set")]
        public static void TE_Set(UIV_ManageSection_TextEntry_Item self, LocalizedString a_targetDisplayName) {
            self.m_startingName = a_targetDisplayName.GetTranslation(ELocalPlayerId.None);
            self.m_textInput.m_inputField.text = self.m_startingName; // approx: inlined TMP_InputField.set_text (private SetText(value, true))
        }

        // ================= UIV_ManageSection_Rename =================
        // Fields: 0x78 BindTarget, 0x80 m_item, 0x88 ManageParent.

        [Restores(RN, "AddBinds")]
        public static void RN_AddBinds(UIV_ManageSection_Rename self) {
            ComponentManager.Instance.Events.AddEventListener<ActorComponent>(self.BindTarget, new EventDelegate(self.EVENT_OnActorChanged));
            self.Refresh(true);
        }

        [Restores(RN, "RemoveBinds")]
        public static void RN_RemoveBinds(UIV_ManageSection_Rename self) {
            ComponentManager.Instance.Events.RemoveEventListener<ActorComponent>(self.BindTarget, new EventDelegate(self.EVENT_OnActorChanged));
        }

        [Restores(RN, "Setup")]
        public static void RN_Setup(UIV_ManageSection_Rename self, UIMenu_ManageV2 a_uiMenuManageV2) => self.ManageParent = a_uiMenuManageV2;

        [Restores(RN, "EVENT_OnActorChanged")]
        public static void RN_EVENT_OnActorChanged(UIV_ManageSection_Rename self, int a_actorId) => self.Refresh(false);

        // a_forceRefresh is not read by native. UIV_ManageSection_TextEntry_Item.Set is inlined there.
        [Restores(RN, "Refresh")]
        public static void RN_Refresh(UIV_ManageSection_Rename self, bool a_forceRefresh) {
            ActorComponent actor = ActorComponent.Components.Get(self.BindTarget);
            UIV_ManageSection_TextEntry_Item item = self.m_item;
            LocalizedString name = actor.DisplayName;
            item.m_startingName = name.GetTranslation(ELocalPlayerId.None);
            item.m_textInput.m_inputField.text = item.m_startingName; // approx: inlined TMP_InputField.set_text (private SetText(value, true))
        }

        // Inlined GetNameIfChanged, then CMD_SetCustomName.
        [Restores(RN, "TrySave")]
        public static void RN_TrySave(UIV_ManageSection_Rename self) {
            UIV_ManageSection_TextEntry_Item item = self.m_item;
            string name = item.m_textInput.m_inputField.text; // approx: inlined TMP_InputField.get_text (return m_Text)
            if (item.m_startingName == item.m_textInput.m_inputField.text) return; // approx: inlined TMP_InputField.get_text
            CMD_SetCustomName.Run(self.OwnerActorId, self.BindTarget, name);
        }

        // ================= UIV_ManageSection_Courier =================
        // Fields: 0x80 m_enum, 0x88 m_values (Element: Priority +0, Label +8), 0x90 m_startingPriority, 0x98 ManageParent.

        [Restores(CR, "IndexToPriority")]
        public static CourierClientModule.EManagedPriority CR_IndexToPriority(UIV_ManageSection_Courier self, int a_index) {
            UIV_ManageSection_Courier.Element[] values = self.m_values;
            return values[Mathf.Clamp(a_index, 0, values.Length - 1)].Priority;
        }

        [Restores(CR, "PriorityToIndex")]
        public static int CR_PriorityToIndex(UIV_ManageSection_Courier self, CourierClientModule.EManagedPriority a_priority) {
            for (int i = 0; i < self.m_values.Length; i++) {
                if (self.m_values[i].Priority == a_priority) return i;
            }
            return -1;
        }

        [Restores(CR, "OnActivateInternal")]
        public static void CR_OnActivateInternal(UIV_ManageSection_Courier self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_enum.ClearLabels();
            UIV_ManageSection_Courier.Element[] values = self.m_values;
            for (int i = 0; i < values.Length; i++) self.m_enum.AddLabel(values[i].Label);
        }

        [Restores(CR, "AddBinds")]
        public static void CR_AddBinds(UIV_ManageSection_Courier self) {
            ComponentManager.Instance.Events.AddEventListener<CourierClientModule.Component>(self.BindTarget, new EventDelegate(self.EVENT_OnCourierModeChange));
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(self.BindTarget);
            self.m_startingPriority = comp.ManagedPriority;
            self.Refresh(true);
            self.m_enum.OnHover.AddListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnItemHover));
        }

        [Restores(CR, "RemoveBinds")]
        public static void CR_RemoveBinds(UIV_ManageSection_Courier self) {
            ComponentManager.Instance.Events.RemoveEventListener<CourierClientModule.Component>(self.BindTarget, new EventDelegate(self.EVENT_OnCourierModeChange));
            self.m_enum.OnHover.RemoveListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnItemHover));
        }

        [Restores(CR, "EVENT_OnCourierModeChange")]
        public static void CR_EVENT_OnCourierModeChange(UIV_ManageSection_Courier self, int a_actorId) => self.Refresh(false);

        [Restores(CR, "HasPriorityChanged")]
        public static bool CR_HasPriorityChanged(UIV_ManageSection_Courier self, out CourierClientModule.EManagedPriority a_priority) {
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(self.BindTarget);
            UIV_ManageSection_Courier.Element[] values = self.m_values;
            a_priority = values[Mathf.Clamp(self.m_enum.m_currentIndex, 0, values.Length - 1)].Priority;
            return comp.ManagedPriority != a_priority;
        }

        [Restores(CR, "Refresh")]
        public static void CR_Refresh(UIV_ManageSection_Courier self, bool a_forceRefresh) {
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(self.BindTarget);
            int index = -1;
            for (int i = 0; i < self.m_values.Length; i++) {
                if (self.m_values[i].Priority == comp.ManagedPriority) { index = i; break; }
            }
            if (a_forceRefresh || comp.ManagedPriority != self.m_startingPriority) self.m_enum.SetIndex(index);
        }

        [Restores(CR, "Setup")]
        public static void CR_Setup(UIV_ManageSection_Courier self, UIMenu_ManageV2 a_uiMenuManageV2) => self.ManageParent = a_uiMenuManageV2;

        [Restores(CR, "EVENT_OnItemHover")]
        public static void CR_EVENT_OnItemHover(UIV_ManageSection_Courier self, UIV_ButtonWrapper a_arg1, bool a_arg2) {
            UIMenu_ManageV2 parent = self.ManageParent;
            parent.m_manageInfo.Deactivate(true);
            parent.m_recipeCard.Deactivate(true);
            parent.m_hoverInfo.Deactivate(true);
        }

        // ================= UIV_ManageSection_Output =================
        // Fields: 0x80 m_title, 0x88 m_enum, 0x90 m_data, 0x98 m_dataList, 0xA0 ManageParent.

        [Restores(OP, ".ctor")]
        public static void OP_Ctor(UIV_ManageSection_Output self) => self.m_dataList = new List<int>();

        [Restores(OP, "Setup")]
        public static void OP_Setup(UIV_ManageSection_Output self, UIMenu_ManageV2 a_parent) => self.ManageParent = a_parent;

        [Restores(OP, "EVENT_OnItemHover")]
        public static void OP_EVENT_OnItemHover(UIV_ManageSection_Output self, UIV_ButtonWrapper a_arg1, bool a_arg2) {
            UIMenu_ManageV2 parent = self.ManageParent;
            parent.m_manageInfo.Deactivate(true);
            parent.m_recipeCard.Deactivate(true);
            parent.m_hoverInfo.Deactivate(true);
        }

        [Restores(OP, "AddBinds")]
        public static void OP_AddBinds(UIV_ManageSection_Output self) {
            self.m_enum.OnHover.AddListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnItemHover));
            ManagedOutputModule.Component comp = ManagedOutputModule.Component.Components.Get(self.BindTarget);
            self.m_data = comp.Source.OutputData;
            self.BuildData();
            SetText(self.m_title, self.m_data.TitleString);
            int value = self.m_data.GetValue(self.BindTarget, ref comp.Data);
            self.m_enum.SetIndex(value - self.m_data.OutputRange.Min);
        }

        [Restores(OP, "RemoveBinds")]
        public static void OP_RemoveBinds(UIV_ManageSection_Output self) {
            self.m_enum.OnHover.RemoveListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnItemHover));
        }

        // One label per value of OutputRange: entry 0 shows OffString when DisableAtZero; otherwise EntryString with
        // VALUE = the number (native adds Min to the already offset list value) or the "{0:N0}" percentage of the range.
        [Restores(OP, "BuildData")]
        public static void OP_BuildData(UIV_ManageSection_Output self) {
            self.m_enum.ClearLabels();
            self.m_dataList.Clear();
            OutputSO data = self.m_data;
            int count = data.OutputRange.Max - data.OutputRange.Min + 1;
            for (int i = 0; i < count; i++) self.m_dataList.Add(data.OutputRange.Min + i);
            for (int i = 0; i < self.m_dataList.Count; i++) {
                int value = self.m_dataList[i];
                if (i == 0 && self.m_data.DisableAtZero) {
                    self.m_enum.AddLabel(self.m_data.OffString);
                    continue;
                }
                OutputSO so = self.m_data;
                LocalizedString label = so.EntryString;
                int min = so.OutputRange.Min;
                if (!so.DisplayEntryAsPercent) {
                    label.SetParameter("VALUE", min + value);
                } else {
                    int clamped = value < min ? min : (value > so.OutputRange.Max ? so.OutputRange.Max : value);
                    float percent = (float)(clamped - min) / (float)(so.OutputRange.Max - min) * 100f;
                    label.SetParameter("VALUE", string.Format("{0:N0}", percent));
                }
                self.m_enum.AddLabel(label);
            }
        }

        // Inlined OutputSO.GetNormalizedValue of the selected entry, sent with CMD_Manage_SetManagedOutput.
        [Restores(OP, "TrySave")]
        public static void OP_TrySave(UIV_ManageSection_Output self) {
            ManagedOutputModule.Component comp = ManagedOutputModule.Component.Components.Get(self.BindTarget);
            int value = self.m_dataList[self.m_enum.m_currentIndex];
            OutputSO data = comp.Source.OutputData;
            int min = data.OutputRange.Min;
            int clamped = value < min ? min : (value > data.OutputRange.Max ? data.OutputRange.Max : value);
            float normalized = (float)(clamped - min) / (float)(data.OutputRange.Max - min);
            CMD_Manage_SetManagedOutput.Run(self.OwnerActorId, self.BindTarget, normalized);
        }
    }
}
