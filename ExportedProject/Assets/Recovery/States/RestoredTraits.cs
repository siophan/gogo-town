using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Components;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Types;
using Core.Attributes;
using Core.Bags;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Common.UIDValidation;
using Core.Events;
using Core.Feelings;
using Core.GameData;
using Core.GameLogic;
using Core.Items;
using Core.Managers;
using Core.NPC;
using Core.NPC.Traits;
using Core.Reactions;
using Core.Serialization;
using Core.Spawning.Pools;
using Core.Stats;
using Core.Tools.Extensions;
using Core.Twitch;
using Core.Types;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using FeelingRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Feelings.FeelingsDataSource.Feeling>.Data>.Ref;
using IntRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<int>.Data>.Ref;
using ItemCategoryRef = Core.Common.UIDCollectionBase<Core.Actors.Categories.ActorCategoryCollection_Items.Data>.Ref;

namespace GGT.Recovery.States {
    // NPC archetypes and their traits.
    //   NPCArchetypeSO            spawnable NPC archetype: creates the actor, applies stat mods, rolls and applies
    //                             traits, sets the starting mood, unlocks the guide entry, raises OnArchetypeSpawned
    //   NPCArchetypeTraitSO       a named bundle of Trait objects; Roll picks the bundles an actor gets
    //   NPCTraitModule.Component  the per-actor list of rolled trait bundles
    //   Trait                     base class + the two generic "which traits of type T does this actor have" queries
    //                             (HasTrait walks the component, HasTraitInternal reads the RuntimeTraitData cache)
    public static class RestoredTraits {
        const string ARCH = "NPCArchetypeSO";
        const string TSO = "Core.NPC.NPCArchetypeTraitSO";
        const string TRAIT = "Core.NPC.Traits.Trait";
        const string TMC = "Core.NPC.NPCTraitModule/Component";

        // approx: Table<T>.m_data is private in DWC.Core.Attributes.dll (not publicized) and its Data getter is a stub
        // there, so the field native reads directly (+0x10) is read by reflection.
        static readonly FieldInfo s_statModTableData =
            typeof(Table<ActorStatDataSO.StatModData>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

        // foreach (mod in a_mods.Data.Data) a_statC.ApplyMod(mod): shared by the archetype and Trait_StatMod.
        internal static void ApplyStatMods(ref StatModule.Component a_statC, ActorStatDataSO.StatModCollection a_mods) {
            Table<ActorStatDataSO.StatModData> table = a_mods.Data;
            if (table == null) throw new NullReferenceException();
            ActorStatDataSO.StatModData[] data = (ActorStatDataSO.StatModData[])s_statModTableData.GetValue(table); // approx: see above
            for (int i = 0; i < data.Length; i++) a_statC.ApplyMod(data[i]);
        }

        // ================================================================ NPCArchetypeSO

        [Restores(ARCH, ".ctor")]
        public static void Archetype_Ctor(NPCArchetypeSO self) { }

        [Restores("NPCArchetypeSO/TraitChance", ".ctor")]
        public static void TraitChance_Ctor(NPCArchetypeSO.TraitChance self) { }

        [Restores("Core.NPC.NPCArchetypeGroupSO", ".ctor")]
        public static void ArchetypeGroup_Ctor(NPCArchetypeGroupSO self) { }

        // SpawnPool<T> field initialiser (the only non-default one).
        [Restores("Core.Spawning.Pools.SpawnPool_NPCArchetypeSO", ".ctor")]
        public static void SpawnPoolArchetype_Ctor(SpawnPool_NPCArchetypeSO self) {
            self.IdleWanderDistance = -1;
        }

        [Restores(ARCH, "get_SpawnableSourceSO")]
        public static ScriptableObjectWithGUID Archetype_get_SpawnableSourceSO(NPCArchetypeSO self) => self;

        // The archetype an actor was spawned from (its SpawnedActorComponent.SourceSpawnable).
        [Restores(ARCH, "TryGetArchetype")]
        public static bool Archetype_TryGetArchetype(int a_actorId, out NPCArchetypeSO a_archetype) {
            if (SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent spawned)
                && spawned.SourceSpawnable is NPCArchetypeSO archetype) {
                a_archetype = archetype;
                return true;
            }
            a_archetype = null;
            return false;
        }

        [Restores(ARCH, "TryGetMoodChange")]
        public static bool Archetype_TryGetMoodChange(NPCArchetypeSO self, StatType_Desire a_statType, out float a_moodValue) {
            if (self.MoodOnUnmet.Override) {
                StatType_Desire.MoodValue[] values = OverrideValue<StatType_Desire.MoodValue[]>.__f_m_value(ref self.MoodOnUnmet);
                for (int i = 0; i < values.Length; i++) {
                    StatType_Desire.MoodValue value = values[i];
                    if (value.Stat == a_statType) {
                        a_moodValue = value.Change;
                        return true;
                    }
                }
            }
            a_moodValue = 0f;
            return false;
        }

