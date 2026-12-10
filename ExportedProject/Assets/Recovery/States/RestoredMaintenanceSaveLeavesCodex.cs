using Core.Maintenance;
using Core.Serialization;
using Core.Sim.Systems;
using Info = Core.Sim.Systems.MaintenanceSystem.MaintenanceInfo;
using Cell = Core.Sim.Systems.MaintenanceSystem.MaintenanceCell;

namespace GGT.Recovery.States
{
    public static class RestoredMaintenanceSaveLeavesCodex
    {
        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceInfo", "IsModified")]
        public static bool IsInfoModified(Info self)
        {
            return self.DecayPercentage > 0f || self.CleanedPercentage > 0f ||
                   (uint)self.State > 0u;
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceInfo", "Serialize")]
        public static void SerializeInfo(Info self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceInfo", "SerializeChild")]
        public static void SerializeInfoFields(Info self, Serializer serializer)
        {
            serializer.AddFloat(14, ref self.DecayPercentage, 0f);
            serializer.AddFloat(14, ref self.CleanedPercentage, 0f);
            int state = (int)self.State;
            serializer.AddInt(14, ref state, 0);
            self.State = (MaintenanceState)state;
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceCell", "IsModified")]
        public static bool IsCellModified(Cell self)
        {
            if (self.RepairActorId > 0 || self.Visible || self.CooldownTime != 0d)
                return true;
            return self.Terrain.IsModified();
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceCell", "Serialize")]
        public static void SerializeCell(Cell self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceCell", "SerializeChild")]
        public static void SerializeCellFields(Cell self, Serializer serializer)
        {
            serializer.AddChildSerialize(14, ref self.Terrain);
            serializer.AddInt(14, ref self.RepairActorId, 0);
            if (serializer.IsReading && serializer.Version < 98)
            {
                float terrainTime = 0f;
                float actorTime = 0f;
                float cooldownTime = 0f;
                serializer.AddFloat(14, ref terrainTime, 0f);
                serializer.AddFloat(14, ref actorTime, 0f);
                serializer.AddBool(14, ref self.Visible, false);
                serializer.AddFloat(14, ref cooldownTime, 0f);
                // Native commits the three widened timestamps only after all old fields read.
                self.LastGameTimeDecayUpdate = terrainTime;
                self.LastGameTimeDecayActorsUpdate = actorTime;
                self.CooldownTime = cooldownTime;
                return;
            }
            serializer.AddDouble(98, ref self.LastGameTimeDecayUpdate, 0d);
            serializer.AddDouble(98, ref self.LastGameTimeDecayActorsUpdate, 0d);
            serializer.AddBool(14, ref self.Visible, false);
            serializer.AddDouble(98, ref self.CooldownTime, 0d);
        }
    }
}
