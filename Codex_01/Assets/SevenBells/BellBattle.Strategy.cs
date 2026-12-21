using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    internal enum Trip { Ordinary, Tower, Guardian, Cache }
    internal enum Intent { Walk, Breach, Shoot, Call, Armor, Ice, Cast, Halt }
    internal enum DamageFrom { Gems, Powers, Weapon, Augment, Companion, Field }

    public sealed partial class BellBattle
    {
        internal Trip TripMode {get;private set;}
        internal int Floor {get;private set;}
        internal int[] Sources=new int[6];
        internal int PeakChain,PowerCount,Deflections,Forge,EliteWins;
        internal bool Elite;
        internal int Rerolls=1,Exiles=1;
        internal readonly HashSet<int> Banned=new();
        internal DamageFrom source=DamageFrom.Field;
        int[] affinities=new int[5];
        int towerWard;
        internal readonly int[] fraction=new int[5];
        internal int Points=>Sources.Sum();
        internal int HeartLane=>FeaturedFoe==null?-1:FeaturedFoe.x+((turn/2+Floor)%FeaturedFoe.size);
        internal bool MovingHeart=>TripMode==Trip.Guardian || Dungeon==0 && FinalRound && Region==19;
        internal static readonly string[] Trials={"추가 장갑","선두 돌진","약점의 틈","재생 장갑","분노한 수호자"};
        internal static readonly string[] Edicts={"모든 적의 방어도 +4","호위가 한 칸 앞에서 시작","약점 피해 50% 증가 · 나머지 20% 감소","적이 3턴마다 방어도 +4","성문 피해 25% 증가"};
        // One row per guardian. Columns are armor, charge, weakness, renewal, fury.
        // Health is the campaign guardian's health x (2.00 + 0.02 per row) x a grade for its technique,
        // rounded to ten. The grade is 0.8 when the technique walks the guardian one row closer or strikes
        // the gate for 30%, and 0.6 when it strikes for 60% or more, walks two rows or heals 7%.
        // The fury floor has 10% less health because its gate damage is a quarter higher.
        // Gate damage is 150% and rises five points every 25 floors up to 160%.
        // Each floor keeps one board, so single floors still play above or below this curve.
        static readonly (int hp,int breachPercent)[,] towerStats={
            {( 1340,150), ( 1340,150), ( 1340,150), ( 1340,150), ( 1200,150)},   //   669 x 2.00
            {( 1240,150), ( 1240,150), ( 1240,150), ( 1240,150), ( 1110,150)},   //  1021 x 2.02 x 0.6
            {( 2770,150), ( 2770,150), ( 2770,150), ( 2770,150), ( 2490,150)},   //  1356 x 2.04
            {( 2970,150), ( 2970,150), ( 2970,150), ( 2970,150), ( 2670,150)},   //  1801 x 2.06 x 0.8
            {( 3670,150), ( 3670,150), ( 3670,150), ( 3670,150), ( 3310,150)},   //  2208 x 2.08 x 0.8
            {( 5660,155), ( 5660,155), ( 5660,155), ( 5660,155), ( 5090,155)},   //  2693 x 2.10
            {( 6780,155), ( 6780,155), ( 6780,155), ( 6780,155), ( 6110,155)},   //  3200 x 2.12
            {( 6200,155), ( 6200,155), ( 6200,155), ( 6200,155), ( 5580,155)},   //  3624 x 2.14 x 0.8
            {( 8980,155), ( 8980,155), ( 8980,155), ( 8980,155), ( 8080,155)},   //  4158 x 2.16
            {(10090,155), (10090,155), (10090,155), (10090,155), ( 9080,155)},   //  4630 x 2.18
            {( 6960,160), ( 6960,160), ( 6960,160), ( 6960,160), ( 6260,160)},   //  5271 x 2.20 x 0.6
            {(12930,160), (12930,160), (12930,160), (12930,160), (11630,160)},   //  5823 x 2.22
            {(14480,160), (14480,160), (14480,160), (14480,160), (13030,160)},   //  6465 x 2.24
            {( 9490,160), ( 9490,160), ( 9490,160), ( 9490,160), ( 8540,160)},   //  6997 x 2.26 x 0.6
            {(10470,160), (10470,160), (10470,160), (10470,160), ( 9420,160)},   //  7650 x 2.28 x 0.6
            {(19180,160), (19180,160), (19180,160), (19180,160), (17260,160)},   //  8338 x 2.30
            {(12380,160), (12380,160), (12380,160), (12380,160), (11140,160)},   //  8892 x 2.32 x 0.6
            {(23180,160), (23180,160), (23180,160), (23180,160), (20860,160)},   //  9905 x 2.34
            {(25420,160), (25420,160), (25420,160), (25420,160), (22880,160)},   // 10773 x 2.36
            {(16850,160), (16850,160), (16850,160), (16850,160), (15160,160)},   // 11797 x 2.38 x 0.6
        };
        // At this guardian HP, escorts have the chapter's regular troop health.
        // Keep their ratio independent of the campaign boss curve.
        static readonly int[] towerEscortBaseline={
            669, 1021, 1356, 1801, 2208, 2693, 3200, 3624, 4158, 4630,
            5271, 6463, 7888, 9306, 11016, 12925, 14760, 17532, 20253, 23476
        };
        internal const int Summit=100;
        internal int Rule=>(Floor-1)%5;
        internal bool Timed=>TripMode==Trip.Guardian;
        internal static (int mode,int stage,int seed) TreasureRoute(int day)=>
            (1+day%2,1+(day/2)%4,unchecked(day*9199));
        internal void StartTrip(Trip trip,int rank)
        {
            if(trip==Trip.Ordinary)return;
            TripMode=trip;Floor=rank;
            if(trip==Trip.Cache)return;
            room=RoundLimit-1;sightings.Clear();NextRoom();
            shield=towerWard;
            if(Timed)
            {
                var boss=FeaturedFoe;
                foes.RemoveAll(f=>f!=boss);arrivals=0;
                boss.hp=boss.maxHp=10000000;
                message="20턴 동안 빛나는 열을 노리세요";
            }
            else
            {
                FeaturedFoe.hp=FeaturedFoe.maxHp=towerStats[Region,Rule].hp;
                if(Rule==1)foreach(var f in foes)
                    if(f.kind!=3 && f.y>1 && Fits(f,f.x,f.y-1))f.y--;
                message=Edicts[Rule];
            }
        }
        // Escorts and later arrivals share the floor's scale and its armor edict.
        void JoinTower(Foe f)
        {
            if(TripMode!=Trip.Tower)return;
            int target=towerStats[Region,Rule].hp, baseline=towerEscortBaseline[Region];
            f.hp=Math.Max(1,(f.hp*target+baseline/2)/baseline);
            if(Rule==0)f.armor+=4;
        }
        internal bool TideDue=>encounterLeader!=null && encounterLeader.hp>0 && nextPatternTurn==turn+1;
        internal bool UrgentEscort(Foe f){
            if(!TideDue || encounterLeader==f)return false;
            if(FinalRound)return f.x==0 || f.x==Columns-1;
            return f==foes.Where(x=>x!=encounterLeader).OrderBy(x=>x.y).ThenBy(x=>x.x).FirstOrDefault();
        }
        internal int CounterColor=>regionalLeader!=null && regionalLeader.hp>0 && nextPatternTurn==turn+1?
            RaidCodex.Weakness(regionalLeader.species):-1;
        internal Intent NextIntent(Foe f)
        {
            if(f==FeaturedFoe && turn+1==nextPatternTurn)return Intent.Cast;
            if(f.frozen>0)return Intent.Halt;
            if(f.y==0 && !f.rooted && f.slowTurn!=turn+1)return Intent.Breach;
            if(f.clock<=1){
                if(f.kind==1)return Intent.Shoot;
                if(f.kind==2 && arrivals>0)return Intent.Call;
                if(f.kind==4 && FeaturedFoe!=f && foes.Count>1)return Intent.Armor;
            }
            if(Workshop?.NextBulb!=null && Workshop.FreezeDue(turn+1) && f==UrgentEnemy())return Intent.Ice;
            return f.rooted || f.slowTurn==turn+1 || f.y==0 || !Fits(f,f.x,f.y-1)?Intent.Halt:Intent.Walk;
        }
        internal void Configure(ExpeditionProfile p){
            if(p==null)return;
            towerWard=p.Town.facilities[7]*3;
            for(int i=0;i<5;i++)affinities[i]=TownBook.PercentBonus(p.Town.research[i])+(p.InSet(i)>=4?15:0);
        }
        internal static int BuildGroup(int id){
            var def=BellCodex.Augments[id];
            if(def.Trigger==AugmentTrigger.Cascade)return 6;
            if(def.Trigger==AugmentTrigger.Four)return 7;
            return def.Action switch{
                AugmentAction.Guard or AugmentAction.Heal=>4,
                AugmentAction.Missile or AugmentAction.DoubleShot or AugmentAction.Scatter=>5,
                AugmentAction.Splash or AugmentAction.Wave=>0,
                AugmentAction.Root or AugmentAction.Push=>1,
                AugmentAction.Pierce or AugmentAction.Sweep=>2,
                AugmentAction.Drain or AugmentAction.Hunt=>3,
                _=>-1
            };
        }
        internal static readonly string[] Schools={"화염","냉기","번개","자연","수호","미사일","연쇄","특수"};
        internal int Stack(int group)=>cards.Count(x=>BuildGroup(x)==group)+Party.Count(x=>HasWeapon(x) && RaidCodex.Element(x)==group);
        internal string BuildNote(int id)
        {
            int group=BuildGroup(id);
            if(group<0)return "";
            int count=Stack(group)+1;
            string effect=group<5?"같은 색 기본탄":group==5?"미사일 증강":group==6?"연쇄 기본탄":"특수 기본탄";
            string step=count==1?"2개부터":count+"개";
            return $"{Schools[group]} {step} {effect} +{(count>=3?20:10)}%";
        }
        int Synergy(int group)=>Stack(group) switch {>=3=>20,2=>10,_=>0};
        int VolleyPower(RuneMatch m,int percent)
        {
            int bonus=affinities[m.color]+Synergy(m.color);
            if(combo>=2)bonus+=Synergy(6);
            if(m.detonated || m.wildcard)bonus+=Synergy(7);
            if(MovingHeart && LaneForRune(m.origin)==FeaturedFoe.x+(((turn-1)/2+Floor)%FeaturedFoe.size))bonus+=75;
            int baseShot=ScaleAttack(percent);
            int scaled=baseShot*bonus+fraction[m.color];
            fraction[m.color]=scaled%100;
            return baseShot+scaled/100;
        }
        internal bool CanReplace(List<int> offers)=>!FirstDraft && offers!=null && offers.Count>0 &&
            (Rerolls>0 || Exiles>0) &&
            Enumerable.Range(0,BellCodex.Names.Length).Any(id=>Eligible(id) && !offers.Contains(id));
        internal bool Redraw(List<int> offers,int keep,int exile)
        {
            if(FirstDraft || offers==null || offers.Count<1 || keep>=offers.Count || exile>=offers.Count)return false;
            if(exile>=0?Exiles<=0:Rerolls<=0)return false;
            var fresh=Enumerable.Range(0,BellCodex.Names.Length).Where(id=>Eligible(id) && !offers.Contains(id))
                .OrderBy(_=>random.Next()).ToList();
            if(fresh.Count==0 || offers.Count==1 && keep==0)return false;
            // An explicit reroll can also find situational cards for a future room.
            if(exile>=0){Banned.Add(offers[exile]);Exiles--;offers[exile]=fresh[0];}
            else{
                Rerolls--;
                int j=0;
                for(int i=0;i<offers.Count && j<fresh.Count;i++)if(i!=keep)offers[i]=fresh[j++];
            }
            RememberDraft(offers);
            return true;
        }
        bool Eligible(int id)=>AugmentUnlocks.RequiredChapter(id)<=AugmentProgress && !Has(id) && !Banned.Contains(id) &&
            (RankedRules || !FinalRound || turn==0 || (BellCodex.Augments[id].Trigger!=AugmentTrigger.OpeningTurn && id!=92 && id!=95)) &&
            (!BellCodex.IsEvolution(id) || (Has(BellCodex.FirstIngredient(id)) && Has(BellCodex.FirstIngredient(id)+1)));

        internal void Intercept()
        {
            if(FeaturedFoe==null || !FinalRound || Dungeon==0)return;
            bool counter=Dungeon switch{
                1=>VaultRecovered>coinBefore,
                2=>TrialMarks>markBefore,
                Belfry.Mode=>Tolls>tollsBefore,
                WorkshopDungeon.Lockyard=>Workshop.Chipped.Count>=2,
                _=>Workshop!=null && Workshop.Done>goalBefore
            };
            if(!counter)return;
            if(Dungeon==1)FeaturedFoe.armor=Math.Max(0,FeaturedFoe.armor-6);
            if(turn==nextPatternTurn)tideInterrupted=true;
        }
        int coinBefore,tollsBefore,goalBefore,markBefore;
        void RememberGoals(){
            coinBefore=VaultRecovered;tollsBefore=Tolls;goalBefore=Workshop?.Done??0;markBefore=TrialMarks;
        }

        // Turn of the first alarm, counting across rooms. Zero gives the two
        // onboarding courses time to teach the objective without a clock.
        static readonly int[][] alarms={
            Array.Empty<int>(),
            new[]{0,0,24,26,28,28,34,35,39,44},       // vault
            new[]{0,0,23,24,25,26,28,31,33,35},       // engravings
            new[]{0,0,26,27,28,29,30,31,32,33,        // belfry
                  34,35,36,37,38,39,40,41,42,44,
                  45,46,47,49,50,50,50,50,50,51},
            new[]{0,0,20,21,22,24,26,28,31,32},       // gates
            new[]{0,0,29,29,30,32,32,33,33,35},       // frost
            new[]{0,0,27,28,28,30,31,32,33,35},       // glass
            new[]{0,0,24,26,29,29,30,33,36,38},       // flowers
            new[]{0,0,20,21,23,25,28,30,34,37}        // ferry
        };
        internal static int WarningAt(int mode,int stage)=>mode==0?0:alarms[mode][stage-1];
        // A festival is played with the loaned starter set in both practice and scoring.
        static int FestivalAlarm(int mode,int stage)=>(mode,stage) switch {
            (1,3)=>23,(1,4)=>24,(1,5)=>27,
            (WorkshopDungeon.Glasshouse,3)=>28,(WorkshopDungeon.Glasshouse,4)=>29,(WorkshopDungeon.Glasshouse,5)=>30,
            (WorkshopDungeon.Ferry,3)=>19,(WorkshopDungeon.Ferry,4)=>20,(WorkshopDungeon.Ferry,5)=>22,
            _=>WarningAt(mode,stage)
        };
        internal int Warning {get;}
        internal int NextPressure=>Warning==0?0:Warning>ExpeditionTurn?Warning-ExpeditionTurn:3-(ExpeditionTurn-Warning)%3;
        async Task Pressure()
        {
            if(hp<=0 || Warning<=0 || ExpeditionTurn<Warning || (ExpeditionTurn-Warning)%3!=0 || foes.Count==0)return;
            if(GuardianDefeated)return;
            int amount=ScaleHealth(Math.Min(28,6+Math.Min(3,DungeonStage/3)+(ExpeditionTurn-Warning)/3*3));
            await Strike(UrgentEnemy(),amount);
            message="경보 · 성문에 "+amount+" 피해";
        }
    }
}
