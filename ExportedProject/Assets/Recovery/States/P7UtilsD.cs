using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Core.Actors;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Tools.Extensions;
using Core.Utils;

namespace GGT.Recovery.States {
    // Pass par7, area "utils" (part D): Core.Common.UIDValidation (GlobalUIDCache, IUIDSource default methods,
    // UIDValidationReport + SourceRef + ValidatorRef). Translated from ISIL / objdis of the native code.
    public static class P7UtilsD {
        const string GUC = "Core.Common.UIDValidation.GlobalUIDCache";
        const string SRC = "Core.Common.UIDValidation.IUIDSource";
        const string REP = "Core.Common.UIDValidation.UIDValidationReport";
        const string SREF = "Core.Common.UIDValidation.UIDValidationReport/SourceRef";
        const string VREF = "Core.Common.UIDValidation.UIDValidationReport/ValidatorRef";

        const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo s_vrSource = typeof(UIDValidationReport.ValidatorRef).GetField("Source", InstanceFields);
        static readonly FieldInfo s_vrType = typeof(UIDValidationReport.ValidatorRef).GetField("Type", InstanceFields);
        static readonly FieldInfo s_vrTypeId = typeof(UIDValidationReport.ValidatorRef).GetField("TypeId", InstanceFields);
        static readonly FieldInfo s_srValidator = typeof(UIDValidationReport.SourceRef).GetField("Validator", InstanceFields);
        static readonly FieldInfo s_srIndex0 = typeof(UIDValidationReport.SourceRef).GetField("Index0", InstanceFields);
        static readonly FieldInfo s_srIndex1 = typeof(UIDValidationReport.SourceRef).GetField("Index1", InstanceFields);

        // ---------------------------------------------------------------- GlobalUIDCache

