using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly Color Midnight = new Color32(23,38,53,255), Denim = new Color32(38,59,74,255),
            Vellum = new Color32(249,232,191,255), Letter = new Color32(237,241,233,255),
            FinePrint = new Color32(178,201,201,255), BrassLine = new Color32(185,147,89,255);
        static readonly string[] CoverArt = { "Forge", "Jewels", "Companions", "Provisions" };
        static readonly Color[] PoolAccents = { new Color32(255,176,107,255), new Color32(128,229,214,255),new Color32(236,196,255,255) };

        int shopSection;

        static Image Block(Transform parent,string name,float x,float y,float width,float height,Color color,int radius=0)
        {
            var shape=radius>0 ? UiKit.Panel(name,parent,color,radius) : UiKit.Rect(name,parent).gameObject.AddComponent<Image>();
            shape.color=color;shape.raycastTarget=false;
            Anchor(shape.rectTransform,Middle,new Vector2(x,y),new Vector2(width,height));
            return shape;
        }
        Text Caption(Transform p,string value,float left,float y,float width,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var label=Text(p,value,size,color,new Vector2(left+width*.5f,y),align,width);
            label.rectTransform.sizeDelta=new Vector2(width,size*1.65f);
            label.resizeTextForBestFit=true;label.resizeTextMinSize=Mathf.Max(13,size-4);label.resizeTextMaxSize=size;
            return label;
        }
        RectTransform CatalogPage(string name,string title,string wallet)
        {
            var mat=Block(pages,name,0,0,720,956,Midnight);UiKit.Fill(mat.rectTransform);
            var artboard=UiKit.Rect("Layout",mat.transform);Anchor(artboard,Middle,Vector2.zero,new Vector2(720,956));
            Caption(artboard,title,-319,434,410,43,Letter);
            Caption(artboard,wallet,80,428,239,22,Vellum,TextAnchor.MiddleRight);
            Block(artboard,"HeaderRule",0,391,640,2,BrassLine);
            return artboard;
        }
        void CatalogTab(Transform parent,string name,string title,string resource,int index,int count,bool selected,UnityEngine.Events.UnityAction action)
        {
            float width=644f/count,x=(index-(count-1)*.5f)*width;
            var plate=Block(parent,name,x,338,width-7,69,selected?Denim:Midnight,9);
            if(resource!=null)Exhibit(plate.transform,"Emblem",WatermillArt.Get(resource),-47,1,42);
            Caption(plate.transform,title,resource!=null?-21:-width/2,1,resource!=null?98:width,25,selected?Vellum:FinePrint,resource!=null?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter);
            if(selected)Block(plate.transform,"Underline",0,-31,width-12,3,Vellum);
            Click(plate,action);
        }
        Image PaintedCover(Transform parent,int art,string overline,string heading)
        {
            var frame=Block(parent,"IllustratedBanner",0,111,658,330,BrassLine,0);
            var cover=Picture("KeyArt",frame.transform,"Atelier/"+CoverArt[art]);
            UiKit.Fill(cover.rectTransform,2);
            // A full-width scrim leaves the illustrated subjects visible to the right.
            var shade=UiKit.Rect("TitleShade",cover.transform).gameObject.AddComponent<CatalogGradient>();
            UiKit.Fill(shade.rectTransform);shade.raycastTarget=false;
            Caption(cover.transform,overline,-303,5,247,20,art<3?PoolAccents[art]:Vellum);
            var title=Caption(cover.transform,heading,-305,-45,335,44,Color.white);WatermillArt.Lettering(title);
            return cover;
        }
        void OpenSummonDetails()
        {
            var p=PlazaDialog(PoolNames[summonPool]+" 소환 확률",600);if(!p)return;
            Caption(p,"등급",-200,171,150,21,Cream);
            Caption(p,"기본 확률",-20,171,122,20,Cream,TextAnchor.MiddleRight);
            Caption(p,"보장 칸",108,171,99,20,Cream,TextAnchor.MiddleRight);
            for(int i=0;i<5;i++){
                float y=117-i*47;
                Caption(p,EquipmentCodex.TierNames[i],-194,y,158,23,EquipmentCodex.TierColors[i]);
                Caption(p,EquipmentCodex.RatePercent(i,false),-26,y,128,22,Letter,TextAnchor.MiddleRight);
                Caption(p,EquipmentCodex.RatePercent(i,true),108,y,99,22,Letter,TextAnchor.MiddleRight);
            }
            Caption(p,"첫 9회에 희귀 이상이 없으면 10번째에 보장 확률 적용",-240,-124,480,17,Cream,TextAnchor.MiddleCenter);
            Caption(p,"보너스 1회는 기본 확률 적용",-240,-150,480,17,Cream,TextAnchor.MiddleCenter);
            Caption(p,summonPool==2?"중복 펫은 등급에 따라 각인석 1~5개로 교환":"같은 품목·등급 3개로 합성 가능",-217,-181,434,17,FinePrint,TextAnchor.MiddleCenter);
        }
        void Shop()
        {
            var p=CatalogPage("SupplyCounter","조합 상점","보유 은화  "+profile.Gold.ToString("N0"));
            CatalogTab(p,"ShopFeatured","추천 보급",null,0,3,shopSection==0,()=>{shopSection=0;Refresh();});
            CatalogTab(p,"ShopSingles","단품 교환",null,1,3,shopSection==1,()=>{shopSection=1;Refresh();});
            CatalogTab(p,"ShopFree","무료 보급",null,2,3,shopSection==2,()=>{shopSection=2;Refresh();});
            if(shopSection==0){
                var offer=ExpeditionProfile.Offers[2];
                PaintedCover(p,3,"조합 추천",offer.name);
                Caption(p,"상자 구성",-314,-102,290,27,Letter);
                for(int i=0;i<2;i++){
                    var card=Block(p,"BundleItem"+i,(i==0?-1:1)*158,-202,302,119,Denim,12);
                    Exhibit(card.transform,"Item",WatermillArt.Get(i==0?"key":"stone"),-93,0,76);
                    Caption(card.transform,i==0?"황동 열쇠":"각인석",-42,17,179,23,Letter);
                    Caption(card.transform,(i==0?offer.keys:offer.stones)+"개",-42,-21,170,22,Vellum);
                }
                Caption(p,"단품 구매보다 은화 20 절약",-310,-350,316,21,FinePrint);
                BuyButton(p,2,173,-348,278);
            }else if(shopSection==2){
                // Free supplies for watching a rewarded ad, a few times a day.
                for(int i=0;i<2;i++){
                    var placement=i==0?AdPlacement.ShopSilver:AdPlacement.ShopSeals;
                    int silver=i==0?RewardedAds.ShopSilverAmount:0,stones=i==0?0:RewardedAds.ShopSealsAmount;
                    string contents=i==0?"은화 "+silver+"개":"각인석 "+stones+"개";
                    var card=Block(p,"FreeSupply"+i,0,165-i*201,648,174,Denim,13);
                    Exhibit(card.transform,"Merchandise",WatermillArt.Get(i==0?"silver":"stone"),-237,0,117);
                    Caption(card.transform,i==0?"은화 보급":"각인석 보급",-145,29,278,30,Letter);
                    Caption(card.transform,contents+"  ·  "+RewardedAds.Status(placement),-145,-24,300,20,FinePrint);
                    bool open=RewardedAds.Available(placement);
                    var watch=Block(card.transform,"WatchAd"+i,210,0,185,69,open?Vellum:Denim,12);
                    Caption(watch.transform,"광고 보기",-92,0,184,24,open?Midnight:FinePrint,TextAnchor.MiddleCenter);
                    Click(watch,()=>RewardedAds.Show(placement,()=>{
                        profile.GrantAdBonus(silver,stones,0);
                        GameSfx.Play("Interface/purchase", .68f, priority: 139);
                        receipt=contents+" 획득";Refresh();
                    }), tap: false).interactable=open;
                }
                Caption(p,"광고를 끝까지 보면 표시된 보급을 받습니다  ·  매일 자정에 횟수 초기화",-316,-260,632,18,FinePrint,TextAnchor.MiddleCenter);
            }else{
                for(int i=0;i<2;i++){
                    var offer=ExpeditionProfile.Offers[i];
                    var card=Block(p,"MarketStall"+i,0,165-i*201,648,174,Denim,13);
                    Exhibit(card.transform,"Merchandise",WatermillArt.Get(offer.icon),-237,0,117);
                    Caption(card.transform,offer.name,-145,29,278,30,Letter);
                    Caption(card.transform,offer.Contents,-145,-24,261,22,FinePrint);
                    BuyButton(card.transform,i,210,0,185);
                }
            }
            if(receipt!=null)Caption(p,receipt,-316,-433,632,23,Vellum,TextAnchor.MiddleCenter);
        }
    }
}
