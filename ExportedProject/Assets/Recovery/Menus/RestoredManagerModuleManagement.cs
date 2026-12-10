using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common;
using Core.Data;
using Core.Managers;
using ManagerModule = Core.Actors.Modules.ManagerModule;
using Core.Managers.Common;
using Core.Tools.Extensions;
using Core.Types;

namespace GGT.Recovery.Menus {
    // Core.Actors.Modules.ManagerModule static management queries (objdump 0x180dde730 / 0x180ddf030 / 0x180ddf090).
    // Feeds UIMenu_ManageV2: one ManageGroup per managed slot of every IManaged component on the target and its children.
    public static class RestoredManagerModuleManagement {
        const string MM = "Core.Actors.Modules.ManagerModule";

        [Restores(MM, "GetManagement")]
        public static void GetManagement(int a_target, ref List<ManageGroup> a_group, ref Dictionary<Type, HashSet<int>> a_subscribeGroups, bool a_sorted) {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_target, out Actor actor);
            Type[] types = TypeFactory.SerializedTypes;
            for (int i = 0; i < types.Length; i++) {
                Type type = types[i];
                IActorComponent comp = ComponentCache.Get(type);
                if (comp == null || !comp.TryGet(a_target)) continue;
                // Native has an extra Type-level IManaged check for non-IManaged components that always ends in "skip".
                if (!(comp is IManaged managed) || !managed.CanManage) continue;
                bool added = false;
                foreach (int guid in managed.AllSlotGuids) {
                    a_group.Add(new ManageGroup(actor.Id, guid, managed));
                    added = true;
                }
                if (added) {
                    a_subscribeGroups.TryAdd(type, new HashSet<int>());
                    a_subscribeGroups[type].Add(a_target);
                }
            }
            if (actor == null) throw new Exception(string.Format("Actor {0} is null", a_target));
            foreach (int child in Actor.__f_m_children(actor))
                GetManagement(child, ref a_group, ref a_subscribeGroups, false);
            if (a_sorted) a_group.Sort(new Comparison<ManageGroup>(ManagerModule.SortGroups));
        }

        [Restores(MM, "SortGroups")]
        public static int SortGroups(ManageGroup a, ManageGroup b) {
            int oa = ManagerModule.GetOrder(a.ManagedType);
            int ob = ManagerModule.GetOrder(b.ManagedType);
            if (oa < ob) return -1;
            return oa > ob ? 1 : 0;
        }

        // Index of the first GlobalVars_Sorting.ManagedSlotOrdering entry the type derives from, else -1.
        [Restores(MM, "GetOrder")]
        public static int GetOrder(Type a_type) {
            if (GlobalVars_Sorting.s_instance == null)
                GlobalVars_Sorting.s_instance = GlobalVariableManager.Get<GlobalVars_Sorting>();
            TypeRef[] order = GlobalVars_Sorting.s_instance.ManagedSlotOrdering;
            for (int i = 0; i < order.Length; i++)
                if (a_type.InheritsFrom(order[i].Type)) return i;
            return -1;
        }
    }
}
