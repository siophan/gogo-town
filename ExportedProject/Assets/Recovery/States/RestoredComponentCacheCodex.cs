using System;
using Core.Actors;
using Core.Types;

namespace GGT.Recovery.States
{
    public static class RestoredComponentCacheCodex
    {
        [Restores("Core.Types.ComponentCache", "TryGet")]
        public static bool TryGet(Type type, out IActorComponent component)
        {
            if (ComponentCache.__f_s_dictionary().TryGetValue(type, out IActorComponent cached))
            {
                component = cached;
                return true;
            }

            IActorComponent created = Activator.CreateInstance(type, false) as IActorComponent;
            if (created == null)
            {
                component = null;
                return false;
            }

            ComponentCache.__f_s_dictionary()[type] = created;
            component = created;
            return true;
        }
    }
}
