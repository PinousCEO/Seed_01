using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        int studyElement;
        static readonly Color32[] RuneMetal={
            new(246,139,84,255),new(103,207,247,255),new(184,142,255,255),
            new(172,219,107,255),new(251,203,76,255)
        };
        void Studies(GuildPostcard c,TownBook t,bool researched)
        {
            int lab=t.facilities[3],element=studyElement,rank=t.research[element];
            int limit=TownBook.MaxRank;
            var orbit=c.Row("Orbit",448);
            UiKit.Fill(GuildPostcardGraphic.Make("StarMap",orbit,GuildPostcardGraphic.Print.Orbit).rectTransform);
            c.Line(orbit,"Focus",HeroWeave.Elements[element],0,34,127,42,26,Color.white,TextAnchor.MiddleCenter,.5f);
            var damage=c.Line(orbit,"Damage","+"+TownBook.PercentBonus(rank)+"%",0,-7,145,53,36,Warm,TextAnchor.MiddleCenter,.5f);
            if(researched)GuildMotion.Pulse(damage.rectTransform,.13f,.31f,.38f);
            c.Line(orbit,"Kind","기본탄",0,-47,115,36,20,Cream,TextAnchor.MiddleCenter,.5f);
            for(int n=0;n<5;n++){
                int id=n;
                bool on=element==id;
                var p=GuildPostcardGraphic.ElementPoint(n);
                var socket=Box(orbit,"Socket",p.x,p.y,115,132,.5f);
                float size=on?105:87;
                var rim=GuildPostcardGraphic.Make("Setting",socket,GuildPostcardGraphic.Print.Setting,on?Warm:new Color32(111,142,162,255));
                Pin(rim.rectTransform,0,9,size,size,.5f);
                var stone=Badge(socket,WatermillArt.Rune(id),0,10,size*.76f,.5f);
                if(on){
                    GuildMotion.Pulse(stone.rectTransform,.14f,.055f,.26f);
                    if(researched)GuildGlint.Scatter(stone.rectTransform,.16f);
                }
                var score=Plate(socket,"Level",0,-40,80,34,on?Warm:Night,.5f);
                var text=c.Words("Value",score,"Lv."+t.research[n],21,on?Night:Color.white,TextAnchor.MiddleCenter);
                text.alignByGeometry=true;
                if(on)foreach(int sign in new[]{1,-1}){
                    var star=GuildPostcardGraphic.Make("Glow",socket,GuildPostcardGraphic.Print.Spark,RuneMetal[id]);
                    Pin(star.rectTransform,sign*47,sign*29+12,20,20,.5f);
                }
                Press(socket,"Element"+id,()=>{if(!on){studyElement=id;OpenDesk(Desk.Studies);}});
            }
            c.Space(15);
            var step=c.Row("StudyStep",73);
            c.Line(step,"Name","연구소  Lv."+lab,94,0,179,52,26,Night);
            Ranks(step,rank,198,0,160,false);
            string delta=rank>=limit?"완료":"+"+TownBook.PercentBonus(rank)+"% "+GuildIcons.Arrow+" +"+TownBook.PercentBonus(rank+1)+"%";
            c.Line(step,"Bonus",delta,459,0,192,52,24,Jade,TextAnchor.MiddleRight);
            if(rank<lab){
                int cost=TownBook.StudyPrice(rank);
                BookAction(c,"Study"+element,$"{HeroWeave.Elements[element]} 연구   ·   {GuildIcons.StoneCost(cost,profile.Stones)}",()=>{
                    bool paid=WithCue(profile.Research(element),"Guild/research");
                    OpenDesk(Desk.Studies,paid?"기본탄 피해 +"+TownBook.PercentBonus(rank+1)+"%":
                        profile.Stones<cost?$"{GuildIcons.LowStones} {cost-profile.Stones:N0} 부족":"연구 조건을 확인하세요",paid);
                },profile.Stones>=cost);
            }
            else if(lab<limit)BookAction(c,"ExpandLab",lab==0?"룬 연구소 짓기":"연구소 Lv."+(lab+1)+" 증축 보기",()=>{building=3;OpenDesk(Desk.Mill);});
        }

        void SeasonHeading(GuildPostcard c,TownBook t)
        {
            var head=c.Banner("SeasonScenery",189);
            Scene(head,Painting("garden"),BannerWidth,189,.77f,.66f);
            var date=new DateTime((long)(t.season+1)*28*TimeSpan.TicksPerDay);
            c.Line(head,"Title","시즌 여행첩",Margin+153,38,306,69,43,Color.white);
            c.Line(head,"Next",date.ToString("M월 d일")+" 새 시즌",Margin+144,-31,288,49,26,Warm);
            c.More(Box(head,"Details",-43,47,78,78,1),"MilestoneHelp","시즌 여행첩",
                "원정과 던전을 직접 돌파하면 방마다 별 1개, 마지막 방은 4개를 얻습니다. 주간 의뢰를 마치면 별 6개를 받습니다.\n\n4주마다 새 여행첩이 열립니다. 새 시즌 전에 보상을 받아 주세요.");
        }
        void SeasonTrail(GuildPostcard c,TownBook t)
        {
            int period=t.season;
            var progress=c.Row("Progress",78);
            Badge(progress,WatermillArt.Rune(5),38,0,60);
            c.Line(progress,"Stars",GuildPostcard.Progress(Math.Min(70,t.seasonXP),70),167,0,176,56,33,Night);
            int pending=Pending(t,Desk.Gift);
            int next=Math.Min(70,(t.seasonXP/10+1)*10);
            c.Line(progress,"Next",pending>0?"보상 "+pending+"개":t.seasonXP>=70?"여행 완료":$"다음까지 {GuildIcons.Star} {next-t.seasonXP}",412,0,274,50,25,Wine,TextAnchor.MiddleRight);
            var map=c.Row("Trail",352);
            UiKit.Fill(GuildPostcardGraphic.Make("Path",map,GuildPostcardGraphic.Print.Arc,new Color32(165,134,93,210)).rectTransform);
            var rewards=new List<int>();
            for(int k=0;k<7;k++){
                int id=k,goal=(id+1)*10;
                bool claimed=(t.seasonMask&(1<<id))!=0,ready=!claimed && t.seasonXP>=goal;
                bool gold=id%2==1;
                var p=GuildPostcardGraphic.Waypoint(id);
                var node=Box(map,"Reward",p.x,p.y,119,152,.5f);
                if(ready){
                    var light=GuildPostcardGraphic.Make("Shine",node,GuildPostcardGraphic.Print.Display,new Color32(224,153,57,255));
                    Pin(light.rectTransform,0,7,128,128,.5f);
                }
                var medallion=GuildPostcardGraphic.Make("Milestone",node,GuildPostcardGraphic.Print.Setting,claimed?Jade:ready?Warm:new Color32(162,170,163,255));
                Pin(medallion.rectTransform,0,9,102,102,.5f);
                var reward=Badge(node,ShopIcon(gold?"CoinStack":"ShopKey"),0,17,61,.5f);
                if(ready)GuildMotion.Enter(reward.rectTransform,Vector2.down*9,.53f,.095f+k*.047f,.29f);
                if(!ready && !claimed)reward.color=new Color(.83f,.85f,.88f,1);
                c.Line(node,"Prize",gold?"+80":"+1",0,-20,90,30,20,Cream,TextAnchor.MiddleCenter,.5f);
                string state=claimed?"완료":ready?"받기":goal.ToString();
                if(ready){
                    rewards.Add(id);
                }else if(!claimed)Badge(node,WatermillArt.Rune(5),-20,-60,26,.5f);
                c.Line(node,"State",state,claimed||ready?0:15,-60,84,34,ready?25:22,claimed?Jade:ready?Wine:Night,TextAnchor.MiddleCenter,.5f);
                if(ready)Press(node,"Milestone"+id,()=>Collect(new[]{id}));
            }
            void Collect(IEnumerable<int> ids)
            {
                int keys=0,gold=0;
                foreach(int i in ids)if(profile.Earn(1,i,period)){
                    if(i%2==1)gold+=80;else keys++;
                }
                if(keys+gold>0)GameSfx.Play("Guild/claim",.6f);
                var result=new List<string>();
                if(keys>0)result.Add($"{GuildIcons.Keys} +{keys}");
                if(gold>0)result.Add($"{GuildIcons.Gold} +{gold:N0}");
                OpenDesk(Desk.Gift,result.Count==0?"기록을 확인하세요":string.Join("    ",result));
            }
            if(rewards.Count>1)BookAction(c,"TakeMilestones","모두 받기",()=>Collect(rewards));
            BookAction(c,"WeeklyOrders","주간 의뢰",()=>OpenDesk(Desk.Dispatches),false);
        }
    }
}
