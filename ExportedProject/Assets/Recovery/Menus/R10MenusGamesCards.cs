// Round 10 (menusgames area): Core.UI.Menus.Cards.* (card carousel, generic card base, recipe card), restored from
// native code (ISIL + objdump of GameAssembly.dll).
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.UI;
using Core.UI.Menus.Cards;
using Core.UI.Menus.Recipes;
using DG.Tweening;
using DG.Tweening.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.Menus
{
    public static class R10MenusGamesCards
    {
        const string DISPLAY = "Core.UI.Menus.Cards.UIV_CardDisplay";
        const string CARD = "Core.UI.Menus.Cards.UIV_Card`1";
        const string RECIPE = "Core.UI.Menus.Cards.UIV_RecipeCard";
        const string ELEMENT = "Core.UI.Menus.Cards.UIV_RecipeElement";

        // ------------------------------------------------------------------ UIV_CardDisplay

        [Restores(DISPLAY, ".ctor")]
        public static void Display_Ctor(UIV_CardDisplay self)
        {
            self.m_time = 0.3f;
            self.m_flipTime = 0.1f;
            self.m_xOffset = 50f;
            self.m_yOffset = 25f;
            self.m_cards = new List<UIVisualBase>();
        }

        [Restores(DISPLAY, "RegisterEventsInternal")]
        public static void Display_RegisterEventsInternal(UIV_CardDisplay self)
        {
            InputAction left = self.OwnerPlayer.GetAction(self.m_leftAction);
            left.Enable();
            left.performed += self.INPUT_OnLeft; // approx: inlined InputAction.add_performed (m_OnPerformed.AddCallback)
            InputAction right = self.OwnerPlayer.GetAction(self.m_rightAction);
            right.Enable();
            right.performed += self.INPUT_OnRight; // approx: inlined InputAction.add_performed (m_OnPerformed.AddCallback)
        }

        [Restores(DISPLAY, "DeregisterEventsInternal")]
        public static void Display_DeregisterEventsInternal(UIV_CardDisplay self)
        {
            InputAction left = self.OwnerPlayer.GetAction(self.m_leftAction);
            left.Disable();
            left.performed -= self.INPUT_OnLeft; // approx: inlined InputAction.remove_performed (m_OnPerformed.RemoveCallback)
            InputAction right = self.OwnerPlayer.GetAction(self.m_rightAction);
            right.Disable();
            right.performed -= self.INPUT_OnRight; // approx: inlined InputAction.remove_performed (m_OnPerformed.RemoveCallback)
        }

        [Restores(DISPLAY, "AddCard")]
        public static void Display_AddCard(UIV_CardDisplay self, UIVisualBase a_card)
        {
            self.m_cards.Add(a_card);
            self.Refresh();
        }

        [Restores(DISPLAY, "Clear")]
        public static void Display_Clear(UIV_CardDisplay self)
        {
            self.m_cards.Clear();
            self.m_index = 0;
            UIVisualBase[] prompts = self.m_prompts;
            for (int i = 0; i < prompts.Length; i++) prompts[i].Deactivate(true);
        }

        // Snaps every card to its slot: the selected card centred at full size and tint, the others offset, 90% size and
        // 80% tint.
        [Restores(DISPLAY, "Refresh")]
        public static void Display_Refresh(UIV_CardDisplay self)
        {
            UIVisualBase[] prompts = self.m_prompts;
            for (int i = 0; i < prompts.Length; i++)
            {
                if (self.m_cards.Count > 1) prompts[i].Activate(true);
                else prompts[i].Deactivate(true);
            }
            for (int i = 0; i < self.m_cards.Count; i++)
            {
                Vector2 position = self.GetPosition(i); // approx: inlined GetPosition
                self.m_cards[i].RectTransform.anchoredPosition = position;
                self.m_cards[i].RectTransform.localScale = i == self.m_index ? Vector3.one : Vector3.one * 0.9f;
                UIV_RecipeCard card = self.m_cards[i].GetComponent<UIV_RecipeCard>();
                if (card)
                {
                    float tint = self.m_index == i ? 1f : 0.8f;
                    card.SetTint(new Color(tint, tint, tint, 1f));
                }
                self.SetDepth(self.m_cards[i].RectTransform, i);
            }
        }

        [Restores(DISPLAY, "GetPosition")]
        public static Vector2 Display_GetPosition(UIV_CardDisplay self, int a_index)
        {
            if (a_index == self.m_index) return Vector2.zero;
            return new Vector2((float)(self.m_index - a_index) * self.m_xOffset, self.m_yOffset);
        }

        [Restores(DISPLAY, "INPUT_OnLeft")]
        public static void Display_INPUT_OnLeft(UIV_CardDisplay self, InputAction.CallbackContext a_obj) => self.Move(-1);

        [Restores(DISPLAY, "INPUT_OnRight")]
        public static void Display_INPUT_OnRight(UIV_CardDisplay self, InputAction.CallbackContext a_obj) => self.Move(1);

        // Steps the selection (wrapping) and tweens every card to its new slot; the sibling order flips at m_flipTime.
        [Restores(DISPLAY, "Move")]
        public static void Display_Move(UIV_CardDisplay self, int a_direction)
        {
            if (self.m_cards.Count <= 1) return;
            int index = self.m_index + a_direction;
            self.m_index = index;
            int count = self.m_cards.Count;
            if (index < 0) index = count + index % count;
            self.m_index = index % count;
            for (int i = 0; i < self.m_cards.Count; i++)
            {
                int cardIndex = i; // <>c__DisplayClass18_0: <>4__this, card, index
                Vector2 position = self.GetPosition(i); // approx: inlined GetPosition
                RectTransform card = self.m_cards[i].RectTransform;
                Sequence sequence = DOTween.Sequence().SetTarget(card);
                sequence.Insert(0f, card.DOAnchorPos(position, self.m_time, false)); // approx: inlined TweenSettingsExtensions.Insert
                Vector3 scale = i == self.m_index ? Vector3.one : Vector3.one * 0.9f;
                sequence.Insert(0f, card.DOScale(scale, self.m_time).SetEase(self.m_xCurve));
                UIV_RecipeCard recipeCard = self.m_cards[i].GetComponent<UIV_RecipeCard>();
                if (recipeCard)
                {
                    float tint = i == self.m_index ? 1f : 0.8f;
                    sequence.Insert(0f, recipeCard.SetTintTween(new Color(tint, tint, tint, 1f), self.m_time));
                }
                sequence.InsertCallback(self.m_flipTime, () => self.SetDepth(card, cardIndex)); // <Move>b__0
            }
        }

        // The selected card goes on top; the others sink by their distance from it.
        [Restores(DISPLAY, "SetDepth")]
        public static void Display_SetDepth(UIV_CardDisplay self, RectTransform a_card, int a_index)
        {
            if (a_index == self.m_index)
            {
                a_card.SetAsLastSibling();
                return;
            }
            int last = a_card.parent.childCount - 1;
            a_card.SetSiblingIndex(last - Math.Abs(self.m_index - a_index));
        }

        // ------------------------------------------------------------------ UIV_Card<T>

        [Restores(CARD, ".cctor")]
        public static void Card_Cctor<T>()
        {
            UIV_Card<T>.s_svTint = Shader.PropertyToID("_Color");
        }

        [Restores(CARD, ".ctor")]
        public static void Card_Ctor<T>(UIV_Card<T> self)
        {
            self.m_tweenTintStart = Color.white;
            self.m_tweenTintTarget = Color.white;
        }

        [Restores(CARD, "get_TintTargets")]
        public static Image[] Card_get_TintTargets<T>(UIV_Card<T> self) => self.m_tintTargets;

        [Restores(CARD, "Set")]
        public static void Card_Set<T>(UIV_Card<T> self, T a_value, int a_ownerActor)
        {
            self.Clear(); // approx: inlined Clear
            self.Target = a_value;
            self.OwnerActor = a_ownerActor;
            self.m_title.Set(self.GetTitle, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_titleImage.Load(self.GetIcon);
            self.SetInternal();
        }

        // Empties the card; the first time through, every tint target gets its own copy of its default material.
        [Restores(CARD, "Clear")]
        public static void Card_Clear<T>(UIV_Card<T> self)
        {
            self.m_title.Clear();
            self.m_titleImage.Clear(); // approx: inlined UIC_AddressableImage.Clear (ReleaseBound(false); StateHide())
            self.ClearInternal();
            if (!self.m_isPostMatInst)
            {
                if (self.m_tintTargets != null && self.m_tintTargets.Length != 0)
                {
                    Image[] targets = self.m_tintTargets;
                    for (int i = 0; i < targets.Length; i++)
                    {
                        Image image = targets[i];
                        image.material = new Material(image.defaultMaterial);
                    }
                }
                self.m_isPostMatInst = true;
            }
            self.SetTint(Color.white);
        }

        [Restores(CARD, "DisposeInternal")]
        public static void Card_DisposeInternal<T>(UIV_Card<T> self)
        {
            self.DeregisterTransition(); // UIVisualBase.DisposeInternal, inlined in native
            if (!self.m_isPostMatInst || self.m_tintTargets == null) return;
            Image[] targets = self.m_tintTargets;
            for (int i = 0; i < targets.Length; i++)
            {
                Image image = targets[i];
                if (image.material != image.defaultMaterial) UnityEngine.Object.Destroy(image.material);
            }
            self.m_isPostMatInst = false;
        }

        [Restores(CARD, "SetTint")]
        public static void Card_SetTint<T>(UIV_Card<T> self, Color a_col)
        {
            self.m_tweenTintStart = a_col;
            if (self.m_tintTargets == null || self.m_tintTargets.Length == 0) return;
            Image[] targets = self.m_tintTargets;
            for (int i = 0; i < targets.Length; i++)
                targets[i].materialForRendering.SetColor(UIV_Card<T>.s_svTint, a_col);
        }

        [Restores(CARD, "SetTintTween")]
        public static Tween Card_SetTintTween<T>(UIV_Card<T> self, Color a_col, float a_time)
        {
            self.m_tweenTintTarget = a_col;
            // The setter's method is rgctx[11] (+0x58) of UIV_Card`1 = UIV_Card<T>.UpdateTintTween (read from the type's
            // rgctx table in the metadata). DOTween.To(setter, 0f, 1f, a_time): no getter, no options chained.
            return DOTween.To(new DOSetter<float>(self.UpdateTintTween), 0f, 1f, a_time);
        }

        [Restores(CARD, "UpdateTintTween")]
        public static void Card_UpdateTintTween<T>(UIV_Card<T> self, float a_alpha)
        {
            Color colour = Color.Lerp(self.m_tweenTintStart, self.m_tweenTintTarget, a_alpha); // approx: inlined Color.Lerp
            if (self.m_tintTargets == null || self.m_tintTargets.Length == 0) return;
            Image[] targets = self.m_tintTargets;
            for (int i = 0; i < targets.Length; i++)
                targets[i].materialForRendering.SetColor(UIV_Card<T>.s_svTint, colour);
        }

        // ------------------------------------------------------------------ UIV_RecipeCard

        [Restores(RECIPE, ".ctor")]
        public static void Recipe_Ctor(UIV_RecipeCard self)
        {
            self.m_items = new List<UIV_RecipeItem>();
            self.m_tallies = new Dictionary<ItemActorType, int>();
            // UIV_Card<Recipe> field initialisers, inlined into this ctor natively.
            self.m_tweenTintStart = Color.white;
            self.m_tweenTintTarget = Color.white;
        }

        [Restores(RECIPE, "RegisterEventsInternal")]
        public static void Recipe_RegisterEventsInternal(UIV_RecipeCard self)
        {
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<StorageModule.Component>(new EventDelegate(self.OnStorageUpdated));
        }

        [Restores(RECIPE, "DeregisterEventsInternal")]
        public static void Recipe_DeregisterEventsInternal(UIV_RecipeCard self)
        {
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<StorageModule.Component>(new EventDelegate(self.OnStorageUpdated));
        }

        [Restores(RECIPE, "ClearInternal")]
        public static void Recipe_ClearInternal(UIV_RecipeCard self)
        {
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_items);
        }

        [Restores(RECIPE, "SetInternal")]
        public static void Recipe_SetInternal(UIV_RecipeCard self)
        {
            Recipe.Ingredient[] inputs = self.Target.m_inputs;
            for (int i = 0; i < inputs.Length; i++)
            {
                Recipe.Ingredient ingredient = inputs[i];
                UIV_RecipeItem item = self.m_parent.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_itemContainer);
                item.Set(ingredient.Item, ingredient.Quantity);
                self.m_items.Add(item);
            }
            self.Refresh();
        }

        [Restores(RECIPE, "get_GetIcon")]
        public static AssetReferenceSprite Recipe_get_GetIcon(UIV_RecipeCard self)
        {
            IconModule module = self.Target.m_output.GetModule<IconModule>();
            return module != null ? module.m_iconSprite : null;
        }

        [Restores(RECIPE, "get_GetTitle")]
        public static LocalizedString Recipe_get_GetTitle(UIV_RecipeCard self) => self.Target.m_displayName;

        // Ingredient tallies from the owner's storage, the craftable quantity and the output's sell cost and tags.
        [Restores(RECIPE, "Refresh")]
        public static void Recipe_Refresh(UIV_RecipeCard self)
        {
            self.m_tallies.Clear();
            foreach (UIV_RecipeItem item in self.m_items)
            {
                int stored = StorageModule.Component.GetStoredQuantity(self.OwnerActor, item.m_item);
                item.m_notifyCount.Set(stored, item.m_quantity);
                self.m_tallies[item.m_item] = stored;
            }
            self.m_formula.Bind(self.Target);
            int craftable = self.Target.MaxCraftable(self.m_tallies);
            self.m_element1.Set(self.m_craftableQuantityString, craftable * self.Target.m_quantity, false);
            int cost = 0;
            if (self.Target.m_output is ItemActorType itemType)
            {
                cost = itemType.PurchaseCost;
                self.m_itemTagIcons.EvaluateFromActorItemType(itemType);
                self.m_tagSubtitle.text = itemType.GetItemTagStrings();
            }
            else
            {
                self.m_itemTagIcons.SetEmpty();
                self.m_tagSubtitle.text = string.Empty;
            }
            self.m_element2.Set(self.m_sellCostString, cost, true);
        }

        [Restores(RECIPE, "OnStorageUpdated")]
        public static void Recipe_OnStorageUpdated(UIV_RecipeCard self, int a_actorid)
        {
            if (a_actorid == self.OwnerActor) self.Refresh();
        }

        // ------------------------------------------------------------------ UIV_RecipeElement

        [Restores(ELEMENT, "Set")]
        public static void Element_Set(UIV_RecipeElement self, LocalizedString a_string, int a_quantity, bool a_showIcon)
        {
            self.m_text.Set(a_string, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_quantity.text = a_quantity.ToString();
            self.m_showIcon.SetActive(a_showIcon);
        }
    }
}
