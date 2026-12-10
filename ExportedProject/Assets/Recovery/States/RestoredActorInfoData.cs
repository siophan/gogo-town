using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Alerts;
using Core.Debugging;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.TownInfo;
using Core.Utils;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // Second half of the runtime data layer (first half: RestoredRuntimeData.cs).
    //  - RuntimeDataManager.GetOrCreateMPData<T>: "multiplayer" data objects pick a Host or Client flavour of themselves
    //    (T.GetInstance) the first time somebody asks for them, and are then kept like any other IData.
    //  - ActorInfoRuntimeData (+Host/+Client): which action actor each player is using, each player's build drone and the
    //    set of actors whose actions are disabled. The host owns the data and mirrors changes through three
    //    NetworkCallbacks; the client only applies what it receives.
    //  - DataViewer.RuntimeData: per player, per Town Info section UI preferences (filters, sort, search, last selection).
    //  - TownInfoRuntimeData (+SectionData/+ActorData): the lists behind the phone's Town Info app, rebuilt when dirty.
    // Translated from isil-annotated/{RuntimeDataManager*,ActorInfoRuntimeData*,DataViewer_NestedType_RuntimeData,
    // TownInfoRuntimeData,TownInfoRuntimeData_NestedType_SectionData,TownInfoRuntimeData_NestedType_ActorData}.txt.
    public static class RestoredActorInfoData {
        const string RDM = "Core.Managers.Common.RuntimeDataManager";
        const string MPD = "Core.Managers.Common.RuntimeDataManager/MPData`1";
        const string PAD = "Core.Managers.Common.RuntimeDataManager/PooledActorData`1";
        const string AIR = "Core.Actors.ActorInfoRuntimeData";
        const string AIRH = "Core.Actors.ActorInfoRuntimeData/Host";
        const string AIRC = "Core.Actors.ActorInfoRuntimeData/Client";

        // ================================================================ RuntimeDataManager

        [Restores(RDM, "DisposeInternal")]
        public static void RDM_DisposeInternal(RuntimeDataManager self) {
            self.DisposeAllData();
            SingletonManager<RuntimeDataManager>.Instance = null;   // base.DisposeInternal(), inlined natively
        }

        [Restores(RDM, "GetOrCreateMPData")]
        public static bool RDM_GetOrCreateMPData<T>(RuntimeDataManager self, out T a_data) where T : RuntimeDataManager.MPData<T>, new() {
            if (self.TryGetData(out a_data)) return true;
            a_data = Activator.CreateInstance<T>().GetInstance();
            a_data.OnCreated();
            self.AddData(a_data);
            return true;
        }

        [Restores(MPD, ".ctor")]
        public static void MPData_Ctor<T>(RuntimeDataManager.MPData<T> self) where T : RuntimeDataManager.IData { }

        [Restores(PAD, "DisposeInternal")]
        public static void Pooled_DisposeInternal<T>(RuntimeDataManager.PooledActorData<T> self) where T : RuntimeDataManager.PooledActorData<T>._Data, new() { }

        [Restores(PAD, ".cctor")]
        public static void Pooled_Cctor<T>() where T : RuntimeDataManager.PooledActorData<T>._Data, new() =>
            RuntimeDataManager.PooledActorData<T>.__f_s_pooledData() = new Stack<T>();

        [Restores(PAD + "/_Data", ".ctor")]
        public static void PooledData_Ctor<T>(RuntimeDataManager.PooledActorData<T>._Data self) where T : RuntimeDataManager.PooledActorData<T>._Data, new() { }

        // ================================================================ ActorInfoRuntimeData

        [Restores(AIR, ".ctor")]
        public static void AIR_Ctor(ActorInfoRuntimeData self) {
            ActorInfoRuntimeData.__f_m_playerInteractionTargets(self) = new Dictionary<int, int>();
            ActorInfoRuntimeData.__f_m_playerBuildDrones(self) = new Dictionary<int, int>();
            ActorInfoRuntimeData.__f_m_disabledActions(self) = new HashSet<int>();
            ActorInfoRuntimeData.__f_OnPlayerInteractionChanged(self) = new NetworkCallback<int, int, bool>(
                NetworkMessage.MessageType.ACTORINFO_PLAYER_INTERACTION_CHANGED, NetworkSerializers.Int, NetworkSerializers.Int, NetworkSerializers.Bool);
            ActorInfoRuntimeData.__f_OnActionsStateChanged(self) = new NetworkCallback<int, bool>(
                NetworkMessage.MessageType.ACTORINFO_ACTIONS_STATE, NetworkSerializers.Int, NetworkSerializers.Bool, false);
            self.OnDroneInfoChanged = new NetworkCallback<int, int>(
                NetworkMessage.MessageType.ACTORINFO_DRONE, NetworkSerializers.Int, NetworkSerializers.Int, false);
        }

        [Restores(AIR, "GetInstance")]
        public static ActorInfoRuntimeData AIR_GetInstance(ActorInfoRuntimeData self) {
            if (NetworkState.IsOnlineCoopClient) return new ActorInfoRuntimeData.Client();
            return new ActorInfoRuntimeData.Host();
        }

        [Restores(AIR, "OnCreated")]
        public static void AIR_OnCreated(ActorInfoRuntimeData self) => self.RegisterEventListeners();

        [Restores(AIR, "Dispose")]
        public static void AIR_Dispose(ActorInfoRuntimeData self) {
            self.DeRegisterEventListeners();
            ActorInfoRuntimeData.__f_m_playerInteractionTargets(self).Clear();
            ActorInfoRuntimeData.__f_m_disabledActions(self).Clear();
        }

        [Restores(AIR, "OnGameStart")]
        public static void AIR_OnGameStart(ActorInfoRuntimeData self) { }

        [Restores(AIR, "RegisterEventListeners")]
        public static void AIR_RegisterEventListeners(ActorInfoRuntimeData self) { }

        [Restores(AIR, "DeRegisterEventListeners")]
        public static void AIR_DeRegisterEventListeners(ActorInfoRuntimeData self) { }

        [Restores(AIR, "RegisterDrone")]
        public static void AIR_RegisterDrone(ActorInfoRuntimeData self, int a_playerId, int a_droneId) {
            ActorInfoRuntimeData.__f_m_playerBuildDrones(self)[a_playerId] = a_droneId;
            self.OnDroneInfoChanged?.Invoke(a_playerId, a_droneId);
        }

        [Restores(AIR, "DroneDismissed")]
        public static void AIR_DroneDismissed(ActorInfoRuntimeData self, int a_droneId) {
            int playerId = 0;
            foreach (KeyValuePair<int, int> pair in ActorInfoRuntimeData.__f_m_playerBuildDrones(self)) {
                if (pair.Value != a_droneId) continue;
                playerId = pair.Key;
                break;
            }
            if (playerId <= 0) return;
            ActorInfoRuntimeData.__f_m_playerBuildDrones(self)[playerId] = 0;
            self.OnDroneInfoChanged?.Invoke(playerId, 0);
        }

        [Restores(AIR, "TryRemoveDrone")]
        public static void AIR_TryRemoveDrone(ActorInfoRuntimeData self, int a_playerId) {
            if (!ActorInfoRuntimeData.__f_m_playerBuildDrones(self).TryGetValue(a_playerId, out int droneId)) return;
            SingletonManager<ActorManager>.Instance.DestroyActor(droneId, false);
            ActorInfoRuntimeData.__f_m_playerBuildDrones(self)[a_playerId] = 0;
            self.OnDroneInfoChanged?.Invoke(a_playerId, 0);
        }

        [Restores(AIR, "GetDroneOwner")]
        public static int AIR_GetDroneOwner(ActorInfoRuntimeData self, int a_droneId, int a_fallbackId) {
            foreach (KeyValuePair<int, int> pair in ActorInfoRuntimeData.__f_m_playerBuildDrones(self))
                if (pair.Value == a_droneId) return pair.Key;
            return a_fallbackId;
        }

        [Restores(AIR, "AddActiveActor")]
        public static void AIR_AddActiveActor(ActorInfoRuntimeData self, int a_actionActorId, int a_actorId) {
            if (a_actorId < 1 || a_actorId > 4) return;   // players only
            ActorInfoRuntimeData.__f_m_playerInteractionTargets(self)[a_actorId] = a_actionActorId;
            if (!NetworkState.IsHostMachine) return;
            ActorInfoRuntimeData.__f_OnPlayerInteractionChanged(self)?.Invoke(a_actionActorId, a_actorId, true);
        }

        [Restores(AIR, "RemoveActiveActor")]
        public static void AIR_RemoveActiveActor(ActorInfoRuntimeData self, int a_actionActorId, int a_actorId) {
            if (a_actorId < 1 || a_actorId > 4) return;
            ActorInfoRuntimeData.__f_m_playerInteractionTargets(self)[a_actorId] = -1;
            if (!NetworkState.IsHostMachine) return;
            ActorInfoRuntimeData.__f_OnPlayerInteractionChanged(self)?.Invoke(a_actionActorId, a_actorId, false);
        }

        [Restores(AIR, "IsInUseByPlayer", IsStatic = false)]
        public static bool AIR_IsInUseByPlayer(ActorInfoRuntimeData self, int a_targetId) {
            foreach (int target in ActorInfoRuntimeData.__f_m_playerInteractionTargets(self).Values)
                if (target == a_targetId) return true;
            return false;
        }

        [Restores(AIR, "IsInUseByPlayer", IsStatic = true)]
        public static bool AIR_IsInUseByPlayer_Static(int a_targetId, int a_playerIdToIgnore) {
            int root = Actor.GetRootActor(a_targetId);
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ActorInfoRuntimeData data);
            foreach (KeyValuePair<int, int> pair in ActorInfoRuntimeData.__f_m_playerInteractionTargets(data)) {
                if (pair.Key == a_playerIdToIgnore) continue;
                if (Actor.GetRootActor(pair.Value) == root) return true;
            }
            foreach (int playerActorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                ActionMapModule.Component actionMapC = ActionMapModule.Component.Components.Get(playerActorId);
                ActionMapModule.Component.ActionMapInfo activeInfo = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC);
                if (activeInfo.Map == null) continue;
                if (Actor.GetRootActor(activeInfo.Provider) == root) return true;
            }
            return false;
        }

        [Restores(AIR, "SetDisabledState")]
        public static void AIR_SetDisabledState(ActorInfoRuntimeData self, int a_actorId, bool a_isDisabled) {
            if (a_isDisabled) ActorInfoRuntimeData.__f_m_disabledActions(self).Add(a_actorId);
            else ActorInfoRuntimeData.__f_m_disabledActions(self).Remove(a_actorId);
            if (!NetworkState.IsHostMachine) return;
            ActorInfoRuntimeData.__f_OnActionsStateChanged(self)?.Invoke(a_actorId, a_isDisabled);
        }

        [Restores(AIR, "AreActionsDisabled")]
        public static bool AIR_AreActionsDisabled(ActorInfoRuntimeData self, int a_actorId) => ActorInfoRuntimeData.__f_m_disabledActions(self).Contains(a_actorId);

        [Restores(AIR, "WriteHostData")]
        public static void AIR_WriteHostData(ActorInfoRuntimeData self, SerializerNetworkWrite a_writer) {
            a_writer.AddIntIntDictionary(0, ref ActorInfoRuntimeData.__f_m_playerInteractionTargets(self), new Dictionary<int, int>());
            a_writer.AddIntIntDictionary(0, ref ActorInfoRuntimeData.__f_m_playerBuildDrones(self), new Dictionary<int, int>());
            a_writer.AddHashSet(0, ref ActorInfoRuntimeData.__f_m_disabledActions(self), new HashSet<int>());
        }

        [Restores(AIR, "ReadHostData")]
        public static void AIR_ReadHostData(ActorInfoRuntimeData self, SerializerNetworkRead a_reader) {
            // the same message for all three collections, as in the native code
            if (ActorInfoRuntimeData.__f_m_playerInteractionTargets(self).Count > 0)
                Log.Error((object)"#ActorInfo# We already have m_playerInteractionTarget data!!!", (UnityEngine.Object)null);
            if (ActorInfoRuntimeData.__f_m_playerBuildDrones(self).Count > 0)
                Log.Error((object)"#ActorInfo# We already have m_playerInteractionTarget data!!!", (UnityEngine.Object)null);
            if (ActorInfoRuntimeData.__f_m_disabledActions(self).Count > 0)
                Log.Error((object)"#ActorInfo# We already have m_playerInteractionTarget data!!!", (UnityEngine.Object)null);
            a_reader.AddIntIntDictionary(0, ref ActorInfoRuntimeData.__f_m_playerInteractionTargets(self), new Dictionary<int, int>());
            a_reader.AddIntIntDictionary(0, ref ActorInfoRuntimeData.__f_m_playerBuildDrones(self), new Dictionary<int, int>());
            a_reader.AddHashSet(0, ref ActorInfoRuntimeData.__f_m_disabledActions(self), new HashSet<int>());
        }

        // ---------------------------------------------------------------- ActorInfoRuntimeData.Host

        [Restores(AIRH, ".ctor")]
        public static void Host_Ctor(ActorInfoRuntimeData.Host self) { }   // base constructor only

        [Restores(AIRH, "OnGameStart")]
        public static void Host_OnGameStart(ActorInfoRuntimeData.Host self) => self.CollateCurrent();

        [Restores(AIRH, "RegisterEventListeners")]
        public static void Host_RegisterEventListeners(ActorInfoRuntimeData.Host self) =>
            SingletonManager<PlayerManager>.Instance.OnPlayerLeft.AddListener(new Action<int>(self.EVENT_OnPlayerLeft));

        [Restores(AIRH, "DeRegisterEventListeners")]
        public static void Host_DeRegisterEventListeners(ActorInfoRuntimeData.Host self) =>
            SingletonManager<PlayerManager>.Instance.OnPlayerLeft.RemoveListener(new Action<int>(self.EVENT_OnPlayerLeft));

        [Restores(AIRH, "EVENT_OnPlayerLeft")]
        public static void Host_EVENT_OnPlayerLeft(ActorInfoRuntimeData.Host self, int a_obj) {
            ActorInfoRuntimeData.__f_m_playerInteractionTargets(self).Remove(a_obj);
            self.TryRemoveDrone(a_obj);   // inlined natively
        }

        // Rebuilds the host's tables from the action components that already exist (a loaded game).
        [Restores(AIRH, "CollateCurrent")]
        public static void Host_CollateCurrent(ActorInfoRuntimeData.Host self) {
            foreach (KeyValuePair<int, ActionsModule.Component> pair in ActionsModule.Component.Components.Actors) {
                if (pair.Value.Disabled) ActorInfoRuntimeData.__f_m_disabledActions(self).Add(pair.Key);
                HashSet<int> activeActors = pair.Value.CurrentActiveActors;
                if (activeActors == null) continue;
                foreach (int actorId in activeActors) {
                    if (actorId < 1 || actorId > 4) continue;   // players only
                    if (ActorInfoRuntimeData.__f_m_playerInteractionTargets(self).TryGetValue(actorId, out int current) && current > 0)
                        Log.Error((object)string.Format("#ActorInfo# Player already registered as interacting with {0}", current), (UnityEngine.Object)null);
                    ActorInfoRuntimeData.__f_m_playerInteractionTargets(self)[actorId] = pair.Key;
                }
            }
        }

        // ---------------------------------------------------------------- ActorInfoRuntimeData.Client

        [Restores(AIRC, ".ctor")]
        public static void Client_Ctor(ActorInfoRuntimeData.Client self) { }   // base constructor only

        [Restores(AIRC, "RegisterEventListeners")]
        public static void Client_RegisterEventListeners(ActorInfoRuntimeData.Client self) {
            ActorInfoRuntimeData.__f_OnPlayerInteractionChanged(self).AddListener(new Action<int, int, bool>(self.EVENT_OnPlayerInteractionChanged));
            ActorInfoRuntimeData.__f_OnActionsStateChanged(self).AddListener(new Action<int, bool>(self.EVENT_OnActionStateChanged));
            self.OnDroneInfoChanged.AddListener(new Action<int, int>(self.EVENT_OnDroneInfoChanged));
        }

        [Restores(AIRC, "DeRegisterEventListeners")]
        public static void Client_DeRegisterEventListeners(ActorInfoRuntimeData.Client self) {
            ActorInfoRuntimeData.__f_OnPlayerInteractionChanged(self).RemoveListener(new Action<int, int, bool>(self.EVENT_OnPlayerInteractionChanged));
            ActorInfoRuntimeData.__f_OnActionsStateChanged(self).RemoveListener(new Action<int, bool>(self.EVENT_OnActionStateChanged));
            self.OnDroneInfoChanged.RemoveListener(new Action<int, int>(self.EVENT_OnDroneInfoChanged));
        }

        [Restores(AIRC, "EVENT_OnActionStateChanged")]
        public static void Client_EVENT_OnActionStateChanged(ActorInfoRuntimeData.Client self, int a_actorId, bool a_isDisabled) =>
            self.SetDisabledState(a_actorId, a_isDisabled);

        [Restores(AIRC, "EVENT_OnPlayerInteractionChanged")]
        public static void Client_EVENT_OnPlayerInteractionChanged(ActorInfoRuntimeData.Client self, int a_actionActorId, int a_playerId, bool a_isAdd) {
            if (a_isAdd) self.AddActiveActor(a_actionActorId, a_playerId);
            else self.RemoveActiveActor(a_actionActorId, a_playerId);
        }

        [Restores(AIRC, "EVENT_OnDroneInfoChanged")]
        public static void Client_EVENT_OnDroneInfoChanged(ActorInfoRuntimeData.Client self, int a_actorId, int a_droneId) =>
            ActorInfoRuntimeData.__f_m_playerBuildDrones(self)[a_actorId] = a_droneId;
    }

    public static class RestoredActorInfoDataTownInfo {
        const string DVR = "Core.TownInfo.DataViewer/RuntimeData";
        const string TIR = "Core.TownInfo.TownInfoRuntimeData";
        const string SD = "Core.TownInfo.TownInfoRuntimeData/SectionData";
        const string AD = "Core.TownInfo.TownInfoRuntimeData/ActorData";

        // ================================================================ DataViewer.RuntimeData

        [Restores(DVR, "Dispose")]
        public static void DVR_Dispose(DataViewer.RuntimeData self) => self.Data.Clear();

        // Makes sure the player / section entry exists (the same two TryAdd calls open every Save* method).
        static void EnsurePreferences(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section) {
            self.Data.TryAdd(a_playerId, new Dictionary<TownInfoRuntimeData.ESection, DataViewer.RuntimeData.SectionPreferences>());
            self.Data[a_playerId].TryAdd(a_section, new DataViewer.RuntimeData.SectionPreferences());
        }

        [Restores(DVR, "LoadSavedFilters")]
        public static void DVR_LoadSavedFilters(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section,
                List<TownInfoFilters.ISectionFilter> a_filterRules, ref List<TownInfoFilters.ISectionFilter> a_activeFilters) {
            a_activeFilters.Clear();
            if (!self.Data.TryGetValue(a_playerId, out Dictionary<TownInfoRuntimeData.ESection, DataViewer.RuntimeData.SectionPreferences> sections)) return;
            if (!sections.TryGetValue(a_section, out DataViewer.RuntimeData.SectionPreferences preferences)) return;
            foreach (int index in preferences.ActiveFilterIndexes) a_activeFilters.Add(a_filterRules[index]);
        }

        [Restores(DVR, "SaveActiveFilters")]
        public static void DVR_SaveActiveFilters(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section,
                List<TownInfoFilters.ISectionFilter> a_filterRules, List<TownInfoFilters.ISectionFilter> a_activeFilters) {
            EnsurePreferences(self, a_playerId, a_section);
            self.Data[a_playerId][a_section].ActiveFilterIndexes.Clear();
            foreach (TownInfoFilters.ISectionFilter filter in a_activeFilters) {
                int index = a_filterRules.IndexOf(filter);
                if (index == -1) continue;
                self.Data[a_playerId][a_section].ActiveFilterIndexes.AddUnique(index);
            }
        }

        [Restores(DVR, "LoadSavedSort")]
        public static void DVR_LoadSavedSort(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section,
                List<TownInfoSorting.ISectionSort> a_sortRules, ref TownInfoSorting.ISectionSort a_activeSort) {
            a_activeSort = a_sortRules[0];
            if (!self.Data.TryGetValue(a_playerId, out Dictionary<TownInfoRuntimeData.ESection, DataViewer.RuntimeData.SectionPreferences> sections)) return;
            if (!sections.TryGetValue(a_section, out DataViewer.RuntimeData.SectionPreferences preferences)) return;
            a_activeSort = a_sortRules[preferences.SortIndex];
        }

        [Restores(DVR, "SaveActiveSort")]
        public static void DVR_SaveActiveSort(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section,
                List<TownInfoSorting.ISectionSort> a_sortRules, TownInfoSorting.ISectionSort a_activeSort) {
            EnsurePreferences(self, a_playerId, a_section);
            int index = a_sortRules.IndexOf(a_activeSort);
            if (index == -1) return;
            self.Data[a_playerId][a_section].SortIndex = index;
        }

        [Restores(DVR, "SaveActiveSearch")]
        public static void DVR_SaveActiveSearch(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section, string a_searchValue) {
            EnsurePreferences(self, a_playerId, a_section);
            self.Data[a_playerId][a_section].Search = a_searchValue;
        }

        [Restores(DVR, "LoadSavedSearch")]
        public static void DVR_LoadSavedSearch(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section, ref string a_searchValue) {
            a_searchValue = "";
            if (!self.Data.TryGetValue(a_playerId, out Dictionary<TownInfoRuntimeData.ESection, DataViewer.RuntimeData.SectionPreferences> sections)) return;
            if (!sections.TryGetValue(a_section, out DataViewer.RuntimeData.SectionPreferences preferences)) return;
            a_searchValue = preferences.Search;
        }

        [Restores(DVR, "SaveSectionData")]
        public static void DVR_SaveSectionData(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section, TownInfoRuntimeData.SectionData a_data) {
            EnsurePreferences(self, a_playerId, a_section);
            self.Data[a_playerId][a_section].PrevData = a_data;
        }

        [Restores(DVR, "LoadSectionData")]
        public static TownInfoRuntimeData.SectionData DVR_LoadSectionData(DataViewer.RuntimeData self, int a_playerId, TownInfoRuntimeData.ESection a_section) {
            if (!self.Data.TryGetValue(a_playerId, out Dictionary<TownInfoRuntimeData.ESection, DataViewer.RuntimeData.SectionPreferences> sections)) return null;
            if (!sections.TryGetValue(a_section, out DataViewer.RuntimeData.SectionPreferences preferences)) return null;
            return preferences.PrevData;
        }

        // ================================================================ TownInfoRuntimeData

        [Restores(TIR, ".cctor")]
        public static void TIR_Cctor() => TownInfoRuntimeData.__f_s_activeDataViewers() = new List<DataViewer>();

        [Restores(TIR, ".ctor")]
        public static void TIR_Ctor(TownInfoRuntimeData self) {
            TownInfoRuntimeData.__f_m_dirty(self) = true;
            TownInfoRuntimeData.__f_m_townieData(self) = new List<TownInfoRuntimeData.TownieData>();
            TownInfoRuntimeData.__f_m_fitoutData(self) = new List<TownInfoRuntimeData.FitoutData>();
            TownInfoRuntimeData.__f_m_itemData(self) = new List<TownInfoRuntimeData.ItemData>();
            TownInfoRuntimeData.__f_m_industryData(self) = new List<TownInfoRuntimeData.IndustryData>();
            TownInfoRuntimeData.__f_m_servicesData(self) = new List<TownInfoRuntimeData.ServicesData>();
            TownInfoRuntimeData.__f_m_houseData(self) = new List<TownInfoRuntimeData.HouseData>();
            TownInfoRuntimeData.__f_m_stallData(self) = new List<TownInfoRuntimeData.StallData>();
        }

        [Restores(TIR, "GetDataViewer")]
        public static DataViewer TIR_GetDataViewer() {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out TownInfoRuntimeData data))
                throw new Exception("Unable to find TownInfoRuntimeData");
            DataViewer viewer = new DataViewer(data);
            TownInfoRuntimeData.__f_s_activeDataViewers().Add(viewer);
            return viewer;
        }

        [Restores(TIR, "ReturnDataViewer")]
        public static void TIR_ReturnDataViewer(DataViewer a_viewer) {
            a_viewer.StopWatchingAll();
            TownInfoRuntimeData.__f_s_activeDataViewers().Remove(a_viewer);
        }

        [Restores(TIR, "PopulateViewer")]
        public static void TIR_PopulateViewer(TownInfoRuntimeData self, TownInfoRuntimeData.ESection a_section, ref List<TownInfoRuntimeData.SectionData> a_list) {
            switch (a_section) {
                case TownInfoRuntimeData.ESection.Townies: a_list.AddRange(TownInfoRuntimeData.__f_m_townieData(self)); break;
                case TownInfoRuntimeData.ESection.Items: a_list.AddRange(TownInfoRuntimeData.__f_m_itemData(self)); break;
                case TownInfoRuntimeData.ESection.Fitouts: a_list.AddRange(TownInfoRuntimeData.__f_m_fitoutData(self)); break;
                case TownInfoRuntimeData.ESection.Industry: a_list.AddRange(TownInfoRuntimeData.__f_m_industryData(self)); break;
                case TownInfoRuntimeData.ESection.Services: a_list.AddRange(TownInfoRuntimeData.__f_m_servicesData(self)); break;
                case TownInfoRuntimeData.ESection.Houses: a_list.AddRange(TownInfoRuntimeData.__f_m_houseData(self)); break;
                case TownInfoRuntimeData.ESection.Stalls: a_list.AddRange(TownInfoRuntimeData.__f_m_stallData(self)); break;
                default: throw new ArgumentOutOfRangeException("a_section", a_section, null);
            }
        }

        [Restores(TIR, "Refresh")]
        public static void TIR_Refresh(TownInfoRuntimeData self, TownInfoRuntimeData.ESection a_section) {
            switch (a_section) {
                case TownInfoRuntimeData.ESection.Townies:
                    TownInfoRuntimeData.__f_m_townieData(self).Clear();
                    TownInfoRuntimeData.TownieData.Build(ref TownInfoRuntimeData.__f_m_townieData(self));
                    break;
                case TownInfoRuntimeData.ESection.Items:
                    TownInfoRuntimeData.__f_m_itemData(self).Clear();
                    TownInfoRuntimeData.ItemData.Build(ref TownInfoRuntimeData.__f_m_itemData(self));
                    break;
                case TownInfoRuntimeData.ESection.Fitouts:
                    TownInfoRuntimeData.__f_m_fitoutData(self).Clear();
                    TownInfoRuntimeData.FitoutData.Build(ref TownInfoRuntimeData.__f_m_fitoutData(self));
                    break;
                case TownInfoRuntimeData.ESection.Industry:
                    TownInfoRuntimeData.__f_m_industryData(self).Clear();
                    TownInfoRuntimeData.IndustryData.Build(ref TownInfoRuntimeData.__f_m_industryData(self));
                    break;
                case TownInfoRuntimeData.ESection.Services:
                    TownInfoRuntimeData.__f_m_servicesData(self).Clear();
                    TownInfoRuntimeData.ServicesData.Build(ref TownInfoRuntimeData.__f_m_servicesData(self));
                    break;
                case TownInfoRuntimeData.ESection.Houses:
                    TownInfoRuntimeData.__f_m_houseData(self).Clear();
                    TownInfoRuntimeData.HouseData.Build(ref TownInfoRuntimeData.__f_m_houseData(self));
                    break;
                case TownInfoRuntimeData.ESection.Stalls:
                    TownInfoRuntimeData.__f_m_stallData(self).Clear();
                    TownInfoRuntimeData.StallData.Build(ref TownInfoRuntimeData.__f_m_stallData(self));
                    break;
                default: throw new ArgumentOutOfRangeException("a_section", a_section, null);
            }
        }

        [Restores(TIR, "TryRefresh")]
        public static void TIR_TryRefresh(TownInfoRuntimeData self) {
            if (!TownInfoRuntimeData.__f_m_dirty(self)) return;
            TownInfoRuntimeData.__f_m_townieData(self).Clear();
            TownInfoRuntimeData.TownieData.Build(ref TownInfoRuntimeData.__f_m_townieData(self));
            TownInfoRuntimeData.__f_m_itemData(self).Clear();
            TownInfoRuntimeData.ItemData.Build(ref TownInfoRuntimeData.__f_m_itemData(self));
            TownInfoRuntimeData.__f_m_fitoutData(self).Clear();
            TownInfoRuntimeData.FitoutData.Build(ref TownInfoRuntimeData.__f_m_fitoutData(self));
            TownInfoRuntimeData.__f_m_industryData(self).Clear();
            TownInfoRuntimeData.IndustryData.Build(ref TownInfoRuntimeData.__f_m_industryData(self));
            TownInfoRuntimeData.__f_m_servicesData(self).Clear();
            TownInfoRuntimeData.ServicesData.Build(ref TownInfoRuntimeData.__f_m_servicesData(self));
            TownInfoRuntimeData.__f_m_houseData(self).Clear();
            TownInfoRuntimeData.HouseData.Build(ref TownInfoRuntimeData.__f_m_houseData(self));
            TownInfoRuntimeData.__f_m_stallData(self).Clear();
            TownInfoRuntimeData.StallData.Build(ref TownInfoRuntimeData.__f_m_stallData(self));
            TownInfoRuntimeData.__f_m_dirty(self) = false;
        }

        [Restores(TIR, "Dispose")]
        public static void TIR_Dispose(TownInfoRuntimeData self) => TownInfoRuntimeData.__f_m_townieData(self).Clear();   // only this list, as in the native code

        // ================================================================ TownInfoRuntimeData.SectionData

        [Restores(SD, ".ctor")]
        public static void SD_Ctor(TownInfoRuntimeData.SectionData self) {
            TownInfoRuntimeData.SectionData.__f_m_alertHandle(self) = -1;
            TownInfoRuntimeData.SectionData.__f_m_watchers(self) = new HashSet<int>();
            TownInfoRuntimeData.SectionData.__f_m_alertActors(self) = new HashSet<int>();
            self.OnDataUpdated = new Callback();
        }

        [Restores(SD, "StartWatching")]
        public static void SD_StartWatching(TownInfoRuntimeData.SectionData self, int a_playerId) {
            int watchers = TownInfoRuntimeData.SectionData.__f_m_watchers(self).Count;
            if (!TownInfoRuntimeData.SectionData.__f_m_watchers(self).Add(a_playerId) || watchers != 0) return;
            self.SubscribeToAlerts();
            self.OnStartWatching();
        }

        [Restores(SD, "SubscribeToAlerts")]
        public static void SD_SubscribeToAlerts(TownInfoRuntimeData.SectionData self) {
            if (TownInfoRuntimeData.SectionData.__f_m_subscribed(self)) return;
            TownInfoRuntimeData.SectionData.__f_m_alertActors(self).Clear();
            self.GetRelevantActors(ref TownInfoRuntimeData.SectionData.__f_m_alertActors(self));
            if (TownInfoRuntimeData.SectionData.__f_m_alertActors(self).Count > 0) {
                foreach (int actorId in TownInfoRuntimeData.SectionData.__f_m_alertActors(self))
                    SingletonManager<AlertManager>.Instance.Subscribe(actorId, ref TownInfoRuntimeData.SectionData.__f_m_alertHandle(self));
                SingletonManager<AlertManager>.Instance.OnAlertStateChange.AddListener(
                    new Action<int, IAlertDef, AlertManager.EAlertState, AlertManager.EAlertState>(self.EVENT_OnAlertStateChange));
            }
            self.HasActiveAlert = self.CalculateActiveAlerts();
            TownInfoRuntimeData.SectionData.__f_m_subscribed(self) = true;
        }

        [Restores(SD, "OnStartWatching")]
        public static void SD_OnStartWatching(TownInfoRuntimeData.SectionData self) { }

        [Restores(SD, "StopWatching")]
        public static void SD_StopWatching(TownInfoRuntimeData.SectionData self, int a_playerId) {
            TownInfoRuntimeData.SectionData.__f_m_watchers(self).Remove(a_playerId);
            if (TownInfoRuntimeData.SectionData.__f_m_watchers(self).Count != 0) return;
            self.UnsubscribeFromAlerts();
            self.OnStopWatching();
        }

        [Restores(SD, "UnsubscribeFromAlerts")]
        public static void SD_UnsubscribeFromAlerts(TownInfoRuntimeData.SectionData self) {
            if (TownInfoRuntimeData.SectionData.__f_m_alertActors(self).Count > 0) {
                TownInfoRuntimeData.SectionData.__f_m_alertActors(self).Clear();
                if (TownInfoRuntimeData.SectionData.__f_m_alertHandle(self) != -1) SingletonManager<AlertManager>.Instance.UnsubscribeHandle(TownInfoRuntimeData.SectionData.__f_m_alertHandle(self));
                SingletonManager<AlertManager>.Instance.OnAlertStateChange.RemoveListener(
                    new Action<int, IAlertDef, AlertManager.EAlertState, AlertManager.EAlertState>(self.EVENT_OnAlertStateChange));
            }
            TownInfoRuntimeData.SectionData.__f_m_subscribed(self) = false;
        }

        [Restores(SD, "OnStopWatching")]
        public static void SD_OnStopWatching(TownInfoRuntimeData.SectionData self) { }

        [Restores(SD, "EVENT_OnAlertStateChange")]
        public static void SD_EVENT_OnAlertStateChange(TownInfoRuntimeData.SectionData self, int a_actorId, IAlertDef a_def,
                AlertManager.EAlertState a_oldState, AlertManager.EAlertState a_newState) {
            if (!TownInfoRuntimeData.SectionData.__f_m_alertActors(self).Contains(a_actorId)) return;
            bool hadAlert = self.HasActiveAlert;
            self.HasActiveAlert = self.CalculateActiveAlerts();
            if (hadAlert == self.HasActiveAlert) return;
            self.OnDataUpdated?.Invoke();
            self.OnAlertStateChangeInternal();
        }

        [Restores(SD, "OnAlertStateChangeInternal")]
        public static void SD_OnAlertStateChangeInternal(TownInfoRuntimeData.SectionData self) { }

        [Restores(SD, "CalculateActiveAlerts")]
        public static bool SD_CalculateActiveAlerts(TownInfoRuntimeData.SectionData self) {
            if (!TownInfoRuntimeData.SectionData.__f_m_subscribed(self)) return false;
            foreach (int actorId in TownInfoRuntimeData.SectionData.__f_m_alertActors(self))
                if (AlertManager.HasActiveAlert(actorId)) return true;
            return false;
        }

        [Restores(SD, "ForceCheckAlerts")]
        public static bool SD_ForceCheckAlerts(TownInfoRuntimeData.SectionData self) {
            if (TownInfoRuntimeData.SectionData.__f_m_subscribed(self)) return self.CalculateActiveAlerts();
            self.SubscribeToAlerts();
            bool result = self.CalculateActiveAlerts();
            self.UnsubscribeFromAlerts();
            return result;
        }

        // ================================================================ TownInfoRuntimeData.ActorData

        [Restores(AD, ".ctor")]
        public static void AD_Ctor(TownInfoRuntimeData.ActorData self) { }   // base constructor only

        [Restores(AD, "get_Icon")]
        public static AssetReferenceSprite AD_get_Icon(TownInfoRuntimeData.ActorData self) => IconModule.GetIconOrElse(self.Id, null);

        [Restores(AD, "get_DisplayName")]
        public static LocalizedString AD_get_DisplayName(TownInfoRuntimeData.ActorData self) => ActorUtils.GetActorName(self.Id, true);

        [Restores(AD, "GetRelevantActors")]
        public static void AD_GetRelevantActors(TownInfoRuntimeData.ActorData self, ref HashSet<int> a_actorIds) => a_actorIds.Add(self.Id);

        [Restores(AD, "DataEquals")]
        public static bool AD_DataEquals(TownInfoRuntimeData.ActorData self, TownInfoRuntimeData.SectionData a_data) =>
            a_data is TownInfoRuntimeData.ActorData other && other.Id == self.Id;
    }
}
