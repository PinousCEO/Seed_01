using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SevenBells
{
    public sealed partial class GladeBattlefield
    {
        sealed class AugmentCast
        {
            public int id, element, cell, detail, serial;
            public float age, contact, life, size;
            public Vector3 origin, target;
            public Vector3[] footprint=Array.Empty<Vector3>();
            public bool active;
        }

        AugmentInk augmentInk;
        readonly List<AugmentCast> augmentCasts=new();
        readonly List<Vector3> footprintBuffer=new(BellBattle.Rows*BellBattle.Columns);
        static readonly Vector3[] NoFootprint=Array.Empty<Vector3>();
        float CellWidth=>(CellPoint(1)-CellPoint(0)).magnitude;

        AugmentCast RentAugment(int id)
        {
            augmentInk??=new AugmentInk(transform,groundCells[0].gameObject.layer);
            AugmentCast cast=null;
            foreach(var candidate in augmentCasts)
                if(!candidate.active){cast=candidate;break;}
            if(cast==null){cast=new AugmentCast();augmentCasts.Add(cast);}
            cast.active=true;cast.serial++;cast.id=id;
            cast.size=CellWidth;cast.age=0;
            return cast;
        }

        Vector3 AugmentGate(float size)
        {
            int middle=BellBattle.Columns/2;
            var front=(CellPoint(middle-1)+CellPoint(middle))*.5f;
            var gate=(GatePoint(middle-1)+GatePoint(middle))*.5f;
            return Vector3.Lerp(front,gate,.43f)+lens.transform.up*(size*.30f);
        }

        void ClearStarterAugments()
        {
            foreach(var cast in augmentCasts)cast.active=false;
            augmentInk?.Hide();
        }

        void FillAugmentFootprint(AugmentCast cast,int[] cells)
        {
            footprintBuffer.Clear();
            if(cast.id==88)
            {
                foreach(var cell in cells)footprintBuffer.Add(SpellTarget(cell,cast.contact)+lens.transform.up*(cast.size*.25f));
            }
            else if(cast.id==17 || cast.id==22 || cast.id==24 || cast.id==54)
            {
                int x=cast.cell%BellBattle.Columns,y=cast.cell/BellBattle.Columns;
                int side=cast.id==54?Mathf.Max(1,cast.detail):1;
                for(int i=0;i<groundCells.Length;i++)
                {
                    int col=i%BellBattle.Columns,row=i/BellBattle.Columns;
                    int dx=Mathf.Abs(col-Mathf.Clamp(col,x,x+side-1));
                    int dy=Mathf.Abs(row-Mathf.Clamp(row,y,y+side-1));
                    bool reached=cast.id switch {17=>dy==0,22=>dx==0,24=>dx+dy<=cast.detail,_=>dx+dy<=1};
                    if(reached)footprintBuffer.Add(CellPoint(i)+Vector3.up*(cast.size*.075f));
                }
            }
            if(footprintBuffer.Count!=cast.footprint.Length)
                cast.footprint=footprintBuffer.Count==0?NoFootprint:new Vector3[footprintBuffer.Count];
            footprintBuffer.CopyTo(cast.footprint);
        }

        internal async Task PlayStarterAttack(int id,int element,int[] cells,int detail,CancellationToken token)
        {
            if(cells.Length==0)return;
            while(game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
            var cast=RentAugment(id);
            cast.cell=cells[0];cast.detail=detail;cast.element=element;
            cast.contact=id switch {0 or 36=>.31f,54=>.42f,73=>.37f,_=>.26f};
            cast.life=cast.contact+(id==65?.58f:.46f);
            bool ground=id==17 || id==22 || id==24 || id==54;
            cast.origin=GatePoint(cast.cell%BellBattle.Columns)+lens.transform.up*(cast.size*.30f);
            if(id==65)cast.origin=AugmentGate(cast.size);
            cast.target=ground?CellPoint(cast.cell)+Vector3.up*(cast.size*.14f)
                :SpellTarget(cast.cell,cast.contact)+lens.transform.up*(cast.size*.25f);
            if(id==54 && detail>1)
            {
                int opposite=cast.cell+(detail-1)*(BellBattle.Columns+1);
                cast.target+=(CellPoint(opposite)-CellPoint(cast.cell))*.5f;
            }
            FillAugmentFootprint(cast,cells);
            Vfx.Spells.Art?.Augment(id,element,cast.origin,cast.target,cast.footprint,detail,cast.contact,cast.size);
            int serial=cast.serial;
            while(cast.active && cast.serial==serial && (cast.age<cast.contact || game.hud.IsPaused))
                await Awaitable.NextFrameAsync(token);
        }

        internal void ConfirmStarterDrain(int cell)
        {
            AugmentCast newest=null;
            foreach(var cast in augmentCasts)
                if(cast.active && cast.id==65 && cast.cell==cell && (newest==null || cast.age<newest.age))
                    newest=cast;
            if(newest==null || newest.detail!=0)return;
            newest.detail=1;
            Vfx.Spells.Art?.Hearts(newest.target,newest.origin,newest.size);
        }

        void DrawStarterAugments()
        {
            if(augmentInk==null || game.hud.IsPaused || Time.deltaTime<=0)return;
            bool drawing=false;
            // Drawn art is laid out once, when the attack is cast; only its clock runs here.
            bool drawn=vfx && vfx.Spells.Drawn;
            foreach(var cast in augmentCasts)
            {
                if(!cast.active)continue;
                float next=cast.age+Time.deltaTime;
                // Even on a long frame keep one rendered frame at contact before applying damage.
                cast.age=cast.age<cast.contact ? Mathf.Min(cast.contact,next) : next;
                if(cast.age>cast.life){cast.active=false;continue;}
                if(drawn)continue;
                if(!drawing){augmentInk.Begin(lens);drawing=true;}
                StarterAugmentAttacks.Draw(augmentInk,cast.id,cast.element,cast.origin,cast.target,cast.footprint,
                    cast.detail,cast.age,cast.contact,cast.life,cast.size);
            }
            if(drawing)augmentInk.Flush();
            else augmentInk.Hide();
        }
    }
}
