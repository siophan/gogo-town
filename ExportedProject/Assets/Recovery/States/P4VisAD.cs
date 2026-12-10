using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.Visuals;
using Core.Visuals.Types;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using OQ = Core.Visuals.OcclusionQuerySystem;
using OQFeature = Core.Visuals.OcclusionQueryRGRenderFeature;
using OQPass = Core.Visuals.OcclusionQueryRGRenderFeature.OcclusionQueryPass;

namespace GGT.Recovery.States {
    // Core.Visuals pass 4, part D: the GPU occlusion query. Up to 64 actor visuals register a box (slot); once per
    // camera and frame a compute shader tests the boxes against the camera depth texture, the result comes back
    // through an async readback and a slot is hidden only after 6 readbacks in a row found it hidden on every
    // local player camera.
    public static class P4VisAD {
        const int k_maxSlots = 64;
        const int k_maxCameras = 4;
        const int k_visibilityHoldFrames = 6;

        [Restores("Core.Visuals.OcclusionQuerySystem", ".cctor")]
        public static void OQ_Cctor() {
            OQ.__f_s_slotActorIds() = new int[k_maxSlots];
            OQ.__f_s_slotVisual() = new ActorVisual[k_maxSlots];
            OQ.__f_s_slotLocalExtents() = new Vector3[k_maxSlots];
            OQ.__f_s_slotWorldCenter() = new Vector3[k_maxSlots];
            OQ.__f_s_slotVisible() = new bool[k_maxSlots];
            OQ.__f_s_perCamSlotVisible() = new bool[k_maxCameras, k_maxSlots];
            OQ.__f_s_perCamHasReadback() = new bool[k_maxCameras];
            OQ.__f_s_actorToSlot() = new Dictionary<int, int>();
            OQ.__f_s_freeStack() = new int[k_maxSlots];
            // approx: native sets Enabled = true. Kept off here: the exported OcclusionQuery compute shader only has a
            // D3D11 variant, so on Metal the readback can hide every registered actor. Set to true on Windows.
            OQ.Enabled = false;
            OQ.DebugDraw = false;
            OQ.__f_s_visBuffers() = new ComputeBuffer[k_maxCameras];
            OQ.__f_s_kernelIdx() = -1;
            OQ.__f_s_gpuBoundsScratch() = new OQ.GpuBounds[k_maxSlots];
            OQ.__f_s_lastBoundsUploadFrame() = -1;
            OQ.__f_s_slotRegisterSequence() = new int[k_maxSlots];
            OQ.__f_s_pendingReadbacks() = new Queue<OQ.PendingReadback>();
            OQ.__f_s_idBounds() = Shader.PropertyToID("_Bounds");
            OQ.__f_s_idVisibility() = Shader.PropertyToID("_Visibility");
            OQ.__f_s_idDepthTex() = Shader.PropertyToID("_OQDepthTexture");
            OQ.__f_s_idVPMatrix() = Shader.PropertyToID("_ViewProjMatrix");
            OQ.__f_s_idSlotCount() = Shader.PropertyToID("_SlotCount");
            OQ.__f_s_idReverseZ() = Shader.PropertyToID("_ReverseZ");
            OQ.__f_s_idInvVP() = Shader.PropertyToID("_InvViewProjMatrix");
            OQ.__f_s_idCamWorldPos() = Shader.PropertyToID("_CameraWorldPos");
            OQ.__f_s_idJitter() = Shader.PropertyToID("_SampleJitter");
            OQ.__f_k_jitterPattern() = new Vector2[4] {
                new Vector2(0.25f, 0.25f),
                new Vector2(0.75f, 0.25f),
                new Vector2(0.25f, 0.75f),
                new Vector2(0.75f, 0.75f),
            };
            OQ.__f_s_slotVisibilityHold() = new int[k_maxSlots];
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "EnsureInit")]
        public static void OQ_EnsureInit() {
            if (OQ.__f_s_initialized()) return;
            OQ.ResetState();
            OQ.__f_s_initialized() = true;
            if (!OQ.__f_s_endCameraRenderingHooked()) {
                RenderPipelineManager.endCameraRendering += OQ.OnEndCameraRendering;
                OQ.__f_s_endCameraRenderingHooked() = true;
            }
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "ResetState")]
        public static void OQ_ResetState() {
            for (int i = 0; i < k_maxSlots; i++) {
                OQ.__f_s_slotActorIds()[i] = -1;
                OQ.__f_s_slotVisual()[i] = null;
                OQ.__f_s_slotVisible()[i] = true;
                OQ.__f_s_slotVisibilityHold()[i] = 0;
                OQ.__f_s_freeStack()[i] = k_maxSlots - 1 - i;
                OQ.__f_s_slotRegisterSequence()[i] = 0;
                for (int cam = 0; cam < k_maxCameras; cam++) OQ.__f_s_perCamSlotVisible()[cam, i] = true;
            }
            for (int cam = 0; cam < k_maxCameras; cam++) OQ.__f_s_perCamHasReadback()[cam] = false;
            OQ.__f_s_freeStackTop() = k_maxSlots;
            OQ.__f_s_actorToSlot().Clear();
            OQ.__f_s_pendingReadbacks().Clear();
            OQ.__f_s_jitterPhase() = 0;
            OQ.__f_s_lastBoundsUploadFrame() = -1;
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "BindComputeShader")]
        public static void OQ_BindComputeShader(ComputeShader a_shader) {
            if (a_shader == null) return;
            if ((object)OQ.__f_s_computeShader() == a_shader && OQ.__f_s_kernelIdx() >= 0) return;
            // approx: not in native. The exported compute shader only has a D3D11 variant; on other graphics APIs
            // FindKernel throws inside the URP renderer constructor and aborts camera creation. Leave the system
            // without GPU resources there (AddRenderPasses and RecordRenderGraph then skip it).
            if (!a_shader.HasKernel("CSOcclusionTest")) return;
            OQ.__f_s_computeShader() = a_shader;
            OQ.__f_s_kernelIdx() = a_shader.FindKernel("CSOcclusionTest");
            if (OQ.__f_s_boundsBuffer() == null) OQ.__f_s_boundsBuffer() = new ComputeBuffer(k_maxSlots, 32); // k_gpuBoundsStride
            for (int cam = 0; cam < k_maxCameras; cam++) {
                if (OQ.__f_s_visBuffers()[cam] == null) OQ.__f_s_visBuffers()[cam] = new ComputeBuffer(k_maxSlots, 4);
            }
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "DisposeGpuResources")]
        public static void OQ_DisposeGpuResources() {
            OQ.__f_s_boundsBuffer()?.Dispose();
            OQ.__f_s_boundsBuffer() = null;
            for (int cam = 0; cam < k_maxCameras; cam++) {
                OQ.__f_s_visBuffers()[cam]?.Dispose();
                OQ.__f_s_visBuffers()[cam] = null;
            }
            OQ.__f_s_computeShader() = null;
            OQ.__f_s_kernelIdx() = -1;
            OQ.__f_s_pendingReadbacks().Clear();
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "get_HasGpuResources")]
        public static bool OQ_get_HasGpuResources() {
            return OQ.__f_s_computeShader() != null && OQ.__f_s_boundsBuffer() != null && OQ.__f_s_visBuffers()[0] != null;
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "OnGameExit")]
        public static void OQ_OnGameExit() => OQ.ResetState();

        // Takes a free slot for the actor (false when all 64 are in use); the slot starts visible.
        [Restores("Core.Visuals.OcclusionQuerySystem", "Register")]
        public static bool OQ_Register(int a_actorId, ActorVisual a_visual) {
            OQ.EnsureInit();
            if (OQ.__f_s_actorToSlot().ContainsKey(a_actorId)) return true;
            if (OQ.__f_s_freeStackTop() == 0) return false;
            int slot = OQ.__f_s_freeStack()[--OQ.__f_s_freeStackTop()];
            OQ.__f_s_slotActorIds()[slot] = a_actorId;
            OQ.__f_s_slotVisual()[slot] = a_visual;
            OQ.__f_s_slotLocalExtents()[slot] = a_visual != null ? a_visual.OcclusionBoundsLocalExtents : Vector3.zero;
            OQ.__f_s_slotWorldCenter()[slot] = a_visual != null ? a_visual.transform.position + a_visual.OcclusionBoundsLocalCenter : Vector3.zero;
            OQ.__f_s_slotVisible()[slot] = true;
            OQ.__f_s_slotVisibilityHold()[slot] = k_visibilityHoldFrames;
            OQ.__f_s_slotRegisterSequence()[slot] = ++OQ.__f_s_dispatchSequence();
            OQ.__f_s_actorToSlot()[a_actorId] = slot;
            for (int cam = 0; cam < k_maxCameras; cam++) OQ.__f_s_perCamSlotVisible()[cam, slot] = true;
            return true;
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "Unregister")]
        public static void OQ_Unregister(int a_actorId) {
            OQ.EnsureInit();
            if (!OQ.__f_s_actorToSlot().TryGetValue(a_actorId, out int slot)) return;
            OQ.__f_s_slotActorIds()[slot] = -1;
            OQ.__f_s_slotVisual()[slot] = null;
            OQ.__f_s_freeStack()[OQ.__f_s_freeStackTop()++] = slot;
            OQ.__f_s_actorToSlot().Remove(a_actorId);
        }

        // Refreshes the boxes of the registered visuals.
        [Restores("Core.Visuals.OcclusionQuerySystem", "Tick")]
        public static void OQ_Tick() {
            OQ.EnsureInit();
            for (int i = 0; i < k_maxSlots; i++) {
                if (OQ.__f_s_slotActorIds()[i] < 0) continue;
                ActorVisual visual = OQ.__f_s_slotVisual()[i];
                if (visual == null) continue;
                OQ.__f_s_slotLocalExtents()[i] = visual.OcclusionBoundsLocalExtents;
                OQ.__f_s_slotWorldCenter()[i] = visual.transform.position + visual.OcclusionBoundsLocalCenter;
            }
        }

        // Index of the local player whose camera this is (iteration order of the local players), -1 for any other
        // camera or past the 4th player.
        [Restores("Core.Visuals.OcclusionQuerySystem", "GetLocalPlayerCameraIndex")]
        public static int OQ_GetLocalPlayerCameraIndex(Camera a_camera) {
            if (a_camera == null) return -1;
            if (SingletonManager<PlayerManager>.Instance == null) return -1;
            int index = 0;
            foreach (PlayerWrapper_Local wrapper in SingletonManager<PlayerManager>.Instance.m_localPlayers.Values) {
                if (index >= k_maxCameras) return -1;
                if (wrapper?.m_cameraModule?.Camera == a_camera) return index;
                index++;
            }
            return -1;
        }

        // Queues the compute dispatch and the readback of this camera's result on the command buffer; the boxes
        // are uploaded once per frame.
        [Restores("Core.Visuals.OcclusionQuerySystem", "Dispatch")]
        public static void OQ_Dispatch(CommandBuffer a_cmd, Camera a_camera, RenderTargetIdentifier a_depthTexture, Matrix4x4 a_viewProj, Matrix4x4 a_invViewProj, Vector3 a_cameraWorldPos) {
            if (!OQ.Enabled) return;
            if (!OQ.HasGpuResources) return;
            int camIdx = OQ.GetLocalPlayerCameraIndex(a_camera);
            if (camIdx < 0) return;

            int frame = Time.frameCount;
            if (OQ.__f_s_lastBoundsUploadFrame() != frame) {
                OQ.__f_s_lastBoundsUploadFrame() = frame;
                for (int i = 0; i < k_maxSlots; i++) {
                    if (OQ.__f_s_slotActorIds()[i] >= 0) {
                        OQ.__f_s_gpuBoundsScratch()[i].Center = OQ.__f_s_slotWorldCenter()[i];
                        OQ.__f_s_gpuBoundsScratch()[i].Extents = OQ.__f_s_slotLocalExtents()[i];
                    } else {
                        OQ.__f_s_gpuBoundsScratch()[i].Center = Vector4.zero;
                        OQ.__f_s_gpuBoundsScratch()[i].Extents = Vector4.zero;
                    }
                }
                OQ.__f_s_boundsBuffer().SetData(OQ.__f_s_gpuBoundsScratch());
                OQ.__f_s_jitterPhase() = (OQ.__f_s_jitterPhase() + 1) & 3;
            }

            a_cmd.SetComputeBufferParam(OQ.__f_s_computeShader(), OQ.__f_s_kernelIdx(), OQ.__f_s_idBounds(), OQ.__f_s_boundsBuffer());
            a_cmd.SetComputeBufferParam(OQ.__f_s_computeShader(), OQ.__f_s_kernelIdx(), OQ.__f_s_idVisibility(), OQ.__f_s_visBuffers()[camIdx]);
            a_cmd.SetComputeTextureParam(OQ.__f_s_computeShader(), OQ.__f_s_kernelIdx(), OQ.__f_s_idDepthTex(), a_depthTexture);
            a_cmd.SetComputeMatrixParam(OQ.__f_s_computeShader(), OQ.__f_s_idVPMatrix(), a_viewProj);
            a_cmd.SetComputeMatrixParam(OQ.__f_s_computeShader(), OQ.__f_s_idInvVP(), a_invViewProj);
            a_cmd.SetComputeVectorParam(OQ.__f_s_computeShader(), OQ.__f_s_idCamWorldPos(), a_cameraWorldPos);
            a_cmd.SetComputeIntParam(OQ.__f_s_computeShader(), OQ.__f_s_idSlotCount(), k_maxSlots);
            a_cmd.SetComputeIntParam(OQ.__f_s_computeShader(), OQ.__f_s_idReverseZ(), SystemInfo.usesReversedZBuffer ? 1 : 0);
            a_cmd.SetComputeVectorParam(OQ.__f_s_computeShader(), OQ.__f_s_idJitter(), OQ.__f_k_jitterPattern()[OQ.__f_s_jitterPhase()]);
            a_cmd.DispatchCompute(OQ.__f_s_computeShader(), OQ.__f_s_kernelIdx(), 1, 1, 1);

            OQ.PendingReadback pending = default;
            pending.CamIdx = camIdx;
            pending.DispatchSeq = ++OQ.__f_s_dispatchSequence();
            OQ.__f_s_pendingReadbacks().Enqueue(pending);
            a_cmd.RequestAsyncReadback(OQ.__f_s_visBuffers()[camIdx], OQ.OnReadbackComplete);
        }

        // Readbacks complete in the order they were requested. A slot registered after the dispatch keeps its
        // state; a slot seen by any camera that has reported is visible for at least the next 6 readbacks.
        [Restores("Core.Visuals.OcclusionQuerySystem", "OnReadbackComplete")]
        public static void OQ_OnReadbackComplete(AsyncGPUReadbackRequest a_req) {
            if (OQ.__f_s_pendingReadbacks().Count == 0) return;
            OQ.PendingReadback pending = OQ.__f_s_pendingReadbacks().Dequeue();
            if (a_req.hasError) return;
            OQ.__f_s_perCamHasReadback()[pending.CamIdx] = true;
            NativeArray<uint> data = a_req.GetData<uint>(0);

            for (int i = 0; i < k_maxSlots; i++) {
                if (OQ.__f_s_slotActorIds()[i] < 0) continue;
                if (OQ.__f_s_slotRegisterSequence()[i] > pending.DispatchSeq) continue;
                OQ.__f_s_perCamSlotVisible()[pending.CamIdx, i] = data[i] != 0;
            }

            for (int i = 0; i < k_maxSlots; i++) {
                if (OQ.__f_s_slotActorIds()[i] < 0) continue;
                bool visible = false;
                for (int cam = 0; cam < k_maxCameras; cam++) {
                    if (OQ.__f_s_perCamHasReadback()[cam] && OQ.__f_s_perCamSlotVisible()[cam, i]) {
                        visible = true;
                        break;
                    }
                }
                if (visible) {
                    OQ.__f_s_slotVisibilityHold()[i] = k_visibilityHoldFrames;
                    OQ.__f_s_slotVisible()[i] = true;
                } else if (OQ.__f_s_slotVisibilityHold()[i] > 0) {
                    OQ.__f_s_slotVisibilityHold()[i]--;
                } else {
                    OQ.__f_s_slotVisible()[i] = false;
                }
            }
        }

        // DebugDraw: the registered boxes as wire boxes over the player cameras (green visible, red hidden, grey
        // while the system is disabled).
        [Restores("Core.Visuals.OcclusionQuerySystem", "OnEndCameraRendering")]
        public static void OQ_OnEndCameraRendering(ScriptableRenderContext a_ctx, Camera a_cam) {
            if (!OQ.DebugDraw) return;
            if (a_cam == null) return;
            if (OQ.GetLocalPlayerCameraIndex(a_cam) < 0) return;
            OQ.EnsureDebugLineMaterial();
            bool renderIntoTexture = a_cam.targetTexture != null;
            GL.PushMatrix();
            OQ.__f_s_debugLineMaterial().SetPass(0);
            GL.Viewport(a_cam.pixelRect);
            GL.modelview = a_cam.worldToCameraMatrix;
            GL.LoadProjectionMatrix(GL.GetGPUProjectionMatrix(a_cam.projectionMatrix, renderIntoTexture));
            GL.Begin(GL.LINES);
            for (int i = 0; i < k_maxSlots; i++) {
                if (OQ.__f_s_slotActorIds()[i] < 0) continue;
                Color colour;
                if (!OQ.Enabled) colour = new Color(0.5f, 0.5f, 0.5f, 1f);
                else if (OQ.__f_s_slotVisible()[i]) colour = new Color(0f, 1f, 0f, 1f);
                else colour = new Color(1f, 0f, 0f, 1f);
                GL.Color(colour);
                OQ.EmitWireBoxLines(OQ.__f_s_slotWorldCenter()[i], OQ.__f_s_slotLocalExtents()[i]);
            }
            GL.End();
            GL.PopMatrix();
        }

        [Restores("Core.Visuals.OcclusionQuerySystem", "EnsureDebugLineMaterial")]
        public static void OQ_EnsureDebugLineMaterial() {
            if (OQ.__f_s_debugLineMaterial() != null) return;
            Material material = new Material(Shader.Find("Hidden/Internal-Colored"));
            material.hideFlags = HideFlags.HideAndDontSave;
            OQ.__f_s_debugLineMaterial() = material;
            OQ.__f_s_debugLineMaterial().SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            OQ.__f_s_debugLineMaterial().SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            OQ.__f_s_debugLineMaterial().SetInt("_Cull", (int)CullMode.Off);
            OQ.__f_s_debugLineMaterial().SetInt("_ZWrite", 0);
        }

        // The 12 edges of the box as GL line vertex pairs: bottom ring, top ring, then the four uprights.
        [Restores("Core.Visuals.OcclusionQuerySystem", "EmitWireBoxLines")]
        public static void OQ_EmitWireBoxLines(Vector3 a_center, Vector3 a_extents) {
            Vector3 p0 = a_center + new Vector3(-a_extents.x, -a_extents.y, -a_extents.z);
            Vector3 p1 = a_center + new Vector3(-a_extents.x, -a_extents.y, a_extents.z);
            Vector3 p2 = a_center + new Vector3(-a_extents.x, a_extents.y, -a_extents.z);
            Vector3 p3 = a_center + new Vector3(-a_extents.x, a_extents.y, a_extents.z);
            Vector3 p4 = a_center + new Vector3(a_extents.x, -a_extents.y, -a_extents.z);
            Vector3 p5 = a_center + new Vector3(a_extents.x, -a_extents.y, a_extents.z);
            Vector3 p6 = a_center + new Vector3(a_extents.x, a_extents.y, -a_extents.z);
            Vector3 p7 = a_center + new Vector3(a_extents.x, a_extents.y, a_extents.z);
            GL.Vertex3(p0.x, p0.y, p0.z); GL.Vertex3(p1.x, p1.y, p1.z);
            GL.Vertex3(p1.x, p1.y, p1.z); GL.Vertex3(p5.x, p5.y, p5.z);
            GL.Vertex3(p5.x, p5.y, p5.z); GL.Vertex3(p4.x, p4.y, p4.z);
            GL.Vertex3(p4.x, p4.y, p4.z); GL.Vertex3(p0.x, p0.y, p0.z);
            GL.Vertex3(p2.x, p2.y, p2.z); GL.Vertex3(p3.x, p3.y, p3.z);
            GL.Vertex3(p3.x, p3.y, p3.z); GL.Vertex3(p7.x, p7.y, p7.z);
            GL.Vertex3(p7.x, p7.y, p7.z); GL.Vertex3(p6.x, p6.y, p6.z);
            GL.Vertex3(p6.x, p6.y, p6.z); GL.Vertex3(p2.x, p2.y, p2.z);
            GL.Vertex3(p0.x, p0.y, p0.z); GL.Vertex3(p2.x, p2.y, p2.z);
            GL.Vertex3(p1.x, p1.y, p1.z); GL.Vertex3(p3.x, p3.y, p3.z);
            GL.Vertex3(p4.x, p4.y, p4.z); GL.Vertex3(p6.x, p6.y, p6.z);
            GL.Vertex3(p5.x, p5.y, p5.z); GL.Vertex3(p7.x, p7.y, p7.z);
        }

        // ---- OcclusionQueryRGRenderFeature: the URP renderer feature that runs the dispatch after the opaques.

        [Restores("Core.Visuals.OcclusionQueryRGRenderFeature", ".ctor")]
        public static void Feature_Ctor(OQFeature self) {
            self.m_event = RenderPassEvent.AfterRenderingOpaques;
        }

        [Restores("Core.Visuals.OcclusionQueryRGRenderFeature", "Create")]
        public static void Feature_Create(OQFeature self) {
            if (self.m_computeShader != null) {
                OQ.BindComputeShader(self.m_computeShader);
                OQPass pass = new OQPass();
                pass.renderPassEvent = self.m_event;
                pass.FlipProjectionY = self.m_flipProjectionY;
                self.m_pass = pass;
                return;
            }
            Debug.LogWarning("OcclusionQueryRGRenderFeature: ComputeShader not assigned; feature will be inactive.");
            self.m_pass = null;
        }

        [Restores("Core.Visuals.OcclusionQueryRGRenderFeature", "Dispose")]
        public static void Feature_Dispose(OQFeature self, bool a_disposing) {
            if (a_disposing) OQ.DisposeGpuResources();
        }

        [Restores("Core.Visuals.OcclusionQueryRGRenderFeature", "AddRenderPasses")]
        public static void Feature_AddRenderPasses(OQFeature self, ScriptableRenderer a_renderer, ref RenderingData a_renderingData) {
            if (self.m_pass == null) return;
            // frameData.Get<UniversalCameraData>().cameraType; RenderingData.frameData is internal, the public
            // CameraData wrapper reads the same field.
            CameraType cameraType = a_renderingData.cameraData.cameraType;
            if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection) return;
            if (!OQ.Enabled) return;
            if (!OQ.HasGpuResources) return;
            self.m_pass.FlipProjectionY = self.m_flipProjectionY;
            a_renderer.EnqueuePass(self.m_pass);
        }

        [Restores("Core.Visuals.OcclusionQueryRGRenderFeature/OcclusionQueryPass", "RecordRenderGraph")]
        public static void Pass_RecordRenderGraph(OQPass self, RenderGraph a_renderGraph, ContextContainer a_frameData) {
            if (!OQ.Enabled) return;
            if (!OQ.HasGpuResources) return;
            UniversalResourceData resourceData = a_frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = a_frameData.Get<UniversalCameraData>();
            TextureHandle depthTexture = resourceData.cameraDepthTexture;
            if (!depthTexture.IsValid()) return;

            // approx: native passes sampler = null and the build machine's caller file / line 92 explicitly.
            using (IUnsafeRenderGraphBuilder builder = a_renderGraph.AddUnsafePass<OQPass.PassData>("OcclusionQueryDispatch", out OQPass.PassData passData)) {
                passData.DepthTexture = depthTexture;
                Matrix4x4 view = cameraData.GetViewMatrix();
                Matrix4x4 projection = GL.GetGPUProjectionMatrix(cameraData.GetProjectionMatrix(), self.FlipProjectionY);
                passData.ViewProj = projection * view;
                passData.InvViewProj = passData.ViewProj.inverse;
                passData.CameraWorldPos = cameraData.camera.transform.position;
                passData.Camera = cameraData.camera;
                builder.UseTexture(depthTexture, AccessFlags.Read);
                builder.AllowPassCulling(false);
                // OcclusionQueryPass.<>c.<RecordRenderGraph>b__2_0
                builder.SetRenderFunc<OQPass.PassData>(static (OQPass.PassData a_data, UnsafeGraphContext a_ctx) => {
                    CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(a_ctx.cmd);
                    RTHandle depth = a_data.DepthTexture;
                    OQ.Dispatch(cmd, a_data.Camera, depth, a_data.ViewProj, a_data.InvViewProj, a_data.CameraWorldPos);
                });
            }
        }
    }
}
