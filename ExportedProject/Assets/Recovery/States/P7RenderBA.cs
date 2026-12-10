using System;
using Core.Cameras;
using Core.Debugging;
using Core.GFX;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using SPD = SSBNPass.SSBNPassData;
using SMP = SSBNPass.SSAOMaterialParams;

namespace GGT.Recovery.States {
    // par7 renderB, part A: the SSBN screen-space bent-normal / AO renderer feature (SSBN + SSBNPass, a compute-shader
    // variant of URP's SSAO pass) and VisBlockMask (the per-player vis-blocker mask renderer).
    public static class P7RenderBA {
        // ================= VisBlockMask =================

        [Restores("VisBlockMask", "Init")]
        public static void VisBlockMask_Init(VisBlockMask self, ELocalPlayerId a_boundPlayerID) {
            self.m_boundPlayerID = a_boundPlayerID;
            // Inlined UpdateManager.Add(this, PER_CAMERA_BEGIN).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_perCameraBeginsHandle, self, updates.m_perCameraBegins);
        }

        [Restores("VisBlockMask", "Release")]
        public static void VisBlockMask_Release(VisBlockMask self) {
            // Inlined UpdateManager.Remove(this, PER_CAMERA_BEGIN).
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
        }

        // The mask renders only on its own player's camera, and only while that player's mask scale is above epsilon.
        [Restores("VisBlockMask", "OnPerCameraBegin")]
        public static void VisBlockMask_OnPerCameraBegin(VisBlockMask self, PlayerCamera a_playerCamera) {
            bool show;
            if (a_playerCamera.LocalSource.LocalId != self.m_boundPlayerID) {
                show = false;
            } else {
                ELocalPlayerId id = a_playerCamera.LocalSource.LocalId;
                // inlined VisBlockerSystem.TryGetPerPlayerData
                if (!VisBlockerSystem.__f_m_perPlayerDataDict().TryGetValue(id, out VisBlockerSystem.PerPlayerData ppd)) show = false;
                else show = ppd.m_TransScaler > 0.001f; // VisBlockerSystem.kMaskActiveEpsilon
            }
            self.m_rendererRef.forceRenderingOff = !show;
        }

        // ================= SSBNSettings defaults (inlined SSBNSettings..ctor) =================

        static SSBNSettings NewDefaultSettings() {
            SSBNSettings settings = new SSBNSettings();
            SSBNSettings.__f_Intensity(settings) = 3f;
            SSBNSettings.__f_DirectLightingStrength(settings) = 0.25f;
            SSBNSettings.__f_Radius(settings) = 0.035f;
            SSBNSettings.__f_Samples(settings) = SSBNSettings.AOSampleOption.Medium;
            return settings;
        }

        // ================= SSBN (renderer feature) =================

        [Restores("SSBN", ".ctor")]
        public static void SSBN_Ctor(SSBN self) {
            self.m_Settings = NewDefaultSettings();
        }

        [Restores("SSBN", "get_settings")]
        public static ref SSBNSettings SSBN_get_settings(SSBN self) => ref self.m_Settings;

        [Restores("SSBN", "Create")]
        public static void SSBN_Create(SSBN self) {
            if (self.m_SSAOPass == null) {
                self.m_SSAOPass = new SSBNPass(); // native inlines SSBNPass..ctor here
            }
        }

        [Restores("SSBN", "AddRenderPasses")]
        public static void SSBN_AddRenderPasses(SSBN self, ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (!P7Gates.IsOn("render:SSBN")) return; // approx: gated by P7Gates (render:SSBN), off by default
            if (UniversalRenderer.IsOffscreenDepthTexture(ref renderingData.cameraData)) {
                Log.Error((object)"ERROR: Bind SSBN failed, IsOffscreenDepthTexture == true");
                return;
            }
            if (!self.GetMaterials()) {
                Log.Error((object)"ERROR: Bind SSBN failed, !GetMaterials");
                return;
            }
            ScriptableRenderer rendererCopy = renderer;
            if (!self.m_SSAOPass.Setup(ref self.m_Settings, ref rendererCopy, ref self.m_evalComputeShader, ref self.m_blurComputeShader, ref self.m_materialInstance)) {
                Log.Error((object)"ERROR: Bind SSBN failed, !m_SSAOPass.Setup");
                return;
            }
            renderer.EnqueuePass(self.m_SSAOPass);
        }

