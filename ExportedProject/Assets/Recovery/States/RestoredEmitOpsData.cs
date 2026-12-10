using System;
using System.Collections.Generic;
using Core.Actors.GridEmit;
using Core.Common;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using EmitData = Core.Actors.GridEmit.GridEmissionsOperationsSO.EmitData;
using EmitC = Core.Actors.GridEmit.GridEmitModuleProvider.Component;

namespace GGT.Recovery.States {
    // Grid emission data / SO helpers: EmitData sampling + serialisation, GridEmissionData serialisation, GridEmissionSO
    // description, GridEmitModuleProvider.Component.SerializeChild, trivial constructors. From isil-annotated/GridEmission*.txt.
    public static class RestoredEmitOpsData {
        const string ED = "Core.Actors.GridEmit.GridEmissionsOperationsSO/EmitData";
        const string GED = "Core.Actors.GridEmit.GridEmissionData";

        // ---------------- EmitData ----------------

        // Circle only: direction to the position (xz), scaled by StrengthFalloff(sqrDist/sqrRadius) or by that ratio itself.
        [Restores(ED, "Sample")]
        public static bool EmitData_Sample(ref EmitData self, Vector3 a_worldSource, Vector3 a_worldPosition, out Vector2 a_result) {
            if ((int)self.Shape != 0) throw new ArgumentOutOfRangeException();
            Vector2 offset = new Vector2(a_worldPosition.x - a_worldSource.x, a_worldPosition.z - a_worldSource.z);
            float sqrRadius = self.CircleRadius * self.CircleRadius;
            float sqrDistance = offset.y * offset.y + offset.x * offset.x;
            if (sqrDistance > sqrRadius) {
                a_result = Vector2.zero;
                return false;
            }
            if (self.StrengthFalloff != null) {
                float strength = self.StrengthFalloff.Evaluate(sqrDistance / sqrRadius);
                a_result = offset.normalized * strength;
            } else {
                a_result = offset.normalized * (sqrDistance / sqrRadius);
            }
            return true;
        }

        [Restores(ED, "Serialize")]
        public static void EmitData_Serialize(ref EmitData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(ED, "SerializeChild")]
        public static void EmitData_SerializeChild(ref EmitData self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.Strength, 0f);
            a_serializer.AddSO(14, ref self.Operations, null);
            a_serializer.AddEnum(14, ref self.Shape, default(EmitData.EShape));
            a_serializer.AddFloat(14, ref self.CircleRadius, 0f);
            a_serializer.AddSO(14, ref self.StrengthFalloff, null);
        }

        [Restores(ED, "SetDefaultValues")]
        public static void EmitData_SetDefaultValues(ref EmitData self) { }

        // ---------------- GridEmissionData ----------------

        [Restores(GED, "Serialize")]
        public static void GridEmissionData_Serialize(ref GridEmissionData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(GED, "SerializeChild")]
        public static void GridEmissionData_SerializeChild(ref GridEmissionData self, Serializer a_serializer) {
            self.ID.AddSerialize(a_serializer, 14);
            bool reading = Serializer.__f_m_isReading(a_serializer);
            a_serializer.AddDictionary(14, ref self.LastTrigger, reading ? new Dictionary<int, double>() : null,
                SerializationExtensions.__f_s_serializeIntDouble());
            a_serializer.AddDictionary(14, ref self.ExecutionCount, Serializer.__f_m_isReading(a_serializer) ? new Dictionary<int, int>() : null,
                SerializationExtensions.__f_s_serializeIntInt());
            a_serializer.AddChildSerialize(14, ref self.Life);
            a_serializer.AddBool(14, ref self.IsStatic, false);
        }

        // ---------------- GridEmissionSO ----------------

        [Restores("Core.Actors.GridEmit.GridEmissionSO", "get_Description")]
        public static string GridEmissionSO_get_Description(GridEmissionSO self) {
            string[] parts = new string[5];
            parts[0] = self.Shape != null ? self.Shape.name : "null";
            parts[1] = " ";
            parts[2] = self.Operations != null ? self.Operations.name : "null";
            parts[3] = " ";
            parts[4] = self.Conditions != null ? self.Conditions.name : "null";
            return string.Concat(parts);
        }