        [Restores(GUC, "Blat")]
        public static void GlobalUIDCache_Blat(IUIDValidator a_validator) {
            for (int i = 0; i < a_validator.UIDValidatorCount; i++) {
                int count = a_validator.UIDSourceCount(i);
                if (count == -1) continue;
                for (int j = 0; j < count; j++) {
                    if (a_validator.GetUIDSourceAt(i, j) != null) {
                        a_validator.SetUIDSourceAt(i, j, UID.Invalid);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- IUIDSource (default interface methods)

        [Restores(SRC, "Validate")]
        public static bool IUIDSource_Validate(IUIDSource self, ref HashSet<UID> a_list, out UID a_uid) {
            IUIDSource.s_loopProtection = 0;
            bool changed = false;
            while (true) {
                if (self.ID.IsValid() && !a_list.Contains(self.ID)) break; // approx: inlined UID.IsValid
                IUIDSource.s_loopProtection++;
                self.ID = UID.Create();
                changed = true;
                if (IUIDSource.s_loopProtection > 20) break;
            }
            a_list.Add(self.ID);
            a_uid = self.ID;
            return changed;
        }

        [Restores(SRC, "IsValid")]
        public static bool IUIDSource_IsValid(IUIDSource self, List<IUIDSource> a_sourceList) {
            if (!self.ID.IsValid()) return false; // approx: inlined UID.IsValid
            foreach (IUIDSource source in a_sourceList) {
                if (source == self) continue;
                if (source.ID == self.ID) return false;
            }
            return true;
        }

        [Restores(SRC, "GetUniqueType")]
        public static Type IUIDSource_GetUniqueType(IUIDSource self) {
            return self.GetType();
        }

        // ---------------------------------------------------------------- UIDValidationReport

        [Restores(REP, ".ctor")]
        public static void UIDValidationReport_ctor(UIDValidationReport self) {
            UIDValidationReport.__f_m_empty(self) = new Dictionary<Type, List<UIDValidationReport.SourceRef>>();
            UIDValidationReport.__f_m_uidMapping(self) = new Dictionary<Type, Dictionary<UID, List<UIDValidationReport.SourceRef>>>();
            UIDValidationReport.__f_m_globalEmpty(self) = new List<UIDValidationReport.SourceRef>();
            UIDValidationReport.__f_m_globalUIDMapping(self) = new Dictionary<UID, List<UIDValidationReport.SourceRef>>();
            self.Validate();
        }

        [Restores(REP, "Validate")]
        public static void UIDValidationReport_Validate(UIDValidationReport self) {
            throw new Exception("UIDValidationReports are only available in the editor");
        }

        [Restores(REP, "AreAllValid")]
        public static bool UIDValidationReport_AreAllValid(UIDValidationReport self) {
            foreach (bool valid in UIDValidationReport.__f_m_isValid(self).Values) {
                if (!valid) return false;
            }
            return true;
        }

        [Restores(REP, "AddSource")]
        public static void UIDValidationReport_AddSource(UIDValidationReport self, ScriptableObjectWithGUID a_source, IUIDValidator a_validator, UIDValidationReport.ValidatorRef.EType a_type, string a_typeId) {
            UIDValidationReport.__f_m_validators(self).Add(UIDValidationReport.ValidatorRef.Create(a_source, a_validator, a_type, a_typeId)); // approx: inlined ValidatorRef.Create
        }

        [Restores(REP, "CheckValidity")]
        public static void UIDValidationReport_CheckValidity(UIDValidationReport self) {
            UIDValidationReport.__f_m_sourcesByType(self) = new Dictionary<Type, List<UIDValidationReport.SourceRef>>();
            UIDValidationReport.__f_m_globalSources(self) = new List<UIDValidationReport.SourceRef>();
            UIDValidationReport.__f_m_isValid(self) = new Dictionary<Type, bool>();
            UIDValidationReport.__f_m_typeList(self) = new List<Type>();
            UIDValidationReport.__f_m_empty(self) = new Dictionary<Type, List<UIDValidationReport.SourceRef>>();
            UIDValidationReport.__f_m_uidMapping(self) = new Dictionary<Type, Dictionary<UID, List<UIDValidationReport.SourceRef>>>();
            Dictionary<UIDValidationReport.SourceRef, UIDValidationReport.ValidatorRef> seen = new Dictionary<UIDValidationReport.SourceRef, UIDValidationReport.ValidatorRef>();
            foreach (UIDValidationReport.ValidatorRef validatorRef in UIDValidationReport.__f_m_validators(self)) {
                IUIDValidator validator = validatorRef.Validator;
                for (int i = 0; i < validator.UIDValidatorCount; i++) {
                    int count = validator.UIDSourceCount(i);
                    for (int j = 0; j < count; j++) {
                        UIDValidationReport.SourceRef sourceRef = new UIDValidationReport.SourceRef(validatorRef, i, j);
                        if (seen.TryGetValue(sourceRef, out _)) continue;
                        seen.Add(sourceRef, validatorRef);
                        Type type = sourceRef.Source.GetUniqueType();
                        UIDValidationReport.__f_m_sourcesByType(self).TryAdd(type, new List<UIDValidationReport.SourceRef>());
                        UIDValidationReport.__f_m_sourcesByType(self)[type].Add(sourceRef);
                    }
                }
            }
            UIDValidationReport.__f_m_typeList(self) = new List<Type>(UIDValidationReport.__f_m_sourcesByType(self).Keys); // approx: inlined Enumerable.ToList
            UIDValidationReport.__f_m_typeList(self).Sort((a, b) => string.CompareOrdinal(a.GetFriendlyName(), b.GetFriendlyName()));
            UIDValidationReport.__f_m_typeList(self).Add(null);
            self.CheckValidity(null, UIDValidationReport.__f_m_globalSources(self));
            foreach (KeyValuePair<Type, List<UIDValidationReport.SourceRef>> pair in UIDValidationReport.__f_m_sourcesByType(self)) {
                self.CheckValidity(pair.Key, pair.Value);
            }
        }

        [Restores(REP, "CheckValidity")]
        public static void UIDValidationReport_CheckValidity(UIDValidationReport self, Type a_type, List<UIDValidationReport.SourceRef> a_refs) {
            List<IUIDSource> sources = new List<IUIDSource>();
            foreach (UIDValidationReport.SourceRef sourceRef in a_refs) {
                sources.Add(sourceRef.Validator.Validator.GetUIDSourceAt(sourceRef.Index0, sourceRef.Index1));
            }
            self.CheckValidity(a_type, a_refs, sources);
        }

        [Restores(REP, "CheckValidity")]
        public static void UIDValidationReport_CheckValidity(UIDValidationReport self, Type a_type, List<UIDValidationReport.SourceRef> a_refs, List<IUIDSource> a_uidSources) {
            if (a_type != null) {
                UIDValidationReport.__f_m_isValid(self)[a_type] = true;
            } else {
                UIDValidationReport.__f_m_isGlobalValid(self) = true;
            }
            for (int i = 0; i < a_refs.Count; i++) {
                IUIDSource source = a_uidSources[i];
                UIDValidationReport.SourceRef sourceRef = a_refs[i];
                bool valid = source.IsValid(a_uidSources);
                UID id = source.ID;
                if (a_type != null) {
                    if (id.IsValid()) { // approx: inlined UID.IsValid
                        UIDValidationReport.__f_m_uidMapping(self).TryAdd(a_type, new Dictionary<UID, List<UIDValidationReport.SourceRef>>());
                        UIDValidationReport.__f_m_uidMapping(self)[a_type].TryAdd(source.ID, new List<UIDValidationReport.SourceRef>());
                        UIDValidationReport.__f_m_uidMapping(self)[a_type][source.ID].Add(sourceRef);
                    } else {
                        UIDValidationReport.__f_m_empty(self).TryAdd(a_type, new List<UIDValidationReport.SourceRef>());
                        UIDValidationReport.__f_m_empty(self)[a_type].Add(sourceRef);
                    }
                    Dictionary<Type, bool> isValid = UIDValidationReport.__f_m_isValid(self);
                    isValid[a_type] = isValid[a_type] & valid;
                } else {
                    if (id.IsValid()) { // approx: inlined UID.IsValid
                        UIDValidationReport.__f_m_globalUIDMapping(self).TryAdd(source.ID, new List<UIDValidationReport.SourceRef>());
                        UIDValidationReport.__f_m_globalUIDMapping(self)[source.ID].Add(sourceRef);
                    } else {
                        UIDValidationReport.__f_m_globalEmpty(self).Add(sourceRef);
                    }
                    UIDValidationReport.__f_m_isGlobalValid(self) &= valid;
                }
            }
        }

        [Restores(REP, "GetEmpty")]
        public static List<UIDValidationReport.SourceRef> UIDValidationReport_GetEmpty(UIDValidationReport self, Type a_type) {
            if (a_type == null) return UIDValidationReport.__f_m_globalEmpty(self);
            if (!UIDValidationReport.__f_m_empty(self).TryGetValue(a_type, out List<UIDValidationReport.SourceRef> value)) return null;
            return value;
        }

        [Restores(REP, "GetMapping")]
        public static Dictionary<UID, List<UIDValidationReport.SourceRef>> UIDValidationReport_GetMapping(UIDValidationReport self, Type a_type) {
            if (a_type == null) return UIDValidationReport.__f_m_globalUIDMapping(self);
            if (!UIDValidationReport.__f_m_uidMapping(self).TryGetValue(a_type, out Dictionary<UID, List<UIDValidationReport.SourceRef>> value)) return null;
            return value;
        }

        [Restores(REP, "GetSourceForType")]
        public static List<UIDValidationReport.SourceRef> UIDValidationReport_GetSourceForType(UIDValidationReport self, Type a_type) {
            if (a_type == null) return UIDValidationReport.__f_m_globalSources(self);
            return UIDValidationReport.__f_m_sourcesByType(self)[a_type];
        }

        [Restores(REP, "IsValid")]
        public static bool UIDValidationReport_IsValid(UIDValidationReport self, Type a_type) {
            if (a_type == null) return UIDValidationReport.__f_m_isGlobalValid(self);
            return UIDValidationReport.__f_m_isValid(self)[a_type];
        }

        [Restores(REP, "PrintValidation")]
        public static string UIDValidationReport_PrintValidation(UIDValidationReport self) {
            StringBuilder sb = new StringBuilder();
            sb.Append(Environment.NewLine);
            self.PrintValidation(null, ref sb);
            foreach (Type type in UIDValidationReport.__f_m_typeList(self)) {
                self.PrintValidation(type, ref sb);
            }
            return sb.ToString();
        }

        [Restores(REP, "PrintValidation")]
        public static void UIDValidationReport_PrintValidation(UIDValidationReport self, Type a_type, ref StringBuilder a_sb) {
            List<UIDValidationReport.SourceRef> empty;
            if (a_type == null) {
                empty = UIDValidationReport.__f_m_globalEmpty(self);
            } else if (!UIDValidationReport.__f_m_empty(self).TryGetValue(a_type, out empty)) {
                empty = null;
            }
            Dictionary<UID, List<UIDValidationReport.SourceRef>> mapping;
            if (a_type == null) {
                mapping = UIDValidationReport.__f_m_globalUIDMapping(self);
            } else if (!UIDValidationReport.__f_m_uidMapping(self).TryGetValue(a_type, out mapping)) {
                mapping = null;
            }
            a_sb.AppendLine("===============================================");
            a_sb.AppendLine(a_type == null ? "Global" : a_type.GetFriendlyName());
            a_sb.AppendLine("-----------------------------------------------");
            a_sb.AppendLine();
            a_sb.AppendLine("EMPTY:");
            if (empty != null && empty.Count > 0) {
                foreach (UIDValidationReport.SourceRef sourceRef in empty) {
                    a_sb.AppendLine("- " + sourceRef.NameNoFormat);
                }
            }
            a_sb.AppendLine();
            a_sb.AppendLine("-----------------------------------------------");
            a_sb.AppendLine();
            a_sb.AppendLine("CONFLICTS:");
            if (mapping != null) {
                foreach (KeyValuePair<UID, List<UIDValidationReport.SourceRef>> pair in mapping) {
                    if (pair.Value.Count == 1) continue;
                    a_sb.AppendLine(string.Format("- Duplicate reference to {0}", pair.Key));
                    foreach (UIDValidationReport.SourceRef sourceRef in pair.Value) {
                        a_sb.AppendLine(" x " + sourceRef.NameNoFormat);
                    }
                }
            }
            a_sb.AppendLine();
            a_sb.AppendLine();
        }

        // ---------------------------------------------------------------- UIDValidationReport.SourceRef

        [Restores(SREF, ".ctor")]
        public static void SourceRef_ctor(UIDValidationReport.SourceRef self, UIDValidationReport.ValidatorRef a_validator, int a_index0, int a_index1) {
            // approx: readonly fields written by reflection (the helper runs outside the constructor)
            s_srValidator.SetValue(self, a_validator);
            s_srIndex0.SetValue(self, a_index0);
            s_srIndex1.SetValue(self, a_index1);
        }

        [Restores(SREF, "get_FriendlyName")]
        public static string SourceRef_get_FriendlyName(UIDValidationReport.SourceRef self) {
            ref string name = ref UIDValidationReport.SourceRef.__f_m_friendlyName(self);
            if (name == null || !(name.Length > 0)) {
                name = self.Validator.Validator.GetUIDSourceAt(self.Index0, self.Index1).GetUniqueType().GetFriendlyName();
            }
            return name;
        }

        [Restores(SREF, "get_Source")]
        public static IUIDSource SourceRef_get_Source(UIDValidationReport.SourceRef self) {
            return self.Validator.Validator.GetUIDSourceAt(self.Index0, self.Index1);
        }

        [Restores(SREF, "get_Name")]
        public static string SourceRef_get_Name(UIDValidationReport.SourceRef self) {
            return string.Format("{0} {1}({2},{3})", new object[] { self.Validator, self.FriendlyName, self.Index0, self.Index1 });
        }

        [Restores(SREF, "get_NameNoFormat")]
        public static string SourceRef_get_NameNoFormat(UIDValidationReport.SourceRef self) {
            UIDValidationReport.ValidatorRef validator = self.Validator;
            object[] args = new object[4];
            args[0] = string.Concat(new string[] { "[", validator.Source.name, " ", validator.FriendlyName, "]" });
            args[1] = self.FriendlyName;
            args[2] = self.Index0;
            args[3] = self.Index1;
            return string.Format("{0} {1}({2},{3})", args);
        }

        [Restores(SREF, "Equals")]
        public static bool SourceRef_Equals(UIDValidationReport.SourceRef self, object obj) {
            if (!(obj is UIDValidationReport.SourceRef other)) return false;
            return other.Validator.Equals(self.Validator) && other.Index0 == self.Index0 && other.Index1 == self.Index1;
        }

        [Restores(SREF, "GetHashCode")]
        public static int SourceRef_GetHashCode(UIDValidationReport.SourceRef self) {
            return HashCode.Combine(self.Validator, self.Index0, self.Index1);
        }

        [Restores(SREF, "Equals")]
        public static bool SourceRef_Equals(UIDValidationReport.SourceRef self, UIDValidationReport.SourceRef a_ref) {
            return a_ref.Validator.Equals(self.Validator) && a_ref.Index0 == self.Index0 && a_ref.Index1 == self.Index1;
        }

        [Restores(SREF, "Create")]
        public static UIDValidationReport.SourceRef SourceRef_Create(UIDValidationReport.ValidatorRef a_validator, int a_index0, int a_index1) {
            return new UIDValidationReport.SourceRef(a_validator, a_index0, a_index1); // approx: inlined SourceRef..ctor
        }

        // ---------------------------------------------------------------- UIDValidationReport.ValidatorRef

        [Restores(VREF, ".ctor")]
        public static void ValidatorRef_ctor(UIDValidationReport.ValidatorRef self, ScriptableObjectWithGUID a_source, UIDValidationReport.ValidatorRef.EType a_type, string a_typeId) {
            // approx: readonly fields written by reflection (the helper runs outside the constructor)
            s_vrSource.SetValue(self, a_source);
            s_vrType.SetValue(self, a_type);
            s_vrTypeId.SetValue(self, a_typeId);
        }

        [Restores(VREF, "get_FriendlyName")]
        public static string ValidatorRef_get_FriendlyName(UIDValidationReport.ValidatorRef self) {
            ref string name = ref UIDValidationReport.ValidatorRef.__f_m_friendlyName(self);
            if (name == null || !(name.Length > 0)) {
                name = self.Validator.GetType().GetFriendlyName();
            }
            return name;
        }

        [Restores(VREF, "get_Validator")]
        public static IUIDValidator ValidatorRef_get_Validator(UIDValidationReport.ValidatorRef self) {
            if (self.Type == UIDValidationReport.ValidatorRef.EType.SO) {
                return self.Source as IUIDValidator;
            }
            if (self.Type != UIDValidationReport.ValidatorRef.EType.Child) {
                throw new ArgumentOutOfRangeException();
            }
            if (self.Source is ActorType actorType) {
                ActorModule[] modules = actorType.m_modules;
                for (int i = 0; i < modules.Length; i++) {
                    ActorModule module = modules[i];
                    if (module.Id == self.TypeId && module is IUIDValidator validator) {
                        return validator;
                    }
                }
            }
            throw new ArgumentOutOfRangeException(string.Format("Unable to resolve validator for {0}, {1}, {2}", self.Source, self.Type, self.TypeId));
        }

        [Restores(VREF, "Equals")]
        public static bool ValidatorRef_Equals(UIDValidationReport.ValidatorRef self, object obj) {
            if (!(obj is UIDValidationReport.ValidatorRef other)) return false;
            return self.Equals(other);
        }

        [Restores(VREF, "GetHashCode")]
        public static int ValidatorRef_GetHashCode(UIDValidationReport.ValidatorRef self) {
            return HashCode.Combine(self.Source, (int)self.Type, self.TypeId);
        }

        [Restores(VREF, "Equals")]
        public static bool ValidatorRef_Equals(UIDValidationReport.ValidatorRef self, UIDValidationReport.ValidatorRef a_ref) {
            return a_ref.Source == self.Source && a_ref.Type == self.Type && a_ref.TypeId == self.TypeId;
        }

        [Restores(VREF, "ToString")]
        public static string ValidatorRef_ToString(UIDValidationReport.ValidatorRef self) {
            return string.Concat(new string[] { "<b>[", self.Source.name, " <color=#666666>", self.FriendlyName, "</color>]</b>" });
        }

        [Restores(VREF, "get_NameNoFormat")]
        public static string ValidatorRef_get_NameNoFormat(UIDValidationReport.ValidatorRef self) {
            return string.Concat(new string[] { "[", self.Source.name, " ", self.FriendlyName, "]" });
        }

        [Restores(VREF, "Create")]
        public static UIDValidationReport.ValidatorRef ValidatorRef_Create(ScriptableObjectWithGUID a_source, IUIDValidator a_validator, UIDValidationReport.ValidatorRef.EType a_type, string a_typeId) {
            return new UIDValidationReport.ValidatorRef(a_source, a_type, a_typeId); // approx: inlined ValidatorRef..ctor
        }

        // ---------------------------------------------------------------- Core.Utils.DebugDrawLineExtensions

        [Restores("Core.Utils.DebugDrawLineExtensions", "DrawCircle")]
        public static void DebugDrawLine_DrawCircle(UnityEngine.Vector3 pos, UnityEngine.Vector3 forward, UnityEngine.Vector3 up, float radius, int segments, UnityEngine.Color color, float duration) {
            UnityEngine.Quaternion rotation = UnityEngine.Quaternion.LookRotation(forward, up);
            UnityEngine.Vector3 last = UnityEngine.Vector3.zero;
            float step = 360f / segments;
            float angle = 0f;
            for (int i = 0; i < segments + 1; i++) {
                UnityEngine.Vector3 current = new UnityEngine.Vector3(UnityEngine.Mathf.Sin(angle * 0.017453292f) * radius, UnityEngine.Mathf.Cos(angle * 0.017453292f) * radius, 0f);
                if (i != 0) {
                    UnityEngine.Debug.DrawLine(pos + rotation * last, pos + rotation * current, color, duration, false);
                }
                angle += step;
                last = current;
            }
        }

        [Restores("Core.Utils.DebugDrawLineExtensions", "DrawEllipse")]
        public static void DebugDrawLine_DrawEllipse(UnityEngine.Vector3 pos, UnityEngine.Vector3 forward, UnityEngine.Vector3 up, float radiusX, float radiusY, int segments, UnityEngine.Color color, float duration) {
            UnityEngine.Quaternion rotation = UnityEngine.Quaternion.LookRotation(forward, up);
            UnityEngine.Vector3 last = UnityEngine.Vector3.zero;
            float step = 360f / segments;
            float angle = 0f;
            for (int i = 0; i < segments + 1; i++) {
                UnityEngine.Vector3 current = new UnityEngine.Vector3(UnityEngine.Mathf.Sin(angle * 0.017453292f) * radiusX, UnityEngine.Mathf.Cos(angle * 0.017453292f) * radiusY, 0f);
                if (i != 0) {
                    UnityEngine.Debug.DrawLine(pos + rotation * last, pos + rotation * current, color, duration, false);
                }
                angle += step;
                last = current;
            }
        }

        // ---------------------------------------------------------------- Core.Utils.CallbackEditorWindowHelper (natively empty: `ret`)

        [Restores("Core.Utils.CallbackEditorWindowHelper", "DrawLeftPanel")]
        public static void CallbackEditorWindowHelper_DrawLeftPanel(ref List<CallbackSnapshot> m_snapshots, ref List<CallbackSnapshot> m_snapshotCompare, ref int m_currentSnapshot, ref UnityEngine.Vector2 m_listScrollPos) {
        }

        [Restores("Core.Utils.CallbackEditorWindowHelper", "DrawRightPanel")]
        public static void CallbackEditorWindowHelper_DrawRightPanel(ref List<CallbackSnapshot> m_snapshots, ref List<CallbackSnapshot> m_snapshotCompare, ref int m_currentSnapshot, ref UnityEngine.Vector2 m_scrollPos, ref StringBuilder m_builder) {
        }

        [Restores("Core.Utils.CallbackEditorWindowHelper", "DrawRightPanel_Comparison")]
        public static void CallbackEditorWindowHelper_DrawRightPanel_Comparison(ref List<CallbackSnapshot> m_snapshotCompare, float a_width) {
        }
    }
}
