#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    internal static class VillageConstructionRegression
    {
        static void CheckReminders()
        {
            void Require(bool ok,string reason)
            {
                if(!ok)throw new InvalidOperationException("Town reminders / "+reason);
            }
            var profile=ExpeditionProfile.FromJson("");
            var town=profile.Town;
            var instant=new DateTimeOffset(2026,12,21,0,0,0,TimeSpan.Zero);
            long start=instant.Ticks/TimeSpan.TicksPerMillisecond, unix=instant.ToUnixTimeMilliseconds();
            long storage=TownBook.MillStorageMinutes*60000L;
            Require(TownReminders.Plan(profile,start,false).Length==0,"empty town");
            town.day=0;
            town.plazaLevel=1;
            town.millMinute=start/60000;
            town.constructionDue[0]=start+180123;
            var first=TownReminders.Plan(profile,start,false);
            Require(first.Length==2 && first[0].id==1 && first[0].unixMs==unix+180123 &&
                first[1].id==20 && first[1].unixMs==unix+180000+storage,"first build and minute rounding");
            Require(town.day==0 && town.facilities[0]==0 && town.constructionDue[0]==start+180123,"read only");
            Require(profile.ResolveConstruction(start+180123),"resolve first mill");
            var active=TownReminders.Plan(profile,start+180123,false);
            Require(active.Length==1 && active[0].unixMs==first[1].unixMs &&
                active[0].body.Contains(town.MillIncome(TownBook.MillStorageMinutes).ToString()),"production rate");

            long next=start+180000+storage-60000;
            town.facilities[4]=1;
            town.dispatchDue=next/60000+120;
            town.constructionDue[0]=next+600000;
            var split=TownReminders.Plan(profile,next,true);
            Require(split.Select(r=>r.id).SequenceEqual(new[]{21,1,22,20}) &&
                split[0].unixMs==first[1].unixMs && split[2].unixMs==split[0].unixMs+119*60000 &&
                split[3].unixMs==split[1].unixMs+storage && split[1].title.Contains("Watermill"),"split and dispatch");
            Require(split[0].expiresUnixMs==split[1].unixMs && split.Skip(1).All(r=>r.expiresUnixMs==0),
                "pre-upgrade gold expires at automatic collection");
            town.constructionDue[0]=next+60000;
            Require(TownReminders.Plan(profile,next,false).Select(r=>r.id).SequenceEqual(new[]{1,22,20}),
                "old cap at exact upgrade is auto-collected");
            Require(TownReminders.Plan(profile,next+60000+storage,false).Length==0,"no overdue alerts");
        }

        // Run entirely in memory. Never call Load, Improve or FinishConstruction on an editor save.
        [UnityEditor.MenuItem("Seven Bells/검증/광장 건설과 오프라인 완공")]
        internal static void Run()
        {
            void Require(bool ok,string reason)
            {
                if(!ok)throw new InvalidOperationException(reason);
            }
            int plaza=TownBook.Plaza;
            CheckReminders();
            var profile=ExpeditionProfile.FromJson("");
            var town=profile.Town;
            long start=TownBook.ClockMs+600000;
            Require(town.plazaLevel==0 && town.BuiltCount==0 && !town.CanStart(0,20),"Empty riverbank");
            Require(town.Crews==2 && town.CanStart(plaza,0) && town.Seconds(plaza)==120,"First build");
            Require(!town.CanStart(-1,20) && !town.CanStart(plaza+1,20),"Invalid plot");
            Require(TownBook.Timer(86400)=="1일 00:00" && TownBook.Timer(86399)=="23:59:59","Day rollover");
            Require(TownBook.Timer(town.Seconds(plaza))=="02:00" && TownBook.Timer(1)=="00:01" &&
                TownBook.Timer(0)=="00:00","First build and countdown");
            Require(TownBook.Timer(3599)=="59:59" && TownBook.Timer(3600)=="01:00:00" &&
                TownBook.Timer(216000)=="2일 12:00","Clock format");

            var mill=ExpeditionProfile.FromJson("").Town;
            for(int level=1;level<=TownBook.MaxRank;level++){
                mill.facilities[0]=level;
                int first=(TownBook.MillMinutes+level-1)/level;
                Require(mill.MillIncome(first-1)==0 && mill.MillIncome(first)>0,"First mill claim "+level);
                Require(mill.MillIncome(TownBook.MillMinutes)==level && mill.MillIncome(60)==6*level,"Mill rate "+level);
                Require(mill.MillIncome(1440)==72*level && mill.MillIncome(-1)==0,"Mill storage "+level);
            }

            // Reach all 140 completions from an empty profile using the production gates.
            int gold=257500;
            town.Receive(new TownSupplies(9813,7596,551));
            long clock=start;
            var previousDuration=new int[plaza+1];
            for(int step=0;step<140;step++)
            {
                int id=plaza;
                while(id>=0 && !town.CanStart(id,20))id--;
                Require(id>=0,"Locked progression at "+step);
                int old=town.Level(id);
                var plan=town.Plan(id);
                Require(plan.Seconds>=previousDuration[id] && plan.Seconds>0,"Non-monotone price time");
                previousDuration[id]=plan.Seconds;
                if(id==plaza && old==19)Require(plan.Seconds==604800 && plan.RequiredSites==8 && plan.RequiredLevel==14,"Final requirements");
                if(plan.Chapter>0)Require(!town.CanStart(id,plan.Chapter-1),"Early chapter");
                if(id==plaza && old>0){
                    int[] saved=town.facilities;
                    town.facilities=new int[plaza];
                    for(int i=0;i<plan.RequiredSites;i++)town.facilities[i]=plan.RequiredLevel;
                    Require(town.CanStart(id,plan.Chapter),"Exact site requirement");
                    town.facilities[0]--;
                    Require(!town.CanStart(id,20),"Incomplete site");
                    town.facilities=saved;
                }else if(id!=plaza){
                    int saved=town.plazaLevel;
                    town.plazaLevel=plan.RequiredLevel-1;
                    Require(!town.CanStart(id,20),"Incomplete plaza");
                    town.plazaLevel=saved;
                }
                var stock=town.Stock;
                int coins=gold;
                if(plan.Gold>0){
                    int poor=plan.Gold-1;
                    Require(!town.Schedule(id,20,clock,ref poor) && poor==plan.Gold-1,"Missing gold");
                }
                void Reject(ref int held,int amount)
                {
                    if(amount==0)return;
                    int restore=held;
                    held=amount-1;
                    Require(!town.Schedule(id,20,clock,ref gold) && !town.Working(id) &&
                        gold==coins && held==amount-1,"Partial payment");
                    held=restore;
                }
                Reject(ref town.timber,plan.Cost.Wood);
                Reject(ref town.masonry,plan.Cost.Stone);
                Reject(ref town.starCrystals,plan.Cost.Crystal);
                Require(town.Schedule(id,plan.Chapter,clock,ref gold),"Start "+step);
                Require(!town.Schedule(id,20,clock,ref gold) && town.Level(id)==old,"Double start");
                Require(coins-gold==plan.Gold && stock.Wood-town.timber==plan.Cost.Wood &&
                    stock.Stone-town.masonry==plan.Cost.Stone && stock.Crystal-town.starCrystals==plan.Cost.Crystal,"Costs");
                long due=clock+1000L*plan.Seconds;
                Require(town.constructionDue[id]==due && town.TimeLeft(id,due-1)==1 && town.TimeLeft(id,due)==0,"Deadline");
                Require(Mathf.Approximately(town.Fraction(id,clock+500L*plan.Seconds),.5f),"Fraction");
                Require(!profile.ResolveConstruction(due-1) && profile.ResolveConstruction(due) && !profile.ResolveConstruction(due),"Apply once");
                clock=due;
                Require(town.Level(id)==old+1 && town.Busy==0,"Finish "+step);
                Require(town.TakeCompletion(id)==old+1 && town.TakeCompletion(id)==0,"Announce once "+step);
            }
            Require(gold==0 && !town.Stock.Any && clock-start==409261L*60000,"Total balance");
            for(int i=0;i<=plaza;i++)Require(town.Level(i)==TownBook.Limit(i) && !town.CanStart(i,20) && town.Seconds(i)==0,"Rank cap");
            Require(town.Crews==4 && TownBook.MaxPlaza==20 && TownBook.MaxRank==15,"Limits");
            Debug.Log("PASS 140 work orders, chapter and facility gates, costs, deadlines and rank limits");

            foreach(int level in new[]{1,5,6,11,12,20})
            {
                var sample=ExpeditionProfile.FromJson("");
                var t=sample.Town;t.plazaLevel=level;
                int limit=level<6?2:level<12?3:4;
                int money=5000;
                for(int slot=0;slot<limit;slot++)Require(t.Schedule(slot,20,start,ref money),"Crew missing");
                Require(t.Busy==limit && !t.Schedule(limit,20,start,ref money),"Crew overrun");
                long due=t.constructionDue[0];
                Require(!t.Shorten(0,due,start,1),"Missing boost");
                t.boosts=5;
                Require(!t.Shorten(0,due+1,start,1) && !t.Shorten(0,due,due,1) &&
                    !t.Shorten(0,due,start-60000,1) && !t.Shorten(0,due,start,2) && !t.Shorten(0,due,start,0),"Stale or surplus tickets");
                Require(t.Shorten(0,due,start,1) && !t.Shorten(0,due,start,1) && t.boosts==4,"Ticket debit");
                Require(sample.ResolveConstruction(start) && t.Busy==limit-1 && t.Schedule(limit,20,start,ref money),"Reuse crew");
                Require(sample.ResolveConstruction(due) && t.Busy==0,"Simultaneous finish");
                for(int i=0;i<=limit;i++)Require(t.TakeCompletion(i)==1,"Accelerated and concurrent completions");
            }
            var crowded=ExpeditionProfile.FromJson("");
            crowded.Town.plazaLevel=7;
            for(int i=0;i<=plaza;i++){
                if(i<plaza)crowded.Town.facilities[i]=7;
                crowded.Town.constructionDue[i]=start+3600000;
                crowded.Town.constructionSeconds[i]=i==plaza?345600:172800;
            }
            crowded=ExpeditionProfile.FromJson(JsonUtility.ToJson(crowded));
            Require(crowded.Town.Busy==9 && crowded.Town.Seconds(plaza)==345600 &&
                crowded.Town.Seconds(0)==172800 && crowded.Town.TimeLeft(plaza,start)==3600,"Legacy crew cap");
            Require(TownReminders.Plan(crowded,start,false).Take(9).Select(r=>r.id).SequenceEqual(Enumerable.Range(1,9)),
                "Simultaneous construction reminders");
            Require(crowded.ResolveConstruction(start+3600000) && crowded.Town.Busy==0 && crowded.Town.Warehouse==64 &&
                crowded.Town.plazaLevel==8,"Grandfathered jobs");

            // Very old towns had no duration snapshot. Recover it without extending the deadline.
            var legacy=ExpeditionProfile.FromJson("");
            long now=TownBook.ClockMs;
            legacy.Town.plazaLevel=7;
            legacy.Town.constructionDue[plaza]=now+3600000;
            legacy.Town.constructionSeconds=null;
            legacy=ExpeditionProfile.FromJson(JsonUtility.ToJson(legacy));
            Require(legacy.Town.Seconds(plaza)==7200 && legacy.Town.TimeLeft(plaza,now)==3600,"Preserve original duration");
            Require(Mathf.Approximately(legacy.Town.Fraction(plaza,now),.5f),"Preserve progress");
            Require(legacy.ResolveConstruction(now+3600000) && legacy.Town.Level(plaza)==8 &&
                legacy.Town.constructionSeconds[plaza]==0,"Complete original deadline");

            var previous=ExpeditionProfile.FromJson("");
            previous.Town.constructionDue=null;
            previous.Town.pendingCompletions=null;
            previous.Town.facilities[0]=1;
            previous.Town.facilities[6]=3;
            previous=ExpeditionProfile.FromJson(JsonUtility.ToJson(previous));
            Require(previous.Town.plazaLevel==1 && previous.Town.Level(6)==3,"Legacy town");
            Require(previous.Town.TakeCompletion(plaza)==0 && previous.Town.TakeCompletion(6)==0,"No legacy celebration");
            int before=previous.Gold;
            long minute=TownBook.Now;
            previous.Town.millMinute=minute-60;
            previous.Town.constructionDue[0]=(minute-30)*60000;
            for(int pass=0;pass<2;pass++)
            {
                previous=ExpeditionProfile.FromJson(JsonUtility.ToJson(previous));
                Require(previous.Gold==before+3 && previous.Town.MillGold==6 && previous.Town.Level(0)==2,"Offline split");
            }
            Require(previous.Town.TakeCompletion(0)==2,"Offline announcement survived reload");
            previous=ExpeditionProfile.FromJson(JsonUtility.ToJson(previous));
            Require(previous.Town.TakeCompletion(0)==0,"Already seen offline announcement");
            crowded.Town.constructionDue[0]=start+4000000;
            Require(crowded.ResolveConstruction(start+4000000),"Another completion before returning");
            crowded=ExpeditionProfile.FromJson(JsonUtility.ToJson(crowded));
            for(int i=0;i<=plaza;i++)Require(crowded.Town.TakeCompletion(i)==8,"Saved concurrent announcements");
            Require(crowded.Town.TakeCompletion(0)==9 && crowded.Town.TakeCompletion(0)==0,"Announce in rank order");
            Debug.Log("PASS crew limits, boost safety, concurrent legacy jobs, migration and mill earnings");

            // A deterministic pacing model, not a claim about player retention. Two visits
            // 12h apart. Run the same cost, crew, offline and speed-ticket logic as the game.
            void Estimate(int rewards,int daysPerChapter)
            {
                var model=ExpeditionProfile.FromJson("");
                var t=model.Town;
                int funds=model.Gold,claimed=model.Gold,plazaDay=0;
                var cleared=new int[DungeonChallenge.Count+1];
                t.millMinute=start/60000;
                for(int session=0;session<730;session++)
                {
                    long at=start+session*43200000L;
                    int day=session/2,chapter=Math.Min(20,1+day/daysPerChapter),region=chapter-1;
                    model.ResolveConstruction(at);
                    funds+=model.Gold-claimed;claimed=model.Gold;
                    funds+=(int)(Math.Clamp(at/60000-t.millMinute,0L,720L)*t.facilities[0]/10);
                    t.millMinute=at/60000;
                    if(session%2==0)
                    {
                        int proceeds=0;
                        for(int room=1;room<=20;room++){
                            proceeds+=RegionalEncounter.Get(region,room).silver;
                            t.RecordRound();
                        }
                        t.Receive(new TownSupplies(boost:TownBook.DailyBoosts));
                        // Model a completed chapter before today's dungeon visits. Newly
                        // opened destinations still have to clear stage one first.
                        var open=Enumerable.Range(1,DungeonChallenge.Count)
                            .Where(m=>JourneyGuide.At(JourneyGuide.Dungeon(m)).Chapter<=chapter).ToList();
                        int vault=0,bells=0;
                        for(int n=0;n<rewards && open.Count>0;n++)
                        {
                            int mode=open[(day*3+n)%open.Count];
                            int stage=Math.Min(cleared[mode]+1,Math.Min(DungeonChallenge.Limit(mode),1+day/12));
                            t.Receive(TownSupplies.Dungeon(mode,stage));
                            if(mode==Belfry.Mode){
                                proceeds+=Belfry.Silver(stage,0);
                                if(++bells>=Belfry.FreeEntries)open.Remove(mode);
                            }
                            else if(ExpeditionProfile.PaysSilver(mode)){
                                int amount=ExpeditionProfile.DungeonPayout(mode,region,stage);
                                if(mode==1 && ++vault>3 && stage<=cleared[mode])amount=Math.Max(1,amount/4);
                                proceeds+=amount;
                            }
                            cleared[mode]=stage;
                        }
                        funds+=proceeds*4/5; // reserve 20% of combat income for other systems
                    }
                    for(int step=0;step<300;step++)
                    {
                        if(t.plazaLevel==20 && plazaDay==0)plazaDay=day+1;
                        if(t.Warehouse==120 && t.plazaLevel==20)
                        {
                            Debug.Log($"PACE daily rewards {rewards}, chapter interval {daysPerChapter}, plaza day {plazaDay}, all day {day+1}");
                            return;
                        }
                        if(t.Schedule(plaza,chapter,at,ref funds))continue;
                        bool started=false;
                        for(int id=0;id<plaza;id++)if(t.Schedule(id,chapter,at,ref funds)){started=true;break;}
                        if(started)continue;
                        if(t.boosts==0 || t.Busy==0)break;
                        int next=plaza;
                        if(!t.Working(next))
                            for(int id=0;id<plaza;id++)
                                if(t.Working(id) && (!t.Working(next) || t.constructionDue[id]<t.constructionDue[next]))next=id;
                        int use=Math.Min(Math.Min(4,t.boosts),1+(t.TimeLeft(next,at)-1)/(TownBook.BoostMinutes*60));
                        Require(t.Shorten(next,t.constructionDue[next],at,use),"Apply boosts");
                        model.ResolveConstruction(at);
                    }
                }
                throw new InvalidOperationException("Unreachable endgame");
            }
            Estimate(6,7);Estimate(8,5);Estimate(12,3);Estimate(16,2);
        }
    }
}
#endif
