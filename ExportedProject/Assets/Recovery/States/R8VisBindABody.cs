using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.NPC;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Pass 8 (visbindA): BodyModBind - NPC body mods driven by stink, cleaning, stats and timed body-mod events
    // (0x180af2fd0..0x180af4900).
    public static class R8VisBindABody {
        const string T = "Core.Visuals.Types.Components.BodyModBind";

        [Restores(T, ".ctor")]
        public static void Body_Ctor(BodyModBind self) {
            self.m_activeTimedMods = new List<NPCBodyModSO>();
            self.m_subscribedStinkId = -1;
            self.m_subscribedStatId = -1;
            self.m_subscribedBodyModId = -1;
            self.m_managedObjects = new Dictionary<NPCBodyModSO, GenericPooling.PoolObject>();
        }

        [Restores(T, "OnSetBindsInternal")]
        public static void Body_OnSetBindsInternal(BodyModBind self, bool a_isFreshlyCreated) {
            self.m_activeMods = new bool[self.m_supportedMods.Length];
            self.m_subscribedStinkId = self.AddListener<StinkReceiverModule.Component>(new EventDelegate(self.EVENT_OnStinkChanged));
            if (self.m_subscribedStinkId != -1) self.EVENT_OnStinkChanged(self.m_subscribedStinkId);
            if (StatModule.Component.Components.TryGetInChildren(self.m_actorId, out StatModule.Component _, out int statActorId)) {
                self.m_subscribedStatId = statActorId;
                ComponentManager.Instance.Events.AddEventListener<StatModule.Component>(self.m_subscribedStatId, new EventDelegate(self.OnStatChanged));
                self.OnStatChanged(statActorId);
            }
            self.m_subscribedBodyModId = self.AddListener<BodyModModule.Component>(new EventDelegate(self.EVENT_OnBodyModChanged));
            if (self.m_subscribedBodyModId != -1) self.EVENT_OnBodyModChanged(self.m_subscribedBodyModId);
        }

        [Restores(T, "OnClearBindsInternal")]
        public static void Body_OnClearBindsInternal(BodyModBind self) {
            if (self.m_subscribedStinkId != -1) {
                self.RemoveListener<StinkReceiverModule.Component>(self.m_subscribedStinkId, new EventDelegate(self.EVENT_OnStinkChanged));
                self.m_subscribedStinkId = -1;
            }
            if (self.m_subscribedBodyModId > 0) {
                self.RemoveListener<BodyModModule.Component>(self.m_subscribedBodyModId, new EventDelegate(self.EVENT_OnBodyModChanged));
                self.m_subscribedBodyModId = -1;
                self.ClearTimedMods(true);
            }
            if (self.m_subscribedStatId != -1) {
                ComponentManager.Instance.Events.RemoveEventListener<StatModule.Component>(self.m_subscribedStatId, new EventDelegate(self.OnStatChanged));
                self.m_subscribedStatId = -1;
            }
            for (int i = 0; i < self.m_supportedMods.Length; i++) {
                self.m_supportedMods[i].Clear(self, self.m_activeMods[i], self.m_actorVisualRef);
                self.m_activeMods[i] = false;
            }
            foreach (GenericPooling.PoolObject poolObject in self.m_managedObjects.Values) {
                if (poolObject != null) poolObject.ReturnToPool(true);
            }
            self.m_managedObjects.Clear();
        }

        [Restores(T, "HasManagedObject")]
        public static bool Body_HasManagedObject(BodyModBind self, NPCBodyModSO a_bodyModSOOrigin) =>
            self.m_managedObjects.TryGetValue(a_bodyModSOOrigin, out GenericPooling.PoolObject poolObject) && poolObject != null;

        [Restores(T, "SetManagedObject")]
        public static void Body_SetManagedObject(BodyModBind self, NPCBodyModSO a_bodyModSOOrigin, GenericPooling.PoolObject a_poolObj) {
            if (self.m_managedObjects.ContainsKey(a_bodyModSOOrigin)) self.m_managedObjects[a_bodyModSOOrigin] = a_poolObj;
            else self.m_managedObjects.Add(a_bodyModSOOrigin, a_poolObj);
        }

        [Restores(T, "RemoveManagedObject")]
        public static void Body_RemoveManagedObject(BodyModBind self, NPCBodyModSO a_bodyModSOOrigin, bool a_immediate) {
            if (!self.m_managedObjects.TryGetValue(a_bodyModSOOrigin, out GenericPooling.PoolObject poolObject) || poolObject == null) return;
            poolObject.ReturnToPool(a_immediate);
            self.m_managedObjects[a_bodyModSOOrigin] = null;
        }

        // Timed mods follow BodyModModule.ActiveMods: mods no longer listed are removed, new ones applied
        // (mods that a stat already manages are left alone).
        [Restores(T, "EVENT_OnBodyModChanged")]
        public static void Body_EVENT_OnBodyModChanged(BodyModBind self, int a_actorId) {
            BodyModModule.Component bodyModC = BodyModModule.Component.Components.Get(a_actorId);
            Dictionary<NPCBodyModSO, float> activeMods = bodyModC.ActiveMods;
            if (activeMods == null || activeMods.Count <= 0) {
                self.ClearTimedMods(false);
                return;
            }
            using (ThreadSafeListPool<NPCBodyModSO>.Get(out List<NPCBodyModSO> mods)) {
                mods.AddRange(activeMods.Keys);
                for (int i = self.m_activeTimedMods.Count - 1; i >= 0; i--) {
                    NPCBodyModSO mod = self.m_activeTimedMods[i];
                    if (mods.Contains(mod)) continue;
                    if (!self.IsStatManaged(mod)) mod.RemoveBodyMod(self, self.m_actorVisualRef, false);
                    self.m_activeTimedMods.RemoveAt(i);
                }
                foreach (NPCBodyModSO mod in mods) {
                    if (self.m_activeTimedMods.Contains(mod)) continue;
                    if (self.IsStatManaged(mod)) continue;
                    self.m_activeTimedMods.Add(mod);
                    mod.ApplyBodyMod(self, self.m_actorVisualRef);
                }
            }
        }

        [Restores(T, "IsStatManaged")]
        public static bool Body_IsStatManaged(BodyModBind self, NPCBodyModSO a_mod) {
            // Native inlines the supported-mod index lookup (null entries skipped, object.Equals match).
            NPCBodyModSO[] mods = self.m_supportedMods;
            if (mods == null) return false;
            int index = -1;
            for (int i = 0; i < mods.Length; i++) {
                if (mods[i] != null && mods[i].Equals(a_mod)) { index = i; break; }
            }
            if (index == -1) return false;
            return self.m_activeMods[index];
        }

        [Restores(T, "ClearTimedMods")]
        public static void Body_ClearTimedMods(BodyModBind self, bool a_immediate) {
            foreach (NPCBodyModSO mod in self.m_activeTimedMods) mod.RemoveBodyMod(self, self.m_actorVisualRef, a_immediate);
            self.m_activeTimedMods.Clear();
        }

        // STINK mods follow IsStinky; CLEAN mods are on while the clean state is PendingClean or Clean.
        [Restores(T, "EVENT_OnStinkChanged")]
        public static void Body_EVENT_OnStinkChanged(BodyModBind self, int a_actorId) {
            StinkReceiverModule.Component stinkC = StinkReceiverModule.Component.Components.Get(a_actorId);
            StinkReceiverModule.Component.ECleanState cleanState = stinkC.CleanState;
            foreach (NPCBodyModSO mod in self.m_supportedMods) {
                if (mod.m_eventType == NPCBodyModSO.BodyModEventType.STINK) {
                    if (stinkC.IsStinky) mod.ApplyBodyMod(self, self.m_actorVisualRef);
                    else mod.RemoveBodyMod(self, self.m_actorVisualRef, false);
                }
                if (mod.m_eventType == NPCBodyModSO.BodyModEventType.CLEAN) {
                    if ((uint)(cleanState - StinkReceiverModule.Component.ECleanState.PendingClean) <= 1u) mod.ApplyBodyMod(self, self.m_actorVisualRef);
                    else mod.RemoveBodyMod(self, self.m_actorVisualRef, false);
                }
            }
        }

        // Stat mods toggle when the stat crosses the mod's threshold (inlined NPCBodyModSO.EvaluateStat).
        [Restores(T, "OnStatChanged")]
        public static void Body_OnStatChanged(BodyModBind self, int a_actorid) {
            StatModule.Component statC = StatModule.Component.Components.Get(a_actorid);
            for (int i = 0; i < self.m_supportedMods.Length; i++) {
                NPCBodyModSO mod = self.m_supportedMods[i];
                if (mod.m_eventType != NPCBodyModSO.BodyModEventType.STAT_DEPRECATED) continue;
                if (mod.m_stat == null) continue;
                bool active = statC.GetStatValue(mod.m_stat, false) >= mod.m_activeThreshold;
                if (self.m_activeMods[i] == active) continue;
                self.m_activeMods[i] = !self.m_activeMods[i];
                if (self.m_activeMods[i]) mod.ApplyBodyMod(self, self.m_actorVisualRef);
                else mod.RemoveBodyMod(self, self.m_actorVisualRef, false);
            }
        }
    }
}