        [Restores("SSBN", "Dispose")]
        public static void SSBN_Dispose(SSBN self, bool disposing) {
            self.m_SSAOPass?.Dispose(); // native inlines SSBNPass.Dispose
            self.m_SSAOPass = null;
            if (self.m_materialInstance != null) {
                if (Application.isPlaying) UnityEngine.Object.Destroy(self.m_materialInstance);
                else UnityEngine.Object.DestroyImmediate(self.m_materialInstance);
                self.m_materialInstance = null;
            }
        }

        [Restores("SSBN", "GetMaterials")]
        public static bool SSBN_GetMaterials(SSBN self) {
            if (self.m_materialInstance == null && self.m_materialPrefab != null) {
                self.m_materialInstance = new Material(self.m_materialPrefab);
            }
            return self.m_materialInstance != null;
        }

        // ================= SSBNPass.SSAOMaterialParams =================

        [Restores("SSBNPass/SSAOMaterialParams", ".ctor")]
        public static void SMP_Ctor(ref SMP self, ref SSBNSettings settings) {
            SMP.__f_sampleCountHigh(ref self) = SSBNSettings.__f_Samples(settings) == SSBNSettings.AOSampleOption.High;
            SMP.__f_sampleCountMedium(ref self) = SSBNSettings.__f_Samples(settings) == SSBNSettings.AOSampleOption.Medium;
            SMP.__f_sampleCountLow(ref self) = SSBNSettings.__f_Samples(settings) == SSBNSettings.AOSampleOption.Low;
            float downsample = SSBNSettings.__f_Downsample(settings) ? 0.5f : 1f;
            SMP.__f_ssaoParams(ref self) = new Vector4(SSBNSettings.__f_Intensity(settings), SSBNSettings.__f_Radius(settings), downsample, 0f);
            int sampleCount = SMP.__f_sampleCountHigh(ref self) ? 12 : (SMP.__f_sampleCountMedium(ref self) ? 8 : 4);
            float radius = SSBNSettings.__f_Radius(settings);
            float invRadiusSq = -(1f / (radius * radius));
            float stepRadius = SSBNSettings.__f_Radius(settings) / (float)sampleCount;
            SMP.__f_ssaoParams2(ref self) = new Vector4(invRadiusSq, stepRadius * SSBNSettings.__f_Intensity(settings) * 0.5f, stepRadius, 0f);
        }

        [Restores("SSBNPass/SSAOMaterialParams", "Equals")]
        public static bool SMP_Equals(ref SMP self, ref SMP other) {
            return SMP.__f_sampleCountHigh(ref self) == SMP.__f_sampleCountHigh(ref other)
                && SMP.__f_sampleCountMedium(ref self) == SMP.__f_sampleCountMedium(ref other)
                && SMP.__f_sampleCountLow(ref self) == SMP.__f_sampleCountLow(ref other)
                && SMP.__f_ssaoParams(ref self) == SMP.__f_ssaoParams(ref other)
                && SMP.__f_ssaoParams2(ref self) == SMP.__f_ssaoParams2(ref other);
        }

        // ================= SSBNPass =================