        // ---------------- GridEmitModuleProvider.Component ----------------

        // The <>c.<SerializeChild>b__14_0 entry serializer is written inline as a lambda. PostSerializeFix runs after a read.
        [Restores("Core.Actors.GridEmit.GridEmitModuleProvider/Component", "SerializeChild")]
        public static void Provider_SerializeChild(ref EmitC self, Serializer a_serializer) {
            a_serializer.AddListSO(14, ref self.ActiveEmissions, Serializer.__f_m_isReading(a_serializer) ? new List<GridEmissionSO>() : null);
            a_serializer.AddDictionary(14, ref self.ActiveEmissionData,
                Serializer.__f_m_isReading(a_serializer) ? new Dictionary<UID, GridEmissionData>() : null,
                (ref UID a_key, ref GridEmissionData a_value, Serializer a_serializer1) => {
                    a_key.AddSerialize(a_serializer1, 14);
                    a_serializer1.AddChildSerialize(14, ref a_value);
                });
            a_serializer.AddHashSet(14, ref self.CompletedEmissions, Serializer.__f_m_isReading(a_serializer) ? new HashSet<UID>() : null);
            if (Serializer.__f_m_isReading(a_serializer))
                self.PostSerializeFix();
        }

        // ---------------- trivial constructors (empty natively) ----------------

        [Restores("Core.Actors.GridEmit.GridEmissionConditionsSO", ".ctor")] public static void Ctor_Conditions(GridEmissionConditionsSO self) { }
        [Restores("Core.Actors.GridEmit.GridEmissionSO", ".ctor")] public static void Ctor_Emission(GridEmissionSO self) { }
        [Restores("Core.Actors.GridEmit.GridEmissionsOperationsSO", ".ctor")] public static void Ctor_Operations(GridEmissionsOperationsSO self) { }
        [Restores("Core.Actors.GridEmit.GridEmitShapeSO", ".ctor")] public static void Ctor_Shape(GridEmitShapeSO self) { }
        [Restores("Core.Actors.GridEmit.GridEmitOperation", ".ctor")] public static void Ctor_Op(GridEmitOperation self) { }
        [Restores("Core.Actors.GridEmit.GridEmitPassiveOperation", ".ctor")] public static void Ctor_PassiveOp(GridEmitPassiveOperation self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_Action", ".ctor")] public static void Ctor_Action(Core.Actors.GridEmit.Operations.GridEmit_Action self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_Clean", ".ctor")] public static void Ctor_Clean(Core.Actors.GridEmit.Operations.GridEmit_Clean self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_DestroyActors", ".ctor")] public static void Ctor_DestroyActors(Core.Actors.GridEmit.Operations.GridEmit_DestroyActors self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_Feeling", ".ctor")] public static void Ctor_Feeling(Core.Actors.GridEmit.Operations.GridEmit_Feeling self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_Stat", ".ctor")] public static void Ctor_Stat(Core.Actors.GridEmit.Operations.GridEmit_Stat self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_StatCollection", ".ctor")] public static void Ctor_StatCollection(Core.Actors.GridEmit.Operations.GridEmit_StatCollection self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_Stink", ".ctor")] public static void Ctor_Stink(Core.Actors.GridEmit.Operations.GridEmit_Stink self) { }
        [Restores("Core.Actors.GridEmit.Operations.GridEmit_Wet", ".ctor")] public static void Ctor_Wet(Core.Actors.GridEmit.Operations.GridEmit_Wet self) { }
        [Restores("Core.Actors.GridEmit.PassiveOperations.GridEmitPassive_DestroyActor", ".ctor")] public static void Ctor_PDestroy(Core.Actors.GridEmit.PassiveOperations.GridEmitPassive_DestroyActor self) { }
        [Restores("Core.Actors.GridEmit.PassiveOperations.GridEmitPassive_DirtyCells", ".ctor")] public static void Ctor_PDirty(Core.Actors.GridEmit.PassiveOperations.GridEmitPassive_DirtyCells self) { }
    }
}
