using System;
using System.Collections.Generic;
using Core.Addressable;
using Core.Assets;
using Core.Common;
using Core.Debugging;
using Core.Options;
using Core.UI;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace GGT.Recovery.States {
    // Core.Addressable.* / Core.Assets.AssetManager / Core.UI.UIRegistry.Preload, translated from native code
    // (Recovery/isil-annotated/AddressableManager*.txt, AddressableLoader.txt, AddressableLoad`2.txt, AssetManager.txt,
    // UIRegistry.txt; Ghidra 0x180cfb300 / 0x180cfb5a0 / 0x180cfb690 / 0x180ffbf80, AssetManager$$OnLoadComplete).
    //
    // Boot note: none of these methods runs on today's boot path. AssetManager.DoPreloadInternal is bound to
    // GGT.Recovery.BootAssets.Preload (fills the dictionaries from ExportedAssets and counts m_loadingCount down to 0),
    // UIManager.DoPreloadInternal is bound to GGT.Recovery.BootServices.UI (fills UIRegistry itself, never calls Preload),
    // and the Loader scene runs GGT.Recovery.RecoveredAddressableLoader instead of Core.Addressable.AddressableLoader.
    // The export has no Addressables catalog: where native loads through Addressables, the Editor build resolves the
    // asset through ExportedAssets into an already completed handle (marked approx).
    public static class P6Assets {
        const string AM = "Core.Addressable.AddressableManager";
        const string AL = "Core.Addressable.AddressableLoader";
        const string ALD = "Core.Addressable.AddressableLoad`2";
        const string ASM = "Core.Assets.AssetManager";

        // Copy of R8VisAct.LoadExported<T>: ExportedAssets in the Editor (completed handle, null asset when missing),
        // the native AssetReference load in a player build.
        static AsyncOperationHandle<T> LoadExported<T>(AssetReference a_ref) where T : Object {
#if UNITY_EDITOR
            T asset = null;
            try { asset = GGT.Recovery.ExportedAssets.Load<T>(a_ref); } catch (Exception) { }
            return Addressables.ResourceManager.CreateCompletedOperation(asset, null);
#else
            return a_ref.LoadAssetAsync<T>();
#endif
        }

        // ================================================================ AddressableManager

        [Restores(AM, "OnGameExitInternal")]
        public static void AM_OnGameExitInternal(AddressableManager self) { }

        [Restores(AM, "ReleaseInstance")]
        public static void AM_ReleaseInstance(AddressableManager self, AssetReference a_reference, GameObject a_object) {
            if (!self.m_instances.TryGetValue(a_reference, out List<GameObject> list)) return;
            for (int i = list.Count - 1; i >= 0; i--) {
                // approx: native inlines GetInstanceID() on both objects; Unity 6.6 makes that an error, GetEntityId is its successor
                if (list[i].GetEntityId() == a_object.GetEntityId()) {
                    Addressables.ReleaseInstance(a_object);
                    list.RemoveAt(i);
                }
            }
            if (list.Count == 0) self.m_instances.Remove(a_reference);
        }

        [Restores(AM, "OnLoadComplete")]
        public static void AM_OnLoadComplete(AddressableManager self, AssetReference a_reference) {
            if (self.m_assets.TryGetValue(a_reference, out AddressableManager.Ref r) && r.UseTally <= 0) {
                self.m_assets.Remove(a_reference);
                Addressables.Release<AssetReference>(a_reference);
            }
        }

        [Restores(AM, "ReleaseAsset")]
        public static void AM_ReleaseAsset(AddressableManager self, AssetReference a_reference) {
            if (a_reference == null || !a_reference.RuntimeKeyIsValid()) return;
            if (!self.m_assets.TryGetValue(a_reference, out AddressableManager.Ref r)) return;
            r.UseTally--;
            if (r.UseTally < 1) {
                if (r.Asset) {
                    self.m_assets.Remove(a_reference);
                    Addressables.Release<AddressableManager.Ref>(r);   // native releases the Ref struct itself (Release<Ref>)
                }
            } else {
                self.m_assets[a_reference] = r;
            }
        }

        [Restores(AM, "TryGetAsset")]
        public static bool AM_TryGetAsset<T>(AddressableManager self, AssetReference a_reference, out T a_asset) where T : Object {
            a_asset = default;
            if (!self.m_assets.TryGetValue(a_reference, out AddressableManager.Ref r)) return false;
            r.UseTally++;
            self.m_assets[a_reference] = r;
            a_asset = r.Asset as T;
            return true;
        }

        [Restores(AM, "LoadAssetAsync")]
        public static void AM_LoadAssetAsync<T>(AddressableManager self, AssetReference a_reference, Action<T> a_result) where T : Object {
            // <>c__DisplayClass8_0<T> captures this, a_reference, a_result.
            if (self.TryGetAsset<T>(a_reference, out T asset)) {
                if (asset) {
                    a_result?.Invoke(asset);
                    return;
                }
                AddressableManager.Ref r = self.m_assets[a_reference];
                r.UseTally++;
                self.m_assets[a_reference] = r;
                AsyncOperationHandle loadHandle = self.m_assets[a_reference].LoadHandle;
                loadHandle.Completed += _ => a_result?.Invoke(self.m_assets[a_reference].Asset as T);   // <LoadAssetAsync>b__0
                return;
            }
            // approx: native is a_reference.LoadAssetAsync<T>(); no Addressables catalog in the export, so the Editor
            // resolves the asset through ExportedAssets into an already completed handle (see LoadExported).
            AsyncOperationHandle<T> handle = LoadExported<T>(a_reference);
            if (!handle.IsValid()) throw new Exception(string.Format("Invalid handle for {0}", a_reference));
            self.m_assets[a_reference] = new AddressableManager.Ref { Asset = null, LoadHandle = handle, UseTally = 1 };
            Action<AsyncOperationHandle<T>> onLoaded = h => {   // <LoadAssetAsync>b__1
                AddressableManager.Ref loaded = self.m_assets[a_reference];
                loaded.Asset = h.Result;
                self.m_assets[a_reference] = loaded;
                a_result?.Invoke(h.Result);
                self.OnLoadComplete(a_reference);   // approx: inlined OnLoadComplete (same body, restored above)
            };
            // approx: native subscribes handle.Completed (deferred to the next ResourceManager update); the stand-in
            // handle is already complete, so it is delivered at once.
            if (handle.IsDone) onLoaded(handle);
            else handle.Completed += onLoaded;
        }

        // ================================================================ AddressableLoader

        [Restores(AL, "Awake")]
        public static void AL_Awake(AddressableLoader self) { }

        [Restores(AL, "Start")]
        public static void AL_Start(AddressableLoader self) {
            UnityMainThreadDispatcher.Init();   // approx: inlined UnityMainThreadDispatcher.Init (same body, restored)
            CustomPlayerLoopSystem.InjectCustomLoop();
            GameOptions.Init(self.m_gameOptions);
#if UNITY_EDITOR
            // approx: native is Addressables.InstantiateAsync(m_objRef, null, false, true).Completed += OnLoadComplete;
            // no Addressables catalog in the export, so the prefab comes from ExportedAssets, is instantiated at once
            // and handed to OnLoadComplete in an already completed handle.
            GameObject instance = Object.Instantiate(GGT.Recovery.ExportedAssets.Load<GameObject>(self.m_objRef));
            self.OnLoadComplete(Addressables.ResourceManager.CreateCompletedOperation(instance, null));
#else
            Addressables.InstantiateAsync(self.m_objRef, null, false, true).Completed += self.OnLoadComplete;
#endif
        }

        [Restores(AL, "OnLoadComplete")]
        public static void AL_OnLoadComplete(AddressableLoader self, AsyncOperationHandle<GameObject> obj) {
            self.m_gameObject = obj.Result;
            Object.Destroy(self.gameObject);
        }

        [Restores(AL, "GetSystemAuditString")]
        public static string AL_GetSystemAuditString() {
            string text = string.Concat("", string.Format("CPU = {0} @ {1} ({2}Mhz)",
                SystemInfo.processorType, SystemInfo.processorCount, SystemInfo.processorFrequency));
            return string.Concat(text, string.Format("\nGPU = {0} {1} {2} (ID {3}) @ shader level {4}",
                SystemInfo.graphicsDeviceName, SystemInfo.graphicsDeviceType, SystemInfo.graphicsDeviceVendor,
                SystemInfo.graphicsDeviceID, SystemInfo.graphicsShaderLevel));
        }

        // ================================================================ AddressableLoad<TReference, TValue>

        // AddressableLoad`2.Finalize (native: ReleaseBound(true) on the finalizer thread) is left unbound on purpose: it only
        // matters for GC clean-up and a finalizer-thread exception in the Editor is not worth the risk.

        // ================================================================ AssetManager

        [Restores(ASM, "OnGameExitInternal")]
        public static void ASM_OnGameExitInternal(AssetManager self) { }

        [Restores(ASM, "DoSynchronousPreload")]
        public static System.Collections.IEnumerator ASM_DoSynchronousPreload(AssetManager self) {
            self.SynchronousLoads = true;
            self.m_loadingCount = self.m_addressableIdsToLoad.Length;
            return self.DoPreloadInternal();
        }

        [Restores(ASM, "OnLoadComplete")]
        public static void ASM_OnLoadComplete(AssetManager self, AsyncOperationHandle<IList<ScriptableObjectWithGUID>> a_obj) {
            foreach (ScriptableObjectWithGUID asset in a_obj.Result) {
                long[] data = UID.__f_m_data(ref asset.GUID);   // inlined UID.IsValid()
                if (data == null || data.Length != 2 || data[0] == 0 || data[1] == 0)
                    Log.Error(LogFilters.Assets, (object)(asset.m_threadSafeName + " has an invalid guid"));
                Type type = asset.GetType();
                if (!self.m_scriptableObjects.TryGetValue(type, out _))
                    self.m_scriptableObjects[type] = new List<ScriptableObjectWithGUID>();
                asset.UpdateName();
                self.m_scriptableObjects[type].Add(asset);
                if (!self.m_uidToSO.TryGetValue(asset.GUID, out _))
                    self.m_uidToSO.Add(asset.GUID, asset);
            }
        }

        // ================================================================ UIRegistry

        [Restores("Core.UI.UIRegistry", "Preload")]
        public static void Registry_Preload(UIRegistry self, string a_menuAddressableLabel) {
            self.Preloading = true;
#if UNITY_EDITOR
            // approx: native is Addressables.LoadAssetsAsync<GameObject>(a_menuAddressableLabel, null).Completed += OnMenusLoaded;
            // no Addressables catalog in the export, so the label's prefabs come from ExportedAssets (as the boot
            // adapter BootServices.UI does) and OnMenusLoaded runs at once with an already completed handle.
            var menus = new List<GameObject>();
            foreach (string path in GGT.Recovery.ExportedAssets.Paths(a_menuAddressableLabel, typeof(GameObject)))
                menus.Add((GameObject)GGT.Recovery.ExportedAssets.Load(path, typeof(GameObject)));
            self.OnMenusLoaded(Addressables.ResourceManager.CreateCompletedOperation<IList<GameObject>>(menus, null));
#else
            Addressables.LoadAssetsAsync<GameObject>(a_menuAddressableLabel, null).Completed += self.OnMenusLoaded;
#endif
        }
    }
}
