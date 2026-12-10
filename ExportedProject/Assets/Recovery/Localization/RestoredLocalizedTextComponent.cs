using Core.Input;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using TMPro;

namespace GGT.Recovery.Localization {
    // LocalizedTextComponent translated from native code (Recovery/isil-annotated/Prompts/LocalizedTextComponent.txt).
    // Replaces Codex's reflection adapters (BootMenus.Label/SetLocalized/RefreshLocalized) for this type.
    public static class RestoredLocalizedTextComponent {
        [Restores("Core.Localization.Components.LocalizedTextComponent", "get_Label")]
        public static TextMeshProUGUI get_Label(LocalizedTextComponent self) {
            if (!self.m_label) self.m_label = self.GetComponent<TextMeshProUGUI>();
            return self.m_label;
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "get_Value")]
        public static LocalizedString get_Value(LocalizedTextComponent self) => self.m_text;

        [Restores("Core.Localization.Components.LocalizedTextComponent", "Set")]
        public static void Set(LocalizedTextComponent self, LocalizedString a_text, ELocalPlayerId a_ownerIdentifier) {
            self.m_ownerIdentifier = a_ownerIdentifier;
            self.m_text.Set(a_text);
            self.RefreshText();
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "Set")]
        public static void Set(LocalizedTextComponent self, Core.Utils.UID a_guid, ELocalPlayerId a_ownerIdentifier) {
            self.m_ownerIdentifier = a_ownerIdentifier;
            LocalizedString.__f_m_uid(ref self.m_text) = a_guid;
            self.RefreshText();
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "Clear")]
        public static void Clear(LocalizedTextComponent self) {
            self.m_ownerIdentifier = ELocalPlayerId.None;
            self.m_prevLanguage = string.Empty;
            self.m_text = LocalizedString.Empty;
            self.Label.text = string.Empty;
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "Awake")]
        public static void Awake(LocalizedTextComponent self) {
            var manager = LocalizationManager.Instance;
            if (!manager || !manager.m_currentLanguage || !self.Label) return;
            self.Label.fontFeatures = manager.m_currentLanguage.FontFeatures;
            self.m_prevLanguage = manager.m_activeLanguageCode;
            self.Label.text = self.m_text.GetTranslation(ELocalPlayerId.None);
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "OnEnable")]
        public static void OnEnable(LocalizedTextComponent self) {
            var manager = LocalizationManager.Instance;
            if (manager) manager.OnLanguageChanged.AddListener(self.HandleOnLanguageChanged);
            var input = InputManager.Instance;
            if (input) input.OnGlyphChange.AddListener(self.EVENT_OnGlyphChanged);
            if (!manager || string.IsNullOrEmpty(self.m_prevLanguage) || manager.m_activeLanguageCode == self.m_prevLanguage) return;
            Relabel(self, manager);
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "OnDisable")]
        public static void OnDisable(LocalizedTextComponent self) {
            var manager = LocalizationManager.Instance;
            if (manager && manager.OnLanguageChanged != null) manager.OnLanguageChanged.RemoveListener(self.HandleOnLanguageChanged);
            var input = InputManager.Instance;
            if (input && input.OnGlyphChange != null) input.OnGlyphChange.RemoveListener(self.EVENT_OnGlyphChanged);
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "EVENT_OnGlyphChanged")]
        public static void EVENT_OnGlyphChanged(LocalizedTextComponent self, ELocalPlayerId a_obj) {
            if (a_obj == ELocalPlayerId.None || self.m_ownerIdentifier == a_obj
                || (self.m_ownerIdentifier == ELocalPlayerId.None && a_obj == (ELocalPlayerId)0))
                self.RefreshText();
        }

        [Restores("Core.Localization.Components.LocalizedTextComponent", "HandleOnLanguageChanged")]
        public static void HandleOnLanguageChanged(LocalizedTextComponent self) => Relabel(self, LocalizationManager.Instance);

        [Restores("Core.Localization.Components.LocalizedTextComponent", "RefreshText")]
        public static void RefreshText(LocalizedTextComponent self) {
            var manager = LocalizationManager.Instance;
            if (manager) self.m_prevLanguage = manager.m_activeLanguageCode;
            self.Label.text = self.m_text.GetTranslation(self.m_ownerIdentifier);
        }

        // Shared tail of OnEnable / HandleOnLanguageChanged: switch font features and retranslate with the label disabled.
        static void Relabel(LocalizedTextComponent self, LocalizationManager manager) {
            var label = self.Label;
            if (!label) return;
            label.enabled = false;
            if (manager && manager.m_currentLanguage) label.fontFeatures = manager.m_currentLanguage.FontFeatures;
            self.RefreshText();
            label.enabled = true;
        }
    }
}