        [Restores("SSBNPass", ".cctor")]
        public static void SSBNPass_Cctor() {
            SSBNPass.__f_s_SSBNKeyword() = "_SCREEN_SPACE_OCCLUSION";
            SSBNPass.__f_s_AmbientOcclusionParamID() = Shader.PropertyToID("_AmbientOcclusionParam");
            SSBNPass.__f_s_SSAOParamsID() = Shader.PropertyToID("_SSAOParams");
            SSBNPass.__f_s_SSAOParams2ID() = Shader.PropertyToID("_SSAOParams2");
            SSBNPass.__f_s_SSAOFinalTextureID() = Shader.PropertyToID("_ScreenSpaceOcclusionTexture");
            SSBNPass.__f_s_CameraViewXExtentID() = Shader.PropertyToID("_CameraViewXExtent");
            SSBNPass.__f_s_CameraViewYExtentID() = Shader.PropertyToID("_CameraViewYExtent");
            SSBNPass.__f_s_CameraViewZExtentID() = Shader.PropertyToID("_CameraViewZExtent");
            SSBNPass.__f_s_ProjectionParams2ID() = Shader.PropertyToID("_ProjectionParams2");
            SSBNPass.__f_s_CameraViewProjectionsID() = Shader.PropertyToID("_CameraViewProjections");
            SSBNPass.__f_s_CameraViewTopLeftCornerID() = Shader.PropertyToID("_CameraViewTopLeftCorner");
            SSBNPass.__f_s_CameraDepthTextureID() = Shader.PropertyToID("_CameraDepthTexture");
            SSBNPass.__f_s_CameraNormalsTextureID() = Shader.PropertyToID("_CameraNormalsTexture");
            SSBNPass.__f_s_SourceSizeID() = Shader.PropertyToID("_SourceSize");
            SSBNPass.__f_s_BNWriteID() = Shader.PropertyToID("_BNWrite");
            SSBNPass.__f_s_ZBufferParamsID() = Shader.PropertyToID("_ZBufferParams");
            SSBNPass.__f_s_CameraDepthTexelSizeID() = Shader.PropertyToID("_CameraDepthTexture_TexelSize");
            SSBNPass.__f_s_CameraViewForwardID() = Shader.PropertyToID("_CameraViewForward");
            SSBNPass.__f_s_BNBlurTempIDIn() = Shader.PropertyToID("_BNBlurTempIn");
            SSBNPass.__f_s_BNBlurTempIDOut() = Shader.PropertyToID("_BNBlurTempOut");
            SSBNPass.__f_s_BNBlurOutID() = Shader.PropertyToID("_BNBlurOut");
            SSBNPass.__f_s_BlurDownsampleID() = Shader.PropertyToID("_Downsample");
            SSBNPass.__f_s_WidthID() = Shader.PropertyToID("_Width");
            SSBNPass.__f_s_HeightID() = Shader.PropertyToID("_Height");
            SSBNPass.__f_s_CamForwardWSID() = Shader.PropertyToID("_CameraForwardWS");
        }

        [Restores("SSBNPass", ".ctor")]
        public static void SSBNPass_Ctor(SSBNPass self) {
            SSBNPass.__f_m_CurrentSettings(self) = NewDefaultSettings();
            SSBNPass.__f_m_PassData(self) = new SPD();
        }

        // Copies the feature settings (overridden by the graphics options when a GFXManager exists), binds the
        // material and compute shaders and finds their kernels. False when something needed is missing.
        [Restores("SSBNPass", "Setup")]
        public static bool SSBNPass_Setup(SSBNPass self, ref SSBNSettings featureSettings, ref ScriptableRenderer renderer, ref ComputeShader evalComputeShader, ref ComputeShader blurComputeShader, ref Material material) {
            SSBNSettings current = SSBNPass.__f_m_CurrentSettings(self);
            SSBNSettings.__f_Intensity(current) = SSBNSettings.__f_Intensity(featureSettings);
            SSBNSettings.__f_Radius(SSBNPass.__f_m_CurrentSettings(self)) = SSBNSettings.__f_Radius(featureSettings);
            if (SingletonManager<GFXManager>.Instance == null) {
                SSBNPass.__f_m_runtimeEnabled(self) = false;
                SSBNSettings.__f_Downsample(SSBNPass.__f_m_CurrentSettings(self)) = SSBNSettings.__f_Downsample(featureSettings);
                SSBNSettings.__f_Samples(SSBNPass.__f_m_CurrentSettings(self)) = SSBNSettings.__f_Samples(featureSettings);
            } else {
                GFXManager.SSBNOptions options = SingletonManager<GFXManager>.Instance.m_ssbnOptions;
                SSBNPass.__f_m_runtimeEnabled(self) = options.bEnabled;
                SSBNSettings.__f_Downsample(SSBNPass.__f_m_CurrentSettings(self)) = options.bDownsampled;
                SSBNSettings.__f_Samples(SSBNPass.__f_m_CurrentSettings(self)) = options.sampleType;
                SSBNSettings.__f_Radius(SSBNPass.__f_m_CurrentSettings(self)) *= options.radiiScaler;
                SSBNSettings.__f_Intensity(SSBNPass.__f_m_CurrentSettings(self)) /= options.radiiScaler;
            }
            SSBNPass.__f_m_Material(self) = material;
            SSBNSettings.__f_DirectLightingStrength(SSBNPass.__f_m_CurrentSettings(self)) = SSBNSettings.__f_DirectLightingStrength(featureSettings);
            SSBNPass.__f_m_evalComputeShader(self) = evalComputeShader;
            SSBNPass.__f_m_blurComputeShader(self) = blurComputeShader;
            SSBNPass.__f_kernelID_Eval(self) = -1;
            SSBNPass.__f_kernelID_BlurH(self) = -1;
            SSBNPass.__f_kernelID_BlurV(self) = -1;
            if (SSBNPass.__f_m_evalComputeShader(self) != null) {
                SSBNPass.__f_kernelID_Eval(self) = SSBNPass.__f_m_evalComputeShader(self).HasKernel("SSAO_CS") ? SSBNPass.__f_m_evalComputeShader(self).FindKernel("SSAO_CS") : -1 /* approx: HasKernel check added at merge (no Metal variant of the exported compute shaders) */;
            }
            if (SSBNPass.__f_m_blurComputeShader(self) != null) {
                SSBNPass.__f_kernelID_BlurH(self) = SSBNPass.__f_m_blurComputeShader(self).HasKernel("BlurH_CS") ? SSBNPass.__f_m_blurComputeShader(self).FindKernel("BlurH_CS") : -1 /* approx: HasKernel check added at merge (no Metal variant of the exported compute shaders) */;
                SSBNPass.__f_kernelID_BlurV(self) = SSBNPass.__f_m_blurComputeShader(self).HasKernel("BlurV_CS") ? SSBNPass.__f_m_blurComputeShader(self).FindKernel("BlurV_CS") : -1 /* approx: HasKernel check added at merge (no Metal variant of the exported compute shaders) */;
            }
            self.renderPassEvent = RenderPassEvent.AfterRenderingDeferredLights - 1; // 239
            return SSBNPass.__f_m_Material(self) != null
                && SSBNPass.__f_m_evalComputeShader(self) != null
                && SSBNPass.__f_kernelID_Eval(self) >= 0
                && SSBNPass.__f_kernelID_BlurH(self) >= 0
                && SSBNPass.__f_kernelID_BlurV(self) >= 0
                && SSBNSettings.__f_Intensity(SSBNPass.__f_m_CurrentSettings(self)) > 0f
                && SSBNSettings.__f_Radius(SSBNPass.__f_m_CurrentSettings(self)) > 0f;
        }

