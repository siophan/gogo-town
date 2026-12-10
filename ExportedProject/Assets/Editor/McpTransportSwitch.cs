#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace GGT.Recovery.EditorTools {
    // MCP for Unity defaults to HTTP on 127.0.0.1:8080, which nginx already holds on this machine.
    // The Claude/Codex configs launch the server with stdio, so the editor must run the stdio bridge.
    // On load, if the shared EditorPref still says HTTP, flip it to stdio once and reload scripts so
    // the package's StdioBridgeHost starts listening.
    [InitializeOnLoad]
    static class McpTransportSwitch {
        const string Key = "MCPForUnity.UseHttpTransport";

        static McpTransportSwitch() {
            if (Application.isBatchMode || !EditorPrefs.GetBool(Key, true)) return;
            EditorPrefs.SetBool(Key, false);
            Debug.Log("[Recovery] MCP transport set to stdio; reloading scripts so the bridge starts.");
            EditorApplication.delayCall += EditorUtility.RequestScriptReload;
        }
    }
}
#endif
