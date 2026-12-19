using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    internal static class GuildTheme
    {
        internal static readonly Color32 Slate = new(39, 51, 65, 255);
        internal static readonly Color32 Tile = new(57, 72, 86, 255);
        internal static readonly Color32 Ivory = new(240, 235, 226, 255);
        internal static readonly Color32 Ink = new(35, 43, 51, 255);
        internal static readonly Color32 White = new(250, 249, 245, 255);
        internal static readonly Color32 Muted = new(199, 205, 211, 255);
        internal static readonly Color32 BrassInk = new(81,43,24,255);
        internal static readonly Color32 Amber = new(255,222,143,255);
        internal static readonly Color32 Sea = new(38,79,87,255);

        // Keep painting, press target and label independent, including in scrollable lists.
        internal static GuildPostcardGraphic Inlay(Transform parent, GuildPostcardGraphic.Print finish, float inset=0)
        {
            var surface=GuildPostcardGraphic.Make("Inlay",parent,finish);
            UiKit.Fill(surface.rectTransform,inset);
            surface.transform.SetAsFirstSibling();
            return surface;
        }

        internal static readonly Color32 Berry = new(137, 63, 84, 255);
        internal static readonly Color32 Rose = new(213, 111, 137, 255);
        internal static readonly Color32 Rule = new(113, 126, 137, 255);
        internal static readonly Color32 SecondaryInk = new(83, 91, 98, 255);

        internal static void CloseLettering(Text caption)
        {
            caption.color=GuildPostcardGraphic.IvoryType;
            caption.alignByGeometry=true;
            var shadow=caption.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(94,22,29,185);
            shadow.effectDistance=new Vector2(0,-1.5f);
        }

        internal static Image Surface(Image face, Color tint, int radius = 8)
        {
            face.sprite = radius > 0 ? UiKit.Rounded(radius) : null;
            face.type = radius > 0 ? Image.Type.Sliced : Image.Type.Simple;
            face.pixelsPerUnitMultiplier = 1;
            face.color = tint;
            return face;
        }

        internal static Image Art(string name, RectTransform frame, string resource)
        {
            frame.gameObject.AddComponent<RectMask2D>();
            var picture = UiKit.Rect(name, frame).gameObject.AddComponent<Image>();
            picture.sprite = WatermillArt.Get("GuildUI/" + resource);
            picture.raycastTarget = false;
            var crop = picture.gameObject.AddComponent<AspectRatioFitter>();
            crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            crop.aspectRatio = picture.sprite.rect.width / picture.sprite.rect.height;
            return picture;
        }
    }
}
