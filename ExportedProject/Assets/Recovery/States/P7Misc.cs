using System;
using System.Collections.Generic;
using Core;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common.Data;
using Core.Conditions;
using Core.Data;
using Core.GameData;
using Core.GameLogic;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Jailbreak;
using Core.Level;
using Core.Managers;
using Core.NPC;
using Core.Serialization;
using Core.Sim.Systems.Agenda;
using Core.Spawning;
using Core.Tools.Extensions;
using Core.Visuals;
using Jailbreak;
using UnityEngine;
using JRef = Core.Common.Data.DataSource<Jailbreak.JailbreakElementCollection.JailbreakElement>.Ref;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States
{
    // par7 "misc" leftovers: marketing dummies, icon studio mods, jailbreak leftovers, MaintenanceSplatPool pool lambdas,
    // FacialFeaturesMascot texture callback. Sources: ISIL of each type (Recovery/isil-annotated), objdis for
    // JailbreakOperation+Spawn.Trigger (float constants via pe_read: 0x184807F40 = 0.5f, 0x184807FB0 = 0.75f).
    public static class P7Misc
    {
        const string OP = "Jailbreak.JailbreakOperation";
        const string POOL = "MaintenanceSplatPool";

        // ------------------------------------------------------------------ MarketingDummy*

        [Restores("MarketingDummyAnimationLegacy", ".ctor")]
        public static void AnimationLegacy_Ctor(MarketingDummyAnimationLegacy self)
        {
            self.m_clipNormalizedTime = 0.5f;
        }

        // Freezes the legacy animation on its default clip at m_clipNormalizedTime.
        [Restores("MarketingDummyAnimationLegacy", "Start")]
        public static void AnimationLegacy_Start(MarketingDummyAnimationLegacy self)
        {
            AnimationState state = self.m_animationRef[self.m_animationRef.clip.name];
            state.normalizedTime = self.m_clipNormalizedTime;
            state.enabled = true;
            state.speed = 0f;
        }

        [Restores("MarketingDummyParticleSystem", ".ctor")]
        public static void ParticleSystem_Ctor(MarketingDummyParticleSystem self)
        {
            self.m_windupTime = 0.5f;
        }

        [Restores("MarketingDummyParticleSystem", "Start")]
        public static void ParticleSystem_Start(MarketingDummyParticleSystem self)
        {
            self.m_particleSystemRootRef.Clear(true);
            self.m_particleSystemRootRef.Play(true);
            self.m_particleSystemRootRef.Simulate(self.m_windupTime, true, true, true);
            self.m_particleSystemRootRef.Pause(true);
        }

        [Restores("MarketingDummyVisSpice", "Start")]
        public static void VisSpice_Start(MarketingDummyVisSpice self)
        {
            self.m_visSpiceRef.EvaluateMaterialParams(self.m_visSpiceRef.seedOffset);
        }

        [Restores("MarketingDummyAttachment", "GetTargetTransform")]
        public static Transform Attachment_GetTargetTransform(MarketingDummyAttachment self)
        {
            switch (self.m_attachTarget)
            {
                case MarketingDummyAttachment.BoneRef.HEAD: return self.m_marketingDummy.headBoneT;
                case MarketingDummyAttachment.BoneRef.SKELETON_ROOT: return self.m_marketingDummy.skeletonRootT;
                case MarketingDummyAttachment.BoneRef.TOOL_ATTACH: return self.m_marketingDummy.toolAttachT;
                case MarketingDummyAttachment.BoneRef.ITEM_ATTACH: return self.m_marketingDummy.itemAttachT;
                case MarketingDummyAttachment.BoneRef.BACKPACKBONE: return self.m_marketingDummy.backpackBoneT;
                default: return null;
            }
        }

        [Restores("MarketingDummyAttachment", "Start")]
        public static void Attachment_Start(MarketingDummyAttachment self)
        {
            Transform t = self.transform;
            t.SetParent(self.GetTargetTransform(), false); // approx: inlined GetTargetTransform (same switch, restored above)
            self.transform.localPosition = Vector3.zero;
            self.transform.localRotation = Quaternion.identity;
        }

        // ------------------------------------------------------------------ IconStudio

        [Restores("Core.IconStudio/MultiShotParams", ".ctor")]
        public static void MultiShotParams_Ctor(IconStudio.MultiShotParams self)
        {
            self.m_enabled = true;
            self.m_rotationOffset = Vector3.zero;
        }

        // ------------------------------------------------------------------ Jailbreak

        [Restores("Core.Jailbreak.JailbreakCondition_IsEntered", "EvaluateInternal")]
        public static bool IsEntered_EvaluateInternal(JailbreakCondition_IsEntered self, ConditionElement.StateData a_stateData)
        {
            if (!SingletonManager<GameDataManager>.Instance.IsJailbreakEnabled) return false;
            Dictionary<JRef, int> history = JailbreakSO.Instance.__f_m_history(SingletonManager<GameDataManager>.Instance.m_jailbreak);
            // inlined Dictionary.TryGetValue
            return history.TryGetValue(JailbreakCondition_IsEntered.__f_m_ref(self), out int count) && count > 0;
        }

        [Restores("Jailbreak.JailbreakSO/Instance", "SerializeChild")]
        public static void JailbreakInstance_SerializeChild(JailbreakSO.Instance self, Serializer a_serializer)
        {
            // approx: inlined SerializationExtensions.AddChildTallyDictionary<Ref> (restored in P4SerialRestA; same Read / AddDictionary split)
            a_serializer.AddChildTallyDictionary(18, ref JailbreakSO.Instance.__f_m_history(self), new Dictionary<JRef, int>());
        }

        // Spawns m_amount copies of m_spawnable on random free walkable land / road cells within 2 cells of the player.
        [Restores(OP + "/Spawn", "Trigger")]
        public static void Spawn_Trigger(JailbreakOperation.Spawn self)
        {
            if (!(IAgendaSystem.Get is AgendaSystem_Host)) return;
            ISpawnable spawnable = JailbreakOperation.Spawn.__f_m_spawnable(self) as ISpawnable;
            if (spawnable == null) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(1);
            // inlined PositionModule.Component.GetGridRef
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[
                LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)).LevelIndex];
            using (ThreadSafeListPool<int>.Get(out List<int> cells))
            {
                // inlined LevelPosition.WorldPosition
                Vector3 worldPos = PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition;
                int minX = Mathf.FloorToInt(worldPos.x - 2f);
                int minY = Mathf.FloorToInt(worldPos.z - 2f);
                int maxX = Mathf.CeilToInt(worldPos.x - 2f + 4f);
                int maxY = Mathf.CeilToInt(worldPos.z - 2f + 4f);
                for (int y = minY; y < maxY; y++)
                {
                    if (y < 0 || y >= grid.Height) continue;
                    for (int x = minX; x < maxX; x++)
                    {
                        if (x < 0 || x >= grid.Width) continue;
                        if (GridHelper.GetIndexForCoordinates(grid, new Vector2Int(x, y), out int index)) cells.Add(index);
                    }
                }
                for (int i = 0; i < JailbreakOperation.Spawn.__f_m_amount(self); i++)
                {
                    ListExtensions.Shuffle(cells); // approx: inlined ListExtensions.Shuffle<int> (restored in RestoredStorageUtils, same loop)
                    foreach (int index in cells)
                    {
                        GridCell cell = grid.Cells[index];
                        TerrainType terrain = cell.Terrain;
                        if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) continue;
                        if ((terrain.m_allowedPathingAgents & PathFilter.WALKABLE) == 0) continue;
                        if (!cell.IsFreeFromProps()) continue;
                        Vector3 cellPos = cell.WorldPosition;
                        Vector3 spawnPos = new Vector3(cellPos.x + 0.5f, cellPos.y + 0f, cellPos.z + 0.5f);
                        // inlined LevelPosition(Vector3, Level) constructor
                        LevelPosition levelPos = default;
                        LevelPosition.__f_m_position(ref levelPos) = spawnPos;
                        LevelPosition.__f_m_localOffsets(ref levelPos) = Vector3.zero;
                        LevelPosition.__f_m_localOffsetRotation(ref levelPos) = 0;
                        LevelPosition.__f_m_level(ref levelPos) = Grid2D.__f_m_level(grid);
                        LevelPosition.__bf_RawWorldPosition(ref levelPos) = spawnPos + Vector3.zero;
                        LevelPosition.__bf_RotatedWorldPosition(ref levelPos) = spawnPos + Vector3.zero;
                        levelPos = PositionModule.Component.ShufflePosition(levelPos, 0f, 0.75f, false);
                        Actor actor = spawnable.Spawn(levelPos);
                        GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(actor.Id);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------------------------ MaintenanceSplatPool (.ctor lambdas)

        [Restores(POOL, "<.ctor>b__15_0")]
        public static GameObject Pool_CreateDirty(MaintenanceSplatPool self) =>
            self.CreateSplat(MaintenanceSplatPool.__f_m_data(self).DirtySplatPrefabs);

        [Restores(POOL, "<.ctor>b__15_1")]
        public static void Pool_ReleaseDirty(MaintenanceSplatPool self, GameObject go) => self.SetRenderingOff(go, true);

        [Restores(POOL, "<.ctor>b__15_2")]
        public static void Pool_DestroyDirty(MaintenanceSplatPool self, GameObject go)
        {
            MaintenanceSplatPool.__f_m_cachedRenderers(self).Remove(go);
            Object.Destroy(go);
        }

        [Restores(POOL, "<.ctor>b__15_3")]
        public static GameObject Pool_CreateDamaged(MaintenanceSplatPool self) =>
            self.CreateSplat(MaintenanceSplatPool.__f_m_data(self).DamagedSplatPrefabs);

        [Restores(POOL, "<.ctor>b__15_4")]
        public static void Pool_ReleaseDamaged(MaintenanceSplatPool self, GameObject go) => self.SetRenderingOff(go, true);

        [Restores(POOL, "<.ctor>b__15_5")]
        public static void Pool_DestroyDamaged(MaintenanceSplatPool self, GameObject go)
        {
            MaintenanceSplatPool.__f_m_cachedRenderers(self).Remove(go);
            Object.Destroy(go);
        }

        // ------------------------------------------------------------------ FacialFeaturesMascot

        [Restores("Core.NPC.FacialFeaturesMascot", "<UpdateMaterialDependencies>b__4_0")]
        public static void Mascot_OnFaceTexture(FacialFeaturesMascot self, Texture2D tex)
        {
            if (tex == null) return;
            if (self.m_materialInstanceMascotFace == null) return;
            self.m_materialInstanceMascotFace.SetTexture(FacialFeaturesMascot.m_SV_MascotFaceTexture, tex);
        }

        // ------------------------------------------------------------------ natively empty methods

        [Restores("Core.IconStudioMod_HideParent", "ExecuteIconStudioPostMod")]
        public static void HideParent_Post(IconStudioMod_HideParent self, IconStudio a_iconStudioRef, Object a_source) { }

        [Restores("Core.IconStudioMod_ManualBounds", "ExecuteIconStudioPreMod")]
        public static void ManualBounds_Pre(IconStudioMod_ManualBounds self, IconStudio a_iconStudioRef, Object a_source, bool a_allowRandomise) { }

        [Restores("Core.IconStudioMod_ManualBounds", "ExecuteIconStudioPostMod")]
        public static void ManualBounds_Post(IconStudioMod_ManualBounds self, IconStudio a_iconStudioRef, Object a_source) { }

        [Restores("Core.IconStudioMod_ObjectRotation", "ExecuteIconStudioPreMod")]
        public static void ObjectRotation_Pre(IconStudioMod_ObjectRotation self, IconStudio a_iconStudioRef, Object a_source, bool a_allowRandomise) { }

        [Restores("Core.IconStudioMod_ObjectRotation", "ExecuteIconStudioPostMod")]
        public static void ObjectRotation_Post(IconStudioMod_ObjectRotation self, IconStudio a_iconStudioRef, Object a_source) { }

        [Restores("Core.IconStudioMod_OverrideIconVisual", "ExecuteIconStudioPreMod")]
        public static void OverrideIconVisual_Pre(IconStudioMod_OverrideIconVisual self, IconStudio a_iconStudioRef, Object a_source, bool a_allowRandomise) { }

        [Restores("Core.IconStudioMod_OverrideIconVisual", "ExecuteIconStudioPostMod")]
        public static void OverrideIconVisual_Post(IconStudioMod_OverrideIconVisual self, IconStudio a_iconStudioRef, Object a_source) { }

        // ~DWC_Input(): the native finalizer body is empty (only the try/finally around Object.Finalize).
        [Restores("DWC_Input", "Finalize")]
        public static void DWC_Input_Finalize(DWC_Input self) { }
    }
}
