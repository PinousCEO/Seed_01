using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;
using Print = SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        bool ordersOpen;

        void ShowOrders()
        {
            if (overlay || leaving || tab != Page.Expedition) return;
            ledgerOpener=orderShortcut;
            var orders=profile.TodayOrders;
            var card=OpenMenuPostcard();
            ordersOpen=true;
            bool full=orders.Ready && !profile.OrderSpace();
            PlayJournal.Orders(orders,viewed:true,blocked:full);
            var head=card.Banner("DailyReward",153);
            Scene(head,Painting("Plaza"),BannerWidth,153,.55f,.436f);
            card.Line(head,"Title","일일 의뢰",Margin+150,27,300,72,43,Color.white);
            string hint=orders.DateMismatch?"기기 날짜 확인":full?"보상 보관함을 비워 주세요":
                orders.Ready?"보상을 받을 수 있어요":orders.Paid==GuildOrders.LastTier?"오늘 보상 모두 수령":
                $"다음 보상까지 {2*(orders.Paid+1)-orders.Completed}개";
            card.Line(head,"Goal",hint,Margin+187,-32,374,54,26,Warm);
            var seal=GuildPostcardGraphic.Make("Medallion",head,Print.Waypoint);
            Pin(seal.rectTransform,-98,0,122,122,1);
            var backing=UiKit.Panel("Enamel",seal.transform,Night,55);
            UiKit.Fill(backing.rectTransform,8);
            card.Words("Count",backing.transform,orders.Completed+" / 8",29,Warm,TextAnchor.MiddleCenter);
            card.Space(14);
            if(orders.DateMismatch){
                BookNote(card,"DateWarning","기기 날짜가 마지막 의뢰 기록보다 이릅니다.",88);
                var dismiss=card.Dismiss(card.Row("Actions",86));
                dismiss.onClick.AddListener(DismissPlaza);
                card.Finish(dismiss);
                return;
            }
            var prizes=card.Row("Milestones",105);
            string[] rewards={GuildIcons.Keys+" 1   "+GuildIcons.Speed+" "+TownBook.DailyBoosts,
                GuildIcons.Gold+" "+GuildOrders.BonusGold,GuildIcons.Stones+" "+GuildOrders.BonusStones};
            for(int i=0;i<rewards.Length;i++){
                int tier=i+1;
                bool paid=orders.Taken(tier),can=orders.Earned>=tier && !paid;
                bool available=can && profile.OrderSpace(tier);
                var panel=Plate(prizes,"Reward"+tier,92+i*188,0,179,103,
                    paid?new Color32(214,230,212,255):can?Night:new Color32(236,224,203,255));
                if(available){
                    panel.GetComponent<Image>().color=Color.clear;
                    var face=GuildPostcardGraphic.Make("Brass",panel,Print.Primary);
                    UiKit.Fill(face.rectTransform);
                    GuildGlint.Polish(panel,.35f+.12f*i);
                }
                string status=paid?"  ✓ 수령":available?"  ·  받기":can?"  한도":"";
                card.Line(panel,"Tier",tier*2+"개"+status,89,21,158,41,23,
                    paid?Jade:available?GuildTheme.BrassInk:can?Warm:GuildPostcard.Muted,TextAnchor.MiddleCenter);
                card.Line(panel,"Reward",rewards[i],89,-20,161,47,25,can&&!available?Color.white:Night,TextAnchor.MiddleCenter);
                if(available)Press(panel,"ClaimTier"+tier,()=>Collect(tier));
            }
            card.Space(12);
            bool hasDungeon=DungeonOrder.Any(profile.HasDungeon);
            void Goal(string id,string title,Page targetPage,int count,int target,JourneyFeature? gate=null)
            {
                var row=card.Row(id,78);
                bool done=count>=target;
                bool locked=!done && gate.HasValue && !profile.HasAccess(gate.Value);
                if(id=="Chains" || id=="Triple"){
                    int n=id=="Chains"?2:3;
                    for(int i=0;i<n;i++)Badge(row,WatermillArt.Rune(n),32+(i-(n-1)*.5f)*16,10-i*10,36);
                }else if(id=="Turns")Badge(row,WatermillArt.Get("GuildUI/Gate"),32,0,49).color=Jade;
                else Pin(GuildNavigationEmblem.Make(row,targetPage).rectTransform,32,0,52,52);
                card.Line(row,"Goal",title,226,7,302,48,25,done?Jade:Night);
                var bar=UiKit.Panel("Track",row,new Color32(222,206,180,255),4);
                Pin(bar.rectTransform,227,-20,300,8);
                if(count>0)UiKit.Place(UiKit.Panel("Fill",bar.transform,Jade,4).rectTransform,Vector2.zero,
                    new Vector2(Mathf.Clamp01((float)count/target),1),Vector2.zero,Vector2.zero);
                if(locked){
                    card.Line(row,"UnlockAt",JourneyGuide.Target(gate.Value)+" 개방",440,0,127,50,21,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                    LockBadge(row,new Vector2(1,.5f),new Vector2(-26,0),1.2f);
                    Press(row,"LockedOrder"+id,()=>ShowLocked(gate.Value));
                }else{
                    card.Line(row,"Progress",GuildPostcard.Progress(count,target),435,0,122,49,25,done?Jade:GuildPostcard.Muted,TextAnchor.MiddleCenter);
                    if(done)Pin(GuildPostcardGraphic.Make("Stamped",row,Print.SealCheck,Jade).rectTransform,-29,0,45,45,1);
                    else{
                        card.Line(row,"Go","›",533,0,50,60,34,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                        Press(row,"Go"+id,()=>Go(targetPage));
                    }
                }
            }
            Goal("Rounds","원정 3라운드 누적 돌파",Page.Expedition,orders.Rounds,GuildOrders.RoundGoal);
            Goal("Chains","2연쇄 이상",Page.Expedition,orders.Chains,GuildOrders.ChainGoal);
            Goal("Turns","전투 턴 완료",Page.Expedition,orders.Turns,GuildOrders.TurnGoal);
            Goal("Triple","3연쇄 이상",Page.Expedition,orders.Triple?1:0,1);
            Goal("LongRounds","원정 7라운드 누적 돌파",Page.Expedition,orders.LongRounds,GuildOrders.LongGoal);
            Goal("DungeonWin","던전 직접 돌파",Page.Dungeon,orders.Dungeon?1:0,1,hasDungeon?null:JourneyFeature.Gold);
            Goal("Enhance","장비 또는 장신구 강화",Page.Gear,orders.Upgraded?1:0,1,JourneyFeature.Gear);
            Goal("Draw","소환하기",Page.Summon,orders.Summoned?1:0,1,JourneyFeature.Summon);
            card.TearLine();
            BookNote(card,"Reset",full?"재화 보관 한도에 도달했어요. 사용 후 다시 받으세요.":
                "자정 갱신  ·  전투 임무는 일반 원정과 던전 직접 플레이로 달성",52);
            var actions=card.Row("Actions",82);
            var close=card.Dismiss(actions);
            close.onClick.AddListener(DismissPlaza);
            if(orders.Paid==GuildOrders.LastTier || full){card.Finish(close);return;}
            bool dungeon=orders.LongRounds>=GuildOrders.LongGoal && !orders.Dungeon && hasDungeon;
            string caption=orders.Ready?(orders.Earned-orders.Paid>1?"모두 받기":"보상 받기"):dungeon?"던전 목록":profile.Trail==null?"원정 시작":"이어하기";
            var action=card.Button(actions,"OrderAction",caption,true);
            UiKit.Place(close.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.38f,1),Vector2.zero,Vector2.left*8);
            UiKit.Place(action.GetComponent<RectTransform>(),new Vector2(.38f,0),Vector2.one,Vector2.right*8,Vector2.zero);
            void Go(Page destination)
            {
                if(!ordersOpen || overlay!=card.transform)return;
                ClosePlazaDialog();
                if(destination==Page.Expedition)StartExpedition();else Open(destination);
            }
            action.onClick.AddListener(()=>{
                if(orders.Ready)Collect(0);
                else Go(dungeon?Page.Dungeon:Page.Expedition);
            });
            card.Finish(action);

            void Collect(int tier)
            {
                if(!ordersOpen || !card || overlay!=card.transform || leaving)return;
                FinishOrderFlight();
                var before=profile.Wallet;
                int boosts=profile.Town.boosts;
                // Capture the actual printed icons before replacing the receipt.
                Vector2 At(int index,string icon){
                    var panel=prizes.GetChild(index);
                    var mark=panel.Find("Reward/Amounts/"+icon);
                    return root.InverseTransformPoint(mark?mark.position:panel.position);
                }
                var sources=new[]{At(1,"Gold"),At(2,"Stones"),At(0,"Keys"),At(0,"Speed")};
                bool success=orders.Date==profile.TodayOrders.Date && profile.ClaimOrders(tier);
                ClosePlazaDialog();
                if(!success){Refresh();ShowOrders();return;}
                RepaintWallet(false);
                if(!profile.TodayOrders.Ready){
                    orderShortcut.transform.Find("Alert")?.gameObject.SetActive(false);
                    orderShortcut.transform.Find("RewardGlow")?.gameObject.SetActive(false);
                }
                if(tier!=0)ShowOrders();
                PlayOrderFlight(before,boosts,sources,false);
            }
        }
    }
}
