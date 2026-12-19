#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SevenBells
{
    internal static class EnemyPresenceRegression
    {
        [MenuItem("Seven Bells/검증/전투 중 몬스터 등장")]
        internal static void Run()
        {
            foreach(var route in WorkshopDungeon.Routes)
            {
                var battle=new BellBattle(0,217,dungeon:route.Mode);
                for(int room=1;room<=battle.RoundLimit;room++)
                {
                    if(room>1)battle.NextRoom();
                    CheckObjectiveGuards(battle);
                }
            }
            CheckRevive(WorkshopDungeon.Ferry,1);
            CheckRevive(2,2);
            CheckRevive(1,1);
            Debug.Log("PASS monster presence: 15 objective rooms, boss and gate breaches, reserves and revives");
        }

        static void Hit(BellBattle battle,Foe foe)
        {
            foe.hp=1;foe.armor=0;
            var match=new RuneMatch{color=0};
            match.cells.AddRange(new[]{0,1,2});
            battle.SpellContact(foe,match).GetAwaiter().GetResult();
        }

        static void DefeatWave(BellBattle battle)
        {
            battle.StartTurn();
            foreach(var foe in battle.foes.ToArray())Hit(battle,foe);
            battle.EndTurn().GetAwaiter().GetResult();
        }

        static void CheckObjectiveGuards(BellBattle battle)
        {
            if(battle.FinalRound)
            {
                var boss=battle.FeaturedFoe;
                DefeatWave(battle);
                Require(battle.foes.Contains(boss) && boss.hp==1 && !battle.cleared && battle.PuzzleObjectivePending,"guardian fell before puzzle completion");
                if(battle.Dungeon==WorkshopDungeon.Ferry)
                {
                    FillSails(battle);
                    DefeatWave(battle);
                    Require(battle.victory && !battle.foes.Contains(boss),"guardian survived completed sail route");
                }
                return;
            }
            int waves=1+battle.Remaining;
            for(int wave=0;wave<waves;wave++)DefeatWave(battle);
            var guard=battle.foes.Single();
            int entryRow=battle.room==1?4:2;
            Require(!battle.cleared && guard.y==entryRow && guard.kind<2 && guard.hp>0 &&
                battle.GemTarget(0)==guard && !battle.Workshop.Complete,"missing local reinforcement");
            int experience=battle.Experience,level=battle.Level,kills=battle.kills;
            DefeatWave(battle);
            var next=battle.foes.Single();
            Require(next!=guard && next.y==entryRow && battle.kills==kills+1 &&
                battle.Experience==experience && battle.Level==level,"replacement or XP");
            battle.StartTurn();battle.EndTurn().GetAwaiter().GetResult();
            Require(battle.foes.Count==1 && battle.foes[0]==next,"stacked reinforcements");
            if(battle.Dungeon!=WorkshopDungeon.Ferry)return;

            // Finish the rotor objective with the last reinforcement already at the gate.
            FillSails(battle);
            next.y=0;battle.hp=1;
            battle.StartTurn();battle.EndTurn().GetAwaiter().GetResult();
            Require(battle.hp==1 && battle.cleared && battle.victory==battle.FinalRound,"objective completion with a guard");
        }

        static void FillSails(BellBattle battle)
        {
            for(int i=0;i<battle.Workshop.Goal;i++)
            {
                int column=Math.Max(0,2*battle.Workshop.SailChannel);
                var match=new RuneMatch{fromRotor=true};
                match.cells.AddRange(new[]{column,column+RuneBoard.Width,column+2*RuneBoard.Width});
                battle.Workshop.Resolve(new List<RuneMatch>{match},new Dictionary<int,Rune>());
            }
        }

        static void CheckRevive(int dungeon,int room)
        {
            var battle=new BellBattle(0,614,dungeon:dungeon);
            while(battle.room<room)battle.NextRoom();
            int reserves=battle.Remaining;
            var last=battle.foes[0];
            battle.StartTurn();
            foreach(var foe in battle.foes.Where(f=>f!=last).ToArray())Hit(battle,foe);
            last.y=0;battle.hp=1;
            battle.EndTurn().GetAwaiter().GetResult();
            Require(battle.hp==0 && battle.foes.Count==0,"lethal final breach");
            battle.Revive();
            if(reserves>0 || battle.PuzzleObjectivePending)
                Require(!battle.cleared && battle.foes.Single().hp>0 && battle.Remaining==Math.Max(0,reserves-1),"empty revive");
            else Require(battle.cleared,"revive should advance a completed room");

            if(battle.Workshop==null)return;
            while(!battle.FinalRound)battle.NextRoom();
            var boss=battle.FeaturedFoe;
            battle.StartTurn();
            foreach(var foe in battle.foes.Where(f=>f!=boss).ToArray())Hit(battle,foe);
            boss.y=0;battle.hp=1;battle.shield=0;
            battle.EndTurn().GetAwaiter().GetResult();
            Require(battle.hp==0,"boss breach");
            battle.Revive();
            Require(boss.y>0 && boss.y+boss.size<=BellBattle.Rows && battle.foes.Contains(boss) &&
                !battle.cleared,"living boss missing after revive");
        }

        static void Require(bool valid,string message)
        {
            if(!valid)throw new InvalidOperationException("Monster presence: "+message);
        }
    }
}
#endif
