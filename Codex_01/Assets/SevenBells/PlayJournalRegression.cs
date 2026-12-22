#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SevenBells
{
    // Exercise the counters with an injected clock. Never touches PlayerPrefs or a player's files.
    internal static class PlayJournalRegression
    {
        [MenuItem("Seven Bells/검증/플레이 통계 집계")]
        internal static void Check()
        {
            void Expect(bool ok,string name)
            {
                if(!ok)throw new InvalidOperationException("PlayJournal regression: "+name);
            }
            var a=new PlayJournal.Activity();
            var first=new PlayJournal.Day{date=1};
            var next=new PlayJournal.Day{date=2};
            a.Start(first,0,0,false,1);
            a.Clear(first,1);
            a.Clear(first,2);
            a.Clear(next,3);
            a.Clear(next,3);
            a.End(next,4,false,false,10);
            a.End(next,4,false,true,11);
            Expect(first.freshThird==1 && next.third==1 && next.losses==1 && next.abandoned==0,"midnight or duplicate outcome");
            a.Start(next,0,0,true,70);
            a.Clear(next,4);
            a.End(next,5,false,true,80);
            var room=next.areas.Single(r=>r.room==4);
            Expect(room.stage==1 && room.retries==1 && room.recovered==1 && room.passes==1,"60-second boundary");
            Expect(next.resumedRuns==1 && next.freshRuns==0 && next.abandoned==1,"camp denominator");
            a.Start(next,1,2,false,90);
            a.End(next,1,false,false,100);
            a.Start(next,1,3,false,110);
            a.End(next,1,false,false,120);
            a.Start(next,1,3,false,180.01);
            a.End(next,1,true,false,190);
            Expect(next.fastRetries==1 && next.clears[1]==1,"wrong stage or elapsed window");
            a.Shortage(first,17,2);
            a.Start(next,2,1,false,200);
            a.Upgrade(next,18);
            Expect(first.routeEntries==1 && first.routeUpgrades==0,"unrelated item");
            a.Upgrade(next,17);
            a.Upgrade(next,17);
            Expect(first.routeUpgrades==1 && next.upgrades==1 && next.gearUpgrades==3,"unique upgrade path");
            a.Shortage(next,19,1);
            a.Reset();
            a.Start(next,1,1,false,205);
            a.Upgrade(next,19);
            Expect(next.routeEntries==0 && next.upgrades==1,"reset");
            a.Start(next,12,1,false,210,1);
            a.End(next,2,false,false,211);
            a.Start(next,12,1,false,212,2);
            a.Clear(next,2);
            Expect(next.fastRetries==1 && next.areas.Count(r=>r.mode==12)==2,"different treasure routes");
            Debug.Log("PlayJournal regression OK");
        }
    }
}
#endif
