using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin2: small static debug helpers (InputOutputDebug).
    public static class P7DbgWin2A
    {
        // ================================================================ InputOutputDebug

        [Restores("Core.InputOutput.InputOutputDebug", "CreateNewFileName")]
        public static void InputOutputDebug_CreateNewFileName()
        {
            global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName() = Path.Combine(Application.persistentDataPath, "IOData");
            Directory.CreateDirectory(global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName());
            string dir = global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName();
            global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName() =
                Path.Combine(dir, string.Format("iodata_{0}.txt", DateTime.Now.ToUniversalTime().ToFileTimeUtc()));
            File.CreateText(global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName()).Close();
        }

        [Restores("Core.InputOutput.InputOutputDebug", "TryWriteCurrentTracking")]
        public static void InputOutputDebug_TryWriteCurrentTracking(string a_value)
        {
            if (!global::Core.InputOutput.InputOutputDebug.EnableTracking)
            {
                global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName() = string.Empty;
                return;
            }
            if (string.IsNullOrEmpty(global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName()))
                global::Core.InputOutput.InputOutputDebug.CreateNewFileName();
            using (StreamWriter writer = File.AppendText(global::Core.InputOutput.InputOutputDebug.__f_s_currentFileName()))
            {
                writer.WriteLine(string.Format("{0}: {1}", Time.frameCount, a_value));
            }
        }
    }
}
