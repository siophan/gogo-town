using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Calendar;
using Core.Common;
using Core.Data;
using Core.Events;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using UnityEngine;
using DisplayC = Core.Actors.Treasure.TreasureDisplayModule.Component;
using ProxyC = Core.Actors.Treasure.TreasureProxyActorType.Component;
using RangeC = Core.Actors.Treasure.TreasureVariableRangeModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using TreasureRef = Core.Common.UIDCollectionBase<Core.Actors.Treasure.ActorCategoryCollection_Treasure.Data>.Ref;

namespace GGT.Recovery.States {
    // Core.Actors.Treasure.TreasureInventory (static queries over ActorManager.m_treasures, the collected treasure actors)
    // Translated from isil-annotated/TreasureInventory.txt.
    public static class RestoredTreasureInventory {
        const string T = "Core.Actors.Treasure.TreasureInventory";

        static ActorManager AM => SingletonManager<ActorManager>.Instance;

        [Restores(T, "GetTotalFilledTreasureDisplays")]
        public static int GetTotalFilledTreasureDisplays() {
            int filled = 0;
            foreach (int id in DisplayC.Components.Actors.Keys) {
                if (DisplayC.Components.TryGet(id, out DisplayC display) && display.IsFull) filled++;
            }
            return filled;
        }

        // A proxy can be collected while it carries a treasure type and is not in limbo.
        [Restores(T, "CanCollect")]
        public static bool CanCollect(int a_agent, int a_treasure, out TreasureActorType a_treasureType, out int a_seed) {
            a_seed = -1;
            a_treasureType = null;
            if (!ProxyC.Components.TryGet(a_treasure, out ProxyC proxy)) return false;
            if (proxy.TreasureType == null) return false;
            if (LimboComponent.Components.Has(a_treasure)) return false;
            a_treasureType = proxy.TreasureType;
            a_seed = proxy.Seed;
            return true;
        }

        // Creates the real treasure actor at the proxy, rolls its variable size from the proxy seed, sends it to limbo
        // (the collection) and returns the proxy to limbo.
        [Restores(T, "TryCollect")]
        public static bool TryCollect(int a_agent, int a_treasureProxyId) {
            if (!TreasureInventory.CanCollect(a_agent, a_treasureProxyId, out TreasureActorType treasureType, out int seed)) return false;
            if (!TreasureProxyActorType.Components.TryGet(a_treasureProxyId, out ProxyC proxy)) return false;
            PosC position = PosC.Components.Get(a_treasureProxyId);
            bool wasDiscovered = IDiscoverable.IsDiscovered(treasureType);
            Actor actor = AM.CreateActorWithPosition(proxy.TreasureType, PosC.__f_m_levelPosition(ref position), -1, null, "", -1, false, false, false, 0);
            int actorId = Actor.__f_m_id(actor);
            if (RangeC.Components.TryGet(actorId, out RangeC range)) {
                range.Size = TreasureVariableRangeModule.GetSize(seed, range.Source.Range, range.Source.RarityCurve);
                range.Commit(true);
            }
            if (!wasDiscovered) {
                // inlined IDiscoverable.TryAchievement(treasureType)
                if (NetworkState.IsHostMachine) {
                    IDiscoverable discoverable = treasureType;
                    if (discoverable.CustomAchievementCode != AchievementStatUnlock.ECode.NONE)
                        AchievementStats.Instance.SetValue(-1, discoverable.CustomAchievementCode, 1, false);
                    if (discoverable.TypeAchievementCode != AchievementStatUnlock.ECode.NONE)
                        AchievementStats.Instance.AddValue(-1, discoverable.TypeAchievementCode, 1, 1);
                }
            }
            if (GlobalEvents.OnTreasureCollected != null) GlobalEvents.OnTreasureCollected.Invoke(a_agent, Actor.__f_m_id(actor));
            LimboComponent.SendToLimbo(Actor.__f_m_id(actor), false);
            TreasureProxyActorType.ReturnTreasureProxy(a_treasureProxyId, true);
            return true;
        }

        // Every collected treasure actor; with a_availableOnly only those in limbo (not on a display).
        [Restores(T, "GetCollectedTreasure")]
        public static void GetCollectedTreasure(ref HashSet<int> a_treasure, bool a_availableOnly) {
            foreach (int id in AM.m_treasures) {
                if (a_availableOnly && !LimboComponent.Components.Has(id)) continue;
                a_treasure.Add(id);
            }
        }

