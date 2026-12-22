using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    internal sealed partial class GuildPostcard : MonoBehaviour
    {
        internal enum Edition { Sweep, Victory, FirstClear, Defeat, Route }
        internal const float Width = 624;
        internal const int Margin = 32;
        internal const float BannerInset = 10, BannerWidth = Width-2*BannerInset, ActionGap = 14;

        internal RectTransform Banner(string id,float height) => Row(id,height,BannerInset);

        // Keep the outside edges flush with a full-width row, even for three or more columns.
        internal static void Column(RectTransform cell,int index,int count,float gap,float vertical=0)
        {
            float a=(float)index/count, b=(float)(index+1)/count;
            UiKit.Place(cell,new Vector2(a,0),new Vector2(b,1),
                new Vector2(a*gap,vertical),new Vector2(-(1-b)*gap,-vertical));
        }
        internal static readonly Color32 Ink = new(52, 51, 53, 255), Muted = new(83, 76, 72, 255);
        static readonly Color32 Ivory = new(255, 248, 228, 255);
        internal RectTransform Sheet { get; private set; }
        internal Font Font { get; private set; }
        RectTransform stamp;
        internal bool Replacing;
        float top = 14;

        internal static RectTransform Overlay(Transform parent, string overlayName, Color32 tint)
        {
            var layer = UiKit.Rect(overlayName, parent);
            UiKit.Fill(layer);
            // The sheet fits the safe area. Dim the scenery beyond the cutout and the side gutters too.
            var shade = UiKit.Rect("Backdrop", layer).gameObject.AddComponent<Image>();
            UiKit.Place(shade.rectTransform, -Vector2.one, Vector2.one*2, Vector2.zero, Vector2.zero);
            shade.color = tint;
            shade.raycastTarget = true;
            return layer;
        }

        internal static GuildPostcard Open(Transform parent, Font font, string overlayName, string sheetName)
        {
            var layer = Overlay(parent, overlayName, new Color32(17, 27, 36, 200));
            var card = layer.gameObject.AddComponent<GuildPostcard>();
            card.Font = font;
            var paper = GuildPostcardGraphic.Make(sheetName, layer, GuildPostcardGraphic.Print.Paper);
            var shadow = paper.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1, -6);
            shadow.effectColor = new Color32(8, 16, 24, 102);
            card.Sheet = paper.rectTransform;
            return card;
        }

        internal void Space(float amount) => top += amount;

        internal RectTransform Row(string id, float height, float inset = Margin)
        {
            var row = UiKit.Rect(id, Sheet);
            UiKit.Place(row, Vector2.up, Vector2.one, new Vector2(inset,-top-height), new Vector2(-inset,-top));
            top += height;
            return row;
        }

        internal Text Words(string id, Transform parent, string value, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = true)
        {
            var label = UiKit.Label(id, parent, Font, size, color, anchor, bold ? FontStyle.Bold : FontStyle.Normal);
            UiKit.Fill(label.rectTransform);
            GuildIcons.Set(label,value);
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = size;
            label.resizeTextMinSize = Mathf.Max(16, size - 5);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        internal void Header(Texture texture, string place, string title, Edition edition,
            bool dungeonArt, string placeId = "Region", string titleId = "Result")
        {
            int height = edition switch { Edition.Sweep => 222, Edition.FirstClear => 188, Edition.Route => 156, _ => 204 };
            var header = Banner("ResultBanner", height);
            var mask = UiKit.Panel("Mask", header, GuildTheme.Slate, 5);
            UiKit.Fill(mask.rectTransform);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var art = UiKit.Rect("Destination", mask.transform).gameObject.AddComponent<RawImage>();
            art.texture = texture;
            art.raycastTarget = false;
            UiKit.Fill(art.rectTransform);
            float src = (float)texture.width / texture.height;
            float dst = BannerWidth/height;
            float w = Mathf.Min(1, dst/src), h = Mathf.Min(1, src/dst);
            // The dungeon characters are painted at the right; campaign landmarks sit above the arena.
            art.uvRect = new Rect((1-w)*(dungeonArt?.98f:.5f), (1-h)*(dungeonArt?.52f:.93f), w, h);
            if (edition == Edition.Defeat) art.color = new Color32(200, 211, 219, 255);
            var shade = UiKit.Rect("TitleShade", mask.transform).gameObject.AddComponent<CatalogGradient>();
            shade.postcard = true;
            UiKit.Fill(shade.rectTransform);
            shade.raycastTarget = false;

            bool compact = edition == Edition.Route;
            float address = compact ? 41 : 51;
            var placeText = Words(placeId, header, place, 24, Ivory);
            UiKit.Place(placeText.rectTransform, Vector2.up, Vector2.one, new Vector2(96,-address-16), new Vector2(-26,-address+24));
            var titleText = Words(titleId, header, title, 52, Color.white);
            UiKit.Place(titleText.rectTransform, Vector2.zero, Vector2.right, new Vector2(Margin,13), new Vector2(-76,86));
            var shadow = titleText.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(23,28,36,126);
            shadow.effectDistance = new Vector2(0,-1.5f);
            Color32 stampInk = edition switch
            {
                Edition.Defeat => new(86, 100, 116, 255),
                Edition.FirstClear => new(145, 69, 82, 255),
                Edition.Victory => new(132, 88, 49, 255),
                _ => new(52, 108, 116, 255)
            };
            stamp = GuildPostcardGraphic.Make("GuildPostage", header, GuildPostcardGraphic.Print.Stamp, stampInk).rectTransform;
            float stampHalf = compact ? 23 : 27;
            UiKit.Place(stamp, Vector2.up, Vector2.up, new Vector2(54-stampHalf,-address-stampHalf-3), new Vector2(54+stampHalf,-address+stampHalf+3));
            stamp.localRotation = Quaternion.Euler(0,0,-8);
        }

        internal static string Accent(object value) => $"<color=#116A66>{value}</color>";
        internal static string Goal(object value) => $"<color=#9A491A>{value}</color>";
        internal static string Progress(int current,int target) => $"{Accent(current)} / {Goal(target)}";

        internal void Section(string id, string caption)
        {
            var row = Row(id, 34);
            var label = Words("Label", row, caption, 23, Muted, TextAnchor.MiddleCenter);
            float half = Mathf.Min((Width-2*Margin)*.46f, label.preferredWidth*.5f+13);
            var tint = new Color32(192, 168, 132, 175);
            var left = UiKit.Panel("RuleLeft", row, tint, 0);
            UiKit.Place(left.rectTransform, new Vector2(0,.5f), new Vector2(.5f,.5f), new Vector2(0,-.75f), new Vector2(-half,.75f));
            var right = UiKit.Panel("RuleRight", row, tint, 0);
            UiKit.Place(right.rectTransform, new Vector2(.5f,.5f), new Vector2(1,.5f), new Vector2(half,-.75f), new Vector2(0,.75f));
        }

        internal void TearLine()
        {
            var line = GuildPostcardGraphic.Make("Perforation", Row("Fold", 3, 18), GuildPostcardGraphic.Print.Perforation);
            UiKit.Fill(line.rectTransform);
        }

        internal Button Dismiss(RectTransform row) =>
            Button(row,"CloseButton","닫기",GuildPostcardGraphic.Print.Dismiss);

        internal Button Button(RectTransform row, string id, string caption, bool primary) =>
            Button(row,id,caption,primary ? GuildPostcardGraphic.Print.Primary : GuildPostcardGraphic.Print.Secondary);

        Button Button(RectTransform row,string id,string caption,GuildPostcardGraphic.Print print)
        {
            var face = GuildPostcardGraphic.Make(id, row, print);
            UiKit.Fill(face.rectTransform);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            GuildPress.Bind(button);
            var label = Words("Caption", face.transform, caption, 27,
                print == GuildPostcardGraphic.Print.Primary ? GuildTheme.BrassInk : Ink, TextAnchor.MiddleCenter);
            if(print==GuildPostcardGraphic.Print.Dismiss)GuildTheme.CloseLettering(label);
            UiKit.Place(label.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(10,4), new Vector2(-10,-2));
            label.alignByGeometry = true;
            return button;
        }

        internal Button RewardCoupon(RectTransform row, string caption)
        {
            var face = GuildPostcardGraphic.Make("WatchAdDoubleHaul", row, GuildPostcardGraphic.Print.Coupon);
            UiKit.Place(face.rectTransform,new Vector2(.5f,0),new Vector2(.5f,1),new Vector2(-210,0),new Vector2(210,0));
            face.raycastTarget=true;
            var button=face.gameObject.AddComponent<Button>();
            button.targetGraphic=face;
            GuildPress.Bind(button);
            var label=Words("Caption",face.transform,caption,25,new Color32(44,76,74,255),TextAnchor.MiddleCenter);
            UiKit.Place(label.rectTransform,Vector2.zero,Vector2.one,new Vector2(57,4),new Vector2(-10,-4));
            return button;
        }

        internal void Finish(Button focus, bool impressStamp = false)
        {
            top += Margin;
            Sheet.sizeDelta = new Vector2(Width, top);
            Fit();
            GuildMotion.Open((RectTransform)transform,Sheet,Replacing);
            if (focus && EventSystem.current) EventSystem.current.SetSelectedGameObject(focus.gameObject);
            if(impressStamp && stamp){
                StartCoroutine(ImpressStamp());
                GuildGlint.Scatter(stamp,.19f);
            }
        }

        IEnumerator ImpressStamp()
        {
            const float duration = .24f;
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float lift=1-Mathf.SmoothStep(0,1,t/duration);
                stamp.localRotation=Quaternion.Euler(0,0,-8-6*lift);
                stamp.localScale=Vector3.one*(1+.15f*lift);
                yield return null;
            }
            stamp.localScale=Vector3.one;
            stamp.localRotation=Quaternion.Euler(0,0,-8);
        }

        void OnRectTransformDimensionsChange() => Fit();

        void Fit()
        {
            if (!Sheet || Sheet.sizeDelta.y <= 0) return;
            var size = ((RectTransform)transform).rect.size;
            float scale = Mathf.Clamp(Mathf.Min((size.x-52)/Width,(size.y-40)/Sheet.sizeDelta.y),.01f,1.05f);
            Sheet.localScale = Vector3.one*scale;
        }
    }
}
