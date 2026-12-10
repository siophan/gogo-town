using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Common.Data;
using Core.GameData;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Produce;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Sim.Systems.Agenda;
using Core.Spawning;
using Core.Utils;
using Jailbreak;
using Jailbreak.Editor;
using JElement = Jailbreak.JailbreakElementCollection.JailbreakElement;
using JRef = Core.Common.Data.DataSource<Jailbreak.JailbreakElementCollection.JailbreakElement>.Ref;

namespace GGT.Recovery.States {
    // Jailbreak codes (ISIL JailbreakSO.txt, JailbreakSO_NestedType_Instance.txt, JailbreakElementCollection*.txt,
    // JailbreakElementCode*.txt, JailbreakOperation_NestedType_*.txt). Jailbreak.Editor.JailbreakElementCode is a runtime
    // data type (JailbreakSO.Instance.GetElements builds its instances).
    public static class R10GameDataJailbreak {
        const string SO = "Jailbreak.JailbreakSO";
        const string INST = SO + "/Instance";
        const string COLL = "Jailbreak.JailbreakElementCollection";
        const string ELEM = COLL + "/JailbreakElement";
        const string CODE = "Jailbreak.Editor.JailbreakElementCode";
        const string OP = "Jailbreak.JailbreakOperation";

        // ---- JailbreakSO ----

        [Restores(SO, "FindElementWithCode")]
        public static bool SO_FindElementWithCode(JailbreakSO self, string a_jailbreakCommand, out JElement a_element, out JRef a_ref) {
            JailbreakElementCollection[] collections = self.m_collections;
            for (int i = 0; i < collections.Length; i++) {
                JailbreakElementCollection collection = collections[i];
                if (collection == null) continue;
                foreach (JElement element in collection.m_values) {
                    if (element.Code.MKBString == a_jailbreakCommand) {
                        a_element = element;
                        a_ref = new JRef(collection.GUID, JElement.__f_m_id(a_element));
                        return true;
                    }
                }
            }
            a_ref = default;
            a_element = null;
            return false;
        }

        // ---- JailbreakSO.Instance ----