        [Restores(T, "GetNumDiscovered", IsStatic = true)]
        public static int GetNumDiscovered(TreasureActorType a_treasureActorType) {
            int count = 0;
            foreach (int id in AM.m_treasures) {
                if (!AM.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) == a_treasureActorType) count++;
            }
            return count;
        }

        [Restores(T, "GetNumDiscovered", IsStatic = true)]
        public static int GetNumDiscovered(TreasureRef a_category) {
            int count = 0;
            foreach (int id in AM.m_treasures) {
                if (!AM.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) is TreasureActorType treasure)) continue;
                if (treasure.TreasureCategory.Equals(a_category)) count++;
            }
            return count;
        }

        [Restores(T, "GetNumDiscovered", IsStatic = true)]
        public static int GetNumDiscovered() => AM.m_treasures.Count;

        [Restores(T, "IsDiscovered")]
        public static bool IsDiscovered(TreasureActorType a_treasureActorType) {
            foreach (int id in AM.m_treasures) {
                if (!AM.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) == a_treasureActorType) return true;
            }
            return false;
        }

        [Restores(T, "GetDiscovered")]
        public static void GetDiscovered(TreasureActorType a_treasureActorType, ref HashSet<int> a_actors) {
            foreach (int id in AM.m_treasures) {
                if (!AM.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) == a_treasureActorType) a_actors.Add(Actor.__f_m_id(actor));
            }
        }

        // (discovered, on display (not in limbo), best variable size).
        [Restores(T, "GetDisplayQuantities")]
        public static (int, int, int) GetDisplayQuantities(TreasureActorType a_type) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                TreasureInventory.GetDiscovered(a_type, ref actors);
                int displayed = 0;
                foreach (int id in actors) {
                    if (!LimboComponent.Components.Has(id)) displayed++;
                }
                int count = actors.Count;
                return (count, displayed, TreasureInventory.GetMaxVariable(actors));
            }
        }

        [Restores(T, "GetMaxVariable")]
        public static int GetMaxVariable(HashSet<int> a_actors) {
            int max = 0;
            foreach (int id in a_actors) {
                if (RangeC.Components.TryGet(id, out RangeC range) && range.Size > max) max = range.Size;
            }
            return max;
        }

        // Any discovered actor of the type whose variable size reaches the module's best-value cutoff.
        [Restores(T, "HasMaxRange")]
        public static bool HasMaxRange(TreasureActorType a_treasure, TreasureVariableRangeModule a_module) {
            if (a_treasure == null) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                TreasureInventory.GetDiscovered(a_treasure, ref actors);
                foreach (int id in actors) {
                    if (!RangeC.Components.TryGet(id, out RangeC range)) continue;
                    if (range.Size >= a_module.CutoffForBestValue) return true;
                }
                return false;
            }
        }

        // Native returns early when a_playerId IS a local player (the notification is only queued for the others).
        [Restores(T, "DispatchTreasureNotification")]
        public static void DispatchTreasureNotification(int a_playerId, int a_treasureActorId) {
            if (SingletonManager<PlayerManager>.Instance.IsLocalPlayer(a_playerId)) return;
            if (!AM.HasActor(a_playerId, true)) return;
            if (!AM.m_actors.TryGetValue(a_treasureActorId, out Actor actor)) return;
            if (!(Actor.__f_m_actorType(actor) is TreasureActorType)) return;
            var notification = new TreasureNotification(GlobalVars_Treasures.Instance.NotificationStyle, a_playerId, a_treasureActorId);
            NotificationData.Add(notification);
        }
    }

    // Small leaves outside this pass's areas that the treasure chain needs (rule 4 of the pass brief).
    public static class RestoredTreasureLeaves {
        // The bespoke proxy, else the proxy of the treasure category, else the generic treasure proxy.
        [Restores("Core.Actors.Treasure.TreasureActorType", "GetProxy")]
        public static TreasureProxyActorType TreasureActorType_GetProxy(TreasureActorType self) {
            if (self.m_bespokeProxy != null) return self.m_bespokeProxy;
            if (self.TreasureCategory.TryResolve(out ActorCategoryCollection_Treasure.Data category) && category.Proxy != null)
                return category.Proxy;
            return GlobalVars.Get<Core.Actors.GlobalVars_Actors>().GenericTreasureProxy;
        }

        [Restores("Core.Actors.Treasure.GlobalVars_Treasures", "get_Instance")]
        public static GlobalVars_Treasures GlobalVars_Treasures_Instance() {
            if (GlobalVars_Treasures.s_instance == null) {
                if (!GlobalVariableManager.TryGet<GlobalVars_Treasures>(out GlobalVars_Treasures vars))
                    throw new Exception("Requires GlobalVars_Treasures");
                GlobalVars_Treasures.s_instance = vars;
            }
            return GlobalVars_Treasures.s_instance;
        }
    }

    // Core.Actors.Treasure.TreasureProxyActorType (+Component): the placeholder actor a treasure spawns as until it is
    // collected. Translated from isil-annotated/TreasureProxyActorType*.txt.
    public static class RestoredTreasureProxy {
        const string T = "Core.Actors.Treasure.TreasureProxyActorType";
        const string C = "Core.Actors.Treasure.TreasureProxyActorType/Component";
        const string INJ = "Core.Actors.Modules.IActionsModuleInjector.";

        static ActorManager AM => SingletonManager<ActorManager>.Instance;

        // Field initialisers (ShouldInjectActions) plus the inlined ActorType ones.
        [Restores(T, ".ctor")]
        public static void Ctor(TreasureProxyActorType self) {
            TreasureProxyActorType.__bf_ShouldInjectActions(self) = true;
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = (ActorType.VisiblityPriority)1;
        }

        [Restores(T, "get_DefaultModules")]
        public static Type[] get_DefaultModules(TreasureProxyActorType self) =>
            new Type[] { typeof(PositionModule), typeof(RotationModule), typeof(FootprintModule), typeof(VisualModule) };

        [Restores(T, "get_Pivot")]
        public static Vector2 get_Pivot(TreasureProxyActorType self) => Vector2.zero;

        [Restores(T, "get_Components")]
        public static ComponentCollection<ProxyC> get_Components() => ProxyC.Components;

        [Restores(T, INJ + "ShouldInjectActions")]
        public static bool InjectorShouldInjectActions(TreasureProxyActorType self, Actor a_actor) => self.ShouldInjectActions;

        // A fresh ActionsModule holding the global collect-treasure action.
        [Restores(T, INJ + "InitialiseActionsComponent")]
        public static ActionsModule.Component InitialiseActionsComponent(TreasureProxyActorType self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            module.SetAction(logic.CollectTreasureAction);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave the type an explicit (empty) copy of the interface default method; native has none, so the
        // default implementation applies (same forward as StorageModule in RestoredModulesCore).
        [Restores(T, INJ + "TryAddActionsComponent")]
        public static void TryAddActionsComponent(TreasureProxyActorType self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        [Restores(T, "InitInternal")]
        public static void InitInternal(TreasureProxyActorType self, Actor a_actor) {
            int seed = Rando.transitory.Next();
            var component = new ProxyC { Seed = seed };
            ProxyC.Components.Add(Actor.__f_m_id(a_actor), component, false, false);
        }

        // Host only: every collected-treasure actor that is neither in limbo nor parented (on a display) is turned back
        // into a proxy.
        [Restores(T, "FixRogueTreasureActors")]
        public static void FixRogueTreasureActors() {
            if (!NetworkState.IsHostMachine) return;
            using (ThreadSafeListPool<int>.Get(out List<int> treasures)) {
                treasures.AddRange(AM.m_treasures);
                foreach (int id in treasures) {
                    if (LimboComponent.Components.Has(id)) continue;
                    if (!AM.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (Actor.__f_m_parentId(actor) > 0) continue;
                    TreasureProxyActorType.TreasureToProxy(actor);
                }
            }
        }

        // Replaces a treasure actor by a proxy of its type at the same position (seed = the old actor id).
        [Restores(T, "TreasureToProxy")]
        public static void TreasureToProxy(Actor a_actor) {
            if (!(Actor.__f_m_actorType(a_actor) is TreasureActorType treasure)) return;
            TreasureProxyActorType proxyType = treasure.GetProxy();
            if (proxyType == null) return;
            if (!PosC.Components.TryGet(Actor.__f_m_id(a_actor), out PosC position)) return;
            Actor proxy = AM.CreateActorWithPosition(proxyType, PosC.__f_m_levelPosition(ref position), -1, null, "", -1, false, false, false, 0);
            ProxyC proxyC = TreasureProxyActorType.Components.Get(Actor.__f_m_id(proxy));
            proxyC.TreasureType = treasure;
            proxyC.CreationTimeInMinutes = -1;
            proxyC.Seed = Actor.__f_m_id(a_actor);
            proxyC.Commit(true);
            AM.DestroyActorDeferred(Actor.__f_m_id(a_actor));
        }

        [Restores(T, "ReturnTreasureProxy")]
        public static void ReturnTreasureProxy(int a_treasureProxyId, bool a_triggerEffect) {
            if (!ProxyC.Components.TryGet(a_treasureProxyId, out ProxyC proxy)) return;
            LimboComponent.SendToLimbo(a_treasureProxyId, a_triggerEffect);
            AmbientTreasureComponent.Components.Remove(a_treasureProxyId, false);
            proxy.IsPresenting = false;
            proxy.Commit(true);
        }

        // Reuses a proxy of the given type from limbo when there is one, else creates a new proxy actor.
        [Restores(T, "GetOrCreateTreasureProxy")]
        public static int GetOrCreateTreasureProxy(TreasureActorType a_treasureType, TreasureProxyActorType a_proxyType, LevelPosition a_position, CalendarTime a_time, int a_seed) {
            if (a_seed == -1) a_seed = Rando.transitory.Next();
            if (AM.m_actorsByType.TryGetValue(a_proxyType, out HashSet<int> proxies)) {
                foreach (int id in proxies) {
                    if (!LimboComponent.Components.Has(id)) continue;
                    if (!TreasureProxyActorType.Components.TryGet(id, out ProxyC pooled)) continue;
                    pooled.Populate(a_treasureType, a_time, a_seed);
                    pooled.Commit(true);
                    LimboComponent.ReturnFromLimbo(id, a_position, false);
                    return id;
                }
            }
            Actor actor = AM.CreateActorWithPosition(a_proxyType, a_position, -1, null, "", -1, false, false, false, 0);
            ProxyC created = ProxyC.Components.Get(Actor.__f_m_id(actor));
            created.Populate(a_treasureType, a_time, a_seed);
            ProxyC.Components.Commit(created, true);
            return Actor.__f_m_id(actor);
        }

        // ======================= Component =======================
        [Restores(C, "Add")]
        public static void C_Add(ref ProxyC self, int a_actorId, bool a_replaceIfExists) => ProxyC.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(C, "Commit")]
        public static void C_Commit(ref ProxyC self, bool a_triggerChangeEvent) => ProxyC.Components.Commit(self, a_triggerChangeEvent);

        [Restores(C, "TryGetInChildren")]
        public static bool C_TryGetInChildren(ref ProxyC self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ProxyC.Components.TryGetInChildren(a_parentId, out ProxyC child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(C, "Dispose")]
        public static void C_Dispose(ref ProxyC self) => self.Commit(true);

        [Restores(C, "Serialize")]
        public static void C_Serialize(ref ProxyC self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(C, "SerializeChild")]
        public static void C_SerializeChild(ref ProxyC self, Serializer a_serializer) {
            a_serializer.AddSO<TreasureActorType>(74, ref self.TreasureType, null);
            a_serializer.AddInt(74, ref self.Seed, 0);
            a_serializer.AddBool(74, ref self.IsPresenting, false);
            if (!a_serializer.IsNetworking) a_serializer.AddInt(74, ref self.CreationTimeInMinutes, 0);
        }

        [Restores(C, "SetDefaultValues")]
        public static void C_SetDefaultValues(ref ProxyC self) { }

        [Restores(C, "Populate")]
        public static void C_Populate(ref ProxyC self, TreasureActorType a_type, CalendarTime a_time, int a_seed) {
            self.TreasureType = a_type;
            int secondsPerMinute = SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute;
            self.IsPresenting = false;
            self.CreationTimeInMinutes = (int)Math.Floor(a_time.TotalTimeInSeconds / secondsPerMinute);
            if (a_seed == -1) a_seed = Rando.transitory.Next();
            self.Seed = a_seed;
        }
    }
}
