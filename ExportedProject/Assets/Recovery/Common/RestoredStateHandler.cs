using System;
using System.Collections.Generic;
using Core.Common;
using Core.Utils;

namespace GGT.Recovery.Common {
    // Core.Common.StateHandler / StateHandler<T>, translated from native code
    // (Recovery/isil-annotated/StateHandler*.txt). Stack of per-owner overrides with a combined value.
    public static class RestoredStateHandler {
        // --- StateHandler (static id counter) / HandleId ----------------------------------
        [Restores("Core.Common.StateHandler", ".cctor")]
        public static void StaticInit() => StateHandler.__f_s_handle() = 1;

        [Restores("Core.Common.StateHandler/HandleId", "get_IsValid")]
        public static bool get_IsValid(ref StateHandler.HandleId self) => self.Value > 0;

        [Restores("Core.Common.StateHandler/HandleId", "Create")]
        public static StateHandler.HandleId Create() => new StateHandler.HandleId { Value = ++StateHandler.__f_s_handle() };

        [Restores("Core.Common.StateHandler/HandleId", "Equals")]
        public static bool Equals(ref StateHandler.HandleId self, object obj) => obj is StateHandler.HandleId other && other.Value == self.Value;

        [Restores("Core.Common.StateHandler/HandleId", "Equals")]
        public static bool Equals(ref StateHandler.HandleId self, StateHandler.HandleId other) => self.Value == other.Value;

        [Restores("Core.Common.StateHandler/HandleId", "GetHashCode")]
        public static int GetHashCode(ref StateHandler.HandleId self) => self.Value;

        // --- StateHandler<T>.Handle -------------------------------------------------------
        static StateHandler<T>.Handle Make<T>(StateHandler.HandleId id, bool set, T value) {
            var handle = default(StateHandler<T>.Handle);
            handle.HandleId = id;
            StateHandler<T>.Handle.__f_m_set(ref handle) = set;
            StateHandler<T>.Handle.__f_m_value(ref handle) = value;
            return handle;
        }
        static bool IsSet<T>(StateHandler<T>.Handle handle) => StateHandler<T>.Handle.__f_m_set(ref handle);
        static T Value<T>(StateHandler<T>.Handle handle) => StateHandler<T>.Handle.__f_m_value(ref handle);

        [Restores("Core.Common.StateHandler`1/Handle", "get_IsSet")]
        public static bool HandleIsSet<T>(ref StateHandler<T>.Handle self) => StateHandler<T>.Handle.__f_m_set(ref self);

        [Restores("Core.Common.StateHandler`1/Handle", ".ctor")]
        public static void HandleCtor<T>(ref StateHandler<T>.Handle self, StateHandler.HandleId id, T value) => self = Make(id, true, value);

        [Restores("Core.Common.StateHandler`1/Handle", ".ctor")]
        public static void HandleCtor<T>(ref StateHandler<T>.Handle self, StateHandler.HandleId id) => self = Make(id, false, default(T));

        [Restores("Core.Common.StateHandler`1/Handle", "GetValue")]
        public static bool HandleGetValue<T>(ref StateHandler<T>.Handle self, out T value) {
            if (!StateHandler<T>.Handle.__f_m_set(ref self)) { value = default; return false; }
            value = StateHandler<T>.Handle.__f_m_value(ref self);
            return true;
        }

        [Restores("Core.Common.StateHandler`1/Handle", "SetValue")]
        public static void HandleSetValue<T>(ref StateHandler<T>.Handle self, T value) {
            StateHandler<T>.Handle.__f_m_set(ref self) = true;
            StateHandler<T>.Handle.__f_m_value(ref self) = value;
        }

        [Restores("Core.Common.StateHandler`1/Handle", "ClearValue")]
        public static void HandleClearValue<T>(ref StateHandler<T>.Handle self) => StateHandler<T>.Handle.__f_m_set(ref self) = false;

        // --- StateHandler<T> --------------------------------------------------------------
        static List<StateHandler<T>.Handle> Stack<T>(StateHandler<T> self) => StateHandler<T>.__f_m_stack(self);

        [Restores("Core.Common.StateHandler`1", ".ctor")]
        public static void Ctor<T>(StateHandler<T> self, T defaultValue, Func<List<T>, T> getValue) {
            StateHandler<T>.__f_m_stack(self) = new List<StateHandler<T>.Handle>();
            self.OnChanged = new Callback<T>();
            StateHandler<T>.__bf_DefaultValue(self) = defaultValue;
            StateHandler<T>.__f_m_getValue(self) = getValue;
            StateHandler<T>.__bf_CachedValue(self) = defaultValue;
        }

        [Restores("Core.Common.StateHandler`1", "get_DefaultValue")]
        public static T get_DefaultValue<T>(StateHandler<T> self) => StateHandler<T>.__bf_DefaultValue(self);

        [Restores("Core.Common.StateHandler`1", "get_CachedValue")]
        public static T get_CachedValue<T>(StateHandler<T> self) => StateHandler<T>.__bf_CachedValue(self);

