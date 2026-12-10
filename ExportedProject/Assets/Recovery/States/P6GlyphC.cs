using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.GameData.Data;
using Core.InputOutput;
using Core.Pooling;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par6, area "glyph" (part C): debug-only output (InputOutputData.PrintDebugInfo, GameData_Inventory`1.DrawDebug).
    // Translated from the native code (Ghidra pseudocode, ISIL and disassembly; float constants read with pe_read.py).
    public static class P6GlyphC {
        // Native: builds a text report of every known item (demand, input / output summaries, desire sources, need,
        // stored) and copies it to the system clipboard.
        [Restores("Core.InputOutput.InputOutputData", "PrintDebugInfo")]
        public static void InputOutputData_PrintDebugInfo(InputOutputData self) {
            using (StringBuilderPool.Get(out StringBuilder sb))
            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> items)) {
                int quantity = 0;
                List<IOSummary> summaries = new List<IOSummary>();
                self.GetKnownItems(ref items);
                foreach (ItemActorType item in items) {
                    sb.Append(string.Format("{0} : {1}", item.name, InputOutputData.GetCurrentDemand(item)));
                    sb.Append(Environment.NewLine);

                    summaries.Clear();
                    self.GetSummariesWithInput(item, ref summaries, out quantity);
                    sb.Append("==Input==");
                    sb.Append(Environment.NewLine);
                    foreach (IOSummary summary in summaries) {
                        if (summary.DesiredInputQuantities.TryGetValue(item, out int value)) {
                            sb.Append(string.Format("\t{0} x {1}", summary.Actor, value));
                            sb.Append(Environment.NewLine);
                        }
                    }

                    summaries.Clear();
                    self.GetSummariesWithOutput(item, ref summaries, out quantity);
                    sb.Append("==Output==");
                    sb.Append(Environment.NewLine);
                    foreach (IOSummary summary in summaries) {
                        if (summary.OutputPotential.TryGetValue(item, out int value)) {
                            sb.Append(string.Format("\t{0} x {1}", summary.Actor, value));
                            sb.Append(Environment.NewLine);
                        }
                    }

                    if (self.Desires.TryGetValue(item, out Dictionary<ItemActorType, int> sources)) {
                        sb.Append("==Sources==");
                        sb.Append(Environment.NewLine);
                        foreach (KeyValuePair<ItemActorType, int> source in sources) {
                            sb.Append(string.Format("\t{0} x {1}", source.Key.name, source.Value));
                            sb.Append(Environment.NewLine);
                        }
                    }

                    if (self.Need.TryGetValue(item, out int need)) {
                        sb.Append(string.Format("Need: {0}", need));
                        sb.Append(Environment.NewLine);
                    }
                    if (self.Stored.TryGetValue(item, out int stored)) {
                        sb.Append(string.Format("Stored: {0}", stored));
                        sb.Append(Environment.NewLine);
                    }
                    sb.Append(Environment.NewLine);
                }
                GUIUtility.systemCopyBuffer = sb.ToString();
            }
        }

        // Native: a five-column IMGUI table of the inventory entries (name, count, serialized, non-serialized).
        [Restores("Core.GameData.Data.GameData_Inventory`1", "DrawDebug")]
        public static void GameData_Inventory_DrawDebug<T>(GameData_Inventory<T> self, float a_width) where T : ScriptableObjectWithGUID {
            List<GUILayoutOption> options = new List<GUILayoutOption>();
            options.Add(GUILayout.Width(a_width * 0.5f));
            options.Add(GUILayout.Width(a_width * 0.2f));
            options.Add(GUILayout.Width(a_width * 0.1f));
            options.Add(GUILayout.Width(a_width * 0.1f));
            options.Add(GUILayout.Width(a_width * 0.1f));

            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Label("NAME", new GUILayoutOption[] { options[0] });
            GUILayout.Label("SEEN", new GUILayoutOption[] { options[1] });
            GUILayout.Label("COUNT", new GUILayoutOption[] { options[2] });
            GUILayout.Label("SERIALIZED", new GUILayoutOption[] { options[3] });
            GUILayout.Label("NON-SERIALIZED", new GUILayoutOption[] { options[4] });
            GUILayout.EndHorizontal(); // native: inlined GUILayoutUtility.EndLayoutGroup()
            GUILayout.Space(5f);

            foreach (KeyValuePair<UID, GameData_Inventory<T>.Entry> pair in GameData_Inventory<T>.__f_m_entries(self)) {
                GameData_Inventory<T>.Entry entry = pair.Value;
                GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                GUILayout.Label(AssetManager.GetAssetWithUID<T>(pair.Key).name, new GUILayoutOption[] { options[0] });
                // native: inlined Entry.Count
                int count = entry.NonSerializedCapacity == -1 ? -1 : entry.SerializedQuantity + entry.NonSerializedCapacity;
                GUILayout.Label(count.ToString(), new GUILayoutOption[] { options[2] });
                GUILayout.Label(entry.SerializedQuantity.ToString(), new GUILayoutOption[] { options[3] });
                GUILayout.Label(entry.NonSerializedCapacity.ToString(), new GUILayoutOption[] { options[4] });
                GUILayout.EndHorizontal(); // native: inlined GUILayoutUtility.EndLayoutGroup()
            }
        }
    }
}
