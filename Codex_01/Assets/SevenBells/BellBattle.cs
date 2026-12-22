using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    public sealed class Foe
    {
        public int x,y,hp,maxHp,clock,kind,species,armor,poison,marked,slowTurn=-1;
        public int lastHpLoss, lastAbsorbed;
        internal int lastBaseSpellId = -1;
        public bool rooted,shards,traitUsed,waxSeal;
        internal int dropIndex=-1;
        public int petMark, burn;
        internal bool bottleBurn;
        // Turns left frozen (no move, no action), turns until a parasitic seed blooms and what the bloom deals.
        public int frozen, seed, seedHit;
        internal int seedTick=-1;
        public int resistTurn=-1;
        public int Cell => y*BellBattle.Columns+x;
        // 보스는 2×2 칸을 차지합니다. (x,y)는 앞쪽 왼쪽 칸입니다.
        public int size=1;
        public bool Covers(int cx,int cy) => cx>=x && cx<x+size && cy>=y && cy<y+size;
        public int LaneGap(int lane) => lane<x ? x-lane : lane>x+size-1 ? lane-(x+size-1) : 0;
    }
    public sealed partial class BellBattle
    {
        public const int BaseAttack=10, MaxHealth=100, Columns=6, Rows=7, BackRow=Rows-1, Cells=Columns*Rows;
        // Aim from the center of a rune's column into the corresponding battlefield lane.
        public static int LaneForRune(int cell) => ((cell%RuneBoard.Width)*2+1)*Columns/(2*RuneBoard.Width);
        public Foe GemTarget(int origin)
        {
            int lane=LaneForRune(origin), bestGap=int.MaxValue;
            Foe best=null;
            foreach(var foe in foes)
            {
                if(foe.hp<=0)continue;
                int gap=foe.LaneGap(lane);
                if(best!=null && (gap>bestGap || (gap==bestGap &&
                    (foe.y>best.y || (foe.y==best.y && foe.x>=best.x)))))continue;
                best=foe;
                bestGap=gap;
            }
            return best;
        }
        public System.Random random {get;private set;}
        public readonly RuneBoard board;
        public readonly List<Foe> foes=new List<Foe>();
        public enum ActionKind { Move, Attack, Summon, Technique }
        public struct EnemyAction
        {
            public int from,to,kind;
            public ActionKind action;
            public Foe source;
            public bool ranged;
            public int hpAfter, shieldAfter, hpLost, absorbed;
        }
        public readonly List<EnemyAction> enemyActions=new List<EnemyAction>();
        public readonly HashSet<int> cards=new HashSet<int>(), flashes=new HashSet<int>();
        public readonly int hero;
        public readonly int[] Party;
        readonly int[] training, essencePower;
        readonly int baseAttack, baseHealth;
        public int AttackPower => AttackWithBonus(0);
        public int HealthLimit => HealthWithBonus(0);
        internal int AttackWithBonus(int extraPercent) => Percent(baseAttack,100+AugmentAttackPercent+extraPercent+Forge
            +(turn<=blessUntil?RaidCodex.BlessPercent:0));
        internal int HealthWithBonus(int extraPercent) => Percent(baseHealth,100+AugmentHealthPercent+extraPercent);
        public const int GemPercent=50, StatusPercent=30, WeaknessPercent=20;
        internal static int Percent(int value,int percent) => percent<=0 ? 0 : Math.Max(1,(int)(((long)value*percent+50)/100));
        public int ScaleAttack(int percent) => Percent(AttackPower,percent);
        public int ScaleHealth(int percent) => Percent(HealthLimit,percent);
        static void Burn(Foe foe,int turns,bool bottle=false)
        {
            if(foe==null || foe.hp<=0)return;
            foe.burn=Math.Max(foe.burn,turns);
            foe.bottleBurn=bottle;
        }
        // A refresh takes the new source's flame colour, keeping the longer duration.
        void LightFloor(int cell,int turns,bool bottle=false)
        {
            fire[cell]=Math.Max(turns,fire[cell]);
            bottleFire[cell]=bottle;
        }
        public readonly int Dungeon, RoundLimit, DungeonStage;
        internal readonly int ChallengeRegion;
        internal static int RoundsFor(int dungeon,int region) => dungeon switch
        {
            0 => RaidCodex.Rounds(region),
            1 => 3,
            2 => 5,
            Belfry.Mode => Belfry.Rounds,
            >= WorkshopDungeon.Lockyard and <= WorkshopDungeon.Ferry => WorkshopDungeon.Rooms,
            _ => 5
        };
        public readonly int AugmentProgress;
        public int ActiveHero {get;private set;}
        readonly int[] tiers;
        int AttackBonus(int id)=>training[id];
        internal bool HasWeapon(int id)=>(uint)id<(uint)tiers.Length && tiers[id]>=0;
        public bool SkillReady(int id)=>HasWeapon(id) && tiers[id]>=EquipmentCodex.SkillTier;
        bool SupportReady(int id)=>tiers[id]>=EquipmentCodex.SupportTier;
        public int Stage => room==RoundLimit?6:Math.Min(5,(room-1)*6/Math.Max(1,RoundLimit-1));
        public bool FinalRound => room==RoundLimit;
        readonly bool festivalBattle;
        // The score service replays the exact sequence of ranked moves and draft choices.
        internal bool RankedRules=>festivalBattle || Timed;
        bool GuardianDefeated=>FinalRound && !PuzzleObjectivePending && foes.All(f=>f.kind!=3);
        RegionalEncounter encounter;
        Foe encounterLeader;
        Foe objectiveGuard;
        public Foe FeaturedFoe {get; private set;}
        int nextPatternTurn;
        bool tideInterrupted;
        public string EncounterName => encounter?.Phase ?? (FinalRound?"우두머리":Stage<2?"선발대":Stage<4?"지원대":"전위대");
        public string Forecast
        {
            get
            {
                if(NextPressure==1)return "다음 턴 경보 · 성문 피해가 3턴마다 커집니다";
                if(regionalLeader!=null && regionalLeader.hp>0 && nextPatternTurn==turn+1)
                    return BossTechnique.For(BossRegion,FinalRound,Dungeon).Name+" 예고 · "+BellCodex.Colors[RaidCodex.Weakness(regionalLeader.species)]+" 명중으로 차단";
                if(encounterLeader!=null && encounterLeader.hp>0 && nextPatternTurn==turn+1)
                    return encounterLeader.kind==4 ? "다음 턴 · 북울음메기가 선두 호위를 전진시킵니다" : "다음 턴 · 1·6열 급류! 양끝 호위 처치로 차단";
                if(finisherBlocked && FeaturedFoe?.hp==1 && PuzzleObjectivePending)return "목표를 마치면 수호자 격파 · "+Objective;
                if(MovingHeart && FeaturedFoe!=null)return $"{HeartLane+1}열 기본탄 피해 +75% · {2-turn%2}턴 후 이동";
                return turn>0?Workshop?.FrostForecast(turn)??"":"";
            }
        }
        public string Location => Dungeon>0 ? DungeonChallenge.Name(Dungeon)+" "+DungeonStage+"단계" : RaidCodex.Routes[Region];
        public string RoundStory => (Workshop?.Route.Rules ?? Dungeon switch {
            1 => $"금화 밑의 받침 바로 옆에서 가로 매치를 하거나 금화와 같은 줄에서 4개 이상 맞추면 일반 받침도 빠집니다. 회수한 금화마다 승리 보상 +{CoinValue}.",
            2 => $"4매치는 각인 하나, 5매치 이상은 둘을 새깁니다. 각인 보석을 다음 3매치에 쓰면 하나를 새깁니다. 한 턴에는 가장 높은 각인만 적용됩니다. 4매치 기본탄 피해는 공격력의 {TrialShotPercent(4)}%, 5개 이상은 {TrialShotPercent(5)}%입니다.",
            Belfry.Mode => $"사슬 옆 매치로 봉인을 깨면 적에게 공격력의 {Belfry.BreakPercent}% 피해를 주고 이번 턴에 최대 체력의 {Belfry.ChainWardPercent}%만큼 보호막을 얻습니다. 타종은 모든 적에게 공격력의 {Belfry.TollPercent}% 피해를 주고 일반 병력을 밀어냅니다.",
            _ => RaidCodex.ChapterStory(Region)
        })+(Dungeon>0?" "+DungeonChallenge.StageRule(Dungeon,DungeonStage):"")+(FinalRound && (Workshop!=null || Dungeon==1 || Dungeon==2)?" 수호자는 방의 목표를 마쳐야 쓰러집니다.":"");
        internal static readonly string[] VaultGuardNames={"동전 햄스터","열쇠 참새","봉랍 두꺼비","금고지기 고양이","엽전 거북"};
        internal string EnemyName(int kind) => Workshop?.Route.Species(kind) ?? (Dungeon==1?VaultGuardNames[kind]:RaidCodex.Species[Scenery*5+kind]);
        internal int TrialGoal => Dungeon==2?DungeonCourses.Trials[DungeonStage-1].Goal(room):0;
        internal int TrialInk => Dungeon==2?DungeonCourses.Trials[DungeonStage-1].Ink(room):-1;
        internal int TrialMarks {get;private set;}
        bool trialInked;
        internal bool NeedsInk=>Dungeon==2 && !trialInked && TrialInk>=0 &&
            (DungeonStage>=5 && FinalRound || DungeonStage>=7 && room>=3 || DungeonStage>=9 && room>=2);
        int trialMarksThisTurn;
        internal bool PuzzleObjectivePending => (Workshop!=null && !Workshop.Complete) ||
            VaultRecovered<VaultGoal || TrialMarks<TrialGoal || NeedsInk || RoomSeals<SealGoal || (InBelfry && FinalRound && WardTolls<TollGoal);
        internal string RoomProgress => InBelfry?(FinalRound?$"타종 {Math.Min(WardTolls,TollGoal)}/{TollGoal}":$"사슬 {Math.Min(RoomSeals,SealGoal)}/{SealGoal}")+$" · 공명 {Bells}/{Belfry.BellCount}"+(ResonantChannel<0?"":" · "+DungeonCourses.Side(ResonantChannel)):Workshop?.Progress ??
            (Dungeon==2 && TrialGoal>0?$"각인 {TrialMarks}/{TrialGoal}"+(TrialInk<0?"":" · "+BellCodex.Colors[TrialInk]+(NeedsInk?" 잉크":"+1")):VaultGoal>0?$"금화 회수 {VaultRecovered}/{VaultGoal}":EncounterName);
        public string Objective => Workshop?.NeedsLargeLamp==true ? $"구슬 4개 합치기 또는 불씨 {Workshop.Embers}/{Workshop.HeatGoal}" :
            Workshop!=null && !Workshop.Complete ? Workshop.Route.Task :
            RoomSeals<SealGoal?$"사슬 옆에서 매치하세요 · {RoomSeals}/{SealGoal}":
            InBelfry && FinalRound && WardTolls<TollGoal?$"사슬 옆 매치로 타종 {WardTolls}/{TollGoal}":
            VaultRecovered<VaultGoal?"금화를 맨 아래로 내리세요":
            NeedsInk && TrialMarks>0?BellCodex.Colors[TrialInk]+" 보석으로 각인에 잉크를 입히세요":
            TrialMarks<TrialGoal?$"4개 이상 매치로 각인 {TrialMarks}/{TrialGoal}":
            FinalRound?"보스 "+EnemyName(3)+" 처치":encounter?.LeaderKind==4?EnemyName(4)+"와 호위를 처치하세요":Dungeon==1?"금화 아래에서 매치해 맨 아래로 떨어뜨리세요.":Dungeon==2?"4개 이상 매치로 추가 피해를 주세요.":InBelfry?"사슬 옆에서 매치해 봉인을 깨세요.":"몬스터를 모두 처치하세요";
        public event Action<int> HeroSkillActivated;
        public event Action<int,int> ExperienceGained;
        internal Action<int> PresentShield;

        // Some wards are granted and spent inside EndTurn, before the next board render.
        void AddShield(int amount)
        {
            shield+=amount;
            if(amount>0)PresentShield?.Invoke(shield);
        }
        internal event Action<Foe> EnemyDefeated;
        [Serializable]
        public struct DamageTotal { public int hp, armor, hits; }
        public readonly DamageTotal[] damageBySpecies=new DamageTotal[RaidCodex.Species.Length];
        public event Action<Foe,int> FoeStruck;
        internal Func<int,int[],bool,Func<int,Task>,Task> PresentHeroSkill;
        public int room,turn,hp=MaxHealth,shield,kills,rewards,pin=-1,pinUses,combo;
        public bool victory, cleared;
        public string message;
        internal readonly bool[] bottleFire=new bool[Cells];
        public readonly int[] fire=new int[Cells], mirrors=new int[Cells], traps=new int[Cells];
        readonly HashSet<Foe> freshMirrors=new HashSet<Foe>();
        int arrivals;
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        // Keep the first four picks close together. Once a build has taken
        // shape, add an extra point per level, then two from level eight.
        public static int RequiredExperience(int level) =>
            4+2*(level-1)+Math.Max(0,level-4)+Math.Max(0,level-7);
        public int ExperienceToNext => RequiredExperience(Level);
        bool bossEnraged;
        readonly int startRoute;
        public int Region => startRoute;
        public int Remaining => arrivals;
        public readonly List<int> sightings=new List<int>();
        public BellBattle(int hero,int seed,string bossName="수정 바위게",int startRoute=0,int[] party=null,ExpeditionProfile profile=null,int dungeon=0,int dungeonStage=0,bool festival=false)
        {
            this.startRoute=startRoute;
            festivalBattle=festival;
            AugmentProgress=profile?.AugmentProgress ?? 0;
            this.hero=ActiveHero=hero;Party=(party??profile?.Party??new[]{hero}).Distinct().Take(5).ToArray();
            training=new int[BellCodex.Heroes.Length];tiers=new int[BellCodex.Heroes.Length];
            Array.Fill(tiers,-1);
            essencePower=new int[training.Length];
            foreach(int id in Party)
            {
                var weapon=profile?.BattleWeapon(id);
                training[id]=weapon==null?0:EquipmentCodex.SpellPower(weapon,false);
                essencePower[id]=weapon==null?0:EquipmentCodex.SpellPower(weapon,true);
                tiers[id]=weapon?.tier ?? (profile==null && party!=null?EquipmentCodex.SkillTier:-1);
            }
            Configure(profile);
            baseAttack=profile?.Attack(hero) ?? BaseAttack;
            companions=profile?.TravelTeam(dungeon) ?? Array.Empty<GuildPet>();
            Dungeon=dungeon;
            DungeonStage=dungeon==0?1:Math.Clamp(dungeonStage==0 && InBelfry?BelfryEntry.Stage:dungeonStage,1,DungeonChallenge.Limit(dungeon));
            ChallengeRegion=dungeon==0?startRoute:festival?0:DungeonChallenge.Threat(dungeon,DungeonStage);
            Warning=festival?FestivalAlarm(dungeon,DungeonStage):WarningAt(dungeon,DungeonStage);
            var workshop=WorkshopDungeon.For(dungeon);
            if(workshop!=null)Workshop=new WorkshopBoard(workshop,DungeonStage);
            RoundLimit=RoundsFor(dungeon,startRoute);
            baseHealth=profile?.StartingGateHealth ?? MaxHealth;hp=HealthLimit;
            random=new System.Random(seed);board=new RuneBoard(random,expeditionOpening:dungeon==0){Workshop=Workshop};
            board.PriorityLane=()=>UrgentEnemy()?.x??2;
            if(InBelfry)board.Sealed=RuneSealed;
            NextRoom();
        }
        Foe At(int x,int y) => foes.Find(f=>f.Covers(x,y));
        bool Fits(Foe f,int x,int y)
        {
            if(x<0 || y<0 || x+f.size>Columns || y+f.size>Rows)return false;
            for(int dy=0;dy<f.size;dy++)for(int dx=0;dx<f.size;dx++){var o=At(x+dx,y+dy);if(o!=null && o!=f)return false;}
            return true;
        }
        int dropSequence;
        Foe Add(int x,int y,int kind,bool reinforcement=false)
        {
            if(At(x,y)!=null)return null;
            int id=Scenery*5+kind;
            var f=new Foe{x=x,y=y,kind=kind,species=id,armor=RaidCodex.Armor(id),
                clock=RaidCodex.Period(id)};
            if(Dungeon!=1 && Workshop==null)sightings.Add(id);
            int troopHp=encounter.LeaderKind<0 ? encounter.TargetHealth : Dungeon>0 ?
                DungeonChallenge.TroopHealth(ChallengeRegion) : encounter.EscortHealth;
            int rolePercent=kind switch { 1=>65, 2=>78, 4=>90, _=>100 };
            f.hp=(troopHp*rolePercent+50)/100;
            if(Dungeon==1)f.armor+=kind==3?Percent(encounter.TargetHealth,VaultBossArmorPercent):Percent(f.hp,VaultArmorPercent);
            if(Dungeon>0)f.hp=Percent(f.hp,DungeonHealthPercent);
            if(!reinforcement)f.dropIndex=dropSequence++;
            JoinTower(f);f.maxHp=f.hp;foes.Add(f);return f;
        }
        public int VaultCoinCell { get; private set; } = -1;
        int EntranceLane()
        {
            if(Dungeon==1)return VaultCoinCell%Columns;
            if(Dungeon==2)return (TrialInk<0?room-1:TrialInk+room-1)%Columns;
            if(InBelfry)return ResonantChannel>=0?2*ResonantChannel+(room+DungeonStage)%2:room==1?1:2*(room-2)%Columns;
            int cell=Dungeon switch {
                WorkshopDungeon.Lockyard=>Array.FindIndex(Workshop.Rocks,n=>n>0),
                WorkshopDungeon.Glasshouse=>Workshop.Bulbs[0].A,
                WorkshopDungeon.Lampworks=>Array.FindIndex(board.runes,r=>r.glass),
                WorkshopDungeon.Garden=>Array.FindIndex(Workshop.Beds,planted=>planted),
                _=>Workshop.SailChannel>=0?2*Workshop.SailChannel:1
            };
            return cell<0?(room+DungeonStage)%Columns:cell%Columns;
        }
        public int VaultBonus { get; private set; }
        internal int VaultRecovered { get; private set; }
        internal int VaultGoal => Dungeon==1?DungeonCourses.Vaults[DungeonStage-1].Goal(room):0;
        internal const int CoinValue = 15;

        internal int VaultReleaseCell(List<RuneMatch> matches)
        {
            int below=VaultCoinCell-RuneBoard.Width;
            if(below<0 || below==pin || !board.runes[below].Plain)return -1;
            int coinRow=VaultCoinCell/RuneBoard.Width;
            return matches.Any(m=>!m.wildcard && (m.cells.Count>=4 && m.cells.Any(i=>i/RuneBoard.Width==coinRow) ||
                m.horizontal && m.cells.Any(i=>i/RuneBoard.Width==coinRow-1 && RuneBoard.Adjacent(i,below)))) ? below : -1;
        }

        void SettleVaultCoin()
        {
            if (VaultCoinCell < 0) return;
            VaultCoinCell = Array.FindIndex(board.runes, rune => rune.coin);
            if (VaultCoinCell < 0 || VaultCoinCell >= RuneBoard.Width) return;
            board.runes[VaultCoinCell].coin = false;
            VaultBonus += CoinValue;
            VaultRecovered++;
            if(VaultRecovered<VaultGoal)PlaceVaultCoin();
            else VaultCoinCell = -1;
        }

        void PlaceVaultCoin()
        {
            VaultCoinCell=DungeonCourses.Vaults[DungeonStage-1].Cell(room,VaultRecovered);
            board.runes[VaultCoinCell].coin=true;
        }

        public void NextRoom()
        {
            room++;foes.Clear();Array.Clear(fire,0,Cells);Array.Clear(bottleFire,0,Cells);Array.Clear(mirrors,0,Cells);Array.Clear(traps,0,Cells);
            TrialMarks=trialMarksThisTurn=0;trialInked=false;
            turn=combo=0;cleared=bossEnraged=finisherBlocked=false;pin=-1;pinUses=HasWeapon(5)?1:0;
            shield=0;
            openedSeals.Clear();
            roomStartSeals=SealsBroken;roomStartTolls=Tolls;
            Workshop?.BeginRoom(room,board);
            if (Dungeon == 1)
            {
                if (VaultCoinCell >= 0) board.runes[VaultCoinCell].coin = false;
                VaultRecovered=0;
                PlaceVaultCoin();
                board.EnsureMove();
            }
            keepWard=false;blessUntil=-1;storm=0;
            if(room==1 && Oath(3))hp=Percent(HealthLimit,Belfry.CrackedGatePercent);
            encounter=Dungeon==0 ? RegionalEncounter.Get(Region,room) : RegionalEncounter.DungeonRound(Dungeon,ChallengeRegion,room);
            if(Dungeon>0)encounter.ArrangeDungeon(Dungeon,DungeonStage,room,RoundLimit,EntranceLane());
            encounterLeader=null; regionalLeader=null; FeaturedFoe=null; objectiveGuard=null; patternCount=0; nextPatternTurn=3; tideInterrupted=false;
            arrivals=encounter.ReserveCount;
            dropSequence=0;
            var opening=encounter.Lanes;
            if(FinalRound)
            {
                int bossRow=Dungeon>0?3:Region<4?4:3;
                var boss=Add(2,bossRow,3);
                FeaturedFoe=boss;
                boss.size=2;boss.hp=boss.maxHp=Dungeon>0?Percent(encounter.TargetHealth,DungeonHealthPercent):encounter.TargetHealth;
                if(Dungeon==0 && Region==0)encounterLeader=boss;
                else {regionalLeader=boss;nextPatternTurn=BossTechnique.OpeningTurn(BossRegion,true,Dungeon);}
            }
            for(int x=0;x<Columns;x++)
            {
                int kind=opening[x];
                if(kind<0 || FinalRound && (x==2 || x==3 || kind==3))continue;
                Add(x,Math.Max(1,encounter.EntryRow(Region,room,x,kind)-(Oath(1)?1:0)),kind);
            }
            if(encounter?.LeaderKind==4)
            {
                var leader=foes.Single(f=>f.kind==4);
                FeaturedFoe=leader;
                leader.hp=leader.maxHp=encounter.TargetHealth;
                if(Region==0)encounterLeader=leader;
                else
                {
                    regionalLeader=leader;
                    nextPatternTurn=BossTechnique.For(Region,false).Period;
                    lastSentinelKills=kills;lastStruckLane=leader.x;
                }
            }
            // New arrivals cast different shadows on the board carried from the previous room.
            if(InBelfry)board.EnsureMove();
            if(Dungeon>0 && room==1)board.PrepareDungeonEntrance(this);
            message=Dungeon switch {
                1=>"금화 밑의 보석을 지워 바닥까지 내리세요",
                2=>NeedsInk?"각인을 새긴 뒤 "+BellCodex.Colors[TrialInk]+" 보석을 맞추세요":"같은 색 4개를 한 번에 맞춰 각인을 새기세요",
                Belfry.Mode=>FinalRound?"이 방에서 마지막 종을 울리세요":"사슬 바로 옆에서 보석을 맞추세요",
                WorkshopDungeon.Lockyard=>Enumerable.Range(0,RuneBoard.Count).Any(i=>Workshop.Seam(i)>0)?"바위의 금빛 홈 옆에서 맞추세요":"바위 바로 옆에서 보석을 맞추세요",
                WorkshopDungeon.Glasshouse=>"얼음 속 보석을 맞추거나 얇은 얼음 옆에서 3매치",
                WorkshopDungeon.Lampworks=>Workshop.NeedsLargeLamp?"구슬 4개를 잇거나 3개씩 합쳐 불씨를 모으세요":"유리구슬을 옮겨 같은 줄에 3개를 모으세요",
                WorkshopDungeon.Garden=>DungeonStage<6?"젖은 칸에서 꽃밭 쪽으로 보석을 맞추세요":"젖은 칸과 꽃밭을 한 번에 맞추세요",
                WorkshopDungeon.Ferry=>Workshop.MarkedHubs?"물길의 밝은 축을 눌러 보석을 돌리세요":"보석 네 개 사이의 축을 눌러 돌리세요",
                _=>Region==0 && room==1?"같은 색 보석을 3개 맞추세요. 보석마다 기본탄이 날아갑니다.":Objective
            };
        }
        public void StartTurn()
        {
            turn++;expeditionTurn++;combo=0;
            if(TripMode==Trip.Tower && Rule==3 && turn%3==0)foreach(var foe in foes)foe.armor+=4;
            trialMarksThisTurn=0;
            freshMirrors.Clear();enhancedThisTurn=false;LastSpell=null;
            StartAugmentTurn();
        }
        bool Has(int id)=>cards.Contains(id);
        public Task<bool> TryPinRune(int cell)
        {
            if (pinUses <= 0 || cell < 0 || cell >= RuneBoard.Count || board.runes[cell].coin || board.Fixed(cell) || RuneSealed(cell)) return Task.FromResult(false);
            pin = cell;
            pinUses--;
            return Task.FromResult(true);
        }
        bool Slow(Foe f)
        {
            if(f==null || f.slowTurn==turn || f.resistTurn==turn)return false;
            if(RaidCodex.TraitFor(f.species)==2 && !f.traitUsed){f.traitUsed=true;f.resistTurn=turn;return false;}
            f.clock++;f.slowTurn=turn;return true;
        }
        Task Damage(Foe f,int amount,int color=-1,bool poisonKill=false) =>
            DealDamage(f,amount,color,poisonKill,-1);

        // Preview and resolve a hit with the same rounding, before armor absorbs it.
        int IncomingDamage(Foe f,int amount,int color)
        {
            if(color>=0 && f.petMark>0)amount=Percent(amount,120);
            if(TripMode==Trip.Tower && Rule==2 && color>=0)amount=Percent(amount,color==RaidCodex.Weakness(f.species)?150:80);
            if(color==RaidCodex.Weakness(f.species))amount=Percent(amount,100+WeaknessPercent);
            else if(RaidCodex.TraitFor(f.species)==3 && f.armor>0 && color>=0)amount=Math.Max(1,amount-1);
            if(InBelfry && FinalRound && f==FeaturedFoe && WardTolls<TollGoal && amount>0)amount=Percent(amount,50);
            return f.waxSeal?Math.Max(0,amount-3):amount;
        }

        bool finisherBlocked;
        Task DealDamage(Foe f,int amount,int color,bool poisonKill,int baseSpellId)
        {
            if(f==null || f.hp<=0 || !foes.Contains(f))return Task.CompletedTask;
            if(f==regionalLeader && turn==nextPatternTurn && color==RaidCodex.Weakness(f.species))tideInterrupted=true;
            if(color>=0)lastStruckLane=f.x;
            amount=IncomingDamage(f,amount,color);
            f.waxSeal=false;
            int before=f.hp;
            int soaked=Math.Min(f.armor,amount);f.armor-=soaked;
            flashes.Add(f.Cell);f.hp-=amount-soaked;
            if(!f.traitUsed && RaidCodex.TraitFor(f.species)==1 && f.hp>0 && f.hp*2<=f.maxHp){f.traitUsed=true;f.poison=0;f.armor++;}
            if(!f.traitUsed && RaidCodex.TraitFor(f.species)==5 && poisonKill && f.hp<=0){f.traitUsed=true;f.hp=1;f.poison=0;}
            if(f.hp<=0 && FinalRound && f.kind==3 && PuzzleObjectivePending){f.hp=1;finisherBlocked=true;}
            f.hp=Math.Max(0,f.hp);
            f.lastHpLoss=before-f.hp;f.lastAbsorbed=soaked;f.lastBaseSpellId=baseSpellId;
            contactCell=f.Cell;totalWorn+=soaked;
            Sources[(int)source]+=f.lastHpLoss;
            damageBySpecies[f.species].hp+=f.lastHpLoss;
            damageBySpecies[f.species].armor+=soaked;
            damageBySpecies[f.species].hits++;
            FoeStruck?.Invoke(f,color);
            if(f.kind==4 && color>=0 && f.clock==1)f.clock=3;
            if(f.kind==3 && f.hp>0 && !bossEnraged && f.hp*2<=f.maxHp)
            {
                bossEnraged=true;
                if(f==encounterLeader){nextPatternTurn=turn+1;tideInterrupted=false;}
                foreach(var bell in foes.Where(b=>b.kind==4))bell.clock=2;
            }
            if(f.hp>0)return Task.CompletedTask;
            int x=f.x,y=f.y;
            if(encounterLeader!=null && FinalRound && f!=encounterLeader && (x==0 || x==Columns-1) && turn==nextPatternTurn)tideInterrupted=true;
            foes.Remove(f);kills++;
            PassSeed(f);
            foreach(var ally in foes.Where(n=>RaidCodex.TraitFor(n.species)==7 && n.y==y && !n.traitUsed)){ally.traitUsed=true;ally.armor++;}
            // Replacement guards keep the puzzle under pressure after the authored wave has paid its XP.
            if(f==objectiveGuard)return Task.CompletedTask;
            if(f.dropIndex>=0)EnemyDefeated?.Invoke(f);
            int earned = RaidCodex.ExperienceFor(f.species);
            Experience += earned;
            while (Experience >= ExperienceToNext)
            {
                Experience -= ExperienceToNext;
                Level++;
                rewards++;
            }
            // Keep the XP and level. A draft after the last kill has no future turn.
            if(rewards>0 && !RankedRules && GuardianDefeated)rewards=0;
            ExperienceGained?.Invoke(f.Cell, earned);
            return Task.CompletedTask;
        }
        Task HitCell(int x,int y,int n)=>Damage(At(x,y),n);
        async Task Column(int x,int n){foreach(var f in foes.Where(f=>f.LaneGap(x)==0).ToArray())await Damage(f,n);}
        async Task Push(Foe f)
        {
            if(f==null || f.hp<=0)return;
            if(f.kind>=3 || f.y==BackRow || At(f.x,f.y+1)!=null)await Damage(f,ScaleAttack(75));
            else {f.y++;Enter(f);}
        }
        void Enter(Foe f)
        {
            int region=RaidCodex.TraitFor(f.species);
            if(!f.traitUsed){
                if((region==0 && f.y==2) || (region==4 && f.y==1)){f.armor+=region==0?1:2;f.traitUsed=true;}
                if(region==9 && f.y==2){f.hp=Math.Min(f.maxHp,f.hp+Percent(f.maxHp,2));f.traitUsed=true;}
                if(region==8 && f.y<BackRow){
                    var ally=foes.Where(n=>n!=f && n.y==f.y).OrderBy(n=>Math.Abs(n.x-f.x)).FirstOrDefault();
                    if(ally!=null){ally.armor++;f.traitUsed=true;}
                }
            }
            // A large foe consumes the snares under its feet, but is held only once.
            int trap=0;
            for(int y=f.y;y<f.y+f.size;y++)
            for(int x=f.x;x<f.x+f.size;x++){
                int cell=y*Columns+x,value=traps[cell];
                if(value==0)continue;
                traps[cell]=0;
                trap=Math.Max(trap,value);
                _=Cue(BattleCue.TrapSprung,cell);
                if(value==3)foreach(var n in foes)
                    if(n!=f && y>=n.y && y<n.y+n.size && n.LaneGap(x)==1)n.poison=Math.Max(n.poison,2);
            }
            if(trap==1)Slow(f);
            if(trap>=2){f.rooted=true;f.poison=Math.Max(f.poison,2);}
        }
        int FireUnder(Foe f)
        {
            for(int y=f.y;y<f.y+f.size;y++)
            for(int x=f.x;x<f.x+f.size;x++)
                if(fire[y*Columns+x]>0)return y*Columns+x;
            return -1;
        }
        public void BeginCascade(){
            combo++;PeakChain=Math.Max(combo,PeakChain);flashes.Clear();LastSpell=null;
            if(combo==2)ShowBonus(94);
        }
        public const int VaultArmorPercent=8,VaultBossArmorPercent=12;
        public static int TrialShotPercent(int gems)=>GemPercent+(gems>=5?40:gems==4?20:0);
        public Task SpellContact(Foe foe,RuneMatch match)
        {
            int percent=Dungeon==2?TrialShotPercent(match.cells.Count):GemPercent;
            var prior=source;
            source=match.detonated || match.wildcard ? DamageFrom.Powers:DamageFrom.Gems;
            try{return Damage(foe,VolleyPower(match,percent),match.color);}
            finally{source=prior;}
        }
        public async Task FinishVolley(RuneMatch m,List<Foe> path,bool echo)
        {
            if(echo)return;
            CaptureAugmentConditions(m);
            foreach(var f in path.Distinct())
            {
                if(mirrors[f.Cell]==0 || freshMirrors.Contains(f))continue;
                mirrors[f.Cell]=0;
                await Cue(BattleCue.MirrorBurst,f.Cell);
                foreach(var nearby in foes.Where(n=>n.y==f.y && Math.Abs(n.x-f.x)==1).ToArray())
                    await Damage(nearby,ScaleAttack(75),1);
            }
            try{
                source=DamageFrom.Weapon;
                await InvokeSpells(m,path.FirstOrDefault(f=>f.hp>0));
                source=DamageFrom.Augment;
                await ResolveMatchAugments(m);
            }finally{source=DamageFrom.Field;}
        }
        public async Task Resolve(List<RuneMatch> matches)
        {
            RememberGoals();
            PowerCount+=matches.Count(m=>m.detonated || m.wildcard);
            if(InBelfry)await BreakSeals(matches);
            if(TrialMarks<TrialGoal || NeedsInk)
            {
                int marks=matches.Where(m=>!m.wildcard).Select(m=>m.cells.Count>=4?
                    (m.cells.Count>=5?2:1)+(TrialInk>=0 && m.color==TrialInk?1:0):
                    m.cells.Any(i=>board.runes[i].engraved)?1:0).DefaultIfEmpty(0).Max();
                TrialMarks=Math.Min(TrialGoal,TrialMarks+Math.Max(0,marks-trialMarksThisTurn));
                trialMarksThisTurn=Math.Max(trialMarksThisTurn,marks);
                if(NeedsInk && TrialMarks>0 && matches.Any(m=>!m.wildcard && m.color==TrialInk))trialInked=true;
            }
            var removed=new HashSet<int>();var replacements=new Dictionary<int,Rune>();
            int release=VaultReleaseCell(matches);
            if(release>=0)removed.Add(release);
            foreach(var m in matches)
            {
                removed.UnionWith(m.cells);
                if(!m.wildcard && !m.glass && (m.natural==0?m.cells.Count:m.natural)>=4)
                {
                    var power=m.prize!=RunePower.None?m.prize:board.Classify(m);
                    bool star=power==RunePower.Star;
                    // A direct match takes one layer off. Keep the reward on that
                    // match but outside any socket which will still be frozen.
                    int prize=m.origin;
                    if(board.IceLayers(prize)>1)
                        prize=m.cells.Where(i=>board.IceLayers(i)<=1).DefaultIfEmpty(-1).First();
                    if(prize>=0)replacements[prize]=new Rune(m.color){star=star,engraved=!star,power=power};
                }
            }
            // Thread weaving may cross an unmatched special. Do not erase a stored core.
            foreach(int slot in replacements.Keys.Where(i=>!removed.Contains(i) && board.runes[i].essence).ToArray())replacements.Remove(slot);
            int earned=Workshop?.Resolve(matches,replacements)??0;
            if(earned>0)await WorkshopBenefit(earned);
            string weave;
            source=DamageFrom.Weapon;
            try{weave=await ResolveWeave(matches, removed, replacements);}
            finally{source=DamageFrom.Field;}
            foreach(var pair in replacements){removed.Remove(pair.Key);board.runes[pair.Key]=pair.Value;}
            board.Fall(removed,removed.Contains(pin)?-1:pin);pin=-1;
            SettleVaultCoin();Intercept();
            // A killing blow intercepted by the puzzle ward lands when its last seal opens.
            if(finisherBlocked && FeaturedFoe?.hp==1 && !PuzzleObjectivePending)
                await Damage(FeaturedFoe,FeaturedFoe.armor+4);
            message=earned>0 ? Workshop.Progress+"  ·  "+(Workshop.Complete?"목표 달성":"성공") :
                weave??LastSpell??string.Join("  ·  ",matches.Select(m=>$"{BellCodex.Colors[m.color]} 보석 {m.cells.Count}개"));
        }
        public async Task EndTurn()
        {
            combo=0;
            enemyActions.Clear();
            source=DamageFrom.Companion;
            try{await ResolvePets();}finally{source=DamageFrom.Field;}
            await StormTurn();
            bool CombatOver()=>hp<=0 || GuardianDefeated;
            foreach(var f in foes.OrderBy(f=>f.y).ThenBy(f=>f.x).ToArray())
            {
                if(CombatOver())break;
                if(f.hp<=0 || (f==objectiveGuard && !PuzzleObjectivePending))continue;
                int hot=FireUnder(f);
                if(hot>=0){_=FireCue(BattleCue.Burn,bottleFire[hot],f.Cell);await Damage(f,ScaleAttack(StatusPercent));}
                if(f.hp>0 && f.burn>0){
                    f.burn--;
                    _=FireCue(BattleCue.Burn,f.bottleBurn,f.Cell);
                    if(f.burn==0)f.bottleBurn=false;
                    await Damage(f,ScaleAttack(StatusPercent));
                }
                if(f.hp>0 && f.poison>0){f.poison--;_=Cue(BattleCue.Poison,f.Cell);await Damage(f,ScaleAttack(StatusPercent),-1,true);}
                if(f.hp<=0)continue;
                f.marked=Math.Max(0,f.marked-1);f.petMark=Math.Max(0,f.petMark-1);
                if(f.seed>0){await TickSeed(f);if(f.hp<=0)continue;}
                // A frozen foe neither moves nor counts down to its action.
                bool held=f.frozen>0;
                if(held)f.frozen--;else f.clock--;
                if(held || f.rooted || f.slowTurn==turn){
                    if(!held)f.rooted=false;
                }
                else if(f.y>0 && Fits(f,f.x,f.y-1)){
                    int from=f.Cell;f.y--;Enter(f);
                    enemyActions.Add(new EnemyAction{from=from,to=f.Cell,kind=f.kind,action=ActionKind.Move});
                }
                else if(f.y==0){
                    await Strike(f);
                    if(f.kind!=3 && f!=encounterLeader && f!=regionalLeader){foes.Remove(f);continue;}
                    if(f.hp>0){
                        var returnCell=Enumerable.Range(1,Cells-1).OrderByDescending(cell=>cell/Columns)
                            .ThenBy(cell=>Math.Abs(cell%Columns-f.x)).FirstOrDefault(cell=>Fits(f,cell%Columns,cell/Columns));
                        if(returnCell!=0){f.x=returnCell%Columns;f.y=returnCell/Columns;Enter(f);}
                    }
                    continue;
                }
                if(f.hp>0 && !held && f.clock<=0){
                    f.clock=RaidCodex.Period(f.species);
                    if(RaidCodex.TraitFor(f.species)==6)f.hp=Math.Min(f.maxHp,f.hp+Percent(f.maxHp,1));
                    if(f.kind==2 && arrivals>0 && Spawn()!=null){arrivals--;enemyActions.Add(new EnemyAction{from=f.Cell,to=f.Cell,kind=f.kind,action=ActionKind.Summon});}
                    else if(f.kind==1)await Strike(f,Percent(BreachOf(f),50));
                    else if(f.kind==4 && f!=FeaturedFoe){var ally=foes.Where(n=>n!=f).OrderBy(n=>n.armor).ThenBy(n=>n.y).FirstOrDefault();if(ally!=null){ally.armor=Math.Max(ally.armor,Math.Min(4,ally.armor+2));}}
                }
                if(hp<=0)break;
            }
            // A seed may have moved to a foe that already acted. A bloom can transfer another one.
            while(!CombatOver())
            {
                var pending=foes.Find(f=>f.seed>0 && f.seedTick!=turn);
                if(pending==null)break;
                await TickSeed(pending);
            }
            if(hp>0 && encounterLeader!=null && encounterLeader.hp>0 && turn==nextPatternTurn)ResolveBrookPattern();
            if(hp>0 && regionalLeader!=null && regionalLeader.hp>0 && turn==nextPatternTurn)await ResolveRegionalPattern();
            for(int i=0;i<Cells;i++)if(fire[i]>0 && --fire[i]==0)bottleFire[i]=false;
            await Pressure();
            shield=Math.Min(keepWard?ScaleHealth(2):0,shield);keepWard=false;
            if(hp>0)Workshop?.AdvanceFrost(turn);
            SettleEncounter();
            RefreshBellWard();
            if(Timed && ExpeditionTurn>=20 && hp>0)cleared=victory=true;
            if(hp>0)EndAugmentTurn();
            board.EnsureMove();
        }
        void SettleEncounter()
        {
            bool bossDefeated=FinalRound && foes.All(f=>f.kind!=3);
            if(bossDefeated)arrivals=0;
            else if(hp>0 && arrivals>0 && (foes.Count==0 || turn%encounter.Interval==0) && Spawn()!=null)arrivals--;

            bool onlyGuard=foes.Count==1 && foes[0]==objectiveGuard;
            bool enemiesCleared=FinalRound?bossDefeated:arrivals==0 && (foes.Count==0 || onlyGuard);
            bool objectivePending=PuzzleObjectivePending;
            cleared=enemiesCleared && !objectivePending;
            victory=FinalRound && cleared && hp>0;
            if(hp>0 && objectivePending && foes.Count==0)
            {
                objectiveGuard=Spawn(encounter.ReserveKind,InBelfry?2:room==1?4:2);
                if(InBelfry && objectiveGuard!=null)
                    openedSeals.RemoveWhere(cell=>cell%RuneBoard.Width==objectiveGuard.x);
                message=Objective;
            }
        }
        void ResolveBrookPattern()
        {
            var escorts=foes.Where(f=>f!=encounterLeader).OrderBy(f=>f.y).ThenBy(f=>f.x);
            var wave=FinalRound ? escorts.Where(f=>f.x==0 || f.x==Columns-1) : escorts.Take(1);
            if(tideInterrupted)message="호위를 처치해 급류를 차단했습니다";
            else
            {
                SignalTechnique(encounterLeader);
                bool advanced=false;
                foreach(var f in wave.ToArray())
                    if(f.y>0 && Fits(f,f.x,f.y-1))
                    {
                        int from=f.Cell;f.y--;Enter(f);
                        enemyActions.Add(new EnemyAction{from=from,to=f.Cell,kind=f.kind,action=ActionKind.Move});
                        advanced=true;
                    }
                if(advanced)message=FinalRound?"급류가 양끝의 호위를 밀어냈습니다":"북울음메기가 선두 호위를 전진시켰습니다";
            }
            if(FinalRound && bossEnraged && foes.Count(f=>f.kind==4)<2)Spawn(4);
            nextPatternTurn=turn+3;tideInterrupted=false;
        }
        Foe Spawn(int kind=-1,int row=BackRow)
        {
            if(encounterLeader!=null && FinalRound && foes.Count(f=>f.kind==4)>=2)return null;
            var cols=Enumerable.Range(0,Columns).Where(x=>At(x,row)==null).ToList();
            if(cols.Count==0)return null;
            int lane=cols[random.Next(cols.Count)];
            // Forced guards and boss reinforcements can repeat indefinitely.
            var f=Add(lane,row,kind>=0 ? kind : encounter.ReserveKind,kind>=0);
            Enter(f);return f;
        }
        Task Strike(Foe f,int? power=null)
        {
            if(InBelfry && FinalRound && WardTolls<TollGoal && f==FeaturedFoe && !power.HasValue)
                openedSeals.RemoveWhere(cell=>f.LaneGap(LaneForRune(cell))==0);
            int from=f.Cell, before=hp;
            int attack=power??BreachOf(f);
            if(TripMode==Trip.Tower && Rule==4)attack=Percent(attack,125);
            int blocked=Math.Min(shield,attack);
            shield-=blocked;hp=Math.Max(0,hp-(attack-blocked));
            enemyActions.Add(new EnemyAction{from=from,to=from,kind=f.kind,source=f,ranged=power.HasValue,action=ActionKind.Attack,
                hpAfter=Math.Max(0,hp),shieldAfter=shield,hpLost=Math.Max(0,before-Math.Max(0,hp)),absorbed=blocked});
            return Task.CompletedTask;
        }
        public List<int> Offer(bool introduceUnlock=false)
        {
            return OfferRewards(introduceUnlock);
        }
    }
}
