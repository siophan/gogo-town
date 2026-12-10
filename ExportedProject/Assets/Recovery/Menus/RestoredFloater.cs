using System;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Addressable;
using Core.Assets;
using Core.Collectables;
using Core.Common;
using Core.Common.Data;
using Core.Emotes;
using Core.Feelings;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Phone;
using Core.UI.Alerts;
using Core.UI.Menus.Floater;
using Core.UI.Menus.Storage;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using EAddStatus = Core.Actors.Modules.Interaction.StorageModule.Component.EAddStatus;
using EFloaterState = Core.UI.Menus.Storage.UIV_UIFloater.EFloaterState;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.Storage.UIV_UIFloater (ISIL UIV_UIFloater.txt): base of the small popups UIV_AlertDisplay floats over an
    // actor (item gained, discovery, storage full, NPC thought ...). The display takes one from the pool, calls Populate and
    // then Tick every late update: the floater follows its target on screen, waits out its delay (Pending), plays its
    // animation (Active) and returns itself to the pool when IsComplete says so.
    // Fields: 0x78 m_animation, 0x80 m_contentRect, 0x88 m_prefab, 0x90 m_targetId, 0x94 m_delayTime, 0x98 m_currentTime,
    // 0x9C m_displayTime, 0xA0 m_state, 0xA8 m_alertDisplay.
    // Virtual slots: 50 PlaySequenceInternal, 51 IsDelayComplete, 52 IsComplete, 53 ShouldSetToPending, 54 PopulateInternal,
    // 55 GetInternalDelay, 56 OnPopulateUpdateInternal.
    public static class RestoredFloaterBase {
        const string FL = "Core.UI.Menus.Storage.UIV_UIFloater";

        [Restores(FL, ".ctor")]
        public static void Ctor(UIV_UIFloater self) { }

        [Restores(FL, "PlaySequence")]
        public static void PlaySequence(UIV_UIFloater self) {
            self.m_state = EFloaterState.Active;
            self.PlaySequenceInternal();
        }

        [Restores(FL, "PlaySequenceInternal")]
        public static void PlaySequenceInternal(UIV_UIFloater self) {
            self.m_displayTime = self.m_animation.clip.length;
            self.m_animation.Play();
        }

        // Shake of the content when a running floater is re-populated (FloaterDef.Replace).
        [Restores(FL, "PlayUpdateSequence")]
        public static void PlayUpdateSequence(UIV_UIFloater self) {
            if (self.m_contentRect != null) {
                self.m_contentRect.DOComplete(false);
                self.m_contentRect.DOShakeAnchorPos(0.3f, 5f, 10, 90f, false, true, ShakeRandomnessMode.Full);
            }
        }

        [Restores(FL, "Tick")]
        public static void Tick(UIV_UIFloater self, float a_deltaTime) {
            if (self.m_state == EFloaterState.Pooled) return;
            self.Attach();
            if (self.m_state == EFloaterState.Pending) {
                if (!self.IsDelayComplete(a_deltaTime)) return;
                self.Group.alpha = 1f;
                self.PlaySequence(); // inlined
            } else if (self.m_state == EFloaterState.Active) {
                if (self.IsComplete(a_deltaTime)) self.ReturnElement(true);
            }
        }

        [Restores(FL, "IsDelayComplete")]
        public static bool IsDelayComplete(UIV_UIFloater self, float a_deltaTime) {
            self.m_delayTime -= a_deltaTime;
            return 0f > self.m_delayTime;
        }

        [Restores(FL, "IsComplete")]
        public static bool IsComplete(UIV_UIFloater self, float a_deltaTime) {
            self.m_currentTime += a_deltaTime;
            return self.m_currentTime >= self.m_displayTime;
        }

        // Moves the floater to the screen position of a point one unit above its target actor.
        [Restores(FL, "Attach")]
        public static void Attach(UIV_UIFloater self) {
            if (!PositionModule.Component.Components.TryGet(self.m_targetId, out PositionModule.Component positionC)) return;
            Vector3 world = positionC.GridWorldPosition; // inlined
            world.y += 1f;
            self.TryGetWorldToScreenPoint(world, out Vector2 screen);
            self.transform.position = new Vector3(screen.x, screen.y, 0f);
        }

        [Restores(FL, "ReturnElement")]
        public static void ReturnElement(UIV_UIFloater self, bool a_returnFloater) {
            self.m_parent.ReturnPooledChild(self.m_prefab, self);
            if (a_returnFloater) self.m_alertDisplay.m_floaters.Remove(self); // inlined UIV_AlertDisplay.ReturnFloater
            self.m_prefab = null;
            self.m_state = EFloaterState.Pooled;
        }

        [Restores(FL, "PopulateCommon")]
        public static void PopulateCommon(UIV_UIFloater self, UIV_AlertDisplay a_alertDisplay, float a_delay, int a_targetId,
            UIV_UIFloater a_prefab, bool a_isUpdate) {
            self.m_alertDisplay = a_alertDisplay;
            self.m_prefab = a_prefab;
            self.m_targetId = a_targetId;
            self.m_currentTime = 0f;
            if (a_isUpdate) {
                self.OnPopulateUpdateInternal();
                self.PlayUpdateSequence(); // inlined
                return;
            }
            self.m_state = EFloaterState.Pending;
            self.m_delayTime = self.GetInternalDelay() + a_delay;
            self.m_state = self.ShouldSetToPending() ? EFloaterState.Pending : EFloaterState.Active;
            self.Group.alpha = self.m_state == EFloaterState.Pending ? 0f : 1f;
            if (self.m_state != EFloaterState.Pending) self.PlaySequence(); // inlined
        }

        [Restores(FL, "Populate")]
        public static void Populate(UIV_UIFloater self, UIV_AlertDisplay a_alertDisplay, float a_delay, int a_targetId,
            UIV_UIFloater a_prefab, EGenericEventTypes a_event, bool a_isUpdate) {
            self.PopulateCommon(a_alertDisplay, a_delay, a_targetId, a_prefab, a_isUpdate);
            if (self is UIV_UIFloater_GenericFail genericFail) genericFail.PopulateGeneric(a_event); // inlined
        }

        [Restores(FL, "Populate")]
        public static void Populate(UIV_UIFloater self, UIV_AlertDisplay a_alertDisplay, float a_delay, int a_targetId,
            UIV_UIFloater a_prefab, UID a_eventId, IGameEvent a_gameData, bool a_isUpdate) {
            self.PopulateCommon(a_alertDisplay, a_delay, a_targetId, a_prefab, a_isUpdate);
            self.PopulateInternal(a_eventId, a_gameData);
        }

        [Restores(FL, "PopulateInternal")]
        public static void PopulateInternal(UIV_UIFloater self, UID a_eventId, IGameEvent a_event) { }

        [Restores(FL, "GetInternalDelay")]
        public static float GetInternalDelay(UIV_UIFloater self) => 0f;

        [Restores(FL, "OnPopulateUpdateInternal")]
        public static void OnPopulateUpdateInternal(UIV_UIFloater self) { }
    }

    // Item floaters: "+N" with the item icon (UIV_UIFloater_ItemGain) and the "discovered" card
    // (UIV_UIFloater_ItemDiscovered). Both load their icon through a SpriteLoader created once in CreateInternal.
    public static class RestoredFloaterItems {
        const string IG = "Core.UI.Menus.Storage.UIV_UIFloater_ItemGain";
        const string ID = "Core.UI.Menus.Floater.UIV_UIFloater_ItemDiscovered";

        // ---------------- UIV_UIFloater_ItemGain ----------------
        // Fields: 0xB0 m_itemIcon, 0xB8 m_text, 0xC0 m_spriteLoader.

        [Restores(IG, ".ctor")]
        public static void Gain_Ctor(UIV_UIFloater_ItemGain self) { }

        [Restores(IG, "CreateInternal")]
        public static void Gain_CreateInternal(UIV_UIFloater_ItemGain self) {
            self.__base_CreateInternal();
            if (self.m_spriteLoader != null) return;
            self.m_spriteLoader = new SpriteLoader();
            Action<Sprite> handler = self.HandleOnSpriteLoaded;
            self.m_spriteLoader.OnLoadComplete.AddListener(handler);
        }

        [Restores(IG, "DisposeInternal")]
        public static void Gain_DisposeInternal(UIV_UIFloater_ItemGain self) {
            self.DeregisterTransition(); // base.DisposeInternal(), inlined in native
            self.m_spriteLoader.ReleaseBound(true);
        }

        [Restores(IG, "HandleOnSpriteLoaded")]
        public static void Gain_HandleOnSpriteLoaded(UIV_UIFloater_ItemGain self, Sprite a_obj) => self.m_itemIcon.sprite = a_obj;

        [Restores(IG, "SetItemAdded")]
        public static void Gain_SetItemAdded(UIV_UIFloater_ItemGain self, Sprite a_sprite, string a_textString) {
            self.m_itemIcon.sprite = a_sprite;
            self.m_text.text = a_textString;
        }

        // ActorAction events (TRANSFER_ITEM / ADD_ITEM): icon of the target actor; Tally events (COLLECT_ITEM): sprite of the
        // collectable asset.
        [Restores(IG, "PopulateInternal")]
        public static void Gain_PopulateInternal(UIV_UIFloater_ItemGain self, UID a_eventId, IGameEvent a_event) {
            if (a_event is GameEvent_ActorAction action) {
                self.Set(IconModule.GetIconOrElse(action.TargetActor.Id, null), action.Quantity);
                return;
            }
            if (a_event is GameEvent_Tally tally) {
                ICollectable collectable = AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(tally.Source) as ICollectable;
                if (collectable == null) return;
                collectable.TryGetSprite(out AssetReferenceSprite sprite);
                self.Set(sprite, tally.Quantity);
            }
        }

        [Restores(IG, "Set")]
        public static void Gain_Set(UIV_UIFloater_ItemGain self, AssetReferenceSprite asset, int a_quantity) {
            self.m_itemIcon.sprite = null;
            if (asset != null) self.m_spriteLoader.Load(asset);
            self.m_text.text = string.Format("+{0}", a_quantity <= 1 ? 1 : a_quantity);
        }

        // ---------------- UIV_UIFloater_ItemDiscovered ----------------
        // Fields: 0xB0 m_itemIcon, 0xB8 m_itemName, 0xC0 m_itemCategory, 0xC8 m_spriteLoader.

        [Restores(ID, ".ctor")]
        public static void Disc_Ctor(UIV_UIFloater_ItemDiscovered self) { }

        [Restores(ID, "CreateInternal")]
        public static void Disc_CreateInternal(UIV_UIFloater_ItemDiscovered self) {
            self.__base_CreateInternal();
            if (self.m_spriteLoader != null) return;
            self.m_spriteLoader = new SpriteLoader();
            Action<Sprite> handler = self.HandleOnSpriteLoaded;
            self.m_spriteLoader.OnLoadComplete.AddListener(handler);
        }

        [Restores(ID, "DisposeInternal")]
        public static void Disc_DisposeInternal(UIV_UIFloater_ItemDiscovered self) {
            self.DeregisterTransition(); // base.DisposeInternal(), inlined in native
            self.m_spriteLoader.ReleaseBound(true);
        }

        [Restores(ID, "HandleOnSpriteLoaded")]
        public static void Disc_HandleOnSpriteLoaded(UIV_UIFloater_ItemDiscovered self, Sprite a_obj) =>
            self.m_itemIcon.sprite = a_obj;

        // Only one discovery card shows at a time: the delay does not run while another one is active.
        [Restores(ID, "IsDelayComplete")]
        public static bool Disc_IsDelayComplete(UIV_UIFloater_ItemDiscovered self, float a_deltaTime) {
            if (self.m_alertDisplay.HasActiveFloater<UIV_UIFloater_ItemDiscovered>()) return false;
            self.m_delayTime -= a_deltaTime; // base.IsDelayComplete, inlined
            return 0f > self.m_delayTime;
        }

        // The three Set overloads are inlined in native.
        [Restores(ID, "PopulateInternal")]
        public static void Disc_PopulateInternal(UIV_UIFloater_ItemDiscovered self, UID a_eventId, IGameEvent a_event) {
            if (!(a_event is GameEvent_SOAction action)) return;
            ScriptableObjectWithGUID target = action.Target;
            IDiscoverable discoverable = target as IDiscoverable;
            if (discoverable == null) return;
            if (target is PhoneAppDef phoneApp) {
                Sprite icon = phoneApp.AppIcon;
                LocalizedString name = discoverable.GetDisplayName();
                self.Set(icon, name, IDiscoverable.GetDiscoverableCategoryName(discoverable));
            } else if (target is IconModule.IIconProvider iconProvider) {
                AssetReferenceSprite spriteRef = iconProvider.GetSpriteRef();
                LocalizedString name = discoverable.GetDisplayName();
                self.Set(spriteRef, name, IDiscoverable.GetDiscoverableCategoryName(discoverable));
            } else {
                LocalizedString name = discoverable.GetDisplayName();
                self.Set(name, IDiscoverable.GetDiscoverableCategoryName(discoverable));
            }
        }

        [Restores(ID, "Set")]
        public static void Disc_Set(UIV_UIFloater_ItemDiscovered self, Sprite a_sprite, LocalizedString a_string,
            LocalizedString a_category) {
            self.m_spriteLoader.ReleaseBound(false);
            self.m_itemIcon.sprite = a_sprite;
            self.m_itemName.Set(a_string); // inlined
            self.m_itemCategory.Set(a_category); // inlined
        }

        [Restores(ID, "Set")]
        public static void Disc_Set(UIV_UIFloater_ItemDiscovered self, AssetReferenceSprite a_asset, LocalizedString a_name,
            LocalizedString a_category) {
            self.m_itemIcon.sprite = null;
            if (a_asset != null) self.m_spriteLoader.Load(a_asset);
            self.m_itemName.Set(a_name); // inlined
            self.m_itemCategory.Set(a_category); // inlined
        }

        [Restores(ID, "Set")]
        public static void Disc_Set(UIV_UIFloater_ItemDiscovered self, LocalizedString a_name, LocalizedString a_category) {
            self.m_itemIcon.sprite = null;
            self.m_spriteLoader.ReleaseBound(false);
            self.m_itemName.Set(a_name); // inlined
            self.m_itemCategory.Set(a_category); // inlined
        }
    }

    // Text bubbles that play a clip in, stay m_uiDisplayTime seconds, then play a clip out and return once it has stopped:
    // UIV_UIFloater_GenericFail (generic event text), UIV_UIFloater_StorageFail (why a pick-up / store failed) and
    // UIV_UIFloater_NPCThought (what an NPC says about a feeling), plus the sprite-only UIV_UIFloater_Feelings.
    public static class RestoredFloaterBubbles {
        const string GF = "Core.UI.Menus.Floater.UIV_UIFloater_GenericFail";
        const string SF = "Core.UI.Menus.Floater.UIV_UIFloater_StorageFail";
        const string NT = "Core.UI.Menus.Floater.UIV_UIFloater_NPCThought";
        const string FE = "Core.UI.Menus.Floater.UIV_UIFloater_Feelings";

        // ---------------- UIV_UIFloater_GenericFail ----------------
        // Fields: 0xB0 m_label, 0xB8 m_uiDisplayTime, 0xC0 m_clipIn, 0xC8 m_clipOut, 0xD0 m_playingOut.

        [Restores(GF, ".ctor")]
        public static void Generic_Ctor(UIV_UIFloater_GenericFail self) => self.m_uiDisplayTime = 2f;

        [Restores(GF, "PlaySequenceInternal")]
        public static void Generic_PlaySequenceInternal(UIV_UIFloater_GenericFail self) {
            self.m_displayTime = self.m_uiDisplayTime;
            self.m_animation.clip = self.m_clipIn;
            self.m_animation.Rewind();
            self.m_animation.Play();
        }

        [Restores(GF, "OnPopulateUpdateInternal")]
        public static void Generic_OnPopulateUpdateInternal(UIV_UIFloater_GenericFail self) {
            if (!self.m_playingOut) return;
            self.m_animation.Rewind();
            self.m_animation.Stop();
            self.m_playingOut = false;
        }

        [Restores(GF, "IsComplete")]
        public static bool Generic_IsComplete(UIV_UIFloater_GenericFail self, float a_deltaTime) {
            if (self.m_playingOut) return !self.m_animation.isPlaying;
            self.m_currentTime += a_deltaTime; // base.IsComplete, inlined
            if (self.m_currentTime < self.m_displayTime) return false;
            self.m_playingOut = true;
            self.m_animation.clip = self.m_clipOut;
            self.m_animation.Play();
            return false;
        }

        [Restores(GF, "PopulateGeneric")]
        public static void Generic_PopulateGeneric(UIV_UIFloater_GenericFail self, EGenericEventTypes a_event) {
            if (!SingletonManager<GameEventManager>.Instance.TryGetGenericEvent(a_event,
                    out GameEventCollection_Generic.Data data)) return;
            self.m_playingOut = false;
            self.m_label.Set(GameEventCollection_Generic.Data.__f_m_string(data)); // inlined Data.String + Set
        }

        // ---------------- UIV_UIFloater_StorageFail ----------------
        // Fields: 0xB0 m_label, 0xB8 m_playerNoSpaceMessage, 0xD0 m_storageNoSpaceMessage, 0xE8 m_noPermissionMessage,
        // 0x100 m_noValidItemsMessage, 0x118 m_uiDisplayTime, 0x120 m_clipIn, 0x128 m_clipOut, 0x130 m_playingOut.

        [Restores(SF, ".ctor")]
        public static void Storage_Ctor(UIV_UIFloater_StorageFail self) => self.m_uiDisplayTime = 2f;

        [Restores(SF, "PlaySequenceInternal")]
        public static void Storage_PlaySequenceInternal(UIV_UIFloater_StorageFail self) {
            self.m_displayTime = self.m_uiDisplayTime;
            self.m_animation.clip = self.m_clipIn;
            self.m_animation.Rewind();
            self.m_animation.Play();
        }

        [Restores(SF, "OnPopulateUpdateInternal")]
        public static void Storage_OnPopulateUpdateInternal(UIV_UIFloater_StorageFail self) {
            if (!self.m_playingOut) return;
            self.m_animation.Rewind();
            self.m_animation.Stop();
            self.m_playingOut = false;
        }

        // PICKUP_FAILED / STORE_FAILED: Location = the storage, Source = the agent; a non-zero quantity means "store".
        [Restores(SF, "PopulateInternal")]
        public static void Storage_PopulateInternal(UIV_UIFloater_StorageFail self, UID a_eventId, IGameEvent a_event) {
            self.m_playingOut = false;
            if (!(a_event is GameEvent_ActorAction action)) return;
            int storageId = action.LocationActor.Id;
            int agentId = action.SourceActor.Id;
            if (action.Quantity != 0) self.PopulatePlace(action, storageId, agentId);
            else self.PopulatePickUp(action, storageId, agentId);
        }

        [Restores(SF, "IsComplete")]
        public static bool Storage_IsComplete(UIV_UIFloater_StorageFail self, float a_deltaTime) {
            if (self.m_playingOut) return !self.m_animation.isPlaying;
            self.m_currentTime += a_deltaTime; // base.IsComplete, inlined
            if (self.m_currentTime < self.m_displayTime) return false;
            self.m_playingOut = true;
            self.m_animation.clip = self.m_clipOut;
            self.m_animation.Play();
            return false;
        }

        [Restores(SF, "PopulatePickUp")]
        public static void Storage_PopulatePickUp(UIV_UIFloater_StorageFail self, GameEvent_ActorAction a_action, int a_storageId,
            int a_agentId) {
            EAddStatus status = EAddStatus.Success;
            self.m_label.Set(self.m_playerNoSpaceMessage); // inlined
            if (a_storageId == a_agentId) return;
            StorageModule.Component agentC = StorageModule.Component.Components.Get(a_agentId);
            StorageModule.Component storageC = StorageModule.Component.Components.Get(a_storageId);
            agentC.CanTransferAny(storageC, out status);
            Storage_ApplyStatus(self, status);
        }

        [Restores(SF, "PopulatePlace")]
        public static void Storage_PopulatePlace(UIV_UIFloater_StorageFail self, GameEvent_ActorAction a_action, int a_storageId,
            int a_agentId) {
            EAddStatus status = EAddStatus.Success;
            self.m_label.Set(self.m_storageNoSpaceMessage); // inlined
            if (a_storageId == a_agentId) return;
            StorageModule.Component agentC = StorageModule.Component.Components.Get(a_agentId);
            StorageModule.Component storageC = StorageModule.Component.Components.Get(a_storageId);
            storageC.CanTransferAny(agentC, out status);
            Storage_ApplyStatus(self, status);
        }

        // The switch both Populate methods end with (same jump table in each).
        static void Storage_ApplyStatus(UIV_UIFloater_StorageFail self, EAddStatus a_status) {
            switch (a_status) {
                case EAddStatus.Success:
                case EAddStatus.NoItem:
                case EAddStatus.NoStorageModule:
                case EAddStatus.Full:
                case EAddStatus.NoSpace:
                case EAddStatus.NoConstructionModule:
                case EAddStatus.ConstructionLimitReached:
                    break;
                case EAddStatus.NoPermissions:
                    self.m_label.Set(self.m_noPermissionMessage);
                    break;
                case EAddStatus.RestrictedItems:
                    self.m_label.Set(self.m_noValidItemsMessage);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ---------------- UIV_UIFloater_NPCThought ----------------
        // Fields: 0xB0 m_label, 0xB8 m_uiDisplayTime, 0xC0 m_clipIn, 0xC8 m_clipOut, 0xD0 m_coloriseImages,
        // 0xD8 m_colNegative, 0xE8 m_colNeutral, 0xF8 m_colPositive, 0x108 m_playingOut.

        [Restores(NT, ".ctor")]
        public static void Thought_Ctor(UIV_UIFloater_NPCThought self) => self.m_uiDisplayTime = 2f;

        [Restores(NT, "PlaySequenceInternal")]
        public static void Thought_PlaySequenceInternal(UIV_UIFloater_NPCThought self) {
            self.m_displayTime = self.m_uiDisplayTime;
            self.m_playingOut = false;
            self.m_animation.clip = self.m_clipIn;
            self.m_animation.Rewind();
            self.m_animation.Play();
        }

        [Restores(NT, "OnPopulateUpdateInternal")]
        public static void Thought_OnPopulateUpdateInternal(UIV_UIFloater_NPCThought self) {
            if (!self.m_playingOut) return;
            self.m_animation.Rewind();
            self.m_animation.Stop();
            self.m_playingOut = false;
        }

        [Restores(NT, "IsComplete")]
        public static bool Thought_IsComplete(UIV_UIFloater_NPCThought self, float a_deltaTime) {
            if (self.m_playingOut) return !self.m_animation.isPlaying;
            self.m_currentTime += a_deltaTime; // base.IsComplete, inlined
            if (self.m_currentTime < self.m_displayTime) return false;
            self.m_playingOut = true;
            self.m_animation.clip = self.m_clipOut;
            self.m_animation.Play();
            return false;
        }

        // FEELINGS event: tints the bubble by the feeling's default mood and shows one of its express strings, or a generic
        // one of that mood when it has none.
        [Restores(NT, "PopulateInternal")]
        public static void Thought_PopulateInternal(UIV_UIFloater_NPCThought self, UID a_eventId, IGameEvent a_event) {
            if (!(a_event is GameEvent_UID uidEvent)) throw new Exception("Floater requires a GameEvent_UID!");
            if (!SingletonManager<GameEventManager>.Instance.GetEventFromId<GameEvent_UID, GameEventTypes.GGT_GameEvents_UID>(
                    a_eventId, out GameEventTypes.GGT_GameEvents_UID type))
                throw new Exception(string.Format("Unable to find event for {0}", a_eventId));
            FeelingsDataSource.DataSource.TryGetValue(uidEvent.Id, out DataSourceValue<FeelingsDataSource.Feeling>.Data data);
            FeelingsDataSource.Feeling feeling = data.Value;
            if (type != GameEventTypes.GGT_GameEvents_UID.FEELINGS)
                throw new Exception(string.Format("Floater unsupported for type {0}!", type));
            Color colour;
            switch (feeling.m_defaultFeeling) {
                case FeelingsDataSource.EFeeling.Negative: colour = self.m_colNegative; break;
                case FeelingsDataSource.EFeeling.Positive: colour = self.m_colPositive; break;
                default: colour = self.m_colNeutral; break;
            }
            self.ColoriseImages(colour);
            LocalizedString[] express = feeling.ExpressStrings;
            if (express != null && express.Length != 0) {
                Rando.global.TryGetRandomElement(express, out LocalizedString text); // inlined
                self.m_label.Set(text);
                return;
            }
            self.m_label.Set(FeelingsDataSource.DataSource.GetDefaultExpress(feeling.m_defaultFeeling)); // both inlined
        }

        [Restores(NT, "ColoriseImages")]
        public static void Thought_ColoriseImages(UIV_UIFloater_NPCThought self, Color a_colIn) {
            Image[] images = self.m_coloriseImages;
            for (int i = 0; i < images.Length; i++) images[i].color = a_colIn;
        }

        // ---------------- UIV_UIFloater_Feelings ----------------
        // Fields: 0xB0 m_image.

        [Restores(FE, ".ctor")]
        public static void Feelings_Ctor(UIV_UIFloater_Feelings self) { }

        [Restores(FE, "PopulateInternal")]
        public static void Feelings_PopulateInternal(UIV_UIFloater_Feelings self, UID a_eventId, IGameEvent a_event) {
            Sprite sprite = null;
            if (a_event is GameEvent_ActorAction actorAction) sprite = self.ProcessActorAction(a_eventId, actorAction);
            else if (a_event is GameEvent_SOAction soAction) sprite = self.ProcessSOAction(a_eventId, soAction); // inlined
            self.m_image.sprite = sprite;
        }

        // PLAYER_EMOTE: the sprite of the emote the player performed.
        [Restores(FE, "ProcessSOAction")]
        public static Sprite Feelings_ProcessSOAction(UIV_UIFloater_Feelings self, UID a_eventId, GameEvent_SOAction a_event) {
            if (!SingletonManager<GameEventManager>.Instance
                    .GetEventFromId<GameEvent_SOAction, GameEventTypes.GGT_GameEvents_SOAction>(a_eventId,
                        out GameEventTypes.GGT_GameEvents_SOAction type))
                throw new Exception(string.Format("Unable to find event for {0}", a_eventId));
            if (type == GameEventTypes.GGT_GameEvents_SOAction.PLAYER_EMOTE && a_event.Target is IPlayerEmote emote)
                return emote.FeelingsSprite;
            return null;
        }

        // PROCESS_FEELINGS: the mood sprite; TOURIST_EXIT: thumbs up / down. Quantity carries the EFeeling.
        [Restores(FE, "ProcessActorAction")]
        public static Sprite Feelings_ProcessActorAction(UIV_UIFloater_Feelings self, UID a_eventId,
            GameEvent_ActorAction a_event) {
            if (!SingletonManager<GameEventManager>.Instance
                    .GetEventFromId<GameEvent_ActorAction, GameEventTypes.GGT_GameEvents_ActorAction>(a_eventId,
                        out GameEventTypes.GGT_GameEvents_ActorAction type))
                throw new Exception(string.Format("Unable to find event for {0}", a_eventId));
            Sprite sprite = null;
            switch (type) {
                case GameEventTypes.GGT_GameEvents_ActorAction.PROCESS_FEELINGS:
                    FeelingsDataSource.DataSource.TryGetSprite((FeelingsDataSource.EFeeling)a_event.Quantity, out sprite);
                    break;
                case GameEventTypes.GGT_GameEvents_ActorAction.TOURIST_EXIT:
                    FeelingsDataSource.DataSource.TryGetExitSprite((FeelingsDataSource.EFeeling)a_event.Quantity,
                        out sprite); // inlined
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            return sprite;
        }
    }

    // Leaf outside the floater types that the discovery card needs (ISIL PhoneAppDef.txt): the name shown for a
    // discovered phone app.
    public static class RestoredFloaterLeaves {
        [Restores("Core.Phone.PhoneAppDef", "Core.GameData.Data.IDiscoverable.GetDisplayName")]
        public static LocalizedString PhoneApp_GetDisplayName(PhoneAppDef self) => self.AppName;
    }
}
