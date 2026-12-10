using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Positions;
using Core.Managers;
using Core.Managers.Common;
using Core.Pooling;
using Core.UI.Menus.WhatsNew;
using UnityEngine.Pool;

namespace GGT.Recovery.States {
    // Runtime data: RuntimeDataManager keeps one IData object per type for the length of a game (created in OnGameStart,
    // disposed on game exit). PooledActorData<T> is the per-actor flavour: a Dictionary<actorId, T> whose entries come from
    // and go back to GenericObjectPool<T> (a static UnityEngine ObjectPool per T) and are dropped when the actor is
    // destroyed. ActionPositionRuntimeData (RestoredActionsRuntime.cs) is the one the NPC action chain needs: without it
    // no action with reservable positions can find a free position.
    public static class RestoredRuntimeData {
        const string GOP = "Core.Pooling.GenericObjectPool`1";
        const string PAD = "Core.Managers.Common.RuntimeDataManager/PooledActorData`1";
        const string RDM = "Core.Managers.Common.RuntimeDataManager";

        // ================================================================ GenericObjectPool<T> / GenericObjectPool.Item

        [Restores(GOP, ".cctor")]
        public static void Pool_Cctor<T>() where T : GenericObjectPool.Item, new() =>
            GenericObjectPool<T>.__f_s_pool() = new ObjectPool<T>(new Func<T>(GenericObjectPool<T>.Pool_OnCreate),
                new Action<T>(GenericObjectPool<T>.Pool_OnGet), new Action<T>(GenericObjectPool<T>.Pool_OnRelease),
                new Action<T>(GenericObjectPool<T>.Pool_OnDestroy), true, 10, 10000);

        [Restores(GOP, "Pool_OnCreate")]
        public static T Pool_OnCreate<T>() where T : GenericObjectPool.Item, new() => (T)Activator.CreateInstance(typeof(T));

        [Restores(GOP, "Pool_OnGet")]
        public static void Pool_OnGet<T>(T a_item) where T : GenericObjectPool.Item, new() => a_item.OnGet();

        [Restores(GOP, "Pool_OnRelease")]
        public static void Pool_OnRelease<T>(T a_item) where T : GenericObjectPool.Item, new() => a_item.OnRelease();

        [Restores(GOP, "Pool_OnDestroy")]
        public static void Pool_OnDestroy<T>(T a_item) where T : GenericObjectPool.Item, new() => a_item.OnDestroy();

        [Restores(GOP, "Get")]
        public static T Pool_Get<T>() where T : GenericObjectPool.Item, new() => GenericObjectPool<T>.__f_s_pool().Get();

        [Restores(GOP, "Return")]
        public static void Pool_Return<T>(T a_item) where T : GenericObjectPool.Item, new() => GenericObjectPool<T>.__f_s_pool().Release(a_item);

        [Restores(GOP, "Get")]
        public static PooledObject<T> Pool_Get<T>(out T a_item) where T : GenericObjectPool.Item, new() =>
            GenericObjectPool<T>.__f_s_pool().Get(out a_item); // ObjectPool<T>.Get(out T), inlined natively

        [Restores("Core.Pooling.GenericObjectPool/Item", "OnDestroy")]
        public static void Item_OnDestroy(GenericObjectPool.Item self) => self.OnRelease();

        // ================================================================ RuntimeDataManager.PooledActorData<T>

        // Not restored: the static constructor (s_pooledData = new Stack<T>()). Nothing reads s_pooledData (entries are
        // pooled by GenericObjectPool<T>), and the field's Stack<> type reference does not resolve at compile time.

        [Restores(PAD, ".ctor")]
        public static void Pooled_Ctor<T>(RuntimeDataManager.PooledActorData<T> self) where T : RuntimeDataManager.PooledActorData<T>._Data, new() {
            RuntimeDataManager.PooledActorData<T>.__f_m_data(self) = new Dictionary<int, T>();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(PAD, "get_Item")]
        public static T Pooled_get_Item<T>(RuntimeDataManager.PooledActorData<T> self, int a_actorId) where T : RuntimeDataManager.PooledActorData<T>._Data, new() =>
            self.GetOrCreate(a_actorId, out bool _);

        [Restores(PAD, "EVENT_OnActorDestroyed")]
        public static void Pooled_EVENT_OnActorDestroyed<T>(RuntimeDataManager.PooledActorData<T> self, int a_actorId) where T : RuntimeDataManager.PooledActorData<T>._Data, new() {
            Dictionary<int, T> data = RuntimeDataManager.PooledActorData<T>.__f_m_data(self);
            if (!data.TryGetValue(a_actorId, out T entry)) return;
            self.Return(entry);
            data.Remove(a_actorId);
        }

