using Core.Actors;
using Core.Actors.Treasure;
using Core.Data;
using Core.Localization;
using Core.UI.Menus.Manage;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Types;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Hover = Core.UI.Menus.ManageV2.UIV_ManageV2_HoverInfo;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.ManageV2.UIV_ManageV2_HoverInfo (ISIL Core/UI/Menus/ManageV2/UIV_ManageV2_HoverInfo.txt): the tooltip
    // that follows the hovered slot (group mode) or inventory item (item mode) in the Manage menu.
    // Field layout: 0x78 m_visibilityBounds, 0x80 m_selfBoundsContainer, 0x88 m_yOffset, 0x8C m_delayDuration,
    // 0x90 m_fadeDuration, 0x98 m_fadeCurve, 0xA0 m_title, 0xA8 m_subTitle, 0xB0 m_noneDisplayName, 0xC8 m_rarityContainer,
    // 0xD0 m_rarityLabel, 0xD8 m_rarityTint, 0xE0 m_footerElements, 0xE8 m_footerPrompt, 0xF0 m_buttonReference,
    // 0xF8 m_selectPrompt, 0x110 m_changePrompt, 0x128 m_groupTarget, 0x130 m_itemTarget, 0x138 m_style,
    // 0x140 m_transformTarget, 0x148 m_targetPosition, 0x154 m_mode, 0x158 m_isDelaying, 0x15C m_delayTime,
    // 0x160 m_isFading, 0x164 m_fadeTime.
    // IManaged interface slots used here: 3 IsSlotManaged, 5 GetSlotHeaderLabel, 7 GetEquippedSubLabel.
    public static class RestoredManageHoverInfo {
        const string HI = "Core.UI.Menus.ManageV2.UIV_ManageV2_HoverInfo";

        [Restores(HI, ".ctor")]
        public static void Ctor(Hover self) {
            self.m_yOffset = 10f;
            self.m_fadeCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        [Restores(HI, ".cctor")]
        public static void Cctor() {
            Hover.s_targetCorners = new Vector3[4];
            Hover.s_boundsCorners = new Vector3[4];
        }

        [Restores(HI, "OnCloseMenuInternal")]
        public static void OnCloseMenuInternal(Hover self) => self.m_mode = Hover.EMode.None;

        // Native inlines UIVisualBase.OnDeactivateInternal, then drops every target.
        [Restores(HI, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(Hover self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_itemTarget = null;
            self.m_groupTarget = null;
            self.m_transformTarget = null;
        }

        [Restores(HI, "SetGroupTarget")]
        public static void SetGroupTarget(Hover self, UIV_ManageSection_List_Item a_groupItem, UIMenu_ManageV2.StyleInfo a_style) {
            self.Clear();
            self.m_itemTarget = null;
            self.m_groupTarget = a_groupItem;
            self.m_style = a_style;
            self.m_mode = Hover.EMode.Group;
            self.Refresh();
            self.Attach(a_groupItem.RectTransform, false);
            self.Activate(true);
        }

        // The tooltip re-snaps (forced Attach) only when the mode actually changes to Item.
        [Restores(HI, "SetItemTarget")]
        public static void SetItemTarget(Hover self, IManageItem a_item, RectTransform a_transformTarget) {
            bool modeChanged = self.m_mode != Hover.EMode.Item;
            self.Clear();
            self.m_itemTarget = a_item;
            self.m_groupTarget = null;
            self.m_style = null;
            self.m_mode = Hover.EMode.Item;
            self.Refresh();
            self.Attach(a_transformTarget, modeChanged);
            self.Activate(true);
        }

        [Restores(HI, "Clear")]
        public static void Clear(Hover self) => self.m_rarityContainer.SetActive(false);

        // Native also kills any DOTween running on this RectTransform; DOTween is an exported stub, so that is skipped.
        [Restores(HI, "Attach")]
        public static void Attach(Hover self, RectTransform a_transform, bool a_force) {
            if (self.m_transformTarget == a_transform && !a_force) return;
            self.m_transformTarget = a_transform;
            if (self.m_delayDuration > 0f) {
                self.m_delayTime = self.m_delayDuration;
                self.m_isDelaying = true;
                self.m_isFading = false;
                self.Group.alpha = 0f;
            } else {
                self.m_isDelaying = false;
                self.TryDisplay();
            }
            self.m_targetPosition = self.GetTargetPosition(a_transform);
            self.transform.position = self.m_targetPosition;
        }

        [Restores(HI, "TryDisplay")]
        public static void TryDisplay(Hover self) {
            if (self.m_fadeDuration > 0f) {
                self.m_fadeTime = self.m_fadeDuration;
                self.m_isFading = true;
                self.Group.alpha = 0f;
            } else {
                self.m_isFading = false;
                self.Group.alpha = 1f;
            }
        }

        // Below the target's bottom-left corner (minus m_yOffset), pushed left to stay inside the visibility bounds and
        // flipped above the target when it would leave the bottom edge. Corners: 0 bottom-left, 1 top-left, 2 top-right.
        [Restores(HI, "GetTargetPosition")]
        public static Vector3 GetTargetPosition(Hover self, RectTransform a_target) {
            if (self.m_visibilityBounds == null)
                self.m_visibilityBounds = self.Stack.m_canvas.transform as RectTransform;
            Rect selfRect = UIHelper.GetWorldRect(self.m_selfBoundsContainer);
            a_target.GetWorldCorners(Hover.s_targetCorners);
            self.m_visibilityBounds.GetWorldCorners(Hover.s_boundsCorners);
            Vector3 result = new Vector3(Hover.s_targetCorners[0].x, Hover.s_targetCorners[0].y - self.m_yOffset, 0f);
            if (result.x + selfRect.width > Hover.s_boundsCorners[2].x)
                result.x = Hover.s_boundsCorners[2].x - selfRect.width;
            if (Hover.s_boundsCorners[0].y > result.y - selfRect.height)
                result.y = Hover.s_targetCorners[1].y + selfRect.height;
            return result;
        }

        [Restores(HI, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(Hover self, float a_deltaTime) {
            if (self.m_transformTarget == null) return;
            Vector3 pos = self.GetTargetPosition(self.m_transformTarget);
            Vector3 cur = self.m_targetPosition;
            if (Mathf.Abs(pos.x - cur.x) > 0.01f || Mathf.Abs(pos.y - cur.y) > 0.01f || Mathf.Abs(pos.z - cur.z) > 0.01f)
                self.Attach(self.m_transformTarget, true);

            if (self.m_isDelaying) {
                if (self.m_delayTime > 0f) {
                    self.m_delayTime -= a_deltaTime;
                    return;
                }
                self.m_isDelaying = false;
                self.TryDisplay();
            }
            if (!self.m_isFading) return;
            if (self.m_fadeTime > 0f) {
                float t = 1f - self.m_fadeTime / self.m_fadeDuration;
                CanvasGroup group = self.Group;
                group.alpha = self.m_fadeCurve.Evaluate(t);
                self.m_fadeTime -= a_deltaTime;
            } else {
                self.m_isFading = false;
                self.Group.alpha = 1f;
            }
        }

        [Restores(HI, "Refresh")]
        public static void Refresh(Hover self) {
            switch (self.m_mode) {
                case Hover.EMode.Group: self.RefreshGroup(); break;
                case Hover.EMode.Item: self.RefreshItem(); break;
                default: throw new System.ArgumentOutOfRangeException();
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(self.RectTransform);
        }

        // Slot tooltip: header label as title; the equipped item's sub label (or the style's "N available" label) as
        // subtitle; footer prompt "change" for a filled slot, "select" for an empty one. Locked slots show a fixed title.
        [Restores(HI, "RefreshGroup")]
        public static void RefreshGroup(Hover self) {
            self.ShowFooter(false);
            UIV_ManageSection_List_Item listItem = self.m_groupTarget;
            ManageGroup group = listItem.ManageGroup;
            if (!group.TryGetManaged(out IManaged managed)) return;

            if (group.IsLocked) {
                self.m_title.Set(new LocalizedString("UI/Menus/Manage/LockedSlot"));
                self.m_subTitle.gameObject.SetActive(false);
                return;
            }

            self.m_title.Set(managed.GetSlotHeaderLabel(group.SlotId));
            UIMenu_ManageV2.StyleInfo style = self.m_style;
            if (managed.IsSlotManaged(group.SlotId)) {
                LocalizedString prompt = style.CallToActionLabel.GetOrElse(self.m_changePrompt);
                LocalizedString sub = managed.GetEquippedSubLabel(group.SlotId);
                if (!group.IsBlocked && sub.IsEmpty && !style.AvailableLabel.IsEmpty) {
                    sub = style.AvailableLabel;
                    sub.ClearParameters();
                    sub.AddParameter("0", listItem.AvailableCount.ToString());
                }
                if (!sub.IsEmpty) {
                    self.m_subTitle.gameObject.SetActive(true);
                    self.m_subTitle.Set(sub);
                } else {
                    self.m_subTitle.gameObject.SetActive(false);
                }
                if (!group.IsBlocked) self.SetFooterAction(self.m_buttonReference, prompt);
                return;
            }

            if (style.AvailableLabel.IsEmpty) {
                self.m_subTitle.gameObject.SetActive(false);
            } else {
                LocalizedString available = style.AvailableLabel;
                available.ClearParameters();
                available.AddParameter("0", listItem.AvailableCount.ToString());
                self.m_subTitle.gameObject.SetActive(true);
                self.m_subTitle.Set(available);
            }
            self.SetFooterAction(self.m_buttonReference, style.CallToActionLabel.GetOrElse(self.m_selectPrompt));
        }

        // Item tooltip: display name (or m_noneDisplayName) as title; treasure items also get their size as subtitle
        // and a rarity footer.
        [Restores(HI, "RefreshItem")]
        public static void RefreshItem(Hover self) {
            LocalizedString name = self.m_itemTarget.DisplayName;
            if (name.IsEmpty) name = self.m_noneDisplayName;
            self.m_title.Set(name);

            if (self.m_itemTarget is TreasureDisplayModule.Component.DisplayItem display && display.Target != null) {
                Actor target = display.Target;
                if (TreasureVariableRangeModule.Components.TryGet(target.Id, out TreasureVariableRangeModule.Component range)) {
                    LocalizedString label = range.Source.GetVariableType().PresentationString;
                    label.SetParameter("VALUE", LocalizationUtils.FormatNumber(range.Size));
                    self.m_subTitle.Set(label);
                    self.m_subTitle.gameObject.SetActive(true);
                } else {
                    self.m_subTitle.gameObject.SetActive(false);
                }
                if (target.ActorType is TreasureActorType treasure) {
                    GlobalVars_Treasures.Def def = GlobalVariableManager.Get<GlobalVars_Treasures>().GetDef(treasure.Rarity);
                    if (def != null) {
                        self.m_rarityLabel.Set(def.DisplayName);
                        self.m_rarityTint.color = def.Colour;
                        self.m_rarityContainer.SetActive(true);
                    }
                }
            } else {
                self.m_subTitle.gameObject.SetActive(false);
            }
            self.SetFooterAction(self.m_buttonReference, self.m_selectPrompt);
        }

        // Footer is never shown while the owning player uses control type 1 (pointer).
        [Restores(HI, "ShowFooter")]
        public static void ShowFooter(Hover self, bool a_visible) {
            bool visible = (int)self.OwnerPlayer.ActiveControllerType != 1 && a_visible;
            GameObject[] elements = self.m_footerElements;
            if (elements == null) return;
            for (int i = 0; i < elements.Length; i++) elements[i].SetActive(visible);
        }

        [Restores(HI, "SetFooterAction")]
        public static void SetFooterAction(Hover self, InputActionReference a_reference, LocalizedString a_customLabel) {
            if (a_reference == null) {
                self.ShowFooter(false);
                return;
            }
            self.ShowFooter(true);
            self.m_footerPrompt.Set(a_reference, a_customLabel, false);
        }

        // Core.Actors.Treasure.GlobalVars_Treasures::GetDef: linear search of m_rarities.
        [Restores("Core.Actors.Treasure.GlobalVars_Treasures", "GetDef")]
        public static GlobalVars_Treasures.Def GetDef(GlobalVars_Treasures self, ETreasureRarity a_rarity) {
            GlobalVars_Treasures.Def[] defs = self.m_rarities;
            if (defs != null) {
                for (int i = 0; i < defs.Length; i++)
                    if (defs[i].Rarity == a_rarity) return defs[i];
            }
            throw new System.Exception(string.Format("Missing treasure rarity definition for {0}", a_rarity));
        }

        // Core.Actors.Treasure.TreasureVariableRangeModule::GetVariableType: own VariableType or the global size variable.
        [Restores("Core.Actors.Treasure.TreasureVariableRangeModule", "GetVariableType")]
        public static TreasureVariableSO GetVariableType(TreasureVariableRangeModule self) {
            if (self.VariableType != null) return self.VariableType;
            return GlobalVars.Get<GlobalVars_Actors>().SizeVariableSO;
        }
    }
}
