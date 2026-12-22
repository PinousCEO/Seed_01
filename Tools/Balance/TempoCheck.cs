using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    static partial class Sample
    {
        // Count actual effect reports separately from presentation requests. A ward
        // can still help on an empty field, unlike an attack with no targets.
        sealed class TempoRun
        {
            internal int turns, win, drafts, first, early, multiple, streak, terminal, narrow, repeats, conditional;
            internal int empty, requests, firstCore, born, fired, firstFire, weapon, breakMiss, inert, usable;
            internal int lessons, suggested, openingLate, noAction;
            internal readonly HashSet<int> spells=new(), cores=new(), offered=new(), used=new();
            internal readonly Dictionary<int,int> picked=new();

            internal void Simulate(int seed,int chapter,bool hint)
            {
                var p=chapter==1 ? ExpeditionProfile.FromJson("") : ExpeditionProfile.ProgressKit(chapter-1);
                var b=new BellBattle(p.Equipped,seed,startRoute:chapter-1,party:p.Party,profile:p);
                var move=new Random(seed+14);
                var choose=new Random(seed+233);
                b.EffectResolved+=e=>{
                    switch(e.Kind){
                        case EffectKind.Weapon: weapon++;spells.Add(RaidCodex.Starter(e.Id));break;
                        case EffectKind.Charge: born+=e.Bonus;if(firstCore==0)firstCore=turns;break;
                        case EffectKind.Essence:
                            fired++;cores.Add(HeroWeave.Spell(e.Id));
                            if(firstFire==0)firstFire=turns;
                            break;
                        case EffectKind.Augment: used.Add(e.Id);break;
                    }
                };
                b.PresentHeroSkill=async(cell,cells,extra,land)=>{
                    requests++;
                    if(cells.Length==0){
                        if(RaidCodex.Element(b.ActiveHero)!=4)empty++;
                        await land(-1);
                    }else{
                        var order=BellBattle.LaneOrder(HeroWeave.Spell(b.ActiveHero),cells);
                        for(int i=0;i<cells.Length;i++)await land(order==null?i:order[i]);
                    }
                };
                b.AugmentActivated+=id=>{
                    if(BellCodex.Augments[id].Action==AugmentAction.Break && b.foes.All(f=>f.armor==0))breakMiss++;
                };
                List<int> previous=null;
                void Draft(BellBattle battle){
                    while(battle.rewards>0){
                        var offers=battle.OfferRewards(battle.Level-battle.rewards+1==2);
                        if(offers.Count==0){battle.rewards=0;break;}
                        if(offers.Distinct().Count()!=offers.Count || offers.Any(picked.ContainsKey))throw new Exception("duplicate choice");
                        if(offers.Count<3)narrow++;
                        if(battle.FinalRound && !battle.PuzzleObjectivePending && battle.foes.All(f=>f.kind!=3))terminal++;
                        if(battle.FinalRound && battle.turn>0)
                            openingLate+=offers.Count(id=>BellCodex.Augments[id].Trigger==AugmentTrigger.OpeningTurn || id is 92 or 95);
                        if(previous!=null && previous.Intersect(offers).Count()>=2)repeats++;
                        if(chapter==1 && drafts==1 && !offers.Any(i=>i is 0 or 1 or 24 or 98 or 99))conditional++;
                        previous=offers;
                        offered.UnionWith(offers);
                        int id=offers[choose.Next(offers.Count)];
                        picked.Add(id,turns);
                        battle.AcquireAugment(id);
                        if(id is 98 or 99)used.Add(id); // permanent stat, no per-turn report
                        battle.rewards--;drafts++;
                        if(first==0)first=turns;
                        if(turns<=5)early++;
                    }
                }
                int consecutive=0;
                while(!b.victory && b.hp>0){
                    if(++turns>240)throw new Exception("turn cap at seed "+seed);
                    int before=drafts;
                    List<RuneMatch> found;
                    if(hint){
                        var original=(Rune[])b.board.runes.Clone();
                        if(!b.TryHint(out int a,out int z) || !original.SequenceEqual(b.board.runes))throw new Exception("hint changed board");
                        if(b.room==3 && b.turn==0){
                            for(int i=0;i<RuneBoard.Count && lessons==0;i++)
                            foreach(int j in new[]{i+1,i+RuneBoard.Width}){
                                if(!b.board.CanSwap(i,j))continue;
                                b.board.Swap(i,j);
                                if(b.board.Matches(j,i).Any(m=>m.prize!=RunePower.None))lessons=1;
                                Array.Copy(original,b.board.runes,original.Length);
                            }
                        }
                        b.board.Swap(a,z);
                        found=b.board.Matches(z,a);
                        if(b.room==3 && b.turn==0 && found.Any(m=>m.prize!=RunePower.None))suggested++;
                    }else found=Play(b,move,0);
                    if(found.Count==0)throw new Exception("invalid swap");
                    LeagueRules.Resolve(b,found,Draft,false);
                    if(b.cleared && !b.victory && b.hp>0){
                        var camp=b.Pack("tempo",default,false);
                        if(camp.Fork)camp.choice=1;
                        b.LeaveCamp(camp);
                    }
                    consecutive=drafts==before?0:consecutive+1;
                    streak=Math.Max(streak,consecutive);
                    if(drafts-before>1)multiple++;
                }
                win=b.victory?1:0;
                if(terminal+empty+breakMiss+openingLate+conditional!=0 || suggested!=lessons)
                    throw new Exception($"tempo regression ch={chapter} seed={seed} hint={hint} terminal={terminal} empty={empty} break={breakMiss} late={openingLate} conditional={conditional} lesson={suggested}/{lessons}");
                noAction=picked.Count(pair=>pair.Value==turns && !used.Contains(pair.Key));
                foreach(var pair in picked.Where(x=>x.Value<turns)){
                    usable++;
                    if(!used.Contains(pair.Key))inert++;
                }
            }
        }

        static void Tempo(string[] args)
        {
            StatusCheck.Run();
            int count=args.Length>1?int.Parse(args[1]):100;
            int seed=args.Length>2?int.Parse(args[2]):1000;
            if(count<1)throw new ArgumentOutOfRangeException(nameof(count));
            Console.WriteLine($"seeds {seed}..{seed+count-1} per cohort");
            foreach(int chapter in (args.Length>3?args[3]:"1,2,6,12,20").Split(',').Select(int.Parse))
            foreach(bool hint in new[]{false,true}){
                if(hint && chapter!=1)continue;
                var runs=new List<TempoRun>();
                for(int i=0;i<count;i++){
                    var run=new TempoRun();
                    run.Simulate(seed+i,chapter,hint);
                    runs.Add(run);
                }
                int N(Func<TempoRun,int> f)=>runs.Sum(f);
                double Avg(Func<TempoRun,int> f)=>runs.Average(f);
                string Mid(Func<TempoRun,int> f){
                    var values=runs.Select(f).Where(x=>x>0).OrderBy(x=>x).ToArray();
                    return values.Length==0?"-":((values[(values.Length-1)/2]+values[values.Length/2])*.5).ToString("0.#");
                }
                Console.WriteLine($"ch={chapter} policy={(hint?"hint":"match")} wins={N(x=>x.win)} turns={Avg(x=>x.turns):F1} firstPickMedian={Mid(x=>x.first)} picks5={Avg(x=>x.early):F2} picks={Avg(x=>x.drafts):F2} seen={Avg(x=>x.offered.Count):F2}");
                Console.WriteLine($"  streak3Runs={runs.Count(x=>x.streak>=3)} multiTurns={N(x=>x.multiple)} terminal={N(x=>x.terminal)} short={N(x=>x.narrow)} repeat2={N(x=>x.repeats)} unused={N(x=>x.inert)}/{N(x=>x.usable)} breakMiss={N(x=>x.breakMiss)}");
                Console.WriteLine($"  weapon={Avg(x=>x.weapon):F1} types={Avg(x=>x.spells.Count):F2} born={Avg(x=>x.born):F1} core={Avg(x=>x.fired):F1} types={Avg(x=>x.cores.Count):F2} firstBornMedian={Mid(x=>x.firstCore)} firstCastMedian={Mid(x=>x.firstFire)} noCast10={runs.Count(x=>x.firstFire==0 || x.firstFire>10)} noCast={runs.Count(x=>x.fired==0)} empty={N(x=>x.empty)}/{N(x=>x.requests)}");
                if(chapter==1){
                    Console.Write($"  conditional2={N(x=>x.conditional)} unused by card");
                    foreach(int id in runs.SelectMany(x=>x.picked.Keys).Distinct().OrderBy(i=>i)){
                        var eligible=runs.Where(x=>x.picked.TryGetValue(id,out int t) && t<x.turns).ToArray();
                        Console.Write($" {id}:{eligible.Count(x=>!x.used.Contains(id))}/{eligible.Length}");
                    }
                    Console.WriteLine();
                }
                Console.WriteLine($"  hintsMakingPower={N(x=>x.suggested)}/{N(x=>x.lessons)} lateOpeningCards={N(x=>x.openingLate)} unusedFinalTurn={N(x=>x.noAction)}");
            }
        }
    }
}
