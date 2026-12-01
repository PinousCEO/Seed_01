using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        sealed class Readout
        {
            public Foe target;
            public RectTransform root;
            public Text number,detail;
            public CanvasGroup opacity;
            public Vector3 world;
            public int turn,loss,blocked,hits;
            public float age;
        }
        readonly List<Readout> readouts=new List<Readout>();
        RectTransform readoutLayer;

        void ClearReadouts(){
            foreach(var item in readouts){item.target=null;item.root.gameObject.SetActive(false);}
        }
        Readout NewReadout(){
            if(!readoutLayer){
                readoutLayer=(RectTransform)new GameObject("DamageReadouts",typeof(RectTransform)).transform;
                readoutLayer.SetParent(viewport.transform,false);
                readoutLayer.anchorMin=Vector2.zero;readoutLayer.anchorMax=Vector2.one;
                readoutLayer.offsetMin=readoutLayer.offsetMax=Vector2.zero;
            }
            var root=(RectTransform)new GameObject("Hit",typeof(RectTransform),typeof(CanvasGroup)).transform;
            root.SetParent(readoutLayer,false);var opacity=root.GetComponent<CanvasGroup>();
            opacity.blocksRaycasts=false;opacity.interactable=false;
            Text Label(string name,int size,int y){
                var obj=new GameObject(name,typeof(RectTransform),typeof(Text),typeof(Outline));
                var label=obj.GetComponent<Text>();var rect=label.rectTransform;rect.SetParent(root,false);
                rect.anchorMin=new Vector2(0,.5f);rect.anchorMax=new Vector2(1,.5f);
                rect.sizeDelta=new Vector2(0,size*1.8f);rect.anchoredPosition=Vector2.up*y;
                label.font=UiKit.SemiBold;label.fontSize=size;
                label.alignment=TextAnchor.MiddleCenter;label.horizontalOverflow=HorizontalWrapMode.Overflow;
                label.verticalOverflow=VerticalWrapMode.Overflow;label.raycastTarget=false;
                var outline=obj.GetComponent<Outline>();outline.effectColor=new Color32(32,22,37,252);outline.effectDistance=new Vector2(size>=24?2:1,-1.5f);
                return label;
            }
            var r=new Readout{root=root,opacity=opacity,number=Label("HealthDamage",30,5),detail=Label("HitDetail",15,-16)};
            readouts.Add(r);return r;
        }
        void ShowDamage(Foe foe,int color,Actor actor){
            var r=readouts.Find(item=>item.target==foe && item.turn==observed.turn);
            if(r==null){
                r=readouts.Find(item=>item.target==null)??NewReadout();
                r.target=foe;r.turn=observed.turn;r.loss=r.blocked=r.hits=0;
            }
            r.root.gameObject.SetActive(true);readoutLayer.SetAsLastSibling();
            r.age=0;r.hits++;r.loss+=foe.lastHpLoss;r.blocked+=foe.lastAbsorbed;
            r.world=actor!=null?actor.root.position:CellPoint(foe.Cell);
            r.number.text=r.loss>0?"−"+r.loss:r.blocked>0?"방어":"0";
            r.number.color=r.loss==0?new Color32(185,224,247,255):color==RaidCodex.Weakness(foe.species)?new Color32(255,220,117,255):Color.white;
            r.detail.text=r.hits>1?r.hits+"타":"";
            if(r.blocked>0)r.detail.text+=(r.hits>1?" · ":"")+"방어도 "+r.blocked;
            r.detail.color=new Color32(255,234,195,255);
            PositionReadout(r);
        }
        void PositionReadout(Readout r){
            var view=viewport.rectTransform;var bounds=view.rect;
            var projected=lens.WorldToViewportPoint(r.world);
            Vector2 center=Rect.NormalizedToPoint(bounds,(Vector2)projected);
            float pitch=(lens.WorldToViewportPoint(CellPoint(1)).x-lens.WorldToViewportPoint(CellPoint(0)).x)*bounds.width;
            float width=Mathf.Clamp(pitch*.91f,45,108);
            r.root.sizeDelta=new Vector2(width,42);
            float scale=Mathf.Clamp(pitch/88,.66f,1.1f)*(1+.12f*Mathf.Clamp01(1-r.age/.13f));
            r.root.localScale=Vector3.one*scale;
            float y=center.y+pitch*(.26f+.19f*Mathf.Min(1,r.age/.64f));
            float top=bounds.yMax-game.hud.HeaderDepth-21*scale;
            if(center.y+pitch*.45f>top)y=center.y-pitch*(.43f+.06f*Mathf.Min(1,r.age/.64f));
            r.root.anchoredPosition=new Vector2(Mathf.Clamp(center.x+pitch*.09f,bounds.xMin+width/2,bounds.xMax-width/2),
                Mathf.Clamp(y,bounds.yMin+23*scale,top));
            r.opacity.alpha=1-Mathf.InverseLerp(.62f,.94f,r.age);
        }
        void TickReadouts(float delta){
            foreach(var r in readouts){
                if(r.target==null)continue;
                r.age+=delta;
                if(r.age>=.94f){r.target=null;r.root.gameObject.SetActive(false);continue;}
                if(actors.TryGetValue(r.target,out var actor))r.world=actor.root.position;
                PositionReadout(r);
            }
        }
    }
}
