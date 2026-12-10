using System;
using Core.Managers;
using Core.Managers.Common;
using Core.Saving;
using Core.Serialization;
using Core.States;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveCommitRuntimeCodex
    {
        [Restores("FinalCustomPostProcessFeature", "RequestThumbnailCapture")]
        public static int RequestThumbnailCapture()
        {
            FinalCustomPostProcessFeature.s_captureRequestId = unchecked(FinalCustomPostProcessFeature.s_captureRequestId + 1);
            FinalCustomPostProcessFeature.s_captureThumbnailRequested = true;
            return FinalCustomPostProcessFeature.s_captureRequestId;
        }

        [Restores("FinalCustomPostProcessFeature", "get_LastCompletedCaptureId")]
        public static int LastCompletedCaptureId()
        {
            return FinalCustomPostProcessFeature.s_lastCompletedCaptureId;
        }

        [Restores("Core.Saving.LoadSaveManager", "SaveInternal")]
        public static void SaveInternal(LoadSaveManager self, string fileName, Action<bool> onFailed, Action onSuccess)
        {
            var state = self.m_saveCommitState;
            if (state == LoadSaveManager.SaveCommitState.Queued || state == LoadSaveManager.SaveCommitState.WritingQueued)
            {
                onFailed?.Invoke(false);
                return;
            }

            byte[] metadata = SaveMetaData.GenerateMetaData(out SaveMetaData meta);
            RuntimeManager.Instance.Serialize(Singleton<SerializationManager>.Instance.GetWriteSerializer(0), true);
            self.m_lastSaveFileName = fileName;
            if (self.ActiveTownProfile != null)
                self.ActiveTownProfile.LastSaveMeta = meta;

            int request = FinalCustomPostProcessFeature.RequestThumbnailCapture();
            self.m_pendingSaveCommit = new LoadSaveManager.PendingSaveCommit
            {
                fileName = fileName,
                meta = metadata,
                onFailed = onFailed,
                onSuccess = onSuccess,
                thumbnailRequestId = request,
                queuedFrame = Time.frameCount
            };
            // Re-read after serialization and capture request, as the native body does.
            self.m_saveCommitState = self.m_saveCommitState == LoadSaveManager.SaveCommitState.Writing
                ? LoadSaveManager.SaveCommitState.WritingQueued
                : LoadSaveManager.SaveCommitState.Queued;
        }

        [Restores("Core.Saving.LoadSaveManager", "TryDispatchPendingSaveCommit")]
        public static void Dispatch(LoadSaveManager self)
        {
            if (self.m_saveCommitState != LoadSaveManager.SaveCommitState.Queued)
                return;

            int completed = FinalCustomPostProcessFeature.LastCompletedCaptureId;
            int requested = self.m_pendingSaveCommit.thumbnailRequestId;
            if (completed < requested)
            {
                if (unchecked(Time.frameCount - self.m_pendingSaveCommit.queuedFrame) < 8)
                    return;

                Core.Debugging.Log.Error(Core.Debugging.LogFilters.Save,
                    string.Format("ERROR: Thumbnail capture for save '{0}' did not run within {1} frames (requested id={2}, last completed={3}, dispatch frame={4}). Committing save with stale or fallback thumbnail.",
                        self.m_pendingSaveCommit.fileName, 8, requested, completed, Time.frameCount), null);
            }

            LoadSaveManager.PendingSaveCommit commit = self.m_pendingSaveCommit;
            self.m_pendingSaveCommit = default;
            Texture2D screenshot = self.GetScreenshotIcon();
            self.m_saveCommitState = LoadSaveManager.SaveCommitState.Writing;
            Singleton<SerializationManager>.Instance.SaveAsync(commit.fileName, self.ActiveTownProfile, commit.meta, screenshot,
                displayMessage => RestoredSaveCommitCallbacksCodex.Failed(self, commit, displayMessage),
                () => RestoredSaveCommitCallbacksCodex.Succeeded(self, commit));
        }

        [Restores("Core.Saving.LoadSaveManager", "GetScreenshotIcon")]
        public static Texture2D GetScreenshotIcon(LoadSaveManager self)
        {
            RenderTexture screenshot = GameState_Pause.LastScreenshotRT;
            RenderTexture target;
            if (screenshot)
            {
                float width = screenshot.width;
                float height = screenshot.height;
                float scaleX;
                float scaleY;
                float offsetX;
                float offsetY;
                if (width < height)
                {
                    scaleX = 1f;
                    scaleY = width / height;
                    offsetX = 0f;
                    offsetY = (1f - scaleY) * 0.5f;
                }
                else
                {
                    scaleX = height / width;
                    scaleY = 1f;
                    offsetX = (1f - scaleX) * 0.5f;
                    offsetY = 0f;
                }

                target = RenderTexture.GetTemporary(256, 256, 0);
                RenderTexture.active = target;
                if (!LoadSaveManager.s_blitMaterialInst)
                    LoadSaveManager.s_blitMaterialInst = new Material(self.m_screenshotBlitMaterial);
                LoadSaveManager.s_blitMaterialInst.SetTexture("_CustomBlitTex", screenshot);
                LoadSaveManager.s_blitMaterialInst.SetVector("_CustomBlitOffsetScale", new Vector4(scaleX, scaleY, offsetX, offsetY));
                Graphics.Blit(null, target, LoadSaveManager.s_blitMaterialInst, 0);
            }
            else
            {
                Texture2D fallback = self.m_screenshotFailedImage;
                target = RenderTexture.GetTemporary(256, 256, 0);
                RenderTexture.active = target;
                Graphics.Blit(fallback, target);
            }

            if (!LoadSaveManager.s_screenshotIconResource)
                LoadSaveManager.s_screenshotIconResource = new Texture2D(256, 256, TextureFormat.RGB24, false, false);
            Texture2D result = LoadSaveManager.s_screenshotIconResource;
            result.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0, true);
            result.Apply(true, false);
            RenderTexture.ReleaseTemporary(target);
            return result;
        }
    }
}
