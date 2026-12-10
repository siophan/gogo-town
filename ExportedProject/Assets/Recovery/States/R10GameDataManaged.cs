using System.Collections.Generic;
using Core.Actors.Managed;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States {
    // Managed outputs (ISIL OutputSO.txt, OutputSO_NestedType_OutputData.txt, ManagedInputModule.txt).
    public static class R10GameDataManaged {
        const string OUT = "Core.Actors.Managed.OutputSO";

        [Restores("Core.Actors.Managed.ManagedInputModule", ".ctor")]
        public static void ManagedInputModule_Ctor(ManagedInputModule self) {
            self.Name = "Managed Input";
        }

        [Restores(OUT, "GetValueIndexMap")]
        public static void Output_GetValueIndexMap(OutputSO self, ref List<int> a_valueIndexMap) {
            int count = self.OutputRange.Max - self.OutputRange.Min + 1;
            for (int i = 0; i < count; i++) a_valueIndexMap.Add(self.OutputRange.Min + i);
        }

        [Restores(OUT, "GetNormalizedValue")]
        public static float Output_GetNormalizedValue(OutputSO self, int a_value) {
            if (a_value < self.OutputRange.Min) a_value = self.OutputRange.Min;
            else if (a_value > self.OutputRange.Max) a_value = self.OutputRange.Max;
            return (float)(a_value - self.OutputRange.Min) / (float)(self.OutputRange.Max - self.OutputRange.Min);
        }

        [Restores(OUT, "IsActive")]
        public static bool Output_IsActive(OutputSO self, ref OutputSO.OutputData a_data) {
            if (self.DisableAtZero && a_data.Value == 0f) return false;
            return true;
        }

        [Restores(OUT, "Apply")]
        public static int Output_Apply(OutputSO self, int a_actorId, int a_value, ref OutputSO.OutputData a_data) {
            if (self.Mode != OutputSO.EMode.Multiplier) return a_value;
            return self.GetValue(a_actorId, ref a_data) * a_value;
        }

        [Restores(OUT, "TryGetSpriteForEntry")]
        public static bool Output_TryGetSpriteForEntry(OutputSO self, int a_index, out Sprite a_sprite) {
            a_sprite = null;
            if (self.EntryIcons == null || a_index < 0 || a_index >= self.EntryIcons.Length) return false;
            a_sprite = self.EntryIcons[a_index];
            return a_sprite != null;
        }

        [Restores(OUT + "/OutputData", "Serialize")]
        public static void OutputData_Serialize(ref OutputSO.OutputData self, Serializer a_serializer) {
            a_serializer.SerializeStruct(ref self); // approx: inlined SerializationExtensions.SerializeStruct
        }

        [Restores(OUT + "/OutputData", "SerializeChild")]
        public static void OutputData_SerializeChild(ref OutputSO.OutputData self, Serializer a_serializer) {
            a_serializer.AddFloat(15, ref self.Value, 0f);
            a_serializer.AddBool(15, ref self.HasValue, false);
        }
    }
}
