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
        public int petMark, burn;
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
        public readonly System.Random random;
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
        internal int AttackWithBonus(int extraPercent) => Percent(baseAttack,100+AugmentAttackPercent+extraPercent);
        internal int HealthWithBonus(int extraPercent) => Percent(baseHealth,100+AugmentHealthPercent+extraPercent);
        public const int GemPercent=50, StatusPercent=30, WeaknessPercent=20;
        static int Percent(int value,int percent) => percent<=0 ? 0 : Math.Max(1,(int)(((long)value*percent+50)/100));
        public int ScaleAttack(int percent) => Percent(AttackPower,percent);
        public int ScaleHealth(int percent) => Percent(HealthLimit,percent);
        static void Burn(Foe foe,int turns){if(foe!=null && foe.hp>0)foe.burn=Math.Max(foe.burn,turns);}
        public readonly int Dungeon, RoundLimit;
        public readonly int AugmentProgress;
        public int ActiveHero {get;private set;}
        readonly int[] tiers;
        int AttackBonus(int id)=>training[id];
        public bool SkillReady(int id)=>id>=0 && id<tiers.Length && tiers[id]>=EquipmentCodex.SkillTier;
        bool SupportReady(int id)=>tiers[id]>=EquipmentCodex.SupportTier;
        public int Stage => room==RoundLimit?6:Math.Min(5,(room-1)*6/Math.Max(1,RoundLimit-1));
        public bool FinalRound => room==RoundLimit;
        RegionalEncounter encounter;
        Foe encounterLeader;
        public Foe FeaturedFoe {get; private set;}
        int nextPatternTurn;
        bool tideInterrupted;
        public string EncounterName => encounter?.Phase ?? (FinalRound?"우두머리":Stage<2?"선발대":Stage<4?"지원대":"전위대");
        public string Forecast
        {
            get
            {
                if(regionalLeader!=null && regionalLeader.hp>0 && nextPatternTurn==turn+1)
                    return BossTechnique.For(BossRegion,FinalRound,Dungeon).Name+" 예고 · "+BellCodex.Colors[RaidCodex.Weakness(regionalLeader.species)]+" 명중으로 차단";
                if(encounterLeader==null || encounterLeader.hp<=0 || nextPatternTurn!=turn+1)return "";
                return encounterLeader.kind==4 ? "다음 턴 · 북울음메기가 선두 호위를 전진시킵니다" : "다음 턴 · 1·6열 급류! 양끝 호위 처치로 차단";
            }
        }
        public string Location => Dungeon==1?"금화금고":Dungeon==2?"각인의 시련":InBelfry?"침묵의 종탑 "+belfryStage+"단계":RaidCodex.Routes[Region];
        public string RoundStory => Dungeon switch {
            1 => $"금화 아래 같은 열의 보석을 없애세요. 금화를 바닥까지 내리면 승리 보상에 은화 {CoinValue}개가 추가됩니다. 금고의 적은 체력의 {VaultArmorPercent}%, 보스는 {VaultBossArmorPercent}%만큼 추가 방어도를 갖습니다.",
            2 => $"4매치 기본탄은 공격력의 {TrialShotPercent(4)}%, 5개 이상은 {TrialShotPercent(5)}% 피해를 줍니다.",
            Belfry.Mode => "몬스터가 성문에 가까울수록 그 열의 보석이 위에서부터 봉인됩니다. 사슬의 상하좌우에서 매치하면 그 칸이 이번 라운드 동안 열리며 그 몬스터에게 공격력의 "+Belfry.BreakPercent+"% 피해를 주고 종이 하나 켜집니다. 종 "+Belfry.BellCount+"개가 모두 켜지면 타종: 모든 몬스터에게 공격력의 "+Belfry.TollPercent+"% 피해를 주고 일반 병력을 한 칸 밀어냅니다.",
            _ => RaidCodex.ChapterStory(Region)
        };
        internal static readonly string[] VaultGuardNames={"금실 달팽이","금가루 나방","봉랍 두꺼비","왕관 사슴벌레","엽전 거북"};
        internal string EnemyName(int kind) => Dungeon==1?VaultGuardNames[kind]:RaidCodex.Species[Scenery*5+kind];
        public string Objective => FinalRound?"보스 "+EnemyName(3)+" 처치":encounter?.LeaderKind==4?EnemyName(4)+"와 호위를 처치하세요":Dungeon==1?"금화 아래에서 매치해 맨 아래로 떨어뜨리세요.":Dungeon==2?"4개 이상 매치로 추가 피해를 주세요.":InBelfry?"사슬 옆에서 매치해 봉인을 깨세요.":"몬스터를 모두 처치하세요";
        public event Action<int> HeroSkillActivated;
        public event Action<int,int> ExperienceGained;
        public struct DamageTotal { public int hp, armor, hits; }
        public readonly DamageTotal[] damageBySpecies=new DamageTotal[RaidCodex.Species.Length];
        public event Action<Foe,int> FoeStruck;
        internal Func<int, int, Task> PresentHeroSkill;

        async Task CastHeroSkill(int sourceRune,int targetCell)
        {
            if (PresentHeroSkill != null) await PresentHeroSkill(sourceRune,targetCell);
            HeroSkillActivated?.Invoke(ActiveHero);
        }
        public int room,turn,hp=MaxHealth,shield,kills,rewards,pin=-1,pinUses,combo;
        public bool victory, cleared;
        public string message;
        public readonly int[] fire=new int[Cells], mirrors=new int[Cells], traps=new int[Cells];
        readonly HashSet<Foe> freshMirrors=new HashSet<Foe>();
        int arrivals;
        public int Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public static int RequiredExperience(int level) => 4 + 2 * (level - 1);
        public int ExperienceToNext => RequiredExperience(Level);
        bool bossEnraged;
        readonly int startRoute;
        public int Region => startRoute;
        public int Remaining => arrivals;
        public readonly List<int> sightings=new List<int>();
        public BellBattle(int hero,int seed,string bossName="수정 바위게",int startRoute=0,int[] party=null,ExpeditionProfile profile=null,int dungeon=0)
        {
            this.startRoute=startRoute;
            AugmentProgress=profile?.AugmentProgress ?? 0;
            this.hero=ActiveHero=hero;Party=(party??new[]{hero}).Distinct().Take(5).ToArray();
            training=new int[BellCodex.Heroes.Length];tiers=new int[BellCodex.Heroes.Length];
            essencePower=new int[training.Length];
            foreach(int id in Party)
            {
                var weapon=profile?.BattleWeapon(id);
                training[id]=weapon==null?0:EquipmentCodex.SpellPower(weapon,false);
                essencePower[id]=weapon==null?0:EquipmentCodex.SpellPower(weapon,true);
                tiers[id]=weapon?.tier ?? (profile==null?EquipmentCodex.SkillTier:0);
            }
            baseAttack=profile?.Attack(hero) ?? BaseAttack;
            companions=profile?.Pets.OrderBy(i=>i).Select(i=>GuildCollection.Data.pets[i]).ToArray() ?? Array.Empty<GuildPet>();
            Dungeon=dungeon;RoundLimit=dungeon==0?RaidCodex.Rounds(startRoute):dungeon==1?3:5;
            baseHealth=MaxHealth+(profile==null?0:profile.GearVitality);hp=HealthLimit;
            random=new System.Random(seed);board=new RuneBoard(random);NextRoom();
            if(InBelfry)board.Sealed=RuneSealed;
        }
        Foe At(int x,int y) => foes.Find(f=>f.Covers(x,y));
        bool Fits(Foe f,int x,int y)
        {
            if(x<0 || y<0 || x+f.size>Columns || y+f.size>Rows)return false;
            for(int dy=0;dy<f.size;dy++)for(int dx=0;dx<f.size;dx++){var o=At(x+dx,y+dy);if(o!=null && o!=f)return false;}
            return true;
        }
        Foe Add(int x,int y,int kind)
        {
            if(At(x,y)!=null)return null;
            int id=Scenery*5+kind;
            var f=new Foe{x=x,y=y,kind=kind,species=id,armor=RaidCodex.Armor(id),
                clock=RaidCodex.Period(id)};
            if(Dungeon!=1)sightings.Add(id);
            int troopHp=encounter.LeaderKind<0 ? encounter.TargetHealth : RegionalEncounter.Get(Region,1).TargetHealth;
            int rolePercent=kind switch { 1=>65, 2=>78, 4=>90, _=>100 };
            f.hp=(troopHp*rolePercent+50)/100;
            if(Dungeon==1)f.armor+=kind==3?Percent(encounter.TargetHealth,VaultBossArmorPercent):Percent(f.hp,VaultArmorPercent);
            if(InBelfry)f.hp=Percent(f.hp,BelfryHealthPercent);
            f.maxHp=f.hp;foes.Add(f);return f;
        }
        public int VaultCoinCell { get; private set; } = -1;
        public int VaultBonus { get; private set; }
        const int CoinValue = 15;

        void SettleVaultCoin()
        {
            if (VaultCoinCell < 0) return;
            VaultCoinCell = Array.FindIndex(board.runes, rune => rune.coin);
            if (VaultCoinCell < 0 || VaultCoinCell >= RuneBoard.Width) return;
            board.runes[VaultCoinCell].coin = false;
            VaultBonus += CoinValue;
            VaultCoinCell = -1;
        }

        public void NextRoom()
        {
            room++;foes.Clear();Array.Clear(fire,0,Cells);Array.Clear(mirrors,0,Cells);Array.Clear(traps,0,Cells);
            turn=combo=0;cleared=bossEnraged=false;pin=-1;pinUses=Party.Contains(5)?1:0;
            shield=0;
            openedSeals.Clear();
            if (Dungeon == 1)
            {
                if (VaultCoinCell >= 0) board.runes[VaultCoinCell].coin = false;
                VaultCoinCell = (RuneBoard.Height - 1) * RuneBoard.Width + (room * 2 - 1) % RuneBoard.Width;
                board.runes[VaultCoinCell].coin = true;
                board.EnsureMove();
            }
            keepWard=false;
            if(room==1 && Oath(3))hp=Percent(HealthLimit,Belfry.CrackedGatePercent);
            encounter=Dungeon==0 ? RegionalEncounter.Get(Region,room) : RegionalEncounter.DungeonRound(Dungeon,Region,room);
            encounterLeader=null; regionalLeader=null; FeaturedFoe=null; patternCount=0; nextPatternTurn=3; tideInterrupted=false;
            arrivals=encounter.ReserveCount;
            var opening=encounter.Lanes;
            if(FinalRound)
            {
                int bossRow=Dungeon>0?BackRow-1:Region<4?4:3;
                var boss=Add(2,bossRow,3);
                FeaturedFoe=boss;
                boss.size=2;boss.hp=boss.maxHp=InBelfry?Percent(encounter.TargetHealth,BelfryHealthPercent):encounter.TargetHealth;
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
            message=Region==0 && room==1 && Dungeon==0?"같은 색 보석을 3개 맞추세요. 보석마다 기본탄이 날아갑니다.":Objective;
        }
        public void StartTurn()
        {
            turn++;expeditionTurn++;combo=0;
            freshMirrors.Clear();enhancedThisTurn=false;LastSpell=null;
            StartAugmentTurn();
        }
        bool Has(int id)=>cards.Contains(id);
        public Task<bool> TryPinRune(int cell)
        {
            if (pinUses <= 0 || cell < 0 || cell >= RuneBoard.Count || board.runes[cell].coin) return Task.FromResult(false);
            pin = cell;
            pinUses--;
            return Task.FromResult(true);
        }
        void Slow(Foe f)
        {
            if(f==null || f.slowTurn==turn || f.resistTurn==turn)return;
            if(RaidCodex.TraitFor(f.species)==2 && !f.traitUsed){f.traitUsed=true;f.resistTurn=turn;return;}
            f.clock++;f.slowTurn=turn;
        }
        Task Damage(Foe f,int amount,int color=-1,bool poisonKill=false) =>
            DealDamage(f,amount,color,poisonKill,-1);

        Task DealDamage(Foe f,int amount,int color,bool poisonKill,int baseSpellId)
        {
            if(f==null || f.hp<=0 || !foes.Contains(f))return Task.CompletedTask;
            if(f==regionalLeader && turn==nextPatternTurn && color==RaidCodex.Weakness(f.species))tideInterrupted=true;
            if(color>=0){lastStruckLane=f.x;if(f.petMark>0)amount=Percent(amount,120);}
            if(color==RaidCodex.Weakness(f.species))amount=Percent(amount,100+WeaknessPercent);
            else if(RaidCodex.TraitFor(f.species)==3 && f.armor>0 && color>=0)amount=Math.Max(1,amount-1);
            if(f.waxSeal){amount=Math.Max(0,amount-3);f.waxSeal=false;}
            int before=f.hp;
            int soaked=Math.Min(f.armor,amount);f.armor-=soaked;
            flashes.Add(f.Cell);f.hp-=amount-soaked;
            if(!f.traitUsed && RaidCodex.TraitFor(f.species)==1 && f.hp>0 && f.hp*2<=f.maxHp){f.traitUsed=true;f.poison=0;f.armor++;}
            if(!f.traitUsed && RaidCodex.TraitFor(f.species)==5 && poisonKill && f.hp<=0){f.traitUsed=true;f.hp=1;f.poison=0;}
            f.hp=Math.Max(0,f.hp);
            f.lastHpLoss=before-f.hp;f.lastAbsorbed=soaked;f.lastBaseSpellId=baseSpellId;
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
            foreach(var ally in foes.Where(n=>RaidCodex.TraitFor(n.species)==7 && n.y==y && !n.traitUsed)){ally.traitUsed=true;ally.armor++;}
            int earned = RaidCodex.ExperienceFor(f.species);
            Experience += earned;
            while (Experience >= ExperienceToNext)
            {
                Experience -= ExperienceToNext;
                Level++;
                rewards++;
            }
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
            int trap=traps[f.Cell];traps[f.Cell]=0;
            if(trap==1)Slow(f);
            if(trap>=2){f.rooted=true;f.poison=Math.Max(f.poison,2);}
            if(trap>0)_=Cue(BattleCue.TrapSprung,f.Cell);
            if(trap==3)foreach(var n in foes.Where(n=>n.y==f.y && Math.Abs(n.x-f.x)==1))n.poison=Math.Max(n.poison,2);
        }
        public void BeginCascade(){combo++;flashes.Clear();}
        public const int VaultArmorPercent=8,VaultBossArmorPercent=12;
        public static int TrialShotPercent(int gems)=>GemPercent+(gems>=5?40:gems==4?20:0);
        public Task SpellContact(Foe foe,RuneMatch match)
        {
            int percent=Dungeon==2?TrialShotPercent(match.cells.Count):GemPercent;
            return Damage(foe,ScaleAttack(percent),match.color);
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
            await InvokeSpells(m,path.FirstOrDefault(f=>f.hp>0));
            await ResolveMatchAugments(m);
        }
        public async Task Resolve(List<RuneMatch> matches)
        {
            if(InBelfry)await BreakSeals(matches);
            var removed=new HashSet<int>();var replacements=new Dictionary<int,Rune>();
            foreach(var m in matches)
            {
                removed.UnionWith(m.cells);
                if(!m.wildcard && m.cells.Count>=4)
                {
                    bool star=m.cells.Count>=5;
                    replacements[m.origin]=new Rune(m.color){star=star,engraved=!star};
                }
            }
            // Thread weaving may cross an unmatched special. Do not erase a stored core.
            foreach(int slot in replacements.Keys.Where(i=>!removed.Contains(i) && board.runes[i].essence).ToArray())replacements.Remove(slot);
            string weave = await ResolveWeave(matches, removed, replacements);
            foreach(var pair in replacements){removed.Remove(pair.Key);board.runes[pair.Key]=pair.Value;}
            board.Fall(removed,removed.Contains(pin)?-1:pin);pin=-1;
            SettleVaultCoin();
            message=weave??LastSpell??string.Join("  ·  ",matches.Select(m=>$"{BellCodex.Colors[m.color]} 보석 {m.cells.Count}개"));
        }
        public async Task EndTurn()
        {
            combo=0;
            enemyActions.Clear();
            await ResolvePets();
            foreach(var f in foes.OrderBy(f=>f.y).ThenBy(f=>f.x).ToArray())
            {
                if(hp<=0 || (FinalRound && foes.All(n=>n.kind!=3)))break;
                if(f.hp<=0)continue;
                if(fire[f.Cell]>0){_=Cue(BattleCue.Burn,f.Cell);await Damage(f,ScaleAttack(StatusPercent));}
                if(f.burn>0){f.burn--;_=Cue(BattleCue.Burn,f.Cell);await Damage(f,ScaleAttack(StatusPercent));}
                if(f.hp>0 && f.poison>0){f.poison--;_=Cue(BattleCue.Poison,f.Cell);await Damage(f,ScaleAttack(StatusPercent),-1,true);}
                if(f.hp<=0)continue;
                f.marked=Math.Max(0,f.marked-1);f.petMark=Math.Max(0,f.petMark-1);
                f.clock--;
                if(f.rooted || f.slowTurn==turn){
                    f.rooted=false;
                }
                else if(f.y>0 && Fits(f,f.x,f.y-1)){
                    int from=f.Cell;f.y--;Enter(f);
                    enemyActions.Add(new EnemyAction{from=from,to=f.Cell,kind=f.kind,action=ActionKind.Move});
                }
                else if(f.y==0){
                    await Strike(f);
                    if(f.kind!=3 && f!=encounterLeader && f!=regionalLeader){foes.Remove(f);continue;}
                    if(f.hp>0 && hp>0){
                        var returnCell=Enumerable.Range(1,Cells-1).OrderByDescending(cell=>cell/Columns)
                            .ThenBy(cell=>Math.Abs(cell%Columns-f.x)).FirstOrDefault(cell=>Fits(f,cell%Columns,cell/Columns));
                        if(returnCell!=0){f.x=returnCell%Columns;f.y=returnCell/Columns;Enter(f);}
                    }
                    continue;
                }
                if(f.hp>0 && f.clock<=0){
                    f.clock=RaidCodex.Period(f.species);
                    if(RaidCodex.TraitFor(f.species)==6)f.hp=Math.Min(f.maxHp,f.hp+Percent(f.maxHp,1));
                    if(f.kind==2 && arrivals>0 && Spawn()){arrivals--;enemyActions.Add(new EnemyAction{from=f.Cell,to=f.Cell,kind=f.kind,action=ActionKind.Summon});}
                    else if(f.kind==1)await Strike(f,Percent(BreachOf(f),50));
                    else if(f.kind==4 && f!=FeaturedFoe){var ally=foes.Where(n=>n!=f).OrderBy(n=>n.armor).ThenBy(n=>n.y).FirstOrDefault();if(ally!=null){ally.armor=Math.Max(ally.armor,Math.Min(4,ally.armor+2));}}
                }
                if(hp<=0)break;
            }
            if(hp>0 && encounterLeader!=null && encounterLeader.hp>0 && turn==nextPatternTurn)ResolveBrookPattern();
            if(hp>0 && regionalLeader!=null && regionalLeader.hp>0 && turn==nextPatternTurn)await ResolveRegionalPattern();
            for(int i=0;i<Cells;i++)fire[i]=Math.Max(0,fire[i]-1);
            shield=Math.Min(keepWard?ScaleHealth(2):0,shield);keepWard=false;
            if(hp>0 && arrivals>0 && (!FinalRound || foes.Any(f=>f.kind==3)) &&
                (foes.Count==0 || turn%encounter.Interval==0) && Spawn())arrivals--;
            cleared=FinalRound?foes.All(f=>f.kind!=3):foes.Count==0 && arrivals==0;
            victory=FinalRound && cleared && hp>0;
            if(hp>0)EndAugmentTurn();
            board.EnsureMove();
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
        bool Spawn(int kind=-1)
        {
            if(encounterLeader!=null && FinalRound && foes.Count(f=>f.kind==4)>=2)return false;
            var cols=Enumerable.Range(0,Columns).Where(x=>At(x,BackRow)==null).ToList();
            if(cols.Count==0)return false;
            int lane=cols[random.Next(cols.Count)];
            var f=Add(lane,BackRow,kind>=0 ? kind : encounter.ReserveKind);Enter(f);return true;
        }
        Task Strike(Foe f,int? power=null)
        {
            int from=f.Cell, before=hp;
            int attack=power??BreachOf(f),blocked=Math.Min(shield,attack);
            shield-=blocked;hp=Math.Max(0,hp-(attack-blocked));
            enemyActions.Add(new EnemyAction{from=from,to=from,kind=f.kind,source=f,ranged=power.HasValue,action=ActionKind.Attack,
                hpAfter=Math.Max(0,hp),shieldAfter=shield,hpLost=Math.Max(0,before-Math.Max(0,hp)),absorbed=blocked});
            return Task.CompletedTask;
        }
        public List<int> Offer(bool introduceUnlock=false)
        {
            return OfferAugments(introduceUnlock);
        }
    }
}
