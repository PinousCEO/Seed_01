using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SummonResultShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            // Keep the location visible behind the gallery and leave quieter edges for the controls.
            AddRow(mesh, rect, rect.yMin, 249);
            AddRow(mesh, rect, rect.center.y, 236);
            AddRow(mesh, rect, rect.yMax, 249);
        }

        static void AddRow(VertexHelper mesh, Rect bounds, float y, byte opacity)
        {
            var ink = new Color32(0, 1, 3, opacity);
            int left = mesh.currentVertCount;
            mesh.AddVert(new Vector2(bounds.xMin, y), ink, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, y), ink, Vector2.zero);
            if (left == 0) return;
            mesh.AddTriangle(left - 2, left, left + 1);
            mesh.AddTriangle(left - 2, left + 1, left - 1);
        }
    }
}
