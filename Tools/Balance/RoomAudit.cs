using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace SevenBells
{
    static partial class Sample
    {
        sealed class RoomStat
        {
            public string phase="";
            public int foes,hp,front,reserve,reached,deaths,turns,longest,lost,breaches,level,gate;
        }

        // towerlab runs out.csv [fixed|shuffled] [offset]
        // `pace` plays the one start board each floor really has. Shuffled boards show how hard a
        // guardian is in general, so the tower table is not judged by a single lucky or unlucky board.
        static void TowerLab(string[] args)
        {
            int runs=int.Parse(args[1]);
            bool shuffled=args.Length>3 && args[3]=="shuffled";
            int offset=args.Length>4?int.Parse(args[4]):0;
            RegionalEncounter.Get(0,1);
            ExpeditionProfile.ProgressKit(19);
            var lines=new string[BellBattle.Summit];
            Parallel.For(1,BellBattle.Summit+1,new ParallelOptions{MaxDegreeOfParallelism=3},floor=>{
                int region=(floor-1)/5,wins=0,left=0;
                var kit=ExpeditionProfile.ProgressKit(region);
                var turns=new List<int>();
                for(int i=0;i<runs;i++){
                    int seed=30017+(offset+i)*79;
                    var noise=new Random(seed+14);
                    var b=new BellBattle(kit.Equipped,shuffled?7817*floor+seed:7817*floor,startRoute:region,party:kit.Party,profile:kit);
                    b.StartTrip(Trip.Tower,floor);
                    while(b.hp>0 && !b.victory){
                        if(b.ExpeditionTurn>=600 || b.foes.All(f=>f.hp<=0) || b.board.Matches().Count!=0)
                            throw new Exception("stuck floor "+floor);
                        LeagueRules.Resolve(b,Play(b,noise,0),Choose,false);
                    }
                    if(b.victory)wins++;
                    turns.Add(b.ExpeditionTurn);left+=Math.Max(0,b.hp);
                }
                turns.Sort();
                lines[floor-1]=$"tower,{floor},{region},{kit.Attack(0)},{kit.StartingGateHealth},{runs},{wins},{turns[runs/2]},{turns.Last()},{left/runs},{BellBattle.RoundsFor(0,region)},{turns.Last()}";
            });
            File.WriteAllLines(args[2],new[]{"mode,stage,cleared,atk,hp,runs,wins,median,longest,left,room,peakRoom"}.Concat(lines));
            Console.WriteLine($"PASS 100 floors, {runs*100} runs, {(shuffled?"shuffled":"fixed")} boards");
        }

        // rotationlog yyyy-MM-dd out.csv
        // The same weeks and days as `rotation`, one row per week and per treasure course.
        static void RotationLog(string date,string output)
        {
            var first=DateTime.ParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture);
            using var stream=new StreamWriter(output);
            stream.WriteLine("kind,key,region,cleared,runs,wins,turns,left,points");
            for(int w=0;w<52;w++){
                int week=FestivalRun.WeekOf(first)+w;
                var p=ExpeditionProfile.FromJson("");
                var b=new BellBattle(p.Equipped,week*121,startRoute:week%20,party:p.Party,profile:p);
                b.StartTrip(Trip.Guardian,1);
                var noise=new Random(week);
                while(b.hp>0 && !b.victory)LeagueRules.Resolve(b,Play(b,noise,0),Choose);
                stream.WriteLine($"guardian,{w},{week%20},0,1,{(b.victory?1:0)},{b.ExpeditionTurn},{Math.Max(0,b.hp)},{b.Points}");
            }
            foreach(int cleared in new[]{0,1,4,8}){
                var kit=ExpeditionProfile.ProgressKit(cleared);
                var tally=new Dictionary<(int mode,int stage),(int runs,int wins,int turns,int left)>();
                for(int d=0;d<364;d++){
                    var (mode,stage,seed)=BellBattle.TreasureRoute((int)(first.Ticks/TimeSpan.TicksPerDay)+d);
                    if(!kit.HasDungeon(mode))continue;
                    var line=Fight(mode,stage,seed,0,cleared,kit:kit,cache:true).Split(',');
                    tally.TryGetValue((mode,stage),out var t);
                    tally[(mode,stage)]=(t.runs+1,t.wins+(line[0]=="win"?1:0),t.turns+int.Parse(line[1]),t.left+Math.Max(0,int.Parse(line[3])));
                }
                foreach(var pair in tally.OrderBy(x=>x.Key.mode).ThenBy(x=>x.Key.stage)){
                    var t=pair.Value;
                    stream.WriteLine($"treasure,{pair.Key.mode}/{pair.Key.stage},{DungeonChallenge.Threat(pair.Key.mode,pair.Key.stage)},{cleared},{t.runs},{t.wins},{t.turns/t.runs},{t.left/t.runs},0");
                }
            }
            Console.WriteLine("PASS 52 guardian weeks and 364 treasure days by course");
        }

        // rooms runs out.csv [modes] [offset] [kit]
        // One row per room: where the same runs as `pace` slow down, bleed or end.
        // kit is grow (the pace kit) or t0/t1/t2 (the fixed loadouts of the comparison table).
        static void Rooms(string[] args)
        {
            int runs=int.Parse(args[1]);
            string filter=args.Length>3?args[3]:"";
            int offset=args.Length>4?int.Parse(args[4]):0;
            string gear=args.Length>5?args[5]:"grow";
            if(runs<1 || offset<0 || gear!="grow" && (gear.Length!=2 || gear[0]!='t' || gear[1]<'0' || gear[1]>'2'))
                throw new ArgumentOutOfRangeException("runs, offset or kit");
            var entries=new List<(string mode,int stage,int region)>();
            for(int r=0;r<20;r++)entries.Add(("story",r+1,r));
            for(int r=0;r<20;r++)entries.Add(("elite",r+1,r));
            for(int m=1;m<=DungeonChallenge.Count;m++)for(int n=1;n<=DungeonChallenge.Limit(m);n++)
                entries.Add(("d"+m,n,DungeonChallenge.Threat(m,n)));
            var modes=(filter==""?"story":filter).Split(',');
            if(modes.Any(name=>!entries.Any(k=>k.mode==name)))throw new ArgumentException("unknown mode");
            var chosen=entries.Where(k=>modes.Contains(k.mode)).ToArray();
            RegionalEncounter.Get(0,1);
            ExpeditionProfile.ProgressKit(19);
            var tables=new RoomStat[chosen.Length][];
            Parallel.For(0,chosen.Length,new ParallelOptions{MaxDegreeOfParallelism=3},index=>{
                var k=chosen[index];
                bool dungeon=k.mode[0]=='d';
                int mode=dungeon?int.Parse(k.mode.Substring(1)):0;
                var stats=Enumerable.Range(0,BellBattle.RoundsFor(mode,k.region)+1).Select(_=>new RoomStat()).ToArray();
                ExpeditionProfile Kit()=>gear=="grow"?ExpeditionProfile.ProgressKit(k.region):ExpeditionProfile.Scenario(gear[1]-'0');
                int seen=0,before=0,spent=0;
                void Probe(BellBattle b,int step)
                {
                    var s=stats[b.room];
                    if(step==0){
                        if(seen!=b.room){
                            seen=b.room;spent=0;
                            if(s.reached==0){
                                s.phase=b.EncounterName;s.foes=b.foes.Count;s.hp=b.foes.Sum(f=>f.maxHp);
                                s.front=b.foes.Min(f=>f.y);s.reserve=b.Remaining;
                            }
                            s.reached++;s.level+=b.Level;s.gate+=b.hp*100/b.HealthLimit;
                        }
                        before=b.hp;
                        return;
                    }
                    s.turns++;s.longest=Math.Max(s.longest,++spent);
                    s.lost+=Math.Max(0,before-b.hp);
                    s.breaches+=b.enemyActions.Count(a=>a.action==BellBattle.ActionKind.Attack && !a.ranged);
                    if(b.hp<=0)s.deaths++;
                }
                for(int i=0;i<runs;i++){
                    int seed=30017+(offset+i)*79;
                    seen=0;
                    if(dungeon){
                        if(Fight(mode,k.stage,seed,0,k.region,14,Kit(),probe:Probe).StartsWith("limit"))throw new Exception("turn cap "+k);
                        continue;
                    }
                    var kit=Kit();
                    var noise=new Random(seed+14);
                    var b=new BellBattle(kit.Equipped,seed,startRoute:k.region,party:kit.Party,profile:kit);
                    while(b.hp>0 && !b.victory){
                        if(b.ExpeditionTurn>=600 || b.foes.All(f=>f.hp<=0) || b.board.Matches().Count!=0)
                            throw new Exception("stuck "+k+" room "+b.room);
                        Probe(b,0);
                        LeagueRules.Resolve(b,Play(b,noise,0),Choose,false);
                        // The room number changes only in LeaveCamp, so the probe still sees this room.
                        Probe(b,1);
                        if(b.cleared && b.hp>0 && !b.victory){
                            if(b.Elite){b.EliteWins++;b.Forge+=10;}
                            var c=b.Pack("scenario",default,false);
                            if(c.Fork)c.choice=k.mode=="elite"?2:1;
                            b.LeaveCamp(c);
                        }
                    }
                }
                tables[index]=stats;
            });
            var inv=CultureInfo.InvariantCulture;
            using var stream=new StreamWriter(args[2]);
            stream.WriteLine("mode,stage,room,phase,foes,hp,front,reserve,reached,deaths,turns,longest,lost,breaches,level,gate");
            for(int n=0;n<chosen.Length;n++)for(int room=1;room<tables[n].Length;room++){
                var s=tables[n][room];
                if(s.reached==0)continue;
                double per=s.reached;
                stream.WriteLine(string.Join(",",chosen[n].mode,chosen[n].stage,room,s.phase,s.foes,s.hp,s.front,s.reserve,s.reached,s.deaths,
                    (s.turns/per).ToString("0.00",inv),s.longest,(s.lost/per).ToString("0.0",inv),(s.breaches/per).ToString("0.00",inv),
                    (s.level/per).ToString("0.0",inv),(s.gate/per).ToString("0",inv)));
            }
            Console.WriteLine($"PASS {chosen.Length} levels, {runs*chosen.Length} runs, kit {gear}");
        }
    }
}
