using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        float statusClock;

        Vector3 CueGround(int cell)
        {
            var foe=Battle.foes.Find(f=>f.Covers(cell%BellBattle.Columns,cell/BellBattle.Columns));
            return foe!=null && actors.TryGetValue(foe,out var actor) ? actor.root.position : CellPoint(cell);
        }

        static bool OnTile(BattleCue cue) => cue is BattleCue.Trap or BattleCue.TrapSprung or BattleCue.FireFloor or BattleCue.Mirror;

        // Draws a pet skill, equipment passive or status. The task ends when a strike makes contact.
        internal async Task PlayCue(BattleCue cue,int look,int[] cells,CancellationToken token)
        {
            while(game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
            float tile=CellWidth;
            var lift=lens.transform.up*(tile*.3f);
            float wait=ClassicVfx.ContactTime(cue);
            var art=Vfx.Spells.Art;
            if(cue==BattleCue.Toll)
            {
                var middle=(CellPoint(BellBattle.Columns*3+2)+CellPoint(BellBattle.Columns*3+3))*.5f;
                Vfx.Spells.Cue(cue,middle,middle,tile);
                GameSfx.Play("Bosses/barrow_bell", .9f, priority: 58);
            }
            else if(cue==BattleCue.Heal || cue==BattleCue.Ward || cue==BattleCue.Buff)
            {
                var gate=AugmentGate(tile);
                // A light spell can grant a shield and heal or bless on the very same hit.
                // Leave the middle clear for the shot and show each gain on its own side of the gate.
                if(look==0 && art!=null){
                    float side=cue==BattleCue.Ward?-1:1;
                    gate+=lens.transform.right*(side*.69f*tile)-lens.transform.up*(.27f*tile);
                    tile*=.61f;
                }
                Vfx.Spells.Cue(cue,gate,gate,tile,false,look);
            }
            else if(cue==BattleCue.Arc)
            {
                if(cells.Length<2)return;
                Vfx.Spells.Cue(cue,CueGround(cells[0]),CueGround(cells[1]),tile,false,look);
            }
            else if(cue==BattleCue.EmberScatter)
            {
                // Land on the tile itself, even when it is beneath part of a large monster.
                if(cells.Length<2)return;
                var origin=CellPoint(cells[0]);
                for(int i=1;i<cells.Length;i++)
                    Vfx.Spells.Cue(cue,origin,CellPoint(cells[i]),tile);
            }
            else if(art!=null && cue==BattleCue.Spread)
            {
                // 번지는 불: from the one that is burning to every other. They catch as it reaches the last of them.
                if(cells.Length<2)return;
                wait=art.SpreadFire(CueGround(cells[0]),Grounds(cells,1),tile);
            }
            else if(art!=null && cue==BattleCue.Storm)
            {
                // 썬더스톰 strikes again. The cloud stays through its last stroke.
                if(cells.Length==0)return;
                stormHold=ClassicVfx.StormTime+.6f;
                art.StormStrike(StormPoint(),Grounds(cells,0),tile);
                wait=ClassicVfx.StormTime;
            }
            else if(art!=null && cue==BattleCue.Bloom)
            {
                // 기생 씨앗 opens on its host and tears at the ones beside it.
                if(cells.Length==0)return;
                art.BloomBurst(CueGround(cells[0]),Grounds(cells,1),tile);
                wait=ClassicVfx.BloomTime;
            }
            else
            {
                if(cells.Length==0)return;
                foreach(int cell in cells)
                {
                    if(cell<0 || cell>=groundCells.Length)continue;
                    Vfx.Spells.Cue(cue,GatePoint(cell%BellBattle.Columns)+lift,OnTile(cue)?CellPoint(cell):CueGround(cell),tile,false,look);
                }
                // The rules move whoever is pushed as soon as this returns, between volleys: show it at once.
                if(cue==BattleCue.Push)StartCoroutine(SettleAfterPush());
            }
            for(float age=0;age<wait;)
            {
                await Awaitable.NextFrameAsync(token);
                if(!game.hud.IsPaused)age+=Time.deltaTime;
            }
        }

        Vector3[] Grounds(int[] cells,int from)
        {
            var grounds=new Vector3[Mathf.Max(0,cells.Length-from)];
            for(int i=0;i<grounds.Length;i++)grounds[i]=CueGround(cells[from+i]);
            return grounds;
        }

        IEnumerator SettleAfterPush()
        {
            yield return null;
            yield return null;
            if(Battle==null)yield break;
            var standing=new List<Actor>();
            foreach(var actor in actors.Values)if(actor.travel>=1 && !actor.breaching)standing.Add(actor);
            RefreshActors();
            // A shove is quicker than a step.
            foreach(var actor in standing)if(actor.travel==0)actor.duration=.24f;
        }

        // Lasting states stay readable between turns: burning tiles, traps, mirrors and afflicted monsters.
        void DrawLastingStates()
        {
            if(Battle==null || game.hud.IsPaused)return;
            statusClock-=Time.deltaTime;
            if(statusClock>0)return;
            statusClock=1.25f;
            float tile=CellWidth;
            for(int cell=0;cell<groundCells.Length;cell++)
            {
                var at=CellPoint(cell);
                if(Battle.fire[cell]>0 && !Vfx.Spells.Drawn)Vfx.Spells.Cue(BattleCue.FireFloor,at,at,tile,true,Battle.bottleFire[cell]?BellBattle.BottleLook:0);
                if(Battle.traps[cell]>0)Vfx.Spells.Cue(BattleCue.Trap,at,at,tile,true);
                if(Battle.mirrors[cell]>0)Vfx.Spells.Cue(BattleCue.Mirror,at,at,tile,true);
            }
            foreach(var pair in actors)
            {
                var foe=pair.Key;
                if(foe.hp<=0 || pair.Value.travel<1)continue;
                var at=pair.Value.root.position;
                if(foe.burn>0 && !Vfx.Spells.Drawn)Vfx.Spells.Cue(BattleCue.Burn,at,at,tile,true,foe.bottleBurn?BellBattle.BottleLook:0);
                if(foe.poison>0)Vfx.Spells.Cue(BattleCue.Poison,at,at,tile,true);
                if(foe.petMark>0)Vfx.Spells.Cue(BattleCue.Mark,at,at,tile,true);
                if(foe.rooted || foe.slowTurn==Battle.turn)Vfx.Spells.Cue(BattleCue.Slow,at,at,tile,true);
                if(foe.seed>0)Vfx.Spells.Cue(BattleCue.Seed,at,at,tile,true);
            }
        }

        // ---- what stands on the field for as long as it lasts, drawn frame by frame ----
        // The ice round each frozen monster: how long it has been shut, and where it was last drawn.
        readonly Dictionary<Foe,(float age,Vector3 at,float size)> iced=new Dictionary<Foe,(float age,Vector3 at,float size)>();
        readonly List<Foe> thawed=new List<Foe>();
        // A thunderstorm: how long its cloud has hung there, how long it has been leaving, and how long to keep it whatever the rules say.
        float stormAge,stormEnd,stormHold;
        const float StormFade=.35f;

        // Where a thunderstorm hangs: over the far end of the field.
        Vector3 StormPoint()
        {
            int row=BellBattle.BackRow*BellBattle.Columns;
            return (CellPoint(row+BellBattle.Columns/2-1)+CellPoint(row+BellBattle.Columns/2))*.5f;
        }

        void ClearStandingStates()
        {
            iced.Clear();
            stormAge=stormEnd=stormHold=0;
        }

        void DrawStandingStates()
        {
            if(Battle==null || !vfx || game.hud.IsPaused || Time.deltaTime<=0)return;
            var art=vfx.Spells.Art;
            if(art==null)return;
            float dt=Time.deltaTime,tile=CellWidth;
            for(int i=0;i<Battle.fire.Length;i++)
                if(Battle.fire[i]>0)art.BurningTile(CellPoint(i),tile,i,Battle.bottleFire[i]);
            // 얼음 감옥: the block stands round it until it is let go, or falls.
            foreach(var pair in actors)
            {
                var foe=pair.Key;
                if(foe.hp<=0)continue;
                if(foe.burn>0){
                    var actor=pair.Value;
                    art.BurningFoe(actor.root.position,tile*foe.size,actor.ink.bounds,actor.phase,foe.bottleBurn);
                }
                if(foe.frozen<=0)continue;
                iced.TryGetValue(foe,out var held);
                var feet=pair.Value.root.position;
                float size=tile*(foe.size>1?foe.size*.9f:1);
                art.Frozen(feet,size,held.age);
                iced[foe]=(held.age+dt,feet,size);
            }
            foreach(var pair in iced)
                if(pair.Key.frozen<=0 || pair.Key.hp<=0 || !actors.ContainsKey(pair.Key))thawed.Add(pair.Key);
            foreach(var foe in thawed)
            {
                var held=iced[foe];
                iced.Remove(foe);
                art.Thaw(held.at,held.size);
            }
            thawed.Clear();
            // 썬더스톰: the cloud gathers with the cast, hangs there while the storm lasts, and thins away.
            stormHold=Mathf.Max(0,stormHold-dt);
            if(Battle.Storm>0 || stormHold>0)
            {
                stormAge+=dt;stormEnd=0;
                art.StormCloud(StormPoint(),tile,stormAge,1);
            }
            else if(stormAge>0)
            {
                stormEnd+=dt;
                if(stormEnd>=StormFade)stormAge=stormEnd=0;
                else art.StormCloud(StormPoint(),tile,stormAge,1-stormEnd/StormFade);
            }
        }
    }
}