        [Restores("Core.Common.StateHandler`1", "set_CachedValue")]
        public static void set_CachedValue<T>(StateHandler<T> self, T value) => StateHandler<T>.__bf_CachedValue(self) = value;

        [Restores("Core.Common.StateHandler`1", "get_HasValue")]
        public static bool get_HasValue<T>(StateHandler<T> self) {
            foreach (var handle in Stack(self)) if (IsSet(handle)) return true;
            return false;
        }

        [Restores("Core.Common.StateHandler`1", "GetValues")]
        public static void GetValues<T>(StateHandler<T> self, List<T> list) {
            foreach (var handle in Stack(self)) if (IsSet(handle)) list.Add(Value(handle));
        }

        // Native rents the scratch list from ThreadSafeListPool<T>; a local list is equivalent.
        [Restores("Core.Common.StateHandler`1", "GetValue")]
        public static T GetValue<T>(StateHandler<T> self) {
            if (!self.HasValue) return StateHandler<T>.__bf_DefaultValue(self);
            var getValue = StateHandler<T>.__f_m_getValue(self);
            if (getValue != null) {
                var values = new List<T>();
                self.GetValues(values);
                return getValue(values);
            }
            var stack = Stack(self);
            for (int i = stack.Count - 1; i >= 0; i--) if (IsSet(stack[i])) return Value(stack[i]);
            return StateHandler<T>.__bf_DefaultValue(self);
        }

        [Restores("Core.Common.StateHandler`1", "TryReserveHandle")]
        public static void TryReserveHandle<T>(StateHandler<T> self, ref StateHandler.HandleId id) {
            if (id.Value <= 0) id = StateHandler.HandleId.Create();
        }

        [Restores("Core.Common.StateHandler`1", "Clear")]
        public static void Clear<T>(StateHandler<T> self) {
            Stack(self).Clear();
            StateHandler<T>.__bf_CachedValue(self) = StateHandler<T>.__bf_DefaultValue(self);
        }

        [Restores("Core.Common.StateHandler`1", "Set")]
        public static StateHandler.HandleId Set<T>(StateHandler<T> self, T value) {
            var id = StateHandler.HandleId.Create();
            Stack(self).Add(Make(id, true, value));
            self.TriggerOnChanged();
            return id;
        }

        [Restores("Core.Common.StateHandler`1", "Set")]
        public static void Set<T>(StateHandler<T> self, ref StateHandler.HandleId handle, T value) {
            if (handle.Value <= 0) handle = StateHandler.HandleId.Create();
            self.Set(handle, value);
        }

        [Restores("Core.Common.StateHandler`1", "Set")]
        public static void Set<T>(StateHandler<T> self, StateHandler.HandleId handle, T value) {
            if (handle.Value <= 0) throw new Exception("Handle invalid, maybe use Set(ref handle, value) instead?");
            var stack = Stack(self);
            for (int i = 0; i < stack.Count; i++) {
                if (stack[i].HandleId.Value != handle.Value) continue;
                stack[i] = Make(handle, true, value);
                self.TriggerOnChanged();
                return;
            }
            stack.Add(Make(handle, true, value));
            self.TriggerOnChanged();
        }

        [Restores("Core.Common.StateHandler`1", "Get")]
        public static T Get<T>(StateHandler<T> self, StateHandler.HandleId handle) {
            var stack = Stack(self);
            for (int i = 0; i < stack.Count; i++)
                if (stack[i].HandleId.Value == handle.Value && IsSet(stack[i])) return Value(stack[i]);
            return StateHandler<T>.__bf_DefaultValue(self);
        }

        [Restores("Core.Common.StateHandler`1", "Clear")]
        public static void Clear<T>(StateHandler<T> self, StateHandler.HandleId handle) {
            var stack = Stack(self);
            for (int i = 0; i < stack.Count; i++) {
                if (stack[i].HandleId.Value != handle.Value) continue;
                stack[i] = Make(handle, false, default(T));
                self.TriggerOnChanged();
                return;
            }
        }

        [Restores("Core.Common.StateHandler`1", "Remove")]
        public static void Remove<T>(StateHandler<T> self, StateHandler.HandleId handle) {
            var stack = Stack(self);
            for (int i = 0; i < stack.Count; i++) {
                if (stack[i].HandleId.Value != handle.Value) continue;
                stack.RemoveAt(i);
                self.TriggerOnChanged();
                return;
            }
        }

        [Restores("Core.Common.StateHandler`1", "TriggerOnChanged")]
        public static void TriggerOnChanged<T>(StateHandler<T> self) {
            var value = self.GetValue();
            StateHandler<T>.__bf_CachedValue(self) = value;
            self.OnChanged?.Invoke(value);
        }

        [Restores("Core.Common.StateHandler`1", "TrueIfAnyTrue")]
        public static bool TrueIfAnyTrue<T>(List<bool> values) {
            foreach (var value in values) if (value) return true;
            return false;
        }
    }
}
