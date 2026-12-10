using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredRuntimeSerializationRoutingCodex
    {
        [Restores("Core.Serialization.SerializationIds", ".cctor")]
        public static void InitializeOrder()
        {
            var order = new Type[]
            {
                typeof(Core.GameData.GameDataManager),
                typeof(Core.Calendar.CalendarManager),
                typeof(Core.Grids.GridManager),
                typeof(Core.Sim.SimManager),
                typeof(Core.Actors.ActorManager),
                typeof(Core.Story.StoryManager),
                typeof(Core.Todo.TodoManager),
                typeof(Core.Managers.Common.MascotManager),
                typeof(Core.Achievements.AchievementManager),
                typeof(Core.Spawning.NPCJoinRequestManager),
                typeof(Core.Audio.AudioManager)
            };

            // Called by the original static constructor. The exported public readonly
            // field has no generated ref accessor, so preserve its initialization here.
            typeof(SerializationIds).GetField("ManagerSerializationOrder",
                BindingFlags.Public | BindingFlags.Static).SetValue(null, order);
        }

        [Restores("Core.Managers.Common.RuntimeManager", "GetManagerIds")]
        public static List<UID> GetManagerIds(RuntimeManager self)
        {
            var ids = new List<UID>();
            for (int index = 0; index < SerializationIds.ManagerSerializationOrder.Length; index++)
            {
                if (self.TryGetUIDForManager(SerializationIds.ManagerSerializationOrder[index], out UID id))
                {
                    ids.Add(id);
                }
            }
            return ids;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "TryGetUIDForManager")]
        public static bool TryGetUIDForManager(RuntimeManager self, Type type, out UID id)
        {
            foreach (IManager manager in self.m_modules)
            {
                if (manager.GetType() == type && manager is ISerializableModule module)
                {
                    id = module.SerializationId;
                    return true;
                }
            }
            id = default;
            return false;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "TryGetModule")]
        public static bool TryGetModule(RuntimeManager self, UID id, out ISerializableModule result)
        {
            foreach (IManager manager in self.m_modules)
            {
                if (manager is ISerializableModule module && module.SerializationId == id)
                {
                    result = module;
                    return true;
                }
            }
            result = null;
            return false;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "Serialize")]
        public static void Serialize(RuntimeManager self, Serializer serializer, bool write)
        {
            List<UID> ids = self.GetManagerIds();
            var remaining = new List<UID>(ids);
            serializer.AddList(14, ref ids, ids);
            int count = ids.Count;
            serializer.AddInt(14, ref count, count);

            for (int index = 0; index < ids.Count; index++)
            {
                if (!self.TryGetModule(ids[index], out ISerializableModule module))
                {
                    throw new SystemException(string.Format("Unable to find module with guid: {0}", ids[index]));
                }

                SerializationManager manager = Singleton<SerializationManager>.Instance;
                Serializer moduleSerializer = write
                    ? manager.GetWriteSerializer(~index)
                    : manager.GetReadSerializer(~index);
                module.Serialize(moduleSerializer);
            }

            if (!write)
            {
                foreach (UID id in ids)
                {
                    remaining.Remove(id);
                }
            }
        }

        [Restores("Core.Managers.Common.RuntimeManager", "SaveData")]
        public static void SaveData(RuntimeManager self)
        {
            Serializer serializer = Singleton<SerializationManager>.Instance.GetWriteSerializer(0);
            self.Serialize(serializer, true);
        }
    }
}
