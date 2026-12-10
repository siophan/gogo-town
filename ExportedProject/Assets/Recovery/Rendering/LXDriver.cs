using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors.Debugging;
using Core.Cameras;
using Core.GFX;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace GGT.Recovery.Rendering {
    // Translation of the native LXDraw renderer feature (LXDraw.cs, CustomRenderPass.RecordRenderGraph + ExecutePass_*):
    // the loxel ambient lighting grid bound as _enviroGILX / _enviroDirectLX / _enviroLXParams.
    //
    // Per grid (one LXDrawResources per active GridManager.Grid) six ARGBHalf UAV textures of
    // (min(gridW,256)+2) x (min(gridH,256)+2) texels (1 texel border, s_lxBorder):
    //   GI_1 / GI_2  (0/1)  scatter targets, double buffered by bFlip  (rgb = terrain LX colour * light, a = height)
    //   GI_3         (2)    propagated GI result                        -> _enviroGILX
    //   Direct_1/2   (3/4)  injection targets, double buffered by bFlip (rgb = local light * 16)
    //   Direct_3     (5)    propagated direct result                    -> _enviroDirectLX
    // GFXSyncTimer schedule (LXDraw..cctor): a 6-frame cycle with clear on index 0, scatter on 2, inject on 4
    // (bFlip toggles on the inject frame), propagation every 2nd frame (offset 1).
    // First drawn camera of the frame, in native order:
    //   drop resources of inactive grids; reset the compute buffer pool; per grid TickUpdateCounter and on the clear
    //   frame clear the injection target ("LX -- once-per-frame clears"); LXManager.CleanInactiveResources;
    //   EnsureResources for every player camera's active grid; per grid: full clear after (re)creation, then
    //   "LX -- scatter" (LXManager grid loxels, colour (sun+sky+horizon)*LXGroundBounce*8) and "LX -- inject"
    //   (injection loxels) with one 4096-loxel ComputeBuffer per LoxelGridOps; "LX -- border fill" (GI_3 border =
    //   scatter colour * EnviroDataSO.m_lxEdgeColor) and "LX -- propogation" (one CSLXPropogate step) on propagate frames.
    // Every camera: "LX -- Global Binds": _enviroGILX = GI_3, _enviroDirectLX = Direct_3,
    //   _enviroLXParams = (1/(w+2), 1/(h+2), worldOffset.x - 1, worldOffset.z - 1), i.e.
    //   uv = (worldPos.xz - _enviroLXParams.zw) * _enviroLXParams.xy.
    //
    // approx: natively these are RenderGraph passes recorded at RenderPassEvent.BeforeRenderingGbuffer (210) inside the
    // camera's render. LXDraw derives from URP types that cannot be referenced from GGT.Recovery, so the same commands go
    // into a CommandBuffer executed immediately (Graphics.ExecuteCommandBuffer) by Execute(camera), which the caller runs
    // right before the camera renders, and the globals are set with Shader.SetGlobalTexture / SetGlobalVector afterwards
    // (natively SetGlobalTextureAfterPass + a raster pass doing SetGlobalVector).
    public static class LXDriver {
        // ---- CustomRenderPass..cctor ----
        const int s_cPoolFloor = 3;
        const int s_cPoolShrinkFrames = 120;
        const int s_numRT = 6;
        const int s_LXRT_GI_1 = 0;
        const int s_LXRT_GI_2 = 1;
        const int s_LXRT_GI_3 = 2;
        const int s_LXRT_Direct_1 = 3;
        const int s_LXRT_Direct_2 = 4;
        const int s_LXRT_Direct_3 = 5;
        static readonly int s_SV_enviroGILX = Shader.PropertyToID("_enviroGILX");
        static readonly int s_SV_enviroDirectLX = Shader.PropertyToID("_enviroDirectLX");
        static readonly int s_SV_enviroLXParams = Shader.PropertyToID("_enviroLXParams");
        static readonly int s_SV_readWidth = Shader.PropertyToID("readWidth");
        static readonly int s_SV_readHeight = Shader.PropertyToID("readHeight");
        static readonly int s_SV_lxBorder = Shader.PropertyToID("lxBorder");
        static readonly int s_SV_lxEdgeColor = Shader.PropertyToID("lxEdgeColor");
        static readonly int s_SV_ReadLXTexture = Shader.PropertyToID("ReadLXTexture");
        static readonly int s_SV_WriteLXTexture = Shader.PropertyToID("WriteLXTexture");
        static readonly int s_SV_ReadDirectLXTexture = Shader.PropertyToID("ReadDirectLXTexture");
        static readonly int s_SV_WriteDirectLXTexture = Shader.PropertyToID("WriteDirectLXTexture");
        static readonly int s_SV_CombinedLightingColor = Shader.PropertyToID("_CombinedLightingColor");
        static readonly int s_SV_worldGridWidth = Shader.PropertyToID("worldGridWidth");
        static readonly int s_SV_worldGridHeight = Shader.PropertyToID("worldGridHeight");
        static readonly int s_SV_LoxelBuffer = Shader.PropertyToID("LoxelBuffer");
        static readonly int s_SV_LoxelNum = Shader.PropertyToID("LoxelNum");
        static readonly Color clearColLX = new Color(0f, 0f, 0f, 0f);

        // ---- CustomRenderPass instance fields (one renderer feature -> one static driver) ----
        static readonly Dictionary<GridManager.Grid, LXDrawResources> s_gridLXDrawResources = new Dictionary<GridManager.Grid, LXDrawResources>();
        static List<ComputeBuffer> s_computeBufferPool;
        static int s_cPoolIDX;
        static int s_cPoolHighCapThisFrame;
        static int s_cPoolFramesBelowCapacity;
        static ComputeShader s_LXScatterCS;
        static ComputeShader s_LXPropogateCS;
        static int s_scatterKernelID;
        static int s_injectKernelID;
        static int s_propogateKernelID;
        static int s_borderFillKernelID;

        // driver bookkeeping (not native)
        static UnityEngine.Object s_feature;
        static PropertyInfo s_featureIsActive;
        static bool s_created;
        static bool s_hooksInstalled;
        static bool s_loggedMissingShaders;
        static CommandBuffer s_cmd;
        static FieldInfo s_lxHzRange, s_lxIdxClear, s_lxIdxScatter, s_lxIdxInject, s_lxHzPropOffset, s_lxHzProp;

        // ================= LXDrawResources =================
        sealed class LXDrawResources {
            // LXDrawResources..cctor
            const RenderTextureFormat s_rtfColOnly = RenderTextureFormat.RGB111110Float;      // 22, unused natively
            const RenderTextureFormat s_rtfColOnlyFallback = RenderTextureFormat.ARGBHalf;   // 2, direct buffers
            const RenderTextureFormat s_rtfColHeight = RenderTextureFormat.ARGBHalf;         // 2, GI buffers

            public bool DoDrawClearUpdate;
            public bool DoDrawScatterUpdate;
            public bool DoDrawInjectUpdate;
            public bool DoPropogateUpdate;
            public RTHandle[] m_LXRT;
            public bool bFlip;
            public bool m_requestedClear;
            public int m_width;
            public int m_height;
            public int m_gridWidthLX;
            public int m_gridHeightLX;

            public int LoxelGridRefWidth => m_gridWidthLX;
            public int LoxelGridRefHeight => m_gridHeightLX;

            public void TickUpdateCounter() {
                var timer = SingletonManager<GFXManager>.Instance.m_gfxSyncTimer;
                int hzRange = (int)s_lxHzRange.GetValue(null);
                int hzPropogate = (int)s_lxHzProp.GetValue(null);
                int propogateOffset = (int)s_lxHzPropOffset.GetValue(null);
                // GFXSyncTimer.EnsureIndex inlined with the propagation offset
                var frameSync = GFXManager.GFXSyncTimer.__f_m_frameSync(timer);
                if (!frameSync.TryGetValue(hzPropogate, out int propogateIndex)) {
                    propogateIndex = (int)((timer.m_globalFrame + propogateOffset) % hzPropogate);
                    frameSync.Add(hzPropogate, propogateIndex);
                    GFXManager.GFXSyncTimer.__f_m_keys(timer).Add(hzPropogate);
                }
                DoPropogateUpdate = propogateIndex == 0;
                DoDrawClearUpdate = timer.EnsureIndex(hzRange) == (int)s_lxIdxClear.GetValue(null);
                DoDrawScatterUpdate = timer.EnsureIndex(hzRange) == (int)s_lxIdxScatter.GetValue(null);
                DoDrawInjectUpdate = timer.EnsureIndex(hzRange) == (int)s_lxIdxInject.GetValue(null);
            }

            public void EnsureResources(GridManager.Grid a_gridRef) {
                if (m_LXRT == null) {
                    bFlip = false;
                    m_requestedClear = false;
                    m_width = 0;
                    m_gridWidthLX = a_gridRef.Width;
                    m_gridHeightLX = a_gridRef.Height;
                    m_width = Math.Min(LXManager.s_maxGridSize, m_gridWidthLX);
                    m_height = Math.Min(LXManager.s_maxGridSize, m_gridHeightLX);

                    var directDesc = new RenderTextureDescriptor(m_width + 2, m_height + 2, s_rtfColOnlyFallback, 0);
                    directDesc.enableRandomWrite = true;
                    directDesc.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(directDesc.graphicsFormat);
                    var giDesc = new RenderTextureDescriptor(m_width + 2, m_height + 2, s_rtfColHeight, 0);
                    giDesc.enableRandomWrite = true;
                    giDesc.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(giDesc.graphicsFormat);

                    m_LXRT = new RTHandle[s_numRT];
                    for (int i = 0; i < m_LXRT.Length; i++) {
                        string name = string.Format("LX Buffer {0} - {1}", i, Grid2D.__f_m_level(a_gridRef).GetLevelName());
                        var desc = i > s_LXRT_GI_3 ? directDesc : giDesc;
                        m_LXRT[i] = RTHandles.Alloc(desc, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Repeat,
                            isShadowMap: false, anisoLevel: 1, mipMapBias: 0f, name: name);
                        m_LXRT[i].rt.wrapMode = TextureWrapMode.Clamp;
                        m_LXRT[i].rt.filterMode = FilterMode.Bilinear;
                        m_LXRT[i].rt.anisoLevel = 0;
                        GraphicsDebugWindow.RegisterRT(m_LXRT[i].rt, name);
                    }
                    m_requestedClear = true;
                }
                for (int i = 0; i < m_LXRT.Length; i++) {
                    if (m_LXRT[i] == null) continue;
                    if (m_LXRT[i].rt.IsCreated()) continue;
                    m_LXRT[i].rt.Create();
                    m_requestedClear = true;
                }
            }

            public void Dispose() {
                if (m_LXRT == null) return;
                for (int i = 0; i < m_LXRT.Length; i++) {
                    if (m_LXRT[i] == null) continue;
                    m_LXRT[i].Release();
                    m_LXRT[i] = null;
                }
            }
        }

        // ================= CustomRenderPass =================
        static LXDrawResources GetLXDrawResources(GridManager.Grid a_gridRef) {
            if (s_gridLXDrawResources.TryGetValue(a_gridRef, out var resources)) return resources;
            resources = new LXDrawResources();
            s_gridLXDrawResources.Add(a_gridRef, resources);
            return resources;
        }

        static void ResetComputeBufferPoolUsage() {
            if (s_computeBufferPool == null) s_computeBufferPool = new List<ComputeBuffer>();
            if (s_computeBufferPool.Count < s_cPoolFloor) ExpandComputePool(s_cPoolFloor - s_computeBufferPool.Count);
            int usedThisFrame = s_cPoolHighCapThisFrame + 1;
            if (usedThisFrame < s_computeBufferPool.Count) {
                s_cPoolFramesBelowCapacity++;
                if (s_cPoolFramesBelowCapacity >= s_cPoolShrinkFrames) {
                    int keep = Math.Max(s_cPoolFloor, usedThisFrame);
                    for (int i = s_computeBufferPool.Count - 1; i >= keep; i--) {
                        s_computeBufferPool[i].Dispose();
                        s_computeBufferPool.RemoveAt(i);
                    }
                    s_cPoolFramesBelowCapacity = 0;
                }
            } else {
                s_cPoolFramesBelowCapacity = 0;
            }
            s_cPoolIDX = -1;
            s_cPoolHighCapThisFrame = -1;
        }

        static ComputeBuffer GetNextBuffer() {
            s_cPoolIDX++;
            if (s_cPoolIDX >= s_computeBufferPool.Count) ExpandComputePool(1);
            if (s_cPoolIDX > s_cPoolHighCapThisFrame) s_cPoolHighCapThisFrame = s_cPoolIDX;
            return s_computeBufferPool[s_cPoolIDX];
        }

        static void ExpandComputePool(int a_num) {
            for (int i = 0; i < a_num; i++)
                s_computeBufferPool.Add(new ComputeBuffer(LXManager.s_baseMaxOps, LXManager.Instance.m_loxelDataSize));
        }

        // approx: natively LXDraw.Create builds the pass when the renderer is created and calls Init with the feature's
        // serialized m_LXScatterCS / m_LXPropogateCS. Here the feature asset (Assets/Renderer/LXDraw.asset) is found on
        // first use in the camera's URP renderer feature list and its fields are read by reflection. Init also allocates
        // white/black RTHandles that only ExecutePass_DisabledClearing uses; nothing calls that natively, so they are
        // not allocated here.
        static void EnsureCreated(Camera a_camera) {
            if (s_created) return;
            s_created = true;
            InstallHooks();

            var lxDraw = typeof(PlayerCamera).Assembly.GetType("LXDraw");
            const BindingFlags statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            s_lxHzRange = lxDraw.GetField("s_updateHzRange", statics);
            s_lxIdxClear = lxDraw.GetField("s_updateIDXClear", statics);
            s_lxIdxScatter = lxDraw.GetField("s_updateIDXScatter", statics);
            s_lxIdxInject = lxDraw.GetField("s_updateIDXInject", statics);
            s_lxHzPropOffset = lxDraw.GetField("s_updateHzPropogateOffset", statics);
            s_lxHzProp = lxDraw.GetField("s_updateHzPropogate", statics);

            var urp = lxDraw.BaseType.Assembly; // ScriptableRendererFeature lives in the URP runtime assembly
            var getCameraData = urp.GetType("UnityEngine.Rendering.Universal.CameraExtensions").GetMethod("GetUniversalAdditionalCameraData");
            var scriptableRenderer = urp.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData").GetProperty("scriptableRenderer");
            var rendererFeatures = urp.GetType("UnityEngine.Rendering.Universal.ScriptableRenderer").GetProperty("rendererFeatures", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            s_featureIsActive = urp.GetType("UnityEngine.Rendering.Universal.ScriptableRendererFeature").GetProperty("isActive");

            var renderer = scriptableRenderer.GetValue(getCameraData.Invoke(null, new object[] { a_camera }));
            var features = renderer != null ? rendererFeatures.GetValue(renderer) as IList : null;
            if (features != null) {
                foreach (var entry in features) {
                    var feature = entry as UnityEngine.Object;
                    if (feature != null && feature.GetType() == lxDraw) { s_feature = feature; break; }
                }
            }
            if (s_feature == null) {
                // not native: without the feature in the renderer the native pass simply never runs
                Debug.LogWarning("[Recovery] LXDriver: LXDraw not found in the camera renderer; _enviroGILX/_enviroDirectLX stay unbound.");
                return;
            }
            Init(lxDraw.GetField("m_LXScatterCS").GetValue(s_feature) as ComputeShader,
                 lxDraw.GetField("m_LXPropogateCS").GetValue(s_feature) as ComputeShader);
        }

        static void Init(ComputeShader LXScatterShader, ComputeShader LXPropogateShader) {
            s_LXScatterCS = LXScatterShader;
            s_LXPropogateCS = LXPropogateShader;
            s_scatterKernelID = 0;
            s_injectKernelID = 0;
            s_propogateKernelID = 0;
            s_borderFillKernelID = 0;
            if (s_LXScatterCS != null) {
                if (s_LXScatterCS.HasKernel("CSLXScatter")) s_scatterKernelID = s_LXScatterCS.FindKernel("CSLXScatter");
                if (s_LXScatterCS.HasKernel("CSLXInject")) s_injectKernelID = s_LXScatterCS.FindKernel("CSLXInject");
                if (s_LXScatterCS.HasKernel("CSLXBorderFill")) s_borderFillKernelID = s_LXScatterCS.FindKernel("CSLXBorderFill");
            }
            if (s_LXPropogateCS != null) {
                if (s_LXPropogateCS.HasKernel("CSLXPropogate")) s_propogateKernelID = s_LXPropogateCS.FindKernel("CSLXPropogate");
            }
        }

        // CustomRenderPass.RecordRenderGraph for one camera, executed immediately.
        public static void Execute(Camera camera) {
            if (camera == null) {
                Core.Debugging.Log.Error("Camera is missing.");
                return;
            }
            EnsureCreated(camera);
            // ScriptableRenderer only calls AddRenderPasses for active features
            if (s_feature == null || !(bool)s_featureIsActive.GetValue(s_feature)) return;
            // approx: natively a null compute shader only skips the scatter/inject loop; the border-fill and
            // propagation passes would then throw ArgumentNullException("computeShader") every frame. Logged once and
            // skipped instead (typically LXDraw.asset still pointing at an unimported shader).
            if (s_LXScatterCS == null || s_LXPropogateCS == null) {
                if (!s_loggedMissingShaders) {
                    s_loggedMissingShaders = true;
                    Debug.LogError("[Recovery] LXDriver: LXDraw.m_LXScatterCS / m_LXPropogateCS is null; LX lighting not drawn.");
                }
                return;
            }
            if (!PlayerCamera.TryGetPlayerCamera(camera, out PlayerCamera playerCamera)) return;

            if (s_cmd == null) s_cmd = new CommandBuffer { name = "LXDraw" };
            var cmd = s_cmd;
            cmd.Clear();

            if (playerCamera.IsFirstDrawnCamera()) RecordFirstCameraPasses(cmd);

            // ---- "LX -- Global Binds" (every camera) ----
            var grids = SingletonManager<GridManager>.Instance;
            var localId = PlayerWrapper_Local.__bf_LocalId((PlayerWrapper_Local)playerCamera.Source);
            bool bind = false;
            RTHandle giTexture = null, directTexture = null;
            Vector4 lxParams = default;
            if (grids.m_activeGrids.TryGetValue(localId, out var grid) && grid != null && grid.IsActiveGrid()
                && grid.Width > 0 && grid.Height > 0) {
                var resources = GetLXDrawResources(grid);
                giTexture = resources.m_LXRT[s_LXRT_GI_3];
                directTexture = resources.m_LXRT[s_LXRT_Direct_3];
                if (!grids.m_worldOffsets.TryGetValue(Grid2D.__f_m_level(grid), out Vector3 worldOffset))
                    throw new Exception(string.Format("Unable to find world offset for {0}", grid));
                lxParams = new Vector4(1f / (resources.m_width + 2), 1f / (resources.m_height + 2),
                    worldOffset.x - 1f, worldOffset.z - 1f);
                bind = true;
            }

            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            if (bind) {
                Shader.SetGlobalTexture(s_SV_enviroGILX, giTexture.rt);
                Shader.SetGlobalTexture(s_SV_enviroDirectLX, directTexture.rt);
                Shader.SetGlobalVector(s_SV_enviroLXParams, lxParams);
            }
        }

        // The part of RecordRenderGraph that only the first drawn camera of the frame records.
        static void RecordFirstCameraPasses(CommandBuffer cmd) {
            // drop the resources of grids that are no longer active
            if (s_gridLXDrawResources.Count > 0) {
                using (ThreadSafeHashSetPool<GridManager.Grid>.Get(out HashSet<GridManager.Grid> inactive)) {
                    foreach (var grid in s_gridLXDrawResources.Keys)
                        if (!grid.IsActiveGrid()) inactive.Add(grid);
                    foreach (var grid in inactive) {
                        s_gridLXDrawResources[grid].Dispose();
                        s_gridLXDrawResources.Remove(grid);
                    }
                }
            }
            ResetComputeBufferPoolUsage();

            // "LX -- once-per-frame clears": the injection target about to be written this cycle
            foreach (var resources in s_gridLXDrawResources.Values) {
                resources.TickUpdateCounter();
                if (!resources.DoDrawClearUpdate || resources.m_requestedClear) continue;
                PartialClear(cmd, resources.m_LXRT[resources.bFlip ? s_LXRT_Direct_1 : s_LXRT_Direct_2], clearColLX);
            }

            LXManager.Instance.CleanInactiveResources();

            var playerCameras = PlayerCamera.__f_m_PlayerCameraLookup();
            foreach (var other in playerCameras.Values) {
                var localId = PlayerWrapper_Local.__bf_LocalId((PlayerWrapper_Local)other.Source);
                if (SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(localId, out var grid))
                    GetLXDrawResources(grid).EnsureResources(grid);
            }

            // scatter / inject per grid
            foreach (var grid in s_gridLXDrawResources.Keys) {
                if (grid == null || grid.Width <= 0 || grid.Height <= 0) continue;
                if (s_LXScatterCS == null || s_LXPropogateCS == null) continue;
                var resources = GetLXDrawResources(grid);
                if (resources.m_requestedClear) {
                    resources.m_requestedClear = false;
                    // "LX -- clear grid pass {i}"
                    for (int i = 0; i < resources.m_LXRT.Length; i++) PartialClear(cmd, resources.m_LXRT[i], clearColLX);
                }

                var gridOps = LXManager.Instance.GetLoxelGridOps(grid);
                if (gridOps != null) {
                    bool doScatter = false, doInject = false;
                    foreach (var op in gridOps) {
                        doScatter |= op.m_activeLoxelNum > 0;
                        doInject |= op.m_injectionLoxelNum > 0;
                    }
                    doScatter &= resources.DoDrawScatterUpdate;
                    doInject &= resources.DoDrawInjectUpdate;

                    if (doScatter) {
                        // lighting of the (first) player camera looking at this grid
                        SharedRenderParamsSO shared = null;
                        foreach (var other in playerCameras.Values) {
                            var localId = PlayerWrapper_Local.__bf_LocalId(other.LocalSource);
                            if (!SingletonManager<GridManager>.Instance.TryGetActiveGrid(localId, out var otherGrid) || otherGrid != grid) continue;
                            shared = PlayerCamera.__f_m_sharedRenderParamsInstance(other);
                            break;
                        }
                        if (shared != null) {
                            var tod = shared.m_timeOfDayParams;
                            Color scatterLighting = (tod.sunCol + (tod.skyCol + tod.horizonCol)) * tod.packedParams.x;
                            var dest = resources.m_LXRT[resources.bFlip ? s_LXRT_GI_1 : s_LXRT_GI_2];
                            for (int i = 0; i < gridOps.Count; i++) {
                                var op = gridOps[i];
                                if (op.m_activeLoxelNum <= 0) continue;
                                var buffer = GetNextBuffer();
                                buffer.SetData(op.loxelGridData, 0, 0, op.m_activeLoxelNum);
                                ExecutePass_Scatter(cmd, scatterLighting, buffer, op.m_activeLoxelNum, dest,
                                    resources.m_width, resources.m_height, resources.LoxelGridRefWidth, resources.LoxelGridRefHeight);
                            }
                        }
                    }
                    if (doInject) {
                        var dest = resources.m_LXRT[resources.bFlip ? s_LXRT_Direct_1 : s_LXRT_Direct_2];
                        for (int i = 0; i < gridOps.Count; i++) {
                            var op = gridOps[i];
                            if (op.m_injectionLoxelNum <= 0) continue;
                            var buffer = GetNextBuffer();
                            buffer.SetData(op.loxelInjectData, 0, 0, op.m_injectionLoxelNum);
                            ExecutePass_Inject(cmd, buffer, op.m_injectionLoxelNum, dest,
                                resources.m_width, resources.m_height, resources.LoxelGridRefWidth, resources.LoxelGridRefHeight);
                        }
                    }
                }
                if (resources.DoDrawInjectUpdate) resources.bFlip = !resources.bFlip;
            }

            // "LX -- border fill" on propagation frames
            foreach (var pair in s_gridLXDrawResources) {
                var grid = pair.Key;
                var resources = pair.Value;
                if (grid == null) continue;
                if (resources.m_width <= 0 || resources.m_height <= 0 || resources.m_LXRT == null || !resources.DoPropogateUpdate) continue;
                Color edgeColor = new Color(0f, 0f, 0f, 1f);
                EnviroDataSO enviro = null;
                foreach (var other in playerCameras.Values) {
                    var localId = PlayerWrapper_Local.__bf_LocalId(other.LocalSource);
                    if (!SingletonManager<GridManager>.Instance.TryGetActiveGrid(localId, out var otherGrid) || otherGrid != grid) continue;
                    enviro = SingletonManager<EnviroManager>.Instance.GetActiveEnviro(PlayerWrapper_Local.__bf_LocalId(other.LocalSource));
                    if (enviro != null) {
                        var tod = PlayerCamera.__f_m_sharedRenderParamsInstance(other).m_timeOfDayParams;
                        float multiplier = tod.packedParams.x;
                        float r = (tod.skyCol.r + tod.horizonCol.r + tod.sunCol.r) * multiplier;
                        float g = (tod.skyCol.g + tod.horizonCol.g + tod.sunCol.g) * multiplier;
                        float b = (tod.skyCol.b + tod.horizonCol.b + tod.sunCol.b) * multiplier;
                        edgeColor = new Color(r * enviro.m_lxEdgeColor.r, g * enviro.m_lxEdgeColor.g, b * enviro.m_lxEdgeColor.b, 0f);
                    }
                    break;
                }
                if (enviro == null) edgeColor = new Color(0f, 0f, 0f, 0f);
                ExecutePass_BorderFill(cmd, resources.m_LXRT[s_LXRT_GI_3], resources.m_width, resources.m_height, edgeColor);
            }

            // "LX -- propogation"
            foreach (var resources in s_gridLXDrawResources.Values) {
                if (!resources.DoPropogateUpdate || resources.m_width <= 0 || resources.m_height <= 0) continue;
                ExecutePass_Propogate(cmd,
                    resources.m_LXRT[resources.bFlip ? s_LXRT_GI_2 : s_LXRT_GI_1],
                    resources.m_LXRT[s_LXRT_GI_3],
                    resources.m_LXRT[resources.bFlip ? s_LXRT_Direct_2 : s_LXRT_Direct_1],
                    resources.m_LXRT[s_LXRT_Direct_3],
                    resources.m_width, resources.m_height);
            }
        }

        // <RecordRenderGraph>b__58_0 / b__58_1
        static void PartialClear(CommandBuffer cmd, RTHandle clearTarget, Color clearCol) {
            cmd.SetRenderTarget(clearTarget);
            cmd.ClearRenderTarget(RTClearFlags.Color, clearCol, 0f, 0u);
        }

        static void ExecutePass_Scatter(CommandBuffer cmd, Color scatterLighting, ComputeBuffer scatterBuffer, int scatterOpNum,
                                        RTHandle dest, int destWidth, int destHeight, int gridRefWidth, int gridRefHeight) {
            var cs = s_LXScatterCS;
            cmd.SetComputeIntParam(cs, s_SV_worldGridWidth, gridRefWidth);
            cmd.SetComputeIntParam(cs, s_SV_worldGridHeight, gridRefHeight);
            cmd.SetComputeIntParam(cs, s_SV_readWidth, destWidth);
            cmd.SetComputeIntParam(cs, s_SV_readHeight, destHeight);
            cmd.SetComputeIntParam(cs, s_SV_lxBorder, LXManager.s_lxBorder);
            cmd.SetComputeTextureParam(cs, s_scatterKernelID, s_SV_WriteLXTexture, dest);
            cmd.SetComputeVectorParam(cs, s_SV_CombinedLightingColor, scatterLighting);
            cmd.SetComputeBufferParam(cs, s_scatterKernelID, s_SV_LoxelBuffer, scatterBuffer);
            cmd.SetComputeIntParam(cs, s_SV_LoxelNum, scatterOpNum);
            cmd.DispatchCompute(cs, s_scatterKernelID, (scatterOpNum + 63) / 64, 1, 1);
        }

        static void ExecutePass_Inject(CommandBuffer cmd, ComputeBuffer injectBuffer, int injectOpNum,
                                       RTHandle dest, int destWidth, int destHeight, int gridRefWidth, int gridRefHeight) {
            var cs = s_LXScatterCS;
            cmd.SetComputeIntParam(cs, s_SV_worldGridWidth, gridRefWidth);
            cmd.SetComputeIntParam(cs, s_SV_worldGridHeight, gridRefHeight);
            cmd.SetComputeIntParam(cs, s_SV_readWidth, destWidth);
            cmd.SetComputeIntParam(cs, s_SV_readHeight, destHeight);
            cmd.SetComputeIntParam(cs, s_SV_lxBorder, LXManager.s_lxBorder);
            cmd.SetComputeTextureParam(cs, s_injectKernelID, s_SV_WriteLXTexture, dest);
            cmd.SetComputeBufferParam(cs, s_injectKernelID, s_SV_LoxelBuffer, injectBuffer);
            cmd.SetComputeIntParam(cs, s_SV_LoxelNum, injectOpNum);
            cmd.DispatchCompute(cs, s_injectKernelID, (injectOpNum + 63) / 64, 1, 1);
        }

        static void ExecutePass_BorderFill(CommandBuffer cmd, RTHandle dest, int width, int height, Color edgeColor) {
            var cs = s_LXScatterCS;
            cmd.SetComputeIntParam(cs, s_SV_readWidth, width);
            cmd.SetComputeIntParam(cs, s_SV_readHeight, height);
            cmd.SetComputeVectorParam(cs, s_SV_lxEdgeColor, edgeColor);
            cmd.SetComputeTextureParam(cs, s_borderFillKernelID, s_SV_WriteLXTexture, dest);
            // one thread per border texel: 2 * (width + 2) + 2 * height
            cmd.DispatchCompute(cs, s_borderFillKernelID, ((height + width) * 2 + 67) / 64, 1, 1);
        }

        static void ExecutePass_Propogate(CommandBuffer cmd, RTHandle lxRead, RTHandle lxWrite, RTHandle directRead, RTHandle directWrite,
                                          int width, int height) {
            var cs = s_LXPropogateCS;
            cmd.SetComputeIntParam(cs, s_SV_readWidth, width);
            cmd.SetComputeIntParam(cs, s_SV_readHeight, height);
            cmd.SetComputeIntParam(cs, s_SV_lxBorder, LXManager.s_lxBorder);
            cmd.SetComputeTextureParam(cs, s_propogateKernelID, s_SV_ReadLXTexture, lxRead);
            cmd.SetComputeTextureParam(cs, s_propogateKernelID, s_SV_WriteLXTexture, lxWrite);
            cmd.SetComputeTextureParam(cs, s_propogateKernelID, s_SV_ReadDirectLXTexture, directRead);
            cmd.SetComputeTextureParam(cs, s_propogateKernelID, s_SV_WriteDirectLXTexture, directWrite);
            cmd.DispatchCompute(cs, s_propogateKernelID, (width + 7) / 8, (height + 7) / 8, 1);
        }

        // ================= lifetime (not native: the renderer feature's Dispose) =================
        static void InstallHooks() {
            if (s_hooksInstalled) return;
            s_hooksInstalled = true;
            Application.quitting += Shutdown;
            AppDomain.CurrentDomain.DomainUnload += (sender, args) => Shutdown();
        }

        // CustomRenderPass.Dispose: releases every grid's buffers and the compute buffer pool. Also resets the driver
        // so the next Play session (no domain reload) finds the feature again.
        static void Shutdown() {
            foreach (var resources in s_gridLXDrawResources.Values) resources.Dispose();
            s_gridLXDrawResources.Clear();
            if (s_computeBufferPool != null) {
                foreach (var buffer in s_computeBufferPool) buffer?.Dispose();
                s_computeBufferPool = null;
            }
            s_cPoolIDX = -1;
            s_cPoolHighCapThisFrame = -1;
            s_cPoolFramesBelowCapacity = 0;
            s_cmd?.Release();
            s_cmd = null;
            s_feature = null;
            s_LXScatterCS = null;
            s_LXPropogateCS = null;
            s_created = false;
            s_loggedMissingShaders = false;
        }
    }
}
