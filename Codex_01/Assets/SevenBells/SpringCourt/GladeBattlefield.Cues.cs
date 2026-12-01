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

        static bool OnTile(BattleCue cue) => cue==BattleCue.Trap || cue==BattleCue.FireFloor || cue==BattleCue.Mirror;

        // Draws a pet skill, equipment passive or status. The task ends when a strike makes contact.
        internal async Task PlayCue(BattleCue cue,int look,int[] cells,CancellationToken token)
        {
            while(game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
            float tile=CellWidth;
            var lift=lens.transform.up*(tile*.3f);
            if(cue==BattleCue.Toll)
            {
                var middle=(CellPoint(BellBattle.Columns*3+2)+CellPoint(BellBattle.Columns*3+3))*.5f;
                Vfx.Spells.Cue(cue,middle,middle,tile);
                GameSfx.Play("Bosses/barrow_bell", .9f, priority: 58);
            }
            else if(cue==BattleCue.Heal || cue==BattleCue.Ward || cue==BattleCue.Buff)
            {
                var gate=AugmentGate(tile);
                Vfx.Spells.Cue(cue,gate,gate,tile,false,look);
            }
            else if(cue==BattleCue.Arc)
            {
                if(cells.Length<2)return;
                Vfx.Spells.Cue(cue,CueGround(cells[0]),CueGround(cells[1]),tile,false,look);
            }
            else
            {
                if(cells.Length==0)return;
                foreach(int cell in cells)
                {
                    if(cell<0 || cell>=groundCells.Length)continue;
                    Vfx.Spells.Cue(cue,GatePoint(cell%BellBattle.Columns)+lift,OnTile(cue)?CellPoint(cell):CueGround(cell),tile,false,look);
                }
            }
            float wait=ClassicVfx.ContactTime(cue);
            for(float age=0;age<wait;)
            {
                await Awaitable.NextFrameAsync(token);
                if(!game.hud.IsPaused)age+=Time.deltaTime;
            }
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
                if(Battle.fire[cell]>0)Vfx.Spells.Cue(BattleCue.FireFloor,at,at,tile,true);
                if(Battle.traps[cell]>0)Vfx.Spells.Cue(BattleCue.Trap,at,at,tile,true);
                if(Battle.mirrors[cell]>0)Vfx.Spells.Cue(BattleCue.Mirror,at,at,tile,true);
            }
            foreach(var pair in actors)
            {
                var foe=pair.Key;
                if(foe.hp<=0 || pair.Value.travel<1)continue;
                var at=pair.Value.root.position;
                if(foe.burn>0)Vfx.Spells.Cue(BattleCue.Burn,at,at,tile,true);
                if(foe.poison>0)Vfx.Spells.Cue(BattleCue.Poison,at,at,tile,true);
                if(foe.petMark>0)Vfx.Spells.Cue(BattleCue.Mark,at,at,tile,true);
                if(foe.rooted || foe.slowTurn==Battle.turn)Vfx.Spells.Cue(BattleCue.Slow,at,at,tile,true);
            }
        }
    }
}
