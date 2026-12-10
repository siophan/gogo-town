using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GGT.Recovery
{
    // Reconstructed from AddressableLoader.Start RVA 0xCFA9E0 and OnLoadComplete.
    // This restores loading only. GameOptions and manager implementations are still audited separately.
    public sealed class RecoveredAddressableLoader : MonoBehaviour
    {
        [SerializeField] AssetReference m_objRef;
        [SerializeField] UnityEngine.Object m_gameOptions;
        GameObject m_gameObject;
        const string OriginalManagerGuid = "f6667cb8d8e95d7459072e63cc6a4957";
        const string ExportedManagerPath = "Assets/Content/Prefabs/Managers/GameManager.prefab";
        const BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        IEnumerator Start()
        {
            Debug.Log("[Recovery] Loader.Start entered; restoring native initialization order.");
            InvokeOriginal("UnityMainThreadDispatcher", "Init");
            InvokeOriginal("CustomPlayerLoopSystem", "InjectCustomLoop");
            InvokeOriginal("Core.Options.GameOptions", "Init", m_gameOptions);
#if UNITY_EDITOR
            // The export regenerated GUIDs and contains no editor Addressables settings.
            // This explicit adapter loads the matching exported prefab without attempting Windows bundles on macOS.
            if (m_objRef != null && m_objRef.AssetGUID == OriginalManagerGuid)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExportedManagerPath);
                if (prefab == null) { Debug.LogError("[Recovery] Exported GameManager prefab could not be loaded."); yield break; }
                yield return null;
                var instance = Instantiate(prefab);
                Complete(instance);
                yield break;
            }
#endif
            if (m_objRef == null || !m_objRef.RuntimeKeyIsValid()) { Debug.LogError("[Recovery] Invalid GameManager asset reference."); yield break; }
            var operation = Addressables.InstantiateAsync(m_objRef);
            yield return operation;
            if (operation.Status != AsyncOperationStatus.Succeeded)
            { Debug.LogError("[Recovery] GameManager load failed: " + operation.OperationException); yield break; }
            Complete(operation.Result);
        }
        static void InvokeOriginal(string typeName, string methodName, params object[] args)
        {
            var type = Type.GetType(typeName + ", DWC.Core", true);
            var method = type.GetMethod(methodName, StaticFlags);
            if (method == null) throw new MissingMethodException(typeName, methodName);
            var bytes = method.GetMethodBody()?.GetILAsByteArray();
            if (bytes != null && bytes.Length == 1 && bytes[0] == 0x2a)
                Debug.LogWarning("[Recovery] UNRESTORED dependency: " + typeName + "." + methodName + " is a ret-only placeholder.");
            method.Invoke(null, args);
        }
        void Complete(GameObject instance)
        {
            m_gameObject = instance;
            Debug.Log("[Recovery] Loader.OnLoadComplete: " + instance.name + "; original loader object will be destroyed.");
            instance.AddComponent<RecoveryStartupStatus>();
            Destroy(gameObject);
        }
    }
}