        [Restores(INST, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(JailbreakSO.Instance self) { }

        [Restores(INST, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(JailbreakSO.Instance self) { }

        [Restores(INST, "Serialize")]
        public static void Instance_Serialize(JailbreakSO.Instance self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        // SerializeChild is deliberately NOT restored. Native (objdis 0x180b7b850) inlines
        // SerializationExtensions.AddChildTallyDictionary<Ref>(18, ref m_history, new Dictionary<Ref, int>()):
        //   reading: AddChildTallyDictionaryRead<Ref>(a_serializer, 18, ref m_history, default)   (call 0x18133e9c0)
        //   writing: a_serializer.AddDictionary(18, ref m_history, default, ChildTallySerializeCache<Ref>.Int) (call 0x181366c50)
        // ChildTallySerializeCache`1..cctor and AddChildTallyDictionaryRead are still placeholders (Int == null, Read is empty),
        // so the inlined statements would hand a null delegate to AddDictionary while saving. Restore those two first.

        [Restores(INST, "get_IsEnabled")]
        public static bool Instance_get_IsEnabled(JailbreakSO.Instance self) {
            if (self.Source == null) return false;
            return !self.Source.m_disableJailbreak;
        }

        [Restores(INST, "GetElements")]
        public static void Instance_GetElements(JailbreakSO.Instance self, ref List<JailbreakElementCode.Instance> a_elements) {
            JailbreakElementCollection[] collections = self.Source.m_collections;
            for (int i = 0; i < collections.Length; i++) {
                JailbreakElementCollection collection = collections[i];
                if (collection.RestrictToSKU != null && collection.RestrictToSKU.Length > 0
                    && !collection.RestrictToSKU.Contains(SingletonManager<GameManager>.Instance.SKU))
                    continue;
                foreach (JElement element in collection.m_values) {
                    JRef elementRef = new JRef(collection.GUID, JElement.__f_m_id(element));
                    if (!self.CanTrigger(elementRef, element)) continue;
                    a_elements.Add(element.Code.GetInstance(collection, elementRef, element));
                }
            }
        }

        [Restores(INST, "CanTrigger")]
        public static bool Instance_CanTrigger(JailbreakSO.Instance self, JRef a_ref, JElement a_element) {
            if (a_element.IsDisabled) return false;
            if (a_element.Operations == null) return false;
            JailbreakOperation[] operations = a_element.Operations;
            for (int i = 0; i < operations.Length; i++) {
                if (!operations[i].CanTrigger()) return false;
            }
            if (!JailbreakSO.Instance.__f_m_history(self).TryGetValue(a_ref, out int count)) return true;
            if (a_element.NumTriggers <= 0) return true;
            return count < a_element.NumTriggers;
        }

        [Restores(INST, "Trigger")]
        public static void Instance_Trigger(JailbreakSO.Instance self, JailbreakElementCode.Instance a_element) {
            self.Trigger(a_element.Ref, a_element.Element);
        }

        [Restores(INST, "Trigger")]
        public static void Instance_Trigger(JailbreakSO.Instance self, JRef a_ref, JElement a_element) {
            JailbreakSO.Instance.__f_m_history(self).TryAdd(a_ref, 0);
            Dictionary<JRef, int> history = JailbreakSO.Instance.__f_m_history(self);
            history[a_ref] = history[a_ref] + 1;
            if (a_element.Operations != null) {
                JailbreakOperation[] operations = a_element.Operations;
                for (int i = 0; i < operations.Length; i++) operations[i].Trigger();
            }
            if (!a_element.CustomNotification.Override) return;
            if (self.Source.m_notification == null) return;
            self.Source.m_notification.Trigger(
                OverrideValue<Core.Localization.LocalizedString>.__f_m_value(ref a_element.CustomNotification));
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(JailbreakSO.Instance self, JRef a_ref) {
            return JailbreakSO.Instance.__f_m_history(self).TryGetValue(a_ref, out int count) && count > 0;
        }

        [Restores(INST, "ResetCooldowns")]
        public static void Instance_ResetCooldowns(JailbreakSO.Instance self) {
            JailbreakSO.Instance.__f_m_history(self).Clear();
        }

        // ---- JailbreakElementCollection (+ JailbreakElement) ----

        [Restores(COLL, "get_IsUnique")]
        public static bool Collection_get_IsUnique(JailbreakElementCollection self) => false;

        [Restores(COLL, "CanTrigger")]
        public static bool Collection_CanTrigger(JailbreakElementCollection self) {
            if (self.RestrictToSKU == null || self.RestrictToSKU.Length <= 0) return true;
            return self.RestrictToSKU.Contains(SingletonManager<GameManager>.Instance.SKU);
        }

        [Restores(ELEM, "set_ID")]
        public static void Element_set_ID(JElement self, UID value) {
            JElement.__f_m_id(self) = value;
        }

        [Restores(ELEM, "Trigger")]
        public static void Element_Trigger(JElement self) {
            if (self.Operations == null) return;
            JailbreakOperation[] operations = self.Operations;
            for (int i = 0; i < operations.Length; i++) operations[i].Trigger();
        }

        [Restores(ELEM, "CanTrigger")]
        public static bool Element_CanTrigger(JElement self) {
            if (self.Operations == null) return false;
            JailbreakOperation[] operations = self.Operations;
            for (int i = 0; i < operations.Length; i++) {
                if (!operations[i].CanTrigger()) return false;
            }
            return true;
        }

        // ---- JailbreakElementCode (+ Instance) ----

        [Restores(CODE, "GetInstance")]
        public static JailbreakElementCode.Instance Code_GetInstance(JailbreakElementCode self, JailbreakElementCollection a_collection,
            JRef a_ref, JElement a_element) {
            return new JailbreakElementCode.Instance(a_collection, a_ref, a_element, self); // approx: inlined Instance..ctor
        }

        [Restores(CODE + "/Instance", ".ctor")]
        public static void CodeInstance_Ctor(JailbreakElementCode.Instance self, JailbreakElementCollection a_collection, JRef a_ref,
            JElement a_element, JailbreakElementCode a_source) {
            self.Collection = a_collection;
            self.Ref = a_ref;
            self.Element = a_element;
            self.Source = a_source;
        }

        [Restores(CODE + "/Instance", "MatchesExactly")]
        public static bool CodeInstance_MatchesExactly(JailbreakElementCode.Instance self, List<string> codeToCheck) {
            return self.MatchesExactlyKeyboard(codeToCheck);
        }

        [Restores(CODE + "/Instance", "MatchesExactlyKeyboard")]
        public static bool CodeInstance_MatchesExactlyKeyboard(JailbreakElementCode.Instance self, List<string> codeToCheck) {
            if (self.Source.MKBString.Length == 0) return false;
            if (codeToCheck.Count != self.Source.MKBString.Length) return false;
            for (int i = 0; i < codeToCheck.Count; i++) {
                string entry = codeToCheck[i];
                string expected = self.Source.MKBString[i].ToString();
                // approx: inlined String.Equals(string, string, StringComparison.OrdinalIgnoreCase) (reference check, null
                // checks, length check, CompareInfo.CompareOrdinalIgnoreCase(a, 0, a.Length, b, 0, b.Length) == 0)
                if (!string.Equals(expected, entry, StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        // ---- JailbreakOperation subclasses ----

        [Restores(OP + "/Bespoke_QuickCoop", "Trigger")]
        public static void QuickCoop_Trigger(JailbreakOperation.Bespoke_QuickCoop self) {
            PlayerManager manager = SingletonManager<PlayerManager>.Instance;
            if (!manager.m_quickCoopEnabled) {
                manager.m_enableQuickCoopOnStart = true;
                manager.EnableQuickCoop();
                return;
            }
            manager.m_enableQuickCoopOnStart = false;
            manager.TryDisableQuickCoop(true);
        }

        [Restores(OP + "/Bespoke_ResetJailbreak", "Trigger")]
        public static void ResetJailbreak_Trigger(JailbreakOperation.Bespoke_ResetJailbreak self) {
            SingletonManager<GameDataManager>.Instance.m_jailbreak.ResetCooldowns(); // approx: inlined Instance.ResetCooldowns
        }

        [Restores(OP + "/InjectSpawnable", "CanTrigger")]
        public static bool InjectSpawnable_CanTrigger(JailbreakOperation.InjectSpawnable self) {
            return self.GetActor() > 0;
        }

        [Restores(OP + "/InjectSpawnable", "GetActor")]
        public static int InjectSpawnable_GetActor(JailbreakOperation.InjectSpawnable self) {
            Actor actor = SingletonManager<ActorManager>.Instance.GetFirstActorOfType(
                JailbreakOperation.InjectSpawnable.__f_m_firstActorType(self));
            if (actor == null) return -1;
            return Actor.__f_m_id(actor);
        }

        // ISpawnPool interface slots 1 = IsValid, 3 = GetCandidates: the SpawnPool_NPCDef vtable lists the interface methods at
        // slots 24..28 (get_CustomPrompt, IsValid, InitSpawnedActor, GetCandidates, EDITOR_GetAllCandidates) and the two call
        // stubs (0x180041ED0, 0x180024D20) load interface slot 1 and 3 with matching argument shapes.
        [Restores(OP + "/InjectSpawnable", "Trigger")]
        public static void InjectSpawnable_Trigger(JailbreakOperation.InjectSpawnable self) {
            int actorId = self.GetActor();
            ISpawnPool pool = JailbreakOperation.InjectSpawnable.__f_m_spawnPool(self) as ISpawnPool;
            if (pool == null || actorId == -1) return;
            if (!SpawnHubModule.Component.Components.TryGet(actorId, out SpawnHubModule.Component hubC)) return;
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            if (!JailbreakOperation.InjectSpawnable.__f_m_ignoreCanSpawnChecks(self)) {
                if (!pool.IsValid(null, calendar.m_time)) return;
            }
            if (hubC.ForcedSpawns == null) hubC.ForcedSpawns = new List<ChosenSpawnable>();
            pool.GetCandidates(ref hubC.ForcedSpawns, 1f, null, default(CalendarTime));
            hubC.Commit(true);
        }

        [Restores(OP + "/SpawnCollectable", "GetPotentialOutputs")]
        public static void SpawnCollectable_GetPotentialOutputs(JailbreakOperation.SpawnCollectable self,
            ref List<ScriptableObjectWithGUID> a_list) {
            JailbreakOperation.SpawnCollectable.Package[] packages = JailbreakOperation.SpawnCollectable.__f_m_packages(self);
            for (int i = 0; i < packages.Length; i++) {
                ScriptableObjectWithGUID[] objects = packages[i].Objects;
                for (int j = 0; j < objects.Length; j++) a_list.Add(objects[j]);
            }
        }

        [Restores(OP + "/SpawnCollectable", "Trigger")]
        public static void SpawnCollectable_Trigger(JailbreakOperation.SpawnCollectable self) {
            JailbreakOperation.SpawnCollectable.Package[] packages = JailbreakOperation.SpawnCollectable.__f_m_packages(self);
            for (int i = 0; i < packages.Length; i++) {
                JailbreakOperation.SpawnCollectable.Package package = packages[i];
                ScriptableObjectWithGUID[] objects = package.Objects;
                for (int j = 0; j < objects.Length; j++)
                    IProduce.SpawnProduce(objects[j] as IProduce, 1, 1, 1, package.Quantity, IProduce.EProduceFlux.ItemLaunch, false, false);
            }
        }

        [Restores(OP + "/SpawnWeather", "CanTrigger")]
        public static bool SpawnWeather_CanTrigger(JailbreakOperation.SpawnWeather self) {
            return JailbreakOperation.SpawnWeather.__f_m_weatherEvent(self) != null;
        }

        // An active weather event other than ours is removed; if ours is already active nothing is added.
        [Restores(OP + "/SpawnWeather", "Trigger")]
        public static void SpawnWeather_Trigger(JailbreakOperation.SpawnWeather self) {
            AgendaSystem_Host host = IAgendaSystem.Get as AgendaSystem_Host;
            if (host == null) return;
            AgendaSO.EventRule[] rules = IAgendaSystem.Agenda.EventRules;
            for (int i = 0; i < rules.Length; i++) {
                AgendaEvent_Weather weather = rules[i].Event as AgendaEvent_Weather;
                if (weather == null) continue;
                if (!host.IsActive(weather)) continue;
                if (weather == JailbreakOperation.SpawnWeather.__f_m_weatherEvent(self)) return;
                host.RemoveEvent(weather, ref SimSystem<AgendaSystem_Host._Data>.__f_m_instanceData(host).ActiveAgenda);
            }
            host.AddEventImmediately(JailbreakOperation.SpawnWeather.__f_m_weatherEvent(self));
        }

        [Restores(OP + "/Spawn", "CanTrigger")]
        public static bool Spawn_CanTrigger(JailbreakOperation.Spawn self) {
            if (!(JailbreakOperation.Spawn.__f_m_spawnable(self) is ISpawnable)) return false;
            return JailbreakOperation.Spawn.__f_m_amount(self) > 0;
        }

        [Restores(OP + "/Spawn", ".ctor")]
        public static void Spawn_Ctor(JailbreakOperation.Spawn self) {
            JailbreakOperation.Spawn.__f_m_amount(self) = 1;
        }
    }
}
