using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Addressable;
using Core.Audio;
using Core.Common;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.Seeds;
using Core.Sim.Systems;
using Core.Story;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using UnityEngine.AddressableAssets;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using EState = Core.Actors.Modules.GrowModule.Component.EState;
using IGrowVisual = Core.Visuals.Types.ActorVisual_Grow.IGrowVisual;

namespace GGT.Recovery.States {
    // What the player sees of farming, translated from the native disassembly:
    //   ActorVisual_Grow (crop model: phase objects, dead tint, growth / seed / harvest FX)   0x180acdxxx..0x180ad0axx
    //   ActorVisual_Grow.IGrowVisual static helpers (phase / state -> which objects are shown) 0x180ad0970..0x180ad19xx
    //   VisualBindAction_FarmPlot (plot icon, "no seed" icon, wet dirt blend)                  0x180b0d2c0..0x180b0ea28
    //   VisualBindAction_MakerAndForageOutputBind (maker output icon)                          0x180b10e40..0x180b11b18
    // The 13 abstract members of IGrowVisual have no body (interface slots); only its 6 static methods are restored.
    // PrevPhaseIndex / PrevState / SpawnedActors are auto-properties with working baseline bodies.
    public static class RestoredGrowVisuals {
        const string TG = "Core.Visuals.Types.ActorVisual_Grow";
        const string TI = "Core.Visuals.Types.ActorVisual_Grow/IGrowVisual";
        const string TF = "Core.Visuals.Types.Components.Actions.VisualBindAction_FarmPlot";
        const string TM = "Core.Visuals.Types.Components.Actions.VisualBindAction_MakerAndForageOutputBind";

        // =====================================================================================
        // ActorVisual_Grow
        // =====================================================================================

        [Restores(TG, ".ctor")]
        public static void Grow_Ctor(ActorVisual_Grow self) => self.m_growOwner = -1;

        [Restores(TG, ".cctor")]
        public static void Grow_Cctor() => ActorVisual_Grow.s_SVPlantDead = Shader.PropertyToID("_PlantDeath");

        [Restores(TG, "get_UseSampledYPos")]
        public static bool Grow_UseSampledYPos(ActorVisual_Grow self) => true;

        [Restores(TG, "get_PersistentElements")]
        public static GameObject Grow_PersistentElements(ActorVisual_Grow self) => self.m_persistentElements;

        [Restores(TG, "get_PlantedElements")]
        public static GameObject Grow_PlantedElements(ActorVisual_Grow self) => self.m_plantedElements;

        [Restores(TG, "get_Phases")]
        public static GameObject[] Grow_Phases(ActorVisual_Grow self) => self.m_phases;

        [Restores(TG, "get_GrowModuleActorId")]
        public static int Grow_GrowModuleActorId(ActorVisual_Grow self) => self.m_growOwner;

        [Restores(TG, "OnPhaseChanged")]
        public static void Grow_OnPhaseChanged(ActorVisual_Grow self, int a_oldPhase, int a_newPhase) { }

        // Jump table 0x180ace110 on a_newState: Checkpoint -> seed / growth FX, Backfill_Checkpoint -> growth FX,
        // Dead -> death FX + dead tint, Barren -> full harvest FX.
        [Restores(TG, "OnStateChanged")]
        public static void Grow_OnStateChanged(ActorVisual_Grow self, int a_phase, EState a_oldState, EState a_newState) {
            if (a_oldState == EState.Dead && a_newState != EState.Dead) self.SetDeadVisual(false);
            switch (a_newState) {
                case EState.Checkpoint:
                    if (a_oldState == EState.Ready) self.PlayFX_PlantSeed();
                    else self.PlayFX_PlantGrowth();
                    break;
                case EState.Backfill_Checkpoint:
                    if (a_oldState == EState.Growing) self.PlayFX_PlantGrowth();
                    break;
                case EState.Dead:
                    self.PlayFX_PlantDeath();
                    self.SetDeadVisual(true);
                    break;
                case EState.Barren:
                    if (a_oldState == EState.Checkpoint || a_oldState == EState.Backfill_Checkpoint) self.PlayFX_FullHarvest();
                    break;
            }
        }

        [Restores(TG, "OnItemSpawned")]
        public static void Grow_OnItemSpawned(ActorVisual_Grow self, int a_nodeIndex) {
            GrowModule.Component growC = GrowModule.Component.Components.Get(self.m_growOwner);
            if (!growC.SpawnedActors.TryGetValue(a_nodeIndex, out GrowModule.Component.SpawnedItem item)) return;
            if (!PositionModule.Component.Components.TryGet(item.Id, out PositionModule.Component positionC)) return;
            // Native inlines PlayFX_ProduceGrowth here (identical body).
            self.PlayFX_ProduceGrowth(positionC.UnityWorldPosition);
        }

