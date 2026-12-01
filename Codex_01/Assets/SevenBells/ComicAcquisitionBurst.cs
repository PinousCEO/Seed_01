using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ComicAcquisitionBurst : MaskableGraphic
    {
        static readonly Color32 Ink = new Color32(41, 56, 49, 255);
        static readonly Color32 Amber = new Color32(255, 171, 60, 255);
        static readonly Color32 Gold = new Color32(255, 219, 94, 255);
        static readonly Color32 Ivory = new Color32(255, 253, 215, 255);
        static readonly Color32 Mint = new Color32(141, 246, 210, 255);
        float phase;

        public static ComicAcquisitionBurst Add(RectTransform card)
        {
            var node = new GameObject("AcquisitionBurst", typeof(RectTransform), typeof(ComicAcquisitionBurst));
            var graphic = node.GetComponent<ComicAcquisitionBurst>();
            var rect = graphic.rectTransform;
            rect.SetParent(card, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            graphic.Hide();
            return graphic;
        }

        public void Show(float normalizedTime)
        {
            phase = Mathf.Clamp01(normalizedTime);
            enabled = true;
            SetVerticesDirty();
        }

        public void Hide() => enabled = false;

        static Color32 Opacity(Color32 color, float alpha)
        {
            color.a = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(alpha));
            return color;
        }

        static Vector2 Direction(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        // A tapered ink stroke, with its widest part just behind the middle.
        static void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float halfWidth, Color32 tint)
        {
            var delta = end - start;
            var normal = new Vector2(-delta.y, delta.x).normalized * halfWidth;
            var shoulder = start + delta * .42f;
            int first = mesh.currentVertCount;
            mesh.AddVert(start, tint, Vector2.zero);
            mesh.AddVert(shoulder + normal, tint, Vector2.zero);
            mesh.AddVert(end, tint, Vector2.zero);
            mesh.AddVert(shoulder - normal, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        static void Star(VertexHelper mesh, Vector2 center, float radius, float angle, Color32 tint)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < 8; i++)
            {
                float length = (i & 1) == 1 ? .24f : (i % 4 == 0 ? 1 : .72f);
                mesh.AddVert(center + Direction(angle - 45 * i) * (radius * length), tint, Vector2.zero);
            }
            for (int i = 0; i < 8; i++)
                mesh.AddTriangle(first, first + i + 1, first + (i + 1) % 8 + 1);
        }

        void Twinkle(VertexHelper mesh, Vector2 origin, Vector2 drift, float start, float duration,
                     float radius, float tilt, Color32 tint)
        {
            float t = (phase - start) / duration;
            if (t <= 0 || t >= 1) return;
            float fade = 1 - Mathf.InverseLerp(.64f, 1, t);
            float scale = Mathf.Sin(Mathf.PI * Mathf.Pow(t, .7f));
            radius *= scale;
            var p = origin + drift * (1 - (1 - t) * (1 - t));
            float angle = tilt + t * 18;
            Star(mesh, p + new Vector2(1.4f, -1.8f), radius + 2 * scale, angle, Opacity(Ink, fade));
            Star(mesh, p, radius, angle, Opacity(tint, fade));
            Star(mesh, p, radius * .51f, angle, Opacity(Ivory, fade));
        }

        // Each spray opens in the empty space above or below the strip.
        void Spray(VertexHelper mesh, Vector2 origin, float start, float size, bool downward)
        {
            for (int i = 0; i < 7; i++)
            {
                float t = (phase - start - (i % 3) * .024f) / .47f;
                if (t <= 0 || t >= 1) continue;
                float arrival = 1 - (1 - t) * (1 - t);
                float extension = (i % 3 == 1 ? 80 : i % 3 == 2 ? 53 : 64) * size;
                float angle = 18 + i * 23 + (i % 2) * 4;
                var axis = Direction(downward ? angle + 169 : angle);
                var tip = origin + axis * (8 + extension * arrival);
                var tail = origin + axis * (3 + extension * t * t);
                float width = (i % 2 == 0 ? 3.8f : 5.2f) * size * (1 - t * .6f);
                float alpha = 1 - Mathf.InverseLerp(.63f, 1f, t);
                var color = i == 2 || i == 5 ? Mint : Gold;
                Stroke(mesh, tail - axis, tip + axis, width + 1.6f, Opacity(Ink, alpha));
                Stroke(mesh, tail, tip, width, Opacity(color, alpha));
            }
        }

        void EdgeFlash(VertexHelper mesh, Vector2 start, Vector2 end, float when)
        {
            float t = (phase - when) / .49f;
            if (t <= 0 || t >= 1) return;
            float head = Mathf.Clamp01(t * 1.27f);
            float tail = Mathf.Max(0, (t - .22f) / .78f);
            var from = Vector2.Lerp(start, end, tail);
            var to = Vector2.Lerp(start, end, head);
            float alpha = 1 - Mathf.InverseLerp(.78f, 1, t);
            Stroke(mesh, from, to, 4.7f, Opacity(Amber, alpha));
            Stroke(mesh, Vector2.Lerp(from, to, .19f), to, 2.9f, Opacity(Ivory, alpha));
            Star(mesh, to, 9 * Mathf.Sin(Mathf.PI * t), 72, Opacity(Ivory, alpha));
        }

        // A chisel-cut brush mark. Its fine point faces the card and its heavy end
        // flares into the open space, like a focus line on a printed comic page.
        static void Wedge(VertexHelper mesh, Vector2 point, Vector2 axis, float length, float width, Color32 tint)
        {
            var side = new Vector2(-axis.y, axis.x) * width;
            var span = axis * length;
            int first = mesh.currentVertCount;
            mesh.AddVert(point, tint, Vector2.zero);
            mesh.AddVert(point + span * .73f + side * .78f, tint, Vector2.zero);
            mesh.AddVert(point + span + side * .26f, tint, Vector2.zero);
            mesh.AddVert(point + span * .90f - side, tint, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        void BrushMark(VertexHelper mesh, Vector2 origin, float angle, float length, float width,
                       float onset, Color32 fill)
        {
            float t = phase - onset;
            if (t <= 0 || t >= .52f) return;
            float open = Mathf.InverseLerp(0, .09f, t);
            float leave = Mathf.InverseLerp(.34f, .52f, t);
            float extent = 1 - (1 - open) * (1 - open);
            var axis = Direction(angle);
            var point = origin + axis * (7 + leave * 53);
            float span = length * extent * (1 - leave * .67f);
            float halfWidth = width * extent;
            float alpha = 1 - leave;
            Wedge(mesh, point, axis, span, halfWidth, Opacity(Ink, alpha));
            Wedge(mesh, point + axis * (9 * extent), axis, span * .88f, halfWidth * .68f, Opacity(fill, alpha));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width < 32 || phase >= 1) return;
            // Follow the rise of the printed panel's slanted edges.
            var topLeft = new Vector2(r.xMin + 9, r.yMax - 16);
            var topRight = new Vector2(r.xMax - 11, r.yMax - 5);
            var lowLeft = new Vector2(r.xMin + 7, r.yMin + 10);
            var lowRight = new Vector2(r.xMax - 12, r.yMin + 21);
            var crown = Vector2.Lerp(topLeft, topRight, .18f);
            var heel = Vector2.Lerp(lowLeft, lowRight, .85f);

            BrushMark(mesh, Vector2.Lerp(topLeft, topRight, .57f), 85, 79, 6.8f, .30f, Gold);
            BrushMark(mesh, Vector2.Lerp(topLeft, topRight, .65f), 68, 131, 14, .275f, Ivory);
            BrushMark(mesh, Vector2.Lerp(topLeft, topRight, .73f), 54, 107, 9.2f, .30f, Gold);
            BrushMark(mesh, Vector2.Lerp(topLeft, topRight, .83f), 38, 78, 6.5f, .32f, Ivory);
            BrushMark(mesh, Vector2.Lerp(lowLeft, lowRight, .18f), 218, 81, 8, .345f, Gold);
            BrushMark(mesh, Vector2.Lerp(lowLeft, lowRight, .27f), 238, 118, 13, .32f, Ivory);
            BrushMark(mesh, Vector2.Lerp(lowLeft, lowRight, .37f), 258, 83, 7, .35f, Gold);
            Spray(mesh, crown + Vector2.up * 4, .01f, 1, false);
            Spray(mesh, heel - Vector2.up * 3, .11f, .82f, true);
            EdgeFlash(mesh, topLeft, topRight, .11f);
            EdgeFlash(mesh, lowRight, lowLeft, .27f);

            Twinkle(mesh, crown, new Vector2(-17, 39), .04f, .48f, 32, 65, Amber);
            Twinkle(mesh, crown, new Vector2(43, 56), .13f, .39f, 16, 87, Mint);
            Twinkle(mesh, heel, new Vector2(17, -38), .17f, .48f, 29, 68, Gold);
            Twinkle(mesh, heel, new Vector2(-32, -47), .22f, .39f, 15, 90, Mint);

            // Answer the first burst at the opposite corners as each rail of light arrives.
            Twinkle(mesh, topRight + new Vector2(-9, 0), new Vector2(-4, 23), .45f, .41f, 26, 74, Gold);
            Twinkle(mesh, topRight + new Vector2(-41, 0), new Vector2(-8, 35), .52f, .36f, 14, 80, Mint);
            Twinkle(mesh, lowLeft + new Vector2(13, 0), new Vector2(0, -24), .62f, .34f, 24, 69, Gold);
            Twinkle(mesh, lowLeft + new Vector2(42, 0), new Vector2(9, -38), .69f, .29f, 12, 84, Mint);
        }
    }
}
