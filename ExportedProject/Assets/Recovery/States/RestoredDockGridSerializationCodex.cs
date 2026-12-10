using System.Collections.Generic;
using Core.Serialization;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridSerializationCodex
    {
        [Restores("Core.Actors.Dockable.DockGrid", "Serialize")]
        public static void Serialize(Grid self, Serializer serializer) => serializer.SerializeClass(self);

        [Restores("Core.Actors.Dockable.DockGrid", "SerializeChild")]
        public static void SerializeChild(Grid self, Serializer serializer)
        {
            int beforeWidth = self.RealWidth;
            int beforeHeight = self.RealHeight;
            serializer.AddInt(43, ref Grid.__f_m_realWidth(self), 0);
            serializer.AddInt(43, ref Grid.__f_m_realHeight(self), 0);
            serializer.AddDictionary(43, ref Grid.__f_m_storedActorPositions(self), new Dictionary<int,Vector2Int>(), SerializeActorPosition);
            if (serializer.IsReading)
            {
                if (beforeWidth != self.RealWidth || beforeHeight != self.RealHeight)
                    RestoredDockGridWorldPositionCodex.UpgradeGridSize(self);
                Grid.__f_m_cellCacheDirty(self) = true;
            }
        }

        private static void SerializeActorPosition(ref int actor, ref Vector2Int position, Serializer serializer)
        {
            serializer.AddInt(43, ref actor, 0);
            serializer.AddVec2Int(43, ref position, Vector2Int.zero);
        }
    }
}
