using System;
using Core.Actors.InputActions;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredInputBindingQueriesCodex
    {
        private const string TargetType = "Core.Actors.InputActions.InputActionBindingReference";

        [Restores(TargetType, "get_Index")]
        public static int Index(ref InputActionBindingReference self)
        {
            // The native getter dereferences the action before validating the stored GUID.
            InputAction action = InputActionBindingReference.__f_m_inputAction(ref self).action;
            string bindingId = InputActionBindingReference.__f_m_id(ref self);
            return InputActionBindingReference.GetBindingIndex(action, bindingId);
        }

        [Restores(TargetType, "GetStringKey")]
        public static string Key(ref InputActionBindingReference self, string suffix)
        {
            string referenceName = InputActionBindingReference.__f_m_inputAction(ref self).name;
            return referenceName.Replace("/", "_") + "_" + suffix;
        }

        [Restores(TargetType, "GetId")]
        public static string Id(InputBinding binding)
        {
            return binding.id.ToString("D");
        }

        [Restores(TargetType, "GetBindingIndex")]
        public static int Find(InputAction action, string bindingId)
        {
            if (!Guid.TryParse(bindingId, out Guid parsedId))
            {
                throw new Exception("Unable to parse guid " + bindingId);
            }

            foreach (InputBinding binding in action.bindings)
            {
                if (binding.id == parsedId)
                {
                    // Native code delegates the final index lookup to Input System.
                    return InputActionRebindingExtensions.GetBindingIndex(action, binding);
                }
            }

            throw new Exception(string.Format(
                "Unable to resolve binding for guid {0} on {1}", bindingId, action));
        }

        [Restores(TargetType, "TryGetBinding")]
        public static bool TryGet(ref InputActionBindingReference self, out InputBinding binding)
        {
            binding = default;
            string bindingId = InputActionBindingReference.__f_m_id(ref self);
            if (!Guid.TryParse(bindingId, out Guid parsedId))
            {
                return false;
            }

            // Native code uses a managed null check, retaining a destroyed reference's action cache.
            InputAction action = InputActionBindingReference.__f_m_inputAction(ref self).action;
            foreach (InputBinding candidate in action.bindings)
            {
                if (candidate.id == parsedId)
                {
                    binding = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
