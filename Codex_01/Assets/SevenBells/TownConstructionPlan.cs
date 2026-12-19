using System;

namespace SevenBells
{
    // Construction materials have their own inventory. They never take equipment slots
    // and aren't included in the optional double-currency ad.
    internal readonly struct TownSupplies
    {
        internal readonly int Wood, Stone, Crystal, Boost;
        internal TownSupplies(int wood=0,int stone=0,int crystal=0,int boost=0)
        {
            Wood=wood;Stone=stone;Crystal=crystal;Boost=boost;
        }
        internal bool Any=>Wood>0 || Stone>0 || Crystal>0 || Boost>0;
        internal bool Covers(TownSupplies price)=>Wood>=price.Wood && Stone>=price.Stone && Crystal>=price.Crystal;
        public static TownSupplies operator -(TownSupplies a,TownSupplies b)=>
            new(a.Wood-b.Wood,a.Stone-b.Stone,a.Crystal-b.Crystal,a.Boost-b.Boost);

        internal static TownSupplies Dungeon(int mode,int stage)
        {
            if(mode<1 || mode>DungeonChallenge.Count || stage<1 || stage>DungeonChallenge.Limit(mode))return default;
            int tier=mode==Belfry.Mode?(stage-1)/3:stage-1;
            bool wood=mode==1 || mode==WorkshopDungeon.Garden || mode==WorkshopDungeon.Ferry;
            bool stone=mode==2 || mode==WorkshopDungeon.Lockyard;
            return new TownSupplies(6+tier/2+(wood?4:0),4+tier/2+(stone?4:0),
                wood || stone?0:tier>=7?3:tier>=3?2:1);
        }
    }

    internal readonly struct TownPlan
    {
        internal readonly int Seconds,Gold,Chapter,RequiredLevel,RequiredSites;
        internal readonly TownSupplies Cost;
        internal TownPlan(int seconds,int gold,int wood,int stone,int crystal,int chapter,int level,int sites=0)
        {
            Seconds=seconds;Gold=gold;Cost=new TownSupplies(wood,stone,crystal);
            Chapter=chapter;RequiredLevel=level;RequiredSites=sites;
        }
    }

    internal sealed partial class TownBook
    {
        public int timber, masonry, starCrystals, boosts, boostRooms;
        internal const int RoomsPerBoost=5, DailyBoosts=4, BoostMinutes=15;
        internal const int ThirdCrew=6, FourthCrew=12;
        internal static int MaxPlaza=>PlazaPlans.Length;
        internal static int MaxRank=>FacilityPlans.Length;
        internal static int Limit(int id)=>id==Plaza?MaxPlaza:MaxRank;
        internal static int PlazaLife(int level)=>level/5*3;
        internal static int CrewsAt(int level)=>level>=FourthCrew?4:level>=ThirdCrew?3:2;
        internal int Crews=>CrewsAt(plazaLevel);
        internal int Busy
        {
            get { int n=0;foreach(long due in constructionDue)if(due>0)n++;return n; }
        }
        internal TownSupplies Stock=>new(timber,masonry,starCrystals,boosts);
        internal void Receive(TownSupplies loot)
        {
            static int Add(int a,int b)=>(int)Math.Min(int.MaxValue,(long)a+Math.Max(0,b));
            timber=Add(timber,loot.Wood);masonry=Add(masonry,loot.Stone);
            starCrystals=Add(starCrystals,loot.Crystal);boosts=Add(boosts,loot.Boost);
        }
        internal bool BoostNext=>boostRooms==RoomsPerBoost-1 && boosts<int.MaxValue;
        internal void RecordRound()
        {
            if(++boostRooms<RoomsPerBoost)return;
            boostRooms=0;
            Receive(new TownSupplies(boost:1));
        }

