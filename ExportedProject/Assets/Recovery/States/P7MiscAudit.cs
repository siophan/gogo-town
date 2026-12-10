using System;
using System.Runtime.InteropServices;
using Core.Debugging;
using UnityEngine;

namespace GGT.Recovery.States
{
    // SystemAudit (global namespace MonoBehaviour on the "SystemAudit" object of Scenes/Loader.unity): Awake runs at boot.
    // Kept in its own class so the merge can stage it separately (see report).
    public static class P7MiscAudit
    {
        const string T = "SystemAudit";

        // SystemAudit.MessageBox is an extern P/Invoke whose DllImport was lost in the export; native inlines the call.
        [DllImport("user32.dll", EntryPoint = "MessageBox")]
        static extern IntPtr User32MessageBox(int Hwnd, string text, string Caption, int iType);

        [Restores(T, ".cctor")]
        public static void Cctor()
        {
            SystemAudit.s_targetShaderModel = 50;
        }

        // Not bound on purpose (merge decision): Awake runs at boot from Scenes/Loader.unity; in the -nographics boot check and on
        // some Macs AuditSystem fails, and the native failure path shows a Windows MessageBox (user32) and quits. The method stays
        // a placeholder; the translation is kept for reference.
        // [Restores(T, "Awake")]
        public static void Awake(SystemAudit self)
        {
            string issue = "";
            if (!self.AuditSystem(ref issue)) self.GameNotSupportedQuitAndError(ref issue);
        }

        [Restores(T, "GameNotSupportedQuitAndError")]
        public static void GameNotSupportedQuitAndError(SystemAudit self, ref string a_issueString)
        {
            string message = "We're sorry, but your system doesn't meet the minimum requirements and cannot launch the game:" + a_issueString;
            Log.Error((object)message);
            // approx: P/Invoke re-declared in this class (stub lost its DllImport); user32.dll does not exist on macOS, so this throws DllNotFoundException there
            User32MessageBox(0, message, "System does not meet minimum requirements", 16);
            Application.Quit();
        }

        [Restores(T, "GetSystemAuditString")]
        public static string GetSystemAuditString()
        {
            string s = string.Format("ReleaseMode = {0}", SerializationVersion.ReleaseMode.LIVE); // inlined SerializationVersion.CompiledReleaseMode
            s = s + string.Format("\nDevice = {0}, {1} - {2}, {3}", new object[]
            {
                SystemInfo.operatingSystem, SystemInfo.operatingSystemFamily, SystemInfo.deviceModel, SystemInfo.deviceType
            });
            s = s + string.Format("\nCPU = {0} @ {1}Mhz x{2}", SystemInfo.processorType, SystemInfo.processorFrequency, SystemInfo.processorCount);
            s = s + string.Format("\nGPU = {0} {1} {2} (ID {3}) @ shader level {4}", new object[]
            {
                SystemInfo.graphicsDeviceName, SystemInfo.graphicsDeviceType, SystemInfo.graphicsDeviceVendor,
                SystemInfo.graphicsDeviceID, SystemInfo.graphicsShaderLevel
            });
            return s;
        }

        [Restores(T, "AuditSystem")]
        public static bool AuditSystem(SystemAudit self, ref string a_issueString)
        {
            string launch = "System launch:\n" + SystemAudit.GetSystemAuditString();
            Debug.Log(launch ?? "", null); // inlined Log.Trace(string, null)
            bool ok = true;
            if (!SystemInfo.supportsComputeShaders)
            {
                // native formats SystemInfo.supportsGraphicsFence (icall SupportsGPUFence) into this message
                self.RecordIssue(ref a_issueString, string.Format("supportsComputeShaders = {0}", SystemInfo.supportsGraphicsFence));
                ok = false;
            }
            if (SystemInfo.graphicsShaderLevel < SystemAudit.s_targetShaderModel)
            {
                self.RecordIssue(ref a_issueString, string.Format("graphicsShaderLevel = {0} (requires {1})",
                    SystemInfo.graphicsShaderLevel, SystemAudit.s_targetShaderModel));
                ok = false;
            }
            return ok;
        }

        [Restores(T, "RecordIssue")]
        public static void RecordIssue(SystemAudit self, ref string a_issueString, string a_issue)
        {
            a_issueString = a_issueString + "\nSystem Audit fail: " + a_issue;
        }
    }
}