        [Restores(ARCH, "GetUnmetThreshold")]
        public static float Archetype_GetUnmetThreshold(NPCArchetypeSO self, StatType a_stat, float a_default) {
            if (self.UnmetDesireThreshold.Override) {
                StatType_Desire.MoodValue[] values = OverrideValue<StatType_Desire.MoodValue[]>.__f_m_value(ref self.UnmetDesireThreshold);
                for (int i = 0; i < values.Length; i++) {
                    StatType_Desire.MoodValue value = values[i];
                    if (value.Stat == a_stat) return value.Change;
                }
            }
            return a_default;
        }

        // Visible traits only: a chance that always hits goes to a_always, one that can hit to a_sometimes.
        [Restores(ARCH, "GroupTraits")]
        public static void Archetype_GroupTraits(NPCArchetypeSO self, ref HashSet<NPCArchetypeTraitSO> a_always,
            ref HashSet<NPCArchetypeTraitSO> a_sometimes) {
            NPCArchetypeSO.TraitChance[] chances = self.m_traitChances;
            for (int i = 0; i < chances.Length; i++) {
                NPCArchetypeSO.TraitChance chance = chances[i];
                if (chance.Trait.m_isHidden) continue;
                if (chance.Chance.Value >= chance.Chance.Chance) a_always.Add(chance.Trait);                 // RandomChance.Always
                else if (chance.Chance.Value != 0 && chance.Chance.Chance != 0) a_sometimes.Add(chance.Trait); // !RandomChance.Never
            }
        }

        // ISpawnable: creates the archetype's actor at the position, picks its NPC definition and initialises it.
        [Restores(ARCH, "Spawn")]
        public static Actor Archetype_Spawn(NPCArchetypeSO self, PositionModule.Component.LevelPosition a_levelPosition) {
            // inlined in native: ActorManager.CreateActorWithPosition with every optional argument at its default
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(self.ActorType, a_levelPosition);
            if (NPCDefinitionModule.Component.Components.TryGet(actor.Id, out NPCDefinitionModule.Component definition)) {
                definition.Init(actor.Id, self.NPCDefLibrary, null, false);
                NPCDefinitionModule.Component.Components.Commit(definition, true);
            }
            self.InitSpawnedActor(actor);
            return actor;
        }

        [Restores(ARCH, "InitSpawnedActor")]
        public static void Archetype_InitSpawnedActor(NPCArchetypeSO self, Actor a_actor) {
            if (self.CanHaveTwitchName && SingletonManager<TwitchSDKManager>.Instance
                && SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache != null)
                SingletonManager<TwitchSDKManager>.Instance.m_actorNameCache.TryAssignName(a_actor.Id);

            if (StatModule.Component.Components.TryGet(a_actor.Id, out StatModule.Component stats)) {
                ApplyStatMods(ref stats, self.StatMods);
                StatModule.Component.Components.Commit(stats, true);
            }

            if (NPCTraitModule.Component.Components.TryGet(a_actor.Id, out NPCTraitModule.Component traits)) {
                NPCArchetypeTraitSO.Roll(self.m_traitChances, ref traits);
                NPCTraitModule.Component.Components.Commit(traits, true);
                foreach (NPCArchetypeTraitSO trait in traits.Traits)
                    trait.Apply(a_actor.Id); // inlined in native
            }

            if (FeelingsModule.Component.Components.TryGet(a_actor.Id, out FeelingsModule.Component feelings)) {
                FeelingsModule.Component.__f_m_mood(ref feelings) = self.CustomMoodStart.GetOrElse(0f);
                feelings.Commit(true);
            }

            if (self.m_unlockGuideEntryOnDiscovery && SingletonManager<GameDataManager>.Instance)
                SingletonManager<GameDataManager>.Instance.UnlockGuideEntry(self.m_guideEntry);

            if (GlobalEvents.OnArchetypeSpawned != null) GlobalEvents.OnArchetypeSpawned.Invoke(self, a_actor.Id);
        }

        // ================================================================ NPCArchetypeTraitSO

        [Restores(TSO, ".ctor")]
        public static void TraitSO_Ctor(NPCArchetypeTraitSO self) { }

        // Adds every trait bundle whose chance hits to the component (the list is created on first use, not cleared).
        [Restores(TSO, "Roll")]
        public static void TraitSO_Roll(NPCArchetypeSO.TraitChance[] a_traitChances, ref NPCTraitModule.Component a_traitModule) {
            if (a_traitModule.Traits == null) a_traitModule.Traits = new List<NPCArchetypeTraitSO>();
            if (a_traitChances == null) return;
            for (int i = 0; i < a_traitChances.Length; i++) {
                NPCArchetypeSO.TraitChance chance = a_traitChances[i];
                RandomChance roll = chance.Chance;
                if (Rando.transitory.Next(0, roll.Chance) + 1 <= roll.Value) a_traitModule.Traits.Add(chance.Trait);
            }
        }

        [Restores(TSO, "HasTrait")]
        public static bool TraitSO_HasTrait<T>(NPCArchetypeTraitSO self) where T : Trait {
            Trait[] traits = self.m_traits;
            for (int i = 0; i < traits.Length; i++)
                if (traits[i] is T) return true;
            return false;
        }

        [Restores(TSO, "HasTrait")]
        public static bool TraitSO_HasTrait<T>(NPCArchetypeTraitSO self, ref List<T> a_trait) where T : Trait {
            Trait[] traits = self.m_traits;
            for (int i = 0; i < traits.Length; i++)
                if (traits[i] is T match) a_trait.Add(match);
            return a_trait.Count > 0;
        }

