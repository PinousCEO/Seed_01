#if UNITY_EDITOR
using System;
using System.Linq;

namespace SevenBells
{
    internal static class GuildOrdersRegression
    {
        [UnityEditor.MenuItem("Seven Bells/검증/의뢰와 원정 힌트")]
        public static void Run()
        {
            void Check(bool ok,string why) { if(!ok)throw new InvalidOperationException(why); }
            const int today=20261214;
            int keys=10,gold=0,stones=0,boosts=0;
            var orders=new GuildOrders();
            bool Collect(int day)=>orders.Claim(day,ref keys,ref gold,ref stones,ref boosts);
            Check(!Collect(today),"Premature claim");
            orders.Record(today,1,false,true,false);
            Check(!orders.Dungeon,"Non-final dungeon room");
            for(int n=0;n<3;n++)orders.Record(today,2,true,false,false);
            Check(orders.Ready && orders.Completed==2,"First pair");
            keys=int.MaxValue;
            Check(!Collect(today) && orders.Ready && boosts==0,"Overflow");
            keys=10;
            Check(Collect(today) && !Collect(today) && keys==11 && boosts==4,"Initial claim");
            orders.Record(today,3,false,false,false);
            orders.Record(today,0,true,true,true,false);
            Check(orders.Turns==5 && orders.Dungeon && orders.Completed==4,"Revive counted twice");
            Check(Collect(today) && gold==60 && !Collect(today),"Second tier");
            orders.Growth(today,false);
            orders.Growth(today,true);
            Check(Collect(today) && stones==3 && keys==11 && boosts==4,"Final tier");
            for(int n=0;n<20;n++)orders.Record(today,2,true,false,false);
            Check(orders.Completed==8 && !Collect(today) && orders.LongRounds==7 && orders.Turns==12,"Caps");
            orders.Record(today-1,2,true,true,true);
            Check(orders.DateMismatch && orders.Paid==3 && !Collect(today-1),"Clock rollback");
            orders.AdvanceDay(today+1);
            Check(orders.Paid==0 && !orders.Ready && orders.Completed==0,"Midnight");
            for(int n=0;n<12;n++)orders.Record(today+1,3,true,false,false);
            orders.Record(today+1,1,true,true,true);
            Check(orders.Completed==6 && !orders.Upgraded && !orders.Summoned,"Free path");
            stones=int.MaxValue;
            Check(!Collect(today+1) && keys==11 && boosts==4 && gold==60,"Atomic grant");
            stones=0;
            Check(Collect(today+1) && keys==12 && boosts==8 && gold==120 && stones==3,"Claim all");
            var legacy=UnityEngine.JsonUtility.FromJson<GuildOrders>("{\"day\":20261214,\"rounds\":3,\"chains\":3,\"claimed\":true}");
            Check(legacy.Paid==1 && !legacy.Ready,"Legacy duplicate");
            legacy.Growth(today,true);legacy.Growth(today,false);
            Check(legacy.Taken(1) && !legacy.Taken(2) && legacy.Ready,"Legacy bonus");
            var separate=UnityEngine.JsonUtility.FromJson<GuildOrders>("{\"day\":20261214,\"rounds\":7,\"turns\":12,\"triple\":true,\"chains\":3,\"dungeon\":true}");
            keys=0;boosts=0;gold=int.MaxValue;stones=0;
            bool Take(int tier)=>separate.Claim(today,ref keys,ref gold,ref stones,ref boosts,tier);
            Check(!Take(4) && !Take(-1) && !Take(2) && separate.Paid==0,"Reject invalid or full tier");
            Check(Take(3) && separate.Taken(3) && !separate.Taken(1) && separate.Paid==1 && stones==3,"Last tier first");
            separate=UnityEngine.JsonUtility.FromJson<GuildOrders>(UnityEngine.JsonUtility.ToJson(separate));
            Check(!Take(3) && !Take(0) && keys==0 && stones==3 && separate.Ready,"Reopen after separate claim");
            gold=0;
            Check(Take(0) && keys==1 && boosts==4 && gold==60 && stones==3 && !separate.Ready,"Collect only remaining tiers");
            separate=UnityEngine.JsonUtility.FromJson<GuildOrders>("{\"day\":20261214,\"rounds\":7,\"turns\":12,\"triple\":true,\"chains\":3,\"dungeon\":true,\"paid\":2,\"claimed\":true}");
            Check(!Take(1) && !Take(2) && Take(3) && stones==6 && keys==1 && gold==60,"Preserve sequential claims");
            Check(!Take(3) && !Take(0),"Repeated taps");
            separate.AdvanceDay(today+1);
            Check(separate.Paid==0 && !separate.Ready,"Clear independent claims at midnight");
            for(int full=0;full<=3;full++)
            foreach(bool firstClear in new[]{false,true})
            foreach(bool vault in new[]{false,true})
            foreach(int shortfall in new[]{0,1,89,90,91,180,360,361,730,1000}){
                int expected=0,remaining=shortfall;
                while(remaining>0){
                    remaining-=vault && expected>=full+(firstClear?1:0)?22:90;
                    expected++;
                }
                Check(ExpeditionProfile.ClearsNeeded(shortfall,90,vault,firstClear,full)==expected,"Dungeon estimate");
            }
            for(int seed=0;seed<500;seed++)
            {
                var board=new RuneBoard(new Random(seed),seed%2==0);
                var original=board.runes.ToArray();
                Check(board.TryFindSwap(out int a,out int b) && board.CanSwap(a,b),"No legal hint");
                Check(board.runes.SequenceEqual(original),"Hint changed board");
                board.Swap(a,b);
                Check(board.Matches(b,a).Count>0,"Hint failed to match");
                board.Sealed=_=>true;
                Check(!board.TryFindSwap(out _,out _),"Hint on sealed board");
            }
            UnityEngine.Debug.Log("PASS GuildOrders and 500 boards");
        }
    }
}
#endif
