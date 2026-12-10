using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Data;
using Core.Attributes;
using Core.Calendar.Agenda.Events;
using Core.Events;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Phone;
using Core.Player;
using Core.Progression;
using Core.TechTree.Package;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.Tech;
using Core.UI.Menus.Toasts;
using Core.UI.Visuals.Toasts;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // Toast sources and displays (ISIL Core/UI/Menus/Toasts/UIMenu_Toasts.txt, Core/UI/Visuals/Toasts/*.txt):
    // - UIMenu_Toasts event handlers: discoveries, NPCs joining the town, players joining / leaving, challenge results.
    // - UIV_ToastGroup: the older single-display variant of the same handlers (queue + one UIV_DiscoveryToast).
    // - IDiscoveryToast payload structs and the UIV_DiscoveryToast / UIV_ChallengeRewardsToast displays.
    // The queue / display plumbing of UIMenu_Toasts is in Assets/Recovery/UI/RestoredToasts.cs.
    public static class RestoredHudWidgetsToasts {
        const string MT = "Core.UI.Menus.Toasts.UIMenu_Toasts";
        const string TG = "Core.UI.Visuals.Toasts.UIV_ToastGroup";
        const string DT = "Core.UI.Visuals.Toasts.UIV_DiscoveryToast";
        const string ID = "Core.UI.Visuals.Toasts.IDiscoveryToast";

        // Queue<> members of DWC.Core do not compile from this assembly (see RestoredToasts): go through FieldInfo.
        static readonly FieldInfo s_groupToasts =
            typeof(UIV_ToastGroup).GetField("m_toasts", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        static Queue<IToast> GroupToasts(UIV_ToastGroup self) => (Queue<IToast>)s_groupToasts.GetValue(self);

        // "<player> joined / left" toast shared by both hosts of these handlers: avatar texture wrapped in a sprite
        // (pivot centre, 100 px per unit), call to action a_callToAction, title = player name, no sub title.
        static IDiscoveryToast.GenericToast PlayerToast(Texture2D a_avatar, LocalizedString a_name, string a_callToAction) {
            Sprite sprite = null;
            if (a_avatar != null)
                sprite = Sprite.Create(a_avatar, new Rect(0f, 0f, a_avatar.width, a_avatar.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.Tight);
            return new IDiscoveryToast.GenericToast(new LocalizedString(a_callToAction), a_name, LocalizedString.Empty, sprite);
        }

        // approx: native reads SingletonManager<ServerManager>.Instance.OnRemotePlayerJoined without a null check.
        // ServerManager..ctor is still a placeholder, so the callback object does not exist yet; callers skip it while
        // it is null instead of throwing in the middle of event registration.
        static Callback<int> RemotePlayerJoined() {
            ServerManager server = SingletonManager<ServerManager>.Instance;
            return server != null ? server.OnRemotePlayerJoined : null;
        }

        // ================================================================ UIMenu_Toasts
        // Fields: 0xD0 m_toastDisplayTypes, 0xD8 m_toastQueue, 0xE0 m_activeToast.

        [Restores(MT, "RegisterEventsInternal")]
        public static void Menu_RegisterEventsInternal(UIMenu_Toasts self) {
            self.__base_RegisterEventsInternal();
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "DISCOVERED", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.EVENT_OnDiscovered));
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnNPCJoinedTown));
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.AddListener(new Action<int>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnPlayerLeaving.AddListener(new Action<PlayerWrapperBase>(self.EVENT_OnPlayerLeft));
            RemotePlayerJoined()?.AddListener(new Action<int>(self.EVENT_OnRemotePlayerJoined));
            // NetworkCallback.AddListener is inlined in native: TryRegister + m_callback.AddListener.
            // The null checks are left over from when GlobalEvents..cctor did not create these two callbacks; it does
            // now (see RestoredFrontEnd), so they never skip. Native has no null check.
            NetworkCallback<int, LeaderboardChallenge> completed = GlobalEvents.OnChallengeCompleted;
            if (completed != null) {
                completed.TryRegister();
                NetworkCallback<int, LeaderboardChallenge>.__f_m_callback(completed).AddListener(new Action<int, LeaderboardChallenge>(self.EVENT_OnChallengeComplete));
            }
            NetworkCallback<int> todoCompleted = GlobalEvents.OnChallengeTodoCompleted;
            if (todoCompleted != null) {
                todoCompleted.TryRegister();
                NetworkCallback<int>.__f_m_callback(todoCompleted).AddListener(new Action<int>(self.EVENT_OnChallengeTodoComplete));
            }
        }

        [Restores(MT, "DeregisterEventsInternal")]
        public static void Menu_DeregisterEventsInternal(UIMenu_Toasts self) {
            self.__base_DeregisterEventsInternal();
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "DISCOVERED", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.EVENT_OnDiscovered));
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnNPCJoinedTown));
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.RemoveListener(new Action<int>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnPlayerLeaving.RemoveListener(new Action<PlayerWrapperBase>(self.EVENT_OnPlayerLeft));
            RemotePlayerJoined()?.RemoveListener(new Action<int>(self.EVENT_OnRemotePlayerJoined));
            // Same leftover null checks as in RegisterEventsInternal; native has none.
            if (GlobalEvents.OnChallengeCompleted != null)
                NetworkCallback<int, LeaderboardChallenge>.__f_m_callback(GlobalEvents.OnChallengeCompleted)
                    .RemoveListener(new Action<int, LeaderboardChallenge>(self.EVENT_OnChallengeComplete));
            if (GlobalEvents.OnChallengeTodoCompleted != null)
                NetworkCallback<int>.__f_m_callback(GlobalEvents.OnChallengeTodoCompleted)
                    .RemoveListener(new Action<int>(self.EVENT_OnChallengeTodoComplete));
        }

        [Restores(MT, "EVENT_OnChallengeTodoComplete")]
        public static void Menu_EVENT_OnChallengeTodoComplete(UIMenu_Toasts self, int a_challengeBracket) =>
            self.EnqueueToast(new UIV_ChallengeCompleteToast.ToastDisplayData { Bracket = a_challengeBracket });

        [Restores(MT, "EVENT_OnChallengeComplete")]
        public static void Menu_EVENT_OnChallengeComplete(UIMenu_Toasts self, int a_challengeBracket, LeaderboardChallenge a_leaderboardChallenge) =>
            self.EnqueueToast(new UIV_ChallengeRewardsToast.ToastDisplayData { Challenge = a_leaderboardChallenge, BracketIndex = a_challengeBracket });

        [Restores(MT, "EVENT_OnPlayerLeft")]
        public static void Menu_EVENT_OnPlayerLeft(UIMenu_Toasts self, PlayerWrapperBase a_playerWrapperBase) {
            if (self.OwnerActorId == a_playerWrapperBase.ActorId) return;
            Texture2D avatar = SingletonManager<PlayerManager>.Instance.GetAvatar(a_playerWrapperBase);
            LocalizedString name = SingletonManager<PlayerManager>.Instance.GetPlayerName(a_playerWrapperBase.ActorId);
            self.EnqueueToast(PlayerToast(avatar, name, "UI/Toasts/PlayerLeft"));
        }

        // Clients hear about joins through PlayerManager, the host through ServerManager.
        [Restores(MT, "EVENT_OnPlayerJoined")]
        public static void Menu_EVENT_OnPlayerJoined(UIMenu_Toasts self, int a_obj) {
            if (!NetworkState.IsHostMachine) self.ShowPlayerJoinToast(a_obj);
        }

        [Restores(MT, "EVENT_OnRemotePlayerJoined")]
        public static void Menu_EVENT_OnRemotePlayerJoined(UIMenu_Toasts self, int a_obj) {
            if (NetworkState.IsHostMachine) self.ShowPlayerJoinToast(a_obj);
        }

        [Restores(MT, "ShowPlayerJoinToast")]
        public static void Menu_ShowPlayerJoinToast(UIMenu_Toasts self, int a_id) {
            if (self.OwnerActorId == a_id) return;
            Texture2D avatar = SingletonManager<PlayerManager>.Instance.GetAvatar(a_id);
            LocalizedString name = SingletonManager<PlayerManager>.Instance.GetPlayerName(a_id);
            self.EnqueueToast(PlayerToast(avatar, name, "UI/Toasts/PlayerJoin"));
        }

        [Restores(MT, "EVENT_OnNPCJoinedTown")]
        public static void Menu_EVENT_OnNPCJoinedTown(UIMenu_Toasts self, UID a_eventId, GameEvent_Actor a_data) {
            if (NPCDefinitionModule.Component.Components.TryGet(a_data.SourceActor.Id, out NPCDefinitionModule.Component npc))
                self.EnqueueToast(new IDiscoveryToast.NPCToast(npc.ActorId));
        }

        [Restores(MT, "EVENT_OnDiscovered")]
        public static void Menu_EVENT_OnDiscovered(UIMenu_Toasts self, UID a_eventId, GameEvent_SOAction a_data) {
            if (!(a_data.Target is IDiscoverable discoverable)) return;
            int agent = a_data.AgentActor != null ? a_data.AgentActor.Id : -1;
            self.EnqueueToast(new IDiscoveryToast.DiscoveryToast(agent, discoverable));
        }

        // ================================================================ UIV_ToastGroup
        // Fields: 0x78 m_discoveryToast, 0x80 m_toasts.

        [Restores(TG, ".ctor")]
        public static void Group_Ctor(UIV_ToastGroup self) => s_groupToasts.SetValue(self, new Queue<IToast>());

        [Restores(TG, "OnDeactivateInternal")]
        public static void Group_OnDeactivateInternal(UIV_ToastGroup self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            GroupToasts(self).Clear();
        }

        [Restores(TG, "RegisterEventsInternal")]
        public static void Group_RegisterEventsInternal(UIV_ToastGroup self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "DISCOVERED", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.EVENT_OnDiscovered));
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnNPCJoinedTown));
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.AddListener(new Action<int>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnPlayerLeaving.AddListener(new Action<PlayerWrapperBase>(self.EVENT_OnPlayerLeft));
            RemotePlayerJoined()?.AddListener(new Action<int>(self.EVENT_OnRemotePlayerJoined));
        }

        [Restores(TG, "DeregisterEventsInternal")]
        public static void Group_DeregisterEventsInternal(UIV_ToastGroup self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "DISCOVERED", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.EVENT_OnDiscovered));
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnNPCJoinedTown));
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.RemoveListener(new Action<int>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnPlayerLeaving.RemoveListener(new Action<PlayerWrapperBase>(self.EVENT_OnPlayerLeft));
            RemotePlayerJoined()?.RemoveListener(new Action<int>(self.EVENT_OnRemotePlayerJoined));
        }

        // Ticks the display while it is active; otherwise shows the next queued toast. Native does not call the base update.
        [Restores(TG, "DoLateUpdateInternal")]
        public static void Group_DoLateUpdateInternal(UIV_ToastGroup self, float a_deltaTime) {
            if (self.m_discoveryToast.IsActive()) {
                self.m_discoveryToast.Tick(a_deltaTime);
                return;
            }
            if (GroupToasts(self).Count > 0) self.TryDisplayToast();
        }

        // Player toasts are only queued; the late update shows them.
        [Restores(TG, "EVENT_OnPlayerLeft")]
        public static void Group_EVENT_OnPlayerLeft(UIV_ToastGroup self, PlayerWrapperBase a_playerWrapperBase) {
            if (self.OwnerActorId == a_playerWrapperBase.ActorId) return;
            Texture2D avatar = SingletonManager<PlayerManager>.Instance.GetAvatar(a_playerWrapperBase);
            LocalizedString name = SingletonManager<PlayerManager>.Instance.GetPlayerName(a_playerWrapperBase.ActorId);
            GroupToasts(self).Enqueue(PlayerToast(avatar, name, "UI/Toasts/PlayerLeft"));
        }

        [Restores(TG, "EVENT_OnPlayerJoined")]
        public static void Group_EVENT_OnPlayerJoined(UIV_ToastGroup self, int a_obj) {
            if (!NetworkState.IsHostMachine) self.ShowPlayerJoinToast(a_obj);
        }

        [Restores(TG, "EVENT_OnRemotePlayerJoined")]
        public static void Group_EVENT_OnRemotePlayerJoined(UIV_ToastGroup self, int a_obj) {
            if (NetworkState.IsHostMachine) self.ShowPlayerJoinToast(a_obj);
        }

        [Restores(TG, "ShowPlayerJoinToast")]
        public static void Group_ShowPlayerJoinToast(UIV_ToastGroup self, int a_id) {
            if (self.OwnerActorId == a_id) return;
            Texture2D avatar = SingletonManager<PlayerManager>.Instance.GetAvatar(a_id);
            LocalizedString name = SingletonManager<PlayerManager>.Instance.GetPlayerName(a_id);
            GroupToasts(self).Enqueue(PlayerToast(avatar, name, "UI/Toasts/PlayerJoin"));
        }

        [Restores(TG, "EVENT_OnNPCJoinedTown")]
        public static void Group_EVENT_OnNPCJoinedTown(UIV_ToastGroup self, UID a_eventId, GameEvent_Actor a_data) {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_data.SourceActor.Id, out NPCDefinitionModule.Component npc)) return;
            GroupToasts(self).Enqueue(new IDiscoveryToast.NPCToast(npc.ActorId));
            self.TryDisplayToast();
        }

        [Restores(TG, "EVENT_OnDiscovered")]
        public static void Group_EVENT_OnDiscovered(UIV_ToastGroup self, UID a_eventId, GameEvent_SOAction a_data) {
            if (!(a_data.Target is IDiscoverable discoverable)) return;
            int agent = a_data.AgentActor != null ? a_data.AgentActor.Id : -1;
            GroupToasts(self).Enqueue(new IDiscoveryToast.DiscoveryToast(agent, discoverable));
            self.TryDisplayToast();
        }

        // Nothing is dequeued while the display is visible or transitioning.
        [Restores(TG, "TryDisplayToast")]
        public static void Group_TryDisplayToast(UIV_ToastGroup self) {
            UIBehaviour.ETransitioningState state = self.m_discoveryToast.m_active;
            if (state == UIBehaviour.ETransitioningState.FalseToTrue || state == UIBehaviour.ETransitioningState.TrueToFalse
                || state == UIBehaviour.ETransitioningState.True) return;
            if (GroupToasts(self).TryDequeue(out IToast toast)) self.m_discoveryToast.Display(toast);
        }

        // ================================================================ IDiscoveryToast payloads
        // GetDisplayData slots: a_sprite, a_spriteRef, a_callToAction, a_title, a_subTitle, a_playerSource.

        [Restores(ID + "/DiscoveryToast", ".ctor")]
        public static void DiscoveryToast_Ctor(ref IDiscoveryToast.DiscoveryToast self, int a_id, IDiscoverable a_discoverable) {
            self.Id = a_id;
            self.Discoverable = a_discoverable;
        }

        // Phone apps show their own icon sprite; anything with an icon provider shows that addressable icon.
        [Restores(ID + "/DiscoveryToast", "GetDisplayData")]
        public static void DiscoveryToast_GetDisplayData(ref IDiscoveryToast.DiscoveryToast self, out Sprite a_sprite,
            out AssetReferenceSprite a_spriteRef, out LocalizedString a_callToAction, out LocalizedString a_title,
            out LocalizedString a_subTitle, out int a_playerSource) {
            a_callToAction = new LocalizedString("UI/Prompts/Discovered");
            a_title = self.Discoverable.GetDisplayName();
            a_subTitle = IDiscoverable.GetDiscoverableCategoryName(self.Discoverable);
            a_playerSource = self.Id;
            a_sprite = null;
            a_spriteRef = null;
            if (self.Discoverable is PhoneAppDef app) a_sprite = app.AppIcon;
            else if (self.Discoverable is IconModule.IIconProvider provider) a_spriteRef = provider.GetSpriteRef();
        }

        [Restores(ID + "/GenericToast", ".ctor")]
        public static void GenericToast_Ctor(ref IDiscoveryToast.GenericToast self, LocalizedString a_callToAction,
            LocalizedString a_title, LocalizedString a_subTitle, Sprite a_sprite) {
            self.CallToAction = a_callToAction;
            self.Title = a_title;
            self.SubTitle = a_subTitle;
            self.Sprite = a_sprite;
        }

        [Restores(ID + "/GenericToast", "GetDisplayData")]
        public static void GenericToast_GetDisplayData(ref IDiscoveryToast.GenericToast self, out Sprite a_sprite,
            out AssetReferenceSprite a_spriteRef, out LocalizedString a_callToAction, out LocalizedString a_title,
            out LocalizedString a_subTitle, out int a_playerSource) {
            a_sprite = self.Sprite;
            a_spriteRef = null;
            a_callToAction = self.CallToAction;
            a_title = self.Title;
            a_subTitle = self.SubTitle;
            a_playerSource = -1;
        }

        [Restores(ID + "/NPCToast", ".ctor")]
        public static void NPCToast_Ctor(ref IDiscoveryToast.NPCToast self, int a_id) => self.Id = a_id;

        // "New townie" toast: the NPC's icon and entity name when the actor still has an NPC definition.
        [Restores(ID + "/NPCToast", "GetDisplayData")]
        public static void NPCToast_GetDisplayData(ref IDiscoveryToast.NPCToast self, out Sprite a_sprite,
            out AssetReferenceSprite a_spriteRef, out LocalizedString a_callToAction, out LocalizedString a_title,
            out LocalizedString a_subTitle, out int a_playerSource) {
            a_callToAction = new LocalizedString("UI/Toasts/NewTownie");
            a_subTitle = new LocalizedString("UI/Toasts/NewTownie/Sub");
            a_playerSource = -1;
            a_sprite = null;
            a_spriteRef = null;
            a_title = LocalizedString.Empty;
            if (NPCDefinitionModule.Component.Components.TryGet(self.Id, out NPCDefinitionModule.Component npc)) {
                a_spriteRef = IconModule.GetIconOrElse(self.Id, null);
                a_title = npc.m_npcDef.m_entityName;
            }
        }

        // ================================================================ leaves the toast payloads call
        // IDiscoverable.GetDiscoverableCategoryName: name of the first GlobalVars_Actors.DiscoverableNames mapping that
        // lists the discoverable's exact type (native inlines NameMapping.Matches).
        [Restores("Core.GameData.Data.IDiscoverable", "GetDiscoverableCategoryName")]
        public static LocalizedString Discoverable_GetDiscoverableCategoryName(IDiscoverable a_discoverable) {
            GlobalVars_Actors.NameMapping[] mappings = GlobalVariableManager.Get<GlobalVars_Actors>().DiscoverableNames;
            for (int i = 0; i < mappings.Length; i++)
                if (mappings[i].Matches(a_discoverable)) return mappings[i].Name;
            return LocalizedString.Empty;
        }

        [Restores("Core.Actors.GlobalVars_Actors/NameMapping", "Matches")]
        public static bool NameMapping_Matches(GlobalVars_Actors.NameMapping self, IDiscoverable a_discoverable) {
            TypeRef[] types = self.Types;
            for (int i = 0; i < types.Length; i++)
                if (a_discoverable.GetType() == types[i].Type) return true;
            return false;
        }

        // PlayerManager.GetPlayerName(int): "Common/Value" with VALUE = the player's displayed name (or the id as text
        // when the actor has no player component).
        [Restores("Core.Player.PlayerManager", "GetPlayerName")]
        public static LocalizedString PlayerManager_GetPlayerName(PlayerManager self, int a_playerId) {
            LocalizedString name = new LocalizedString("Common/Value");
            string value = PlayerActorType.Component.Components.TryGet(a_playerId, out PlayerActorType.Component player)
                ? player.DisplayedName : a_playerId.ToString();
            name.SetParameter("VALUE", value);
            return name;
        }

        // ================================================================ UIV_ToastDisplayBase / UIV_ChallengeCompleteToast
        [Restores("Core.UI.Menus.Toasts.UIV_ToastDisplayBase", ".ctor")]
        public static void DisplayBase_Ctor(UIV_ToastDisplayBase self) { }

        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeCompleteToast", ".ctor")]
        public static void ChallengeComplete_Ctor(UIV_ChallengeCompleteToast self) { }

        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeCompleteToast", "OnToastSet")]
        public static void ChallengeComplete_OnToastSet(UIV_ChallengeCompleteToast self, IToast a_toast) { }

        // ================================================================ UIV_DiscoveryToast
        // Fields: 0xA0 m_animation, 0xA8 m_itemIcon, 0xB0 m_callToAction, 0xB8 m_itemName, 0xC0 m_itemCategory,
        // 0xC8 m_playerInfo, 0xD0 m_spriteLoader.

        [Restores(DT, ".ctor")]
        public static void Discovery_Ctor(UIV_DiscoveryToast self) { }

        // Native inlines the three Set overloads (and UIV_ActorBind.Bind). In online co-op the badge of the player who
        // caused the toast is shown, unless that player owns this HUD.
        [Restores(DT, "OnToastSet")]
        public static void Discovery_OnToastSet(UIV_DiscoveryToast self, IToast a_toast) {
            if (!(a_toast is IDiscoveryToast toast)) return;
            toast.GetDisplayData(out Sprite sprite, out AssetReferenceSprite spriteRef, out LocalizedString callToAction,
                out LocalizedString title, out LocalizedString subTitle, out int playerSource);
            self.m_callToAction.Set(callToAction);
            if (sprite != null) self.Set(sprite, title, subTitle);
            else if (spriteRef != null) self.Set(spriteRef, title, subTitle);
            else self.Set(title, subTitle);
            if (playerSource >= 1 && playerSource <= 4 && NetworkState.IsOnlineCoop && playerSource != self.OwnerActorId) {
                self.m_playerInfo.Bind(playerSource);
                self.m_playerInfo.Activate(true);
            } else {
                self.m_playerInfo.Deactivate(true);
            }
        }

        [Restores(DT, "Set")]
        public static void Discovery_SetSprite(UIV_DiscoveryToast self, Sprite a_sprite, LocalizedString a_string, LocalizedString a_category) {
            self.m_spriteLoader.ReleaseBound(false);
            self.m_itemIcon.sprite = a_sprite;
            self.m_itemName.Set(a_string);
            self.m_itemCategory.Set(a_category);
        }

        [Restores(DT, "Set")]
        public static void Discovery_SetAsset(UIV_DiscoveryToast self, AssetReferenceSprite a_asset, LocalizedString a_name, LocalizedString a_category) {
            self.m_itemIcon.sprite = null;
            if (a_asset != null) self.m_spriteLoader.Load(a_asset);
            self.m_itemName.Set(a_name);
            self.m_itemCategory.Set(a_category);
        }

        [Restores(DT, "Set")]
        public static void Discovery_SetText(UIV_DiscoveryToast self, LocalizedString a_name, LocalizedString a_category) {
            self.m_itemIcon.sprite = null;
            self.m_spriteLoader.ReleaseBound(false);
            self.m_itemName.Set(a_name);
            self.m_itemCategory.Set(a_category);
        }

        // ================================================================ UIV_ChallengeRewardsToast
        // Fields: 0xA0 m_perRewardSoundData, 0xA8 m_itemPrefab, 0xB0 m_container, 0xB8 m_activeItems, 0xC0 m_displayTime.

        // DWC.Core.Attributes.dll is an exported stub (Table<T>.Data returns null); native reads the m_data field inline.
        static readonly FieldInfo s_bracketData =
            typeof(Table<LeaderboardSO.Bracket>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

        // Rewards = the next leaderboard tier's unlock (when there is a next bracket) followed by the challenge rewards.
        // Each reward row fades in 0.5 s after the previous one; when a fade starts the per-reward sound plays. The
        // lambda shares the loop counter, so every sound is pitched by the final count (native <>c__DisplayClass9_0).
        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeRewardsToast", "OnToastSet")]
        public static void ChallengeRewards_OnToastSet(UIV_ChallengeRewardsToast self, IToast a_toast) {
            if (!(a_toast is UIV_ChallengeRewardsToast.ToastDisplayData data)) return;
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_activeItems);
            using (ThreadSafeListPool<PackageContents>.Get(out List<PackageContents> contents)) {
                if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard) {
                    LeaderboardSO.Bracket[] brackets = (LeaderboardSO.Bracket[])s_bracketData.GetValue(leaderboard.Source.Brackets);
                    if (data.BracketIndex < brackets.Length - 1)
                        contents.Add(leaderboard.GetTierUnlockReward(data.BracketIndex + 1));
                }
                contents.AddRange(data.Challenge.Rewards);
                self.m_displayTime = contents.Count + 2f;
                for (int i = 0; i < contents.Count; i++) {
                    PackageContents reward = contents[i];
                    UIV_PackageContentsItem item = self.m_parent.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_container);
                    item.Set(reward, true);
                    self.m_activeItems.Add(item);
                    item.Group.alpha = 0f;
                    item.Group.DOFade(1f, 0.3f)
                        .SetDelay((i + 1) * 0.5f)
                        .OnStart(() => SingletonManager<UIManager>.Instance.PlaySound(self.m_perRewardSoundData, i * 0.1225f));
                }
            }
        }
    }
}
