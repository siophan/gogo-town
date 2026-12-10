using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Attributes;
using Core.Actors.Modules.Interaction;
using Core.Audio;
using Core.Common;
using Core.Data;
using Core.Debugging;
using Core.GameLogic;
using Core.Grids;
using Core.Items;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using ActionsC = Core.Actors.Modules.ActionsModule.Component;
using MapC = Core.Actors.Modules.ActionMapModule.Component;
using MapInfo = Core.Actors.Modules.ActionMapModule.Component.ActionMapInfo;
using ProviderC = Core.Actors.Modules.ActionMapProviderModule.Component;
using EState = Core.Actors.Modules.ActorStateModule.EState;

namespace GGT.Recovery.States {
    // Round 8, area modA: Core.Actors.Modules.* A-L leftovers (component serialisation, small module methods, ctors).
    // get_ActorId / set_ActorId and other auto-property accessors already work and are not bound here.
    // Closure types (<>c, <>c__DisplayClass) are written as C# lambdas in the owning helper.
    public static class R8ModAModules {
        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ================================================================ ActionsModule.Component

        // Every actor still using this actor's actions has its logic terminated and runs the OnDeleted logic.
        [Restores("Core.Actors.Modules.ActionsModule/Component", "OnDeleted")]
        public static void ActionsC_OnDeleted(ref ActionsC self) {
            if (self.CurrentActiveActors == null) return;
            if (!self.Source.OnDeleted) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                actors.AddAll(self.CurrentActiveActors);
                foreach (int actorId in actors) {
                    if (!Actors.HasActor(actorId, true)) continue;
                    LogicSystem.TerminateAll(actorId, true, true);
                    LogicSystem.Execute(0, actorId, actorId, self.Source.OnDeleted.VariableGroup);
                }
            }
        }

        // ================================================================ ActionMapModule.Component

        [Restores("Core.Actors.Modules.ActionMapModule/Component", "SerializeChild")]
        public static void MapC_SerializeChild(ref MapC self, Serializer a_serializer) {
            a_serializer.AddSO<ActionMap>(14, ref MapC.__f_m_activeActionMap(ref self), null);
            a_serializer.AddListSO<ActionMap>(14, ref MapC.__f_m_actionMaps(ref self),
                Serializer.__f_m_isReading(a_serializer) ? new List<ActionMap>() : null);
            a_serializer.AddBool(14, ref self.Activated, false);
            a_serializer.AddChildSerialize<MapInfo>(14, ref MapC.__f_m_activeActionMapInfo(ref self));
            a_serializer.AddChildList<MapInfo>(14, ref MapC.__f_m_actionMapInfo(ref self),
                Serializer.__f_m_isReading(a_serializer) ? new List<MapInfo>() : null);
            if (Serializer.__f_m_isReading(a_serializer)) self.SetActiveAsPending();
        }

        // A booting player leaves every provided map's action positions.
        [Restores("Core.Actors.Modules.ActionMapModule/Component", "OnBootPlayer")]
        public static void MapC_OnBootPlayer(int a_playerId) {
            if (!MapC.Components.TryGet(a_playerId, out MapC mapC)) return;
            List<MapInfo> infos = MapC.__f_m_actionMapInfo(ref mapC);
            for (int i = infos.Count - 1; i >= 0; i--) {
                MapInfo info = MapC.__f_m_actionMapInfo(ref mapC)[i];
                if (!info.Map) continue;
                if (info.Provider <= 0) continue;
                if (!ActionsModule.Components.TryGet(info.Provider, out ActionsC actionsC)) continue;
                actionsC.RemoveActiveActor(a_playerId);
                actionsC.ClearAllPositions(a_playerId);
                actionsC.Commit(true);
            }
        }

