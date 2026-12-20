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
            AddRow(mesh, rect, rect.yMin, 203);
            AddRow(mesh, rect, rect.center.y, 143);
            AddRow(mesh, rect, rect.yMax, 218);
        }

        static void AddRow(VertexHelper mesh, Rect bounds, float y, byte opacity)
        {
            var ink = new Color32(14, 24, 42, opacity);
            int left = mesh.currentVertCount;
            mesh.AddVert(new Vector2(bounds.xMin, y), ink, Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMax, y), ink, Vector2.zero);
            if (left == 0) return;
            mesh.AddTriangle(left - 2, left, left + 1);
            mesh.AddTriangle(left - 2, left + 1, left - 1);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SummonItemLight : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 radius = rect.size * .5f;
            Color center = color, edge = color;
            center.a *= .74f;
            edge.a = 0;
            mesh.AddVert(rect.center, center, Vector2.zero);
            const int sides = 48;
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(rect.center + Vector2.Scale(radius, direction), edge, Vector2.zero);
            }
            for (int i = 0; i < sides; i++)
                mesh.AddTriangle(0, (i+1)%sides + 1, i+1);
        }
    }
}
