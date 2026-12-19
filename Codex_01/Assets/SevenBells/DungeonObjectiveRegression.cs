#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace SevenBells
{
    internal static class DungeonObjectiveRegression
    {
        [MenuItem("Seven Bells/검증/던전 목표와 수호자 방벽")]
        public static void Run()
        {
            var vault=FinalRoom(1);
            var coin=vault.VaultCoinCell;
            Check(coin/RuneBoard.Width==3 && vault.PuzzleObjectivePending,"raised coin");
            WoundGuardian(vault);
            int x=coin%RuneBoard.Width;
            vault.Resolve(new List<RuneMatch>{Match(x,x+RuneBoard.Width,x+2*RuneBoard.Width)}).GetAwaiter().GetResult();
            Check(vault.VaultBonus==BellBattle.CoinValue && vault.VaultCoinCell<0 && !vault.PuzzleObjectivePending,"vault payout and ward");
            Check(vault.FeaturedFoe.hp<=0,"last delivery did not release the held finishing blow");
            vault.EndTurn().GetAwaiter().GetResult();
            Check(vault.victory,"an extra move was required after delivery");
            var chute=FinalRoom(1);
            var first=chute.VaultCoinCell;
            var side=Match(0,6,12,18);
            var sideMatches=new List<RuneMatch>{side};
            var below=first-RuneBoard.Width;
            chute.board.runes[below]=new Rune(1){essence=true};
            Check(chute.VaultReleaseCell(sideMatches)<0,"chute consumed a special");
            chute.board.runes[below]=new Rune(1);
            Check(chute.VaultReleaseCell(sideMatches)==below,"long match missed chute");
            chute.Resolve(sideMatches).GetAwaiter().GetResult();
            Check(chute.VaultCoinCell==below,"chute did not lower coin");

            var trial=FinalRoom(2);
            WoundGuardian(trial);
            trial.StartTurn();
            var star=Match(0,1,2,3,4);
            star.wildcard=true;
            trial.Resolve(new List<RuneMatch>{star}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==0,"wildcard granted a mark");
            for(int i=0;i<2;i++)trial.Resolve(new List<RuneMatch>{Match(0,1,2,3)}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==1,"repeated cascades counted twice");
            trial.Resolve(new List<RuneMatch>{Match(0,1,2,3,4)}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==2 && trial.PuzzleObjectivePending,"larger cascade should add one");
            trial.StartTurn();
            trial.Resolve(new List<RuneMatch>{Match(0,1,2,3)}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==3 && !trial.PuzzleObjectivePending,"trial completion");

            var lamps=FinalRoom(WorkshopDungeon.Lampworks).Workshop;
            var trio=Match(0,1,2);trio.glass=true;
            for(int i=0;i<3;i++)Apply(lamps,trio);
            Check(lamps.Done==lamps.Goal && !lamps.Complete,"three small lamps bypassed the large lamp");
            var longLamp=Match(6,7,8,9);longLamp.glass=true;
            Apply(lamps,longLamp);
            Check(lamps.Complete,"four-bead lamp");

            var ferry=FinalRoom(WorkshopDungeon.Ferry).Workshop;
            for(int i=0;i<ferry.Goal;i++)
            {
                int channel=ferry.SailChannel;
                var miss=Vertical(((channel+1)%3)*2);miss.fromRotor=true;
                var hit=Vertical(channel*2);
                Apply(ferry,miss);Apply(ferry,hit);
                Check(ferry.Done==i,"inactive channel or cascade filled a sail");
                hit.fromRotor=true;Apply(ferry,hit);
            }
            Check(ferry.Complete && ferry.SailChannel<0,"last ferry channel");

            var tower=FinalRoom(Belfry.Mode);
            WoundGuardian(tower);
            tower.FeaturedFoe.y=0;
            foreach(var escort in tower.foes.Where(f=>f!=tower.FeaturedFoe))escort.y=0;
            tower.StartTurn();
            var row=Match(18,19,20,21,22,23);
            tower.LocateSealHits(new List<RuneMatch>{row});
            tower.Resolve(new List<RuneMatch>{row}).GetAwaiter().GetResult();
            Check(tower.Tolls>0 && !tower.PuzzleObjectivePending,"first toll should release the guardian");
            CheckAdvancedObjectives();
            UnityEngine.Debug.Log("PASS coin delivery, trial ink, merge size, rotating channels and resonant seals");
        }

        static void CheckAdvancedObjectives()
        {
            var trial=new BellBattle(0,913,dungeon:2,dungeonStage:8);
            trial.NextRoom();trial.NextRoom();trial.StartTurn();
            var four=Match(0,1,2,3);
            four.color=(trial.TrialInk+1)%5;
            trial.Resolve(new List<RuneMatch>{four}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==1,"off-colour four");
            four.color=trial.TrialInk;
            trial.Resolve(new List<RuneMatch>{four}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==2,"ink difference within a single turn");
            trial.Resolve(new List<RuneMatch>{four}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==2,"repeat cascade counted twice");

            var glass=new BellBattle(0,913,dungeon:WorkshopDungeon.Lampworks,dungeonStage:6);
            glass.NextRoom();
            var beads=Match(0,1,2,3);beads.glass=true;
            Check(glass.Workshop.NeedsLargeLamp,"large lamp should be required in second room");
            Apply(glass.Workshop,beads);
            Check(!glass.Workshop.NeedsLargeLamp && glass.Workshop.Done==2,"large lamp in second room paid incorrectly");

            var tower=new BellBattle(0,913,dungeon:Belfry.Mode,dungeonStage:16);
            tower.foes.Clear();
            for(int x=0;x<BellBattle.Columns;x++)tower.foes.Add(new Foe{x=x,y=2,hp=10000,maxHp=10000});
            int channel=tower.ResonantChannel;
            var sweep=new List<RuneMatch>{Match(18,19,20,21,22,23)};
            tower.LocateSealHits(sweep);
            tower.Resolve(sweep).GetAwaiter().GetResult();
            Check(tower.SealsBroken==6 && tower.Bells==1 && tower.Tolls==1,"two resonant seals should contribute four charges");
            Check(tower.ResonantChannel==(channel+1)%3,"resonant lane failed to rotate");
            CheckRoomInteractions();
        }

        static void CheckRoomInteractions()
        {
            var quarry=new BellBattle(0,231,dungeon:WorkshopDungeon.Lockyard,dungeonStage:4).Workshop;
            int rock=8;
            Check(quarry.Seam(rock)==RuneBoard.Width,"C2 vertical seam");
            Apply(quarry,Match(9,10,11));
            Check(quarry.Rocks[rock]==2,"wrong face chipped the outer layer");
            Apply(quarry,Match(0,1,2));
            Check(quarry.Rocks[rock]==1 && quarry.Seam(rock)==0,"marked face did not expose the inside");
            Apply(quarry,Match(9,10,11));
            Check(quarry.Rocks[rock]==0,"exposed rock did not break from the side");

            var ice=new BellBattle(0,231,dungeon:WorkshopDungeon.Glasshouse).Workshop;
            Array.Clear(ice.Frost,0,ice.Frost.Length);
            ice.Frost[7]=1;ice.Frost[8]=2;
            Apply(ice,Match(0,1,2));
            Check(ice.Frost[7]==0 && ice.Frost[8]==2,"neighbor triple melted the wrong layers");
            Apply(ice,Match(0,1,2,3));
            Check(ice.Frost[8]==1,"neighbor four should crack just one layer");

            var garden=new BellBattle(0,231,dungeon:WorkshopDungeon.Garden).Workshop;
            Array.Clear(garden.Water,0,garden.Water.Length);garden.Water[0]=true;
            Apply(garden,Match(1,2,3));
            Check(garden.Water[1] && !garden.Water[2] && !garden.Water[3],"dry line flooded past water contact");
            Apply(garden,Match(1,2,3));
            Check(garden.Water[2] && garden.Water[3],"line crossing water failed to irrigate");

            var ferry=new BellBattle(0,231,dungeon:WorkshopDungeon.Ferry,dungeonStage:9).Workshop;
            int left=2*ferry.SailChannel;
            var rotor=Vertical(left);rotor.fromRotor=true;
            rotor.rotorAnchor=(left+2)%RuneBoard.Width;Apply(ferry,rotor);
            Check(ferry.Done==0,"a distant rotor filled the marked sail");
            rotor.rotorAnchor=left;Apply(ferry,rotor);
            Check(ferry.Done==1,"a centered rotor did not fill the sail");

            var trial=new BellBattle(0,231,dungeon:2,dungeonStage:8);
            trial.NextRoom();trial.NextRoom();
            var triplet=Match(0,1,2);triplet.color=trial.TrialInk;
            trial.StartTurn();trial.Resolve(new List<RuneMatch>{triplet}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==0 && trial.NeedsInk,"unearned colour stamped a blank page");
            var four=Match(0,1,2,3);four.color=(trial.TrialInk+1)%5;
            trial.Resolve(new List<RuneMatch>{four}).GetAwaiter().GetResult();
            Check(trial.TrialMarks==1 && trial.NeedsInk,"wrong ink stamped the page");
            triplet.wildcard=true;trial.Resolve(new List<RuneMatch>{triplet}).GetAwaiter().GetResult();
            Check(trial.NeedsInk,"wildcard stamped the page");
            triplet.wildcard=false;trial.Resolve(new List<RuneMatch>{triplet}).GetAwaiter().GetResult();
            Check(!trial.NeedsInk,"earned page did not take matching ink");

            var kiln=FinalRoom(WorkshopDungeon.Lampworks);
            var lamp=Match(0,1,2,3);lamp.glass=true;
            kiln.Resolve(new List<RuneMatch>{lamp}).GetAwaiter().GetResult();
            Check(kiln.shield>0 && kiln.FeaturedFoe.rooted,"large lamp did not protect the gate and delay the guardian");

            var tower=new BellBattle(0,231,dungeon:Belfry.Mode,dungeonStage:1);
            while(!tower.FinalRound)
            {
                Check(tower.SealGoal>0 && tower.RoomSeals==0 && tower.PuzzleObjectivePending,"room did not require fresh seals");
                tower.foes.Clear();
                for(int lane=0;lane<BellBattle.Columns;lane++)tower.foes.Add(new Foe{x=lane,y=2,hp=10000,maxHp=10000});
                var sweep=new List<RuneMatch>{Match(18,19,20,21,22,23)};
                tower.LocateSealHits(sweep);tower.Resolve(sweep).GetAwaiter().GetResult();
                tower.NextRoom();
            }
            Check(tower.Tolls>=tower.TollGoal && tower.WardTolls<tower.TollGoal && tower.PuzzleObjectivePending,"previous tolls bypassed the guardian");
        }

        static BellBattle FinalRoom(int dungeon)
        {
            var battle=new BellBattle(0,913,dungeon:dungeon);
            while(!battle.FinalRound)battle.NextRoom();
            return battle;
        }
        static void WoundGuardian(BellBattle battle)
        {
            var boss=battle.FeaturedFoe;boss.hp=1;boss.armor=0;
            battle.SpellContact(boss,Match(0,1,2)).GetAwaiter().GetResult();
            Check(boss.hp==1 && battle.foes.Contains(boss) && battle.PuzzleObjectivePending,"premature guardian defeat");
        }
        static RuneMatch Vertical(int x)=>Match(x,x+RuneBoard.Width,x+2*RuneBoard.Width);
        static RuneMatch Match(params int[] cells)
        {
            var match=new RuneMatch{color=1,origin=cells[0]};
            match.cells.AddRange(cells);
            return match;
        }
        static void Apply(WorkshopBoard workshop,RuneMatch match)=>
            workshop.Resolve(new List<RuneMatch>{match},new Dictionary<int,Rune>());
        static void Check(bool result,string message)
        {
            if(!result)throw new InvalidOperationException("Dungeon objective regression: "+message);
        }
    }
}
#endif