        [Restores(TSO, "Apply")]
        public static void TraitSO_Apply(NPCArchetypeTraitSO self, int a_actorId) {
            Trait[] traits = self.m_traits;
            for (int i = 0; i < traits.Length; i++) traits[i].Apply(a_actorId);
        }

        // ---------------------------------------------------------------- IUIDValidator (forwards to its validator traits)

        [Restores(TSO, "get_UIDValidatorCount")]
        public static int TraitSO_get_UIDValidatorCount(NPCArchetypeTraitSO self) {
            Trait[] traits = self.m_traits;
            int count = 0;
            for (int i = 0; i < traits.Length; i++)
                if (traits[i] is IUIDValidator) count++;
            return count;
        }

        // The a_validatorIndex-th trait that is an IUIDValidator.
        static IUIDValidator TraitSO_GetValidator(NPCArchetypeTraitSO self, int a_validatorIndex) {
            Trait[] traits = self.m_traits;
            int index = 0;
            for (int i = 0; i < traits.Length; i++) {
                if (!(traits[i] is IUIDValidator validator)) continue;
                if (index == a_validatorIndex) return validator;
                index++;
            }
            throw new IndexOutOfRangeException();
        }

        [Restores(TSO, "UIDSourceCount")]
        public static int TraitSO_UIDSourceCount(NPCArchetypeTraitSO self, int a_validatorIndex) =>
            TraitSO_GetValidator(self, a_validatorIndex).UIDSourceCount(0);

        [Restores(TSO, "GetUIDSourceAt")]
        public static IUIDSource TraitSO_GetUIDSourceAt(NPCArchetypeTraitSO self, int a_validatorIndex, int a_index) =>
            TraitSO_GetValidator(self, a_validatorIndex).GetUIDSourceAt(0, a_index);

        [Restores(TSO, "SetUIDSourceAt")]
        public static void TraitSO_SetUIDSourceAt(NPCArchetypeTraitSO self, int a_validatorIndex, int a_index, UID a_uid) =>
            TraitSO_GetValidator(self, a_validatorIndex).SetUIDSourceAt(0, a_index, a_uid);

        // ================================================================ NPCTraitModule.Component

        [Restores(TMC, "SerializeChild")]
        public static void TraitComponent_SerializeChild(ref NPCTraitModule.Component self, Serializer a_serializer) {
            a_serializer.AddListSO(14, ref self.Traits, new List<NPCArchetypeTraitSO>());
        }

        [Restores(TMC, "SetDefaultValues")]
        public static void TraitComponent_SetDefaultValues(ref NPCTraitModule.Component self) { }

        // ================================================================ Trait

        [Restores(TRAIT, ".cctor")]
        public static void Trait_Cctor() {
            Trait.__f_s_hasTraitMarker() = new ProfilerMarker("Trait.HasTrait");
            Trait.__f_s_hasTraitInternalMarker() = new ProfilerMarker("Trait.HasTraitInternal");
        }

        [Restores(TRAIT, ".ctor")]
        public static void Trait_Ctor(Trait self) { }

        [Restores(TRAIT, "Apply")]
        public static void Trait_Apply(Trait self, int a_actorId) { }

        // Collects the actor's traits of type T straight from its trait component (uncached).
        [Restores(TRAIT, "HasTrait")]
        public static bool Trait_HasTrait<T>(int a_actorId, ref List<T> a_traits) where T : Trait {
            using (Trait.__f_s_hasTraitMarker().Auto()) {
                if (NPCTraitModule.Component.Components.TryGet(a_actorId, out NPCTraitModule.Component component) && component.Traits != null) {
                    foreach (NPCArchetypeTraitSO trait in component.Traits)
                        trait.HasTrait<T>(ref a_traits);
                }
                return a_traits.Count > 0;
            }
        }

        // Same answer from the per-actor RuntimeTraitData cache.
        [Restores(TRAIT, "HasTraitInternal")]
        public static bool Trait_HasTraitInternal<T>(int a_actorId, ref List<T> a_traits) where T : Trait {
            using (Trait.__f_s_hasTraitInternalMarker().Auto()) {
                if (!RuntimeTraitData.Instance[a_actorId].HasTrait<T>(out List<Trait> cached)) return false;
                foreach (Trait trait in cached)
                    if (trait is T match) a_traits.Add(match);
                return a_traits.Count > 0;
            }
        }
    }

    // Trait_ItemPriority (+ItemQuery): which items an NPC accepts. A trait either lists specific items or a set of
    // queries (category, then tier and tags); an actor without the trait accepts everything.
    public static class RestoredTraitsItemPriority {
        const string TIP = "Core.NPC.Traits.Trait_ItemPriority";
        const string QUERY = "Core.NPC.Traits.Trait_ItemPriority/ItemQuery";

        [Restores(TIP, ".ctor")]
        public static void ItemPriority_Ctor(Trait_ItemPriority self) { }

        [Restores(TIP, "MatchesSpecificItems")]
        public static bool ItemPriority_MatchesSpecificItems(Trait_ItemPriority self, ItemActorType a_item) =>
            self.SpecificItems.Contains(a_item);