        // Camera reconstruction vectors for the pass data, then the material keywords / parameters when they changed.
        [Restores("SSBNPass", "SetupKeywordsAndParameters")]
        public static void SSBNPass_SetupKeywordsAndParameters(SSBNPass self, ref SSBNSettings settings, ref UniversalCameraData cameraData, SPD passData) {
            // approx: native inlines UniversalCameraData.GetViewMatrix / GetProjectionMatrix (their non-XR path:
            // m_ViewMatrix and m_JitterMatrix * m_ProjectionMatrix).
            Matrix4x4 view = cameraData.GetViewMatrix();
            Matrix4x4 proj = cameraData.GetProjectionMatrix();
            SPD.__f_cameraViewProjections(passData) = proj * view;
            SPD.__f_cameraViewFwd(passData) = new Vector4(view.m20, view.m21, view.m22, 0f);

            Matrix4x4 cview = view;
            cview.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
            Matrix4x4 cviewProj = proj * cview;
            Matrix4x4 cviewProjInv = cviewProj.inverse;

            Vector4 topLeftCorner = cviewProjInv.MultiplyPoint(new Vector4(-1f, 1f, -1f, 1f));
            Vector4 topRightCorner = cviewProjInv.MultiplyPoint(new Vector4(1f, 1f, -1f, 1f));
            Vector4 bottomLeftCorner = cviewProjInv.MultiplyPoint(new Vector4(-1f, -1f, -1f, 1f));
            Vector4 farCentre = cviewProjInv.MultiplyPoint(new Vector4(0f, 0f, 1f, 1f));
            SPD.__f_cameraTopLeftCorner(passData) = topLeftCorner;
            SPD.__f_cameraXExtent(passData) = topRightCorner - topLeftCorner;
            SPD.__f_cameraYExtent(passData) = bottomLeftCorner - topLeftCorner;
            SPD.__f_cameraZExtent(passData) = farCentre;

            SMP matParams = new SMP(ref settings);
            bool unchanged = SSBNPass.__f_m_SSAOParamsPrev(self).Equals(ref matParams);
            Material material = SSBNPass.__f_m_Material(self);
            bool hasParams = material.HasProperty(SSBNPass.__f_s_SSAOParamsID());
            bool hasParams2 = SSBNPass.__f_m_Material(self).HasProperty(SSBNPass.__f_s_SSAOParams2ID());
            if (unchanged & hasParams2 & hasParams) return;

            SSBNPass.__f_m_SSAOParamsPrev(self) = matParams;
            // inlined CoreUtils.SetKeyword(Material, string, bool)
            if (SMP.__f_sampleCountHigh(ref matParams)) SSBNPass.__f_m_Material(self).EnableKeyword("_SAMPLE_COUNT_HIGH");
            else SSBNPass.__f_m_Material(self).DisableKeyword("_SAMPLE_COUNT_HIGH");
            if (SMP.__f_sampleCountMedium(ref matParams)) SSBNPass.__f_m_Material(self).EnableKeyword("_SAMPLE_COUNT_MEDIUM");
            else SSBNPass.__f_m_Material(self).DisableKeyword("_SAMPLE_COUNT_MEDIUM");
            if (SMP.__f_sampleCountLow(ref matParams)) SSBNPass.__f_m_Material(self).EnableKeyword("_SAMPLE_COUNT_LOW");
            else SSBNPass.__f_m_Material(self).DisableKeyword("_SAMPLE_COUNT_LOW");
            SSBNPass.__f_m_Material(self).SetVector(SSBNPass.__f_s_SSAOParamsID(), SMP.__f_ssaoParams(ref matParams));
            SSBNPass.__f_m_Material(self).SetVector(SSBNPass.__f_s_SSAOParams2ID(), SMP.__f_ssaoParams2(ref matParams));
        }

