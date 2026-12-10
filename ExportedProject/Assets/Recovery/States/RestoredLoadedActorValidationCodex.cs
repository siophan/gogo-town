using Core.Actors;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.Types;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredLoadedActorValidationCodex
    {
        [Restores("Core.Managers.Common.RuntimeManager", "RemoveInvalidComponents")]
        public static void RemoveInvalidComponents(RuntimeManager self)
        {
            int count = TypeFactory.SerializedTypes.Length;
            for (int index = 0; index < count; index++)
            {
                IActorComponent template = TypeFactory.GetTypeInstance<IActorComponent>(index);
                foreach (IActorComponent component in template.GetComponentsCopy().Values)
                {
                    if (!component.IsValidComponent())
                    {
                        template.Remove(component.ActorId);
                    }
                }
            }
        }

        [Restores("Core.Utils.SerializationValidation", ".cctor")]
        public static void InitializeValidation()
        {
            SerializationValidation.__f_LogFilter() = LogFilters.Serialization_Validation;
        }

        [Restores("Core.Utils.SerializationValidation", "Validate")]
        public static bool Validate()
        {
            return SerializationValidation.Validate_Actors();
        }

        [Restores("Core.Utils.SerializationValidation", "Validate_Actors")]
        public static bool ValidateActors()
        {
            bool valid = true;
            foreach (var entry in ActorManager.Instance.m_actors)
            {
                if (entry.Key != Actor.__f_m_id(entry.Value))
                {
                    string message = string.Format(
                        "[{0}] Actor ID Mismatch. {1} vs {2}",
                        entry.Value, entry.Value, entry.Key);
                    Log.Error(SerializationValidation.__f_LogFilter(), message, null);
                    valid = false;
                }
            }
            return valid;
        }
    }
}
