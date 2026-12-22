using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        enum Desk { Center, Mill, Dock, Sets, Pets, Studies, Trails, Dispatches, Collect, Wishes, Almanac, Gift, League, Equipment, Pass }
        static readonly string[] Titles={"조합 본부","마을 시설","수확과 교역","저장한 장착 세트","펫 관리","룬 연구소","특별 도전","주간 의뢰","수집 도감","50회 소환 보상","전투 수첩","시즌 여행첩","도전 기록","장비 관리","장식·편의 상품"};
        int petRoute,petChoice,sortFamily,building;
        string townStatus="";
        JourneyFeature? DeskGate(Desk page)=>page switch {
            Desk.Mill or Desk.Dock or Desk.Studies=>JourneyFeature.Construction,
            Desk.Sets=>JourneyFeature.Gear,
            Desk.Equipment=>focus!=null && EquipmentCodex.IsAccessory(focus.id)?JourneyFeature.Accessories:JourneyFeature.Gear,
            Desk.Pets=>JourneyFeature.Pets,
            Desk.Wishes or Desk.Pass=>JourneyFeature.Summon,
            _=>null
        };
        void OpenDesk(Desk page,string status="",bool completed=false)
        {
            if(leaving)return;
            if(LockedDesk(page) is JourneyFeature required){
                ShowLocked(required);
                return;
            }
            if(overlay)ClosePlazaDialog();
            if(tab==Page.Expedition)ledgerOpener=pages.Find(page==Desk.Gift?"TravelPass":"VillageBook")?.gameObject;
            if(status.Length>0){
                Refresh();townStatus=status;
                if(queuedWallet.HasValue)rewardHeading=page switch {
                    Desk.Gift=>"여행첩 보상",Desk.Collect=>"도감 보상",Desk.League=>"조합 선물",
                    Desk.Dock=>completed?"교역 완료":profile.Gold>queuedWallet.Value.Gold?"금화 수확":"배달 보상",
                    Desk.Pass=>"구매 보상",_=>rewardHeading
                };
            }
            else townStatus="";
            if(page==Desk.Mill || page==Desk.Trails){
                profile.ReadLesson(page==Desk.Mill?JourneyFeature.Construction:JourneyFeature.Tower);
                UpdateJourneyCaption();
            }
            var card=OpenMenuPostcard();
            var t=profile.Town;
            if(page==Desk.Mill || page==Desk.Dock || page==Desk.Studies || page==Desk.Center)
            {
                plazaFrame=null;
                workPage=page;
                workBook=card;
            }
            if(page==Desk.Mill)ConstructionHeader(card,t);
            else if(page==Desk.Gift)SeasonHeading(card,t);
            else if(page==Desk.Equipment && focus!=null)GearHeading(card,focus);
            else if(page==Desk.Dock || page==Desk.Pets || page==Desk.Pass){
                string picture=page switch {Desk.Dock=>"ferry",_=>"LinenDock"};
                string place=page switch {Desk.Pets=>"펫 도감",Desk.Dock=>"물레방앗간 부두",Desk.Pass=>"조합 상점",_=>"원정 조합   ·   "+(profile.Region+1)+"장"};
                card.Header(page==Desk.Pets?SummonFilm.Interior(2):Painting(picture),place,Titles[(int)page],GuildPostcard.Edition.Route,false);
            }
            else {
                var head=card.Row("Heading",87);
                var icon=page switch {
                    Desk.Wishes=>ShopIcon("ShopChest"),Desk.Dispatches=>ShopIcon("SupplyPass"),
                    Desk.Sets=>EquipmentIcon(0),Desk.Collect=>EquipmentIcon(2),Desk.Studies=>WatermillArt.Rune(studyElement),
                    _=>null
                };
                if(icon)Badge(head,icon,30,0,59);
                else {
                    var logo=GuildPostcardGraphic.Make("Postage",head,page==Desk.Almanac?GuildPostcardGraphic.Print.Guide:GuildPostcardGraphic.Print.Stamp,GuildPostcard.Jade);
                    Pin(logo.rectTransform,30,0,52,58);
                    logo.rectTransform.localRotation=Quaternion.Euler(0,0,-7);
                }
                card.Line(head,"Title",Titles[(int)page],243,0,340,70,40,GuildPostcard.Night);
                if(page==Desk.Studies){
                    var stock=card.Line(head,"Stock",$"{GuildIcons.Stones} {profile.Stones:N0}",464,0,183,56,26,Night,TextAnchor.MiddleRight);
                    if(completed)GuildMotion.Pulse(stock.rectTransform,.06f,.08f,.32f);
                }
                if(page==Desk.Center)card.Line(head,"Region",profile.Region+1+"장",484,0,126,50,26,GuildPostcard.Wine,TextAnchor.MiddleRight);
            }
            if(townStatus.Length>0){
                var feedback=card.Row("Feedback",64);
                if(GuildIcons.IsShortage(townStatus)){
                    Plate(feedback,"Warning",0,0,174,44,new Color32(255,220,198,255),.5f);
                    GuildMotion.Warn(feedback);
                }else GuildMotion.Enter(feedback,Vector2.down*7,.94f,.08f,.26f,true);
                card.Words("Status",feedback,townStatus,23,completed?Jade:GuildTheme.Berry,TextAnchor.MiddleCenter);
            }else card.Space(12);
            switch(page){
                case Desk.Center:Center(card,t);break;
                case Desk.Mill:Buildings(card,t);break;
                case Desk.Dock:Deliveries(card,t,completed);break;
                case Desk.Sets:Sets(card,t);break;
                case Desk.Pets:PetCare(card,t);break;
                case Desk.Studies:Studies(card,t,completed);break;
                case Desk.Trails:Trips(card,t);break;
                case Desk.Dispatches:Weekly(card,t);break;
                case Desk.Collect:Milestones(card,t);break;
                case Desk.Gift:SeasonTrail(card,t);break;
                case Desk.Wishes:Wishlist(card,t);break;
                case Desk.Almanac:GuidePowers(card);break;
                case Desk.Equipment:ManageItem(card);break;
                case Desk.League:League(card,t);break;
                case Desk.Pass:Provisions(card);break;
            }
            card.Space(12);card.TearLine();card.Space(16);
            var footer=card.Row("Bottom",74);
            if(page==Desk.Wishes || page==Desk.Pets || page==Desk.Equipment || page==Desk.Sets){
                var done=card.Dismiss(footer);
                done.onClick.AddListener(DismissPlaza);
                card.Finish(done);
                return;
            }
            var back=card.Button(Half(footer,"Left",0),"DeskBack",page==Desk.Center?"조합 수첩":"조합 본부",false);
            back.onClick.AddListener(()=>{
                if(page==Desk.Center){ClosePlazaDialog();if(tab==Page.Expedition)ShowJournal(0);}
                else OpenDesk(Desk.Center);
            });
            var close=card.Dismiss(Half(footer,"Right",1));
            close.onClick.AddListener(DismissPlaza);
            card.Finish(close);
        }
        static RectTransform Half(RectTransform row,string id,int i,int count=2)
        {
            var result=UiKit.Rect(id,row);
            GuildPostcard.Column(result,i,count,12,2);
            return result;
        }
        void TileLabel(GuildPostcard card,RectTransform slot,string id,string title,string note,Sprite art,UnityAction action,bool picked=false)
        {
            var face=UiKit.Panel(id,slot,picked?GuildTheme.Slate:new Color32(232,226,205,255),10);
            UiKit.Fill(face.rectTransform);
            if(art){
                Page? badge=art.name switch {
                    "Gear"=>Page.Gear,"Paw"=>Page.Pets,"Compass"=>Page.Expedition,"Shop"=>Page.Shop,
                    "Gate"=>Page.Dungeon,"Jewelry"=>Page.Accessories,_=>(Page?)null
                };
                var icon=badge.HasValue?GuildNavigationEmblem.Make(face.transform,badge.Value).rectTransform
                    :Exhibit(face.transform,"Icon",art,0,0,52).rectTransform;
                Anchor(icon,new Vector2(0,.5f),new Vector2(40,0),Vector2.one*52);
            }
            var name=card.Words("Title",face.transform,title,24,picked?Cream:GuildPostcard.Ink);
            var detail=card.Words("Detail",face.transform,note,20,picked?GuildPostcard.Warm:GuildPostcard.Muted,TextAnchor.MiddleLeft);
            float x=art?77:15;
            UiKit.Place(name.rectTransform,Vector2.zero,Vector2.one,new Vector2(x,32),new Vector2(-8,-5));
            UiKit.Place(detail.rectTransform,Vector2.zero,Vector2.one,new Vector2(x,3),new Vector2(-8,-39));
            if(action!=null)Click(face,action);
        }
        static Sprite ShopIcon(string id)=>WatermillArt.Get("GuildUI/"+id);
        static void Ranks(RectTransform slot,int rank,float start,float y,float span,bool dark,int count=0)
        {
            if(count==0)count=TownBook.MaxRank;
            float gap=span/(count-1+.46f*((count-1)/5)),size=Math.Min(15,gap*.80f);
            for(int i=0;i<count;i++){
                Color32 tint=i<rank?(dark?Warm:Jade):dark?new Color32(117,143,155,230):new Color32(180,161,130,215);
                var pip=GuildPostcardGraphic.Make("Rank"+i,slot,GuildPostcardGraphic.Print.Jewel,tint);
                Pin(pip.rectTransform,start+(i+.46f*(i/5))*gap,y,size,size);
                if(i==rank-1 && dark)GuildMotion.Pulse(pip.rectTransform,.34f,.12f,.31f);
            }
        }
        void Deliveries(GuildPostcard c,TownBook t,bool traded)
        {
            RectTransform Stop(string name,string title,string picture,string image,string state){
                var row=c.Row(name,203);
                var baseplate=Plate(row,"Location",0,0,558,185,Night,.5f);
                var view=Box(baseplate,"View",91,0,146,149);
                Scene(view,Painting(picture),146,149,picture=="ferry"?.73f:.56f,.48f,false);
                c.Line(row,"Title",title,272,42,175,49,26,Color.white);
                c.Line(row,"Stock",state,446,42,176,49,24,Warm,TextAnchor.MiddleRight);
                var chip=Plate(row,"Goods",132,-43,53,53,new Color32(20,41,56,213));
                Badge(chip,ShopIcon(image),0,0,50,.5f);
                return row;
            }
            Button Act(RectTransform row,string id,string label,UnityAction go,bool primary=true){
                var node=Box(row,"Action",358,-33,348,74);
                var button=c.Button(node,id,label,primary);
                button.onClick.AddListener(go);
                return button;
            }
            // Harvest and delivery deadlines are saved as UTC minutes. Count down to the
            // actual boundary and expose the claim action when ready, without collecting it.
            System.Collections.IEnumerator Countdown(Text clock,long deadline){
                var tick=new WaitForSecondsRealtime(.25f);
                int last=-1;
                while(overlay==c.transform && !leaving){
                    long now=TownBook.ClockMs/1000;
                    int left=(int)Math.Clamp(Math.Min(1500,deadline-now/60)*60-now%60,0L,90000L);
                    if(left!=last){clock.text=TownBook.Timer(left);last=left;}
                    yield return tick;
                    if(left==0){
                        if(overlay==c.transform && !leaving)OpenDesk(Desk.Dock);
                        yield break;
                    }
                }
            }
            void Clock(RectTransform row,string id,long due,string note){
                PlazaVillage.DecorAt(row,"Clock",PlazaVillage.Hourglass,27,37,20);
                var time=c.Line(row,id,"",103,0,126,46,24,Warm,TextAnchor.MiddleCenter);
                c.Line(row,"Note",note,251,0,166,46,21,Color.white,TextAnchor.MiddleCenter);
                c.StartCoroutine(Countdown(time,due));
            }
            // The mill keeps filling after the first coin is ready. Update only when the payout changes.
            System.Collections.IEnumerator TrackHarvest(Text caption,int shown){
                var tick=new WaitForSecondsRealtime(1);
                while(overlay==c.transform && !leaving){
                    int amount=t.MillGold;
                    if(amount!=shown){
                        GuildIcons.Set(caption,$"{GuildIcons.Gold} {amount:N0} 받기");
                        shown=amount;
                    }
                    if(amount>=t.MillIncome(TownBook.MillStorageMinutes))yield break;
                    yield return tick;
                }
            }
            int mill=t.facilities[0],available=t.MillGold;
            var grain=Stop("Mill","물레방앗간","Plaza","CoinStack",mill==0?"":MillRate(mill));
            if(mill==0)Act(grain,"UnlockMill","방앗간 짓기",()=>{building=0;OpenDesk(Desk.Mill);},false);
            else if(available==0){
                var refresh=Plate(grain,"Timer",358,-33,348,74,new Color32(53,75,85,255));
                Clock(refresh,"MillTimer",t.millMinute+(TownBook.MillMinutes+mill-1)/mill,
                    $"최대  {GuildIcons.Gold} {t.MillIncome(TownBook.MillStorageMinutes):N0}");
                Press(refresh,"RefreshMill",()=>OpenDesk(Desk.Dock));
            }
            else {
                var collect=Act(grain,"CollectGold",$"{GuildIcons.Gold} {available:N0} 받기",()=>{
                    int before=profile.Gold;
                    OpenDesk(Desk.Dock,WithCue(profile.Mill(),"Guild/harvest")?$"{GuildIcons.Gold} +{profile.Gold-before:N0} 수확":"아직 수확할 금화가 없습니다");
                });
                c.StartCoroutine(TrackHarvest(collect.GetComponentInChildren<Text>(),available));
            }
            int dock=t.facilities[4];
            var port=Stop("Port","배달 부두","ferry","ShopPouch","Lv."+dock);
            if(dock==0)Act(port,"UnlockPort","부두 짓기",()=>{building=4;OpenDesk(Desk.Mill);},false);
            else if(t.Ready)Act(port,"CollectParcel",$"{GuildIcons.Stones} {t.dispatch+dock} 받기",()=>{
                int before=profile.Stones;
                OpenDesk(Desk.Dock,WithCue(profile.Dispatch(0),"Guild/parcel")?$"{GuildIcons.Stones} +{profile.Stones-before:N0} 수령":"");
            });
            else if(t.dispatchDue>0){
                var pending=Plate(port,"Timer",358,-33,348,74,new Color32(53,75,85,255));
                Clock(pending,"ParcelTimer",t.dispatchDue,$"{GuildIcons.Stones} +{t.dispatch+dock}");
                Press(pending,"RefreshParcel",()=>OpenDesk(Desk.Dock));
            }
            else {
                for(int i=0;i<2;i++){
                    int h=i==0?2:6;
                    var route=Box(port,"Sailing",268+i*181,-33,167,74);
                    var sail=c.Button(route,"Sail"+h,"",false);
                    string duration=TownBook.Timer(h*3600);
                    PlazaVillage.DecorAt(sail.transform,"Clock",PlazaVillage.Hourglass,32,21,15);
                    c.Line(sail.transform,"Hours",duration,96,16,104,30,21,Night,TextAnchor.MiddleCenter);
                    Badge(sail.transform,ShopIcon("SealStones"),62,-14,28);
                    c.Line(sail.transform,"Yield","+"+(h/2+dock),103,-14,54,30,20,Wine,TextAnchor.MiddleCenter);
                    sail.onClick.AddListener(()=>OpenDesk(Desk.Dock,WithCue(profile.Dispatch(h),"Guild/sail")?$"{GuildIcons.Clock} {duration} 배달 출발":"배달 중입니다"));
                }
            }
            var shop=Stop("Visitor","행상인","Market","SealStones",$"{GuildIcons.Gold} {profile.Gold:N0}");
            int date=t.day;
            if(t.visitorDay>=date){
                var sold=Plate(shop,"Sold",358,-33,348,74,new Color32(53,75,85,255));
                bool reset=t.Current && t.visitorDay==date;
                var stamp=GuildPostcardGraphic.Make("SoldStamp",sold,GuildPostcardGraphic.Print.SoldStamp);
                Pin(stamp.rectTransform,reset?45:140,0,57,57);
                GuildMotion.Seal(stamp.rectTransform,traded);
                c.Line(sold,"State","매진",reset?112:207,0,75,46,24,Cream,TextAnchor.MiddleCenter);
                if(reset){
                    Plate(sold,"Rule",163,0,2,34,new Color32(230,218,175,93));
                    var glass=PlazaVillage.DecorAt(sold,"Clock",PlazaVillage.Hourglass,196,35,20);
                    if(traded)GuildMotion.Pulse(glass.rectTransform,.12f,.33f);
                    var clock=c.Line(sold,"Restock","",270,0,120,46,23,Warm,TextAnchor.MiddleCenter);
                    // Trade rotates at local midnight. A daylight-saving day can last 25 hours.
                    var tomorrow=new DateTime((date+1L)*TimeSpan.TicksPerDay,DateTimeKind.Local);
                    c.StartCoroutine(Countdown(clock,tomorrow.ToUniversalTime().Ticks/TimeSpan.TicksPerMinute));
                }
            }else{
                int price=t.TradeCost,seals=t.TradeSeals;
                Act(shop,"Trade",$"{GuildIcons.GoldCost(price,profile.Gold)} {GuildIcons.Arrow} {GuildIcons.Stones} {seals}",()=>{
                    bool paid=WithCue(profile.Trade(date),"Guild/trade");
                    OpenDesk(Desk.Dock,paid?$"{GuildIcons.Stones} +{seals} 획득":
                        profile.Gold<price?$"{GuildIcons.LowGold} {price-profile.Gold:N0} 부족":"거래 가능 날짜를 확인하세요",paid);
                },profile.Gold>=price);
            }
        }
        static void Gauge(RectTransform row,int value,int goal,float left,float right,float y)
        {
            var track=UiKit.Panel("Track",row,new Color32(220,207,181,255),4).rectTransform;
            UiKit.Place(track,Vector2.zero,Vector2.right,new Vector2(left,y),new Vector2(-right,y+9));
            float end=Mathf.Clamp01((float)value/goal);
            if(end<=0)return;
            var fill=UiKit.Panel("Filled",track,end==1?GuildTheme.Berry:new Color32(56,129,129,255),4).rectTransform;
            UiKit.Place(fill,Vector2.zero,new Vector2(end,1),Vector2.zero,Vector2.zero);
            GuildMotion.Fill(fill);
        }
        void Weekly(GuildPostcard c,TownBook t)
        {
            int week=t.week;
            var weekrow=c.Row("Week",76);
            Plate(weekrow,"WeekBand",0,0,558,70,Night,.5f);
            c.Line(weekrow,"Refresh","월요일 갱신",112,0,180,46,24,Color.white);
            Badge(weekrow,ShopIcon("SealStones"),296,0,56);
            c.Line(weekrow,"Reward","+3",360,0,70,46,29,Warm);
            Badge(weekrow,WatermillArt.Rune(5),442,0,48);
            c.Line(weekrow,"Stars","+6",511,0,80,46,29,Warm);
            string[] jobs={"직접 돌파한 방","3연쇄 이상","주간 수호자 완주"};
            for(int n=0;n<3;n++){
                int i=n;bool taken=(t.weeklyMask&(1<<i))!=0;
                int goal=TownBook.WeekTargets[i],value=Math.Min(goal,t.WeekProgress(i));
                var row=c.Row("Order",113);
                var icon=GuildNavigationEmblem.Make(row,i==0?Page.Expedition:i==1?Page.Accessories:Page.Dungeon);
                Anchor(icon.rectTransform,new Vector2(0,.5f),new Vector2(32,0),Vector2.one*54);
                var name=c.Words("OrderGoal",row,jobs[i],24,GuildPostcard.Ink);
                UiKit.Place(name.rectTransform,Vector2.zero,Vector2.one,new Vector2(78,41),new Vector2(-178,-13));
                Gauge(row,value,goal,78,186,26);
                var slot=UiKit.Rect("Right",row);
                UiKit.Place(slot,Vector2.right,Vector2.one,new Vector2(-165,19),new Vector2(0,-19));
                if(!taken && value>=goal)c.Button(slot,"Weekly"+i,"받기",true).onClick.AddListener(()=>{
                    if(!c || overlay!=c.transform || leaving)return;
                    FinishOrderFlight();
                    var before=profile.Wallet;
                    int stars=profile.Town.seasonXP;
                    Vector2 from=root.InverseTransformPoint(slot.position);
                    if(!profile.Earn(0,i,week)){OpenDesk(Desk.Dispatches,"기간이 바뀌었습니다");return;}
                    RepaintWallet(false);
                    OpenDesk(Desk.Dispatches,$"{GuildIcons.Stones} +3   {GuildIcons.Star} +6 획득");
                    PlayOrderFlight(before,stars,new[]{from,from,from,from},true);
                });
                else c.Words("State",slot,taken?"수령 완료":GuildPostcard.Progress(value,goal),27,taken?GuildPostcard.Jade:GuildPostcard.Muted,TextAnchor.MiddleCenter);
                if(i<2)c.TearLine();
            }
            BookAction(c,"Season","시즌 여행첩 보기",()=>OpenDesk(Desk.Gift),false);
        }
        void Milestones(GuildPostcard c,TownBook t)
        {
            int progress=t.history.Sum(),period=t.season;
            int mask=t.medals;
            int final=TownBook.MedalTargets[6];
            var band=c.Row("Track",95);
            c.Line(band,"Count",progress.ToString("N0")+"종",104,15,190,53,33,Wine);
            string next=progress>=final?"수집 목표 달성":"다음 보상  "+TownBook.MedalTargets.First(n=>n>progress)+"종";
            c.Line(band,"Until",next,323,15,286,49,25,Night,TextAnchor.MiddleRight);
            Gauge(band,progress,final,10,10,10);
            c.More(Box(band,"How",-37,16,66,64,1),"MilestoneHelp",Titles[(int)Desk.Collect],
                "서로 다른 장비를 모으면 황동 열쇠를 받습니다. 장비를 합성해도 수집 기록은 남습니다.");
            c.Space(16);
            var readyList=new System.Collections.Generic.List<int>();
            void Take(int index) => OpenDesk(Desk.Collect,profile.Earn(2,index,period)?$"{GuildIcons.Keys} +1":"기록을 확인하세요");
            for(int line=0;line<2;line++){
                int count=line==0?4:3;
                var row=c.Row("Stamps",198);
                for(int col=0;col<count;col++){
                    int i=4*line+col,goal=TownBook.MedalTargets[i];
                    bool claimed=(mask&(1<<i))!=0,ready=!claimed && progress>=goal;
                    var tile=Plate(row,"Goal"+i,(col-(count-1)*.5f)*140,0,130,183,
                        ready?new Color32(211,156,68,255):claimed?Jade:new Color32(219,201,169,255),.5f);
                    var paper=Plate(tile,"Paper",0,0,124,177,ready?Night:
                        claimed?new Color32(224,237,220,255):new Color32(255,246,223,255),.5f);
                    c.Line(paper,"Goal",goal+"종",0,58,113,38,24,ready?Warm:Night,TextAnchor.MiddleCenter,.5f);
                    if(ready){
                        var light=GuildPostcardGraphic.Make("Ready",paper,GuildPostcardGraphic.Print.Display,new Color32(251,191,69,255));
                        Pin(light.rectTransform,0,7,112,82,.5f);
                    }
                    var prize=Badge(paper,ShopIcon("ShopKey"),0,5,69,.5f,"Prize");
                    if(ready)GuildMotion.Enter(prize.rectTransform,Vector2.down*8,.65f,.08f+i*.042f,.25f);
                    c.Line(paper,"Amount","+1",30,-19,52,32,20,ready?Warm:Wine,TextAnchor.MiddleCenter,.5f);
                    c.Line(paper,"State",claimed?"완료":ready?"받기":(goal-progress)+" 남음",0,-57,110,42,
                        ready?25:21,ready?Color.white:claimed?Jade:Night,TextAnchor.MiddleCenter,.5f);
                    if(ready){readyList.Add(i);Press(tile,"Milestone"+i,()=>Take(i));}
                }
            }
            if(readyList.Count>1)BookAction(c,"TakeMilestones","모두 받기   × "+readyList.Count,()=>{
                int keys=readyList.Count(i=>profile.Earn(2,i,period));
                OpenDesk(Desk.Collect,keys>0?$"{GuildIcons.Keys} +{keys}":"기록을 확인하세요");
            });
        }
        void SetOut(Trip trip=Trip.Ordinary,bool resume=false,bool replaceCamp=false)
        {
            if(leaving || MenuTileWipe.Playing)return;
            if(profile.TripGate(trip) is JourneyFeature required && !profile.HasAccess(required)){
                ShowLocked(required);
                return;
            }
            if(overlay)ClosePlazaDialog();
            leaving=true;
            GameSfx.Play("Guild/depart",.53f);
            ExpeditionEntry.Prepare(0,1);ExpeditionEntry.Special=trip;ExpeditionEntry.Continue=resume;
            ExpeditionEntry.ReplaceCamp=replaceCamp;
            EnterBattle();
        }
        void StartExpedition()
        {
            if(leaving || overlay || MenuTileWipe.Playing)return;
            var camp=profile.Trail;
            if(camp==null){Depart(0);return;}
            var c=OpenMenuPostcard();
            c.Header(destinations[camp.region],$"마지막 야영지  ·  {camp.region+1}장","원정 이어하기",GuildPostcard.Edition.Route,false);
            c.Space(18);
            var route=c.Row("Route",56);
            c.Line(route,"Region",RaidCodex.Routes[camp.region],168,0,320,50,29,Night);
            c.Line(route,"Progress",$"{camp.room+1} / {RaidCodex.Rounds(camp.region)}라운드",438,0,218,48,25,Jade,TextAnchor.MiddleRight);
            BookNote(c,"Save",$"성문 체력 {camp.hp}  ·  레벨 {camp.level}  ·  출발 당시 장비 유지");
            if(profile.CampGearChanged())
                c.Words("CampGear",c.Row("LoadoutChange",82),"현재 착용 장비와 야영지 장비가 달라요.\n교체와 강화는 새로 출발할 때 적용됩니다.",23,GuildPostcard.Wine,TextAnchor.MiddleCenter);
            BookAction(c,"ContinueTrail",$"{camp.room+1}라운드 이어하기",()=>SetOut(resume:true));
            c.Space(22);c.TearLine();c.Space(12);
            c.Words("Overwrite",c.Row("Warning",46),"새로 출발하면 기존 야영 기록이 사라집니다.",22,GuildPostcard.Wine,TextAnchor.MiddleCenter);
            BookAction(c,"NewTrail",RaidCodex.Routes[profile.Region]+" 새로 출발",()=>SetOut(replaceCamp:true),false);
            c.Space(ActionGap);
            var close=c.Dismiss(c.Row("Cancel",74));
            close.onClick.AddListener(DismissPlaza);c.Finish(close);
        }
        int manualPage;
        void GuidePowers(GuildPostcard c)
        {
            var nav=c.Row("BookTabs",72);
            for(int i=0;i<2;i++){
                int n=i;
                var leaf=Half(nav,"Page",i);
                var face=UiKit.Panel("Manual"+i,leaf,i==manualPage?Night:new Color32(234,221,193,255),15);
                UiKit.Fill(face.rectTransform);
                var name=c.Words("Section",leaf,i==0?"보석 조합":"적의 행동",28,i==manualPage?Warm:GuildPostcard.Ink,TextAnchor.MiddleCenter);
                name.alignByGeometry=true;
                if(i!=manualPage)Click(face,()=>{manualPage=n;OpenDesk(Desk.Almanac);});
            }
            c.Space(14);
            if(manualPage==1){IntentGuide(c);return;}
            var title=c.Row("Rules",70);
            c.Line(title,"Title","같은 색으로 맞추기",232,0,430,57,26,Night);
            c.More(Box(title,"How", -34,0,68,70,1),"PowerHelp","특수 보석 조합",
                "같은 색으로 맞춰 발동합니다. 별빛은 보석과 바꿔 보세요.\n\n폭발 2개    5 × 5칸\n폭발 + 파동    세 줄\n별빛 + 특수    같은 색에 전파\n별빛 2개    보석판 전체\n\n보석을 끌면 예상 표적이 빛납니다.\n적 체력 바 옆에 보석이 뜨면 그 색으로 맞혀 기술을 차단하세요.");
            var patterns=RuneBoard.PowerShapes;
            var rules=RuneBoard.PowerEffects;
            for(int i=1;i<=7;i++){
                var row=c.Row("Recipe",105);
                var sample=Plate(row,"Match",99,0,184,91,Night);
                var pattern=patterns[i-1].Split('/');
                float pitch=Mathf.Min(33,Mathf.Min(72f/pattern.Length,162f/pattern[0].Length));
                for(int y=0;y<pattern.Length;y++)
                    for(int x=0;x<pattern[y].Length;x++)if(pattern[y][x]=='1')
                        Badge(sample,WatermillArt.Rune((i-1)%5),(x-(pattern[y].Length-1)*.5f)*pitch,
                            ((pattern.Length-1)*.5f-y)*pitch,pitch,.5f);
                c.Line(row,"Arrow","›",214,1,30,51,34,Wine,TextAnchor.MiddleCenter);
                var mark=GuildPostcardGraphic.Make("Power"+i,row,GuildPostcardGraphic.Print.Tactic);
                Pin(mark.rectTransform,273,0,62,62);mark.Mark(i);
                c.Line(row,"Name",RuneBoard.PowerNames[i],441,18,230,42,26,Night);
                c.Line(row,"Effect",rules[i-1],441,-18,230,37,22,Jade);
            }
        }
        void IntentGuide(GuildPostcard c)
        {
            var names=new[]{"전진","돌파","사격","소환","방어","결빙","기술","정지"};
            var effects=new[]{"한 칸 이동","성문 공격","원거리 공격","지원병 등장","방어도 증가","보석 고정","보스 기술","이동 불가"};
            c.Space(9);
            for(int j=0;j<4;j++){
                var row=c.Row("Intents",118);
                for(int i=0;i<2;i++){
                    int k=j*2+i;
                    var host=Half(row,"Intent",i);
                    Plate(host,"Page",0,0,261,104,new Color32(235,224,200,255),.5f);
                    var icon=GuildPostcardGraphic.Make("Intent"+k,host,GuildPostcardGraphic.Print.Tactic);
                    icon.Mark(10+k);Pin(icon.rectTransform,51,0,61,61);
                    c.Line(host,"Action",names[k],170,20,148,47,26,Night);
                    c.Line(host,"Effect",effects[k],170,-19,148,41,21,Jade);
                }
            }
            c.Space(13);
            BookNote(c,"Counter","보스 체력 옆의 보석 색으로 기술 차단");
        }
    }
}
