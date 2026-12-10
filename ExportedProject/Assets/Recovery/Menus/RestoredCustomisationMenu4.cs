using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Addressable;
using Core.Debugging;
using Core.Managers;
using Core.UI;
using Core.UI.Components;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace GGT.Recovery.Menus {
    // Leaf dependencies of UIV_CommonIcon (RestoredCustomisationMenu2.cs), translated from native code
    // (Recovery/native-analysis/IsilDump/DWC.Core/Core/UI/Components/UIC_AddressableImage.txt,
    // Core/Addressable/AddressableLoad`2.txt): the addressable-sprite image every item icon uses.
    public static class RestoredCustomisationMenu4 {
        // Unity "alive" test (native inlines Object.op_Implicit).
        static bool Alive(UnityEngine.Object a_object) => a_object != null;

        // ================================================================ AddressableLoad<TReference, TValue> (leaf of UIC_AddressableImage)
        // One bound addressable asset: Load() starts (or re-reports) the load, OnLoadComplete delivers the value.

        [Restores("Core.Addressable.AddressableLoad`2", ".ctor")]
        public static void AddressableLoad_Ctor<TReference, TValue>(AddressableLoad<TReference, TValue> self) where TReference : AssetReference =>
            self.OnLoadComplete = new Callback<TValue>();

        // NOT RESTORED: Finalize() (native: ReleaseBound(true)); it would run Addressables calls on the finalizer thread.

        [Restores("Core.Addressable.AddressableLoad`2", "get_Value")]
        public static TValue AddressableLoad_get_Value<TReference, TValue>(AddressableLoad<TReference, TValue> self) where TReference : AssetReference {
            ref var handle = ref AddressableLoad<TReference, TValue>.__f_m_handle(self);
            return handle.IsValid() && handle.IsDone ? handle.Result : default;
        }

        // Returns true when the value is available now (OnLoadComplete has already fired), false while it loads.
        [Restores("Core.Addressable.AddressableLoad`2", "Load")]
        public static bool AddressableLoad_Load<TReference, TValue>(AddressableLoad<TReference, TValue> self, TReference a_reference) where TReference : AssetReference {
            if (a_reference == null) { self.ReleaseBound(false); return true; }
            ref var bound = ref AddressableLoad<TReference, TValue>.__f_m_ref(self);
            if (bound != null && bound.RuntimeKey == a_reference.RuntimeKey) {   // reference comparison of the key objects, as native
                if (!self.IsLoading) self.TriggerOnComplete();
                return !self.IsLoading;
            }
            self.ReleaseBound(false);
            bound = a_reference;
            if (bound == null || !bound.RuntimeKeyIsValid()) return true;
            ref var handle = ref AddressableLoad<TReference, TValue>.__f_m_handle(self);
            // approx: native is Addressables.LoadAssetAsync<TValue>(m_ref). The export has no Addressables catalog, so the
            // asset comes from ExportedAssets and is wrapped in an already completed handle (same as LoadAssetSync in
            // RestoredTerrainVisuals). An asset missing from the export becomes a failed handle, the way a failed
            // native load ends: the error is logged and OnLoadComplete fires with no value.
            TValue value = default;
            string error = null;
            try { value = (TValue)(object)ExportedAssets.Load(bound.AssetGUID, typeof(TValue), bound.SubObjectName); }
            catch (Exception e) when (e is KeyNotFoundException || e is System.IO.FileNotFoundException) {
                error = e.Message;
                Debug.LogError("[Recovery] AddressableLoad: " + e.Message);
            }
            handle = Addressables.ResourceManager.CreateCompletedOperation(value, error);
            if (!handle.IsValid()) throw new Exception(string.Format("Invalid handle for {0}", bound));
            if (handle.IsDone) { self.TriggerOnComplete(); return true; }
            self.IsLoading = true;
            handle.Completed += self.HandleOnLoadComplete;
            return false;
        }

        [Restores("Core.Addressable.AddressableLoad`2", "HandleOnLoadComplete")]
        public static void AddressableLoad_HandleOnLoadComplete<TReference, TValue>(AddressableLoad<TReference, TValue> self,
                AsyncOperationHandle<TValue> a_handle) where TReference : AssetReference {
            if (a_handle.IsValid()) {
                switch (a_handle.Status) {
                    case AsyncOperationStatus.None:
                    case AsyncOperationStatus.Failed:
                        Log.Error(string.Format("OnLoadComplete {0}", a_handle.Status), null);
                        goto case AsyncOperationStatus.Succeeded;
                    case AsyncOperationStatus.Succeeded:
                        self.IsLoading = false;
                        a_handle.Completed -= self.HandleOnLoadComplete;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            } else {
                Log.Error(string.Format("HandleOnLoadComplete: Invalid Handle when trying to load {0}",
                    AddressableLoad<TReference, TValue>.__f_m_ref(self)), null);
                self.IsLoading = false;
            }
            self.TriggerOnComplete();
        }

        [Restores("Core.Addressable.AddressableLoad`2", "TriggerOnComplete")]
        public static void AddressableLoad_TriggerOnComplete<TReference, TValue>(AddressableLoad<TReference, TValue> self) where TReference : AssetReference =>
            self.OnLoadComplete.Invoke(self.Value);

        [Restores("Core.Addressable.AddressableLoad`2", "ReleaseBound")]
        public static void AddressableLoad_ReleaseBound<TReference, TValue>(AddressableLoad<TReference, TValue> self, bool a_clearEvents) where TReference : AssetReference {
            ref var bound = ref AddressableLoad<TReference, TValue>.__f_m_ref(self);
            ref var handle = ref AddressableLoad<TReference, TValue>.__f_m_handle(self);
            // Native only releases when the reference's own operation is valid as well (inlined AssetReference.IsValid()).
            if (bound != null && bound.IsValid() && handle.IsValid()) {
                if (self.IsLoading) handle.Completed -= self.HandleOnLoadComplete;
                Addressables.Release(handle);
            }
            self.IsLoading = false;
            handle = default;
            bound = null;
            if (a_clearEvents) self.OnLoadComplete.Clear();   // native inlines m_listeners?.Clear()
        }

        // ================================================================ UIC_AddressableImage (used by UIV_CommonIcon)
        // An Image fed by an addressable sprite, with an optional "loading" image shown while it loads.

        [Restores("Core.UI.Components.UIC_AddressableImage", "get_CachedSprite")]
        public static AddressableLoad<AssetReferenceSprite, Sprite> AddressableImage_get_CachedSprite(UIC_AddressableImage self) {
            if (self.m_cachedSprite == null) {
                self.m_cachedSprite = new AddressableLoad<AssetReferenceSprite, Sprite>();
                self.m_cachedSprite.OnLoadComplete.AddListener(self.SetImage);
            }
            return self.m_cachedSprite;
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "get_Image")]
        public static Image AddressableImage_get_Image(UIC_AddressableImage self) {
            if (!Alive(self.m_image)) self.m_image = self.GetComponent<Image>();
            return self.m_image;
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "SetColour")]
        public static void AddressableImage_SetColour(UIC_AddressableImage self, Color a_color) {
            if (!self.m_startingColorCached) {
                self.m_startingColor = self.Image.color;
                self.m_startingColorCached = true;
            }
            self.Image.color = a_color;
        }

        // Swaps the image material for UIManager's greyscale material and back.
        [Restores("Core.UI.Components.UIC_AddressableImage", "SetGrayscale")]
        public static void AddressableImage_SetGrayscale(UIC_AddressableImage self, bool a_set) {
            var cached = self.m_cachedMaterial;
            if (a_set) {
                if (!Alive(cached)) self.m_cachedMaterial = self.m_image.material;
                self.m_image.material = SingletonManager<UIManager>.Instance.m_greyscaleMaterial;
            } else if (Alive(cached)) {
                self.m_image.material = self.m_cachedMaterial;
            }
        }

        static void ImageState(UIC_AddressableImage self, bool a_image, bool a_loading) {
            self.Image.enabled = a_image;
            if (Alive(self.m_imageLoad)) self.m_imageLoad.enabled = a_loading;
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "StateHide")]
        public static void AddressableImage_StateHide(UIC_AddressableImage self) => ImageState(self, false, false);

        [Restores("Core.UI.Components.UIC_AddressableImage", "StateShow")]
        public static void AddressableImage_StateShow(UIC_AddressableImage self) => ImageState(self, true, false);

        [Restores("Core.UI.Components.UIC_AddressableImage", "StateLoad")]
        public static void AddressableImage_StateLoad(UIC_AddressableImage self) => ImageState(self, false, true);

        [Restores("Core.UI.Components.UIC_AddressableImage", "Clear")]
        public static void AddressableImage_Clear(UIC_AddressableImage self) {
            self.ReleaseBound(false);
            self.StateHide();
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "Load")]
        public static void AddressableImage_Load(UIC_AddressableImage self, IconModule.IIconProvider a_provider) {
            if (a_provider != null) { self.Load(a_provider.GetSpriteRef()); return; }
            self.ReleaseBound(false);
            self.StateHide();
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "Load")]
        public static void AddressableImage_Load(UIC_AddressableImage self, AssetReferenceSprite a_referenceSprite) {
            if (a_referenceSprite == null || !a_referenceSprite.RuntimeKeyIsValid()) {
                self.ReleaseBound(false);
                self.StateHide();
                return;
            }
            if (self.CachedSprite.Load(a_referenceSprite)) return;
            ImageState(self, false, true);   // native inlines StateLoad
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "SetImage")]
        public static void AddressableImage_SetImage(UIC_AddressableImage self, Sprite a_sprite, bool a_clearAddressable) {
            if (a_clearAddressable) self.ReleaseBound(false);
            ShowSprite(self, a_sprite);
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "SetImage")]
        public static void AddressableImage_SetImage(UIC_AddressableImage self, Sprite a_sprite) => ShowSprite(self, a_sprite);

        static void ShowSprite(UIC_AddressableImage self, Sprite a_sprite) {
            if (!Alive(self.Image)) return;
            self.Image.sprite = a_sprite;
            if (Alive(a_sprite)) self.StateShow();
            else self.StateHide();
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "ReleaseBound")]
        public static void AddressableImage_ReleaseBound(UIC_AddressableImage self, bool a_isDispose) {
            self.CachedSprite.ReleaseBound(a_isDispose);
            if (self.m_isDestroyed) return;
            self.Image.canvasRenderer.SetAlpha(1f);
            self.SetGrayscale(false);
            if (self.m_startingColorCached) self.Image.color = self.m_startingColor;
        }

        [Restores("Core.UI.Components.UIC_AddressableImage", "DisposeInternal")]
        public static void AddressableImage_DisposeInternal(UIC_AddressableImage self) => self.ReleaseBound(true);
    }
}