        [Restores(PAD, "Dispose")]
        public static void Pooled_Dispose<T>(RuntimeDataManager.PooledActorData<T> self) where T : RuntimeDataManager.PooledActorData<T>._Data, new() {
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
            self.ReturnAll();
            self.DisposeInternal();
        }

        [Restores(PAD, "ReturnAll")]
        public static void Pooled_ReturnAll<T>(RuntimeDataManager.PooledActorData<T> self) where T : RuntimeDataManager.PooledActorData<T>._Data, new() {
            Dictionary<int, T> data = RuntimeDataManager.PooledActorData<T>.__f_m_data(self);
            foreach (KeyValuePair<int, T> pair in data) GenericObjectPool<T>.Return(pair.Value);
            data.Clear();
        }

        [Restores(PAD, "GetOrCreate")]
        public static T Pooled_GetOrCreate<T>(RuntimeDataManager.PooledActorData<T> self, int a_actorId, out bool a_isNew) where T : RuntimeDataManager.PooledActorData<T>._Data, new() {
            a_isNew = false;
            Dictionary<int, T> data = RuntimeDataManager.PooledActorData<T>.__f_m_data(self);
            if (data.TryGetValue(a_actorId, out T entry)) return entry;
            entry = GenericObjectPool<T>.Get();
            entry.ActorId = a_actorId;
            data.Add(a_actorId, entry);
            a_isNew = true;
            return entry;
        }

        [Restores(PAD, "Return")]
        public static void Pooled_Return<T>(RuntimeDataManager.PooledActorData<T> self, T a_data) where T : RuntimeDataManager.PooledActorData<T>._Data, new() =>
            GenericObjectPool<T>.Return(a_data);

        // ================================================================ RuntimeDataManager

        [Restores(RDM, ".ctor")]
        public static void RDM_Ctor(RuntimeDataManager self) => self.m_data = new Dictionary<Type, RuntimeDataManager.IData>();

        [Restores(RDM, "AddData")]
        public static void RDM_AddData<T>(RuntimeDataManager self, T a_data) where T : RuntimeDataManager.IData => self.m_data.Add(typeof(T), a_data);

        [Restores(RDM, "TryGetData")]
        public static bool RDM_TryGetData<T>(RuntimeDataManager self, out T a_data) where T : RuntimeDataManager.IData {
            if (!self.m_data.TryGetValue(typeof(T), out RuntimeDataManager.IData data)) {
                a_data = default;
                return false;
            }
            a_data = (T)data;
            return true;
        }

        [Restores(RDM, "DisposeAllData")]
        public static void RDM_DisposeAllData(RuntimeDataManager self) {
            foreach (RuntimeDataManager.IData data in self.m_data.Values) data.Dispose();
            self.m_data.Clear();
        }

        [Restores(RDM, "OnGameExitInternal")]
        public static void RDM_OnGameExitInternal(RuntimeDataManager self) {
            WhatsNewSO.s_seenThisRun.Seen.Clear();
            self.DisposeAllData();
        }

        // Native order: NotificationData, TownInfoRuntimeData, IndustryResourceData, DataViewer.RuntimeData,
        // StatModuleRuntimeData, ActionPositionRuntimeData, RuntimeTraitData, ChatHistory, RecipeCacheRuntimeData,
        // BlockedManageRuntimeData. Only the ones with real lifecycle implementations are registered here; the
        // others remain separate gaps.
        [Restores(RDM, "OnGameStart")]
        public static void RDM_OnGameStart(RuntimeDataManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            WhatsNewSO.s_seenThisRun.Seen.Clear();
            self.AddData(new Core.UI.Visuals.Notifications.NotificationData());
            self.AddData(new Core.TownInfo.TownInfoRuntimeData());
            self.AddData(new Core.Actors.Actions.Scheduling.IndustryResourceData());
            self.AddData(new Core.TownInfo.DataViewer.RuntimeData());
            self.AddData(new Core.RuntimeData.StatModuleRuntimeData());
            self.AddData(new ActionPositionRuntimeData());
            self.AddData(new Core.NPC.Traits.RuntimeTraitData());
            self.AddData(new Core.Networking.Chat.ChatHistory());
            self.AddData(new Core.RuntimeData.RecipeCacheRuntimeData());
            self.AddData(new Core.RuntimeData.BlockedManageRuntimeData());
            if (self.TryGetData(out Core.Zones.ZoneBlockerCache zoneCache)) zoneCache.OnGameStart();
            self.GetOrCreateMPData(out Core.Actors.ActorInfoRuntimeData actorInfo);
            actorInfo.OnGameStart();
        }
    }
}
