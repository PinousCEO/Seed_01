using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class ComicAugmentArt : Image
    {
        public enum Shape { Strip, Title }

        Image selectionEdge,well;
        GuildPostcardGraphic flare;
        public static ComicAugmentArt Add(Transform parent, string objectName, Shape shape)
        {
            var rect=UiKit.Rect(objectName,parent);
            rect.SetAsFirstSibling();
            UiKit.Fill(rect);
            var face=rect.gameObject.AddComponent<ComicAugmentArt>();
            GuildTheme.Surface(face,shape==Shape.Title?GuildTheme.Slate:GuildTheme.Ivory,10);
            face.raycastTarget=false;
            if(shape==Shape.Strip)
            {
                var well=face.well=UiKit.Panel("IllustrationWell",rect,new Color32(221,219,215,255),8);
                UiKit.Place(well.rectTransform,Vector2.zero,new Vector2(.30f,1),new Vector2(8,8),new Vector2(-4,-8));
                face.flare=GuildPostcardGraphic.Make("RewardLight",well.transform,GuildPostcardGraphic.Print.Display);
                UiKit.Fill(face.flare.rectTransform);
                face.selectionEdge=UiKit.Panel("Selection",rect,GuildTheme.Rose,10,3);
                UiKit.Fill(face.selectionEdge.rectTransform);
                face.SetSelection(0);
            }
            return face;
        }

        internal void RewardTint(bool synergy)
        {
            well.color=synergy?new Color32(217,237,228,255):new Color32(220,230,241,255);
            flare.ink=synergy?new Color32(55,150,128,255):new Color32(93,127,182,255);
            flare.SetVerticesDirty();
        }

        internal void MarkChoice(bool locked,bool removing)
        {
            selectionEdge.color=locked?new Color32(245,164,39,255):GuildTheme.Rose;
            SetSelection(locked || removing?1:0);
        }

        public void SetSelection(float amount)
        {
            if(selectionEdge)selectionEdge.canvasRenderer.SetAlpha(Mathf.Clamp01(amount));
        }
    }
}
