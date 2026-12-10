using System;
using System.Collections.Generic;
using Core.Actors.Components;
using Core.Actors.Types;
using Core.Assets;
using Core.Categories;
using Core.Colours;
using Core.Debugging;
using Core.GameData;
using Core.Grids;
using Core.Localization;
using Core.Managers;
using Core.UI;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Inventory.Modes.Move;
using Core.UI.Visuals.Carousel;
using Core.UI.WorldSpace.Validation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Build menu paint mode (sections -> palettes / wallpapers): InventoryMode_Paint and its Item types.
    // Translated from isil-annotated/InventoryMode_Paint*.txt.
    public static class R7InvBPaint {
        const string P = "Core.UI.Inventory.Modes.InventoryMode_Paint";
        const string PI = "Core.UI.Inventory.Modes.InventoryMode_Paint/Item";
        const string PIT = "Core.UI.Inventory.Modes.InventoryMode_Paint/Item`1";
        const string PM = "Core.UI.Inventory.Modes.InventoryMode_Paint/MaterialItem";
        const string PP = "Core.UI.Inventory.Modes.InventoryMode_Paint/PaletteItem";
        const string PS = "Core.UI.Inventory.Modes.InventoryMode_Paint/SectionItem";

        // ================================================================ items

        [Restores(PI, "Return")]
        public static void Item_Return(InventoryMode_Paint.Item self) { }

        [Restores(PI, ".ctor")]
        public static void Item_Ctor(InventoryMode_Paint.Item self) {
            InventoryMode_Paint.Item.__bf_Description(self) = LocalizedString.Empty;
            InventoryMode_Paint.Item.__bf_Colour(self) = Color.white;
        }

        [Restores(PIT, "get_Value")]
        public static T ItemT_get_Value<T>(InventoryMode_Paint.Item<T> self) => self.m_value;

        [Restores(PIT, "Set")]
        public static void ItemT_Set<T>(InventoryMode_Paint.Item<T> self, InventoryMode_Paint a_mode, T a_value) {
            self.m_mode = a_mode;
            self.m_value = a_value;
        }

        [Restores(PM, "get_Name")]
        public static LocalizedString PM_get_Name(InventoryMode_Paint.MaterialItem self) => self.m_value.m_displayName;

        [Restores(PM, "get_Icon")]
        public static AssetReferenceSprite PM_get_Icon(InventoryMode_Paint.MaterialItem self) => self.m_value.m_icon;

        [Restores(PP, "get_Name")]
        public static LocalizedString PP_get_Name(InventoryMode_Paint.PaletteItem self) => LocalizedString.Empty;

        [Restores(PP, "get_Icon")]
        public static AssetReferenceSprite PP_get_Icon(InventoryMode_Paint.PaletteItem self) => null;

        [Restores(PS, "get_Name")]
        public static LocalizedString PS_get_Name(InventoryMode_Paint.SectionItem self) => self.m_value.Name;

        [Restores(PS, "get_Icon")]
        public static AssetReferenceSprite PS_get_Icon(InventoryMode_Paint.SectionItem self) => self.m_value.Icon;

        // ================================================================ InventoryMode_Paint: pools and item lists

        [Restores(P, ".ctor")]
        public static void Ctor(InventoryMode_Paint self) {
            self.m_sectionItems = new List<InventoryMode_Paint.SectionItem>();
            self.m_materialItems = new List<InventoryMode_Paint.MaterialItem>();
            self.m_paletteItems = new List<InventoryMode_Paint.PaletteItem>();
        }

        [Restores(P, ".cctor")]
        public static void Cctor() {
            InventoryMode_Paint.s_sectionItemCache = new Stack<InventoryMode_Paint.SectionItem>();
            InventoryMode_Paint.s_materialItemCache = new Stack<InventoryMode_Paint.MaterialItem>();
            InventoryMode_Paint.s_paletteItemCache = new Stack<InventoryMode_Paint.PaletteItem>();
        }

        [Restores(P, "get_PaintCategory")]
        public static Paint_InventoryCategorySO get_PaintCategory(InventoryMode_Paint self) => (Paint_InventoryCategorySO)self.m_category;

        [Restores(P, "ReturnAll")]
        public static void ReturnAll(InventoryMode_Paint self) {
            self.Return(self.m_sectionItems, InventoryMode_Paint.s_sectionItemCache);
            self.Return(self.m_materialItems, InventoryMode_Paint.s_materialItemCache);
            self.Return(self.m_paletteItems, InventoryMode_Paint.s_paletteItemCache);
        }

        [Restores(P, "Return")]
        public static void Return<T>(InventoryMode_Paint self, List<T> a_list, Stack<T> a_cache) where T : InventoryMode_Paint.Item {
            foreach (T item in a_list) {
                item.Return();
                a_cache.Push(item);
            }
            a_list.Clear();
        }

        [Restores(P, "GetOrCreate")]
        public static T GetOrCreate<T>(InventoryMode_Paint self, Stack<T> a_cache) where T : InventoryMode_Paint.Item, new() {
            if (!a_cache.TryPop(out T item)) item = new T();
            return item;
        }

        [Restores(P, "Has")]
        public static bool Has<T, TValue>(InventoryMode_Paint self, List<T> a_list, TValue a_data) where T : InventoryMode_Paint.Item {
            foreach (T item in a_list) {
                if (item is InventoryMode_Paint.Item<TValue> typed && typed.m_value.Equals(a_data)) return true;
            }
            return false;
        }

        [Restores(P, "Has")]
        public static bool HasItem<T, TValue>(InventoryMode_Paint self, List<T> a_list, TValue a_data, out InventoryMode_Paint.Item<TValue> a_item)
            where T : InventoryMode_Paint.Item {
            foreach (T item in a_list) {
                if (item is InventoryMode_Paint.Item<TValue> typed && typed.m_value.Equals(a_data)) {
                    a_item = typed;
                    return true;
                }
            }
            a_item = null;
            return false;
        }

        [Restores(P, "BuildSections")]
        public static void BuildSections(InventoryMode_Paint self) {
            Paint_InventoryCategorySO category = (Paint_InventoryCategorySO)self.m_category;
            foreach (Paint_InventoryCategorySO.PaintSection section in category.Sections) {
                InventoryMode_Paint.SectionItem item = self.GetOrCreate(InventoryMode_Paint.s_sectionItemCache);
                item.Set(self, section);
                self.m_sectionItems.Add(item);
            }
        }

        [Restores(P, "BuildMaterials")]
        public static void BuildMaterials(InventoryMode_Paint self) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_Wallpapers>(out GameData_Inventory_Wallpapers data)) {
                using (ThreadSafeListPool<WallpaperSO>.Get(out List<WallpaperSO> entries)) {
                    data.GetEntries(ref entries);
                    foreach (WallpaperSO wallpaper in entries) {
                        InventoryMode_Paint.MaterialItem item = self.GetOrCreate(InventoryMode_Paint.s_materialItemCache);
                        item.Set(self, wallpaper);
                        self.m_materialItems.Add(item);
                    }
                }
            }
            // Native reads DebugOptions.m_unlockEverything's cached value (inlined get_UnlockEverything).
            if (!PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_unlockEverything())) return;
            foreach (WallpaperSO wallpaper in SingletonManager<AssetManager>.Instance.GetAssetsOfType<WallpaperSO>()) {
                if (self.Has<InventoryMode_Paint.MaterialItem, WallpaperSO>(self.m_materialItems, wallpaper)) continue;
                InventoryMode_Paint.MaterialItem item = self.GetOrCreate(InventoryMode_Paint.s_materialItemCache);
                item.Set(self, wallpaper);
                self.m_materialItems.Add(item);
            }
        }

        [Restores(P, "BuildPalettes")]
        public static void BuildPalettes(InventoryMode_Paint self) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_ColourPaletteHistory>(out GameData_ColourPaletteHistory history)) return;
            List<ColourPalette> palettes = history.PaletteHistory;
            for (int i = palettes.Count - 1; i >= 0; i--) {
                InventoryMode_Paint.PaletteItem item = self.GetOrCreate(InventoryMode_Paint.s_paletteItemCache);
                item.m_mode = self;
                item.m_value = palettes[i];
                self.m_paletteItems.Add(item);
            }
            if (history.PaletteHistory.Count != 0) return;
            InventoryMode_Paint.PaletteItem fallback = self.GetOrCreate(InventoryMode_Paint.s_paletteItemCache);
            ColourPalette defaultPalette = new ColourPalette((Color32)new Color(1f, 0f, 0f, 1f), (Color32)new Color(0f, 1f, 0f, 1f),
                                                             (Color32)new Color(0f, 0f, 1f, 1f));
            fallback.m_mode = self;
            fallback.m_value = defaultPalette;
            self.m_paletteItems.Add(fallback);
        }

        // ================================================================ item access

        [Restores(P, "GetActiveItem")]
        public static InventoryMode_Paint.Item GetActiveItem(InventoryMode_Paint self) => self.GetItem(self.m_activeIndex);

        [Restores(P, "GetItem")]
        public static InventoryMode_Paint.Item GetItem(InventoryMode_Paint self, int a_index) {
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Section: return self.m_sectionItems[a_index];
                case InventoryMode_Paint.EMode.Palette: return self.m_paletteItems[a_index];
                case InventoryMode_Paint.EMode.Material: return self.m_materialItems[a_index];
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(P, "GetItem")]
        public static bool GetItemT<T>(InventoryMode_Paint self, int a_index, out T a_item) where T : InventoryMode_Paint.Item {
            a_item = self.GetItem(a_index) as T;
            return a_item != null;
        }

        [Restores(P, "get_NumItems")]
        public static int get_NumItems(InventoryMode_Paint self) {
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Section: return self.m_sectionItems.Count;
                case InventoryMode_Paint.EMode.Palette: return self.m_paletteItems.Count;
                case InventoryMode_Paint.EMode.Material: return self.m_materialItems.Count;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(P, "HasPalette")]
        public static bool HasPalette(InventoryMode_Paint self, int a_index) => self.m_mode == InventoryMode_Paint.EMode.Palette;

        [Restores(P, "GetPalette")]
        public static ColourPalette GetPalette(InventoryMode_Paint self, int a_index) {
            if (self.m_mode == InventoryMode_Paint.EMode.Palette && self.GetItem(a_index) is InventoryMode_Paint.PaletteItem palette)
                return palette.m_value;
            return default;
        }

        // ================================================================ mode / lifecycle

        [Restores(P, "SetMode")]
        public static void SetMode(InventoryMode_Paint self, InventoryMode_Paint.EMode a_mode) {
            self.m_mode = a_mode;
            switch (a_mode) {
                case InventoryMode_Paint.EMode.Section:
                    self.m_validationMode.ClearTarget(true);
                    break;
                case InventoryMode_Paint.EMode.Palette:
                    self.m_paintRaycast.Activate(self.Inventory, self.m_showHighlights);
                    break;
                case InventoryMode_Paint.EMode.Material:
                    self.m_wallpaperRaycast.Activate(self.Inventory, self.m_showHighlights);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            self.Inventory.RefreshCarousel();
            self.Inventory.ShowInfo(0);
            self.RefreshPotentialTargets();
        }

        [Restores(P, "InitInternal")]
        public static void InitInternal(InventoryMode_Paint self) {
            self.m_wallpaperRaycast = new ComponentRaycastTargets<CustomisationComponent>();
            self.m_wallpaperRaycast.Init(new Func<int, bool>(CustomisationHelper.CanApplyWallpaper), null);
            self.m_paintRaycast = new ComponentRaycastTargets<CustomisationComponent>();
            self.m_paintRaycast.Init(null, new Comparison<int>(self.PropSort));
        }

        [Restores(P, "PropSort")]
        public static int PropSort(InventoryMode_Paint self, int a_x, int a_y) {
            int x = Move_Prop.GetSortOrder(a_x);
            int y = Move_Prop.GetSortOrder(a_y);
            if (x < y) return -1;
            return x > y ? 1 : 0;
        }

        [Restores(P, "OnActivateInternal")]
        public static void OnActivateInternal(InventoryMode_Paint self) {
            self.m_validationMode = self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_BoundsSelect>();
            self.m_validationMode.ClearTarget(true);
            self.m_wallpaperRaycast.Activate(self.Inventory, self.m_showHighlights);
            self.m_paintRaycast.Activate(self.Inventory, self.m_showHighlights);
            self.RefreshPotentialTargets();
        }

        [Restores(P, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(InventoryMode_Paint self) {
            if (self.Inventory.m_colourPicker.m_active == UIBehaviour.ETransitioningState.True) self.CloseColourPicker(true);
            self.Inventory.ValidVisual.ClearValidationMode();
        }

        [Restores(P, "Populate")]
        public static void Populate(InventoryMode_Paint self) {
            self.Return(self.m_sectionItems, InventoryMode_Paint.s_sectionItemCache);
            self.Return(self.m_materialItems, InventoryMode_Paint.s_materialItemCache);
            self.Return(self.m_paletteItems, InventoryMode_Paint.s_paletteItemCache);
            self.BuildSections();
            self.BuildMaterials();
            self.BuildPalettes();
        }

        [Restores(P, "RefreshQuantities")]
        public static void RefreshQuantities(InventoryMode_Paint self, bool a_activeOnly) { }

        [Restores(P, "GetName")]
        public static LocalizedString GetName(InventoryMode_Paint self, int a_index) {
            InventoryMode_Paint.Item item = self.GetItem(a_index);
            return item != null ? item.Name : LocalizedString.Empty;
        }

        [Restores(P, "GetDescription")]
        public static LocalizedString GetDescription(InventoryMode_Paint self, int a_index) {
            InventoryMode_Paint.Item item = self.GetItem(a_index);
            return item != null ? item.Description : LocalizedString.Empty;
        }

        [Restores(P, "GetColour")]
        public static Color GetColour(InventoryMode_Paint self, int a_index) {
            InventoryMode_Paint.Item item = self.GetItem(a_index);
            return item != null ? item.Colour : Color.white;
        }

        [Restores(P, "GetCost")]
        public static int GetCost(InventoryMode_Paint self, int a_index) => 0;

        [Restores(P, "GetIcon")]
        public static AssetReferenceSprite GetIcon(InventoryMode_Paint self, int a_index) {
            InventoryMode_Paint.Item item = self.GetItem(a_index);
            return item != null ? item.Icon : null;
        }

        [Restores(P, "TryCancel")]
        public static bool TryCancel(InventoryMode_Paint self) {
            if (self.Inventory.m_colourPicker.m_active == UIBehaviour.ETransitioningState.True) {
                self.CloseColourPicker(true);
                return false;
            }
            if (self.m_mode == InventoryMode_Paint.EMode.Section) return true;
            self.m_mode = InventoryMode_Paint.EMode.Section;
            self.m_validationMode.ClearTarget(true);
            self.Inventory.RefreshCarousel();
            self.Inventory.ShowInfo(0);
            self.RefreshPotentialTargets();
            return false;
        }

        [Restores(P, "GetScreenPosition")]
        public static Vector3 GetScreenPosition(InventoryMode_Paint self) {
            Camera camera = self.Inventory.OwnerPlayer.m_cameraModule.Camera;
            Vector3 position = self.Inventory.ValidVisual.RawUnityPosition;
            return camera.WorldToScreenPoint(position);
        }

        [Restores(P, "TryEnterGroup")]
        public static bool TryEnterGroup(InventoryMode_Paint self) {
            if (self.m_mode != InventoryMode_Paint.EMode.Section) return false;
            if (!self.GetItem(self.m_activeIndex, out InventoryMode_Paint.SectionItem section)) return false;
            self.SetMode(section.m_value.Mode);
            return true;
        }

        [Restores(P, "OnSubmit")]
        public static void OnSubmit(InventoryMode_Paint self, int a_index) {
            bool isSection = self.m_mode == InventoryMode_Paint.EMode.Section;
            self.m_activeIndex = a_index;
            if (!isSection) return;
            if (!self.GetItem(a_index, out InventoryMode_Paint.SectionItem section)) return;
            self.SetMode(section.m_value.Mode);
        }

        [Restores(P, "GetItemState")]
        public static UIV_CarouselItem.EVisualState GetItemState(InventoryMode_Paint self, int a_index) => (UIV_CarouselItem.EVisualState)0;

        [Restores(P, "IsValidZone")]
        public static bool IsValidZone(InventoryMode_Paint self, int a_index, HashSet<ZonedPropActorType> a_constructionZones,
                                       bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) => true;

        // ================================================================ raycast targets

        static ActorRaycastTargets ActiveRaycast(InventoryMode_Paint self) {
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Palette: return self.m_paintRaycast;
                case InventoryMode_Paint.EMode.Material: return self.m_wallpaperRaycast;
                default: return null;
            }
        }

        [Restores(P, "RefreshPotentialTargets")]
        public static void RefreshPotentialTargets(InventoryMode_Paint self) {
            ActorRaycastTargets targets = ActiveRaycast(self);
            if (targets != null) targets.RefreshPotentialTargets();
            targets = ActiveRaycast(self);
            if (targets == null) return;
            self.m_validationMode.Set(targets);
            self.Inventory.SetPromptForMode();
        }

        [Restores(P, "OnTargetsChanged")]
        public static void OnTargetsChanged(InventoryMode_Paint self) {
            ActorRaycastTargets targets = ActiveRaycast(self);
            if (targets == null) return;
            self.m_validationMode.Set(targets);
            self.Inventory.SetPromptForMode();
        }

        [Restores(P, "ClearTarget")]
        public static void ClearTarget(InventoryMode_Paint self) {
            self.m_paintRaycast.Clear();
            self.m_wallpaperRaycast.Clear();
            if (self.m_validationMode.ClearTarget(false)) self.Inventory.SetPromptForMode();
        }

        [Restores(P, "INPUT_ToggleHighlight")]
        public static bool INPUT_ToggleHighlight(InventoryMode_Paint self, InputAction.CallbackContext a_context) {
            self.m_showHighlights = !self.m_showHighlights;
            ActorRaycastTargets.__bf_ShowHighlights(self.m_paintRaycast) = self.m_showHighlights;
            ActorRaycastTargets.__bf_ShowHighlights(self.m_wallpaperRaycast) = self.m_showHighlights;
            self.RefreshPotentialTargets();
            return true;
        }

        [Restores(P, "INPUT_CycleTargets")]
        public static bool INPUT_CycleTargets(InventoryMode_Paint self, InputAction.CallbackContext a_context) {
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Section:
                    return false;
                case InventoryMode_Paint.EMode.Palette:
                    if (!self.m_paintRaycast.TryCycleTarget()) return false;
                    break;
                case InventoryMode_Paint.EMode.Material:
                    if (!self.m_wallpaperRaycast.TryCycleTarget()) return false;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            self.OnTargetsChanged();
            return true;
        }
        // ================================================================ painting / events

        static Vector3 CursorCellPosition(InventoryMode_Paint self) {
            var visual = self.Inventory.ValidVisual;
            int offsetX = Mathf.FloorToInt(visual.PosOffset.x);
            int offsetZ = Mathf.FloorToInt(visual.PosOffset.z);
            Vector3 raw = visual.RawGridPosition;
            return new Vector3(raw.x - offsetX, 0f, raw.z - offsetZ);
        }

        [Restores(P, "OnSelect")]
        public static bool OnSelect(InventoryMode_Paint self, int a_index) {
            var controlType = self.Inventory.OwnerPlayer.ActiveControllerType;
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Section:
                    if ((int)controlType == 2) self.OnSubmit(a_index);
                    break;
                case InventoryMode_Paint.EMode.Palette:
                    self.TryApplyPalette();
                    break;
                case InventoryMode_Paint.EMode.Material: {
                    if (!self.GetItem(self.m_activeIndex, out InventoryMode_Paint.MaterialItem material)) break;
                    int targetId = self.m_validationMode.m_actorId;
                    if (targetId > 0 && Core.Actors.DisabledActors.CanSelectInBuildMode(targetId, -1, true)) {
                        Core.Commands.CMD_Build_Wallpaper.Run(self.Inventory.OwnerActorId, self.m_validationMode.m_actorId,
                                                              material.m_value, self.m_validationMode.m_mapping);
                        break;
                    }
                    Vector3 screen = self.GetScreenPosition();
                    int owner = self.Inventory.OwnerActorId;
                    Camera camera = self.Inventory.OwnerPlayer.m_cameraModule.Camera;
                    WallpaperSO wallpaper = material.m_value;
                    if (CustomisationHelper.TryPickTarget(screen, owner, camera, out int target, out VisualSpiceBind.SpiceBindMapping mapping,
                                                          out string _, true))
                        Core.Commands.CMD_Build_Wallpaper.Run(owner, target, wallpaper, mapping);
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
            return false;
        }

        [Restores(P, "TryApplyPalette")]
        public static void TryApplyPalette(InventoryMode_Paint self) {
            if (!self.GetItem(self.m_activeIndex, out InventoryMode_Paint.PaletteItem palette)) return;
            int targetId = self.m_validationMode.m_actorId;
            if (targetId > 0 && Core.Actors.DisabledActors.CanSelectInBuildMode(targetId, -1, true)) {
                Core.Commands.CMD_Build_Colour.Run(self.Inventory.OwnerActorId, self.m_validationMode.m_actorId, palette.m_value,
                                                   self.m_validationMode.m_mapping);
                return;
            }
            Vector3 screen = self.GetScreenPosition();
            int owner = self.Inventory.OwnerActorId;
            Camera camera = self.Inventory.OwnerPlayer.m_cameraModule.Camera;
            ColourPalette colours = palette.m_value;
            if (CustomisationHelper.TryPickTarget(screen, owner, camera, out int target, out VisualSpiceBind.SpiceBindMapping mapping,
                                                  out string _, false))
                Core.Commands.CMD_Build_Colour.Run(owner, target, colours, mapping);
        }

        static InputAction ActionOf(InputActionReference a_ref) => a_ref != null ? a_ref.action : null;

        [Restores(P, "RegisterEventListenersInternal")]
        public static void RegisterEventListenersInternal(InventoryMode_Paint self) {
            var e = Core.Input.Wrapper.PlayerInputActions.EEventType.PERFORMED;
            self.Inventory.OwnerPlayer.m_actions.AddEventListener(ActionOf(self.Inventory.m_colourDropDef.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_OnEyeDrop), e, true);
            self.Inventory.OwnerPlayer.m_actions.AddEventListener(ActionOf(self.Inventory.m_colourPickerPrompt.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_OnColourPickerPrompt), e, true);
            self.Inventory.OwnerPlayer.m_actions.AddEventListener(ActionOf(self.Inventory.m_toggleHighlightPrompt.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_ToggleHighlight), e, true);
            self.Inventory.OwnerPlayer.m_actions.AddEventListener(ActionOf(self.Inventory.m_cycleTargetDef.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_CycleTargets), e, true);
            self.Inventory.OwnerPlayer.m_actions.AddEventListener(ActionOf(self.Inventory.m_cycleColourDef.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_CycleColours), e, true);
            self.Inventory.m_colourPicker.OnPaletteAdded.AddListener(new Action<int, ColourPalette>(self.EVENT_OnPaletteAdded));
            self.Inventory.m_colourPicker.OnCancel.AddListener(new Action(self.EVENT_OnPaletteCancelled));
            var events = SingletonManager<Core.Actors.ActorManager>.Instance.m_components.Events;
            events.AddEventListener<Core.Actors.Modules.PositionModule.Component>(
                new Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            events = SingletonManager<Core.Actors.ActorManager>.Instance.m_components.Events;
            events.AddEventListener<Core.Actors.Modules.FootprintModule.Component>(
                new Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<Core.Actors.ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(P, "DeregisterEventListenersInternal")]
        public static void DeregisterEventListenersInternal(InventoryMode_Paint self) {
            var e = Core.Input.Wrapper.PlayerInputActions.EEventType.PERFORMED;
            self.Inventory.OwnerPlayer.m_actions.RemoveEventListener(ActionOf(self.Inventory.m_colourDropDef.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_OnEyeDrop), e, true);
            self.Inventory.OwnerPlayer.m_actions.RemoveEventListener(ActionOf(self.Inventory.m_colourPickerPrompt.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_OnColourPickerPrompt), e, true);
            self.Inventory.OwnerPlayer.m_actions.RemoveEventListener(ActionOf(self.Inventory.m_toggleHighlightPrompt.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_ToggleHighlight), e, true);
            self.Inventory.OwnerPlayer.m_actions.RemoveEventListener(ActionOf(self.Inventory.m_cycleTargetDef.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_CycleTargets), e, true);
            self.Inventory.OwnerPlayer.m_actions.RemoveEventListener(ActionOf(self.Inventory.m_cycleColourDef.ActionReference),
                new Core.Input.Wrapper.PlayerInputActions.InputDelegate(self.INPUT_CycleColours), e, true);
            self.Inventory.m_colourPicker.OnPaletteAdded.RemoveListener(new Action<int, ColourPalette>(self.EVENT_OnPaletteAdded));
            self.Inventory.m_colourPicker.OnCancel.RemoveListener(new Action(self.EVENT_OnPaletteCancelled));
            var events = SingletonManager<Core.Actors.ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<Core.Actors.Modules.PositionModule.Component>(
                new Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            events = SingletonManager<Core.Actors.ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<Core.Actors.Modules.FootprintModule.Component>(
                new Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<Core.Actors.ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(P, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(InventoryMode_Paint self, int a_actorId) => self.OnActorStateChange(a_actorId, true);

        [Restores(P, "EVENT_OnComponentChanged")]
        public static void EVENT_OnComponentChanged(InventoryMode_Paint self, int a_actorId) => self.OnActorStateChange(a_actorId, false);

        [Restores(P, "OnActorStateChange")]
        public static void OnActorStateChange(InventoryMode_Paint self, int a_actorId, bool a_isDestroy) {
            if (self.m_validationMode == null) return;
            if (self.m_validationMode.m_actorId <= 0 || self.m_validationMode.m_actorId != a_actorId) return;
            if (a_isDestroy && self.Inventory.m_colourPicker.IsActive()) self.CloseColourPicker(true);
            self.ClearTarget();
            self.OnCursorOrWorldPositionChanged();
        }

        [Restores(P, "OnCursorOrWorldPositionChanged")]
        public static void OnCursorOrWorldPositionChanged(InventoryMode_Paint self) {
            ActorRaycastTargets targets;
            switch (self.m_mode) {
                case InventoryMode_Paint.EMode.Section:
                    self.ClearTarget();
                    return;
                case InventoryMode_Paint.EMode.Palette:
                    targets = self.m_paintRaycast;
                    break;
                case InventoryMode_Paint.EMode.Material:
                    targets = self.m_wallpaperRaycast;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            Vector3 position = CursorCellPosition(self);
            if (targets.OnPositionChanged(position)) self.OnTargetsChanged();
        }

        [Restores(P, "EVENT_OnPaletteCancelled")]
        public static void EVENT_OnPaletteCancelled(InventoryMode_Paint self) => self.CloseColourPicker(false);

        [Restores(P, "EVENT_OnPaletteAdded")]
        public static void EVENT_OnPaletteAdded(InventoryMode_Paint self, int a_playerId, ColourPalette a_palette) {
            if (a_playerId != self.Inventory.OwnerActorId) return;
            CustomisationHelper.SavePalette(a_palette);
            self.Return(self.m_paletteItems, InventoryMode_Paint.s_paletteItemCache);
            self.BuildPalettes();
            self.m_activeIndex = 0;
            self.CloseColourPicker(false);
            self.Inventory.RefreshCarousel();
        }
        [Restores(P, "CloseColourPicker")]
        public static void CloseColourPicker(InventoryMode_Paint self, bool a_isCancel) {
            if (a_isCancel) self.Inventory.m_colourPicker.TryRevert();
            self.m_validationMode.m_isActiveSelection = false;
            self.m_validationMode.SetBounds();
            self.Inventory.m_colourPicker.DeactivateThisAndChildren();
            // Inlined UIV_Inventory.ResumeInventory().
            UIV_Inventory inventory = self.Inventory;
            if (!inventory.Paused) return;
            UIV_Inventory.__bf_Paused(inventory) = false;
            inventory.m_carouselContainer.SetActive(true);
            inventory.m_carousel.Activate(true);
            inventory.m_promptGroup.gameObject.SetActive(true);
            inventory.m_bottomRightPrompts.gameObject.SetActive(true);
            (inventory.m_parent as Core.UI.Menus.PlaceStructure.UIMenu_PlaceStructure).m_cameraSolver.PauseInput(false);
        }
        [Restores(P, "Has")]
        public static bool HasItemIndex<T, TValue>(InventoryMode_Paint self, List<T> a_list, TValue a_data,
                                                   out InventoryMode_Paint.Item<TValue> a_item, out int a_index) where T : InventoryMode_Paint.Item {
            for (int i = 0; i < a_list.Count; i++) {
                T item = a_list[i];
                if (item is InventoryMode_Paint.Item<TValue> typed && typed.m_value.Equals(a_data)) {
                    a_item = typed;
                    a_index = i;
                    return true;
                }
            }
            a_index = -1;
            a_item = null;
            return false;
        }

        [Restores(P, "TryPickColour")]
        public static bool TryPickColour(InventoryMode_Paint self, out bool a_fullRefresh) {
            a_fullRefresh = true;
            InventoryMode_Paint.Item item = self.GetItem(self.m_activeIndex);
            if (self.m_validationMode.m_actorId <= 0 || item == null) return false;
            if (item is InventoryMode_Paint.PaletteItem) {
                if (!CustomisationHelper.TryGetColourFromVisual(self.m_validationMode.m_actorId, self.m_validationMode.m_mapping, false,
                                                                out ColourPalette palette)) return false;
                CustomisationHelper.SavePalette(palette);
                return true;
            }
            if (!(item is InventoryMode_Paint.MaterialItem)) return false;
            WallpaperSO wallpaper = CustomisationComponent.GetWallpaper(self.m_validationMode.m_actorId, self.m_validationMode.m_mapping);
            if (wallpaper != null
                && self.Has<InventoryMode_Paint.MaterialItem, WallpaperSO>(self.m_materialItems, wallpaper, out InventoryMode_Paint.Item<WallpaperSO> _,
                                                                          out int index)) {
                self.m_activeIndex = index;
                self.Inventory.RefreshCarousel();
                self.Inventory.ShowInfo(self.m_activeIndex);
            }
            a_fullRefresh = false;
            return true;
        }

        [Restores(P, "INPUT_OnEyeDrop")]
        public static bool INPUT_OnEyeDrop(InventoryMode_Paint self, InputAction.CallbackContext a_context) {
            if (self.m_mode == InventoryMode_Paint.EMode.Section) return false;
            if (!self.TryPickColour(out bool fullRefresh)) return false;
            if (fullRefresh) {
                self.Return(self.m_paletteItems, InventoryMode_Paint.s_paletteItemCache);
                self.BuildPalettes();
                self.m_activeIndex = 0;
            }
            self.Inventory.RefreshCarousel();
            return true;
        }
    }
}

