using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Common;
using Core.Conditions;
using Core.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Items;
using Core.KeyItems;
using Core.Localization;
using Core.Loot;
using Core.Managers;
using Core.Managers.Common;
using Core.Mascot;
using Core.Networking;
using Core.NPC;
using Core.Pooling;
using Core.Produce;
using Core.Serialization;
using Core.Story;
using Core.Transitions.Subways;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GGT.Recovery.States {
    // par5 "story" area, part A: field-initialising constructors, Core.Mascot (MascotElementSO, NPCVisualDefinition_Mascot)
    // and Core.Loot (LootableModule + component + loot data, LogicElement_Loot, Condition_CanLoot).
    // Translated from isil-annotated/<Type>.txt and objdis of the listed methods.
    public static class P5StoryA {
        const string MASCOT = "Core.Mascot.MascotElementSO";
        const string MASCOTDEF = "Core.Mascot.NPCVisualDefinition_Mascot";
        const string LOOTC = "Core.Loot.LootableModule/Component";
        const string LOOTM = "Core.Loot.LootableModule";
        const string LOOTEL = "Core.Loot.LogicElement_Loot";

        // approx: the export has no Addressables catalog, so Addressables.LoadAssetAsync<T> fails with InvalidKeyException.
        // In the Editor the asset is resolved through ExportedAssets and handed back as an already completed handle.
        static AsyncOperationHandle<T> LoadExported<T>(AssetReference a_ref) where T : UnityEngine.Object {
#if UNITY_EDITOR
            T asset = null;
            try { asset = GGT.Recovery.ExportedAssets.Load<T>(a_ref); } catch (Exception) { }
            return Addressables.ResourceManager.CreateCompletedOperation(asset, null);
#else
            return Addressables.LoadAssetAsync<T>(a_ref);
#endif
        }

        // ================================================================ constructors (field initialisers)

        [Restores("Core.Items.ItemTemplateHair", ".ctor")]
        public static void ItemTemplateHair_Ctor(ItemTemplateHair self) {
            self.m_showInCollections = true;
            self.m_showInCustomisationMenu = true;
        }

        [Restores("Core.Items.ItemTemplateHat", ".ctor")]
        public static void ItemTemplateHat_Ctor(ItemTemplateHat self) {
            self.m_hatFlattensHair = true;
            self.m_showInCollections = true;
            self.m_showInCustomisationMenu = true;
        }

        [Restores("Core.Items.ItemTemplateMaterial", ".ctor")]
        public static void ItemTemplateMaterial_Ctor(ItemTemplateMaterial self) => self.m_showInCustomisationMenu = true;

        [Restores("Core.KeyItems.KeyItem", ".ctor")]
        public static void KeyItem_Ctor(KeyItem self) => self.m_showInCollections = true;

        [Restores("Core.KeyItems.KeyItem_SecretReport", ".ctor")]
        public static void KeyItem_SecretReport_Ctor(KeyItem_SecretReport self) => self.m_showInCollections = true;

        [Restores("Core.KeyItems.KeyItem_SecretVideo", ".ctor")]
        public static void KeyItem_SecretVideo_Ctor(KeyItem_SecretVideo self) => self.m_showInCollections = true;

        [Restores("Core.Loot.LootableModule/IProduceLootData", ".ctor")]
        public static void IProduceLootData_Ctor(LootableModule.IProduceLootData self) => self.SpawnAsCollectableIfPossible = true;

        [Restores("Core.Loot.LootableModule/ProduceBaseLootData", ".ctor")]
        public static void ProduceBaseLootData_Ctor(LootableModule.ProduceBaseLootData self) => self.SpawnAsCollectableIfPossible = true;

        [Restores("Core.Transitions.Subways.SubwayColourBind", ".ctor")]
        public static void SubwayColourBind_Ctor(SubwayColourBind self) => self.m_iconColorMul = 1f;

        [Restores("Core.Story.StoryProviderModule", ".ctor")]
        public static void StoryProviderModule_Ctor(StoryProviderModule self) => self.Name = "Story Provider";

        // ================================================================ Core.Mascot.MascotElementSO

        [Restores(MASCOT, ".ctor")]
        public static void Mascot_Ctor(MascotElementSO self) {
            self.m_spriteDrawScaleOffset = new Vector4(1f, 1f, 0f, 0f);
            self.m_allowInCustomisableList = true;
        }

        [Restores(MASCOT, "HasSprite")]
        public static bool Mascot_HasSprite(MascotElementSO self) {
            if (self.m_sprite == null) return false;
            return self.m_sprite.RuntimeKeyIsValid();
        }

        [Restores(MASCOT, "AsyncGetSpriteTexture")]
        public static bool Mascot_AsyncGetSpriteTexture(MascotElementSO self, Action<Texture2D> a_onComplete) {
            if (self.m_textureCache != null) {
                a_onComplete(self.m_textureCache);
                return true;
            }
            if (self.m_sprite != null && self.m_sprite.RuntimeKeyIsValid()) {
                self.m_userOnComplete = a_onComplete;
                if (!self.m_iconHandle.IsValid()) {
                    self.m_iconHandle = LoadExported<Sprite>(self.m_sprite); // approx: Addressables.LoadAssetAsync<Sprite>(m_sprite)
                    self.m_iconHandle.Completed += self.OnIconLoaded;
                }
                return true;
            }
            return false;
        }

        [Restores(MASCOT, "GetSpriteTexture")]
        public static Texture2D Mascot_GetSpriteTexture(MascotElementSO self) {
            if (self.m_textureCache != null) return self.m_textureCache;
            if (self.m_sprite == null || !self.m_sprite.RuntimeKeyIsValid()) return null;
            if (!self.m_iconHandle.IsValid())
                self.m_iconHandle = LoadExported<Sprite>(self.m_sprite); // approx: Addressables.LoadAssetAsync<Sprite>(m_sprite)
            self.m_iconHandle.WaitForCompletion();
            if (self.m_iconHandle.Status != AsyncOperationStatus.Succeeded) return null;
            self.m_textureCache = self.m_iconHandle.Result.texture;
            return self.m_textureCache;
        }

        [Restores(MASCOT, "OnIconLoaded")]
        public static void Mascot_OnIconLoaded(MascotElementSO self, AsyncOperationHandle<Sprite> a_asyncOperationHandle) {
            if (a_asyncOperationHandle.Status != AsyncOperationStatus.Succeeded) return;
            self.m_textureCache = a_asyncOperationHandle.Result.texture;
            self.m_userOnComplete(self.m_textureCache);
            self.m_iconHandle.Completed -= self.OnIconLoaded;
        }

        [Restores(MASCOT, "HasFaceAsset")]
        public static bool Mascot_HasFaceAsset(MascotElementSO self) => self.m_npcForcedFacialFeature != null;

        [Restores(MASCOT, "IsClothingType")]
        public static bool Mascot_IsClothingType(MascotElementSO self) {
            MascotElementType type = self.m_mascotElementType;
            if ((int)type == 0 || (int)type == 1) return true;
            return (int)type == 2;
        }

        [Restores(MASCOT, "GetActorType")]
        public static ActorType Mascot_GetActorType(MascotElementSO self) => null;

        [Restores(MASCOT, "get_MenuSortingIndex")]
        public static int Mascot_get_MenuSortingIndex(MascotElementSO self) => 0;

        [Restores(MASCOT, "Core.Items.ICustomisationItem.Apply")]
        public static void Mascot_ICustomisationItem_Apply(MascotElementSO self, int a_target) {
            SingletonManager<MascotManager>.Instance.SetElement(self.m_mascotElementType, self);
            SingletonManager<MascotManager>.Instance.RebuildMascot();
        }

        // Inlined OverrideValue<LocalizedString>.GetOrElse(LocalizedString.Empty).
        static LocalizedString MascotDisplayName(MascotElementSO self) {
            if (self.m_displayName.Override) return OverrideValue<LocalizedString>.__f_m_value(ref self.m_displayName);
            return LocalizedString.Empty;
        }

        [Restores(MASCOT, "GetDisplayName")]
        public static LocalizedString Mascot_GetDisplayName(MascotElementSO self) => MascotDisplayName(self);

        [Restores(MASCOT, "Core.GameData.Data.IDiscoverable.GetDisplayName")]
        public static LocalizedString Mascot_IDiscoverable_GetDisplayName(MascotElementSO self) => MascotDisplayName(self);

        [Restores(MASCOT, "get_IsHiddenContent")]
        public static bool Mascot_get_IsHiddenContent(MascotElementSO self) => false;

        [Restores(MASCOT, "Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool Mascot_IDiscoverable_get_ShowInCollections(MascotElementSO self) => false;

        [Restores(MASCOT, "Core.GameData.Data.IDiscoverable.OnDiscovered")]
        public static void Mascot_IDiscoverable_OnDiscovered(MascotElementSO self, int a_discoveredBy) { }

        [Restores(MASCOT, "CanProduce")]
        public static bool Mascot_CanProduce(MascotElementSO self) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_MascotClothing inventory)) return true;
            return !inventory.IsDiscovered(self); // approx: inlined GameData_Inventory`1.IsDiscovered(T)
        }

        [Restores(MASCOT, "Collect")]
        public static void Mascot_Collect(MascotElementSO self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity,
            out UID a_uid) {
            a_actualQuantity = 0;
            a_uid = self.GUID;
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_MascotClothing inventory))
                inventory.Add(a_targetActor, true, self, 1, false);
        }

        [Restores(MASCOT, "TryGetSprite")]
        public static bool Mascot_TryGetSprite(MascotElementSO self, out AssetReferenceSprite a_sprite) {
            MascotElementType type = self.m_mascotElementType;
            if ((int)type == 0 || (int)type == 1 || (int)type == 2) {
                a_sprite = self.m_npcOutfit.GetSprite();
                return a_sprite != null;
            }
            a_sprite = self.m_sprite;
            return a_sprite != null;
        }

        // ================================================================ Core.Mascot.NPCVisualDefinition_Mascot

        [Restores(MASCOTDEF, "GetDef")]
        public static NPCVisualDefinition_OutfitSO MascotDef_GetDef(NPCVisualDefinition_Mascot self) =>
            SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit();

        [Restores(MASCOTDEF, "get_SortingID")]
        public static NPCDefSorting MascotDef_get_SortingID(NPCVisualDefinition_Mascot self) =>
            SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit().SortingID;

        [Restores(MASCOTDEF, "get_GetVisualData")]
        public static NPCVisualData MascotDef_get_GetVisualData(NPCVisualDefinition_Mascot self) =>
            SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit().GetVisualData;

        // ================================================================ Core.Loot.LootableModule

        [Restores(LOOTM, "Core.Actors.Modules.IActionsModuleInjector.ShouldInjectActions")]
        public static bool Lootable_ShouldInjectActions(LootableModule self, Actor a_actor) => LootableModule.__f_m_addAction(self);

        [Restores(LOOTM, "Core.Actors.Modules.IActionsModuleInjector.InitialiseActionsComponent")]
        public static ActionsModule.Component Lootable_InitialiseActionsComponent(LootableModule self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out GlobalVars_Logic logic))
                throw new Exception("Unable to find logic vars");
            ActionsModule module = new ActionsModule();
            module.SetAction(logic.LootAction);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave LootableModule an explicit (empty) copy of the interface default method
        // IActionsModuleInjector.TryAddActionsComponent; native has none, so this is the default method's body.
        [Restores(LOOTM, "Core.Actors.Modules.IActionsModuleInjector.TryAddActionsComponent")]
        public static void Lootable_TryAddActionsComponent(LootableModule self, Actor a_actor) {
            IActionsModuleInjector injector = self;
            if (!injector.ShouldInjectActions(a_actor)) return;
            if (Actor.__f_m_actorType(a_actor).HasModule(typeof(ActionsModule))) return;
            int id = Actor.__f_m_id(a_actor);
            if (ActionsModule.Component.Components.Has(id)) return;
            ActionsModule.Component actions = injector.InitialiseActionsComponent();
            ActionsModule.Component.Components.Add(id, actions, false, false);
            if (!ActorComponent.Components.TryGet(id, out ActorComponent actorComponent))
                throw new Exception(string.Format("Whoops, {0} does not have an actor component!?", id));
            actorComponent.HasActions = true;
            ActorComponent.Components.Commit(actorComponent, true);
        }

        // ================================================================ Core.Loot.LootableModule.Component

        [Restores(LOOTC, "SerializeChild")]
        public static void LootC_SerializeChild(ref LootableModule.Component self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Looted, false);
            if (a_serializer.IsNetworking) a_serializer.AddBool(14, ref self.HasLootDataOverride, false);
        }

        [Restores(LOOTC, "get_ActiveData")]
        public static LootableModule.LootData LootC_get_ActiveData(ref LootableModule.Component self) {
            if (self.LootData != null) return self.LootData;
            return LootableModule.__f_m_defaultLoot(self.Source);
        }

        [Restores(LOOTC, "CanLoot")]
        public static bool LootC_CanLoot(ref LootableModule.Component self, int a_agentId) {
            if (self.Looted) return false;
            if (LootableModule.__f_m_canLootCondition(self.Source) != null) {
                // inlined ConditionSO body: Condition.Group.Evaluate(agent, owner)
                if (!LootableModule.__f_m_canLootCondition(self.Source).Condition.Group.Evaluate(a_agentId, a_agentId)) return false;
            }
            return self.HasLoot(a_agentId);
        }

        [Restores(LOOTC, "HasLoot")]
        public static bool LootC_HasLoot(ref LootableModule.Component self, int a_agentId) {
            if (!NetworkState.IsOnlineCoopClient) {
                LootableModule.LootData data = self.LootData != null ? self.LootData : LootableModule.__f_m_defaultLoot(self.Source);
                if (data == null) return false;
                return data.HasLoot(a_agentId);
            }
            if (self.HasLootDataOverride) return true;
            return LootableModule.__f_m_defaultLoot(self.Source) != null;
        }

        [Restores(LOOTC, "Loot")]
        public static void LootC_Loot(ref LootableModule.Component self, int a_ownerId, int a_agentId) {
            LootableModule.LootData data = self.LootData != null ? self.LootData : LootableModule.__f_m_defaultLoot(self.Source);
            if (data == null) return;
            data.Loot(a_ownerId, a_agentId);
            self.Looted = true;
            if (!self.Source.DestroyOnLoot) return;
            SingletonManager<ActorManager>.Instance.DestroyActorDeferred(self.ActorId);
        }

        // ================================================================ loot data

        [Restores("Core.Loot.LootableModule/ProduceBaseLootData", "HasLoot")]
        public static bool ProduceBaseLootData_HasLoot(LootableModule.ProduceBaseLootData self, int a_targetActor) {
            if (self.Produce == null) return false;
            return self.Produce.CanProduceAny(a_targetActor, false);
        }

        [Restores("Core.Loot.LootableModule/ProduceBaseLootData", "Loot")]
        public static void ProduceBaseLootData_Loot(LootableModule.ProduceBaseLootData self, int a_owner, int a_agent) {
            if (self.Produce == null) return;
            IProduce.SpawnProduce(self.Produce, a_owner, a_agent, a_agent, self.Quantity, IProduce.EProduceFlux.ItemLaunch,
                self.SpawnAsCollectableIfPossible);
        }

        [Restores("Core.Loot.LootableModule/IProduceLootData", "HasLoot")]
        public static bool IProduceLootData_HasLoot(LootableModule.IProduceLootData self, int a_targetActor) {
            LootableModule.IProduceLootData.Group[] groups = self.Produce;
            for (int i = 0; i < groups.Length; i++) {
                LootableModule.IProduceLootData.Group group = groups[i];
                if (group.Quantity == 0) continue;
                ScriptableObjectWithGUID[] produce = group.Produce;
                for (int j = 0; j < produce.Length; j++) {
                    if (produce[j] is IProduce) return true;
                }
            }
            return false;
        }

        [Restores("Core.Loot.LootableModule/IProduceLootData", "Loot")]
        public static void IProduceLootData_Loot(LootableModule.IProduceLootData self, int a_owner, int a_agent) {
            LootableModule.IProduceLootData.Group[] groups = self.Produce;
            for (int i = 0; i < groups.Length; i++) {
                LootableModule.IProduceLootData.Group group = groups[i];
                group.Loot(a_owner, a_agent, self.SpawnAsCollectableIfPossible);
            }
        }

        [Restores("Core.Loot.LootableModule/IProduceLootData/Group", "Loot")]
        public static void IProduceLootData_Group_Loot(ref LootableModule.IProduceLootData.Group self, int a_owner, int a_agent,
            bool a_spawnAsCollectableIfPossible) {
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> list)) {
                ScriptableObjectWithGUID[] produce = self.Produce;
                for (int i = 0; i < produce.Length; i++) {
                    IProduce candidate = produce[i] as IProduce;
                    if (candidate != null && IProduce.CanProduce(candidate)) list.Add(candidate);
                }
                foreach (IProduce item in list) {
                    IProduce.SpawnProduce(item, a_owner, a_agent, a_agent, self.Quantity, IProduce.EProduceFlux.ItemLaunch,
                        a_spawnAsCollectableIfPossible, false);
                }
            }
        }

        // ================================================================ Core.Loot.LogicElement_Loot

        [Restores(LOOTEL, "TryGetBestAgent")]
        public static int LootEl_TryGetBestAgent(LogicElement_Loot self, int a_owner, int a_agent) {
            if (a_owner == a_agent) {
                if (ActionsModule.Component.Components.TryGet(a_owner, out ActionsModule.Component actions)
                    && actions.CurrentActiveActors != null && actions.CurrentActiveActors.Count > 0)
                    return actions.CurrentActiveActors.First();
            }
            return a_agent;
        }

        [Restores(LOOTEL, "CanExecute")]
        public static bool LootEl_CanExecute<T>(LogicElement_Loot self, T a_owner) where T : ILogicOwner {
            int agent = self.TryGetBestAgent(a_owner.Owner, a_owner.Agent);
            LogicElement_Loot.OnMissingComponent missing = LogicElement_Loot.__f_m_missingForageComponent(self);
            if (missing == LogicElement_Loot.OnMissingComponent.CANT_EXECUTE) {
                if (!LootableModule.Component.Components.TryGet(a_owner.Owner, out LootableModule.Component lootable)) return false;
                if (LogicElement_Loot.__f_m_ignoreCanLootCheck(self)) return true;
                return lootable.CanLoot(agent);
            }
            if (missing == LogicElement_Loot.OnMissingComponent.CAN_EXECUTE_SKIP_LOGIC) {
                if (!LootableModule.Component.Components.TryGet(a_owner.Owner, out LootableModule.Component lootable)) return true;
                if (LogicElement_Loot.__f_m_ignoreCanLootCheck(self)) return true;
                return lootable.CanLoot(agent);
            }
            return false;
        }

        [Restores(LOOTEL, "Execute")]
        public static bool LootEl_Execute<T>(LogicElement_Loot self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (LootableModule.Component.Components.TryGet(a_owner.Owner, out LootableModule.Component lootable)) {
                int agent = self.TryGetBestAgent(a_owner.Owner, a_owner.Agent);
                if (lootable.CanLoot(agent)) {
                    lootable.Loot(a_owner.Owner, agent);
                    lootable.Commit(true);
                }
            }
            a_success = true;
            return true;
        }

        // ================================================================ Core.Loot.Condition_CanLoot

        [Restores("Core.Loot.Condition_CanLoot", "EvaluateInternal")]
        public static bool Condition_CanLoot_EvaluateInternal(Condition_CanLoot self, ConditionElement.StateData a_stateData) {
            if (!LootableModule.Component.Components.TryGet(a_stateData.Owner, out LootableModule.Component lootable)) return false;
            return lootable.CanLoot(a_stateData.Agent);
        }
    }
}