        [Restores("Core.Actors.Modules.ActionMapModule/Component/ActionMapInfo", "Serialize")]
        public static void MapInfo_Serialize(ref MapInfo self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.ActionMapModule/Component/ActionMapInfo", "SerializeChild")]
        public static void MapInfo_SerializeChild(ref MapInfo self, Serializer a_serializer) {
            a_serializer.AddSO<ActionMap>(14, ref self.Map, null);
            a_serializer.AddInt(14, ref self.Provider, 0);
        }

        // ================================================================ ActionMapProviderModule.Component

        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "SerializeChild")]
        public static void ProviderC_SerializeChild(ref ProviderC self, Serializer a_serializer) =>
            a_serializer.AddHashSet(14, ref self.ProvidedList, Serializer.__f_m_isReading(a_serializer) ? new HashSet<int>() : null);

        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "SetDefaultValues")]
        public static void ProviderC_SetDefaultValues(ref ProviderC self) { }

        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "ProvideMap")]
        public static void ProviderC_ProvideMap(ref ProviderC self, int a_actorId) {
            if (self.ProvidedList == null) self.ProvidedList = new HashSet<int>();
            self.ProvidedList.Add(a_actorId);
        }

        [Restores("Core.Actors.Modules.ActionMapProviderModule/Component", "ReturnMap")]
        public static void ProviderC_ReturnMap(ref ProviderC self, int a_actorId) => self.ProvidedList.Remove(a_actorId);

        // ================================================================ attributes / empty ctors

        [Restores("Core.Actors.Modules.Attributes.ActionModuleDefinitionRefAttribute", ".ctor")]
        public static void ActionModuleDefinitionRefAttribute_Ctor(ActionModuleDefinitionRefAttribute self) { }

        [Restores("Core.Actors.Modules.Attributes.ActorModuleRestrictionAttribute", ".ctor")]
        public static void ActorModuleRestrictionAttribute_Ctor(ActorModuleRestrictionAttribute self, Type[] a_types) =>
            ActorModuleRestrictionAttribute.__bf_Types(self) = a_types;

        [Restores("Core.Actors.Modules.AgentSpawnModule", ".ctor")]
        public static void AgentSpawnModule_Ctor(AgentSpawnModule self) { }

        [Restores("Core.Actors.Modules.BossCallOnSpawnModule", ".ctor")]
        public static void BossCallOnSpawnModule_Ctor(BossCallOnSpawnModule self) => self.Name = "Boss Call On Spawn";

        [Restores("Core.Actors.Modules.ConsumeModule", ".ctor")]
        public static void ConsumeModule_Ctor(ConsumeModule self) => self.Name = "Consume";

        [Restores("Core.Actors.Modules.ExposedDesireModule", ".ctor")]
        public static void ExposedDesireModule_Ctor(ExposedDesireModule self) => self.Name = "Exposed Desire";

        [Restores("Core.Actors.Modules.FootprintCollisionModifierModule", ".ctor")]
        public static void FootprintCollisionModifierModule_Ctor(FootprintCollisionModifierModule self) { }

        [Restores("Core.Actors.Modules.FootprintModule/FootprintData`1", ".ctor")]
        public static void FootprintData_Ctor<T>(FootprintModule.FootprintData<T> self) { }

        [Restores("Core.Actors.Modules.GrowModule/Component/SpawnedItem", ".ctor")]
        public static void SpawnedItem_Ctor(GrowModule.Component.SpawnedItem self) { }

        [Restores("Core.Actors.Modules.ActorDisposalModule", ".ctor")]
        public static void ActorDisposalModule_Ctor(ActorDisposalModule self) => self.Name = "Actor Disposal";

        // ================================================================ ActorDisposalModule

        [Restores("Core.Actors.Modules.ActorDisposalModule", "IsValidType")]
        public static bool ActorDisposal_IsValidType(ActorDisposalModule self, Actor a_actor) {
            TypeRef[] types = ActorDisposalModule.__f_m_acceptedTypes(self);
            for (int i = 0; i < types.Length; i++) {
                if (types[i].Type == Actor.__f_m_actorType(a_actor).GetType()) return true;
            }
            return false;
        }

        // Children, driven vehicles and vehicles with passengers cannot be disposed of.
        [Restores("Core.Actors.Modules.ActorDisposalModule", "CanDisposeActor")]
        public static bool ActorDisposal_CanDisposeActor(ActorDisposalModule self, Actor a_actor) {
            if (Actor.__f_m_parentId(a_actor) > 0) return false;
            if (VehicleModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out VehicleModule.Component vehicleC)) {
                if (vehicleC.DriverActorId > 0) return false;
                if (vehicleC.PassengersActorInfo.Count > 0) return false;
            }
            return true;
        }

        // Disposable actors of an accepted type: those standing in the module's footprint, or every one in the level.
        // Native inlines IsValidType / CanDisposeActor in the footprint branch.
        [Restores("Core.Actors.Modules.ActorDisposalModule", "GetItems")]
        public static void ActorDisposal_GetItems(ActorDisposalModule self, int a_actorId, ref List<Actor> a_actors) {
            if (ActorDisposalModule.__f_m_onlyAcceptItemsInFootprint(self)) {
                if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component posC)) return;
                if (!FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)) return;
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> ids)) {
                    ActorUtils.GetActorsInFootprint(PositionModule.Component.__f_m_levelPosition(ref posC), footprintC.Footprint, ref ids);
                    foreach (int id in ids) {
                        if (!Actors.m_actors.TryGetValue(id, out Actor actor)) continue;
                        if (!self.IsValidType(actor)) continue;
                        if (!self.CanDisposeActor(actor)) continue;
                        a_actors.Add(actor);
                    }
                }
                return;
            }
            TypeRef[] types = ActorDisposalModule.__f_m_acceptedTypes(self);
            for (int i = 0; i < types.Length; i++) {
                Actors.GetActorsOfType(types[i].Type, ref a_actors);
            }
            for (int i = a_actors.Count - 1; i >= 0; i--) {
                if (!self.CanDisposeActor(a_actors[i])) a_actors.RemoveAt(i);
            }
        }

        // ================================================================ ActionTargetModule / ActorStateModule

        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "SerializeChild")]
        public static void ActionTargetC_SerializeChild(ref ActionTargetModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "SetDefaultValues")]
        public static void ActionTargetC_SetDefaultValues(ref ActionTargetModule.Component self) { }

        // <>c.<SerializeChild>b__14_0 / b__14_1 (native caches them in <>c).
        static readonly Func<Serializer, EState> ReadState = read => {
            EState value = default;
            read.AddEnum<EState>(14, ref value, default);
            return value;
        };

        static readonly Action<EState, Serializer> WriteState = (v, write) => write.AddEnum<EState>(14, ref v, default);

        [Restores("Core.Actors.Modules.ActorStateModule/Component", "SerializeChild")]
        public static void ActorStateC_SerializeChild(ref ActorStateModule.Component self, Serializer a_serializer) =>
            a_serializer.AddHashSet<EState>(14, ref self.States,
                Serializer.__f_m_isReading(a_serializer) ? new HashSet<EState>() : null, ReadState, WriteState);

        [Restores("Core.Actors.Modules.ActorStateModule/Component", "SetDefaultValues")]
        public static void ActorStateC_SetDefaultValues(ref ActorStateModule.Component self) { }

        // ================================================================ AnimationModule.Component

        [Restores("Core.Actors.Modules.AnimationModule/Component", "SerializeChild")]
        public static void AnimC_SerializeChild(ref AnimationModule.Component self, Serializer a_serializer) {
            a_serializer.AddChildList<ActorEventSO.Instance>(14, ref self.animEvents, new List<ActorEventSO.Instance>());
            a_serializer.AddChildSerialize<ActorEventSO.Instance>(14, ref self.heldEvent);
        }

        [Restores("Core.Actors.Modules.AnimationModule/Component", "SetDefaultValues")]
        public static void AnimC_SetDefaultValues(ref AnimationModule.Component self) { }

        [Restores("Core.Actors.Modules.AnimationModule/Component", "GetValue")]
        public static T AnimC_GetValue<T>(ref AnimationModule.Component self, string a_command, T a_default) => a_default;

        // ================================================================ AudioEventModule

        // The first entry with a matching tag plays at the actor (when on an active level) or globally.
        [Restores("Core.Actors.Modules.AudioEventModule", "TriggerEvent")]
        public static void AudioEvent_TriggerEvent(AudioEventModule self, Tag a_compareTag, int a_actorID) {
            AudioEventModule.AudioEventItem[] items = AudioEventModule.__f_m_audioEventMap(self);
            for (int i = 0; i < items.Length; i++) {
                AudioEventModule.AudioEventItem item = items[i];
                if (item.m_tag != a_compareTag) continue;
                if (item.m_type == AudioEventModule.AudioEventType.ACTOR_POSITIONAL) {
                    if (!PositionModule.Component.Components.TryGet(a_actorID, out PositionModule.Component posC)) return;
                    GridManager grids = SingletonManager<GridManager>.Instance;
                    if (!grids.IsActiveLevel(PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)))) return;
                    AudioManager audio = SingletonManager<AudioManager>.Instance;
                    audio.TriggerSoundPositional(posC.UnityWorldPosition, item.m_sound, true, false);
                } else if (item.m_type == AudioEventModule.AudioEventType.GLOBAL) {
                    SingletonManager<AudioManager>.Instance.TriggerSoundGlobal(item.m_sound, true, false);
                }
                return;
            }
        }

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "Serialize")]
        public static void AudioC_Serialize(ref AudioEventModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "SerializeChild")]
        public static void AudioC_SerializeChild(ref AudioEventModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "SetDefaultValues")]
        public static void AudioC_SetDefaultValues(ref AudioEventModule.Component self) { }

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "GetValue")]
        public static T AudioC_GetValue<T>(ref AudioEventModule.Component self, string a_command, T a_default) => a_default;

        [Restores("Core.Actors.Modules.AudioEventModule/Component", "TriggerEvent")]
        public static void AudioC_TriggerEvent(ref AudioEventModule.Component self, Tag a_compareTag) =>
            self.Source.TriggerEvent(a_compareTag, self.ActorId);

        // ================================================================ AutoForagerModule

        const string INJ = "Core.Actors.Modules.IActionsModuleInjector.";

        [Restores("Core.Actors.Modules.AutoForagerModule", INJ + "ShouldInjectActions")]
        public static bool AutoForager_ShouldInjectActions(AutoForagerModule self, Actor a_actor) =>
            !a_actor.ComponentTypes.Contains(typeof(ActionsC));

        // A fresh ActionsModule holding the global storage "take" action.
        [Restores("Core.Actors.Modules.AutoForagerModule", INJ + "InitialiseActionsComponent")]
        public static ActionsC AutoForager_InitialiseActionsComponent(AutoForagerModule self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            var actions = new List<ActionsModule.ActionDefinition>();
            actions.Add(logic.Storage_Take);
            module.SetActions(actions);
            return new ActionsC { Source = module };
        }

        // The export gave the module an explicit (empty) copy of the interface default method; native has none.
        [Restores("Core.Actors.Modules.AutoForagerModule", INJ + "TryAddActionsComponent")]
        public static void AutoForager_TryAddActionsComponent(AutoForagerModule self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "SerializeChild")]
        public static void AutoForagerC_SerializeChild(ref AutoForagerModule.Component self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.State, default(AutoForagerModule.Component.EState));
            a_serializer.AddInt(14, ref self.CurrentForageTarget, 0);
            a_serializer.AddFloat(14, ref self.TimeToCollect, 0f);
            a_serializer.AddFloat(14, ref self.TotalTimeToCollect, 0f);
            a_serializer.AddBool(14, ref self.ManualActivationRequested, false);
        }

        [Restores("Core.Actors.Modules.AutoForagerModule/Component", "get_Progress")]
        public static float AutoForagerC_get_Progress(ref AutoForagerModule.Component self) {
            if (self.TotalTimeToCollect > 0f) return (self.TotalTimeToCollect - self.TimeToCollect) / self.TotalTimeToCollect;
            return 0f;
        }

        // ================================================================ BlackboardComponent

        const string BB = "Core.Actors.Modules.BlackboardComponent";

        [Restores(BB, "TryGet")]
        public static bool BB_TryGet(ref BlackboardComponent self, int a_actorId) => BlackboardComponent.Components.TryGet(a_actorId, out self);

        [Restores(BB, "Add")]
        public static void BB_Add(ref BlackboardComponent self, int a_actorId, bool a_replaceIfExists) =>
            BlackboardComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(BB, "Commit")]
        public static void BB_Commit(ref BlackboardComponent self, bool a_triggerChangeEvent) =>
            BlackboardComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(BB, "TryGetInChildren")]
        public static bool BB_TryGetInChildren(ref BlackboardComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = BlackboardComponent.Components.TryGetInChildren(a_parentId, out BlackboardComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(BB, "ClearComponents")]
        public static void BB_ClearComponents(ref BlackboardComponent self) => BlackboardComponent.Components.ClearComponents();

        [Restores(BB, "Dispose")]
        public static void BB_Dispose(ref BlackboardComponent self) => self.Commit(true);

        [Restores(BB, "Serialize")]
        public static void BB_Serialize(ref BlackboardComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // <>c__DisplayClass14_0.<SerializeChild>b__0 creates a fresh instance of the component's blackboard.
        [Restores(BB, "SerializeChild")]
        public static void BB_SerializeChild(ref BlackboardComponent self, Serializer a_serializer) {
            Blackboard source = self.Source;
            a_serializer.AddChildSerialize<Blackboard.Instance>(14, ref BlackboardComponent.__f_m_blackboard(ref self),
                () => Blackboard.Instance.Create(source));
        }

        [Restores(BB, "SetDefaultValues")]
        public static void BB_SetDefaultValues(ref BlackboardComponent self) { }

        // ================================================================ BubbleMoundModule.Component

        // Network sync only: clients receive the growth percentage as their target.
        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "SerializeChild")]
        public static void BubbleC_SerializeChild(ref BubbleMoundModule.Component self, Serializer a_serializer) {
            if (!a_serializer.IsNetworking) return;
            if (Serializer.__f_m_isReading(a_serializer)) self.ClientTargetGrowthPercentage = Serializer.__f_m_br(a_serializer).ReadSingle();
            else Serializer.__f_m_bw(a_serializer).Write(self.GrowthPercentage);
        }

        [Restores("Core.Actors.Modules.BubbleMoundModule/Component", "SetDefaultValues")]
        public static void BubbleC_SetDefaultValues(ref BubbleMoundModule.Component self) { }

        // ================================================================ trivial components (empty natively)

        [Restores("Core.Actors.Modules.ColourModule/Component", "Serialize")]
        public static void ColourC_Serialize(ref ColourModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ColourModule/Component", "SerializeChild")]
        public static void ColourC_SerializeChild(ref ColourModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ColourModule/Component", "SetDefaultValues")]
        public static void ColourC_SetDefaultValues(ref ColourModule.Component self) { }

        [Restores("Core.Actors.Modules.ColourModule/Component", "GetValue")]
        public static T ColourC_GetValue<T>(ref ColourModule.Component self, string a_command, T a_default) => a_default;

        [Restores("Core.Actors.Modules.EGOWalletModule/Component", "SetDefaultValues")]
        public static void EGOWalletC_SetDefaultValues(ref EGOWalletModule.Component self) { }

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "Serialize")]
        public static void ForceVisC_Serialize(ref ForceVisualVisibleModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "SerializeChild")]
        public static void ForceVisC_SerializeChild(ref ForceVisualVisibleModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ForceVisualVisibleModule/Component", "SetDefaultValues")]
        public static void ForceVisC_SetDefaultValues(ref ForceVisualVisibleModule.Component self) { }

        [Restores("Core.Actors.Modules.IconModule/Component", "Serialize")]
        public static void IconC_Serialize(ref IconModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.IconModule/Component", "SerializeChild")]
        public static void IconC_SerializeChild(ref IconModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.IconModule/Component", "SetDefaultValues")]
        public static void IconC_SetDefaultValues(ref IconModule.Component self) { }

        [Restores("Core.Actors.Modules.IconModule/Component", "GetValue")]
        public static T IconC_GetValue<T>(ref IconModule.Component self, string a_command, T a_default) => a_default;

        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "Serialize")]
        public static void ItemSizeC_Serialize(ref ItemSizeModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "SerializeChild")]
        public static void ItemSizeC_SerializeChild(ref ItemSizeModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "SetDefaultValues")]
        public static void ItemSizeC_SetDefaultValues(ref ItemSizeModule.Component self) { }

        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "GetValue")]
        public static T ItemSizeC_GetValue<T>(ref ItemSizeModule.Component self, string a_command, T a_default) => a_default;

        // Bounds of the item size at the position (centred, or with the position as the minimum corner).
        [Restores("Core.Actors.Modules.ItemSizeModule/Component", "GetRaycastBounds")]
        public static Bounds ItemSizeC_GetRaycastBounds(ref ItemSizeModule.Component self, Vector3 a_unityPosition, bool a_centred) {
            ItemSize size = ItemSizeModule.__f_m_itemSize(self.Source);
            if (!size) {
                Log.Error((object)string.Format("Actor {0} ({1}) is missing a ItemSize ref", self.ActorId, ActorUtils.GetActorName(self.ActorId, false)), null);
                return default;
            }
            Vector3 worldSize = ItemSizeModule.__f_m_itemSize(self.Source).GetWorldSize();
            Bounds bounds = default;
            if (a_centred) {
                bounds.center = a_unityPosition;
                bounds.extents = worldSize * 0.5f;
            } else {
                bounds.center = new Vector3(a_unityPosition.x + worldSize.x * 0.5f, a_unityPosition.y + worldSize.y * 0.5f,
                    a_unityPosition.z + worldSize.z * 0.5f);
                bounds.extents = worldSize * 0.5f;
            }
            return bounds;
        }

        // ================================================================ FishingModule.Component

        [Restores("Core.Actors.Modules.FishingModule/Component", "SerializeChild")]
        public static void FishingC_SerializeChild(ref FishingModule.Component self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.NibbleWaitTimeRemaining, 0f);
            a_serializer.AddFloat(14, ref self.HookWaitTimeRemaining, 0f);
            a_serializer.AddFloat(14, ref self.CastingWaitTimeRemaining, 0f);
            a_serializer.AddFloat(14, ref self.NibbleWaitTime, 0f);
            a_serializer.AddFloat(14, ref self.HookWaitTime, 0f);
            a_serializer.AddFloat(14, ref self.CastingWaitTime, 0f);
            a_serializer.AddInt(14, ref self.FishingSpotActorId, 0);
            a_serializer.AddEnum(14, ref self.FishingState, default(FishingModule.FishingState));
        }

        // The fishing spot's position plus its storage item-visual offset.
        [Restores("Core.Actors.Modules.FishingModule/Component", "GetFishingWorldPosition")]
        public static Vector3 FishingC_GetFishingWorldPosition(ref FishingModule.Component self) {
            if (PositionModule.Component.Components.TryGet(self.FishingSpotActorId, out PositionModule.Component posC)
                && StorageModule.Component.Components.TryGet(self.FishingSpotActorId, out StorageModule.Component storageC)) {
                Vector3 position = posC.UnityWorldPosition;
                Vector3 offset = StorageModule.__f_m_itemVisualPosition(storageC.Source);
                return new Vector3(position.x + offset.x, position.y + offset.y, position.z + offset.z);
            }
            return Vector3.zero;
        }

        [Restores("Core.Actors.Modules.FishingModule/Component", "GetValue")]
        public static T FishingC_GetValue<T>(ref FishingModule.Component self, string a_command, T a_default) => a_default;

        // ================================================================ GhostingModule.Component

        [Restores("Core.Actors.Modules.GhostingModule/Component", "SerializeChild")]
        public static void GhostC_SerializeChild(ref GhostingModule.Component self, Serializer a_serializer) =>
            a_serializer.AddBool(14, ref self.IsGhostingActive, false);

        [Restores("Core.Actors.Modules.GhostingModule/Component", "SetGhosting")]
        public static void GhostC_SetGhosting(ref GhostingModule.Component self, bool a_ghostingEnabled, bool a_isCreateMode) {
            self.IsGhostingActive = a_ghostingEnabled;
            self.IsCreateMode = a_isCreateMode;
        }

        [Restores("Core.Actors.Modules.GhostingModule/Component", "SetGhostedObjectState")]
        public static void GhostC_SetGhostedObjectState(bool a_ghostEnabled, bool a_isCreateMode, int a_actorID) {
            int root = Actor.GetRootActor(a_actorID);
            GhostingModule.Component.SetGhostedObjectRecursive(a_ghostEnabled, a_isCreateMode, root);
        }

        // Ghosting adds the component when missing and removes it again when ghosting ends; children follow.
        [Restores("Core.Actors.Modules.GhostingModule/Component", "SetGhostedObjectRecursive")]
        public static void GhostC_SetGhostedObjectRecursive(bool a_ghostEnabled, bool a_isCreateMode, int a_actorID) {
            if (!GhostingModule.Component.Components.TryGet(a_actorID, out GhostingModule.Component ghostC)) {
                if (!a_ghostEnabled) return;
                ghostC = default;
                GhostingModule.Component.Components.Add(a_actorID, ghostC, false, false);
                GhostingModule.Component.Components.TryGet(a_actorID, out ghostC);
            }
            ghostC.IsGhostingActive = a_ghostEnabled;
            ghostC.IsCreateMode = a_isCreateMode;
            GhostingModule.Component.Components.Commit(ghostC, true);
            if (!a_ghostEnabled) GhostingModule.Component.Components.Remove(a_actorID, false);
            if (!Actors.m_actors.TryGetValue(a_actorID, out Actor actor)) return;
            foreach (int child in Actor.__f_m_children(actor)) {
                GhostingModule.Component.SetGhostedObjectRecursive(a_ghostEnabled, a_isCreateMode, child);
            }
        }

        // ================================================================ ItemModule.Component

        [Restores("Core.Actors.Modules.ItemModule/Component", "SerializeChild")]
        public static void ItemC_SerializeChild(ref ItemModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.MinutesUntilDecompose, 0);
            a_serializer.AddInt(14, ref self.LastMinute, 0);
        }

        [Restores("Core.Actors.Modules.ItemModule/Component", "ResetDecomposeTime")]
        public static void ItemC_ResetDecomposeTime(ref ItemModule.Component self) {
            self.MinutesUntilDecompose = self.Source.GetDecomposeTime();
            self.LastMinute = 0;
        }
    }
}
