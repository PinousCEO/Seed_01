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
            for(int omit=0;omit<3;omit++)
            {
                var orders=new GuildOrders();
                int keys=10;
                Check(!orders.Claim(today,ref keys),"Premature claim");
                Check(!orders.Record(today,1,true,true,false),"Non-final dungeon room");
                if(omit!=0)for(int n=0;n<4;n++)orders.Record(today,1,true,false,false);
                if(omit!=1)for(int n=0;n<4;n++)orders.Record(today,5,false,true,false);
                if(omit!=2)orders.Record(today,1,true,true,true);
                Check(orders.Ready && orders.Completed==2 && orders.Rounds<=3 && orders.Chains<=3,"Goal combination");
                int full=int.MaxValue;
                Check(!orders.Claim(today,ref full) && orders.Ready,"Overflow");
                Check(orders.Claim(today,ref keys) && !orders.Claim(today,ref keys) && keys==11,"Duplicate claim");
                Check(!orders.Record(today-1,2,true,true,true) && orders.Claimed,"Clock rollback");
                orders.AdvanceDay(today+1);
                Check(!orders.Claimed && !orders.Ready && orders.Completed==0,"Midnight");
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