        // Returns whether this trait has an opinion on the item; a_result is that opinion.
        [Restores(TIP, "CanAcceptItem", IsStatic = false)]
        public static bool ItemPriority_CanAcceptItem(Trait_ItemPriority self, ItemActorType a_item, out bool a_result) {
            if (self.SpecificItems.Length != 0) {
                a_result = self.SpecificItems.Contains(a_item);
                return true;
            }
            Trait_ItemPriority.ItemQuery[] queries = Trait_ItemPriority.__f_m_queries(self);
            for (int i = 0; i < queries.Length; i++) {
                Trait_ItemPriority.ItemQuery query = queries[i];
                if (query.Evaluate(a_item, out a_result)) return true; // inlined in native
            }
            a_result = false;
            return false;
        }

        // Every trait with an opinion must accept; no opinion at all accepts.
        [Restores(TIP, "CanAcceptItem", IsStatic = true)]
        public static bool ItemPriority_CanAcceptItem(List<Trait_ItemPriority> a_traits, ItemActorType a_item) {
            bool any = false;
            bool accepted = false;
            foreach (Trait_ItemPriority trait in a_traits) {
                if (!trait.CanAcceptItem(a_item, out bool result)) continue;
                if (any) accepted &= result;
                else {
                    any = true;
                    accepted = result;
                }
            }
            return any ? accepted : true;
        }

        [Restores(TIP, "CanAcceptItem", IsStatic = true)]
        public static bool ItemPriority_CanAcceptItem(int a_actorId, ItemActorType a_item) {
            using (ThreadSafeListPool<Trait_ItemPriority>.Get(out List<Trait_ItemPriority> traits)) {
                if (!Trait.HasTraitInternal<Trait_ItemPriority>(a_actorId, ref traits)) return true;
                return Trait_ItemPriority.CanAcceptItem(traits, a_item);
            }
        }

        // Any of the items is accepted.
        [Restores(TIP, "CanAcceptItem", IsStatic = true)]
        public static bool ItemPriority_CanAcceptItem(int a_actorId, IEnumerable<ItemActorType> a_items) {
            using (ThreadSafeListPool<Trait_ItemPriority>.Get(out List<Trait_ItemPriority> traits)) {
                if (!Trait.HasTraitInternal<Trait_ItemPriority>(a_actorId, ref traits)) return true;
                foreach (Trait_ItemPriority trait in traits)
                    if (Trait_ItemPriority.ContainsAny(trait.SpecificItems, a_items)) return true;
                foreach (ItemActorType item in a_items)
                    if (Trait_ItemPriority.CanAcceptItem(traits, item)) return true;
                return false;
            }
        }

        [Restores(TIP, "ContainsAny")]
        public static bool ItemPriority_ContainsAny(ItemActorType[] a_list, IEnumerable<ItemActorType> a_toCheck) {
            if (a_list == null) return false;
            foreach (ItemActorType item in a_toCheck)
                if (a_list.Contains(item)) return true;
            return false;
        }

        // ---------------------------------------------------------------- ItemQuery

        // false = the query does not apply to the item's category; otherwise a_result = tier and tags match.
        [Restores(QUERY, "Evaluate")]
        public static bool ItemQuery_Evaluate(ref Trait_ItemPriority.ItemQuery self, ItemActorType a_item, out bool a_result) {
            a_result = false;
            if (!self.CheckCategory(a_item)) return false;
            a_result = self.CheckTier(a_item) && self.CheckTags(a_item);
            return true;
        }

        // An empty tag list or an empty group passes; otherwise the item must carry every tag of one group.
        [Restores(QUERY, "CheckTags")]
        public static bool ItemQuery_CheckTags(ref Trait_ItemPriority.ItemQuery self, ItemActorType a_item) {
            Trait_ItemPriority.TagGroup[] groups = self.Tags;
            if (groups == null || groups.Length == 0) return true;
            for (int i = 0; i < groups.Length; i++) {
                ItemTag[] tags = groups[i].Tags;
                if (tags == null || tags.Length == 0) return true;
                if (a_item.ItemTags.ContainsAll(tags)) return true;
            }
            return false;
        }

        [Restores(QUERY, "CheckTier")]
        public static bool ItemQuery_CheckTier(ref Trait_ItemPriority.ItemQuery self, ItemActorType a_item) {
            int[] tiers = self.Tiers;
            if (tiers == null || tiers.Length == 0) return true;
            for (int i = 0; i < tiers.Length; i++)
                if (a_item.Tier == tiers[i]) return true;
            return false;
        }

        [Restores(QUERY, "CheckCategory")]
        public static bool ItemQuery_CheckCategory(ref Trait_ItemPriority.ItemQuery self, ItemActorType a_item) {
            ItemCategoryRef[] categories = self.ItemCategory;
            if (categories == null || categories.Length == 0) return true;
            for (int i = 0; i < categories.Length; i++)
                if (a_item.ItemCategory.Equals(categories[i])) return true;
            return false;
        }
    }

    // The small Trait_* types. "Apply" traits change a component once when the archetype is spawned; the others are
    // static queries over the actor's cached traits of that type (Trait.HasTraitInternal).
    public static class RestoredTraitsTypes {
        const string NS = "Core.NPC.Traits.";

