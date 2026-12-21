using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly Color Midnight = GuildTheme.Slate, Denim = GuildTheme.Tile, Vellum = GuildTheme.Ivory,
            Letter = GuildTheme.White, FinePrint = GuildTheme.Muted;

        int shopSection;
        static readonly (string name, string label)[] ShopTabs = {
            ("ShopFeatured", "보급 상점"), ("ShopSingles", "단품 교환"), ("ShopFree", "무료 보급"), ("GuildMerch","조합 상품"),
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ("ShopPreview", "미리보기"),
#endif
        };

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
        RectTransform ShopLayout()
        {
            var mat=UiKit.Panel("SupplyCounter",pages,GuildTheme.Slate,0);
            UiKit.Fill(mat.rectTransform);
            var art=UiKit.Rect("MarketView",mat.transform);
            UiKit.Place(art,new Vector2(0,.67f),Vector2.one,Vector2.zero,Vector2.zero);
            GuildTheme.Art("Market",art,"Market");
            var layout=UiKit.Rect("Layout",mat.transform);
            layout.anchorMin=new Vector2(.5f,.67f);layout.anchorMax=layout.anchorMin;
            layout.pivot=new Vector2(.5f,1);
            layout.sizeDelta=new Vector2(720,700);layout.anchoredPosition=Vector2.zero;
            return layout;
        }

        void ShopTab(RectTransform parent,int index,int position,int count)
        {
            bool selected=shopSection==index;
            var tile=UiKit.Panel(ShopTabs[index].name,parent,Color.clear,0);
            UiKit.Place(tile.rectTransform,new Vector2((float)position/count,1),new Vector2((position+1f)/count,1),new Vector2(6,-76),new Vector2(-6,-2));
            var label=UiKit.Label("Label",tile.transform,font,23,selected?GuildTheme.Amber:FinePrint,TextAnchor.MiddleCenter);
            UiKit.Fill(label.rectTransform);label.text=ShopTabs[index].label;
            if(selected){
                var badge=GuildTheme.Inlay(tile.transform,GuildPostcardGraphic.Print.Selected,6);
                if(receipt==null)GuildMotion.Enter(badge.rectTransform,Vector2.zero,.83f,PageDelay,.2f,true);
            }
            Click(tile,()=>{receipt=null;shopSection=index;Refresh();});
        }

        void OpenSummonDetails()
        {
            var page=PlazaDialog(PoolNames[summonPool]+" 소환 확률",624,summonFilm.Poster);
            if(!page)return;
            var table=UiKit.Rect("RateTable",page);
            FromTop(table,32,32,94,250);
            void Rate(string id,string copy,float left,float right,float y,int size,TextAnchor align)
            {
                var label=UiKit.Label(id,table,font,size,Cream,align);
                FromTop(label.rectTransform,left,right,y,39);
                label.text=copy;
            }
            Rate("Grade","등급",0,280,0,21,TextAnchor.MiddleLeft);
            Rate("Base","기본 확률",163,110,0,21,TextAnchor.MiddleRight);
            Rate("Guaranteed","보장 칸",336,0,0,21,TextAnchor.MiddleRight);
            for(int i=0;i<EquipmentCodex.TierNames.Length;i++)
            {
                float y=41+i*42;
                var swatch=UiKit.Panel("GradeColor"+i,table,EquipmentCodex.TierColors[i],4);
                UiKit.Place(swatch.rectTransform,TopLeft,TopLeft,new Vector2(1,-y-26),new Vector2(14,-y-13));
                Rate("Name"+i,EquipmentCodex.TierNames[i],25,280,y,23,TextAnchor.MiddleLeft);
                Rate("Base"+i,EquipmentCodex.RatePercent(i,false),163,110,y,23,TextAnchor.MiddleRight);
                Rate("Guaranteed"+i,EquipmentCodex.RatePercent(i,true),336,0,y,23,TextAnchor.MiddleRight);
            }
            var rule=UiKit.Panel("RateRule",page,new Color32(124,143,140,255),0);
            FromTop(rule.rectTransform,32,32,347,2);
            void Note(string id,string copy,float top,float height)
            {
                var label=UiKit.Label(id,page,font,20,FinePrint,TextAnchor.MiddleLeft,FontStyle.Normal);
                FromTop(label.rectTransform,32,32,top,height);
                label.resizeTextForBestFit=true;label.resizeTextMinSize=17;label.resizeTextMaxSize=20;
                GuildIcons.Set(label,copy);
            }
            const int draws=ExpeditionProfile.BundleDraws,paid=ExpeditionProfile.BundleKeys;
            Note("GuaranteeRule",$"{draws}회 묶음에서 첫 {paid-1}회에 희귀 이상이 없으면\n{paid}번째에 보장 확률을 적용해요.",355,64);
            Note("BonusRule","단일 소환과 보너스 1회는 기본 확률을 적용해요.",421,32);
            Note("DuplicateRule",summonPool==2?$"중복 펫은 등급에 따라 {GuildIcons.Stones} 1~5개로 교환":"같은 품목·등급 3개로 합성 가능",457,46);
        }
        static string OfferContents(ExpeditionProfile.Offer offer)
        {
            string keys=offer.keys>0?$"{GuildIcons.Keys} {offer.keys:N0}":"";
            string stones=offer.stones>0?$"{GuildIcons.Stones} {offer.stones:N0}":"";
            return offer.keys>0 && offer.stones>0?keys+" · "+stones:keys+stones;
        }

        void Shop()
        {
            var p=ShopLayout();
            // Keep shortcut IDs stable when a disabled section is omitted.
            bool offers=profile.HasAccess(JourneyFeature.Summon);
            bool Visible(int section)=>section switch {
                2=>offers && (RewardedAds.Cap(AdPlacement.ShopSilver)>0 || RewardedAds.Cap(AdPlacement.ShopSeals)>0),
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                4=>offers || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-shopPreview")>=0,
#endif
                _=>true
            };
            var sections=Enumerable.Range(0,ShopTabs.Length).Where(Visible).ToArray();
            if(!sections.Contains(shopSection))shopSection=0;
            for(int i=0;i<sections.Length;i++)ShopTab(p,sections[i],i,sections.Length);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(shopSection==4){ShowProductPreview(p);return;}
#endif
            lastDungeonDay=System.DateTime.Today;
            if(shopSection==3)GuildMarket(p);
            else if(shopSection==0 || shopSection==1)
            {
                int count=shopSection==0?ExpeditionProfile.Offers.Length:2;
                for(int i=0;i<count;i++){
                    var offer=ExpeditionProfile.Offers[i];
                    var card=Block(p,"MarketStall"+i,0,182-i*144,664,125,Vellum,12);
                    if(receipt==null)GuildMotion.Row(card.rectTransform,i,PageDelay);
                    Exhibit(card.transform,"Merchandise",WatermillArt.Get(i switch {0=>"GuildUI/ShopKey",1=>"GuildUI/ShopPouch",_=>"GuildUI/ShopChest"}),-263,0,87);
                    Block(card.transform,"Rule",-204,0,1,64,GuildTheme.Rule);
                    Caption(card.transform,offer.name,-182,17,331,31,Ink);
                    Caption(card.transform,OfferContents(offer)+"  ·  오늘 "+profile.ExchangeLeft(i)+"회",-182,-27,328,21,GuildTheme.SecondaryInk);
                    BuyButton(card.transform,i,237,0,166);
                }
            }else if(shopSection==2){
                // Free supplies for watching a rewarded ad, a few times a day.
                int row=0;
                for(int i=0;i<2;i++){
                    var placement=i==0?AdPlacement.ShopSilver:AdPlacement.ShopSeals;
                    if(RewardedAds.Cap(placement)==0)continue;
                    int silver=i==0?RewardedAds.ShopSilverAmount:0,stones=i==0?0:RewardedAds.ShopSealsAmount;
                    string contents=i==0?$"{GuildIcons.Gold} {silver:N0}":$"{GuildIcons.Stones} {stones:N0}";
                    var card=Block(p,"FreeSupply"+i,0,165-row++*201,648,174,Denim,13);
                    Exhibit(card.transform,"Merchandise",WatermillArt.Get(i==0?"GuildUI/CoinStack":"GuildUI/SealStones"),-237,0,117);
                    if(receipt==null)GuildMotion.Row(card.rectTransform,i,PageDelay);
                    bool exhausted=RewardedAds.Remaining(placement)==0;
                    string status=exhausted?RewardedAds.TodayLabel(placement):RewardedAds.Status(placement);
                    Caption(card.transform,i==0?"금화 보급":"각인석 보급",-150,29,252,30,Letter);
                    Caption(card.transform,contents+"  ·  "+status,-150,-24,252,20,FinePrint);
                    bool open=RewardedAds.Available(placement);
                    var watch=Block(card.transform,"WatchAd"+i,210,0,185,69,open?Color.clear:Denim,12);
                    Caption(watch.transform,exhausted?"오늘 완료":RewardedAds.AdFree?"바로 받기":"광고 보기",-92,0,184,24,open?GuildTheme.BrassInk:FinePrint,TextAnchor.MiddleCenter);
                    var claim=Click(watch,()=>RewardedAds.Show(placement,()=>{
                        profile.GrantAdBonus(silver,stones,0);
                        GameSfx.Play("Interface/purchase", .68f, priority: 139);
                        receipt=contents+" 획득";Refresh();
                    }), tap: false);
                    if(open)claim.targetGraphic=GuildTheme.Inlay(watch.transform,GuildPostcardGraphic.Print.Primary);
                    claim.interactable=open;
                }
                Caption(p,RewardedAds.AdFree?"광고 없이 보급을 받아요  ·  매일 자정에 횟수 초기화":"광고를 끝까지 보면 표시된 보급을 받습니다  ·  매일 자정에 횟수 초기화",-316,-220,632,18,FinePrint,TextAnchor.MiddleCenter);
            }
            if(receipt!=null){
                var note=Caption(p,receipt,-316,-265,632,23,GuildTheme.Amber,TextAnchor.MiddleCenter);
                GuildMotion.Enter(note.rectTransform,Vector2.down*16,.94f,0,.27f,true);
            }
        }
    }
}