        [Restores("SSBNPass", "InitSSAOPassData")]
        public static void SSBNPass_InitSSAOPassData(SSBNPass self, ref SPD data) {
            SPD.__f_material(data) = SSBNPass.__f_m_Material(self);
            SPD.__f_directLightingStrength(data) = SSBNSettings.__f_DirectLightingStrength(SSBNPass.__f_m_CurrentSettings(self));
        }

        // The feature's AddRenderPasses carries the P7Gates switch, so the pass itself has none.
        [Restores("SSBNPass", "RecordRenderGraph")]
        public static void SSBNPass_RecordRenderGraph(SSBNPass self, RenderGraph renderGraph, ContextContainer frameData) {
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            if (SSBNPass.__f_m_runtimeEnabled(self) && !cameraData.camera.orthographic) {
                self.PathActive(renderGraph, frameData, cameraData);
            } else {
                self.PathInactive(renderGraph, frameData);
            }
        }

        [Restores("SSBNPass", "CreateRenderTextureHandles")]
        public static void SSBNPass_CreateRenderTextureHandles(SSBNPass self, RenderGraph renderGraph, UniversalResourceData resourceData, UniversalCameraData cameraData, out TextureHandle aoTexture, out TextureHandle blurTexture, out TextureHandle finalTexture) {
            RenderTextureDescriptor finalTextureDescriptor = cameraData.cameraTargetDescriptor;
            finalTextureDescriptor.colorFormat = RenderTextureFormat.ARGB32;
            finalTextureDescriptor.msaaSamples = 1;
            finalTextureDescriptor.enableRandomWrite = true;
            finalTextureDescriptor.depthStencilFormat = GraphicsFormat.None;
            int downsampleDivider = SSBNSettings.__f_Downsample(SSBNPass.__f_m_CurrentSettings(self)) ? 2 : 1;
            RenderTextureDescriptor aoBlurDescriptor = finalTextureDescriptor;
            aoBlurDescriptor.colorFormat = RenderTextureFormat.ARGB32;
            aoBlurDescriptor.width /= downsampleDivider;
            aoBlurDescriptor.height /= downsampleDivider;
            aoBlurDescriptor.enableRandomWrite = true;
            aoTexture = UniversalRenderer.CreateRenderGraphTexture(renderGraph, aoBlurDescriptor, "_SSAO_OcclusionTexture0", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
            finalTexture = UniversalRenderer.CreateRenderGraphTexture(renderGraph, aoBlurDescriptor, "_ScreenSpaceOcclusionTexture", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
            blurTexture = UniversalRenderer.CreateRenderGraphTexture(renderGraph, aoBlurDescriptor, "_SSAO_OcclusionTexture1", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
        }

        // SSBN on: evaluate the bent normals / AO with a compute shader, blur them horizontally and vertically
        // (bilateral, normal-aware) into _ScreenSpaceOcclusionTexture and enable _SCREEN_SPACE_OCCLUSION.
        [Restores("SSBNPass", "PathActive")]
        public static void SSBNPass_PathActive(SSBNPass self, RenderGraph renderGraph, ContextContainer frameData, UniversalCameraData cameraData) {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            Vector2Int srcSize = new Vector2Int(cameraData.cameraTargetDescriptor.width, cameraData.cameraTargetDescriptor.height);
            // approx: native inlines CreateRenderTextureHandles (same statements)
            self.CreateRenderTextureHandles(renderGraph, resourceData, cameraData, out TextureHandle aoTexture, out TextureHandle blurTexture, out TextureHandle finalTexture);
            TextureHandle cameraDepthTexture = resourceData.cameraDepthTexture;
            TextureHandle cameraNormalsTexture = resourceData.gBuffer[2];

            // approx: native passes the build machine's caller file path and line 308 explicitly.
            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<SPD>("Blit SSBN", out SPD passData)) {
                builder.AllowGlobalStateModification(true);
                builder.AllowPassCulling(false);
                SPD.__f_material(passData) = SSBNPass.__f_m_Material(self);
                SPD.__f_directLightingStrength(passData) = SSBNSettings.__f_DirectLightingStrength(SSBNPass.__f_m_CurrentSettings(self));
                SPD.__f_cameraColor(passData) = resourceData.cameraColor;
                SPD.__f_AOTexture(passData) = aoTexture;
                SPD.__f_finalTexture(passData) = finalTexture;
                SPD.__f_blurTexture(passData) = blurTexture;
                SPD.__f_evalComputeShader(passData) = SSBNPass.__f_m_evalComputeShader(self);
                SPD.__f_blurComputeShader(passData) = SSBNPass.__f_m_blurComputeShader(self);
                SPD.__f_kernel_SSBN(passData) = SSBNPass.__f_kernelID_Eval(self);
                SPD.__f_kernel_blurH(passData) = SSBNPass.__f_kernelID_BlurH(self);
                SPD.__f_kernel_blurV(passData) = SSBNPass.__f_kernelID_BlurV(self);
                bool downsample = SSBNSettings.__f_Downsample(SSBNPass.__f_m_CurrentSettings(self));
                SPD.__f_srcSize(passData) = srcSize;
                SPD.__f_downsampleDiv(passData) = downsample ? 2 : 1;
                self.SetupKeywordsAndParameters(ref SSBNPass.__f_m_CurrentSettings(self), ref cameraData, passData);

                float near = cameraData.camera.nearClipPlane;
                float far = cameraData.camera.farClipPlane;
                float zx, zy;
                if (!SystemInfo.usesReversedZBuffer) {
                    zx = 1f - far / near;
                    zy = far / near;
                } else {
                    zx = far / near - 1f;
                    zy = 1f;
                }
                SPD.__f_zBufferParams(passData) = new Vector4(zx, zy, zx / far, zy / far);
                SPD.__f_projectionParams2(passData) = new Vector4(1f / near, 0f, 0f, 0f);
                SPD.__f_params1(passData) = SMP.__f_ssaoParams(ref SSBNPass.__f_m_SSAOParamsPrev(self));
                SPD.__f_params2(passData) = SMP.__f_ssaoParams2(ref SSBNPass.__f_m_SSAOParamsPrev(self));

                builder.UseTexture(in SPD.__f_AOTexture(passData), AccessFlags.ReadWrite);
                builder.UseTexture(in SPD.__f_blurTexture(passData), AccessFlags.ReadWrite);
                if (cameraDepthTexture.IsValid()) {
                    builder.UseTexture(in cameraDepthTexture, AccessFlags.Read);
                    SPD.__f_cameraDepthTexture(passData) = cameraDepthTexture;
                }
                if (cameraNormalsTexture.IsValid()) {
                    builder.UseTexture(in cameraNormalsTexture, AccessFlags.Read);
                    SPD.__f_cameraNormalsTexture(passData) = cameraNormalsTexture;
                }
                if (finalTexture.IsValid()) {
                    builder.UseTexture(in SPD.__f_finalTexture(passData), AccessFlags.ReadWrite);
                    builder.SetGlobalTextureAfterPass(in finalTexture, SSBNPass.__f_s_SSAOFinalTextureID());
                }
                // SSBNPass.<>c.<PathActive>b__45_0
                builder.SetRenderFunc<SPD>(static (SPD data, UnsafeGraphContext context) => PathActiveRender(data, context));
            }
        }

        static void PathActiveRender(SPD data, UnsafeGraphContext context) {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            cmd.BeginSample("SSBN: Eval");
            ComputeShader evalCS = SPD.__f_evalComputeShader(data);
            int kernelEval = SPD.__f_kernel_SSBN(data);
            if (SPD.__f_cameraColor(data).IsValid()) {
                ComputeCommandBuffer computeCmd = CommandBufferHelpers.GetComputeCommandBuffer(cmd);
                RTHandle source = SPD.__f_cameraColor(data);
                float width = source.rt.width;
                float height = source.rt.height;
                if (source.rt.useDynamicScale) {
                    width *= ScalableBufferManager.widthScaleFactor;
                    height *= ScalableBufferManager.heightScaleFactor;
                }
                Vector4 sourceSize = new Vector4(width, height, 1f / width, 1f / height);
                computeCmd.SetGlobalVector(SSBNPass.__f_s_SourceSizeID(), sourceSize);
                cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_SourceSizeID(), sourceSize);
            }
            cmd.SetComputeTextureParam(SPD.__f_evalComputeShader(data), SPD.__f_kernel_SSBN(data), SSBNPass.__f_s_CameraDepthTextureID(), SPD.__f_cameraDepthTexture(data));
            cmd.SetComputeTextureParam(SPD.__f_evalComputeShader(data), SPD.__f_kernel_SSBN(data), SSBNPass.__f_s_CameraNormalsTextureID(), SPD.__f_cameraNormalsTexture(data));
            cmd.SetComputeTextureParam(SPD.__f_evalComputeShader(data), SPD.__f_kernel_SSBN(data), SSBNPass.__f_s_BNWriteID(), SPD.__f_AOTexture(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_ProjectionParams2ID(), SPD.__f_projectionParams2(data));
            cmd.SetComputeMatrixParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraViewProjectionsID(), SPD.__f_cameraViewProjections(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraViewTopLeftCornerID(), SPD.__f_cameraTopLeftCorner(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraViewXExtentID(), SPD.__f_cameraXExtent(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraViewYExtentID(), SPD.__f_cameraYExtent(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraViewZExtentID(), SPD.__f_cameraZExtent(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraViewForwardID(), SPD.__f_cameraViewFwd(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_ZBufferParamsID(), SPD.__f_zBufferParams(data));
            Vector2Int srcSize = SPD.__f_srcSize(data);
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_CameraDepthTexelSizeID(),
                new Vector4(1f / (float)srcSize.x, 1f / (float)srcSize.y, (float)srcSize.x, (float)srcSize.y));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_SSAOParamsID(), SPD.__f_params1(data));
            cmd.SetComputeVectorParam(SPD.__f_evalComputeShader(data), SSBNPass.__f_s_SSAOParams2ID(), SPD.__f_params2(data));
            CoreUtils.SetKeyword(cmd, SPD.__f_evalComputeShader(data), "_SAMPLE_COUNT_HIGH", SPD.__f_samples(data) == SSBNSettings.AOSampleOption.High);
            CoreUtils.SetKeyword(cmd, SPD.__f_evalComputeShader(data), "_SAMPLE_COUNT_MEDIUM", SPD.__f_samples(data) == SSBNSettings.AOSampleOption.Medium);
            CoreUtils.SetKeyword(cmd, SPD.__f_evalComputeShader(data), "_SAMPLE_COUNT_LOW", SPD.__f_samples(data) == SSBNSettings.AOSampleOption.Low);
            int div = SPD.__f_downsampleDiv(data);
            cmd.DispatchCompute(SPD.__f_evalComputeShader(data), SPD.__f_kernel_SSBN(data),
                (SPD.__f_srcSize(data).x / div + 15) / 16, (SPD.__f_srcSize(data).y / div + 15) / 16, 1);
            cmd.EndSample("SSBN: Eval");

            cmd.BeginSample("SSBN: blur");
            int width2 = SPD.__f_srcSize(data).x / SPD.__f_downsampleDiv(data);
            int height2 = SPD.__f_srcSize(data).y / SPD.__f_downsampleDiv(data);
            int groupsX = (width2 + 7) / 8;
            int groupsY = (height2 + 7) / 8;
            ComputeShader blurCS = SPD.__f_blurComputeShader(data);
            cmd.SetComputeFloatParam(blurCS, SSBNPass.__f_s_BlurDownsampleID(), (float)SPD.__f_downsampleDiv(data));
            cmd.SetComputeIntParam(SPD.__f_blurComputeShader(data), SSBNPass.__f_s_WidthID(), width2);
            cmd.SetComputeIntParam(SPD.__f_blurComputeShader(data), SSBNPass.__f_s_HeightID(), height2);
            cmd.SetComputeVectorParam(SPD.__f_blurComputeShader(data), SSBNPass.__f_s_CameraViewForwardID(), SPD.__f_cameraViewFwd(data));
            // horizontal: AO -> blur temp
            cmd.SetComputeTextureParam(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurH(data), SSBNPass.__f_s_BNWriteID(), SPD.__f_AOTexture(data));
            cmd.SetComputeTextureParam(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurH(data), SSBNPass.__f_s_CameraNormalsTextureID(), SPD.__f_cameraNormalsTexture(data));
            cmd.SetComputeTextureParam(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurH(data), SSBNPass.__f_s_BNBlurTempIDOut(), SPD.__f_blurTexture(data));
            cmd.DispatchCompute(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurH(data), groupsX, groupsY, 1);
            // vertical: blur temp -> final
            cmd.SetComputeTextureParam(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurV(data), SSBNPass.__f_s_BNBlurTempIDIn(), SPD.__f_blurTexture(data));
            cmd.SetComputeTextureParam(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurV(data), SSBNPass.__f_s_CameraNormalsTextureID(), SPD.__f_cameraNormalsTexture(data));
            cmd.SetComputeTextureParam(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurV(data), SSBNPass.__f_s_BNBlurOutID(), SPD.__f_finalTexture(data));
            cmd.DispatchCompute(SPD.__f_blurComputeShader(data), SPD.__f_kernel_blurV(data), groupsX, groupsY, 1);
            cmd.EndSample("SSBN: blur");

            CommandBufferHelpers.GetNativeCommandBuffer(context.cmd).EnableShaderKeyword(SSBNPass.__f_s_SSBNKeyword());
            CommandBufferHelpers.GetNativeCommandBuffer(context.cmd).SetGlobalVector(SSBNPass.__f_s_AmbientOcclusionParamID(),
                new Vector4(1f, 0f, 0f, SPD.__f_directLightingStrength(data)));
        }

        // SSBN off (option disabled or orthographic camera): disable the keyword and reset the AO parameter.
        [Restores("SSBNPass", "PathInactive")]
        public static void SSBNPass_PathInactive(SSBNPass self, RenderGraph renderGraph, ContextContainer frameData) {
            // approx: native passes the build machine's caller file path and line 516 explicitly.
            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<SPD>("Disabled SSBN", out SPD passData)) {
                builder.AllowGlobalStateModification(true);
                builder.AllowPassCulling(false);
                // SSBNPass.<>c.<PathInactive>b__46_0
                builder.SetRenderFunc<SPD>(static (SPD data, UnsafeGraphContext context) => {
                    CommandBufferHelpers.GetNativeCommandBuffer(context.cmd).DisableShaderKeyword(SSBNPass.__f_s_SSBNKeyword());
                    CommandBufferHelpers.GetNativeCommandBuffer(context.cmd).SetGlobalVector(SSBNPass.__f_s_AmbientOcclusionParamID(), new Vector4(1f, 0f, 0f, 0f));
                });
            }
        }

        [Restores("SSBNPass", "OnCameraCleanup")]
        public static void SSBNPass_OnCameraCleanup(SSBNPass self, CommandBuffer cmd) {
            if (cmd == null) throw new ArgumentNullException("cmd");
            cmd.DisableShaderKeyword(SSBNPass.__f_s_SSBNKeyword());
        }

        [Restores("SSBNPass", "Dispose")]
        public static void SSBNPass_Dispose(SSBNPass self) {
            SSBNPass.__f_m_SSAOParamsPrev(self) = default;
            SSBNPass.__f_m_runtimeEnabled(self) = false; // native clears the 40 bytes 240..279 (m_SSAOParamsPrev + m_runtimeEnabled)
        }
    }
}