        // ================================================================ Apply traits

        [Restores(NS + "Trait_AddStinkProvider", ".ctor")]
        public static void AddStinkProvider_Ctor(Trait_AddStinkProvider self) { }

        [Restores(NS + "Trait_AddStinkProvider", "Apply")]
        public static void AddStinkProvider_Apply(Trait_AddStinkProvider self, int a_actorId) {
            var component = new StinkProviderModule.Component { ActorId = a_actorId };
            StinkProviderModule.Component.Components.Add(a_actorId, component, false, false);
        }

        [Restores(NS + "Trait_MinStink", ".ctor")]
        public static void MinStink_Ctor(Trait_MinStink self) { }

        [Restores(NS + "Trait_MinStink", "Apply")]
        public static void MinStink_Apply(Trait_MinStink self, int a_actorId) {
            if (!StinkReceiverModule.Component.Components.TryGet(a_actorId, out StinkReceiverModule.Component component)) return;
            // inlined in native: component.SetMinStink(m_amount)
            StinkReceiverModule.Component.__f_m_minStinkAmount(ref component) = Trait_MinStink.__f_m_amount(self);
            component.CleanState = StinkReceiverModule.Component.ECleanState.RequiresClean;
            component.Commit(true);
        }

        [Restores(NS + "Trait_MoveSpeed", ".ctor")]
        public static void MoveSpeed_Ctor(Trait_MoveSpeed self) { }

        [Restores(NS + "Trait_MoveSpeed", "Apply")]
        public static void MoveSpeed_Apply(Trait_MoveSpeed self, int a_actorId) {
            if (!MoveableModule.Component.Components.TryGet(a_actorId, out MoveableModule.Component component)) return;
            component.AddSpeedMultiplier(Trait_MoveSpeed.__f_m_modifier(self));
            component.Commit(true);
        }

        [Restores(NS + "Trait_Emit", ".ctor")]
        public static void Emit_Ctor(Trait_Emit self) { }

        [Restores(NS + "Trait_Emit", "Apply")]
        public static void Emit_Apply(Trait_Emit self, int a_actorId) {
            if (!GridEmitModuleProvider.Component.Components.TryGet(a_actorId, out GridEmitModuleProvider.Component component)) return;
            if (Trait_Emit.__f_m_mode(self) != Trait_Emit.EMode.Add) throw new ArgumentOutOfRangeException();
            if (component.AddEmission(self.Emit, false)) component.Commit(true);
        }

        [Restores(NS + "Trait_StatMod", ".ctor")]
        public static void StatMod_Ctor(Trait_StatMod self) { }

        [Restores(NS + "Trait_StatMod", "Apply")]
        public static void StatMod_Apply(Trait_StatMod self, int a_actorId) {
            if (!StatModule.Component.Components.TryGet(a_actorId, out StatModule.Component component)) return;
            RestoredTraits.ApplyStatMods(ref component, self.StatMods);
            StatModule.Component.Components.Commit(component, true);
        }

        [Restores(NS + "Trait_Wallet", ".ctor")]
        public static void Wallet_Ctor(Trait_Wallet self) { }

        [Restores(NS + "Trait_Wallet", "Apply")]
        public static void Wallet_Apply(Trait_Wallet self, int a_actorId) {
            if (!WalletModule.Component.Components.TryGet(a_actorId, out WalletModule.Component component)) return;
            int size = Trait_Wallet.__f_m_walletSize(self);
            component.SetCount(size, size); // inlined in native
            component.Commit(true);
        }

        // ================================================================ Marker traits (constructors only)

        [Restores(NS + "Trait_NoBins", ".ctor")]
        public static void NoBins_Ctor(Trait_NoBins self) { }

        [Restores(NS + "Trait_Wander", ".ctor")]
        public static void Wander_Ctor(Trait_Wander self) { }

        [Restores(NS + "Trait_WanderDistance", ".ctor")]
        public static void WanderDistance_Ctor(Trait_WanderDistance self) { }

        // ================================================================ Trait_Bag

        [Restores(NS + "Trait_Bag", ".ctor")]
        public static void Bag_Ctor(Trait_Bag self) { }

        // The bag slots of the actor's first bag trait.
        [Restores(NS + "Trait_Bag", "TryGetBagsFromTrait")]
        public static bool Bag_TryGetBagsFromTrait(int a_actorId, out BagModule.BagSlot[] a_slots) {
            a_slots = null;
            using (ThreadSafeListPool<Trait_Bag>.Get(out List<Trait_Bag> traits)) {
                if (!Trait.HasTraitInternal<Trait_Bag>(a_actorId, ref traits)) return false;
                a_slots = Trait_Bag.__f_m_bagSlots(traits[0]);
                return true;
            }
        }

        // ================================================================ Trait_BinSearchRange

        [Restores(NS + "Trait_BinSearchRange", ".ctor")]
        public static void BinSearchRange_Ctor(Trait_BinSearchRange self) { }