        [Restores(TG, "OnAnyItemSpawned")]
        public static void Grow_OnAnyItemSpawned(ActorVisual_Grow self) => self.PlayFX_PlantGrowthAudioOnly();

        [Restores(TG, "InitInternal")]
        public static void Grow_InitInternal(ActorVisual_Grow self) => self.PrimeSharedMaterials();

        [Restores(TG, "SetActorBindInternal")]
        public static void Grow_SetActorBindInternal(ActorVisual_Grow self, bool a_isFreshlyCreated) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out int owner)) return;
            self.m_growOwner = owner;
            ComponentManager.Instance.Events.AddEventListener<GrowModule.Component>(self.m_growOwner, new EventDelegate(self.OnGrowChanged));
            // Inlined ActorVisual.SyncTransform(): virtual SyncTransformWithMode(m_transformUpdateMode).
            self.SyncTransformWithMode(self.m_transformUpdateMode);
            IGrowVisual.OnSetup(self, a_isFreshlyCreated);
            self.SetDeadVisual(growC.State == EState.Dead);
            if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            if (visuals.TryGetVisualForActor(owner, out ActorVisual ownerVisual)) {
                if (ownerVisual.TryGetBindComponent<VisualBindAction_FarmPlot>(out VisualBindAction_FarmPlot plot))
                    plot.RegisterChildGrowVisual(self.m_moundsRendererRef);
                return;
            }
            // The plot's visual is not up yet: wait for it to become visible.
            self.m_waitingForGrowOwner = true;
            visuals.OnActorVisibilityChanged.AddListener(self.EVENT_OnVisibilityChanged);
        }

        [Restores(TG, "EVENT_OnVisibilityChanged")]
        public static void Grow_EVENT_OnVisibilityChanged(ActorVisual_Grow self, ActorVisual a_actorVisual, bool a_isVisible) {
            if (!a_isVisible) return;
            if (ActorVisual.__bf_Id(a_actorVisual) != self.m_growOwner) return;
            if (!a_actorVisual.TryGetBindComponent<VisualBindAction_FarmPlot>(out VisualBindAction_FarmPlot plot)) return;
            plot.RegisterChildGrowVisual(self.m_moundsRendererRef);
            self.RemoveGrowListener();
        }

        [Restores(TG, "RemoveGrowListener")]
        public static void Grow_RemoveGrowListener(ActorVisual_Grow self) {
            if (!self.m_waitingForGrowOwner) return;
            if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            self.m_waitingForGrowOwner = false;
            // Native inlines CallbackBase.RemoveListener (m_listeners?.Remove).
            visuals.OnActorVisibilityChanged.RemoveListener(self.EVENT_OnVisibilityChanged);
        }

        [Restores(TG, "ReturnVisualInternal")]
        public static void Grow_ReturnVisualInternal(ActorVisual_Grow self) {
            HashSet<int> spawned = ActorVisual_Grow.__bf_SpawnedActors(self);
            ActorVisual_Grow.__bf_PrevPhaseIndex(self) = -1;
            ActorVisual_Grow.__bf_PrevState(self) = EState.Empty;
            if (spawned != null) spawned.Clear();
            self.RemoveGrowListener();
            if (self.m_growOwner == -1) return;
            ComponentManager.Instance.Events.RemoveEventListener<GrowModule.Component>(self.m_growOwner, new EventDelegate(self.OnGrowChanged));
            self.m_growOwner = -1;
        }

        [Restores(TG, "OnGrowChanged")]
        public static void Grow_OnGrowChanged(ActorVisual_Grow self, int a_actorId) => IGrowVisual.OnChanged(self);

        // Every foliage renderer gets a per-visual copy of its shared material (one copy per distinct source material),
        // so the dead tint can be set per plant.
        [Restores(TG, "PrimeSharedMaterials")]
        public static void Grow_PrimeSharedMaterials(ActorVisual_Grow self) {
            if (self.m_foliageRenderers == null || self.m_sharedMatDict != null) return;
            self.m_sharedMatDict = new Dictionary<Material, Material>();
            Renderer[] renderers = self.m_foliageRenderers;
            for (int i = 0; i < renderers.Length; i++) {
                Renderer renderer = renderers[i];
                Material shared = renderer.sharedMaterial;
                if (!self.m_sharedMatDict.TryGetValue(shared, out Material instance)) {
                    instance = new Material(shared);
                    self.m_sharedMatDict.Add(shared, instance);
                }
                renderer.sharedMaterial = instance;
            }
        }

        [Restores(TG, "SetDeadVisual")]
        public static void Grow_SetDeadVisual(ActorVisual_Grow self, bool a_isActive) {
            if (self.m_sharedMatDict == null) return;
            foreach (Material material in self.m_sharedMatDict.Values)
                material.SetFloat(ActorVisual_Grow.s_SVPlantDead, a_isActive ? 1f : 0f);
        }

        // The PlayFX_* methods read the prefab / sound through the inlined GrowModule.Component getters (Source fields).
        [Restores(TG, "PlayFX_PlantGrowth")]
        public static void Grow_PlayFX_PlantGrowth(ActorVisual_Grow self) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out _)) return;
            if (self.m_PFXTarget == null) return;
            GenericPooling.GetParticleObjectFromPool(growC.GetGrowthPhaseParticlePrefab, self.m_PFXTarget.position, self.m_PFXTarget.rotation, true, 1);
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_PFXTarget.position, growC.GetAudioGrowPhase, true, false);
        }

        [Restores(TG, "PlayFX_PlantGrowthAudioOnly")]
        public static void Grow_PlayFX_PlantGrowthAudioOnly(ActorVisual_Grow self) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out _)) return;
            if (self.m_PFXTarget == null) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_PFXTarget.position, growC.GetAudioGrowPhase, true, false);
        }

        [Restores(TG, "PlayFX_PlantDeath")]
        public static void Grow_PlayFX_PlantDeath(ActorVisual_Grow self) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out _)) return;
            if (self.m_PFXTarget == null) return;
            GenericPooling.GetParticleObjectFromPool(growC.GetDeathParticlePrefab, self.m_PFXTarget.position, self.m_PFXTarget.rotation, true, 1);
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_PFXTarget.position, growC.GetAudioDeath, true, false);
        }

        [Restores(TG, "PlayFX_ProduceGrowth")]
        public static void Grow_PlayFX_ProduceGrowth(ActorVisual_Grow self, Vector3 a_pos) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out _)) return;
            GenericPooling.GetParticleObjectFromPool(growC.GetProduceParticlePrefab, a_pos, Quaternion.identity, true, 1);
        }

        [Restores(TG, "PlayFX_PlantSeed")]
        public static void Grow_PlayFX_PlantSeed(ActorVisual_Grow self) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out _)) return;
            if (self.m_PFXTarget == null) return;
            GenericPooling.GetParticleObjectFromPool(growC.GetSeedParticlePrefab, self.m_PFXTarget.position, self.m_PFXTarget.rotation, true, 1);
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_PFXTarget.position, growC.GetAudioPlantSeed, true, false);
        }

        [Restores(TG, "PlayFX_FullHarvest")]
        public static void Grow_PlayFX_FullHarvest(ActorVisual_Grow self) {
            if (!GrowModule.Component.Components.TryGetInParents(ActorVisual.__bf_Id(self), out GrowModule.Component growC, out _)) return;
            if (self.m_PFXTarget == null) return;
            GenericPooling.GetParticleObjectFromPool(growC.GetFullHarvestParticlePrefab, self.m_PFXTarget.position, self.m_PFXTarget.rotation, true, 1);
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.m_PFXTarget.position, growC.GetAudioFullHarvest, true, false);
        }

        [Restores(TG, "OnSeeded")]
        public static void Grow_OnSeeded(ActorVisual_Grow self) => self.PlayFX_PlantSeed();

        // =====================================================================================
        // ActorVisual_Grow.IGrowVisual (static interface methods)
        // =====================================================================================

        // Inlined in OnSetup and OnChanged: GrowDef != null ? GrowDef.Phase.NumPhases : 0.
        static int NumPhases(ref GrowModule.Component a_growC) =>
            a_growC.GrowDef != null ? a_growC.GrowDef.Phase.NumPhases : 0;

        [Restores(TI, "OnSetup")]
        public static void IGrow_OnSetup(IGrowVisual a_visual, bool a_isFreshlyCreated) {
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_visual.GrowModuleActorId);
            IGrowVisual.OnChanged(a_visual, growC.CurrentPhase, NumPhases(ref growC), growC.State);
            a_visual.PrevPhaseIndex = growC.CurrentPhase;
            a_visual.PrevState = growC.State;
            if (a_isFreshlyCreated) a_visual.OnSeeded();
        }

        [Restores(TI, "OnChanged")]
        public static void IGrow_OnChanged(IGrowVisual a_visual) {
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_visual.GrowModuleActorId);
            IGrowVisual.OnChanged(a_visual, growC.CurrentPhase, NumPhases(ref growC), growC.State);
            if (a_visual.PrevState != growC.State)
                a_visual.OnStateChanged(growC.CurrentPhase, a_visual.PrevState, growC.State);
            if (a_visual.PrevPhaseIndex != growC.CurrentPhase)
                a_visual.OnPhaseChanged(a_visual.PrevPhaseIndex, growC.CurrentPhase);
            if (growC.State == EState.Backfill_Checkpoint
                && (a_visual.PrevState == EState.Growing || a_visual.PrevState == EState.Backfill_Growing)) {
                bool anySpawned = false;
                foreach (int node in growC.RecentlySpawnedNodes) {
                    if (!growC.SpawnedActors.TryGetValue(node, out GrowModule.Component.SpawnedItem item)) continue;
                    if (item.Type != GrowModule.Component.SpawnedItem.EType.Spawned) continue;
                    a_visual.OnItemSpawned(node);
                    anySpawned = true;
                }
                if (anySpawned) a_visual.OnAnyItemSpawned();
            }
            a_visual.PrevPhaseIndex = growC.CurrentPhase;
            a_visual.PrevState = growC.State;
        }

        // Jump table 0x180ad1294 on a_state.
        [Restores(TI, "OnChanged")]
        public static void IGrow_OnChanged(IGrowVisual a_visual, int a_phaseIndex, int a_numPhases, EState a_state) {
            switch (a_state) {
                case EState.Empty:
                    IGrowVisual.HideAll(a_visual);
                    break;
                case EState.Ready:
                case EState.Barren:
                    IGrowVisual.HideAll(a_visual);
                    IGrowVisual.Show(a_visual.PersistentElements);
                    break;
                case EState.Checkpoint:
                case EState.Growing:
                case EState.Backfill_Checkpoint:
                case EState.Backfill_Growing:
                case EState.Dead:
                    IGrowVisual.Show(a_visual.PersistentElements);
                    IGrowVisual.Show(a_visual.PlantedElements);
                    IGrowVisual.Show(ref a_visual, a_phaseIndex, a_numPhases, a_state);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Maps the grow phase onto the phase objects: phase 0 -> first, last phase -> last, in between spread over
        // the objects before the last one.
        [Restores(TI, "Show")]
        public static void IGrow_Show(ref IGrowVisual a_visual, int a_phaseIndex, int a_numPhases, EState a_state) {
            int index = a_phaseIndex;
            if (a_phaseIndex != 0) {
                if (a_phaseIndex < a_numPhases - 1)
                    index = Mathf.RoundToInt((float)a_phaseIndex / (float)a_numPhases * (float)(a_visual.Phases.Length - 2));
                else
                    index = a_visual.Phases.Length - 1;
            }
            for (int i = 0; i < a_visual.Phases.Length; i++)
                a_visual.Phases[i].SetActive(i == index);
        }

        [Restores(TI, "HideAll")]
        public static void IGrow_HideAll(IGrowVisual a_visual) {
            GameObject[] phases = a_visual.Phases;
            for (int i = 0; i < phases.Length; i++) phases[i].SetActive(false);
            if (a_visual.PersistentElements != null) a_visual.PersistentElements.SetActive(false);
            if (a_visual.PlantedElements != null) a_visual.PlantedElements.SetActive(false);
        }

        [Restores(TI, "Show")]
        public static void IGrow_Show(GameObject a_element) {
            if (a_element != null) a_element.SetActive(true);
        }

        // =====================================================================================
        // VisualBindAction_FarmPlot
        // =====================================================================================

        [Restores(TF, ".ctor")]
        public static void Plot_Ctor(VisualBindAction_FarmPlot self) {
            self.m_growListener = -1;
            self.m_planterListener = -1;
            self.m_statListener = -1;
        }

        [Restores(TF, ".cctor")]
        public static void Plot_Cctor() {
            VisualBindAction_FarmPlot.s_svIconTexture = Shader.PropertyToID("_AlbedoMap");
            VisualBindAction_FarmPlot.s_svWetParam = Shader.PropertyToID("_WetPercent");
        }

        [Restores(TF, "get_CachedSprite")]
        public static AddressableLoad<AssetReferenceSprite, Sprite> Plot_CachedSprite(VisualBindAction_FarmPlot self) {
            if (self.m_cachedSprite == null) {
                self.m_cachedSprite = new AddressableLoad<AssetReferenceSprite, Sprite>();
                self.m_cachedSprite.OnLoadComplete.AddListener(self.SetImage);
            }
            return self.m_cachedSprite;
        }

        [Restores(TF, "OnDestroy")]
        public static void Plot_OnDestroy(VisualBindAction_FarmPlot self) {
            if (self.m_cachedSprite != null) self.m_cachedSprite.ReleaseBound(true);
        }

        [Restores(TF, "OnSetBindsInternal")]
        public static void Plot_OnSetBindsInternal(VisualBindAction_FarmPlot self, bool a_isFreshlyCreated) {
            self.m_lastGrowState = EState.Empty;
            if (self.m_iconMatInstance == null) {
                self.m_iconMatInstance = new Material(self.m_iconRendererRef.sharedMaterial);
                self.m_iconRendererRef.sharedMaterial = self.m_iconMatInstance;
            }
            self.EnsureWetDirtMaterial();
            self.m_planterListener = self.AddListener<PlanterModule.Component>(new EventDelegate(self.OnPlanterUpdated));
            if (GrowModule.Component.Components.TryGet(self.m_actorId, out _))
                self.m_growListener = self.AddListener<GrowModule.Component>(new EventDelegate(self.OnGrowUpdated));
            if (WetModule.Component.Components.TryGetInChildren(self.m_actorId, out _, out int wetActor)) {
                self.m_statListener = wetActor;
                ComponentManager.Instance.Events.AddEventListener<WetModule.Component>(self.m_statListener, new EventDelegate(self.OnWetStatChanged));
                self.OnWetStatChanged(wetActor, true);
                self.UpdateWetMaterials();
            }
            // Inlined UpdateManager.Add(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            self.OnPlanterUpdated(self.m_actorId);
        }

        [Restores(TF, "OnClearBindsInternal")]
        public static void Plot_OnClearBindsInternal(VisualBindAction_FarmPlot self) {
            int planterListener = self.m_planterListener;
            self.m_lastGrowState = EState.Empty;
            self.RemoveListener<PlanterModule.Component>(planterListener, new EventDelegate(self.OnPlanterUpdated));
            self.m_planterListener = -1;
            if (self.m_statListener > -1) {
                ComponentManager.Instance.Events.RemoveEventListener<WetModule.Component>(self.m_statListener, new EventDelegate(self.OnWetStatChanged));
                self.m_statListener = -1;
            }
            if (self.m_growListener > -1) {
                self.RemoveListener<GrowModule.Component>(self.m_growListener, new EventDelegate(self.OnGrowUpdated));
                self.m_growListener = -1;
            }
            // Inlined UpdateManager.Remove(this, UPDATE).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            self.CachedSprite.ReleaseBound(false);
        }

        [Restores(TF, "EnsureWetDirtMaterial")]
        public static void Plot_EnsureWetDirtMaterial(VisualBindAction_FarmPlot self) {
            if (self.m_wetMatInstance != null) return;
            self.m_wetMatInstance = new Material(self.m_dirtPlotRendererRef.sharedMaterial);
            self.m_dirtPlotRendererRef.sharedMaterial = self.m_wetMatInstance;
        }

        [Restores(TF, "SetImage")]
        public static void Plot_SetImage(VisualBindAction_FarmPlot self, Sprite a_sprite) =>
            self.m_iconMatInstance.SetTexture(VisualBindAction_FarmPlot.s_svIconTexture, a_sprite != null ? a_sprite.texture : null);

        [Restores(TF, "SetToEmpty")]
        public static void Plot_SetToEmpty(VisualBindAction_FarmPlot self) {
            self.m_iconMatInstance.SetTexture(VisualBindAction_FarmPlot.s_svIconTexture, self.m_emptyPlotTexture);
            self.m_noSeedIconRendererRef.enabled = false;
        }

        [Restores(TF, "ShowNotEnoughSeed")]
        public static void Plot_ShowNotEnoughSeed(VisualBindAction_FarmPlot self, bool a_show) => self.m_noSeedIconRendererRef.enabled = a_show;

        [Restores(TF, "OnGrowUpdated")]
        public static void Plot_OnGrowUpdated(VisualBindAction_FarmPlot self, int a_actorid) {
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_actorid);
            if (growC.State == self.m_lastGrowState) return;
            self.m_lastGrowState = growC.State;
            self.OnPlanterUpdated(a_actorid);
        }

        [Restores(TF, "OnPlanterUpdated")]
        public static void Plot_OnPlanterUpdated(VisualBindAction_FarmPlot self, int a_actorid) {
            if (!PlanterModule.Component.Components.TryGet(a_actorid, out PlanterModule.Component planterC)) return;
            if (planterC.IsSlotManaged(0)) {
                AddressableLoad<AssetReferenceSprite, Sprite> cached = self.CachedSprite;
                cached.Load(planterC.GetEquippedIcon(0));
                self.m_noSeedIconRendererRef.enabled = self.CanReplant(a_actorid);
                return;
            }
            self.CachedSprite.ReleaseBound(false);
            // Inlined SetToEmpty.
            self.m_iconMatInstance.SetTexture(VisualBindAction_FarmPlot.s_svIconTexture, self.m_emptyPlotTexture);
            self.m_noSeedIconRendererRef.enabled = false;
        }

        // True for a barren plot with no charges left whose crop was a seed and whose planter still has a seed assigned
        // (or that has no planter component at all).
        [Restores(TF, "CanReplant")]
        public static bool Plot_CanReplant(VisualBindAction_FarmPlot self, int a_ownerId) {
            if (!GrowModule.Component.Components.TryGet(a_ownerId, out GrowModule.Component growC)) return false;
            if (growC.ChargesRemaining != 0) return false;
            if (growC.State != EState.Barren) return false;
            if (!(growC.GrowDef is SeedType)) return false;
            if (!PlanterModule.Components.TryGet(a_ownerId, out PlanterModule.Component planterC)) return true;
            return planterC.PlantedSeed != null;
        }

        [Restores(TF, "OnWetStatChanged")]
        public static void Plot_OnWetStatChanged(VisualBindAction_FarmPlot self, int a_actorid) =>
            self.m_isWetTarget = WetModule.Component.Components.Get(a_actorid).IsWet;

        [Restores(TF, "OnWetStatChanged")]
        public static void Plot_OnWetStatChanged(VisualBindAction_FarmPlot self, int a_actorid, bool a_isPooled) {
            WetModule.Component wetC = WetModule.Component.Components.Get(a_actorid);
            if (wetC.IsWet) {
                self.m_isWetTarget = true;
                if (a_isPooled) self.m_dirtWetPct = 1f;
            } else {
                self.m_isWetTarget = false;
                if (a_isPooled) self.m_dirtWetPct = 0f;
            }
        }

        [Restores(TF, "SetAnimToWet")]
        public static void Plot_SetAnimToWet(VisualBindAction_FarmPlot self) => self.m_isWetTarget = true;

        [Restores(TF, "SetAnimToDry")]
        public static void Plot_SetAnimToDry(VisualBindAction_FarmPlot self) => self.m_isWetTarget = false;

        // The crop's soil mounds share the plot's wet-dirt material instance, so they darken together.
        [Restores(TF, "RegisterChildGrowVisual")]
        public static void Plot_RegisterChildGrowVisual(VisualBindAction_FarmPlot self, Renderer[] a_growMounds) {
            self.EnsureWetDirtMaterial();
            if (a_growMounds == null) return;
            for (int i = 0; i < a_growMounds.Length; i++) a_growMounds[i].sharedMaterial = self.m_wetMatInstance;
        }

        // Native inlines AnimateWet(TimeManager.Instance.AppTime_LastDelta).
        [Restores(TF, "OnUpdate")]
        public static void Plot_OnUpdate(VisualBindAction_FarmPlot self) =>
            self.AnimateWet(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);

        // Wets in 0.25 s (4/s), dries in ~0.67 s (1.5/s).
        [Restores(TF, "AnimateWet")]
        public static void Plot_AnimateWet(VisualBindAction_FarmPlot self, float a_deltaTime) {
            if (self.m_isWetTarget && self.m_dirtWetPct < 1f) {
                self.m_dirtWetPct = Mathf.Clamp01(self.m_dirtWetPct + a_deltaTime * 4f);
                self.UpdateWetMaterials();
            } else if (!self.m_isWetTarget && self.m_dirtWetPct > 0f) {
                self.m_dirtWetPct = Mathf.Clamp01(self.m_dirtWetPct - a_deltaTime * 1.5f);
                self.UpdateWetMaterials();
            }
        }

        [Restores(TF, "UpdateWetMaterials")]
        public static void Plot_UpdateWetMaterials(VisualBindAction_FarmPlot self) =>
            self.m_wetMatInstance.SetFloat(VisualBindAction_FarmPlot.s_svWetParam, self.m_dirtWetPct * 0.78f);

        // =====================================================================================
        // VisualBindAction_MakerAndForageOutputBind
        // =====================================================================================

        [Restores(TM, ".ctor")]
        public static void Maker_Ctor(VisualBindAction_MakerAndForageOutputBind self) => self.m_eventId = -1;

        [Restores(TM, ".cctor")]
        public static void Maker_Cctor() =>
            VisualBindAction_MakerAndForageOutputBind.s_svIconTexture = Shader.PropertyToID("_AlbedoMap");

        [Restores(TM, "get_CachedSprite")]
        public static AddressableLoad<AssetReferenceSprite, Sprite> Maker_CachedSprite(VisualBindAction_MakerAndForageOutputBind self) {
            if (self.m_cachedSprite == null) {
                self.m_cachedSprite = new AddressableLoad<AssetReferenceSprite, Sprite>();
                self.m_cachedSprite.OnLoadComplete.AddListener(self.SetImage);
            }
            return self.m_cachedSprite;
        }

        [Restores(TM, "OnDestroy")]
        public static void Maker_OnDestroy(VisualBindAction_MakerAndForageOutputBind self) {
            if (self.m_cachedSprite != null) self.m_cachedSprite.ReleaseBound(true);
        }

        [Restores(TM, "OnSetBindsInternal")]
        public static void Maker_OnSetBindsInternal(VisualBindAction_MakerAndForageOutputBind self, bool a_isFreshlyCreated) {
            if (self.m_iconMatInstance == null) {
                self.m_iconMatInstance = new Material(self.m_iconRendererRef.sharedMaterial);
                self.m_iconRendererRef.sharedMaterial = self.m_iconMatInstance;
            }
            if (self.m_outputType == VisualBindAction_MakerAndForageOutputBind.OutputType.MAKER_RECIPE) {
                self.m_eventId = self.AddListener<InventoryModuleBase<Recipe>.Component>(new EventDelegate(self.OnRecipeUpdated));
                self.OnRecipeUpdated(self.m_actorId);
            } else if (self.m_outputType == VisualBindAction_MakerAndForageOutputBind.OutputType.AUTO_FORAGE) {
                Log.Error("@TODO! Support auto forage type in VisualBindAction_MakerAndForageOutputBind", null);
            }
        }

        [Restores(TM, "OnClearBindsInternal")]
        public static void Maker_OnClearBindsInternal(VisualBindAction_MakerAndForageOutputBind self) {
            if (self.m_outputType == VisualBindAction_MakerAndForageOutputBind.OutputType.MAKER_RECIPE)
                self.RemoveListener<InventoryModuleBase<Recipe>.Component>(self.m_eventId, new EventDelegate(self.OnRecipeUpdated));
            self.m_eventId = -1;
            self.CachedSprite.ReleaseBound(false);
        }

        [Restores(TM, "SetImage")]
        public static void Maker_SetImage(VisualBindAction_MakerAndForageOutputBind self, Sprite a_sprite) =>
            self.m_iconMatInstance.SetTexture(VisualBindAction_MakerAndForageOutputBind.s_svIconTexture, a_sprite != null ? a_sprite.texture : null);

        [Restores(TM, "SetToEmpty")]
        public static void Maker_SetToEmpty(VisualBindAction_MakerAndForageOutputBind self) =>
            self.m_iconMatInstance.SetTexture(VisualBindAction_MakerAndForageOutputBind.s_svIconTexture, self.m_emptyTexture);

        // Shows the icon of the first managed (set) recipe slot, or the empty texture.
        [Restores(TM, "OnRecipeUpdated")]
        public static void Maker_OnRecipeUpdated(VisualBindAction_MakerAndForageOutputBind self, int a_actorid) {
            if (InventoryModuleBase<Recipe>.Components.TryGet(a_actorid, out InventoryModuleBase<Recipe>.Component inventoryC)) {
                List<int> managed = new List<int>();
                Dictionary<int, Recipe> slots = InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventoryC);
                // Inlined Component.CanManage (Source.m_canBeModified && !StoryManager.IsFlagActive("MANAGE_LOCK_RECIPE")),
                // Component.AllSlotGuids (m_slots.Keys) and Component.IsSlotManaged (Source.IsSet(m_slots[guid])).
                if (slots != null
                    && InventoryModuleBase<Recipe>.__f_m_canBeModified(inventoryC.Source)
                    && !SingletonManager<StoryManager>.Instance.IsFlagActive("MANAGE_LOCK_RECIPE")) {
                    foreach (int guid in slots.Keys) {
                        if (inventoryC.Source.IsSet(slots[guid])) managed.Add(guid);
                    }
                }
                if (managed.Count > 0) {
                    int first = managed[0];
                    AddressableLoad<AssetReferenceSprite, Sprite> cached = self.CachedSprite;
                    cached.Load(inventoryC.GetEquippedIcon(first));
                    return;
                }
            }
            self.CachedSprite.ReleaseBound(false);
            // Inlined SetToEmpty.
            self.m_iconMatInstance.SetTexture(VisualBindAction_MakerAndForageOutputBind.s_svIconTexture, self.m_emptyTexture);
        }

        // =====================================================================================
        // GrowPhaseBind (the other IGrowVisual implementer: a bind component that shows phase objects, no FX)
        // get_PersistentElements / get_PlantedElements / get_Phases / get_GrowModuleActorId are already restored;
        // its .ctor only chains to the base ctor.
        // =====================================================================================
        const string TB = "Core.Visuals.Types.Components.GrowPhaseBind";

        [Restores(TB, "OnPhaseChanged")]
        public static void PhaseBind_OnPhaseChanged(GrowPhaseBind self, int a_oldPhase, int a_newPhase) { }

        [Restores(TB, "OnStateChanged")]
        public static void PhaseBind_OnStateChanged(GrowPhaseBind self, int a_phase, EState a_oldState, EState a_newState) { }

        [Restores(TB, "OnItemSpawned")]
        public static void PhaseBind_OnItemSpawned(GrowPhaseBind self, int a_nodeIndex) { }

        [Restores(TB, "OnAnyItemSpawned")]
        public static void PhaseBind_OnAnyItemSpawned(GrowPhaseBind self) { }

        [Restores(TB, "OnSeeded")]
        public static void PhaseBind_OnSeeded(GrowPhaseBind self) { }

        [Restores(TB, "OnSetBindsInternal")]
        public static void PhaseBind_OnSetBindsInternal(GrowPhaseBind self, bool a_isFreshlyCreated) {
            if (!GrowModule.Component.Components.TryGetInParents(self.m_actorId, out _, out int owner)) return;
            self.m_growOwner = owner;
            ComponentManager.Instance.Events.AddEventListener<GrowModule.Component>(self.m_growOwner, new EventDelegate(self.OnGrowChanged));
            IGrowVisual.OnSetup(self, a_isFreshlyCreated);
        }

        [Restores(TB, "OnClearBindsInternal")]
        public static void PhaseBind_OnClearBindsInternal(GrowPhaseBind self) {
            GrowPhaseBind.__bf_PrevPhaseIndex(self) = -1;
            GrowPhaseBind.__bf_PrevState(self) = EState.Empty;
            if (self.m_growOwner == -1) return;
            ComponentManager.Instance.Events.RemoveEventListener<GrowModule.Component>(self.m_growOwner, new EventDelegate(self.OnGrowChanged));
            self.m_growOwner = -1;
        }

        [Restores(TB, "OnGrowChanged")]
        public static void PhaseBind_OnGrowChanged(GrowPhaseBind self, int a_actorId) => IGrowVisual.OnChanged(self);

        // =====================================================================================
        // Leaves
        // =====================================================================================

        // Empty natively (single ret).
        [Restores("Core.Actors.Modules.GrowModule/Component/SpawnedItem", "SetDefaultValues")]
        public static void SpawnedItem_SetDefaultValues(GrowModule.Component.SpawnedItem self) { }

        // Empty natively (single ret).
        [Restores("Core.Sim.Systems.GrowSystem", "LogInternal")]
        public static void GrowSystem_LogInternal(ref GrowModule.Component a_growC, string a_log) { }

        // Outside the grow area, needed by the maker icon: OnRecipeUpdated really calls GetEquippedIcon, which really
        // calls IsSlotManaged (interface slot 0 of IInventoryItem = Icon).
        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "IsSlotManaged")]
        public static bool Inventory_Component_IsSlotManaged<T>(ref InventoryModuleBase<T>.Component self, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem =>
            self.Source.IsSet(InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid]);

        [Restores("Core.Actors.Modules.InventoryModuleBase`1/Component", "GetEquippedIcon")]
        public static AssetReferenceSprite Inventory_Component_GetEquippedIcon<T>(ref InventoryModuleBase<T>.Component self, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (!self.IsSlotManaged(a_guid)) return null;
            return InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid].Icon;
        }
    }
}
