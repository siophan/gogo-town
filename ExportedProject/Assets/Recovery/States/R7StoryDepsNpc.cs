using System.Collections.Generic;
using Core.Achievements;
using Core.Actors.Tags;
using Core.Serialization;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Actors.Wander;
using Core.Bags;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Produce;
using Core.Story;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/NPCDefSO.txt, DisabledActors.txt.
    public static class R7StoryDepsNpc
    {
        const string DEF = "Core.NPC.NPCDefSO";
        const string DA = "Core.Actors.DisabledActors";

        // =====================================================================================
        // NPCDefSO
        // =====================================================================================
        [Restores(DEF, ".ctor")]
        public static void Def_Ctor(NPCDefSO self)
        {
            self.m_showInCollections = true;
            self.m_iconGenSeedOverride = -1;
        }

        [Restores(DEF, "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool Def_ShowInCollections(NPCDefSO self) => self.m_showInCollections;

        [Restores(DEF, "OnDiscovered")]
        public static void Def_OnDiscovered(NPCDefSO self, int a_discoveredBy) { }

        [Restores(DEF, "Core.Story.IStoryOwner.get_SOSourceId")]
        public static UID Def_SOSourceId(NPCDefSO self) => self.GUID;

        [Restores(DEF, "get_IconGenSeedOverride")]
        public static int Def_IconGenSeedOverride(NPCDefSO self)
        {
            if (self.m_iconGenSeedOverride >= 0) return self.m_iconGenSeedOverride;
            return self.GetHashCode();
        }

        [Restores(DEF, "get_SpawnableSourceSO")]
        public static ScriptableObjectWithGUID Def_SpawnableSourceSO(NPCDefSO self) => self;

        [Restores(DEF, "UIDSourceCount")]
        public static int Def_UIDSourceCount(NPCDefSO self, int a_validatorIndex)
        {
            BagModule.BagSlot[] bags = self.m_bags;
            if (bags == null) return -1;
            return bags.Length;
        }

        [Restores(DEF, "GetUIDSourceAt")]
        public static IUIDSource Def_GetUIDSourceAt(NPCDefSO self, int a_validatorIndex, int a_index)
        {
            return self.m_bags[a_index];
        }

        [Restores(DEF, "SetUIDSourceAt")]
        public static void Def_SetUIDSourceAt(NPCDefSO self, int a_validatorIndex, int a_index, UID a_uid)
        {
            BagModule.BagSlot slot = self.m_bags[a_index];
            BagModule.BagSlot.__f_m_id(ref slot) = a_uid;
            self.m_bags[a_index] = slot;
        }

        [Restores(DEF, "InitName")]
        public static void Def_InitName(NPCDefSO self, int a_actorId)
        {
            if (!ActorComponent.Components.TryGet(a_actorId, out ActorComponent actor))
                throw new System.Exception(string.Format("{0} is missing an actor component, this is bad", a_actorId));
            actor.CustomName = self.m_entityName;
            ActorComponent.Components.Commit(actor, true);
        }

        [Restores(DEF, "InitDialogue")]
        public static void Def_InitDialogue(NPCDefSO self, int a_actorId)
        {
            if (self.m_dialogue == null || self.m_dialogue.Length == 0) return;
            if (!DialogueModule.Component.Components.TryGet(a_actorId, out DialogueModule.Component dialogue)) return;
            DialogueSO[] list = self.m_dialogue;
            for (int i = 0; i < list.Length; i++)
            {
                DialogueModule.Component.__f_m_dialogues(ref dialogue).Add(list[i]);
                dialogue.UpdatePromptState();
            }
            DialogueModule.Component.Components.Commit(dialogue, true);
        }

        [Restores(DEF, "InitStory")]
        public static void Def_InitStory(NPCDefSO self, int a_actorId)
        {
            if (self.m_joinTownStory == null) return;
            Story story = self.m_joinTownStory;
            Story overrideStory = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData).m_overrideTownieStory;
            if (overrideStory != null) story = overrideStory;
            if (!SingletonManager<StoryManager>.Instance.IsComplete(story, self, a_actorId))
                SingletonManager<StoryManager>.Instance.Begin(story, self, a_actorId);
        }

        [Restores(DEF, "SpawnNoStory")]
        public static Actor Def_SpawnNoStory(NPCDefSO self, PositionModule.Component.LevelPosition a_levelPosition)
            => self.CreateActor(a_levelPosition, true);

        [Restores(DEF, "Spawn")]
        public static Actor Def_Spawn(NPCDefSO self, PositionModule.Component.LevelPosition a_levelPosition)
            => self.CreateActor(a_levelPosition, false);

        [Restores(DEF, "CreateActor")]
        public static Actor Def_CreateActor(NPCDefSO self, PositionModule.Component.LevelPosition a_levelPosition, bool a_ignoreStory)
        {
            GlobalVars_Actors vars = GlobalVariableManager.Get<GlobalVars_Actors>();
            ActorManager manager = SingletonManager<ActorManager>.s_instance;
            Actor actor = manager.CreateActorWithPosition(vars.TownieActorType, a_levelPosition, -1, null, "", -1, false, false, false, 0);
            if (NPCDefinitionModule.Component.Components.TryGet(Actor.__f_m_id(actor), out NPCDefinitionModule.Component npc))
            {
                npc.Init(Actor.__f_m_id(actor), null, self, a_ignoreStory);
                NPCDefinitionModule.Component.Components.Commit(npc, true);
            }
            return actor;
        }

        [Restores(DEF, "AddToTown")]
        public static void Def_AddToTown(int a_actorId)
        {
            if (!SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent _)) return;
            SpawnedActorComponent.Components.Remove(a_actorId, true);
            AgendaEventActorComponent.Components.Remove(a_actorId, true);
            if (ActorSchedule.Component.Components.TryGet(a_actorId, out ActorSchedule.Component schedule))
            {
                schedule.InjectedSchedules = null;
                schedule.OnlyUseInjectedSchedules = false;
                ActorSchedule.Component.Components.Commit(schedule, true);
            }
            StatModule.Component.SetWeightsDirty(a_actorId);
            WanderModule.Component.ClearAllWanderTargets(a_actorId);
            GameEvent_Actor.Trigger("NPC_JOINED_TOWN", a_actorId);
            if (!NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npc)) return;
            NPCDefSO def = npc.m_npcDef;
            if (def == null) return;
            GlobalVars_Achievements achievements = GlobalVariableManager.Get<GlobalVars_Achievements>();
            Singleton<AchievementStats>.Instance.AddValue(-1, achievements.TownieUnlock, def, 1);
            if (def.m_joinReward == null || def.m_joinReward.Length == 0) return;
            for (int i = 0; i < def.m_joinReward.Length; i++)
                def.m_joinReward[i].Spawn(a_actorId);
        }

        [Restores(DEF, "TryGetTownie")]
        public static bool Def_TryGetTownie(int a_actorId, out NPCDefSO a_def)
        {
            a_def = null;
            ActorManager manager = SingletonManager<ActorManager>.s_instance;
            if (!manager.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!(Actor.__f_m_actorType(actor) is AgentActorType agentType)) return false;
            EActorTag[] tags = agentType.m_tags;
            for (int i = 0; i < tags.Length; i++)
                if (tags[i] == EActorTag.Tourist) return false;
            if (!NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npc)) return false;
            a_def = npc.m_npcDef;
            return a_def != null;
        }

        // =====================================================================================
        // DisabledActors
        // =====================================================================================
        [Restores(DA, "DisableActor")]
        public static void DA_DisableActor(int a_actorId, bool a_includeChildren)
        {
            DisabledActors.SetActorComponent(a_actorId, false, a_includeChildren);
            DisabledActors.SetActions(a_actorId, true, a_includeChildren);
            VisualModule.Component.ShowHide(a_actorId, false, a_includeChildren);
        }

        [Restores(DA, "EnableActor")]
        public static void DA_EnableActor(int a_actorId, bool a_includeChildren)
        {
            DisabledActors.SetActorComponent(a_actorId, true, a_includeChildren);
            DisabledActors.SetActions(a_actorId, false, a_includeChildren);
            VisualModule.Component.ShowHide(a_actorId, true, a_includeChildren);
        }

        [Restores(DA, "SetActorComponent")]
        public static void DA_SetActorComponent(int a_actorId, bool a_value, bool a_includeChildren)
        {
            if (ActorComponent.Components.TryGet(a_actorId, out ActorComponent actor))
            {
                actor.IsActive = a_value;
                actor.Commit(true);
            }
            if (!a_includeChildren) return;
            ActorManager manager = SingletonManager<ActorManager>.Instance;
            if (!manager.m_actors.TryGetValue(a_actorId, out Actor a)) return;
            foreach (int child in Actor.__f_m_children(a))
                DisabledActors.SetActorComponent(child, a_value, true);
        }

        [Restores(DA, "EnableActions")]
        public static void DA_EnableActions(int a_actorId, bool a_includeChildren) => DisabledActors.SetActions(a_actorId, false, a_includeChildren);

        [Restores(DA, "DisableActions")]
        public static void DA_DisableActions(int a_actorId, bool a_includeChildren) => DisabledActors.SetActions(a_actorId, true, a_includeChildren);

        [Restores(DA, "SetActions")]
        public static void DA_SetActions(int a_actorId, bool a_isDisabled, bool a_includeChildren)
        {
            if (ActionsModule.Component.Components.TryGet(a_actorId, out ActionsModule.Component actions))
            {
                actions.Disabled = a_isDisabled;
                actions.Commit(true);
                SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
                info.SetDisabledState(a_actorId, a_isDisabled);
            }
            if (!a_includeChildren) return;
            ActorManager manager = SingletonManager<ActorManager>.Instance;
            if (!manager.m_actors.TryGetValue(a_actorId, out Actor a)) return;
            foreach (int child in Actor.__f_m_children(a))
                DisabledActors.SetActions(child, a_isDisabled, true);
        }

        [Restores(DA, "ShowVisual")]
        public static void DA_ShowVisual(int a_actorId, bool a_includeChildren) => VisualModule.Component.ShowHide(a_actorId, true, a_includeChildren);

        [Restores(DA, "HideVisual")]
        public static void DA_HideVisual(int a_actorId, bool a_includeChildren) => VisualModule.Component.ShowHide(a_actorId, false, a_includeChildren);

        // =====================================================================================
        // TagsComponent
        // =====================================================================================
        const string TAGS = "Core.Actors.Components.TagsComponent";

        [Restores(TAGS, "Serialize")]
        public static void Tags_Serialize(ref TagsComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(TAGS, "SerializeChild")]
        public static void Tags_SerializeChild(ref TagsComponent self, Serializer a_serializer)
        {
            if (!a_serializer.IsNetworking) return;
            a_serializer.AddListSO(0, ref TagsComponent.__f_m_tags(ref self), new List<TagSO>());
        }

        [Restores(TAGS, "SetDefaultValues")]
        public static void Tags_SetDefaultValues(ref TagsComponent self) { }

        [Restores(TAGS, "AddTags")]
        public static void Tags_AddTags(int a_actorId, IEnumerable<TagSO> a_tags)
        {
            if (!TagsComponent.Components.Has(a_actorId))
            {
                TagsComponent fresh = default;
                TagsComponent.__f_m_tags(ref fresh) = new List<TagSO>();
                TagsComponent.Components.Add(a_actorId, fresh, false, false);
            }
            TagsComponent tags = TagsComponent.Components.Get(a_actorId);
            // native replaces the list before adding (existing tags are not kept)
            TagsComponent.__f_m_tags(ref tags) = new List<TagSO>();
            TagsComponent.__f_m_tags(ref tags).AddRange(a_tags);
            TagsComponent.Components.Commit(tags, true);
        }

        [Restores(TAGS, "RemoveTags")]
        public static void Tags_RemoveTags(int a_actorId, IEnumerable<TagSO> a_tags)
        {
            if (!TagsComponent.Components.TryGet(a_actorId, out TagsComponent tags)) return;
            bool changed = false;
            foreach (TagSO tag in a_tags)
                changed |= TagsComponent.__f_m_tags(ref tags).Remove(tag);
            if (changed) TagsComponent.Components.Commit(tags, true);
        }

        // =====================================================================================
        // GameData_Inventory<T> (native bodies are empty returns)
        // =====================================================================================
        const string INV = "Core.GameData.Data.GameData_Inventory`1";

        [Restores(INV, "SetDefaultValues")]
        public static void Inv_SetDefaultValues<T>(GameData_Inventory<T> self) where T : ScriptableObjectWithGUID { }

        [Restores(INV, "OnNewGame")]
        public static void Inv_OnNewGame<T>(GameData_Inventory<T> self, WorldData a_data) where T : ScriptableObjectWithGUID { }

        [Restores(INV, "InitializeNewPlayer")]
        public static void Inv_InitializeNewPlayer<T>(GameData_Inventory<T> self, int a_actorId) where T : ScriptableObjectWithGUID { }

        [Restores(INV, "OnItemDiscoveredInternal")]
        public static void Inv_OnItemDiscoveredInternal<T>(GameData_Inventory<T> self, int a_discoveredBy, T a_object, bool a_silent) where T : ScriptableObjectWithGUID { }

        [Restores(INV, "OnAddedInternal")]
        public static void Inv_OnAddedInternal<T>(GameData_Inventory<T> self, T a_object, int a_amount, bool a_silent) where T : ScriptableObjectWithGUID { }

        [Restores(INV + "/Entry", "SetDefaultValues")]
        public static void InvEntry_SetDefaultValues<T>(ref GameData_Inventory<T>.Entry self) where T : ScriptableObjectWithGUID { }

        // =====================================================================================
        // ProduceGroup (leaf outside the area, called by NPCDefSO.AddToTown join rewards)
        // =====================================================================================
        const string PG = "Core.Produce.ProduceGroup";

        [Restores(PG, "Spawn")]
        public static void Pg_Spawn(ref ProduceGroup self, int a_actorId)
        {
            if (self.Produce == null) return;
            if (!(self.Produce is IProduce produce)) return;
            if (!IProduce.CanSpawnProduce(produce, a_actorId, self.SpawnAsCollectableIfPossible)) return;
            IProduce.SpawnProduce(produce, a_actorId, -1, a_actorId, self.Quantity, IProduce.EProduceFlux.ItemLaunch, self.SpawnAsCollectableIfPossible, false);
        }

        [Restores(PG, "SpawnAutoCollect")]
        public static void Pg_SpawnAutoCollect(ref ProduceGroup self, int a_actorId)
        {
            if (self.Produce == null) return;
            if (!(self.Produce is IProduce produce)) return;
            if (!IProduce.CanSpawnProduce(produce, a_actorId, self.SpawnAsCollectableIfPossible)) return;
            IProduce.SpawnProduce(produce, a_actorId, -1, a_actorId, self.Quantity, IProduce.EProduceFlux.ItemLaunch, self.SpawnAsCollectableIfPossible, true);
        }
    }
}
