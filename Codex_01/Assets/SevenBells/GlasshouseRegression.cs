#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SevenBells
{
    internal static class GlasshouseRegression
    {
        [MenuItem("Seven Bells/검증/서리등 온실 얼음")]
        public static void Run()
        {
            for(int seed=0;seed<12;seed++)
            {
                var battle=new BellBattle(0,seed,dungeon:WorkshopDungeon.Glasshouse);
                for(int room=1;room<=WorkshopDungeon.Rooms;room++)
                {
                    if(room>1)battle.NextRoom();
                    var board=battle.board;
                    for(int cell=0;cell<RuneBoard.Count;cell++)board.runes[cell].owner=cell;
                    var original=(Rune[])board.runes.Clone();
                    var frozen=Enumerable.Range(0,RuneBoard.Count).Where(board.Frozen).ToArray();
                    foreach(int cell in frozen)
                    foreach(int other in Enumerable.Range(0,RuneBoard.Count).Where(i=>RuneBoard.Adjacent(cell,i)))
                    {
                        Require(!board.CanSwap(cell,other) && !board.CanSwap(other,cell),"frozen endpoints");
                        board.Swap(cell,other);Require(original.SequenceEqual(board.runes),"swap out of ice");
                        board.Swap(other,cell);Require(original.SequenceEqual(board.runes),"swap into ice");
                    }
                    // Force the shuffle path with a triple on an unfrozen row.
                    for(int i=24;i<=26;i++)board.runes[i].color=3;
                    board.EnsureMove();
                    Require(board.HasMove() && board.Matches().Count==0,"playable shuffle");
                    foreach(int cell in frozen)Require(board.runes[cell].Equals(original[cell]),"shuffled ice");
                }
            }

            var game=new BellBattle(0,12,dungeon:WorkshopDungeon.Glasshouse);
            game.NextRoom();
            var pieces=game.board;
            for(int i=0;i<RuneBoard.Count;i++)pieces.runes[i].owner=i;
            var top=pieces.runes[28];
            var underIce=pieces.runes[22];
            game.pinUses=1;
            Require(!game.TryPinRune(22).GetAwaiter().GetResult() && game.pinUses==1,"pin used on ice");
            pieces.Fall(new HashSet<int>{4},-1);
            Require(pieces.runes[22].Equals(underIce) && pieces.fallDistance[22]==0,"gravity under ice");
            Require(pieces.runes[4].owner==10 && pieces.runes[10].owner==16 &&
                pieces.runes[16].owner==-1 && pieces.runes[28].Equals(top),"separate compartments");

            RuneMatch Line(params int[] cells)
            {
                var match=new RuneMatch{horizontal=true,origin=cells[0],color=underIce.color};
                match.cells.AddRange(cells);return match;
            }
            var puzzle=game.Workshop;
            puzzle.Resolve(new List<RuneMatch>{Line(15,16,17)},new Dictionary<int,Rune>());
            Require(puzzle.Frost[22]==2,"short adjacent match");
            game.Resolve(new List<RuneMatch>{Line(20,21,22)}).GetAwaiter().GetResult();
            Require(puzzle.Frost[22]==1 && pieces.runes[22].Equals(underIce) &&
                !pieces.CanSwap(22,23),"first layer still holds");
            var longLine=Line(14,15,16,17);
            puzzle.Resolve(new List<RuneMatch>{longLine},new Dictionary<int,Rune>());
            Require(!pieces.Frozen(22) && pieces.CanSwap(22,23),"adjacent four unlocks last layer");
            var next=pieces.runes[23];pieces.Swap(22,23);
            Require(pieces.runes[22].Equals(next)&&pieces.runes[23].Equals(underIce),"thawed swap");
            game.NextRoom();
            var cross=Line(6,7,8,9);
            puzzle.Resolve(new List<RuneMatch>{cross,cross},new Dictionary<int,Rune>());
            Require(puzzle.Frost[8]==1,"overlapping lines broke two layers in one wave");
            Require(game.turn==0,"blocked moves consumed a turn");
            CheckPlantings();
            Debug.Log("PASS Glasshouse frozen input, gravity, shuffle, match, thaw and new plantings");
        }
        static void CheckPlantings()
        {
            var battle=new BellBattle(0,751,dungeon:WorkshopDungeon.Glasshouse);
            var puzzle=battle.Workshop;
            var prizes=new Dictionary<int,Rune>();
            for(int room=1;room<=battle.RoundLimit;room++)
            {
                if(room>1)battle.NextRoom();
                int delay=room==2?3:2;
                for(int t=1;t<=delay;t++)puzzle.AdvanceFrost(t);
                Require(puzzle.Goal==room+1 && puzzle.Bulbs.Count==(room==1?1:2),"scheduled frost");
                puzzle.AdvanceFrost(50);
                Require(puzzle.Bulbs.Count==(room==1?1:2),"pending bulb limit");
                var used=new HashSet<int>();
                for(int i=0;i<puzzle.Goal;i++)
                {
                    var bulb=puzzle.Bulbs[i];
                    Require(used.Add(bulb.A) && used.Add(bulb.B) && battle.board.Frozen(bulb.A) && battle.board.Frozen(bulb.B),"new frost position");
                    var hit=new RuneMatch();
                    hit.cells.AddRange(new[]{bulb.A,bulb.B});
                    for(int layer=0;layer<Math.Max(bulb.IceA,bulb.IceB);layer++)
                        puzzle.Resolve(new List<RuneMatch>{hit},prizes);
                    Require(puzzle.Done==i+1 && !battle.board.Frozen(bulb.A) && !battle.board.Frozen(bulb.B),"harvest retained");
                    puzzle.AdvanceFrost(55+i*delay);
                    battle.board.EnsureMove();
                    Require(battle.board.HasMove() && puzzle.Bulbs.Count-puzzle.Done<=2,"playable after fresh frost");
                }
                Require(puzzle.Complete && puzzle.NextBulb==null && puzzle.Frost.All(n=>n==0),"final thaw");
            }
        }
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Glasshouse regression: "+message);
        }
    }
}
#endif
