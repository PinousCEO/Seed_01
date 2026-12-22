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
            if(overlay || leaving)return;
            PlayJournal.Update(d=>d.rateViews++);
            bool pets=summonPool==2;
            var c=OpenDetail(PoolNames[summonPool]+" 소환 확률","소환 안내",summonFilm.Poster);
            var head=GuildPostcard.Plate(c.Row("RateHeader",68),"Columns",0,0,560,68,GuildPostcard.Night,.5f);
            c.Line(head,"Grade","등급 / 품목",137,0,226,54,24,GuildPostcard.Warm);
            c.Line(head,"Base","기본 확률",337,0,126,54,24,GuildPostcard.Warm,TextAnchor.MiddleRight);
            c.Line(head,"Guaranteed","보장 확률",471,0,132,54,24,GuildPostcard.Warm,TextAnchor.MiddleRight);
            var body=c.Row("Rates",526);
            var view=UiKit.Panel("RateViewport",body,Color.clear,0);
            UiKit.Fill(view.rectTransform);
            view.raycastTarget=true;
            view.gameObject.AddComponent<RectMask2D>();
            var list=UiKit.Rect("RateTable",view.transform);
            list.anchorMin=Vector2.up;list.anchorMax=Vector2.one;
            list.pivot=new Vector2(.5f,1);
            float top=0;
            RectTransform Row(string id,int height,Color color)
            {
                var row=UiKit.Panel(id,list,color,6);
                row.raycastTarget=false;
                GuildPostcard.Pin(row.rectTransform,0,-top-height*.5f,560,height,.5f,1);
                top+=height;
                return row.rectTransform;
            }
            void Values(RectTransform row,int tier,int count)
            {
                c.Line(row,"Base",EquipmentCodex.RatePercent(tier,false,count),337,0,126,50,24,GuildPostcard.Ink,TextAnchor.MiddleRight);
                c.Line(row,"Guaranteed",EquipmentCodex.RatePercent(tier,true,count),471,0,132,50,24,GuildPostcard.Jade,TextAnchor.MiddleRight);
            }
            Color stripe=new Color32(230,219,194,140);
            for(int tier=0;tier<=EquipmentCodex.MaxTier;tier++){
                var row=Row("Grade"+tier,62,tier%2==0?Color.clear:stripe);
                var gem=GuildPostcardGraphic.Make("GradeColor",row,GuildPostcardGraphic.Print.Jewel,EquipmentCodex.TierColors[tier]);
                GuildPostcard.Pin(gem.rectTransform,35,0,28,30);
                c.Line(row,"Name",EquipmentCodex.TierNames[tier],156,0,188,52,26,GuildPostcard.Ink);
                Values(row,tier,1);
            }
            // Each draw selects a grade, then samples uniformly from that grade's live pool.
            for(int tier=EquipmentCodex.MaxTier;tier>=0;tier--){
                var items=pets?null:GuildCollection.ItemPool(summonPool==1,tier);
                var companions=pets?GuildCollection.PetPool(tier):null;
                int count=pets?companions.Length:items.Length;
                top+=10;
                var band=Row("Pool"+tier,56,GuildPostcard.Night);
                var dot=UiKit.Panel("GradeColor",band,EquipmentCodex.TierColors[tier],5);
                GuildPostcard.Pin(dot.rectTransform,35,0,21,21);
                c.Line(band,"Tier",EquipmentCodex.TierNames[tier]+"  ·  "+count+"종",205,0,286,48,24,Cream);
                c.Line(band,"Unit","개별 확률",460,0,154,48,21,GuildPostcard.Warm,TextAnchor.MiddleRight);
                for(int i=0;i<count;i++){
                    var row=Row("Outcome"+tier+"_"+i,70,i%2==0?Color.clear:stripe);
                    var icon=pets?GuildCollection.Portrait(companions[i].id):EquipmentIcon(items[i].id);
                    GuildPostcard.Badge(row,icon,36,0,53);
                    string title=pets?companions[i].name:items[i].name;
                    c.Line(row,"Name",title,181,0,222,60,22,GuildPostcard.Ink);
                    Values(row,tier,count);
                }
            }
            list.sizeDelta=new Vector2(0,top);
            var scroll=view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=view.rectTransform;scroll.content=list;scroll.horizontal=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=46;
            var track=UiKit.Panel("RateTrack",body,new Color32(211,193,160,255),4);
            UiKit.Place(track.rectTransform,Vector2.right,Vector2.one,new Vector2(9,0),new Vector2(17,0));
            var thumb=UiKit.Panel("Thumb",track.transform,GuildPostcard.Jade,4);
            UiKit.Fill(thumb.rectTransform);
            var bar=track.gameObject.AddComponent<Scrollbar>();
            bar.direction=Scrollbar.Direction.BottomToTop;bar.handleRect=thumb.rectTransform;bar.targetGraphic=thumb;
            bar.navigation=new Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
            scroll.verticalScrollbar=bar;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            FinishDetail(c);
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
                // The two singles already appear in Supplies with the same daily stock.
                1=>false,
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
            else if(shopSection==0)
            {
                for(int i=0;i<ExpeditionProfile.Offers.Length;i++){
                    var offer=ExpeditionProfile.Offers[i];
                    var card=Block(p,"MarketStall"+i,0,182-i*144,664,125,Vellum,12);
                    if(receipt==null)GuildMotion.Row(card.rectTransform,i,PageDelay);
                    Exhibit(card.transform,"Merchandise",WatermillArt.Get(i switch {0=>"GuildUI/ShopKey",1=>"GuildUI/ShopPouch",_=>"GuildUI/ShopChest"}),-263,0,87);
                    Block(card.transform,"Rule",-204,0,1,64,GuildTheme.Rule);
                    Caption(card.transform,offer.name,-182,17,331,31,Ink);
                    Caption(card.transform,OfferContents(offer)+"  ·  오늘 "+profile.ExchangeLeft(i)+"회 남음",-182,-27,328,22,GuildTheme.SecondaryInk);
                    BuyButton(card.transform,i,237,0,166);
                }
                if(receipt==null)Caption(p,"보급 상점의 교환 횟수는 매일 자정에 초기화됩니다.",-316,-232,632,22,FinePrint,TextAnchor.MiddleCenter);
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
