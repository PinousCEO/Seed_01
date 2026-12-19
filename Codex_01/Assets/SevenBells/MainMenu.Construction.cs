using System;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly string[] PlazaProjects={
            "마을 시설 8종 개방","광장 꽃단장","강을 잇는 다리","축제 회랑",
            "서쪽 등불  ·  성문 체력 +3","동쪽 등불  ·  건설팀 +1","별빛 정자","황금 별 장식",
            "시설 Lv.8 개방","시설 Lv.9 개방  ·  성문 체력 +3","시설 Lv.10 개방","시설 Lv.11 개방  ·  건설팀 +1",
            "처마에 한 쌍의 등불","시설 Lv.12 개방","성문 체력 +3","시설 Lv.13 개방",
            "별 문장 깃발","시설 Lv.14 개방","광장 별빛 축제","시설 Lv.15 개방  ·  성문 체력 +3"
        };
        readonly Text[] workLabels=new Text[TownBook.Plaza+1];
        readonly int[] lastWorkLeft=new int[TownBook.Plaza+1];
        GuildPostcard workBook;
        VillageAssembly plazaFrame;
        VillageMeadow plazaGround;
        readonly VillageAssembly[] workPortraits=new VillageAssembly[TownBook.Plaza];
        Desk workPage;
        float checkWorksAt;
        bool refreshOnClose;
        int ticketBand;

        // Requote when the timer crosses a ticket boundary while the card is open.
        static int TicketBand(int seconds)=>Math.Min(5,1+Math.Max(0,seconds-1)/(TownBook.BoostMinutes*60));

        void TickConstruction()
        {
            if(profile==null || leaving || Time.unscaledTime<checkWorksAt)return;
            checkWorksAt=Time.unscaledTime+.10f;
            long now=TownBook.ClockMs;
            bool bookOpen=workBook && overlay==workBook.transform;
            if(profile.FinishConstruction(now))
            {
                if(tab==Page.Expedition && plazaVillage){plazaVillage.SetTown(profile.Town);UpdatePlazaReady();}
                refreshOnClose=tab!=Page.Summon && tab!=Page.Shop;
                if(refreshOnClose && !overlay && !MenuTileWipe.Playing)Refresh();
                else RefreshWallet();
                if(bookOpen)OpenDesk(workPage);
                return;
            }
            if(refreshOnClose && !overlay && !MenuTileWipe.Playing){Refresh();return;}
            if(bookOpen && workPage==Desk.Mill){
                var t=profile.Town;
                if(ticketBand>0 && TicketBand(t.TimeLeft(building,now))!=ticketBand){OpenDesk(Desk.Mill);return;}
                UpdateWorkLabels(t,now);
            }
            if(!bookOpen)return;
            if(plazaGround)plazaGround.Restore(profile.Town,now);
            if(plazaFrame!=null && plazaFrame.Root)plazaFrame.Draw(profile.Town,now,0,1,true);
            for(int i=0;i<workPortraits.Length;i++)
                if(workPortraits[i]!=null && workPortraits[i].Root)workPortraits[i].Draw(profile.Town,now,0,1,true);
        }

        void UpdateWorkLabels(TownBook book,long now)
        {
            for(int i=0;i<workLabels.Length;i++)
            {
                if(!workLabels[i])continue;
                int left=book.TimeLeft(i,now);
                if(left==lastWorkLeft[i])continue;
                lastWorkLeft[i]=left;
                workLabels[i].text=TownBook.Timer(left);
            }
        }

        void ConstructionPortrait(RectTransform row,TownBook town,int id,float x,float y,float size)
        {
            if(town.Working(id)){
                var scene=UiKit.Rect("Building",row);
                Pin(scene,x,y,size,size);
                workPortraits[id]=WorkPortrait(scene,town,id,size);
                return;
            }
            Rect uv=VillageSite.Portrait(id);
            var image=PlazaVillage.Part(row,"SiteArt",PlazaVillage.Atlas(false),uv);
            float ratio=uv.width/uv.height;
            Pin(image.rectTransform,x,y,size*Math.Min(1,ratio),size*Math.Min(1,1/ratio));
        }

        void PlazaPortrait(RectTransform row,TownBook t,float size,RawImage background)
        {
            bool working=t.Working(TownBook.Plaza);
            // Align the painted compass and the crew's raised stone inlay in both card crops.
            const float focus=.63f,span=.78f;
            var crop=background.uvRect;
            float h=crop.height*span/crop.width;
            float seat=.5f+.16f*size/row.sizeDelta.y;
            background.uvRect=new Rect(.5f-focus*span,1-818/1536f-(1-seat)*h,span,h);

            plazaGround=VillageMeadow.Cover(background);
            plazaGround.Restore(t,TownBook.ClockMs);
            if(t.plazaLevel==0 && !working)return;
            var scene=UiKit.Rect("PlazaPortrait",row);
            Pin(scene,0,0,size,size,focus);
            if(working)plazaFrame=WorkPortrait(scene,t,TownBook.Plaza,size);
            else FitTable(new PlazaVillage.SquareTable(scene,"PlazaFrame"),t.plazaLevel,size);
        }
        static VillageAssembly WorkPortrait(RectTransform scene,TownBook town,int id,float size)
        {
            float w=id==TownBook.Plaza?PlazaVillage.SquareTable.WidthFor(4):100;
            var uv=VillageSite.Portrait(id);
            float h=id==TownBook.Plaza?1.2f:Math.Max(1.1f,uv.height/uv.width);
            float scale=size/(w*h);
            var site=new VillageAssembly(scene,id,w,true);
            PlazaVillage.Spot(site.Root,size*.5f,size,w,1.1f*w,.5f,0);
            site.Root.localScale=Vector3.one*scale;
            site.Draw(town,TownBook.ClockMs,0,1,true);
            return site;
        }
        static void FitTable(PlazaVillage.SquareTable table,int level,float size)
        {
            float aspect=PlazaVillage.SquareTable.Aspect(level);
            float w=size*Math.Min(1,aspect);
            Pin(table.Root,0,0,w,w/aspect,.5f);
            table.Dress(level,w);
        }
        void UpdatePlazaReady()
        {
            if(!plazaVillage)return;
            var t=profile.Town;
            plazaVillage.PlazaReady=profile.HasAccess(JourneyFeature.Construction) &&
                t.CanStart(TownBook.Plaza,profile.AugmentProgress) && t.CanPay(TownBook.Plaza,profile.Gold);
        }

        void ConstructionHeader(GuildPostcard c,TownBook t)
        {
            if(t.plazaLevel==0)building=TownBook.Plaza;
            ticketBand=0;
            Array.Clear(workLabels,0,workLabels.Length);
            Array.Fill(lastWorkLeft,-1);
            int level=t.plazaLevel;
            bool selected=building==TownBook.Plaza;
            var header=c.Banner("SquareHeader",level==0?196:136);
            var ground=GuildPostcard.Scene(header,PlazaVillage.River,BannerWidth,header.sizeDelta.y,.5f,.52f);
            PlazaPortrait(header,t,level==0?177:132,ground);
            var title=c.Line(header,"Square","원정 광장"+(level==0?"":"   Lv."+level),Margin+172,19,344,56,36,Color.white);
            title.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
            if(t.Working(TownBook.Plaza))
            {
                var badge=Plate(header,"Time",Margin+94,-29,188,41,Night);
                PlazaVillage.DecorAt(badge,"Clock",PlazaVillage.Hourglass,24,21,19);
                workLabels[TownBook.Plaza]=c.Line(badge,"PlazaTime","",110,0,144,41,23,Warm,TextAnchor.MiddleCenter);
            }
            else if(level>0)Ranks(header,level,Margin+6,-26,301,true,TownBook.MaxPlaza);
            else c.Line(header,"Tag","첫 건설 무료",Margin+117,-26,234,42,24,Warm);
            if(!selected){
                Chevron(c,header);
                Press(header,"SelectPlaza",()=>{building=TownBook.Plaza;OpenDesk(Desk.Mill);});
            }

            c.Space(8);
            var staff=c.Row("Builders",56);
            var hammer=PlazaVillage.Part(staff,"Tools",PlazaVillage.Works,PlazaVillage.Hammer);
            Pin(hammer.rectTransform,21,0,31,44);
            c.Line(staff,"Availability",t.Busy>t.Crews?$"{t.Busy}곳 공사 중":"건설팀  "+GuildPostcard.Progress(t.Busy,t.Crews),125,0,151,45,24,t.Busy>=t.Crews?Wine:GuildPostcard.Muted);
            if(t.Crews<4)c.Line(staff,"Hire","광장 Lv."+(t.Crews==2?TownBook.ThirdCrew:TownBook.FourthCrew)+"에 +1팀",291,0,185,44,20,GuildPostcard.Muted,TextAnchor.MiddleCenter);
            const float edge=GuildPostcard.Width-2*GuildPostcard.Margin;
            var tickets=c.Line(staff,"Tickets","× "+t.boosts.ToString("N0"),edge-55,0,110,41,23,Night,TextAnchor.MiddleRight);
            float countWidth=Mathf.Min(110,Mathf.Ceil(tickets.preferredWidth));
            Goods(staff,Supply.Speed,edge-countWidth-32,0,44);
        }

        // Show the yield for one full production interval, including levels with fractional minutes per coin.
        static string MillRate(int level)=>$"{GuildIcons.Clock} {TownBook.Timer(TownBook.MillMinutes*60)}  {GuildIcons.Gold} +{level}";
        static string FacilityEffect(int i,int level)=>i switch {
            0=>level==0?"생산 전":MillRate(level),
            1=>"강화 비용 -"+TownBook.PercentBonus(level)+"%",
            2=>level<=8?"훈련 "+GuildIcons.Stones+" -"+level:"펫 위력 +"+(level-8)*2+"%",
            3=>"연구 한도 Lv."+level,
            4=>"배달   "+GuildIcons.Stones+" +"+level,
            5=>"교역 가격 -"+(level*5)+"%",
            6=>"성문 체력 +"+(level*2),
            _=>"나선탑 보호막 +"+(level*3)
        };

        void Buildings(GuildPostcard c,TownBook t)
        {
            if(t.plazaLevel>0)
            {
                for(int i=0;i<TownBook.Plaza;i+=2)
                {
                    var row=c.Row("Facilities",90);
                    if(!c.Replacing)GuildMotion.Row(row,i/2);
                    for(int j=0;j<2;j++)
                    {
                        int id=i+j;
                        bool picked=id==building;
                        var slot=Half(row,"Facility",j);
                        slot.offsetMin+=Vector2.up*3;
                        slot.offsetMax-=Vector2.up*3;
                        var face=UiKit.Panel("Facility"+id,slot,picked?Night:new Color32(232,226,205,255),12);
                        UiKit.Fill(face.rectTransform);
                        Click(face,()=>{building=id;OpenDesk(Desk.Mill);});
                        ConstructionPortrait(slot,t,id,41,0,69);
                        c.Line(slot,"Name",TownBook.Places[id],145,16,122,37,23,picked?Cream:Ink);
                        string lv=t.Level(id)==0?"":"Lv."+t.Level(id);
                        c.Line(slot,"Rank",lv,231,16,58,37,19,picked?Warm:Jade,TextAnchor.MiddleRight);
                        if(t.Working(id)){
                            PlazaVillage.DecorAt(slot,"Clock",PlazaVillage.Hourglass,96,59,15);
                            workLabels[id]=c.Line(slot,"Remaining","",184,-17,143,34,22,picked?Warm:Jade);
                        }
                        else Ranks(slot,t.Level(id),89,-17,164,picked);
                    }
                }
            }
            int idNow=building,rank=t.Level(idNow),progress=profile.AugmentProgress;
            bool plaza=idNow==TownBook.Plaza,max=rank>=TownBook.Limit(idNow);
            var plan=t.Plan(idNow);
            c.Space(8);
            var step=c.Row("Promote",48);
            string name=plaza?"광장":TownBook.Places[idNow];
            bool single=plaza && (rank==0 || max);
            c.Line(step,"Target",name+(max?"  완성":"  Lv."+(rank+1)),single?280:134,0,single?560:265,47,27,Night,
                single?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft);
            if(plaza){
                int built=Math.Min(t.CompletedAt(plan.RequiredLevel),plan.RequiredSites);
                if(rank>0 && !max)c.Line(step,"Built",$"Lv.{plan.RequiredLevel} 이상 시설   {built} / {plan.RequiredSites}",407,0,302,47,23,
                    built>=plan.RequiredSites?Jade:Wine,TextAnchor.MiddleRight);
                var effect=c.Row("Project",46);
                c.Line(effect,"Next",max?"모든 시설 Lv.15 개방   ·   성문 체력 +"+TownBook.PlazaLife(rank):PlazaProjects[rank],280,0,554,46,24,Jade,TextAnchor.MiddleCenter);
            }
            else {
                if(!max)c.Line(step,"Plaza","광장 Lv."+plan.RequiredLevel+" 필요",422,0,265,46,22,
                    t.plazaLevel>=plan.RequiredLevel?Jade:Wine,TextAnchor.MiddleRight);
                var effect=c.Row("Benefit",46);
                c.Line(effect,"Effect",FacilityEffect(idNow,rank),132,0,252,46,23,Jade);
                if(!max){
                    c.Line(effect,"Arrow",GuildIcons.Arrow,282,0,41,43,26,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                    c.Line(effect,"Next",FacilityEffect(idNow,rank+1),427,0,250,46,23,Wine,TextAnchor.MiddleRight);
                }
            }

            if(t.Working(idNow))WorkActions(c,t,idNow);
            else if(!max)
            {
                if(rank>0 || !plaza)Bill(c,t,plan);
                if(t.Busy>=t.Crews)BookNote(c,"Required","건설팀이 모두 공사 중입니다");
                else if(progress<plan.Chapter)BookNote(c,"Required","원정 "+plan.Chapter+"장 돌파 후 증축");
                else if(!plaza && t.plazaLevel<plan.RequiredLevel)
                    BookAction(c,"VisitSquare","광장 증축 보기",()=>{building=TownBook.Plaza;OpenDesk(Desk.Mill);},false);
                else if(plaza && !t.CanStart(idNow,progress))
                {
                    int next=-1;
                    for(int i=0;i<TownBook.Plaza;i++)
                        if(!t.Working(i) && t.Level(i)<plan.RequiredLevel && (next<0 || t.Level(i)>t.Level(next)))next=i;
                    if(next<0)BookNote(c,"Required","필요한 시설을 짓고 있습니다");
                    else BookAction(c,"NextSite",TownBook.Places[next]+(t.Level(next)==0?" 짓기":" 증축 보기")+"  ›",
                        ()=>{building=next;OpenDesk(Desk.Mill);},false);
                }
                else if(!t.CanPay(idNow,profile.Gold))FindMaterials(c,t,plan);
                else {
                    c.Space(ActionGap);
                    var build=TimedAction(c,c.Row("BuildFacilityLine",76),"BuildFacility",rank==0?"건설":"증축",plan.Seconds);
                    build.onClick.AddListener(()=>StartConstruction(c,idNow,rank));
                }
            }
            if(idNow==3 && rank>0)BookAction(c,"AtLab","룬 연구소",()=>OpenDesk(Desk.Studies),false);
            if(rank>0 && (idNow==0 || idNow==4 || idNow==5))
                BookAction(c,"AtDock","수확과 교역",()=>OpenDesk(Desk.Dock),false);
            UpdateWorkLabels(t,TownBook.ClockMs);
        }

        static Button TimedAction(GuildPostcard card,RectTransform row,string id,string caption,int seconds)
        {
            var button=card.Button(row,id,caption,true);
            var name=button.GetComponentInChildren<Text>();
            int size=name.fontSize;
            var glass=PlazaVillage.Part(button.transform,"Clock",PlazaVillage.Decor,PlazaVillage.Hourglass);
            var time=card.Words("Duration",button.transform,TownBook.Timer(seconds),size,Night,TextAnchor.MiddleCenter);
            time.alignByGeometry=true;
            // Centre the label and illustrated clock as one group, including longer multi-day jobs.
            float a=Mathf.Ceil(name.preferredWidth)+4,b=Mathf.Ceil(time.preferredWidth)+4;
            const float gap=20,w=24;
            float x=-(a+gap+w+6+b)*.5f;
            Pin(name.rectTransform,x+a*.5f,1,a,48,.5f);
            Pin(glass.rectTransform,x+a+gap+w*.5f,1,w,w*glass.uvRect.height/glass.uvRect.width,.5f);
            Pin(time.rectTransform,-x-b*.5f,1,b,48,.5f);
            return button;
        }

        void Bill(GuildPostcard c,TownBook t,TownPlan plan)
        {
            var row=c.Row("Price",102);
            int columns=plan.Cost.Crystal>0?4:plan.Cost.Wood>0?3:1;
            float stride=560f/columns;
            void Quote(Supply item,string label,int have,int need)
            {
                float x=stride*((int)item+.5f);
                if(columns==1){
                    var coin=Goods(row,item,102,0,56);
                    if(have<need)GuildIcons.MarkShort(coin,56);
                    c.Line(row,"Gold",have.ToString("N0")+" / "+need,310,0,338,54,27,have>=need?Jade:GuildIcons.ShortInk,TextAnchor.MiddleCenter);
                    return;
                }
                if(item!=Supply.Gold)Plate(row,"Divider",x-stride/2,0,2,63,new Color32(201,180,147,148));
                var icon=Goods(row,item,x-32,22,39);
                if(have<need)GuildIcons.MarkShort(icon,39);
                c.Line(row,"Material",label,x+21,22,67,39,21,Ink,TextAnchor.MiddleCenter);
                var quote=c.Line(row,"Price"+item,have.ToString("N0")+" / "+need.ToString("N0"),x,-19,stride-6,39,22,have>=need?Jade:GuildIcons.ShortInk,TextAnchor.MiddleCenter);
                if(quote.preferredWidth>stride-7){
                    quote.text=have.ToString("N0")+"/"+need.ToString("N0");
                    if(quote.preferredWidth>stride-7 && have>=100000)
                        quote.text=(have/10000)+"만+ / "+need.ToString("N0");
                }
            }
            Quote(Supply.Gold,"금화",profile.Gold,plan.Gold);
            if(columns<2)return;
            Quote(Supply.Wood,"목재",t.timber,plan.Cost.Wood);
            Quote(Supply.Stone,"석재",t.masonry,plan.Cost.Stone);
            if(columns==4)Quote(Supply.Star,"별결정",t.starCrystals,plan.Cost.Crystal);
        }

        void FindMaterials(GuildPostcard c,TownBook t,TownPlan plan)
        {
            bool star=t.starCrystals<plan.Cost.Crystal,stone=t.masonry<plan.Cost.Stone,wood=t.timber<plan.Cost.Wood;
            int mode=star?WorkshopDungeon.Glasshouse:stone?WorkshopDungeon.Lockyard:wood?WorkshopDungeon.Garden:1;
            string material=star?"별결정":stone?"석재":wood?"목재":"금화";
            // Early dungeons also drop construction materials, before the dedicated workshops open.
            if(!profile.HasDungeon(mode))mode=star?Belfry.Mode:stone && profile.HasDungeon(2)?2:1;
            bool open=profile.HasDungeon(mode);
            string destination=DungeonChallenge.Name(mode)+(open?"  ›":"");
            var action=BookAction(c,"FindMaterials",material+" 얻기   ·   "+destination,()=>{
                if(!c || overlay!=c.transform || leaving || MenuTileWipe.Playing)return;
                OpenDungeonShortcut(mode);
            },open);
            if(!open)MarkBlocked(action);
        }

        void WorkActions(GuildPostcard c,TownBook t,int id)
        {
            long due=t.constructionDue[id];
            string caption="공사 현장 보기";
            if(t.Seconds(id)>=3600 && due<=DateTime.MaxValue.Ticks/TimeSpan.TicksPerMillisecond)
            {
                var finish=new DateTime(due*TimeSpan.TicksPerMillisecond,DateTimeKind.Utc).ToLocalTime();
                caption=$"{GuildIcons.Clock} {finish:MM.dd  HH:mm} 완공 예정   ·   현장 보기";
            }
            BookAction(c,"ViewWork",caption,DismissPlaza,t.boosts==0);
            if(t.boosts>0)
            {
                c.Space(8);
                var row=c.Row("Shorten",74);
                int left=t.TimeLeft(id,TownBook.ClockMs);
                ticketBand=TicketBand(left);
                int batch=Math.Min(4,Math.Min(t.boosts,ticketBand));
                void Offer(int count,RectTransform slot){
                    int seconds=count*TownBook.BoostMinutes*60;
                    string action=left<=seconds?"즉시 완공":$"단축  {GuildIcons.Clock} {TownBook.Timer(seconds)}";
                    var button=c.Button(slot,"Boost"+count,$"{action}   {GuildIcons.Speed} ×{count}",count==1);
                    button.onClick.AddListener(()=>{
                        if(!c || overlay!=c.transform || leaving)return;
                        if(profile.Accelerate(id,due,count))
                        {
                            if(!t.Working(id)){DismissPlaza();Refresh();return;}
                            GameSfx.Play("Guild/improve",.62f);
                            if(plazaVillage)plazaVillage.SetTown(t);
                        }
                        OpenDesk(Desk.Mill);
                    });
                }
                Offer(1,batch>1?Half(row,"One",0):row);
                if(batch>1)Offer(batch,Half(row,"Batch",1));
            }
            BookNote(c,"Source",$"{GuildIcons.Speed} ×1   {GuildIcons.Clock} {TownBook.Timer(TownBook.BoostMinutes*60)}   ·   원정 {t.boostRooms}/{TownBook.RoomsPerBoost}   ·   일일 의뢰 +{TownBook.DailyBoosts}");
        }

        void StartConstruction(GuildPostcard card,int id,int rank)
        {
            if(!card || overlay!=card.transform || profile.Town.Level(id)!=rank || profile.Town.Working(id))return;
            if(!WithCue(profile.Improve(id),rank==0?"Guild/build":"Guild/improve")){
                int deficit=profile.Town.Plan(id).Gold-profile.Gold;
                OpenDesk(Desk.Mill,deficit>0?$"{GuildIcons.LowGold} {deficit:N0} 부족":"건설 조건을 확인하세요");
                return;
            }
            PlayJournal.Update(d=>d.builds++);
            DismissPlaza();
            Refresh();
        }
    }
}
