using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SevenBells
{
    public sealed partial class ExpeditionProfile
    {
        // First-clear accessories only, starter weapons and one pet. No ad revives.
        internal static ExpeditionProfile ProgressKit(int cleared)
        {
            var p=FromJson("");
            p.region=p.unlocked=Math.Clamp(cleared,0,19);
            for(int i=0;i<cleared;i++)p.bestGates[i]=RaidCodex.Rounds(i);
            p.GrantMilestones(cleared);
            int rank=Math.Min(15,cleared*3/4);
            foreach(var g in p.gear){
                bool charm=EquipmentCodex.IsAccessory(g.id);
                int tier=cleared<4?0:cleared<8?1:cleared<13?2:cleared<17?3:4;
                g.tier=charm?tier:Math.Max(2,tier);
                g.level=Math.Min(EquipmentCodex.LevelCap(g.tier),cleared);
            }
            p.town.facilities[3]=p.town.facilities[6]=p.town.facilities[7]=rank;
            p.town.plazaLevel=cleared;
            Array.Fill(p.town.research,rank*2/3);
            p.town.petRanks[0]=Math.Min(5,cleared/3);
            return p;
        }
    }

    static partial class Sample
    {
        static void Rotation(string date)
        {
            var first=DateTime.ParseExact(date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            int survived=0,minTurns=20,low=int.MaxValue,high=0;
            for(int w=0;w<52;w++){
                int week=FestivalRun.WeekOf(first)+w;
                var p=ExpeditionProfile.FromJson("");
                var b=new BellBattle(p.Equipped,week*121,startRoute:week%20,party:p.Party,profile:p);
                b.StartTrip(Trip.Guardian,1);
                var noise=new Random(week);
                while(b.hp>0 && !b.victory){
                    if(b.ExpeditionTurn>=20 || b.FeaturedFoe==null)throw new Exception("Guardian turn "+week);
                    LeagueRules.Resolve(b,Play(b,noise,0),Choose);
                }
                if(b.victory)survived++;
                if(b.Points<=0 || b.victory && b.ExpeditionTurn!=20)throw new Exception("Guardian score "+week);
                low=Math.Min(low,b.Points);high=Math.Max(high,b.Points);minTurns=Math.Min(minTurns,b.ExpeditionTurn);
                var moves=new List<int>();
                int score=LeagueRules.Score(week,0,"",moves);
                if(score<=0 || score!=LeagueRules.Score(week,0,string.Join(",",moves)))
                    throw new Exception("Guardian playback "+week);
            }
            Console.WriteLine($"PASS 52 guardian replays, 20 turns survived {survived}, shortest {minTurns}, score {low} to {high}");
            foreach(int cleared in new[]{0,1,4,8}){
                int won=0,limit=0,played=0;
                var kit=ExpeditionProfile.ProgressKit(cleared);
                for(int d=0;d<364;d++){
                    var (mode,stage,seed)=BellBattle.TreasureRoute((int)(first.Ticks/TimeSpan.TicksPerDay)+d);
                    if(!kit.HasDungeon(mode))continue;
                    played++;
                    string result=Fight(mode,stage,seed,0,cleared,kit:kit,cache:true);
                    if(result.StartsWith("win"))won++;
                    if(result.StartsWith("limit"))limit++;
                }
                if(limit>0)throw new Exception("Cache turn limit");
                if(played!=(cleared==0?0:364))throw new Exception("Treasure route eligibility");
                Console.WriteLine($"PASS 364 treasure days, after chapter {cleared}, eligible {played}, wins {won}");
            }
        }

        static void Pacing(string[] args)
        {
            int runs=int.Parse(args[1]);
            var entries=new List<(string mode,int stage,int region)>();
            for(int r=0;r<20;r++)entries.Add(("story",r+1,r));
            if(args.Length>3 && args[3].Split(',').Contains("elite"))
                for(int r=0;r<20;r++)entries.Add(("elite",r+1,r));
            for(int m=1;m<=DungeonChallenge.Count;m++)for(int n=1;n<=DungeonChallenge.Limit(m);n++)
                entries.Add(("d"+m,n,DungeonChallenge.Threat(m,n)));
            for(int f=1;f<=100;f++)entries.Add(("tower",f,(f-1)/5));
            string filter=args.Length>3?args[3]:"";
            int offset=args.Length>4?int.Parse(args[4]):0;
            if(runs<1 || offset<0)throw new ArgumentOutOfRangeException("runs or offset");
            var modes=filter.Split(',');
            if(filter!="" && modes.Any(name=>!entries.Any(k=>k.mode==name)))throw new ArgumentException("unknown mode");
            RegionalEncounter.Get(0,1);
            ExpeditionProfile.ProgressKit(19);
            var output=entries.AsParallel().AsOrdered().WithDegreeOfParallelism(3)
                .Where(k=>filter=="" || modes.Contains(k.mode))
                .Select(k=>{
                    int wins=0,score=0,furthest=0,peak=0;
                    var kit=ExpeditionProfile.ProgressKit(k.region);
                    var turns=new List<int>();
                    for(int i=0;i<runs;i++){
                        int seed=30017+(offset+i)*79;
                        if(k.mode[0]=='d'){
                            int mode=k.mode[1]-'0';
                            var line=Fight(mode,k.stage,seed,0,k.region,14,kit).Split(',');
                            if(line[0]=="limit")throw new Exception("turn cap "+k);
                            if(line[0]=="win")wins++;
                            turns.Add(int.Parse(line[1]));score+=int.Parse(line[3]);
                            furthest+=int.Parse(line[2]);
                            continue;
                        }
                        var noise=new Random(seed+14);
                        bool tower=k.mode=="tower";
                        var b=new BellBattle(kit.Equipped,tower?7817*k.stage:seed,startRoute:k.region,party:kit.Party,profile:kit);
                        if(tower)b.StartTrip(Trip.Tower,k.stage);
                        int rt=0;
                        while(b.hp>0 && !b.victory){
                            if(b.ExpeditionTurn>=600 || b.foes.All(f=>f.hp<=0) || b.board.Matches().Count!=0)
                                throw new Exception("stuck "+k+" room "+b.room);
                            LeagueRules.Resolve(b,Play(b,noise,0),Choose,false);
                            peak=Math.Max(peak,++rt);
                            if(b.cleared && b.hp>0 && !b.victory){
                                if(b.Elite){b.EliteWins++;b.Forge+=10;}
                                var c=b.Pack("scenario",default,false);
                                if(c.Fork)c.choice=k.mode=="elite"?2:1;
                                b.LeaveCamp(c);rt=0;
                            }
                        }
                        if(b.victory)wins++;
                        turns.Add(b.ExpeditionTurn);score+=Math.Max(0,b.hp);furthest+=b.room;
                    }
                    turns.Sort();
                    return $"{k.mode},{k.stage},{k.region},{kit.Attack(0)},{kit.StartingGateHealth},{runs},{wins},{turns[runs/2]},{turns.Last()},{score/runs},{furthest/runs},{peak}";
                }).ToArray();
            File.WriteAllLines(args[2],new[]{"mode,stage,cleared,atk,hp,runs,wins,median,longest,left,room,peakRoom"}.Concat(output));
            Console.WriteLine($"PASS {output.Length} levels, {runs*output.Length} runs");
        }
    }
}
