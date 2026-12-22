using System;

namespace SevenBells
{
    internal static partial class PlayJournal
    {
        // Sparse daily room totals only. The short-lived links below never enter the save or report.
        [Serializable] internal sealed class Area
        {
            public int mode,stage,route,room,passes,losses,leaves,retries,recovered;
        }

        internal sealed class Activity
        {
            int mode,stage,route,lastClear,shortageUid,shortageMode;
            double lostAt;
            Day started,shortageDay;
            Area lastLoss,retrying;
            bool fresh,entered;

            internal void Reset()
            {
                started=shortageDay=null;
                lastLoss=retrying=null;
                entered=false;
                shortageUid=0;
            }

            Area At(Day day,int room)
            {
                var area=day.areas.Find(a=>a.mode==mode && a.stage==stage && a.route==route && a.room==room);
                if(area!=null)return area;
                area=new Area{mode=mode,stage=stage,route=route,room=room};
                day.areas.Add(area);
                return area;
            }

            internal void Start(Day day,int kind,int level,bool resumed,double now,int dungeon=0)
            {
                started=day;
                mode=kind;
                route=dungeon;
                stage=kind==0?level+1:level;
                lastClear=0;
                day.starts++;day.visits[mode]++;
                fresh=mode==0 && !resumed;
                if(mode==0){
                    day.attempts++;
                    if(fresh)day.freshRuns++;else day.resumedRuns++;
                }
                if(shortageDay!=null && !entered && mode==shortageMode){
                    entered=true;
                    shortageDay.routeEntries++;
                }
                // Only the next actual battle qualifies. Returning through the plaza is allowed.
                retrying=null;
                if(lastLoss!=null && lastLoss.mode==mode && lastLoss.stage==stage && lastLoss.route==route && now>=lostAt && now-lostAt<=60){
                    day.fastRetries++;
                    retrying=lastLoss;
                    retrying.retries++;
                }
                lastLoss=null;
            }

            internal void Clear(Day day,int room)
            {
                if(started==null || room<=lastClear)return;
                lastClear=room;
                At(day,room).passes++;
                if(mode==0 && room==3){
                    day.third++;
                    if(fresh)started.freshThird++;
                }
                // Charge a recovery to the failed room and day even across midnight.
                if(retrying!=null && retrying.room==room){
                    retrying.recovered++;
                    retrying=null;
                }
            }

            internal void End(Day day,int room,bool won,bool abandoned,double now)
            {
                if(started==null)return;
                if(won){day.wins++;day.clears[mode]++;}
                else if(abandoned){
                    day.abandoned++;
                    if(room>lastClear)At(day,room).leaves++;
                }else{
                    day.losses++;
                    lastLoss=At(day,room);
                    lastLoss.losses++;
                    lostAt=now;
                }
                started=null;
                retrying=null;
            }

            internal void Shortage(Day day,int uid,int dungeon)
            {
                shortageDay=day;shortageUid=uid;shortageMode=dungeon;entered=false;
                day.shortages++;
                if(dungeon==1)day.goldRoutes++;
                if(dungeon==2)day.stoneRoutes++;
            }

            internal void Upgrade(Day day,int uid)
            {
                day.gearUpgrades++;
                if(shortageDay==null || uid!=shortageUid)return;
                day.upgrades++;
                if(entered)shortageDay.routeUpgrades++;
                shortageDay=null;
            }
        }
    }
}
