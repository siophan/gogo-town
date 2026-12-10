using Core.Grids;
using Core.Level;
using Core.Networking;
using Core.Serialization;
using Grid = Core.Grids.GridManager.Grid;

namespace GGT.Recovery.States
{
    public static class RestoredGridTerrainChangesCodex
    {
        const string GridType = "Core.Grids.GridManager/Grid";

        [Restores(GridType, "UpdateTerrainOverride")]
        public static void ApplyOverrides(Grid self)
        {
            foreach (var entry in self.TerrainOverrides)
                self.SetCellTerrainType(entry.Value, entry.Key, false, true);
        }

        [Restores(GridType, "GetOriginalTerrain")]
        public static TerrainType OriginalTerrain(Grid self, int index)
        {
            if (self.TerrainOverrides.TryGetValue(index, out var terrain)) return terrain;
            var cell = self.Cells[index];
            return cell.LevelData.GetTerrainData(cell.Index);
        }

        [Restores(GridType, "SetCellTerrainType")]
        public static void SetTerrain(Grid self, TerrainType terrain, int index, bool updateOverrides, bool dirty)
        {
            var cell = self.Cells[index];
            TerrainType previous = cell.Terrain;
            if (previous == terrain) return;

            GridCell.__bf_Terrain(ref cell) = terrain;
            // The native comparison reads the new walk cost twice, including against the old random range.
            bool samePathing = previous.m_allowedPathingAgents == terrain.m_allowedPathingAgents
                && previous.m_walkCost == terrain.m_walkCost
                && previous.m_walkCostRandomRange == terrain.m_walkCost;
            self.Cells[index] = cell;
            if (updateOverrides) self.TerrainOverrides[index] = terrain;
            if (NetworkState.IsOnlineCoopHost)
            {
                var message = new NetworkMessage_Terrain { Level = self.Level, CellIndex = index, TerrainType = terrain };
                NetworkMessage.SendMessage(NetworkMessage.MessageType.CELL_TERRAIN_UPDATED, message.Serialize(), false);
            }
            if (dirty)
                self.SetCellDirty(cell, index, (Grid2D<GridCell>.UpdateCellMode)(samePathing ? 2 : 1));
        }

        [Restores("NetworkMessage_Terrain", "Serialize")]
        public static byte[] Write(NetworkMessage_Terrain self)
        {
            var serializer = new SerializerNetworkWrite();
            self.Level.Serialize(serializer);
            serializer.BinaryWriter.Write(self.CellIndex);
            BinaryExtensions.WriteSO(serializer.BinaryWriter, self.TerrainType);
            serializer.BinaryWriter.Flush();
            return serializer.MemoryStream.ToArray();
        }

        [Restores("NetworkMessage_Terrain", "DeserializeMessage")]
        public static void Read(NetworkMessage_Terrain self, byte[] bytes)
        {
            var serializer = new SerializerNetworkRead(bytes);
            self.Level = default;
            self.Level.Serialize(serializer);
            self.CellIndex = serializer.BinaryReader.ReadInt32();
            self.TerrainType = BinaryExtensions.ReadSO<TerrainType>(serializer.BinaryReader);
        }
    }
}
