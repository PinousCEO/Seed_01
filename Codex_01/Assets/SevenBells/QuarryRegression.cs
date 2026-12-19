#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SevenBells
{
    internal static class QuarryRegression
    {
        [MenuItem("Seven Bells/검증/강돌 석공소 바위")]
        public static void Run()
        {
            for(int seed=0;seed<60;seed++)
            {
                var run=new BellBattle(0,seed,dungeon:WorkshopDungeon.Lockyard);
                for(int room=1;room<=WorkshopDungeon.Rooms;room++)
                {
                    if(room>1)run.NextRoom();
                    var board=run.board;
                    Require(board.HasMove() && board.Matches().Count==0,"opening moves");
                    var stones=Enumerable.Range(0,RuneBoard.Count).Where(board.Rock).ToArray();
                    foreach(int stone in stones)
                    {
                        board.runes[stone].owner=100+stone;
                        foreach(int other in Enumerable.Range(0,RuneBoard.Count).Where(i=>RuneBoard.Adjacent(i,stone)))
                        {
                            Require(!board.CanSwap(stone,other) && !board.CanSwap(other,stone),"blocked endpoints");
                            board.Swap(stone,other);board.Swap(other,stone);
                            Require(board.runes[stone].owner==100+stone,"fixed obstacle");
                        }
                    }
                    for(int i=24;i<=26;i++)board.runes[i].color=2;
                    board.EnsureMove();
                    Require(board.HasMove() && board.Matches().Count==0,"shuffle");
                    board.Fall(new HashSet<int>(Enumerable.Range(0,6)),-1);
                    foreach(int stone in stones)
                        Require(board.runes[stone].owner==100+stone && board.fallDistance[stone]==0,"gravity and shuffle preserve stones");
                }
            }
            var battle=new BellBattle(0,44,dungeon:WorkshopDungeon.Lockyard);
            var quarry=battle.Workshop;
            var field=battle.board;
            for(int i=0;i<RuneBoard.Count;i++)field.runes[i]=new Rune(1);
            Require(field.Matches().All(m=>m.cells.All(c=>!field.Rock(c))),"normal match inside stone");
            field.runes[0].star=true;
            Require(field.Matches(0,1).Single().cells.All(c=>!field.Rock(c)),"star inside stone");
            battle.pinUses=1;
            Require(!battle.TryPinRune(8).GetAwaiter().GetResult() && battle.pinUses==1,"pin on stone");
            RuneMatch Line(params int[] cells)
            {
                var m=new RuneMatch{color=1,origin=cells[0],horizontal=true};m.cells.AddRange(cells);return m;
            }
            var prizes=new Dictionary<int,Rune>();
            quarry.Resolve(new List<RuneMatch>{Line(15,16,17)},prizes);
            Require(field.Rock(8),"diagonal contact");
            quarry.Resolve(new List<RuneMatch>{Line(1,2,3)},prizes);
            Require(!field.Rock(8) && field.CanSwap(7,8),"opened socket");
            battle.NextRoom();
            // Room two has a single seam with two layers. Strike the open row below it.
            int seam=Enumerable.Range(0,RuneBoard.Count).Single(c=>quarry.Rocks[c]==2);
            int below=seam-RuneBoard.Width;
            var nextToStone=Line(below-1,below,below+1);
            Require(nextToStone.cells.All(i=>i>=0 && i/RuneBoard.Width==below/RuneBoard.Width && !field.Rock(i)),"free approach");
            quarry.Resolve(new List<RuneMatch>{nextToStone,nextToStone},prizes);
            Require(quarry.Rocks[seam]==1 && !field.CanSwap(seam,below),"one layer per wave");
            quarry.Resolve(new List<RuneMatch>{nextToStone},prizes);
            Require(quarry.Rocks[seam]==0 && field.CanSwap(seam,below),"second layer opens cell");
            Debug.Log("PASS quarry: 180 openings, stationary gravity, both swap directions, wildcard, adjacent chips and reopening");
        }

        static void Require(bool ok,string check)
        {
            if(!ok)throw new InvalidOperationException("Quarry regression: "+check);
        }
    }
}
#endif