        // The largest range among the actor's traits, or the radius passed in when it has none.
        [Restores(NS + "Trait_BinSearchRange", "TryGetRange")]
        public static int BinSearchRange_TryGetRange(int a_agentId, int a_currentRadius) {
            using (ThreadSafeListPool<Trait_BinSearchRange>.Get(out List<Trait_BinSearchRange> traits)) {
                if (!Trait.HasTraitInternal<Trait_BinSearchRange>(a_agentId, ref traits)) return a_currentRadius;
                int range = 0;
                for (int i = 0; i < traits.Count; i++) {
                    int traitRange = Trait_BinSearchRange.__f_m_range(traits[i]);
                    if (range <= traitRange) range = traitRange;
                }
                return range;
            }
        }

        // ================================================================ Trait_Cooldowns

        [Restores(NS + "Trait_Cooldowns", ".ctor")]
        public static void Cooldowns_Ctor(Trait_Cooldowns self) {
            Trait_Cooldowns.__f_m_cooldownOnSuccess(self) = IntRef.FromUnityGUID("14c65d06db5ca59b5eba1a1ce755170a", "4cb58d71e421a46231bf33cf206ee9af");
            Trait_Cooldowns.__f_m_cooldownOnFailure(self) = IntRef.FromUnityGUID("14c65d06db5ca59b5eba1a1ce755170a", "45c21c51b581d96c92babff7f865bba5");
        }

        // The first matching trait (by action archetype and logic group) that overrides the cooldown for this
        // completion state supplies it.
        [Restores(NS + "Trait_Cooldowns", "TryGetCooldown")]
        public static bool Cooldowns_TryGetCooldown(int a_actorId, ref ScheduleModule.Component.HistoryInfo a_history,
            LogicComponent.ECompleteState a_state, out int a_cooldownAmount) {
            a_cooldownAmount = -1;
            using (ThreadSafeListPool<Trait_Cooldowns>.Get(out List<Trait_Cooldowns> traits)) {
                if (!Trait.HasTraitInternal<Trait_Cooldowns>(a_actorId, ref traits)) return false;
                LogicGroup logicGroup = null;
                if (a_history.Action.TryResolveVariableGroup(out LogicGroup.VariableGroup variableGroup)) logicGroup = variableGroup.Group;
                foreach (Trait_Cooldowns trait in traits) {
                    ActionArchetype[] archetypes = Trait_Cooldowns.__f_m_archetypes(trait);
                    if (archetypes != null && archetypes.Length != 0 && !archetypes.Contains(a_history.Action.Archetype)) continue;
                    if (logicGroup) {
                        LogicGroup[] groups = Trait_Cooldowns.__f_m_logicGroups(trait);
                        if (groups != null && groups.Length != 0 && !groups.Contains(logicGroup)) continue;
                    }
                    switch (a_state) {
                        case LogicComponent.ECompleteState.Unknown:
                        case LogicComponent.ECompleteState.Cancelled:
                            continue;
                        case LogicComponent.ECompleteState.Success:
                            if (!Trait_Cooldowns.__f_m_modifySuccessCooldown(trait)) continue;
                            a_cooldownAmount = DataSourceValue<int>.GetOrElse(Trait_Cooldowns.__f_m_cooldownOnSuccess(trait), 5);
                            return true;
                        case LogicComponent.ECompleteState.Fail:
                            if (!Trait_Cooldowns.__f_m_modifyFailureCooldown(trait)) continue;
                            a_cooldownAmount = DataSourceValue<int>.GetOrElse(Trait_Cooldowns.__f_m_cooldownOnFailure(trait), 5);
                            return true;
                        default:
                            throw new ArgumentOutOfRangeException("a_state", a_state, null);
                    }
                }
                return false;
            }
        }

        // ================================================================ Trait_CustomAction

        [Restores(NS + "Trait_CustomAction", ".ctor")]
        public static void CustomAction_Ctor(Trait_CustomAction self) { }

        // Offers each trait's standalone action (self actions only) unless it is on cooldown.
        [Restores(NS + "Trait_CustomAction", "GetCustomActions")]
        public static void CustomAction_GetCustomActions(int a_actorId, ActionMap a_activeActionMap, CalendarTime a_time,
            ref PotentialAction.Collection a_collection, ref ScheduleModule.Component a_scheduleC) {
            using (ThreadSafeListPool<Trait_CustomAction>.Get(out List<Trait_CustomAction> traits)) {
                if (!Trait.HasTraitInternal<Trait_CustomAction>(a_actorId, ref traits)) return;
                foreach (Trait_CustomAction trait in traits) {
                    if (!trait.Action) continue;
                    ActionsModule.ActionDefinition action = trait.Action.Logic;
                    if (a_scheduleC.IsOnCooldown(a_scheduleC.ActorId, action, a_time, true, true)) continue;
                    if (action.ActorPermissions != ActionsModule.ActionDefinition.EActionPermissions.Self) {
                        Debug.LogException(new Exception("Non-self actions currently not supported"));
                        continue;
                    }
                    ScheduleSystemUtils.TryGetPotentialActions(a_actorId, a_actorId, a_activeActionMap, action, a_time, ref a_collection);
                }
            }
        }

        // ================================================================ Trait_IgnoreFeeling

        [Restores(NS + "Trait_IgnoreFeeling", ".ctor")]
        public static void IgnoreFeeling_Ctor(Trait_IgnoreFeeling self) { }

