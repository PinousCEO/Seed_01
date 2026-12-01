using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PanoramaShade : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = GetPixelAdjustedRect();
            const int columns = 20, rows = 18;
            for (int row = 0; row <= rows; row++)
            {
                float y = (float)row / rows;
                float vertical = Mathf.SmoothStep(0f, 1f, y / .20f)
                               * Mathf.SmoothStep(0f, 1f, (1f - y) / .27f);
                for (int column = 0; column <= columns; column++)
                {
                    float x = (float)column / columns;
                    float side = Mathf.SmoothStep(0f, 1f, Mathf.Min(x, 1f - x) / .33f);
                    Color tint = color;
                    tint.a *= side * vertical;
                    mesh.AddVert(new Vector2(bounds.xMin + x * bounds.width, bounds.yMax - y * bounds.height), tint, Vector2.zero);
                    if (row == 0 || column == 0) continue;
                    int bottomRight = mesh.currentVertCount - 1;
                    int topRight = bottomRight - columns - 1;
                    mesh.AddTriangle(topRight - 1, topRight, bottomRight);
                    mesh.AddTriangle(topRight - 1, bottomRight, bottomRight - 1);
                }
            }
        }
    }
}
