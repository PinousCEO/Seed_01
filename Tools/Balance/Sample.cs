using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SevenBells
{
    public sealed partial class ExpeditionProfile
    {
        internal bool BuildAt(int id,long now)=>Town.Schedule(id,AugmentProgress,now,ref silver);
        public static ExpeditionProfile Scenario(int tier)
        {
            var p=FromJson("");
            if(tier>0){
                // Keep the synthetic gear controls usable without granting story
                // progress or changing the augment pool. Earned runs never call this.
                p.retainedFeatures|=JourneyGuide.At(JourneyFeature.Accessories).Bit;
                p.GrantMilestones(tier==1?3:5);
                if(p.EquippedAccessories.Count()!=EquipmentCodex.AccessorySlots ||
                    p.Gear.Count(g=>EquipmentCodex.IsAccessory(g.id))!=(tier==1?3:5))throw new Exception("missing accessory fixture");
                foreach(var item in p.gear){
                    item.tier=tier==1?2:4;
                    item.level=tier==1?5:20;
                }
            }
            return p;
        }
    }

    static partial class Sample
    {
        // Only inspect the visible position. No lookahead into the refill stream.
        static int Score(BellBattle b,List<RuneMatch> matches)
        {
            int s=0;
            var w=b.Workshop;
            var board=b.board;
            foreach(var m in matches)
            {
                s+=m.cells.Count*3+(m.cells.Count>=4?8:0);
                if(b.Dungeon==2 && !m.wildcard){
                    if(m.cells.Count>=4)s+=90;
                    if(m.cells.Any(i=>board.runes[i].engraved))s+=40;
                    if(b.NeedsInk && m.color==b.TrialInk)s+=100;
                }
                if(m.glass)s+=m.cells.Count>=4?300:w.NeedsLargeLamp?1:140;
                if(b.Dungeon==8 && w.FillsSail(m))s+=150;
                bool wets=b.Dungeon==7 && m.cells.Any(i=>w.Water[i]);
                foreach(int c in m.cells)
                {
                    if(c<b.VaultCoinCell && c%6==b.VaultCoinCell%6)s+=52;
                    if(b.Dungeon==5 && board.Frozen(c))s+=86;
                    if(wets && !w.Water[c])s+=w.Beds[c]?130:26;
                    if(b.Dungeon!=3 && b.Dungeon!=4 && b.Dungeon!=5)continue;
                    for(int d=0;d<4;d++){
                        int i=c+(d==0?-6:d==1?6:d==2?-1:1);
                        if(!RuneBoard.Adjacent(i,c))continue;
                        if(b.Dungeon==3 && b.RuneSealed(i))s+=b.ResonantChannel==i/2%3?66:28;
                        if(b.Dungeon==4 && w.CanChip(i,c))s+=110;
                        if(b.Dungeon==5 && board.Frozen(i) && (w.Frost[i]==1 || m.cells.Count>=4))s+=68;
                    }
                }
            }
            if(b.Dungeon==1 && b.VaultReleaseCell(matches)>=0)s+=55;
            if(b.Dungeon==6 && !w.Complete){
                int span=w.NeedsLargeLamp?4:3, best=0;
                for(int i=0;i<30;i++)for(int step=1;step<=6;step+=5){
                    if(i+(span-1)*step>=30 || step==1 && i%6>6-span)continue;
                    int count=0;
                    for(int j=0;j<span;j++)if(board.runes[i+j*step].glass)count++;
                    best=Math.Max(best,count);
                }
                s+=best*best*6;
            }
            return s;
        }
        static List<RuneMatch> Play(BellBattle b,Random noise,int setups)
        {
            var board=b.board;
            var original=(Rune[])board.runes.Clone();
            int a=-1,z=-1,best=-1;
            bool rotor=b.Dungeon==8;
            for(int i=0;i<30;i++){
                for(int j=i+1;j<=i+6;j+=5){
                    if(rotor && (j!=i+1 || !RuneBoard.RotorFits(i)))continue;
                    if(!rotor && !board.CanSwap(i,j))continue;
                    if(!rotor)board.Swap(i,j);
                    var found=rotor?board.Rotate(i):board.Matches(j,i);
                    if(rotor || found.Count>0 || board.ShiftsBead(i,j)){
                        int score=Score(b,found)+noise.Next(7);
                        if(setups>=2 && found.Count>0)score+=500;
                        if(score>best){best=score;a=i;z=j;}
                    }
                    Array.Copy(original,board.runes,30);
                }
            }
            if(a<0)throw new Exception("no input");
            if(rotor)return board.Rotate(a);
            board.Swap(a,z);
            return board.Matches(z,a);
        }
        static void Choose(BellBattle b){
            while(b.rewards>0){
                var cards=b.OfferRewards(b.Level-b.rewards+1==2);
                if(cards.Count>0)b.AcquireAugment(cards[0]);
                b.rewards--;
            }
        }
        static string Fight(int mode,int stage,int seed,int tier,int region,int tieBreak=14,ExpeditionProfile kit=null,bool festival=false,bool cache=false,Action<BellBattle,int> probe=null)
        {
            var p=kit??ExpeditionProfile.Scenario(tier);
            var noise=new Random(seed+tieBreak);
            var b=new BellBattle(p.Equipped,seed,startRoute:region,party:p.Party,profile:p,dungeon:mode,dungeonStage:stage,festival:festival);
            if(cache)b.StartTrip(Trip.Cache,1);
            var opening=(Rune[])b.board.runes.Clone();
            if(!b.TryHint(out int a,out int z) || !opening.SequenceEqual(b.board.runes))
                throw new Exception("bad opening hint");
            if(mode==WorkshopDungeon.Ferry){
                if(z!=-1 || !RuneBoard.RotorFits(a) || b.board.Rotate(a).Count==0)
                    throw new Exception("bad opening rotor");
            }else{
                if(!b.board.CanSwap(a,z))throw new Exception("blocked hint");
                b.board.Swap(a,z);
                if(b.board.Matches(z,a).Count==0)throw new Exception("hint without match");
            }
            Array.Copy(opening,b.board.runes,opening.Length);
            int turns=0,setups=0;
            while(turns<240 && b.hp>0 && !b.victory){
                if(!b.foes.Any(f=>f.hp>0))throw new Exception("empty field");
                if(b.board.Matches().Count>0)throw new Exception("unresolved match");
                probe?.Invoke(b,0);
                var matches=Play(b,noise,setups);
                setups=matches.Count==0?setups+1:0;
                turns++;
                b.StartTurn();
                while(matches.Count>0){
                    if(b.combo>=120)throw new Exception("cascade limit");
                    b.LocateSealHits(matches);b.BeginCascade();
                    foreach(var m in matches)b.CaptureAugmentConditions(m);
                    foreach(var m in matches){
                        var path=new List<Foe>();
                        int shots=m.cells.Count+m.cells.Count(i=>b.board.runes[i].engraved);
                        for(int h=0;h<shots;h++){
                            var f=b.VolleyTarget(m);if(f==null)break;
                            path.Add(f);b.SpellContact(f,m).GetAwaiter().GetResult();
                        }
                        b.FinishVolley(m,path,false).GetAwaiter().GetResult();
                    }
                    b.Resolve(matches).GetAwaiter().GetResult();
                    matches=b.board.Matches();
                }
                Choose(b);b.EndTurn().GetAwaiter().GetResult();if(b.hp>0)Choose(b);
                probe?.Invoke(b,1);
                if(b.cleared && b.hp>0){
                    if(b.PuzzleObjectivePending)throw new Exception("objective bypass");
                    if(!b.victory)b.NextRoom();
                }
            }
            if(turns==240 && !b.victory && b.hp>0)Console.Error.WriteLine($"cap {mode}/{stage}/{seed}/{tier} {b.RoomProgress} hp={b.hp} setup={setups} beads={b.board.runes.Count(r=>r.glass)}");
            return $"{(b.victory?"win":b.hp<=0?"loss":"limit")},{turns},{b.room},{b.hp}";
        }
        static void Journeys(int runs,string output)
        {
            using var stream=new StreamWriter(output);
            stream.WriteLine("trip,stage,tier,runs,wins,meanTurns,maxTurns");
            void Test(int region,int tower,int tier)
            {
                int made=0,longest=0,total=0;
                for(int seed=1;seed<=runs;seed++){
                    var p=ExpeditionProfile.Scenario(tier);
                    var b=new BellBattle(p.Equipped,tower==0?seed:7817*tower,startRoute:region,party:p.Party,profile:p);
                    var noise=new Random(seed+14);
                    if(tower>0)b.StartTrip(Trip.Tower,tower);
                    while(b.hp>0 && !b.victory){
                        if(b.ExpeditionTurn>=700 || b.foes.All(f=>f.hp<=0) || b.board.Matches().Count!=0)
                            throw new Exception($"stuck {region}/{tier}/{tower}/{seed}/{b.room}");
                        LeagueRules.Resolve(b,Play(b,noise,0),Choose,false);
                        if(b.cleared && b.hp>0 && !b.victory){
                            var camp=b.Pack("scenario",default,false);
                            if(camp.Fork)camp.choice=1;
                            b.LeaveCamp(camp);
                        }
                    }
                    if(b.victory)made++;
                    total+=b.ExpeditionTurn;longest=Math.Max(longest,b.ExpeditionTurn);
                }
                stream.WriteLine($"{(tower==0?"chapter":"tower")},{(tower==0?region+1:tower)},{tier},{runs},{made},{total/runs},{longest}");
                stream.Flush();
            }
            for(int r=0;r<RaidCodex.Routes.Length;r++)for(int tier=0;tier<3;tier++)Test(r,0,tier);
            for(int i=1;i<=100;i++)Test((i-1)/5,i,i<=5?0:i<=30?1:2);
            Console.WriteLine($"PASS 20 chapters, three loadouts, 100 tower floors, {runs*160} runs");
        }
        static void Main(string[] args){
#if SEVENBELLS_EARNED
            if(args[0]=="earned"){Earned(args);return;}
#endif
            if(args[0]=="stress"){StressCheck.Run(args);return;}
            if(args[0]=="tempo"){Tempo(args);return;}
            if(args[0]=="pace"){Pacing(args);return;}
            if(args[0]=="rooms"){Rooms(args);return;}
            if(args[0]=="rotationlog"){RotationLog(args[1],args[2]);return;}
            if(args[0]=="towerlab"){TowerLab(args);return;}
            if(args[0]=="rotation"){Rotation(args[1]);return;}
            if(args[0]=="effects"){EffectCheck.Run();return;}
            if(args[0]=="journeys"){Journeys(int.Parse(args[1]),args[2]);return;}
            if(args[0]=="verify"){LeagueRules.Run(args);return;}
            if(args[0]=="rewards"){RewardCheck.Run();return;}
            if(args[0]=="weekends"){
                DateTime first=DateTime.ParseExact(args[1],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
                int failed=0,firstWins=0,count=0;
                for(int week=0;week<52;week++){
                    foreach(int mode in FestivalRun.Modes){
                        var run=new FestivalRun(mode,first.AddDays(week*7));
                        if(!run.Ranked)throw new ArgumentException("Expected Saturday or Sunday");
                        count++;
                        for(int attempt=0;attempt<10;attempt++){
                            string line=Fight(mode,run.Stage,run.Seed,0,0,14+attempt,festival:true);
                            if(line.StartsWith("limit"))throw new Exception($"weekend limit {week}/{mode}");
                            if(line.StartsWith("win")){
                                if(attempt==0)firstWins++;
                                break;
                            }
                            if(attempt==9){failed++;Console.WriteLine($"No observed win {week}/{mode}");}
                        }
                    }
                }
                Console.WriteLine($"weekends {count}, first {firstWins}, no observed win {failed}");
                Environment.ExitCode=failed>0?1:0;
                return;
            }
            int n=int.Parse(args[0]),region=int.Parse(args[2]);
            Fight(1,1,31,0,region);
            using var log=new StreamWriter(args[1]);
            log.WriteLine("mode,stage,tier,seed,result,turns,room,hp");
            var stages=Enumerable.Range(1,8).SelectMany(mode=>Enumerable.Range(1,DungeonChallenge.Limit(mode)).Select(stage=>(mode,stage)));
            Parallel.ForEach(stages,new ParallelOptions{MaxDegreeOfParallelism=3},x=>{
                if(args.Length>3 && !args.Skip(3).Contains(x.mode.ToString()))return;
                for(int tier=0;tier<3;tier++){
                    for(int i=0;i<n;i++){
                        int seed=30017+79*i;
                        string line=$"{x.mode},{x.stage},{tier},{seed},";
                        try{line+=Fight(x.mode,x.stage,seed,tier,region);}
                        catch(Exception e){line+="error,0,0,0";Console.Error.WriteLine(line+e); }
                        lock(log)log.WriteLine(line);
                    }
                    lock(log)log.Flush();
                }
            });
        }
    }
}
