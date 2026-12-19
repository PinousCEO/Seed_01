using System;
using System.Linq;
using System.Collections.Generic;

namespace SevenBells
{
    // The service accepts inputs, never client-provided scores.
    internal static class LeagueRules
    {
        internal static void Resolve(BellBattle b,List<RuneMatch> matches,Action<BellBattle> draft,bool advance=true)
        {
            b.StartTurn();
            while(matches.Count!=0){
                if(b.combo>=120)throw new InvalidOperationException();
                b.LocateSealHits(matches);b.BeginCascade();
                foreach(var m in matches)b.CaptureAugmentConditions(m);
                foreach(var m in matches){
                    var path=new List<Foe>();
                    int shots=m.cells.Count+m.cells.Count(i=>b.board.runes[i].engraved);
                    for(int j=0;j<shots;j++){
                        var f=b.VolleyTarget(m);if(f==null)break;
                        path.Add(f);b.SpellContact(f,m).GetAwaiter().GetResult();
                    }
                    b.FinishVolley(m,path,false).GetAwaiter().GetResult();
                }
                b.Resolve(matches).GetAwaiter().GetResult();
                matches=b.board.Matches();
            }
            draft(b);b.EndTurn().GetAwaiter().GetResult();
            if(b.hp>0)draft(b);
            if(advance && b.cleared && !b.victory && b.hp>0)b.NextRoom();
        }
        internal static int Score(int week,int mode,string line,List<int> generate=null)
        {
            bool guardian=mode==0;
            if(!guardian && !FestivalRun.Modes.Contains(mode))return 0;
            var festival=guardian?default:new FestivalRun(mode,new DateTime(week*7L*TimeSpan.TicksPerDay));
            var p=ExpeditionProfile.FromJson("");
            var b=new BellBattle(p.Equipped,guardian?week*121:festival.Seed,startRoute:guardian?week%RaidCodex.Routes.Length:0,party:p.Party,profile:p,dungeon:mode,dungeonStage:guardian?1:festival.Stage,festival:!guardian);
            if(guardian)b.StartTrip(Trip.Guardian,1);
            int[] inputs=generate==null?line.Split(',').Select(int.Parse).ToArray():Array.Empty<int>();
            if(inputs.Length>600)return 0;
            int idx=0;
            int Read(int auto){
                if(generate!=null){generate.Add(auto);return auto;}
                if(idx>=inputs.Length)throw new InvalidOperationException();
                return inputs[idx++];
            }
            void Pick(BellBattle x){
                while(x.rewards>0){
                    var offers=x.OfferRewards(x.Level-x.rewards+1==2);
                    if(offers.Count==0){x.rewards=0;break;}
                    int i=Read(1000)-1000;
                    if(i<0 || i>=offers.Count)throw new InvalidOperationException();
                    x.AcquireAugment(offers[i]);x.rewards--;
                }
            }
            while(!b.victory && b.hp>0 && b.ExpeditionTurn<240){
                int hint=0;
                if(generate!=null){
                    if(!b.TryHint(out int from,out int to))return 0;
                    hint=mode==8?900+from:30*from+to;
                }
                int move=Read(hint);
                List<RuneMatch> matches;
                if(mode==8){
                    if(!RuneBoard.RotorFits(move-900))return 0;
                    matches=b.board.Rotate(move-900);
                }
                else{
                    int a=move/30,z=move%30;
                    if(!b.board.CanSwap(a,z))return 0;
                    b.board.Swap(a,z);
                    matches=b.board.Matches(z,a);
                    if(matches.Count==0)return 0;
                }
                Resolve(b,matches,Pick);
            }
            if(idx!=inputs.Length || (!guardian && !b.victory) || (guardian && !b.victory && b.hp>0))return 0;
            return guardian?b.Points:b.ExpeditionTurn;
        }
        internal static void Run(string[] args)
        {
            if(args.Length==3 && args[1]=="example"){
                int week=int.Parse(args[2]);
                foreach(int mode in new[]{0,1,5,8}){
                    var inputs=new List<int>();
                    int score=Score(week,mode,"",inputs);
                    if(score>0 && score!=Score(week,mode,string.Join(",",inputs)))throw new Exception("replay mismatch");
                    Console.WriteLine(mode+" "+score+" "+string.Join(",",inputs));
                }
                return;
            }
            string input;
            while((input=Console.ReadLine())!=null){
                try{
                    var args2=input.Split(' ');
                    Console.WriteLine(Score(int.Parse(args2[0]),int.Parse(args2[1]),args2[2]));
                }catch(Exception){Console.WriteLine(0);}
            }
        }
    }
}
