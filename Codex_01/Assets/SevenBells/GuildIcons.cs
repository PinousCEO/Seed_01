using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    // Single-line costs, exchanges and rewards. Only explicit UI tokens become artwork.
    // The label supplies alignment and style; one measured row keeps each icon with its amount.
    internal sealed class GuildIcons : UIBehaviour
    {
        internal const string Wood="[[Wood]]", Stone="[[Stone]]", Crystal="[[Crystal]]";
        internal const string Gold="[[Gold]]", Stones="[[Stones]]", Keys="[[Keys]]", Star="[[Star]]",
            Clock="[[Clock]]", Speed="[[Speed]]", Arrow="[[TradeArrow]]";
        internal const string LowGold="[[LowGold]]", LowStones="[[LowStones]]", LowKeys="[[LowKeys]]";
        internal static string StoneCost(int cost,int balance)=>$"{(balance<cost?LowStones:Stones)} {cost:N0}";
        internal static string GoldCost(int cost,int balance)=>$"{(balance<cost?LowGold:Gold)} {cost:N0}";
        internal static bool IsShortage(string text)=>text.StartsWith(LowGold,StringComparison.Ordinal)
            || text.StartsWith(LowStones,StringComparison.Ordinal) || text.StartsWith(LowKeys,StringComparison.Ordinal);
        internal static readonly Color32 ShortInk=new(178,38,39,255), ShortLight=new(255,162,139,255);
        internal static void MarkShort(RectTransform icon,float side)
        {
            if(icon.TryGetComponent<Image>(out var image))image.color=new Color32(255,117,109,255);
            var alert=GuildPostcardGraphic.Make("Shortage",icon,GuildPostcardGraphic.Print.Shortage);
            GuildPostcard.Pin(alert.rectTransform,side*.8f,-side*.21f,side*.56f,side*.56f);
            GuildMotion.Enter(alert.rectTransform,Vector2.up*3,.45f,.13f,.26f,true);
        }

        RectTransform row;
        float width,height;
        internal static void Set(Text label,string value)
        {
            if(label.TryGetComponent<GuildIcons>(out var line) && line.row){
                line.row.gameObject.SetActive(false);
                Destroy(line.row.gameObject);
                line.row=null;
            }
            if(string.IsNullOrEmpty(value) || !value.Contains("[[")){
                label.text=value;
                return;
            }
            label.text="";
            if(!line)line=label.gameObject.AddComponent<GuildIcons>();
            line.Build(label,value);
        }

        void Build(Text label,string value)
        {
            int size=label.fontSize;
            height=Mathf.Ceil(size*1.46f);
            width=0;
            row=UiKit.Rect("Amounts",label.transform);
            float alignment=(int)label.alignment%3*.5f;
            row.anchorMin=row.anchorMax=row.pivot=new Vector2(alignment,.5f);
            row.anchoredPosition=Vector2.zero;
            void Add(RectTransform item,float w,float h){
                if(width>0)width+=Mathf.Round(size*.25f);
                GuildPostcard.Pin(item,width+w*.5f,0,w,h);
                width+=w;
            }
            Color textColor=label.color;
            void Words(string words){
                words=words.Trim();
                if(words.Length==0)return;
                var t=UiKit.Label("Value",row,label.font,size,textColor,TextAnchor.MiddleCenter,FontStyle.Normal);
                t.fontStyle=label.fontStyle;
                t.horizontalOverflow=HorizontalWrapMode.Overflow;
                t.verticalOverflow=VerticalWrapMode.Overflow;
                t.text=words;
                Add(t.rectTransform,Mathf.Ceil(t.preferredWidth)+2,height);
            }
            bool exchange=value.Contains(Arrow) && value.Contains(Gold) && value.Contains(Stones);
            int start=0;
            while(start<value.Length){
                int i=value.IndexOf("[[",start,StringComparison.Ordinal);
                if(i<0){Words(value.Substring(start));break;}
                Words(value.Substring(start,i-start));
                int end=value.IndexOf("]]",i+2,StringComparison.Ordinal);
                if(end<0){Words(value.Substring(i));break;}
                string name=value.Substring(i+2,end-i-2);
                start=end+2;
                // The warning belongs only to this price. The next icon may be a reward.
                bool low=name is "LowGold" or "LowStones" or "LowKeys";
                textColor=label.color;
                if(low){
                    name=name.Substring(3);
                    textColor=label.color.grayscale>.65f?ShortLight:ShortInk;
                }
                if(name=="TradeArrow"){
                    var arrow=GuildPostcardGraphic.Make(name,row,GuildPostcardGraphic.Print.TradeArrow);
                    Add(arrow.rectTransform,height*1.48f,height*.88f);
                    if(!IsShortage(value))GuildMotion.Point(arrow.rectTransform,exchange?.27f:.16f);
                }else if(name=="Clock"){
                    var decor=PlazaVillage.Decor;
                    if(!decor){Words("시간");continue;}
                    var glass=PlazaVillage.Part(row,name,decor,PlazaVillage.Hourglass);
                    Add(glass.rectTransform,height*glass.uvRect.width/glass.uvRect.height,height);
                }else if(name is "Wood" or "Stone" or "Crystal" or "Speed"){
                    var kind=name switch {
                        "Wood"=>GuildPostcard.Supply.Wood, "Stone"=>GuildPostcard.Supply.Stone,
                        "Crystal"=>GuildPostcard.Supply.Star, _=>GuildPostcard.Supply.Speed
                    };
                    Add(GuildPostcard.Goods(row,kind,0,0,height),height,height);
                }else{
                    var sprite=name switch {
                        "Gold"=>WatermillArt.Get("GuildUI/CoinStack"),
                        "Stones"=>WatermillArt.Get("GuildUI/SealStones"),
                        "Keys"=>WatermillArt.Get("GuildUI/ShopKey"),
                        "Star"=>WatermillArt.Rune(5),
                        _=>null
                    };
                    if(!sprite){
                        Words(name switch { "Gold"=>"금화","Stones"=>"각인석","Keys"=>"열쇠","Star"=>"별",_=>value.Substring(i,start-i) });
                        continue;
                    }
                    var badge=GuildPostcard.Badge(row,sprite,0,0,height,0,name);
                    Add(badge.rectTransform,height,height);
                    if(low)MarkShort(badge.rectTransform,height);
                    else if(exchange)GuildMotion.Pulse(badge.rectTransform,.12f,name=="Gold"?.12f:.46f,.31f);
                }
            }
            row.sizeDelta=new Vector2(width,height);
            Fit();
        }

        protected override void OnRectTransformDimensionsChange()=>Fit();
        void Fit()
        {
            if(!row || width<=0)return;
            var box=((RectTransform)transform).rect;
            row.localScale=Vector3.one*Mathf.Clamp01(Mathf.Min(box.width/width,box.height/height));
        }
    }
}
