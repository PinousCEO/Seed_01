using System;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    internal struct GuildOrders
    {
        internal const int RoundGoal=3, ChainGoal=3, LongGoal=7, TurnGoal=12, Required=2, LastTier=3;
        internal const int BonusGold=60, BonusStones=3;
        [SerializeField] int day, rounds, chains, turns, paid, paidMask;
        [SerializeField] bool dungeon, claimed, triple, upgraded, summoned;

        internal int Date=>day;
        internal int Rounds=>Math.Min(rounds,RoundGoal);
        internal int LongRounds=>rounds;
        internal int Chains=>chains;
        internal int Turns=>turns;
        internal bool Dungeon=>dungeon;
        internal bool Triple=>triple;
        internal bool Upgraded=>upgraded;
        internal bool Summoned=>summoned;
        internal bool DateMismatch { get; private set; }
        internal int Completed=>(Rounds==RoundGoal?1:0)+(chains>=ChainGoal?1:0)+(dungeon?1:0)+
            (rounds>=LongGoal?1:0)+(turns>=TurnGoal?1:0)+(triple?1:0)+(upgraded?1:0)+(summoned?1:0);
        // Older saves claimed every tier through 'paid', or just the first via 'claimed'.
        int Collected=>paidMask!=0?paidMask:(1<<Math.Min(LastTier,Math.Max(claimed?1:0,paid)))-1;
        internal bool Taken(int tier)=>(Collected&(1<<(tier-1)))!=0;
        internal int Paid=>(Taken(1)?1:0)+(Taken(2)?1:0)+(Taken(3)?1:0);
        internal int Earned=>Math.Min(LastTier,Completed/Required);
        int Available=>DateMismatch?0:((1<<Earned)-1)&~Collected;
        internal bool Ready=>Available!=0;
        // Zero means the whole outstanding payout. A tier can also be collected independently.
        int Selection(int tier)=>tier==0?Available:tier<1 || tier>LastTier?0:Available&(1<<(tier-1));

        internal void AdvanceDay(int date)
        {
            if(date>day)this=new GuildOrders{day=date};
            DateMismatch=date<day;
        }

        internal void Record(int date,int cascade,bool cleared,bool inDungeon,bool victory,bool moved=true)
        {
            AdvanceDay(date);
            if(DateMismatch)return;
            if(moved){
                turns=Math.Min(TurnGoal,turns+1);
                if(cascade>=2)chains=Math.Min(ChainGoal,chains+1);
                triple|=cascade>=3;
            }
            if(!inDungeon && cleared)rounds=Math.Min(LongGoal,rounds+1);
            dungeon|=inDungeon && victory;
        }

        internal void Growth(int date,bool draw)
        {
            AdvanceDay(date);
            if(DateMismatch)return;
            if(draw)summoned=true;else upgraded=true;
        }

        internal bool Fits(int keys,int gold,int stones,int boosts,int tier=0)
        {
            int mask=Selection(tier);
            return ((mask&1)==0 || (keys<int.MaxValue && boosts<=int.MaxValue-TownBook.DailyBoosts)) &&
                   ((mask&2)==0 || gold<=int.MaxValue-BonusGold) &&
                   ((mask&4)==0 || stones<=int.MaxValue-BonusStones);
        }
        internal bool Claim(int date,ref int keys,ref int gold,ref int stones,ref int boosts,int tier=0)
        {
            AdvanceDay(date);
            int mask=Selection(tier);
            if(mask==0 || !Fits(keys,gold,stones,boosts,tier))return false;
            if((mask&1)!=0){keys++;boosts+=TownBook.DailyBoosts;}
            if((mask&2)!=0)gold+=BonusGold;
            if((mask&4)!=0)stones+=BonusStones;
            paidMask=Collected|mask;
            return true;
        }
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] GuildOrders orders;
        internal GuildOrders TodayOrders { get { orders.AdvanceDay(SweepDate);return orders; } }
        internal bool OrderSpace(int tier=0)=>TodayOrders.Fits(Keys,Gold,Stones,town.boosts,tier);

        void OrderProgress(GuildOrders before)
        {
            if(before.Completed==orders.Completed)return;
            PlayJournal.Orders(orders);
        }

        internal void RecordTurnOrders(int cascade,BellBattle battle,bool cleared,bool moved=true)
        {
            if(battle.Dungeon!=0 && !CanEnterDungeon(battle.Dungeon,battle.DungeonStage))return;
            var before=TodayOrders;
            orders.Record(before.Date,cascade,cleared,battle.Dungeon>0,cleared && battle.victory,moved);
            if(before.Turns==orders.Turns && before.LongRounds==orders.LongRounds && before.Chains==orders.Chains &&
               before.Completed==orders.Completed)return;
            OrderProgress(before);
            Save();
        }

        // The caller persists the mission and the successful transaction in the same profile save.
        void GrowthOrder(bool draw)
        {
            var before=TodayOrders;
            orders.Growth(before.Date,draw);
            OrderProgress(before);
        }

        internal bool ClaimOrders(int tier=0)
        {
            if(!orders.Claim(SweepDate,ref tickets,ref silver,ref seals,ref town.boosts,tier))return false;
            Save();
            PlayJournal.Orders(orders);
            return true;
        }
    }
}
