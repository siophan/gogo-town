using System.Collections.Generic;
using Core.Cameras;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Feature = TAARenderPass;
using Pass = TAARenderPass.CustomRenderPass;
using CameraData = TAARenderPass.CustomRenderPass.PerCameraData;

namespace GGT.Recovery.States
{
    public static class RestoredTAARegistrationCodex
    {
        private const string PassType = "TAARenderPass/CustomRenderPass";
        private const string CameraDataType = PassType + "/PerCameraData";

        [Restores("TAARenderPass/TAASettings", ".ctor")]
        public static void SettingsConstructor(Feature.TAASettings self)
        {
            self.feedbackMin = 0.88f;
            self.feedbackMax = 0.97f;
        }

        [Restores("TAARenderPass", ".ctor")]
        public static void FeatureConstructor(Feature self)
        {
            self.m_settings = new Feature.TAASettings();
            self.SetActive(true);
        }

        [Restores("TAARenderPass", "Create")]
        public static void Create(Feature self)
        {
            self.m_ScriptablePass = new Pass();
            self.m_ScriptablePass.Init(self.m_settings);
            self.m_ScriptablePass.renderPassEvent = (RenderPassEvent)550;
        }

        [Restores("TAARenderPass", "AddRenderPasses")]
        public static void AddRenderPasses(Feature self, ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            self.m_ScriptablePass.RendererSetup(renderer, ref renderingData);
            renderer.EnqueuePass(self.m_ScriptablePass);
        }

        [Restores("TAARenderPass", "Dispose")]
        public static void FeatureDispose(Feature self, bool disposing)
        {
            self.m_ScriptablePass?.Dispose();
        }

        [Restores(PassType, ".ctor")]
        public static void PassConstructor(Pass self)
        {
            Pass.__f_m_perCameraData(self) = new Dictionary<Camera, CameraData>();
            Pass.__f_m_deadCameraScratch(self) = new List<Camera>();
            Pass.__f_m_lastSweepFrame(self) = -1;
        }

        [Restores(PassType, "Init")]
        public static void Init(Pass self, Feature.TAASettings settings)
        {
            Pass.Instance = self;
            Pass.__f_m_settingsRef(self) = settings;
        }

        [Restores(PassType, "RendererSetup")]
        public static void RendererSetup(Pass self, ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            Pass.__f_m_renderer(self) = renderer;
            self.EnsureMaterial(ref Pass.__f_m_reprojectionMaterial(self), Pass.__f_m_settingsRef(self).reprojectionShader);
            self.SweepDeadCameras();
            var history = self.EnsurePerCameraData(renderingData.cameraData.camera);
            // The resolve shader samples the active color buffer, including on SingleCameraRequest targets.
            self.requiresIntermediateTexture = history.IsAAEnabled();
        }

        [Restores(PassType, "EnsureMaterial")]
        public static void EnsureMaterial(Pass self, ref Material material, Shader shader)
        {
            if (!material && shader)
            {
                material = new Material(shader);
                material.hideFlags = (HideFlags)52;
            }
        }

        [Restores(PassType, "EnsurePerCameraData")]
        public static CameraData EnsurePerCameraData(Pass self, Camera camera)
        {
            var cameras = Pass.__f_m_perCameraData(self);
            if (!cameras.TryGetValue(camera, out CameraData data))
            {
                data = new CameraData();
                data.m_reprojectionBuffer = new RTHandle[2];
                data.TAARef = camera.GetComponent<TAACameraData>();
                data.m_reprojectionIndex = -1;
                data.m_isCachedScreenshotProvider = PlayerCamera.TryGetPlayerCamera(camera, out PlayerCamera playerCamera)
                    && (int)playerCamera.LocalSource.LocalId == 0;
                cameras.Add(camera, data);
            }

            bool firstChanged = self.EnsureRenderTarget(0, ref data.m_reprojectionBuffer[0], camera.pixelWidth,
                camera.pixelHeight, (RenderTextureFormat)22, FilterMode.Bilinear);
            bool secondChanged = self.EnsureRenderTarget(1, ref data.m_reprojectionBuffer[1], camera.pixelWidth,
                camera.pixelHeight, (RenderTextureFormat)22, FilterMode.Bilinear);
            if (firstChanged | secondChanged)
                data.m_reprojectionIndex = -1;
            return data;
        }

        [Restores(PassType, "EnsureRenderTarget")]
        public static bool EnsureRenderTarget(Pass self, int index, ref RTHandle target, int width,
            int height, RenderTextureFormat format, FilterMode filterMode)
        {
            if (target != null && (!target.rt.IsCreated() || target.rt.width != width ||
                target.rt.height != height || target.rt.format != format || target.rt.filterMode != filterMode))
            {
                target.Release();
                target = null;
            }
            if (target == null)
            {
                var descriptor = new RenderTextureDescriptor(width, height, format, 0);
                descriptor.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(descriptor.graphicsFormat);
                target = RTHandles.Alloc(descriptor, filterMode, TextureWrapMode.Clamp, false, 1, 0f,
                    string.Format("TAAReprojBuffer_{0}", index));
            }
            if (target.rt.IsCreated())
                return false;

            target.rt.Create();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target.rt;
            GL.Clear(false, true, Color.clear, 1f);
            RenderTexture.active = previous;
            return true;
        }

        [Restores(PassType, "SweepDeadCameras")]
        public static void SweepDeadCameras(Pass self)
        {
            if (Time.frameCount == Pass.__f_m_lastSweepFrame(self))
                return;
            Pass.__f_m_lastSweepFrame(self) = Time.frameCount;
            var scratch = Pass.__f_m_deadCameraScratch(self);
            scratch.Clear();
            foreach (var pair in Pass.__f_m_perCameraData(self))
            {
                if (!pair.Key)
                    scratch.Add(pair.Key);
            }
            for (int index = 0; index < scratch.Count; index++)
            {
                Camera camera = scratch[index];
                if (Pass.__f_m_perCameraData(self).TryGetValue(camera, out CameraData data))
                {
                    data.Dispose();
                    Pass.__f_m_perCameraData(self).Remove(camera);
                }
            }
            scratch.Clear();
        }

        [Restores(PassType, "Dispose")]
        public static void PassDispose(Pass self)
        {
            foreach (CameraData data in Pass.__f_m_perCameraData(self).Values)
                data.Dispose();
            if (Pass.__f_m_reprojectionMaterial(self))
            {
                if (Application.isPlaying)
                    Object.Destroy(Pass.__f_m_reprojectionMaterial(self));
                else
                    Object.DestroyImmediate(Pass.__f_m_reprojectionMaterial(self));
                Pass.__f_m_reprojectionMaterial(self) = null;
            }
        }

        [Restores(CameraDataType, "Dispose")]
        public static void CameraDataDispose(CameraData self)
        {
            if (self.m_reprojectionBuffer == null)
                return;
            for (int index = 0; index < self.m_reprojectionBuffer.Length; index++)
            {
                if (self.m_reprojectionBuffer[index] != null)
                {
                    self.m_reprojectionBuffer[index].Release();
                    self.m_reprojectionBuffer[index] = null;
                }
            }
        }

        [Restores(CameraDataType, "IsAAEnabled")]
        public static bool IsAAEnabled(CameraData self)
        {
            return self.TAARef && self.TAARef.bAAEnabled;
        }
    }
}
