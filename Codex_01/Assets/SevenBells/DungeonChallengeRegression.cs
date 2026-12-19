#if UNITY_EDITOR || DEVELOPMENT_BUILD || SEVENBELLS_BALANCE
using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SevenBells
{
    internal static class DungeonChallengeRegression
    {
#if UNITY_EDITOR
        [MenuItem("Seven Bells/검증/던전 단계별 퍼즐과 배치")]
#endif
        internal static void CheckStages()
        {
            for(int mode=1;mode<=DungeonChallenge.Count;mode++)
            {
                var seen=new System.Collections.Generic.HashSet<string>();
                for(int stage=1;stage<=DungeonChallenge.Limit(mode);stage++)
                {
                    var battle=new BellBattle(0,1461,dungeon:mode,dungeonStage:stage);
                    var puzzle=new System.Text.StringBuilder();
                    Require(TryObjectiveMove(battle,out _,out _),mode,stage,"no opening input advances the stage mechanic");
                    for(int room=1;room<=battle.RoundLimit;room++)
                    {
                        if(room>1)battle.NextRoom();
                        Require(battle.foes.Count>0 && battle.foes.All(f=>f.hp>0 && f.x>=0 && f.x+f.size<=BellBattle.Columns
                            && f.y>=0 && f.y+f.size<=BellBattle.Rows),mode,room,"living enemies on battlefield at stage "+stage);
                        Require(battle.board.HasMove() && battle.board.Matches().Count==0,mode,room,"playable board at stage "+stage);
                        var original=(Rune[])battle.board.runes.Clone();
                        Require(battle.TryHint(out int a,out int b) && original.SequenceEqual(battle.board.runes),mode,room,"hint changed board or not found");
                        if(mode==WorkshopDungeon.Ferry){
                            Require(b==-1 && RuneBoard.RotorFits(a) && battle.board.Rotate(a).Count>0,mode,room,"invalid rotor hint");
                        }else{
                            Require(battle.board.CanSwap(a,b),mode,room,"blocked hint");
                            battle.board.Swap(a,b);
                            Require(battle.board.Matches(b,a).Count>0,mode,room,"hint without match");
                        }
                        Array.Copy(original,battle.board.runes,original.Length);
                        Require(battle.PuzzleObjectivePending,mode,room,"room opens without its objective at stage "+stage);
                        if(battle.FinalRound)Require(battle.FeaturedFoe!=null && battle.FeaturedFoe.kind==3,mode,room,"guardian");
                        var w=battle.Workshop;
                        if(mode==1){
                            var course=DungeonCourses.Vaults[stage-1];
                            for(int k=0;k<Math.Max(1,battle.VaultGoal);k++){
                                int cell=course.Cell(room,k);
                                Require(cell>=RuneBoard.Width && cell<RuneBoard.Count,mode,room,"coin drop");
                                puzzle.Append(cell).Append(',');
                            }
                            Require(battle.board.runes[battle.VaultCoinCell].coin && battle.VaultCoinCell==course.Cell(room,0),mode,room,"live coin");
                        }else if(mode==2)puzzle.Append(battle.TrialGoal).Append('/').Append(battle.TrialInk);
                        else if(mode==Belfry.Mode){
                            var tower=DungeonCourses.Belfries[stage-1];
                            puzzle.Append(battle.ResonantChannel).Append('/').Append(tower.Tolls).Append('/').Append(tower.ShiftEvery);
                        }else if(mode==WorkshopDungeon.Lockyard){
                            Require(w.Goal==w.Rocks.Count(n=>n>0),mode,room,"quarry goal");
                            puzzle.Append(string.Join("",w.Rocks));
                        }else if(mode==WorkshopDungeon.Glasshouse){
                            var course=DungeonCourses.Greenhouse[stage-1];puzzle.Append(course.Delay(room));
                            for(int n=0;n<w.Goal;n++){
                                var bulb=n==0?w.Bulbs[0]:w.NextBulb;
                                Require(bulb!=null,mode,room,"next frost patch");
                                if(n>0)w.AdvanceFrost((n+1)*8);
                                Require(w.Frost[bulb.A]>0 && w.Frost[bulb.B]>0 && RuneBoard.Adjacent(bulb.A,bulb.B)
                                    && !battle.board.CanSwap(bulb.A,bulb.B),mode,room,"ice blocks a normal swap");
                                puzzle.Append('/').Append(bulb.A).Append(',').Append(bulb.B).Append(',').Append(bulb.IceB);
                                var melt=new RuneMatch();melt.cells.Add(bulb.A);melt.cells.Add(bulb.B);
                                for(int i=0;i<2;i++)w.Resolve(new System.Collections.Generic.List<RuneMatch>{melt},null);
                            }
                            Require(w.Complete,mode,room,"all bulbs recoverable");
                        }else if(mode==WorkshopDungeon.Lampworks){
                            var glass=DungeonCourses.Glassworks[stage-1];
                            puzzle.Append(w.Goal).Append(w.NeedsLargeLamp).Append(glass.Seeds(room));
                        }else if(mode==WorkshopDungeon.Garden){
                            Require(w.Goal==w.Beds.Count(x=>x) && !Enumerable.Range(0,RuneBoard.Count).Any(i=>w.Beds[i] && w.Water[i]),mode,room,"dry flowerbeds");
                            for(int i=0;i<RuneBoard.Count;i++)puzzle.Append(w.Beds[i]?'b':w.Water[i]?'w':'.');
                        }else{
                            while(!w.Complete){
                                var sail=new RuneMatch{fromRotor=true,rotorAnchor=Math.Max(0,w.SailChannel)*2};puzzle.Append(w.SailChannel).Append(',');
                                sail.cells.Add(Math.Max(0,w.SailChannel)*2);
                                Require(w.Resolve(new System.Collections.Generic.List<RuneMatch>{sail},null)==1,mode,room,"ferry passage");
                            }
                        }
                        puzzle.Append('|');
                    }
                    Require(seen.Add(puzzle.ToString()),mode,stage,"duplicate puzzle course");
                }
            }
        }

        internal static bool TryObjectiveMove(BellBattle battle,out int start,out int destination)
        {
            var board=battle.board;
            var original=(Rune[])board.runes.Clone();
            start=destination=-1;
            try
            {
                for(int cell=0;cell<RuneBoard.Count;cell++)
                {
                    if(battle.Dungeon==WorkshopDungeon.Ferry)
                    {
                        if(!RuneBoard.RotorFits(cell))continue;
                        var matches=board.Rotate(cell);
                        if(matches.Any(battle.Workshop.FillsSail)){start=cell;return true;}
                        Array.Copy(original,board.runes,original.Length);
                        continue;
                    }
                    foreach(int end in new[]{cell+1,cell+RuneBoard.Width})
                    {
                        if(!board.CanSwap(cell,end))continue;
                        board.Swap(cell,end);
                        if(AdvancesObjective(battle,board.Matches(end,cell))){start=cell;destination=end;return true;}
                        board.Swap(cell,end);
                    }
                }
                return false;
            }
            finally { Array.Copy(original,board.runes,original.Length); }
        }

        static bool AdvancesObjective(BellBattle battle,List<RuneMatch> matches)
        {
            var board=battle.board;
            var w=battle.Workshop;
            switch(battle.Dungeon)
            {
                case 1:
                    int coin=battle.VaultCoinCell;
                    return matches.Any(m=>m.cells.Any(i=>i%RuneBoard.Width==coin%RuneBoard.Width && i<coin)) || battle.VaultReleaseCell(matches)>=0;
                case 2:return matches.Any(m=>!m.wildcard && m.cells.Count>=4 && (battle.TrialInk<0 || m.color==battle.TrialInk));
                case Belfry.Mode:
                    battle.LocateSealHits(matches);
                    return matches.Any(m=>m.sealHits.Count>0);
                case WorkshopDungeon.Lockyard:return matches.Any(m=>m.cells.Any(hit=>Enumerable.Range(0,RuneBoard.Count).Any(rock=>w.CanChip(rock,hit))));
                case WorkshopDungeon.Glasshouse:return matches.Any(m=>m.cells.Any(board.Frozen));
                case WorkshopDungeon.Lampworks:return matches.Any(m=>m.glass && m.cells.Count>=(w.NeedsLargeLamp?4:3));
                case WorkshopDungeon.Garden:return matches.Any(m=>m.cells.Any(i=>w.Water[i]) && m.cells.Any(i=>!w.Water[i]));
                default:return false;
            }
        }

        static void Require(bool ok,int mode,int room,string detail)
        {
            if (!ok) throw new InvalidOperationException($"Dungeon {mode} room {room}: {detail}");
        }
    }
}
#endif
