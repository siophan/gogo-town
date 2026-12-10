using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredImageExtendedMeshCodex
    {
        [Restores("ImageExtended", ".ctor")]
        public static void Construct(ImageExtended self)
        {
            self.m_generateSecondaryUVs = true;
            self.m_secondaryUVScale = 320f;
        }

        [Restores("ImageExtended", "OnPopulateMesh")]
        public static void PopulateMesh(ImageExtended self, VertexHelper vertices)
        {
            self.__base_OnPopulateMesh(vertices);
            if (!self.m_generateSecondaryUVs)
            {
                return;
            }

            UIVertex vertex = default;
            vertices.PopulateUIVertex(ref vertex, 0);
            float firstPositionX = vertex.position.x;
            for (int index = 0; index < vertices.currentVertCount; index++)
            {
                vertices.PopulateUIVertex(ref vertex, index);
                Vector4 coordinates = vertex.uv0;
                coordinates.z = (firstPositionX - vertex.position.x) / self.m_secondaryUVScale;
                coordinates.w = coordinates.y;
                vertex.uv0 = coordinates;
                vertices.SetUIVertex(vertex, index);
            }
        }
    }
}
