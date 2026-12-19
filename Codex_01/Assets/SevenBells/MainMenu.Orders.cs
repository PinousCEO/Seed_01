using System.Collections;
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
            bool full=orders.Ready && profile.Keys==int.MaxValue;
            var head=card.Banner("DailyReward",183);
            Scene(head,Painting("Plaza"),BannerWidth,183,.55f,.436f);
            card.Line(head,"Title","일일 의뢰",Margin+159,29,318,80,46,Color.white);
            string hint=orders.DateMismatch?"날짜 확인":full?"열쇠 보관함 가득 참":orders.Claimed?"오늘 보상 수령 완료":
                orders.Ready?"오늘의 목표 달성":$"의뢰 {GuildOrders.Required}개를 달성하세요";
            card.Line(head,"Goal",hint,Margin+181,-34,362,54,27,Warm);

            var seal=GuildPostcardGraphic.Make("Medallion",head,Print.Waypoint);
            Pin(seal.rectTransform,-106,1,132,132,1);
            var backing=UiKit.Panel("Enamel",seal.transform,Night,55);
            UiKit.Fill(backing.rectTransform,8);
            var light=GuildPostcardGraphic.Make("Shine",seal.transform,Print.Display,Warm);
            Pin(light.rectTransform,0,5,137,132,.5f);
            var key=Badge(seal.transform,ShopIcon("ShopKey"),0,8,84,.5f,"RewardKey");
            LandscapeLabel(seal.transform,"Amount","+1",0,-40,90,29,Color.white);
            GuildMotion.Enter(seal.rectTransform,Vector2.zero,.68f,.078f,.31f);
            if(orders.Ready)GuildGlint.Scatter(key.rectTransform,.19f);
            if(orders.Claimed){
                var mark=GuildPostcardGraphic.Make("Received",seal.transform,Print.SealCheck,Jade);
                Pin(mark.rectTransform,48,-39,51,51,.5f);
            }
            card.Space(6);
            card.Materials(new TownSupplies(boost:TownBook.DailyBoosts));
            card.Space(6);
            if(orders.DateMismatch)
            {
                card.Words("DateWarning",card.Row("Date",88),"기기 날짜가 마지막 의뢰 기록보다 이릅니다.",22,
                    GuildPostcard.Ink,TextAnchor.MiddleCenter);
                var dismiss=card.Dismiss(card.Row("Actions",86));
                dismiss.onClick.AddListener(DismissPlaza);
                card.Finish(dismiss);
                return;
            }

            bool hasDungeon=DungeonOrder.Any(profile.HasDungeon);
            void Goal(string id,string title,Page? page,int count,int target)
            {
                var row=card.Row(id,98);
                GuildMotion.Row(row,id=="Rounds"?0:id=="Chains"?1:2,.055f);
                if(!page.HasValue){
                    Badge(row,WatermillArt.Rune(2),27,12,43);
                    Badge(row,WatermillArt.Rune(2),53,-9,43);
                }
                else{
                    var icon=GuildNavigationEmblem.Make(row,page.Value);
                    Pin(icon.rectTransform,40,0,63,63);
                }
                bool done=count>=target;
                bool locked=page==Page.Dungeon && !done && !hasDungeon;
                if(locked){
                    var caption=LockedCaption(row,12,4);
                    card.Line(caption,"Goal",title,240,0,289,57,27,Cream);
                    LockBadge(caption,new Vector2(1,.5f),new Vector2(-43,0),1.4f);
                    Press(row,"LockedOrder",()=>ShowLocked(JourneyFeature.Gold,caption));
                    return;
                }
                card.Line(row,"Goal",title,240,0,289,57,27,Night);
                card.Line(row,"Progress",GuildPostcard.Progress(count,target),430,0,97,51,27,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                if(done){
                    var tick=GuildPostcardGraphic.Make("Stamped",row,Print.SealCheck,Jade);
                    Pin(tick.rectTransform,-36,0,50,50,1);
                }else{
                    var well=UiKit.Panel("Unstamped",row,new Color32(181,155,114,174),22,3);
                    Pin(well.rectTransform,-36,0,48,48,1);
                }
            }
            Goal("Rounds","원정 라운드 돌파",Page.Expedition,orders.Rounds,GuildOrders.RoundGoal);
            card.TearLine();
            Goal("Chains","2연쇄 이상",null,orders.Chains,GuildOrders.ChainGoal);
            card.TearLine();
            Goal("DungeonWin","던전 직접 돌파",Page.Dungeon,orders.Dungeon?1:0,1);
            card.Space(7);
            card.Section("Reset","매일 자정 갱신");
            card.Space(22);
            var actions=card.Row("Actions",86);
            var close=card.Dismiss(actions);
            close.onClick.AddListener(DismissPlaza);
            if(orders.Claimed){card.Finish(close);return;}

            bool dungeon=orders.Rounds>=GuildOrders.RoundGoal && !orders.Dungeon && hasDungeon;
            string caption=full?"소환으로":orders.Ready?"보상 받기":dungeon?"던전 목록":
                profile.Trail==null?"원정 시작":"이어하기";
            var hit=UiKit.Panel("OrderAction",actions,Color.clear,0);
            var action=BrassButton(hit,caption,30,Act,full || !orders.Ready);
            UiKit.Place(close.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.38f,1),Vector2.zero,Vector2.left*8);
            UiKit.Place(action.GetComponent<RectTransform>(),new Vector2(.38f,0),Vector2.one,Vector2.right*8,Vector2.zero);
            if(full && !profile.HasAccess(JourneyFeature.Summon))MarkBlocked(action);
            void Act()
            {
                if(!ordersOpen || !card || overlay!=card.transform)return;
                if(full && !profile.HasAccess(JourneyFeature.Summon)){ShowLocked(JourneyFeature.Summon);return;}
                Vector3 source=key.transform.position;
                ClosePlazaDialog();
                if(full)Open(Page.Summon);
                else if(orders.Ready)
                {
                    if(!profile.ClaimOrders()){
                        Refresh();
                        ShowOrders();
                        return;
                    }
                    RepaintWallet(true);
                    orderShortcut.transform.Find("Alert")?.gameObject.SetActive(false);
                    orderShortcut.transform.Find("RewardGlow")?.gameObject.SetActive(false);
                    GameSfx.Play("Guild/claim",.6f);
                    StartCoroutine(DeliverKey(source));
                }
                else if(dungeon)Open(Page.Dungeon);
                else StartExpedition();
            }
            card.Finish(orders.Ready?action:close);
        }

        IEnumerator DeliverKey(Vector3 start)
        {
            var layer=Box(root,"KeyFlight",0,0,110,110,.5f);
            var burst=GuildPostcardGraphic.Make("Shine",layer,Print.Display,Warm);
            UiKit.Fill(burst.rectTransform);
            var key=Badge(layer,ShopIcon("ShopKey"),0,0,83,.5f,"Key");
            Vector3 from=root.InverseTransformPoint(start);
            for(float elapsed=0;elapsed<.78f;elapsed+=Time.unscaledDeltaTime){
                if(tab!=Page.Expedition || overlay || leaving)break;
                float t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.60f,elapsed));
                Vector3 to=root.InverseTransformPoint(wallet[2].icon.position);
                layer.localPosition=Vector3.Lerp(from,to,t)+Vector3.left*(Mathf.Sin(Mathf.PI*t)*115);
                key.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,wallet[2].icon.rect.width/83,t);
                key.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Mathf.PI*t)*32);
                key.enabled=t<1;
                float fade=Mathf.InverseLerp(.60f,.78f,elapsed);
                burst.rectTransform.localScale=Vector3.one*(1+.25f*(1-t)-fade);
                burst.rectTransform.localRotation=Quaternion.Euler(0,0,elapsed*71);
                yield return null;
            }
            if(tab==Page.Expedition && !overlay && !leaving)WalletFeedback(2);
            Destroy(layer.gameObject);
        }
    }
}