        // Next level, indexed by completed level. Each row specifies duration, gold,
        // timber, masonry, star crystals, cleared chapter, facility rank, site count.
        static readonly TownPlan[] PlazaPlans={
            new( 2*Minute,    0,   0,   0,  0,  0,  0,  0),  // 1
            new(15*Minute,  100,   5,   3,  0,  0,  1,  1),  // 2
            new(   1*Hour,  220,  10,   6,  0,  1,  1,  2),  // 3
            new(   4*Hour,  360,  16,  10,  0,  2,  2,  3),  // 4
            new(   8*Hour,  540,  24,  15,  1,  3,  2,  4),  // 5
            new(  12*Hour,  780,  34,  21,  2,  4,  3,  4),  // 6
            new(  18*Hour,  960,  46,  29,  3,  5,  4,  5),  // 7
            new(    1*Day, 1240,  58,  39,  4,  6,  5,  5),  // 8
            new(  36*Hour, 1530,  74,  49,  5,  7,  5,  6),  // 9
            new(    2*Day, 1830,  90,  63,  6,  8,  6,  6),  // 10
            new(    2*Day, 2140, 108,  77,  7,  9,  7,  6),  // 11
            new(  60*Hour, 2480, 126,  92,  8, 10,  7,  7),  // 12
            new(    3*Day, 2860, 144, 108,  9, 11,  8,  7),  // 13
            new(  84*Hour, 3280, 164, 126, 10, 12,  9,  7),  // 14
            new(    4*Day, 3740, 184, 146, 12, 13,  9,  8),  // 15
            new( 108*Hour, 4280, 206, 168, 14, 14, 10,  8),  // 16
            new(    5*Day, 4860, 228, 192, 16, 15, 11,  8),  // 17
            new( 132*Hour, 5500, 252, 218, 18, 16, 12,  8),  // 18
            new(    6*Day, 6200, 278, 246, 20, 18, 13,  8),  // 19
            new(    7*Day, 7000, 310, 276, 24, 20, 14,  8),  // 20
        };
        // Same columns, but the last requirement here is the completed plaza level.
        static readonly TownPlan[] FacilityPlans={
            new( 3*Minute,  120,   0,   0,  0,  0,  1),  // 1
            new(10*Minute,  230,   5,   3,  0,  1,  2),  // 2
            new(30*Minute,  340,   9,   6,  0,  2,  3),  // 3
            new(   2*Hour,  560,  15,   9,  0,  3,  4),  // 4
            new(   6*Hour,  780,  22,  14,  1,  4,  5),  // 5
            new(  12*Hour,  970,  31,  20,  1,  5,  6),  // 6
            new(    1*Day, 1220,  41,  27,  2,  6,  7),  // 7
            new(  36*Hour, 1480,  52,  35,  2,  7,  9),  // 8
            new(    2*Day, 1770,  64,  45,  3,  8, 10),  // 9
            new(  60*Hour, 2090,  77,  56,  4,  9, 11),  // 10
            new(    3*Day, 2430,  91,  68,  5, 10, 12),  // 11
            new(  84*Hour, 2800, 106,  82,  6, 12, 14),  // 12
            new(    4*Day, 3220, 122,  98,  7, 14, 16),  // 13
            new(    5*Day, 3690, 139, 116,  8, 16, 18),  // 14
            new(    6*Day, 4250, 158, 135, 10, 18, 20),  // 15
        };

        internal TownPlan Plan(int id)=>Level(id)>=Limit(id)?default:
            (id==Plaza?PlazaPlans:FacilityPlans)[Level(id)];
        internal int CompletedAt(int level)
        {
            int total=0;
            foreach(int rank in facilities)if(rank>=level)total++;
            return total;
        }
        internal int BuiltCount=>CompletedAt(1);
        internal bool CanStart(int id,int progress)
        {
            if(id<0 || id>Plaza || Working(id) || Level(id)>=Limit(id) || Busy>=Crews)return false;
            var p=Plan(id);
            return progress>=p.Chapter && (id==Plaza?CompletedAt(p.RequiredLevel)>=p.RequiredSites:plazaLevel>=p.RequiredLevel);
        }
        internal bool CanPay(int id,int gold)=>gold>=Plan(id).Gold && Stock.Covers(Plan(id).Cost);

        // Validate everything again at the point of payment, including taps on a stale card.
        internal bool Schedule(int id,int progress,long now,ref int gold)
        {
            if(!CanStart(id,progress) || !CanPay(id,gold) || id==0 && now/60000<millMinute)return false;
            var p=Plan(id);
            constructionSeconds[id]=p.Seconds;
            constructionDue[id]=now+1000L*p.Seconds;
            gold-=p.Gold;
            timber-=p.Cost.Wood;masonry-=p.Cost.Stone;starCrystals-=p.Cost.Crystal;
            return true;
        }
        internal bool Shorten(int id,long expected,long now,int count)
        {
            if(id<0 || id>Plaza || expected<=now || constructionDue[id]!=expected ||
                count<1 || count>boosts || Level(id)>=Limit(id))return false;
            const long interval=BoostMinutes*60000L;
            if((count-1)*interval>=expected-now || expected-now>1000L*Seconds(id))return false;
            boosts-=count;
            constructionDue[id]=Math.Max(now,expected-count*interval);
            return true;
        }
    }
}