        [Restores(NS + "Trait_IgnoreFeeling", "IgnoreFeeling")]
        public static bool IgnoreFeeling_IgnoreFeeling(int a_agentId, FeelingRef a_feeling) {
            using (ThreadSafeListPool<Trait_IgnoreFeeling>.Get(out List<Trait_IgnoreFeeling> traits)) {
                if (!Trait.HasTraitInternal<Trait_IgnoreFeeling>(a_agentId, ref traits)) return false;
                foreach (Trait_IgnoreFeeling trait in traits) {
                    FeelingRef[] feelings = Trait_IgnoreFeeling.__f_m_feelings(trait);
                    for (int i = 0; i < feelings.Length; i++)
                        if (feelings[i].Equals(a_feeling)) return true;
                }
                return false;
            }
        }

        // ================================================================ Trait_ModifyFeeling

        [Restores(NS + "Trait_ModifyFeeling", ".ctor")]
        public static void ModifyFeeling_Ctor(Trait_ModifyFeeling self) { }

        [Restores(NS + "Trait_ModifyFeeling", "TryModifyFeeling")]
        public static bool ModifyFeeling_TryModifyFeeling(int a_agentId, int a_ownerId, FeelingRef a_feeling, out FeelingRef a_modifiedFeeling) {
            a_modifiedFeeling = default;
            using (ThreadSafeListPool<Trait_ModifyFeeling>.Get(out List<Trait_ModifyFeeling> traits)) {
                if (!Trait.HasTraitInternal<Trait_ModifyFeeling>(a_agentId, ref traits)) return false;
                foreach (Trait_ModifyFeeling trait in traits) {
                    PersonalisedFeeling[] feelings = Trait_ModifyFeeling.__f_m_feelings(trait);
                    for (int i = 0; i < feelings.Length; i++) {
                        PersonalisedFeeling feeling = feelings[i];
                        if (feeling.TryModifyFeeling(a_agentId, a_ownerId, a_feeling, out a_modifiedFeeling)) return true;
                    }
                }
                return false;
            }
        }

        // ================================================================ Trait_ModifyWeight

        [Restores(NS + "Trait_ModifyWeight", ".ctor")]
        public static void ModifyWeight_Ctor(Trait_ModifyWeight self) { }

        // The multiplier of the first trait whose condition holds for (actor, owner).
        [Restores(NS + "Trait_ModifyWeight", "TryGetCustomWeight")]
        public static bool ModifyWeight_TryGetCustomWeight(int a_actorId, int a_ownerId, out float a_multiplier) {
            a_multiplier = 0f;
            if (!RuntimeTraitData.Instance[a_actorId].HasTrait<Trait_ModifyWeight>(out List<Trait> traits)) return false;
            foreach (Trait trait in traits) {
                if (!(trait is Trait_ModifyWeight modify)) continue;
                if (!Trait_ModifyWeight.__f_Condition(modify)) continue;
                // inlined in native: ConditionSO.Evaluate(int, int)
                if (!Trait_ModifyWeight.__f_Condition(modify).Condition.Group.Evaluate(a_actorId, a_ownerId)) continue;
                a_multiplier = Trait_ModifyWeight.__f_m_multiplier(modify);
                return true;
            }
            return false;
        }

        // ================================================================ Trait_PurchaseCostModifier

        [Restores(NS + "Trait_PurchaseCostModifier", ".ctor")]
        public static void PurchaseCostModifier_Ctor(Trait_PurchaseCostModifier self) { }

        [Restores(NS + "Trait_PurchaseCostModifier", "TryModify")]
        public static bool PurchaseCostModifier_TryModify(int a_actorId, ItemActorType a_target, out float a_modifier) {
            a_modifier = 1f;
            using (ThreadSafeListPool<Trait_PurchaseCostModifier>.Get(out List<Trait_PurchaseCostModifier> traits)) {
                if (!Trait.HasTraitInternal<Trait_PurchaseCostModifier>(a_actorId, ref traits)) return false;
                foreach (Trait_PurchaseCostModifier trait in traits) {
                    Trait_PurchaseCostModifier.Modifiers[] modifiers = Trait_PurchaseCostModifier.__f_m_modifiersArray(trait);
                    for (int i = 0; i < modifiers.Length; i++) {
                        Trait_PurchaseCostModifier.Modifiers modifier = modifiers[i];
                        if (!modifier.IsMatch(a_target)) continue;
                        a_modifier = modifier.Modifier;
                        return true;
                    }
                }
                return false;
            }
        }

        // Every non-empty filter (items, tags, tiers) must match.
        [Restores(NS + "Trait_PurchaseCostModifier/Modifiers", "IsMatch")]
        public static bool PurchaseCostModifiers_IsMatch(ref Trait_PurchaseCostModifier.Modifiers self, ItemActorType a_type) {
            if (self.Item != null && self.Item.Length > 0 && !self.Item.Contains(a_type)) return false;
            if (self.Tags != null && self.Tags.Length > 0 && !self.Tags.ContainsAny(a_type.ItemTags)) return false;
            if (self.Tiers != null && self.Tiers.Length > 0 && !self.Tiers.Contains(a_type.Tier)) return false;
            return true;
        }

        // ================================================================ Trait_Reaction

