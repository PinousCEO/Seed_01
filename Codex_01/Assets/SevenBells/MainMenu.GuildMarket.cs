using System;
using UnityEngine;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static string GoodsDetail(int id) => id==2?"광장 색상 · 영구 소장":OfferContents(ExpeditionProfile.GuildGoods[id]);
        static string Term(int id) => id==1?"매주 월요일 갱신":"최초 한 번";
        void GuildMarket(RectTransform p)
        {
            var now=DateTime.Today;
            for(int i=0;i<ExpeditionProfile.GuildGoods.Length;i++){
                int id=i;
                var item=ExpeditionProfile.GuildGoods[i];
                bool owned=profile.HasGoods(i,now),enough=profile.Gold>=item.silver;
                var row=Block(p,"Goods"+i,0,182-i*155,664,142,Vellum,13);
                if(i==2){
                    var stamp=GuildPostcardGraphic.Make("Thread",row.transform,GuildPostcardGraphic.Print.Stamp,Threads[ExpeditionProfile.Apricot]);
                    Anchor(stamp.rectTransform,Middle,new Vector2(-265,0),new Vector2(75,87));
                }else Exhibit(row.transform,"Package",WatermillArt.Get("GuildUI/"+item.icon),-265,0,89);
                Block(row.transform,"Rule",-204,0,1,78,GuildTheme.Rule);
                Caption(row.transform,item.name,-180,24,306,29,Ink);
                Caption(row.transform,GoodsDetail(i),-180,-23,306,21,GuildTheme.SecondaryInk);
                if(receipt==null)GuildMotion.Row(row.rectTransform,i,PageDelay);
                var button=Block(row.transform,"ReviewGoods"+i,218,14,182,69,owned?GuildTheme.Rule:Color.clear,11);
                if(owned)Caption(button.transform,i==2?"보유 중":"교환 완료",-88,0,176,23,Cream,TextAnchor.MiddleCenter);
                else Caption(button.transform,GuildIcons.GoldCost(item.silver,profile.Gold),-88,0,176,25,enough?GuildTheme.BrassInk:Cream,TextAnchor.MiddleCenter);
                Caption(row.transform,Term(i),126,-39,185,18,GuildTheme.SecondaryInk,TextAnchor.MiddleCenter);
                var review=Click(button,()=>ReviewGoods(id));
                if(!owned)review.targetGraphic=GuildTheme.Inlay(button.transform,enough?GuildPostcardGraphic.Print.Primary:GuildPostcardGraphic.Print.Slate);
                review.interactable=!owned;
            }
            if(receipt==null)Caption(p,"게임에서 모은 금화로 교환해요",-315,-250,630,21,FinePrint,TextAnchor.MiddleCenter);
        }

        void ReviewGoods(int id)
        {
            DateTime now=DateTime.Today;
            if(overlay || profile.HasGoods(id,now))return;
            int week=FestivalRun.WeekOf(now);
            var goods=ExpeditionProfile.GuildGoods[id];
            var card=OpenMenuPostcard();
            card.Header(GameContent.Load<Texture2D>("Watermill/GuildUI/Market"),Term(id),goods.name,GuildPostcard.Edition.Route,false);
            card.Space(20);
            BookNote(card,"Contents",GoodsDetail(id));
            int left=profile.Gold-goods.silver;
            BookNote(card,"Balance",$"보유 {GuildIcons.Gold} {profile.Gold:N0}    ·    가격 {GuildIcons.GoldCost(goods.silver,profile.Gold)}",58);
            BookNote(card,"After",left<0?$"{GuildIcons.LowGold} {-left:N0} 더 필요해요":$"교환 후 잔액  {GuildIcons.Gold} {left:N0}");
            if(id==2)BookNote(card,"Equip","교환 즉시 착용해요. 조합 수첩에서 다시 바꿀 수 있어요.",56);
            bool used=false;
            var action=BookAction(card,"ConfirmGoods",left<0?"금화금고":$"{GuildIcons.Gold} {goods.silver:N0} 교환",()=>{
                if(used || !overlay)return;
                if(left<0){OpenDungeonShortcut(1);return;}
                used=true;
                ClosePlazaDialog();
                if(profile.BuyGoods(id,week)){
                    GameSfx.Play("Interface/purchase",.68f,priority:139);
                    receipt=id==2?"살구꽃 장식을 착용했어요":GoodsDetail(id)+" 획득";
                }else receipt="교환 조건이 달라졌어요. 보유량과 기간을 확인하세요.";
                Refresh();
            },left>=0 || profile.HasDungeon(1));
            if(left<0 && !profile.HasDungeon(1))MarkBlocked(action);
            card.Space(12);
            var close=card.Button(card.Row("Dismiss",76),"CloseButton","취소",false);
            close.onClick.AddListener(DismissPlaza);
            card.Finish(close);
        }
    }
}
