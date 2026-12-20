using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Small runtime UI toolkit: rounded panels generated once and nine-sliced, plus builders.
    public static class UiKit
    {
        static readonly Dictionary<(int, int), Sprite> rounded = new Dictionary<(int, int), Sprite>();
        static Font semiBold;
        internal static Font SemiBold => semiBold ? semiBold : (semiBold = Resources.Load<Font>("NotoSansKR-SemiBold"));

        // radius in pixels; border > 0 makes an outline-only ring of that thickness.
        public static Sprite Rounded(int radius, int border = 0)
        {
            if (rounded.TryGetValue((radius, border), out var cached) && cached) return cached;
            int size = radius * 2 + 4;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[size * size];
            float c = size / 2f - .5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - c) - (size / 2f - radius - .5f));
                float dy = Mathf.Max(0, Mathf.Abs(y - c) - (size / 2f - radius - .5f));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + .5f);
                if (border > 0) a *= Mathf.Clamp01(d - (radius - border) + .5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            rounded[(radius, border)] = sprite;
            return sprite;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }
        public static Image Panel(string name, Transform parent, Color color, int radius = 18, int border = 0)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            // A plain Image draws a solid quad. The rounded edge formula gives radius zero half opacity.
            if (radius > 0 || border > 0)
            {
                img.sprite = Rounded(radius, border);
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
        public static Text Label(string name, Transform parent, Font font, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Bold)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            bool emphasis = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            t.font = emphasis ? SemiBold : font;
            t.fontStyle = style == FontStyle.Italic || style == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
            t.fontSize = size; t.color = color; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
        public static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        }
        public static void Fill(RectTransform rt, float inset = 0) => Place(rt, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
        public static float Back(float t) { t = Mathf.Clamp01(t); const float c = 1.7f; return 1 + (c + 1) * Mathf.Pow(t - 1, 3) + c * Mathf.Pow(t - 1, 2); }
    }
}
