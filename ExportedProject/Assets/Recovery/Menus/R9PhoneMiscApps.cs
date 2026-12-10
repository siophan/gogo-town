using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Input;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.UI.Menus.Phone.AppMenus.Collections;
using Core.UI.Menus.Phone.AppMenus.History;
using Core.UI.Menus.Phone.AppMenus.Jailbreak;
using Core.UI.Menus.Phone.AppMenus.Music;
using Core.UI.Menus.Phone.AppMenus.Widgets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus
{
    // Core.UI.Menus.Phone.AppMenus.{Collections,Music,Jailbreak,History,Widgets}.
    // Native: UIV_MusicAppItem.txt (objdis 0x1806fee00..0x1806ff500), UIV_JailbreakInput.txt (objdis 0x180704740..),
    // UIV_MessageGroup.txt, CollectionsData_NestedType_*.txt.
    public static class R9PhoneMiscApps
    {
        const string A = "Core.UI.Menus.Phone.AppMenus.";
        const string CD = A + "Collections.CollectionsData";
        const string MusicItem = A + "Music.UIV_MusicAppItem";
        const string MusicTable = A + "Music.UIV_MusicAppTable";
        const string Jail = A + "Jailbreak.UIV_JailbreakInput";

        // ---------------- Collections ----------------

        [Restores(CD, ".ctor")] public static void CollectionsData_Ctor(CollectionsData self) { }
        [Restores(CD + "/Category", ".ctor")] public static void Category_Ctor(CollectionsData.Category self) { }
        [Restores(CD + "/Category", "get_HasUnseen")] public static bool Category_get_HasUnseen(CollectionsData.Category self) => false;
        [Restores(CD + "/ActorTypeCategory`1", ".ctor")] public static void ActorTypeCategory_Ctor<T>(CollectionsData.ActorTypeCategory<T> self) where T : ActorType { }
        [Restores(CD + "/NPCCategory", ".ctor")] public static void NPCCategory_Ctor(CollectionsData.NPCCategory self) { }
        [Restores(CD + "/TownieCategory", ".ctor")] public static void TownieCategory_Ctor(CollectionsData.TownieCategory self) { }
        [Restores(CD + "/TraderCategory", ".ctor")] public static void TraderCategory_Ctor(CollectionsData.TraderCategory self) { }
        [Restores(CD + "/KeyItemCategory", ".ctor")] public static void KeyItemCategory_Ctor(CollectionsData.KeyItemCategory self) { }
        [Restores(CD + "/RecipeCategory", ".ctor")] public static void RecipeCategory_Ctor(CollectionsData.RecipeCategory self) { }
        [Restores(CD + "/PropCategory", ".ctor")] public static void PropCategory_Ctor(CollectionsData.PropCategory self) { }
        [Restores(CD + "/ItemCategory", ".ctor")] public static void ItemCategory_Ctor(CollectionsData.ItemCategory self) { }
        [Restores(CD + "/VehicleCategory", ".ctor")] public static void VehicleCategory_Ctor(CollectionsData.VehicleCategory self) { }
        [Restores(CD + "/ClothingCategory", ".ctor")] public static void ClothingCategory_Ctor(CollectionsData.ClothingCategory self) { }
        [Restores(CD + "/DockableCategory", ".ctor")] public static void DockableCategory_Ctor(CollectionsData.DockableCategory self) { }

        [Restores(A + "Collections.DiscoveryCacheSO", ".ctor")] public static void DiscoveryCacheSO_Ctor(DiscoveryCacheSO self) { }
        [Restores(A + "Collections.DiscoveryCacheSO/Instance", "OnDisposeInternal")] public static void DiscoveryInstance_OnDisposeInternal(DiscoveryCacheSO.Instance self) { }
        [Restores(A + "Collections.UIS_CollectionCategoryItem", ".ctor")] public static void CategoryItem_Ctor(UIS_CollectionCategoryItem self) { }
        [Restores(A + "Collections.UIV_CollectionItem", ".ctor")] public static void CollectionItem_Ctor(UIV_CollectionItem self) { }
        [Restores(A + "Collections.UIV_CollectionItemTable", ".ctor")] public static void CollectionItemTable_Ctor(UIV_CollectionItemTable self) { }

        // ---------------- History ----------------

        [Restores(A + "History.UIV_MessageGroup", ".ctor")] public static void MessageGroup_Ctor(UIV_MessageGroup self) { }
        [Restores(A + "History.UIV_MessageItem", ".ctor")] public static void MessageItem_Ctor(UIV_MessageItem self) { }

        [Restores(A + "History.UIV_MessageGroup", "OnBindInternal")]
        public static void MessageGroup_OnBindInternal(UIV_MessageGroup self)
        {
            ActorType actor = self.BindTarget.Actor;
            LocalizedTextComponent title = self.m_messageTitle;
            LocalizedString displayName = actor.m_displayName;
            // inlined LocalizedTextComponent.Set(displayName, ELocalPlayerId.None)
            title.m_ownerIdentifier = ELocalPlayerId.None;
            title.m_text.Set(displayName);
            title.RefreshText();
            IconModule iconModule = self.BindTarget.Actor.GetModule<IconModule>();
            if (iconModule != null && iconModule.m_iconSprite != null)
                self.m_icon.Load(iconModule.m_iconSprite);
        }

        // ---------------- Jailbreak ----------------

        [Restores(Jail, ".ctor")] public static void Jail_Ctor(UIV_JailbreakInput self) { }

        [Restores(Jail, "Set")]
        public static void Jail_SetControl(UIV_JailbreakInput self, InputControl a_control)
        {
            self.Control = a_control;
            InputGlyphDef glyphs = self.OwnerPlayer.m_glyphModule.ActiveGlyphs;
            Sprite sprite = glyphs.GetSprite(string.Empty, a_control.path);
            if (sprite)
            {
                // inlined Set(Sprite)
                self.m_text.gameObject.SetActive(false);
                self.m_glyph.gameObject.SetActive(true);
                self.m_glyph.sprite = sprite;
                return;
            }
            self.Set(a_control.displayName);
        }

        [Restores(Jail, "Set")]
        public static void Jail_SetText(UIV_JailbreakInput self, string a_text)
        {
            self.m_glyph.gameObject.SetActive(false);
            self.m_text.gameObject.SetActive(true);
            self.m_text.text = a_text;
        }

        [Restores(Jail, "Set")]
        public static void Jail_SetSprite(UIV_JailbreakInput self, Sprite a_sprite)
        {
            self.m_text.gameObject.SetActive(false);
            self.m_glyph.gameObject.SetActive(true);
            self.m_glyph.sprite = a_sprite;
        }

        [Restores(Jail, "GetValue")]
        public static string Jail_GetValue(UIV_JailbreakInput self) => self.m_text.text;

        // ---------------- Music ----------------

        [Restores(MusicItem, ".ctor")] public static void MusicItem_Ctor(UIV_MusicAppItem self) { }

        [Restores(MusicItem, "OnTakenFromPoolInternal")]
        public static void MusicItem_OnTakenFromPoolInternal(UIV_MusicAppItem self)
        {
            self.SetPlaying(false);
            self.m_thumbsContainer.SetActive(false);
        }

        [Restores(MusicItem, "OnReturnToPoolInternal")]
        public static void MusicItem_OnReturnToPoolInternal(UIV_MusicAppItem self)
        {
            self.__base_OnReturnToPoolInternal();
            self.SetPlaying(false);
        }

        [Restores(MusicItem, "Set")]
        public static void MusicItem_Set(UIV_MusicAppItem self, MusicData a_data)
        {
            self.m_data = a_data;
            if (self.m_data.Artist)
                self.m_artistImage.Load(self.m_data.Artist.ArtistSprite);
            else
                self.m_artistImage.StateHide();
            self.m_artistLabel.text = self.m_data.GetArtistString();
            // inlined MusicData.GetTrackString
            MusicData data = self.m_data;
            string track = data.TrackName;
            if (track == null || track.Length <= 0) track = data.name;
            self.m_trackLabel.text = track;
            self.Refresh();
        }

        [Restores(MusicItem, "Refresh")]
        public static void MusicItem_Refresh(UIV_MusicAppItem self)
        {
            self.RefreshPreference();
            Radio radio = SingletonManager<AudioManager>.Instance.m_radio;
            self.SetPlaying(Radio.__f_m_activeRadioData(radio).IsActive(self.m_data));
        }

        [Restores(MusicItem, "RefreshPreference")]
        public static void MusicItem_RefreshPreference(UIV_MusicAppItem self)
        {
            self.m_disabledContainer.SetActive(false);
            self.m_artistImage.SetGrayscale(false);
            Radio radio = SingletonManager<AudioManager>.Instance.m_radio;
            // inlined Radio.SerializedData.IsLiked / IsThumbsDown
            bool liked = Radio.__f_m_data(radio).LikedTracks.Contains(self.m_data.GUID);
            bool thumbsDown = Radio.__f_m_data(radio).ThumbsDownTracks.Contains(self.m_data.GUID);
            if (!liked && !thumbsDown)
            {
                self.m_thumbsContainer.SetActive(false);
                return;
            }
            self.m_thumbsContainer.SetActive(true);
            if (!thumbsDown)
            {
                self.m_thumbsUp.material = null;
                self.m_thumbsUp.transform.SetAsLastSibling();
                self.m_thumbsDown.gameObject.SetActive(false);
                self.m_thumbsUp.gameObject.SetActive(true);
                return;
            }
            self.m_disabledContainer.SetActive(true);
            self.m_artistImage.SetGrayscale(true);
            self.m_thumbsDown.material = null;
            self.m_thumbsDown.transform.SetAsLastSibling();
            self.m_thumbsDown.gameObject.SetActive(true);
            self.m_thumbsUp.gameObject.SetActive(false);
        }

        [Restores(MusicItem, "SetPlaying")]
        public static void MusicItem_SetPlaying(UIV_MusicAppItem self, bool a_isPlaying)
        {
            self.m_isPlaying = a_isPlaying;
            self.m_isPlayingContainer.SetActive(a_isPlaying);
            if (self.m_musicPlayAnim)
            {
                if (self.m_isPlaying) self.m_musicPlayAnim.Play();
                else self.m_musicPlayAnim.Stop();
            }
        }

        [Restores(MusicTable, ".ctor")] public static void MusicTable_Ctor(UIV_MusicAppTable self) { }

        [Restores(MusicTable, "PopulateItem")]
        public static void MusicTable_PopulateItem(UIV_MusicAppTable self, UIV_MusicAppItem a_visual, MusicData a_data) => a_visual.Set(a_data);

        [Restores(MusicTable, "RefreshVisual")]
        public static void MusicTable_RefreshVisual(UIV_MusicAppTable self, UIV_MusicAppItem a_visual) => a_visual.Refresh();

        // ---------------- Widgets ----------------

        [Restores(A + "Widgets.UIV_WidgetHUD", ".ctor")] public static void WidgetHUD_Ctor(UIV_WidgetHUD self) { }
        [Restores(A + "Widgets.UIV_WidgetHUDBase", "RebuildInternal")] public static void WidgetHUDBase_RebuildInternal(UIV_WidgetHUDBase self) { }
        [Restores(A + "Widgets.UIV_WidgetHUDBase/Widget", ".ctor")] public static void Widget_Ctor(UIV_WidgetHUDBase.Widget self) { }
        [Restores(A + "Widgets.UIV_WidgetHUDEditor_Highlight", ".ctor")] public static void Highlight_Ctor(UIV_WidgetHUDEditor_Highlight self) { }
        [Restores(A + "Widgets.UIV_WidgetHUDItem", ".ctor")] public static void WidgetHUDItem_Ctor(UIV_WidgetHUDItem self) { }
        [Restores(A + "Widgets.UIV_WidgetHUDItem", "OnDataSetInternal")] public static void WidgetHUDItem_OnDataSetInternal(UIV_WidgetHUDItem self) { }

        [Restores(A + "Widgets.UIV_WidgetHUDDock", ".ctor")]
        public static void WidgetHUDDock_Ctor(UIV_WidgetHUDDock self)
        {
            // inlined UIComponentBase field initialisers (one 16-bit store of 0x0101)
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }
    }
}
