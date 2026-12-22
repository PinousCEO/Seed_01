using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace SevenBells
{
    // Only the earned command redirects game clock reads here. All dates are KST.
    static class EarnedClock
    {
        internal static DateTime Local;
        internal static DateTime Today=>Local.Date;
        internal static DateTime UtcNow=>Local.AddHours(-9);
    }

    static partial class Sample
    {
        sealed class CompletedVideo : IRewardedAdProvider
        {
            public bool IsReady(AdPlacement placement)=>true;
            public void Show(AdPlacement placement,Action<bool> finish)=>finish(true);
        }

        // The game and the memory save adapter have process-wide state. Simulate accounts
        // sequentially, reseeding supplies separately from boards and input tie breaks.
        sealed class Account
        {
            readonly int id,secondsPerTurn;
            readonly string arm;
            bool videos=>arm=="ads";
            bool WaitingForLoss=>arm=="delayed" && storyLosses==0;
            readonly TextWriter daily,events,attempts;
            readonly int[] starts=new int[1+DungeonChallenge.Count];
            readonly HashSet<JourneyFeature> unlocked=new();
            ExpeditionProfile p;
            TownBook Town=>p.Town;
            int day,active,until,sideRuns,todaySingles,todayDoubles;
            int minutesLogged,storyLosses,dungeonLosses,firstLoss,firstRoom,firstTime,recovery;
            int sweeps,singles,doubles,draws,upgrades,builds,boosts,orders;
            int spentGold,spentStones,spentKeys,townGold,gearGold,gearStones;
            int firstUpgrade,firstBuild,firstDraw,firstBundle,firstVictory,firstDraft,firstDungeon,firstRetry;
            int goldShort,stonesShort,lowestGate=100;
            int defeatTime,defeatMode,defeatStage,defeatRoom;
            SupplyAmounts initial,income,ads;
            string Prefix=>$"{arm},{id},{day},{active}";
            bool CanPlay=>active<until;
            int Chapter=>Math.Min(p.CompletedRegions+1,RaidCodex.Routes.Length);
            bool StoryDone=>p.CompletedRegions==RaidCodex.Routes.Length;

            internal Account(int account,string cohort,int seconds,TextWriter snapshots,TextWriter trace,TextWriter battles)
            {
                id=account;arm=cohort;secondsPerTurn=seconds;daily=snapshots;events=trace;attempts=battles;
            }

            void Tick(int seconds)
            {
                // Capture what has actually settled at each milestone. Never credit the
                // whole battle, a future chest or a victory to an earlier snapshot.
                while(day==1 && minutesLogged<30 && active+seconds>(minutesLogged+5)*60){
                    minutesLogged+=5;
                    Snapshot(minutesLogged*60);
                }
                active+=seconds;
                EarnedClock.Local=EarnedClock.Local.AddSeconds(seconds);
            }
            void Note(string kind,string detail="",SupplyAmounts delta=default)
            {
                if(p.Gold<0 || p.Stones<0 || p.Keys<0 || Town.timber<0 || Town.masonry<0 || Town.starCrystals<0 || Town.boosts<0)
                    throw new Exception("negative inventory "+Prefix);
                spentGold+=Math.Max(0,-delta.Gold);spentStones+=Math.Max(0,-delta.Stones);spentKeys+=Math.Max(0,-delta.Keys);
                income+=new SupplyAmounts(Math.Max(0,delta.Gold),Math.Max(0,delta.Stones),Math.Max(0,delta.Keys));
                events?.WriteLine($"{Prefix},{kind},{detail},{delta.Gold},{delta.Stones},{delta.Keys},{p.Gold},{p.Stones},{p.Keys},{p.CompletedRegions},{p.CompletedGates},{Town.plazaLevel},{Town.Warehouse}");
            }
            void Snapshot(int at)
            {
                if(initial.Gold+income.Gold-spentGold!=p.Gold || initial.Stones+income.Stones-spentStones!=p.Stones ||
                    initial.Keys+income.Keys-spentKeys!=p.Keys || !videos && (singles+doubles>0 || ads.Any))
                    throw new Exception("wallet drift "+Prefix);
                int levels=p.Gear.Where(p.IsEquipped).Sum(g=>g.level);
                daily.WriteLine($"{arm},{id},{day},{at},{p.CompletedRegions},{p.CompletedGates},{p.Attack(0)},{p.StartingGateHealth},"+
                    $"{storyLosses},{dungeonLosses},{firstLoss},{firstRoom},{firstTime},{recovery},{p.Gold},{p.Stones},{p.Keys},"+
                    $"{income.Gold},{income.Stones},{income.Keys},{spentGold},{spentStones},{spentKeys},{gearGold},{gearStones},{townGold},"+
                    $"{upgrades},{levels},{draws},{p.Pets.Count},{orders},{p.Stamps},{sweeps},{builds},{Town.plazaLevel},{Town.Warehouse},{boosts},"+
                    $"{Town.timber},{Town.masonry},{Town.starCrystals},{singles},{doubles},{ads.Gold},{ads.Stones},{ads.Keys},"+
                    $"{firstDraft},{firstUpgrade},{firstBuild},{firstDraw},{firstDungeon},{firstBundle},{firstVictory},{firstRetry},{goldShort},{stonesShort},"+
                    $"{defeatTime},{defeatMode},{defeatStage},{defeatRoom}");
            }
            void Watch(AdPlacement placement,Action reward)
            {
                if(!videos || !p.HasAccess(JourneyFeature.Summon) || !RewardedAds.Available(placement))return;
                if(placement==AdPlacement.DoubleReward ? todayDoubles>0 : todaySingles>0)return;
                Tick(30);
                var before=p.Wallet;
                bool paid=false;
                RewardedAds.Show(placement,()=>{reward();paid=true;});
                if(!paid)throw new Exception("video callback");
                if(placement==AdPlacement.DoubleReward){todayDoubles++;doubles++;}
                else {todaySingles++;singles++;}
                ads+=p.Wallet-before;
                Note("video",placement.ToString(),p.Wallet-before);
            }
            void Draw(bool pet,int count)
            {
                Tick(count==1?6:12);
                var before=p.Wallet;
                bool accessory=p.HasAccess(JourneyFeature.Accessories);
                int n=pet?p.OpenPets(count).Count:p.OpenChest(count,accessory).Count;
                if(n!=count)throw new Exception("draw blocked "+Prefix);
                if(draws==0)firstDraw=active;
                if(n>1 && firstBundle==0)firstBundle=active;
                draws+=n;
                Note("draw",(pet?"pet":accessory?"charm":"weapon")+"-"+n,p.Wallet-before);
            }
            void Summon()
            {
                if(!p.HasAccess(JourneyFeature.Summon))return;
                if(draws==0 && p.CanOpen(1))Draw(false,1);
                if(!CanPlay)return;
                int prior=singles;
                Watch(AdPlacement.FreeSummon,()=>p.Award(ExpeditionProfile.SummonCost(1)));
                if(prior!=singles)Draw(false,1);
                if(p.HasAccess(JourneyFeature.Pets) && p.Pets.Count<3 && p.CanOpen(1))Draw(true,1);
                if(CanPlay && p.HasAccess(JourneyFeature.Accessories) && p.CanOpen(ExpeditionProfile.BundleDraws))
                    Draw(false,ExpeditionProfile.BundleDraws);
                if(CanPlay && p.HasAccess(JourneyFeature.Pets))
                    for(int slot=0;slot<Math.Min(3,p.Pets.Count);slot++)
                        if(p.PartyPets(0).Length<=slot){Tick(4);p.AssignPet(0,p.Pets[slot],slot);}
                if(p.Mergeable>0){Tick(4);p.MergeAll();}
                if(!p.HasAccess(JourneyFeature.Accessories))return;
                for(int slot=EquipmentCodex.WeaponSlots;slot<EquipmentCodex.Slots;slot++){
                    var current=p.InSlot(slot);
                    // Rate the piece as it would be worn after the free level transfer.
                    // A rarer piece can still have lower base attack than a milestone.
                    (int attack,int tier,int hp) Rank(GearItem gear){
                        var worn=gear.Clone();
                        if(p.CanPass(current,gear))worn.level=current.level;
                        return (EquipmentCodex.AttackStat(worn),worn.tier,EquipmentCodex.HealthStat(worn));
                    }
                    var best=p.Gear.Where(g=>EquipmentCodex.IsAccessory(g.id) && p.TargetSlot(g,slot)==slot)
                        .OrderByDescending(Rank).ThenByDescending(g=>g==current).FirstOrDefault();
                    if(best==null || best==current)continue;
                    Tick(4);
                    if(p.CanPass(current,best))p.PassLevel(current,best);
                    if(!p.Equip(best,slot))throw new Exception("equip");
                    Note("equip",best.id.ToString());
                }
            }
            void Upgrade()
            {
                if(!p.HasAccess(JourneyFeature.Gear))return;
                for(int i=0;i<4 && CanPlay;i++){
                    // Buy inexpensive levels first, preferring jewelry at the same price.
                    var next=p.Gear.Where(g=>p.IsEquipped(g) && p.CanUseGear(g.id) && g.level<EquipmentCodex.LevelCap(g.tier))
                        .OrderBy(g=>g.level).ThenByDescending(g=>EquipmentCodex.IsAccessory(g.id)).FirstOrDefault();
                    if(next==null)return;
                    int cost=p.UpgradePrice(next.level);
                    if(!p.CanUpgrade(next)){
                        if(p.Gold<cost)goldShort++;
                        if(p.Stones<EquipmentCodex.StoneCost(next.level))stonesShort++;
                        return;
                    }
                    if(upgrades>0 && p.Gold-cost<(Town.plazaLevel<2?120:50))return;
                    Tick(4);
                    var before=p.Wallet;
                    if(!p.Upgrade(next))throw new Exception("upgrade");
                    if(upgrades==0)firstUpgrade=active;
                    upgrades++;gearGold+=cost;gearStones+=before.Stones-p.Stones;
                    Note("upgrade",next.id+"-"+next.level,p.Wallet-before);
                }
            }
            void Construct()
            {
                if(!p.HasAccess(JourneyFeature.Construction))return;
                var t=Town;
                long now=TownBook.ClockMs;
                var before=p.Wallet;
                bool changed=p.FinishConstruction(now);
                if(t.MillGold>0)p.Mill();
                if(t.Ready)p.Dispatch(6);
                if(t.facilities[4]>0 && t.dispatchDue==0)p.Dispatch(6);
                if(changed || p.Wallet.Gold!=before.Gold || p.Stones!=before.Stones)Note("collect","town",p.Wallet-before);
                // Visit up to two sites per return. Reserve the more expensive plaza
                // when its chapter and site prerequisites are already satisfied.
                for(int i=0;i<2 && CanPlay && t.Busy<t.Crews;i++){
                    int site=t.CanStart(TownBook.Plaza,p.AugmentProgress)?TownBook.Plaza:
                        new[]{6,0,1,3,4,2,7,5}.Where(s=>t.CanStart(s,p.AugmentProgress)).OrderBy(s=>t.Level(s)).DefaultIfEmpty(-1).First();
                    if(site<0 || !t.CanPay(site,p.Gold))break;
                    Tick(7);
                    before=p.Wallet;
                    if(!p.Improve(site))throw new Exception("build "+site);
                    if(builds==0)firstBuild=active;
                    townGold+=before.Gold-p.Gold;builds++;
                    Note("build",site+"-"+(t.Level(site)+1),p.Wallet-before);
                    int use=Math.Min(t.boosts,Math.Min(4,(t.Seconds(site)+TownBook.BoostMinutes*60-1)/(TownBook.BoostMinutes*60)));
                    if(use>0 && t.Seconds(site)>=600){
                        Tick(3);
                        before=p.Wallet;
                        if(!p.Accelerate(site,t.constructionDue[site],use))throw new Exception("boost");
                        boosts+=use;Note("boost",site+"-"+use,p.Wallet-before);
                    }
                }
            }
            void Visit(int pendingDungeon)
            {
                if(!CanPlay)return;
                Tick(14);
                var before=p.Wallet;
                p=ExpeditionProfile.Load();
                if(p.ClaimOrders())orders++;
                for(int i=0;i<3;i++)p.Earn(0,i,Town.week);
                for(int i=0;i<7;i++){p.Earn(1,i,Town.season);p.Earn(2,i,0);}
                Note("visit","claims",p.Wallet-before);
                if(!StoryDone && p.Region!=p.Unlocked)p.SelectRegion(p.Unlocked);
                if(WaitingForLoss)return;
                for(int m=1;m<=DungeonChallenge.Count;m++){
                    int keep=m==Belfry.Mode && pendingDungeon==m?1:0;
                    while(CanPlay && p.DungeonBest(m)>0 && p.SweepsLeft(m)>keep){
                        Tick(4);before=p.Wallet;
                        if(!p.TrySweepDungeon(m))throw new Exception("sweep");
                        sweeps++;Note("sweep",m.ToString(),p.Wallet-before);
                    }
                }
                if(CanPlay)Construct();
                if(CanPlay)Summon();
                if(CanPlay)Upgrade();
                if(CanPlay && Town.facilities[3]>0){
                    before=p.Wallet;
                    if(p.Research(Array.IndexOf(Town.research,Town.research.Min()))){
                        Note("research","",p.Wallet-before);Tick(5);
                    }
                }
                if(CanPlay && p.HasAccess(JourneyFeature.Pets) && p.Stones>=12){
                    before=p.Wallet;
                    if(p.TrainPet(p.Pets[0])){Note("train","",p.Wallet-before);Tick(5);}
                }
            }
            void Fight(int mode)
            {
                Tick(9);
                bool story=mode==0;
                var camp=story?p.Trail:null;
                int stage=story?p.Region+1:p.DungeonOpen(mode);
                if(story?stage!=Chapter:!p.CanEnterDungeon(mode,stage))throw new Exception("locked battle "+Prefix);
                var kit=camp==null?p:ExpeditionProfile.FromJson(camp.kit);
                string saved=story?camp?.kit??p.TrailKit():null;
                int attack=kit.Attack(0);
                if(camp==null)starts[mode]++;
                if(story && camp==null){
                    lowestGate=100;
                    if(firstLoss>0 && firstRetry==0)firstRetry=active-firstTime;
                }
                int seed=30017+79*id+7919*starts[mode]+313*mode;
                var noise=new Random(seed+14+(camp?.elapsed??0));
                var b=new BellBattle(kit.Equipped,seed,startRoute:kit.Region,party:kit.Party,profile:kit,dungeon:mode,dungeonStage:stage);
                var loot=new MonsterLoot();
                var drops=new Random(seed+83);
                if(camp!=null)loot.Restore(camp);
                b.EnemyDefeated+=foe=>{
                    var prior=p.Wallet;
                    var prize=p.CollectLoot(loot,drops,foe.kind==3,foe.dropIndex,camp);
                    if(prize!=default)Note("drop",prize.item==null?"currency":"item-"+prize.item.id,p.Wallet-prior);
                };
                SupplyAmounts haul=default;
                if(camp!=null){
                    haul=new SupplyAmounts(camp.gold,camp.stones,camp.keys);
                    b.Unpack(camp);
                    b.LeaveCamp(camp);
                }
                Note(camp==null?"start":"resume",mode+"-"+stage);
                int setups=0,lowestDungeon=100;
                while(b.hp>0 && !b.victory){
                    if(b.ExpeditionTurn>=600 || b.foes.All(f=>f.hp<=0) || b.board.Matches().Count!=0)
                        throw new Exception($"battle stuck {Prefix} {mode}/{stage}/{seed} room {b.room} turn {b.ExpeditionTurn} {b.RoomProgress} hp={b.hp} foe={b.FeaturedFoe?.hp} seals={b.SealsBroken} tolls={b.Tolls}");
                    int cascade=0,picks=0;
                    // Stress case: rely on the game's first legal hint on every other story turn.
                    bool hint=arm=="delayed" && story && b.ExpeditionTurn%2==0;
                    List<RuneMatch> matches;
                    if(hint){
                        if(!b.TryHint(out int a,out int z))throw new Exception("no hint");
                        b.board.Swap(a,z);
                        matches=b.board.Matches(z,a);
                    }else matches=Play(b,noise,setups);
                    setups=matches.Count>0?0:setups+1;
                    LeagueRules.Resolve(b,matches,x=>{
                        cascade=Math.Max(cascade,x.combo);
                        picks+=x.rewards;
                        Choose(x);
                    },false);
                    Tick((hint?Math.Max(secondsPerTurn,10):secondsPerTurn)+Math.Max(0,cascade-1)+picks*5);
                    if(picks>0 && firstDraft==0){firstDraft=active;Note("draft");}
                    int remaining=Math.Max(0,b.hp)*100/b.HealthLimit;
                    if(story)lowestGate=Math.Min(lowestGate,remaining);
                    else lowestDungeon=Math.Min(lowestDungeon,remaining);
                    bool cleared=b.hp>0 && b.cleared;
                    p.RecordTurnOrders(cascade,b,cleared);
                    p.TravelProgress(cleared,cascade,b.victory,mode,b.DungeonStage,b.ExpeditionTurn);
                    if(!cleared)continue;
                    p.ContributeWater();
                    var before=p.Wallet;
                    if(story){
                        if(b.victory)p.WriteTrail(null,false);
                        else{
                            var prize=RegionalEncounter.Get(b.Region,b.room);
                            camp=b.Pack(saved,haul+new SupplyAmounts(prize.silver,prize.stones,prize.keys),false);
                            loot.Record(camp);
                            camp.boosts=(p.Trail?.boosts??0)+(Town.BoostNext?1:0);
                            if(camp.Fork)camp.choice=1;
                            p.WriteTrail(camp,false);
                        }
                        if(p.CompleteGate(b.room,b.victory)!=b.victory)
                            throw new Exception("mismatched first clear "+Prefix);
                        if(b.victory && firstVictory==0)firstVictory=active;
                    }else if(b.victory){
                        if(b.InBelfry){
                            if(!Belfry.Claim(p,stage,b.BelfryOaths))throw new Exception("missing belfry reward");
                        }else p.DungeonReward(mode,b.VaultBonus,stage);
                        if(p.DungeonBest(mode)!=stage)throw new Exception("missing dungeon reward");
                        if(firstDungeon==0)firstDungeon=active;
                        p.RestoreCollection();
                    }
                    haul+=p.Wallet-before;
                    Note("room",mode+"-"+stage+"-"+b.room,p.Wallet-before);
                    if(story)foreach(var step in JourneyGuide.Route)
                        if(p.HasAccess(step.Feature) && unlocked.Add(step.Feature))Note("unlock",step.Feature.ToString());
                    if(b.victory)break;
                    Tick(2+(story && camp.Fork?4:0));
                    if(!story)b.NextRoom();
                    else{
                        // Return for the first plaza and summon, then only at session breaks.
                        if(!CanPlay || !WaitingForLoss && (builds==0 && p.HasAccess(JourneyFeature.Construction) ||
                            draws==0 && p.HasAccess(JourneyFeature.Summon)))return;
                        b.LeaveCamp(camp);
                    }
                }
                if(b.hp<=0){
                    if(defeatTime==0){defeatTime=active;defeatMode=mode;defeatStage=stage;defeatRoom=b.room;}
                    if(story){
                        p.WriteTrail(null);
                        storyLosses++;
                        if(firstLoss==0){firstLoss=stage;firstRoom=b.room;firstTime=active;}
                    }else dungeonLosses++;
                }else if(story && stage==firstLoss && recovery==0)recovery=active-firstTime;
                string result=b.victory?"win":"loss";
                attempts.WriteLine($"{Prefix},{mode},{stage},{seed},{result},{b.room},{b.ExpeditionTurn},{attack},{b.HealthLimit},{b.hp},{haul.Gold},{haul.Stones},{haul.Keys},{(story?lowestGate:lowestDungeon)}");
                Note(result,mode+"-"+stage+"-"+b.room);
                if(story && b.victory && haul.Any && CanPlay)
                    Watch(AdPlacement.DoubleReward,()=>p.GrantAdBonus(haul.Gold,haul.Stones,haul.Keys));
            }
            int NextDungeon()
            {
                if(WaitingForLoss || sideRuns>=2 || until-active<240)return 0;
                for(int m=1;m<=DungeonChallenge.Count;m++)
                    if(p.HasDungeon(m) && p.DungeonBest(m)==0)return m;
                if(day==1)return 0;
                if(sideRuns==0 || StoryDone){
                    int mode=1+(day+sideRuns-2)%DungeonChallenge.Count;
                    if(p.CanEnterDungeon(mode,p.DungeonOpen(mode)))return mode;
                }
                return 0;
            }
            internal void Run(int days)
            {
                UnityEngine.PlayerPrefs.StartTest();
                UnityEngine.Random.Seeded=new Random(6547+id*313);
                RewardedAds.Provider=videos?new CompletedVideo():null;
                var first=new DateTime(2026,12,14,8,0,0);
                EarnedClock.Local=first;
                p=ExpeditionProfile.Load();
                if(p.CompletedGates!=0 || p.HasPass || p.Trail!=null || p.Stamps!=0 ||
                    Town.Warehouse!=0 || Town.plazaLevel!=0 || p.EquippedAccessories.Any() ||
                    JourneyGuide.Route.Any(step=>p.HasAccess(step.Feature)))
                    throw new Exception("expected fresh profile "+Prefix);
                initial=p.Wallet;
                for(day=1;day<=days;day++){
                    sideRuns=todaySingles=todayDoubles=0;
                    for(int session=0;session<(day==1?1:2);session++){
                        EarnedClock.Local=first.AddDays(day-1).AddHours(12*session);
                        until=active+(day==1?1800:900);
                        if(day==1){Note("initial");Tick(20);}
                        else Visit(NextDungeon());
                        while(CanPlay){
                            int mode=NextDungeon();
                            if(mode==0 && StoryDone)break;
                            if(mode!=0)sideRuns++;
                            Fight(mode);
                            Visit(NextDungeon());
                        }
                    }
                    if(day==1 && minutesLogged<30)Snapshot(1800);
                    if(day>1)Snapshot(active);
                    if(todaySingles>RewardedAds.Cap(AdPlacement.FreeSummon) ||
                        todayDoubles>RewardedAds.Cap(AdPlacement.DoubleReward))
                        throw new Exception("daily video limit "+Prefix);
                }
            }
        }

        static void Earned(string[] args)
        {
            if(args.Length<3 || args.Length>6)throw new ArgumentException("earned sets outputDir [days=14] [turnSeconds=6] [offset=0]");
            int sets=int.Parse(args[1]),days=args.Length>3?int.Parse(args[3]):14;
            int seconds=args.Length>4?int.Parse(args[4]):6,offset=args.Length>5?int.Parse(args[5]):0;
            if(sets<1 || days<1 || seconds<1 || offset<0 || offset>int.MaxValue-sets)throw new ArgumentOutOfRangeException();
            Directory.CreateDirectory(args[2]);
            using var snapshots=new StreamWriter(Path.Combine(args[2],"daily.csv"));
            using var events=new StreamWriter(Path.Combine(args[2],"trace.csv"));
            using var battles=new StreamWriter(Path.Combine(args[2],"attempts.csv"));
            snapshots.WriteLine("arm,account,day,activeSec,chapters,rooms,attack,hp,storyLosses,dungeonLosses,firstLossChapter,firstLossRoom,firstLossSec,recoverySec,gold,stones,keys,goldIn,stonesIn,keysIn,goldSpent,stonesSpent,keysSpent,gearGold,gearStones,townGold,upgrades,equippedLevels,draws,pets,orders,stamps,sweeps,builds,plaza,siteLevels,boosts,wood,masonry,crystals,adSingles,adDoubles,adGold,adStones,adKeys,firstDraftSec,firstUpgradeSec,firstBuildSec,firstDrawSec,firstDungeonSec,firstBundleSec,firstVictorySec,firstRetrySec,goldShort,stonesShort,anyLossSec,anyLossMode,anyLossStage,anyLossRoom");
            events.WriteLine("arm,account,day,activeSec,event,detail,goldDelta,stoneDelta,keyDelta,gold,stones,keys,chapters,rooms,plaza,siteLevels");
            battles.WriteLine("arm,account,day,activeSec,mode,stage,seed,result,room,turns,attack,endMaxHp,hp,gold,stones,keys,lowestHpPct");
            RewardCheck.UseMemorySave();
            for(int i=offset;i<offset+sets;i++){
                foreach(string cohort in new[]{"free","ads","delayed"})
                    new Account(i,cohort,seconds,snapshots,i==offset?events:null,battles).Run(days);
                snapshots.Flush();events.Flush();battles.Flush();
            }
            Console.WriteLine($"PASS {sets} matched sets of 3 accounts x {days} days, {seconds}s turns, offset {offset}");
        }
    }
}