        [Restores(NS + "Trait_Reaction", ".ctor")]
        public static void Reaction_Ctor(Trait_Reaction self) { }

        // The reactions the actor's Add-mode traits contribute.
        [Restores(NS + "Trait_Reaction", "TryGetReactions")]
        public static void Reaction_TryGetReactions(int a_actorId, ref HashSet<ReactionSO.Ref> a_reactions) {
            using (ThreadSafeListPool<Trait_Reaction>.Get(out List<Trait_Reaction> traits)) {
                if (!Trait.HasTraitInternal<Trait_Reaction>(a_actorId, ref traits)) return;
                foreach (Trait_Reaction trait in traits) {
                    if (Trait_Reaction.__f_m_mode(trait) != Trait_Reaction.EMode.Add) continue;
                    if (!trait.ReactionToAdd.Reaction) continue;
                    a_reactions.Add(trait.ReactionToAdd);
                }
            }
        }

        // false = the reaction is blocked by a trait; a Replace trait swaps it (a_isModified).
        [Restores(NS + "Trait_Reaction", "TryModifyReaction")]
        public static bool Reaction_TryModifyReaction(int a_actorId, ReactionSO a_reaction, out bool a_isModified, out ReactionSO a_modifiedReaction) {
            a_isModified = false;
            a_modifiedReaction = a_reaction;
            using (ThreadSafeListPool<Trait_Reaction>.Get(out List<Trait_Reaction> traits)) {
                if (!Trait.HasTraitInternal<Trait_Reaction>(a_actorId, ref traits)) return true;
                foreach (Trait_Reaction trait in traits) {
                    if (trait.Reaction != a_reaction) continue;
                    switch (Trait_Reaction.__f_m_mode(trait)) {
                        case Trait_Reaction.EMode.Add:
                            continue;
                        case Trait_Reaction.EMode.Block:
                            return false;
                        case Trait_Reaction.EMode.Replace:
                            a_isModified = true;
                            a_modifiedReaction = trait.ReplacedReaction;
                            return true;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
                return true;
            }
        }

        [Restores(NS + "Trait_Reaction", "UIDSourceCount")]
        public static int Reaction_UIDSourceCount(Trait_Reaction self, int a_validatorIndex) =>
            Trait_Reaction.__f_m_mode(self) == Trait_Reaction.EMode.Add ? 1 : 0;

        [Restores(NS + "Trait_Reaction", "GetUIDSourceAt")]
        public static IUIDSource Reaction_GetUIDSourceAt(Trait_Reaction self, int a_validatorIndex, int a_index) {
            if (Trait_Reaction.__f_m_mode(self) != Trait_Reaction.EMode.Add) throw new IndexOutOfRangeException();
            return self.ReactionToAdd;
        }

        [Restores(NS + "Trait_Reaction", "SetUIDSourceAt")]
        public static void Reaction_SetUIDSourceAt(Trait_Reaction self, int a_validatorIndex, int a_index, UID a_uid) {
            if (Trait_Reaction.__f_m_mode(self) != Trait_Reaction.EMode.Add) throw new IndexOutOfRangeException();
            ReactionSO.Ref.__f_m_id(ref self.ReactionToAdd) = a_uid; // inlined in native: ReactionToAdd.ID = a_uid
        }
    }

    // Tiny leaves outside the area (Core.Feelings has no owner in this pass): Trait_ModifyFeeling and the archetype's
    // CustomFeelings do nothing while these two are placeholders.
    public static class RestoredTraitsFeelings {
        // A personalised feeling replaces its source feeling by the first conditional feeling whose condition holds.
        [Restores("Core.Feelings.PersonalisedFeeling", "TryModifyFeeling")]
        public static bool PersonalisedFeeling_TryModifyFeeling(ref PersonalisedFeeling self, int a_agentId, int a_ownerId,
            FeelingRef a_feeling, out FeelingRef a_modifiedFeeling) {
            a_modifiedFeeling = default;
            if (!PersonalisedFeeling.__f_m_feeling(ref self).Equals(a_feeling)) return false;
            PersonalisedFeeling.ConditionalFeeling[] conditions = PersonalisedFeeling.__f_m_conditions(ref self);
            for (int i = 0; i < conditions.Length; i++) {
                PersonalisedFeeling.ConditionalFeeling condition = conditions[i];
                if (condition.TryModifyFeeling(a_agentId, a_ownerId, out a_modifiedFeeling)) return true;
            }
            return false;
        }

        // No condition always passes.
        [Restores("Core.Feelings.PersonalisedFeeling/ConditionalFeeling", "TryModifyFeeling")]
        public static bool ConditionalFeeling_TryModifyFeeling(ref PersonalisedFeeling.ConditionalFeeling self, int a_agentId,
            int a_ownerId, out FeelingRef a_feeling) {
            Core.Conditions.ConditionSO condition = PersonalisedFeeling.ConditionalFeeling.__f_Condition(ref self);
            if (condition && !condition.Condition.Group.Evaluate(a_agentId, a_ownerId)) { // inlined: ConditionSO.Evaluate(int, int)
                a_feeling = default;
                return false;
            }
            a_feeling = PersonalisedFeeling.ConditionalFeeling.__f_Feeling(ref self);
            return true;
        }
    }
}
