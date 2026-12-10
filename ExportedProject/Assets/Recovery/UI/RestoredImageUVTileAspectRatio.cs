using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.UI {
    // ImageUVTileAspectRatio (RawImage that tiles its texture to keep an aspect ratio), translated from
    // native code (Recovery/native-analysis/IsilDump/DWC.Core/ImageUVTileAspectRatio.txt).
    // The empty placeholder never cleared the shared VertexHelper, so the front-end ribbon redrew the
    // previous graphic's mesh with its own texture (a dark band across the menu).
    public static class RestoredImageUVTileAspectRatio {
        [Restores("ImageUVTileAspectRatio", "OnPopulateMesh")]
        public static void OnPopulateMesh(ImageUVTileAspectRatio self, VertexHelper toFill) {
            self.__base_OnPopulateMesh(toFill);
            if (toFill.currentVertCount < 4) return;
            Rect rect = self.rectTransform.rect;
            if (rect.width <= 0f || rect.height <= 0f || self.m_UVAspectRatio <= 0f) return;
            Rect uv = self.uvRect;
            float width = uv.width, height = uv.height;
            float aspect = rect.width / rect.height;
            if (self.m_UVScaleMode == ImageUVTileAspectRatio.ScaleUVBy.HEIGHT_SCALES_WIDTH)
                width = height * aspect / self.m_UVAspectRatio;
            else if (self.m_UVScaleMode == ImageUVTileAspectRatio.ScaleUVBy.WIDTH_SCALES_HEIGHT)
                height = width * self.m_UVAspectRatio / aspect;
            Texture tex = self.mainTexture;
            float sx = tex != null ? tex.width * tex.texelSize.x : 1f;
            float sy = tex != null ? tex.height * tex.texelSize.y : 1f;
            float u0 = uv.x * sx, u1 = (uv.x + width) * sx;
            float v0 = uv.y * sy, v1 = (uv.y + height) * sy;
            SetVertUV(toFill, 0, u0, v0);
            SetVertUV(toFill, 1, u0, v1);
            SetVertUV(toFill, 2, u1, v1);
            SetVertUV(toFill, 3, u1, v0);
        }

        [Restores("ImageUVTileAspectRatio", "SetVertUV")]
        public static void SetVertUV(VertexHelper vh, int index, float u, float v) {
            UIVertex vertex = default;
            vh.PopulateUIVertex(ref vertex, index);
            vertex.uv0 = new Vector2(u, v);
            vh.SetUIVertex(vertex, index);
        }
    }
}
