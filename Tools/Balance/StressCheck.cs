using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    static partial class Sample
    {
        // Use the real rule objects and a fresh memory save for each numbered run.
        // The input RNG is separate from the board so a failure can be replayed alone.
        sealed class StressCheck
        {
            int turns, cascades, longest, drafts, camps, elite, hints, wins, stories, storyWins;
            readonly HashSet<int> weapons=new(), skills=new();

            static void Check(bool ok,string message)
            {
                if(!ok)throw new InvalidOperationException(message);
            }

            internal static void Run(string[] args)
            {
                int count=args.Length>1?int.Parse(args[1]):600;
                int offset=args.Length>2?int.Parse(args[2]):0;
                bool mixed=args.Length==4 && args[3]=="mixed";
                if((args.Length>3 && !mixed) || count<1 || offset<0)throw new ArgumentException("stress [count>=1] [offset>=0] [mixed]");
                var cases=new List<(int mode,int stage)>();
                for(int chapter=1;chapter<=RaidCodex.Routes.Length;chapter++)cases.Add((0,chapter));
                for(int mode=1;mode<=DungeonChallenge.Count;mode++)
                    for(int stage=1;stage<=DungeonChallenge.Limit(mode);stage++)cases.Add((mode,stage));
                RewardCheck.UseMemorySave();
                var test=new StressCheck();
                for(int i=0;i<count;i++){
                    int id=checked(offset+i),seed=checked(312173+79*id);
                    var (mode,stage)=cases[id%cases.Count];
                    try{test.PlaySession(mode,stage,seed,mixed);}
                    catch(Exception e){
                        Console.Error.WriteLine($"Replay: stress 1 {id}{(mixed?" mixed":"")} (mode={mode}, stage={stage}, seed={seed})\n{e}");
                        Environment.ExitCode=1;
                        return;
                    }
                }
                Console.WriteLine($"PASS {count} sessions ({offset}..{offset+count-1}), {test.wins} wins, {count-test.wins} losses, "+
                    $"story {test.storyWins}/{test.stories}, dungeon {test.wins-test.storyWins}/{count-test.stories}");
                Console.WriteLine($"{test.turns} turns, {test.cascades} cascades (peak {test.longest}), {test.hints} hints followed, "+
                    $"{test.drafts} drafts, {test.camps} camp reloads ({test.elite} elite roads)");
                Console.WriteLine($"Equipped {test.weapons.Count} distinct weapons ({test.skills.Count} skill types)");
            }

            ExpeditionProfile Start(int mode,int stage,int seed,bool mixed)
            {
                UnityEngine.PlayerPrefs.StartTest();
                UnityEngine.Random.Seeded=new Random(seed);
                BelfryEntry.Oaths=mode==Belfry.Mode?seed%16:0;
                int region=mode==0?stage-1:Math.Max(DungeonChallenge.Threat(mode,stage),JourneyGuide.At(JourneyGuide.Dungeon(mode)).Chapter);
                var p=ExpeditionProfile.ProgressKit(region);
                // Keep the same weapon ranks and let each slot draw its own legal item.
                var gear=new Random(seed+31);
                for(int slot=0;slot<EquipmentCodex.WeaponSlots;slot++){
                    var current=p.InSlot(slot);
                    if(mixed && p.HasAccess(JourneyFeature.Gear)){
                        var pool=Enumerable.Range(0,EquipmentCodex.Count).Where(id=>EquipmentCodex.Slot(id)==slot).ToArray();
                        var item=p.TestItem(pool[gear.Next(pool.Length)],current.tier);
                        item.level=current.level;
                        Check(p.Equip(item),"weapon setup");
                    }
                    weapons.Add(p.InSlot(slot).id);
                }
                skills.UnionWith(p.Party);
                p.SelectRegion(region);
                // Establish a valid starting rank, without counting fixture awards as wins.
                for(int rank=1;mode>0 && rank<stage;rank++){
                    if(mode==Belfry.Mode){
                        if(!Belfry.CanEnter)Belfry.AddPass(p);
                        Check(Belfry.Claim(p,rank,0),"Belfry fixture");
                    }else p.DungeonReward(mode,0,rank);
                }
                if(mode==Belfry.Mode && !Belfry.CanEnter)Belfry.AddPass(p);
                p=ExpeditionProfile.Load();
                Check(mode==0 || p.CanEnterDungeon(mode,stage),"stage access");
                return p;
            }

            List<RuneMatch> Move(BellBattle b,Random input,int setups)
            {
                var board=b.board;
                Check(b.foes.Any(f=>f.hp>0) && board.Matches().Count==0,"empty field or unfinished cascade");
                Check(b.ExpeditionTurn<600 && b.room<=b.RoundLimit,"turn or room limit");
                var occupied=new HashSet<int>();
                foreach(var f in b.foes){
                    Check(f.species==b.Scenery*5+f.kind && f.hp>0 && f.hp<=f.maxHp && f.armor>=0,"enemy state");
                    Check(f.x>=0 && f.x+f.size<=BellBattle.Columns && f.y>=0 && f.y+f.size<=BellBattle.Rows,"enemy bounds");
                    for(int y=0;y<f.size;y++)for(int x=0;x<f.size;x++)
                        Check(occupied.Add(f.Cell+x+y*BellBattle.Columns),"enemy overlap");
                }
                var before=(Rune[])board.runes.Clone();
                bool found=b.TryHint(out int a,out int z);
                Check(before.SequenceEqual(board.runes),"hint mutated board");
                bool rotor=b.Dungeon==WorkshopDungeon.Ferry;
                Check(found || rotor && b.ExpeditionTurn>0,"missing move");
                if(!found || input.Next(3)!=0)return Play(b,input,setups);
                hints++;
                if(rotor){
                    Check(z==-1 && RuneBoard.RotorFits(a),"invalid rotation hint");
                    return board.Rotate(a);
                }
                Check(board.CanSwap(a,z),"blocked hint");
                board.Swap(a,z);
                var matches=board.Matches(z,a);
                Check(matches.Count>0,"hint without match");
                return matches;
            }

            void Draft(BellBattle b,Random input)
            {
                while(b.rewards>0){
                    var offers=b.OfferRewards(b.Level-b.rewards+1==2);
                    if(offers.Count==0){b.rewards=0;return;}
                    if(b.CanReplace(offers) && input.Next(2)==0){
                        if(b.Exiles>0 && input.Next(2)==0)b.Redraw(offers,-1,input.Next(offers.Count));
                        else if(b.Rerolls>0)b.Redraw(offers,-1,-1);
                    }
                    Check(offers.Distinct().Count()==offers.Count && !offers.Any(i=>b.cards.Contains(i) || b.Banned.Contains(i)),"invalid draft");
                    b.AcquireAugment(offers[input.Next(offers.Count)]);
                    b.rewards--;drafts++;
                }
            }

            BellBattle Checkpoint(BellBattle b,ref ExpeditionProfile p,string kit,SupplyAmounts initial,Random input)
            {
                if(b.Elite){b.EliteWins++;b.Forge+=10;}
                var prize=RegionalEncounter.Get(b.Region,b.room);
                var expected=p.Wallet+new SupplyAmounts(prize.silver,prize.stones,prize.keys);
                var camp=b.victory?null:b.Pack(kit,expected-initial,false);
                p.WriteTrail(camp,false);
                p.CompleteGate(b.room,b.victory);
                p=ExpeditionProfile.Load();
                Check(p.Wallet.Equals(expected) && p.Best(b.Region)==b.room,"room payout or progress");
                if(b.victory){Check(p.Trail==null,"stale winning camp");return b;}
                Check(p.Trail!=null && p.Trail.room==b.room && p.Trail.kit==kit,"camp missing or wrong equipment");
                if(camp.Fork){
                    camp.choice=camp.Crossroads && input.Next(2)==0?2:1;
                    p.Trail.choice=camp.choice;
                    p.WriteTrail(p.Trail);
                    p=ExpeditionProfile.Load();
                }
                var saved=p.Trail;
                Check(saved.choice==camp.choice && new SupplyAmounts(saved.gold,saved.stones,saved.keys).Equals(expected-initial),
                    "lost road choice or haul");
                var copy=ExpeditionProfile.FromJson(saved.kit);
                var resumed=new BellBattle(copy.Equipped,input.Next(),startRoute:copy.Region,party:copy.Party,profile:copy);
                resumed.Unpack(saved);
                Check(b.damageBySpecies.SequenceEqual(resumed.damageBySpecies),
                    $"lost damage in camp {b.Region+1}-{b.room}, HP {b.damageBySpecies.Sum(d=>d.hp)} -> {resumed.damageBySpecies.Sum(d=>d.hp)}, "+
                    $"hits {b.damageBySpecies.Sum(d=>d.hits)} -> {resumed.damageBySpecies.Sum(d=>d.hits)}");
                b.LeaveCamp(camp);resumed.LeaveCamp(saved);
                Check(b.board.runes.SequenceEqual(resumed.board.runes) && b.Sources.SequenceEqual(resumed.Sources) &&
                    b.Rerolls==resumed.Rerolls && b.Exiles==resumed.Exiles && b.fraction.SequenceEqual(resumed.fraction) &&
                    b.Level==resumed.Level && b.Experience==resumed.Experience && b.Elite==resumed.Elite &&
                    b.hp==resumed.hp && b.shield==resumed.shield && b.AttackPower==resumed.AttackPower && b.room==resumed.room &&
                    b.ExpeditionTurn==resumed.ExpeditionTurn && b.cards.SetEquals(resumed.cards) && b.Banned.SetEquals(resumed.Banned) &&
                    b.foes.Select(f=>(f.species,f.Cell,f.hp,f.armor)).SequenceEqual(resumed.foes.Select(f=>(f.species,f.Cell,f.hp,f.armor))),
                    "checkpoint mismatch");
                camps++;
                if(resumed.Elite)elite++;
                return resumed;
            }

            void PlaySession(int mode,int stage,int seed,bool mixed)
            {
                var p=Start(mode,stage,seed,mixed);
                string kit=p.TrailKit();
                var initial=p.Wallet;
                var b=new BellBattle(p.Equipped,seed,startRoute:p.Region,party:p.Party,profile:p,dungeon:mode,dungeonStage:stage);
                var input=new Random(seed+14);
                int setups=0;
                while(!b.victory && b.hp>0){
                    var matches=Move(b,input,setups);
                    setups=matches.Count==0?setups+1:0;
                    int chain=0,prior=b.ExpeditionTurn;
                    LeagueRules.Resolve(b,matches,x=>{chain=Math.Max(chain,x.combo);Draft(x,input);},false);
                    turns++;cascades+=chain;longest=Math.Max(longest,chain);
                    Check(b.ExpeditionTurn==prior+1 && b.hp<=b.HealthLimit && b.shield>=0,"turn or health");
                    Check(!b.cleared || !b.PuzzleObjectivePending,"objective bypass");
                    Check(b.damageBySpecies.Sum(d=>d.hp)==b.Points,"damage ledger drift");
                    bool cleared=b.cleared && b.hp>0;
                    p.RecordTurnOrders(chain,b,cleared);
                    p.TravelProgress(cleared,chain,b.victory,mode,b.DungeonStage,b.ExpeditionTurn);
                    if(!cleared)continue;
                    p.ContributeWater();
                    if(mode==0)b=Checkpoint(b,ref p,kit,initial,input);
                    else if(!b.victory)b.NextRoom();
                }
                if(b.victory)wins++;
                SupplyAmounts reward=default;
                if(mode==0){
                    stories++;
                    if(b.victory)storyWins++;
                    else if(p.Trail!=null)p.WriteTrail(null);
                }else if(b.victory){
                    if(b.InBelfry){
                        reward=new SupplyAmounts(Belfry.Silver(stage,b.BelfryOaths),0,Belfry.Keys(stage));
                        Check(Belfry.Claim(p,stage,b.BelfryOaths),"Belfry reward");
                    }else{
                        int amount=p.DungeonYield(mode,stage,b.VaultBonus);
                        reward=ExpeditionProfile.PaysSilver(mode)?new SupplyAmounts(amount,0,0):new SupplyAmounts(0,amount,0);
                        p.DungeonReward(mode,b.VaultBonus,stage);
                    }
                }
                var final=ExpeditionProfile.Load();
                Check(final.Wallet.Equals(p.Wallet) && final.Trail==null,"terminal save mismatch");
                if(mode>0)Check(final.DungeonBest(mode)==stage-(b.victory?0:1) && (final.Wallet-initial).Equals(reward),"dungeon settlement");
            }
        }
    }
}
