using System;
using Core.Actors.InputActions;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredInputBindingEqualityCodex
    {
        private const string TargetType = "Core.Actors.InputActions.InputActionBindingReference";

        [Restores(TargetType, "Equals")]
        public static bool TypedEquals(
            ref InputActionBindingReference self,
            InputActionBindingReference other)
        {
            InputActionReference action = InputActionBindingReference.__f_m_inputAction(ref self);
            InputActionReference otherAction = InputActionBindingReference.__f_m_inputAction(ref other);

            // Native code checks managed identity/null before invoking Object.Equals.
            // Unity's overloaded == would incorrectly equate a destroyed reference with null.
            if (!object.Equals(action, otherAction))
            {
                return false;
            }

            string bindingId = InputActionBindingReference.__f_m_id(ref self);
            string otherBindingId = InputActionBindingReference.__f_m_id(ref other);
            return string.Equals(bindingId, otherBindingId, StringComparison.Ordinal);
        }

        [Restores(TargetType, "Equals")]
        public static bool ObjectEquals(ref InputActionBindingReference self, object value)
        {
            return value is InputActionBindingReference other && self.Equals(other);
        }

        [Restores(TargetType, "GetHashCode")]
        public static int Hash(ref InputActionBindingReference self)
        {
            InputActionReference action = InputActionBindingReference.__f_m_inputAction(ref self);
            string bindingId = InputActionBindingReference.__f_m_id(ref self);
            return HashCode.Combine(action, bindingId);
        }
    }
}
