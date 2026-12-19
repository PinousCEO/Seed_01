using System;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    internal struct GuildOrders
    {
        internal const int RoundGoal = 3, ChainGoal = 3, Required = 2;
        [SerializeField] int day, rounds, chains;
        [SerializeField] bool dungeon, claimed;

        internal int Rounds => rounds;
        internal int Chains => chains;
        internal bool Dungeon => dungeon;
        internal bool Claimed => claimed;
        internal bool DateMismatch { get; private set; }
        internal int Completed => (rounds >= RoundGoal ? 1 : 0) + (chains >= ChainGoal ? 1 : 0) + (dungeon ? 1 : 0);
        internal bool Ready => Completed >= Required && !claimed && !DateMismatch;

        internal void AdvanceDay(int date)
        {
            if (date > day) this = new GuildOrders { day = date };
            DateMismatch = date < day;
        }

        internal bool Record(int date, int cascade, bool cleared, bool inDungeon, bool victory)
        {
            AdvanceDay(date);
            if (day != date || claimed) return false;
            bool changed = false;
            if (cascade >= 2 && chains < ChainGoal) { chains++; changed = true; }
            if (!inDungeon && cleared && rounds < RoundGoal) { rounds++; changed = true; }
            if (inDungeon && victory && !dungeon) { dungeon = true; changed = true; }
            return changed;
        }

        internal bool Claim(int date, ref int keys)
        {
            AdvanceDay(date);
            if (date != day || !Ready || keys == int.MaxValue) return false;
            claimed = true;
            keys++;
            return true;
        }
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] GuildOrders orders;

        internal GuildOrders TodayOrders
        {
            get { orders.AdvanceDay(SweepDate); return orders; }
        }

        internal void RecordTurnOrders(int cascade, BellBattle battle, bool cleared)
        {
            if(battle.Dungeon!=0 && !CanEnterDungeon(battle.Dungeon,battle.DungeonStage))return;
            bool ready=TodayOrders.Ready;
            if (!orders.Record(SweepDate, cascade, cleared, battle.Dungeon > 0, cleared && battle.victory))return;
            if(!ready && orders.Ready)PlayJournal.Update(d=>d.ready++);
            Save();
        }

        internal bool ClaimOrders()
        {
            if (!orders.Claim(SweepDate, ref tickets)) return false;
            town.Receive(new TownSupplies(boost:TownBook.DailyBoosts));
            Save();
            PlayJournal.Update(d=>d.claimed++);
            return true;
        }
    }
}
