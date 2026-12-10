using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Audio;
using Core.Collectables;
using Core.Commands;
using Core.Common;
using Core.Common.Data;
using Core.Conditions;
using Core.Emotes;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Items;
using Core.KeyItems;
using Core.Managers;
using Core.Managers.Common;
using Core.Mascot;
using Core.Networking.Chat;
using Core.Pooling;
using Core.Seeds;
using Core.Story;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // par5 "story" area, part C: Core.KeyItems, Core.Emotes (PlayerEmoteSO, IPlayerEmote.Trigger), StoryProviderModule,
    // ICollectable's default IIconProvider.GetSpriteRef (+ the export's explicit copies on the area's types) and small getters.
    // Translated from isil-annotated/<Type>.txt.
    public static class P5StoryC {
        const string KEY = "Core.KeyItems.KeyItem";
        const string ICON = "Core.Actors.Modules.IconModule.IIconProvider.GetSpriteRef";

        // ================================================================ small constant getters

        [Restores("Core.Items.ItemTemplateClothing", "get_IsHiddenContent")]
        public static bool Clothing_get_IsHiddenContent(ItemTemplateClothing self) => false;

        [Restores("Core.Items.ItemTemplateMaterial", "GetActorType")]
        public static ActorType Material_GetActorType(ItemTemplateMaterial self) => null;

        [Restores("Core.Seeds.SeedType", "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool Seed_IDiscoverable_get_ShowInCollections(SeedType self) => false;

        [Restores("Core.Seeds.SeedType", "get_IsHiddenContent")]
        public static bool Seed_get_IsHiddenContent(SeedType self) => false;

        [Restores(KEY, "get_IsHiddenContent")]
        public static bool Key_get_IsHiddenContent(KeyItem self) => false;

        [Restores("Core.Emotes.PlayerEmoteSO", "get_PingOnTrigger")]
        public static bool Emote_get_PingOnTrigger(PlayerEmoteSO self) => false;

        // ================================================================ ICollectable : IIconProvider.GetSpriteRef (default method)

        static AssetReferenceSprite CollectableSpriteRef(ICollectable self) {
            if (self.TryGetSprite(out AssetReferenceSprite sprite)) return sprite;
            return null;
        }

        [Restores("Core.Collectables.ICollectable", ICON)]
        public static AssetReferenceSprite ICollectable_GetSpriteRef(ICollectable self) => CollectableSpriteRef(self);

        // The export gave these types an explicit (null-returning) copy of the interface default method; native has none.
        [Restores("Core.Mascot.MascotElementSO", ICON)]
        public static AssetReferenceSprite Mascot_GetSpriteRef(MascotElementSO self) => CollectableSpriteRef(self);

        [Restores(KEY, ICON)]
        public static AssetReferenceSprite Key_GetSpriteRef(KeyItem self) => CollectableSpriteRef(self);

        [Restores("Core.Seeds.SeedType", ICON)]
        public static AssetReferenceSprite Seed_GetSpriteRef(SeedType self) => CollectableSpriteRef(self);

        [Restores("Core.Items.ItemTemplateClothing", ICON)]
        public static AssetReferenceSprite Clothing_GetSpriteRef(ItemTemplateClothing self) => CollectableSpriteRef(self);

        // ================================================================ Core.KeyItems.KeyItem

        [Restores(KEY, "CanProduce")]
        public static bool Key_CanProduce(KeyItem self) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_KeyItem inventory)) return false;
            if (!self.IsUnique) return true;
            return !inventory.IsDiscovered(self); // approx: inlined GameData_Inventory`1.IsDiscovered(T)
        }

        [Restores(KEY, "Collect")]
        public static void Key_Collect(KeyItem self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            a_actualQuantity = 0;
            a_uid = self.GUID;
            if (self.IsUnique && GameData_Inventory_KeyItem.Instance.IsDiscovered(self)) return; // approx: inlined IsDiscovered(T)
            GameData_Inventory_KeyItem.Instance.Add(a_targetActor, true, self, 1, false);
            a_actualQuantity = 1;
        }

        [Restores(KEY, "OnDiscovered")]
        public static void Key_OnDiscovered(KeyItem self, int a_discoveredBy) {
            self.TryUnlockGuideEntry(); // approx: inlined TryUnlockGuideEntry
            self.TryUnlockGameFlag(); // approx: inlined TryUnlockGameFlag
            self.TryUnlockAdditionalDiscoveries(a_discoveredBy); // approx: inlined TryUnlockAdditionalDiscoveries
        }

        [Restores(KEY, "TryGetSprite")]
        public static bool Key_TryGetSprite(KeyItem self, out AssetReferenceSprite a_sprite) {
            a_sprite = self.IconSprite;
            return self.IconSprite != null;
        }

        [Restores(KEY, "TryUnlockGuideEntry")]
        public static void Key_TryUnlockGuideEntry(KeyItem self) {
            if (!self.m_unlockGuideEntryOnDiscovery) return;
            if (SingletonManager<GameDataManager>.Instance == null) return;
            SingletonManager<GameDataManager>.Instance.UnlockGuideEntry(self.m_guideEntry);
        }

        [Restores(KEY, "TryUnlockGameFlag")]
        public static void Key_TryUnlockGameFlag(KeyItem self) {
            if (!self.m_unlockGameFlagOnDiscovery) return;
            if (SingletonManager<StoryManager>.Instance == null) return;
            StoryManager story = SingletonManager<StoryManager>.Instance;
            DataSource<DataSourceValue<GameFlagCollection.GameFlag>.Data>.Ref flagRef = self.m_gameFlag;
            if (!flagRef.TryResolve(story.Collection.m_gameFlagCollection, out DataSourceValue<GameFlagCollection.GameFlag>.Data flag)) return;
            story.SetFlag(flag.ID, true);
        }

        [Restores(KEY, "TryUnlockAdditionalDiscoveries")]
        public static void Key_TryUnlockAdditionalDiscoveries(KeyItem self, int a_discoveredBy) {
            if (self.m_additionalUnlocks == null) return;
            ScriptableObjectWithGUID[] unlocks = self.m_additionalUnlocks;
            for (int i = 0; i < unlocks.Length; i++) {
                ScriptableObjectWithGUID unlock = unlocks[i];
                ICollectable collectable = unlock as ICollectable;
                if (collectable == null) continue;
                IDiscoverable discoverable = unlock as IDiscoverable;
                if (discoverable != null && IDiscoverable.IsDiscovered(discoverable)) continue;
                collectable.Collect(-1, a_discoveredBy, 1, out int _, out UID _);
            }
        }

        // ================================================================ Core.KeyItems.Condition_HasKeyItem

        [Restores("Core.KeyItems.Condition_HasKeyItem", "EvaluateInternal")]
        public static bool Condition_HasKeyItem_EvaluateInternal(Condition_HasKeyItem self, ConditionElement.StateData a_stateData) {
            GameData_Inventory_KeyItem inventory = GameData_Inventory_KeyItem.Instance;
            KeyItem[] items = Condition_HasKeyItem.__f_m_keyItems(self);
            for (int i = 0; i < items.Length; i++) {
                if (!inventory.IsDiscovered(items[i])) return false; // approx: inlined GameData_Inventory`1.IsDiscovered(T)
            }
            return true;
        }

        // ================================================================ Core.KeyItems.GameData_Inventory_KeyItem

        // Native does not call base.PostInitInternal.
        [Restores("Core.KeyItems.GameData_Inventory_KeyItem", "PostInitInternal")]
        public static void KeyInventory_PostInitInternal(GameData_Inventory_KeyItem self) {
            using (ThreadSafeListPool<KeyItem>.Get(out List<KeyItem> entries)) {
                GameData_Inventory_KeyItem.Instance.GetEntries(ref entries);
                foreach (KeyItem item in entries) item.OnDiscovered(1);
            }
        }

        // ================================================================ Core.Emotes

        [Restores("Core.Emotes.IPlayerEmote", "Trigger", IsStatic = true)]
        public static void IPlayerEmote_Trigger(int a_sourceActor, IPlayerEmote a_emote) {
            if (a_emote is ActionStageActorType) {
                a_emote.Trigger(a_sourceActor);
                return;
            }
            SingletonManager<CommandManager>.Instance.EmoteListener.Send(a_sourceActor, a_emote);
            string chat = a_emote.ChatMessage;
            if (chat == null || chat.Length <= 0) return;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out ChatHistory history)) return;
            ChatHistory.__f_m_listener(history).Send(a_sourceActor, a_emote.ChatMessage);
        }

        [Restores("Core.Emotes.PlayerEmoteSO", "Trigger")]
        public static void Emote_Trigger(PlayerEmoteSO self, int a_agent) {
            if (self.Emote != null) self.Emote.TriggerEmoteLocal(a_agent, self.HoldTime, 1f);
            if (self.m_emoteSound != null) SingletonManager<AudioManager>.Instance.PlaySoundActor(a_agent, Vector3.zero, self.m_emoteSound);
            if (self.m_feelingsSprite != null) GameEvent_SOAction.Trigger<PlayerEmoteSO>("PLAYER_EMOTE", a_agent, a_agent, self);
        }

        // ================================================================ Core.Story.StoryProviderModule

        [Restores("Core.Story.StoryProviderModule", "TryExecuteStory")]
        public static void StoryProvider_TryExecuteStory(int a_owner, int a_agent) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner, out Actor actor)) return;
            IStoryOwner storyOwner = Actor.__f_m_actorType(actor) as IStoryOwner;
            if (storyOwner == null) return;
            // inlined ActorType.HasModule<StoryProviderModule>(out module)
            StoryProviderModule module = Actor.__f_m_actorType(actor).GetModule<StoryProviderModule>();
            if (module == null) return;
            if (SingletonManager<StoryManager>.Instance.IsComplete(module.Story, storyOwner, -1)) return;
            SingletonManager<StoryManager>.Instance.Begin(module.Story, storyOwner, -1);
        }
    }
}
