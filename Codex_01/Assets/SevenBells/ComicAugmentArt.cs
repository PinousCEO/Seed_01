using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ComicAugmentArt : MaskableGraphic
    {
        public enum Shape { Strip, Title }

        static readonly Color32 Ink = new Color32(36, 55, 49, 255);
        static readonly Color32 Gold = new Color32(255, 214, 99, 255);
        static readonly Color32[] ArtPaper = {
            new Color32(128, 210, 184, 255), new Color32(246, 195, 116, 255), new Color32(235, 159, 135, 255)
        };
        static readonly Color32[] TypePaper = {
            new Color32(182, 230, 209, 255), new Color32(255, 227, 170, 255), new Color32(248, 213, 194, 255)
        };

        Shape shape;
        int slot;
        float selection;

        public static ComicAugmentArt Add(Transform parent, string objectName, Shape shape, int slot = 0)
        {
            var node = new GameObject(objectName, typeof(RectTransform), typeof(ComicAugmentArt));
            var graphic = node.GetComponent<ComicAugmentArt>();
            var rect = graphic.rectTransform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.shape = shape;
            graphic.slot = Mathf.Clamp(slot, 0, ArtPaper.Length - 1);
            graphic.raycastTarget = false;
            return graphic;
        }

        public void SetSelection(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, selection)) return;
            selection = amount;
            SetVerticesDirty();
        }

        static Rect Inset(Rect r, float step) =>
            Rect.MinMaxRect(r.xMin + step, r.yMin + step, r.xMax - step, r.yMax - step);

        static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        // Paper and all its printing share the same skew, so ink never spills across a gutter.
        static Vector2 PaperPoint(Rect r, float u, float v, float rise, float shear)
        {
            return new Vector2(r.xMin + (r.width - shear) * u + shear * v,
                               r.yMin + (r.height - rise) * v + rise * u);
        }

        static void Sheet(VertexHelper mesh, Rect r, float rise, float shear, Color32 tint)
        {
            Quad(mesh, PaperPoint(r, 0, 0, rise, shear), PaperPoint(r, 0, 1, rise, shear),
                       PaperPoint(r, 1, 1, rise, shear), PaperPoint(r, 1, 0, rise, shear), tint);
        }

        static void SlantedBand(VertexHelper mesh, Rect r, float rise, float shear,
                                float bottomStart, float topStart, float topEnd, float bottomEnd, Color32 tint)
        {
            Quad(mesh, PaperPoint(r, bottomStart, 0, rise, shear), PaperPoint(r, topStart, 1, rise, shear),
                       PaperPoint(r, topEnd, 1, rise, shear), PaperPoint(r, bottomEnd, 0, rise, shear), tint);
        }

        void Strip(VertexHelper mesh, Rect face)
        {
            float rise = Mathf.Min(13, face.height * .09f);
            const float shear = 3;
            Sheet(mesh, face, rise, shear, Ink);
            var gold = Inset(face, 3);
            Sheet(mesh, gold, rise, shear, Color32.Lerp(Ink, Gold, selection));
            var keyline = Inset(gold, selection * 5.5f);
            Sheet(mesh, keyline, rise, shear, Ink);
            var print = Inset(keyline, 1.5f + selection * .75f);
            Sheet(mesh, print, rise, shear, TypePaper[slot]);
            SlantedBand(mesh, print, rise, shear, 0, 0, .332f, .284f, new Color32(252, 236, 199, 255));
            SlantedBand(mesh, print, rise, shear, 0, 0, .322f, .274f, ArtPaper[slot]);

            // The coarse printed dots thin out before the type column. The count is independent of resolution.
            const int columns = 15;
            const int rows = 7;
            for (int y = 0; y < rows; ++y)
            {
                for (int x = 0; x < columns; ++x)
                {
                    float t = x / (float)columns;
                    var p = PaperPoint(print, .014f + .25f * (x + .5f * (y % 2)) / columns,
                                       (y + .5f) / rows, rise, shear);
                    float radius = Mathf.Min(2.0f, print.height * .012f) * (1f - .60f * t);
                    Quad(mesh, p + Vector2.left * radius, p + Vector2.up * radius,
                               p + Vector2.right * radius, p + Vector2.down * radius,
                               new Color32(48, 71, 57, (byte)(68 * (1f - t))));
                }
            }
        }

        static void Caption(VertexHelper mesh, Rect r, Color32 tint)
        {
            // The lightning notch is part of the paper silhouette, leaving the rest of the masthead for type.
            Vector2 Point(float u, float v) => PaperPoint(r, u, v, 4, 7);
            Quad(mesh, Point(0, 0), Point(0, 1), Point(.91f, 1), Point(.91f, 0), tint);
            Quad(mesh, Point(.91f, .59f), Point(.91f, 1), Point(1, 1), Point(.956f, .61f), tint);
            Quad(mesh, Point(.91f, 0), Point(.91f, .62f), Point(.995f, .56f), Point(.953f, 0), tint);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds = GetPixelAdjustedRect();
            if (bounds.width < 32 || bounds.height < 30) return;
            var face = Rect.MinMaxRect(bounds.xMin, bounds.yMin + 6, bounds.xMax - 5, bounds.yMax);
            var shadow = new Rect(face.position + new Vector2(5, -6), face.size);
            var dark = new Color32(33, 43, 36, 200);
            if (shape == Shape.Title)
            {
                Caption(mesh, shadow, dark);
                Caption(mesh, face, Ink);
                Caption(mesh, Inset(face, 4), Gold);
                return;
            }
            Sheet(mesh, shadow, Mathf.Min(13, face.height * .09f), 3, dark);
            Strip(mesh, face);
        }
    }
}
