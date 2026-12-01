using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class SkillCallout : MonoBehaviour
    {
        RectTransform board, root, banner;
        Image medal, item, flying, accent;
        Text ownerLabel, title, detail;
        CanvasGroup group;
        Vector3 from;
        public static SkillCallout Create(RectTransform board, Font font)
        {
            var root=UiKit.Rect("EquipmentSkillCallout",board.parent);
            var c=root.gameObject.AddComponent<SkillCallout>();
            c.board=board;c.root=root;c.Build(font);
            return c;
        }

        void Build(Font font)
        {
            group=gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            var plate=UiKit.Panel("SkillBanner",root,Color.white);
            plate.sprite=WatermillArt.Get("pennant");plate.type=Image.Type.Simple;banner=plate.rectTransform;
            banner.anchorMin=banner.anchorMax=new Vector2(.5f,1);banner.pivot=new Vector2(.5f,1);
            banner.sizeDelta=new Vector2(538,104);
            accent=UiKit.Panel("ElementBand",banner,Color.white,3);
            UiKit.Place(accent.rectTransform,new Vector2(.22f,0),new Vector2(.80f,0),new Vector2(0,12),new Vector2(0,14));
            medal=UiKit.Panel("GearMedal",banner,Color.white,42);var m=medal.rectTransform;
            m.anchorMin=m.anchorMax=new Vector2(0,.5f);m.anchoredPosition=new Vector2(74,0);m.sizeDelta=new Vector2(78,78);
            var well=UiKit.Panel("MedalInset",m,WatermillArt.Lagoon,36);UiKit.Fill(well.rectTransform,4);
            item=UiKit.Rect("GearImage",well.transform).gameObject.AddComponent<Image>();UiKit.Fill(item.rectTransform,5);item.preserveAspect=true;
            ownerLabel=UiKit.Label("Gear",banner,font,16,WatermillArt.Gold);title=UiKit.Label("SkillName",banner,font,30,WatermillArt.Cream);
            detail=UiKit.Label("Effect",banner,font,17,Color.white);
            UiKit.Place(ownerLabel.rectTransform,Vector2.zero,Vector2.one,new Vector2(125,64),new Vector2(-32,-11));
            UiKit.Place(title.rectTransform,Vector2.zero,Vector2.one,new Vector2(125,30),new Vector2(-32,-27));
            UiKit.Place(detail.rectTransform,Vector2.zero,Vector2.one,new Vector2(125,15),new Vector2(-32,-62));
            flying=UiKit.Rect("FlyingEquipment",root).gameObject.AddComponent<Image>();flying.preserveAspect=true;
            flying.rectTransform.sizeDelta=Vector2.one*80;
            foreach(var g in GetComponentsInChildren<Graphic>())g.raycastTarget=false;
            gameObject.SetActive(false);
        }
        public void Show(RectTransform source,Sprite sprite,string owner,string skill,string effect,Color element,Color rarity)
        {
            root.anchorMin=board.anchorMin;root.anchorMax=board.anchorMax;root.pivot=board.pivot;
            root.sizeDelta=board.sizeDelta;root.anchoredPosition=board.anchoredPosition;root.localScale=board.localScale;
            gameObject.SetActive(true);transform.SetAsLastSibling();from=root.InverseTransformPoint(source.position);
            item.sprite=flying.sprite=sprite;ownerLabel.text=owner;title.text=skill;detail.text=effect;medal.color=rarity;accent.color=element;
            Pose(0);
        }
        public void Pose(float t)
        {
            float enter=1-Mathf.Pow(1-Mathf.Clamp01(t/.18f),3);
            float exit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.76f,1,t));
            banner.anchoredPosition=new Vector2((1-enter)*48+exit*52,-5);
            group.alpha=Mathf.Clamp01(.35f+t*8)*(1-exit);
            float travel=Mathf.Clamp01(t/.32f), ease=travel*travel*(3-2*travel);
            flying.enabled=travel<1;item.enabled=travel>=.85f;
            var end=root.InverseTransformPoint(item.rectTransform.position);
            flying.rectTransform.localPosition=Vector3.Lerp(from,end,ease)+Vector3.up*(58*Mathf.Sin(travel*Mathf.PI));
            flying.rectTransform.localScale=Vector3.one*(.68f+.42f*Mathf.Sin(travel*Mathf.PI));
            flying.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(travel*Mathf.PI)*-16);
        }
        public void Hide()=>gameObject.SetActive(false);
    }
}
