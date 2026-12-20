using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    // Printed and inlaid markings live on the stationary tray. They never move
    // with a falling rune. At the ferry this surface also receives hub gestures.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorkshopBoardView : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        SevenBellsGame game;
        VertexHelper ink;
        int selectedHub=-1, pointer, version=-1, hintedHub=-1;
        int touchedIce=-1;
        float iceTouchTime;
        const float IceGlintDuration=.32f;
        float pitch;
        static readonly Color32 Dark=new(52,49,53,255), Brass=new(222,171,81,255),
            Ivory=new(255,231,179,255), Leaf=new(91,164,92,255), Mint=new(157,226,203,255),
            Water=new(62,190,202,255), Petal=new(255,195,122,255), Rope=new(161,103,67,255);
        internal static WorkshopBoardView Create(SevenBellsGame owner)
        {
            var root=UiKit.Rect("WorkshopMechanism",owner.tiles[0].rectTransform.parent);
            UiKit.Fill(root);
            var view=root.gameObject.AddComponent<WorkshopBoardView>();view.game=owner;
            view.raycastTarget=owner.Battle.Dungeon==WorkshopDungeon.Ferry;
            return view;
        }
        internal void Refresh()=>SetVerticesDirty();
        internal void HighlightIce(int cell)
        {
            touchedIce=cell;iceTouchTime=Time.time;Refresh();
        }
        Vector2 Cell(int i)=>rectTransform.InverseTransformPoint(game.tiles[i].rectTransform.position);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!game || game.Battle?.Workshop==null)return;
            var puzzle=game.Battle.Workshop;
            pitch=(Cell(1)-Cell(0)).magnitude;
            if(pitch<=0)return;
            ink=vh;
            switch(puzzle.Route.Mode)
            {
                case WorkshopDungeon.Lockyard:
                    for(int i=0;i<RuneBoard.Count;i++)
                    {
                        int seam=puzzle.Seam(i);
                        if(seam==0)continue;
                        Vector2 axis=seam==1?Vector2.right:Vector2.up;
                        Vector2 edge=Vector2.Perpendicular(axis)*pitch*.105f;
                        for(int side=-1;side<=1;side+=2)
                        {
                            var middle=Cell(i)+axis*(side*.32f*pitch);
                            Line(middle-edge,middle+edge,.074f,Dark);
                            Line(middle-edge,middle+edge,.040f,Brass);
                        }
                    }
                    break;
                case WorkshopDungeon.Glasshouse:
                    var next=puzzle.NextBulb;
                    if(next!=null){FrostTrace(next.A);FrostTrace(next.B);}
                    foreach(var bulb in puzzle.Bulbs)
                    {
                        Vector2 middle=(Cell(bulb.A)+Cell(bulb.B))*.5f;
                        if(puzzle.Frost[bulb.A]+puzzle.Frost[bulb.B]==0)Flower(middle,.13f);
                        else Bulb(middle);
                        Ice(bulb.A,puzzle.Frost[bulb.A]);Ice(bulb.B,puzzle.Frost[bulb.B]);
                    }
                    break;
                case WorkshopDungeon.Garden:
                    for(int i=0;i<RuneBoard.Count;i++)
                    {
                        if(puzzle.Water[i])Canal(i,puzzle);
                        if(puzzle.Beds[i])Flower(Cell(i)+new Vector2(.29f,.29f)*pitch,.17f,puzzle.Water[i]);
                    }
                    break;
                case WorkshopDungeon.Ferry:
                    if(puzzle.SailChannel>=0)
                    {
                        int col=puzzle.SailChannel*2;
                        for(int y=0;y<RuneBoard.Height;y++)
                        {
                            var a=Cell(y*RuneBoard.Width+col);
                            var b=Cell(y*RuneBoard.Width+col+1);
                            Line(a+new Vector2(-.46f,-.40f)*pitch,a+new Vector2(-.46f,.40f)*pitch,.045f,Mint);
                            Line(b+new Vector2(.46f,-.40f)*pitch,b+new Vector2(.46f,.40f)*pitch,.045f,Mint);
                        }
                    }
                    for(int i=0;i<RuneBoard.Count;i++)if(RuneBoard.RotorFits(i))WindHub(i);
                    break;
            }
            ink=null;
        }
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 color)
        {
            int v=ink.currentVertCount;
            ink.AddVert(a,color,Vector2.zero);ink.AddVert(b,color,Vector2.zero);
            ink.AddVert(c,color,Vector2.zero);ink.AddVert(d,color,Vector2.zero);
            ink.AddTriangle(v,v+1,v+2);ink.AddTriangle(v,v+2,v+3);
        }
        void Line(Vector2 a,Vector2 b,float width,Color32 color)
        {
            Vector2 n=Vector2.Perpendicular(b-a).normalized*(width*pitch*.5f);
            Quad(a+n,b+n,b-n,a-n,color);
        }
        void Disc(Vector2 c,float x,float y,Color32 color,int sides=12)
        {
            int v=ink.currentVertCount;ink.AddVert(c,color,Vector2.zero);
            for(int i=0;i<sides;i++)
            {
                float a=2*Mathf.PI*i/sides;
                ink.AddVert(c+pitch*new Vector2(x*Mathf.Cos(a),y*Mathf.Sin(a)),color,Vector2.zero);
            }
            for(int i=0;i<sides;i++)ink.AddTriangle(v,v+1+i,v+1+(i+1)%sides);
        }
        void Ice(int i,int layers)
        {
            if(layers==0)return;
            Vector2 c=Cell(i);
            Vector2 At(float x,float y)=>c+pitch*new Vector2(x,y);
            Vector2[] rim={At(-.47f,-.34f),At(-.35f,-.46f),At(.37f,-.46f),At(.47f,-.33f),
                At(.47f,.35f),At(.34f,.46f),At(-.37f,.46f),At(-.47f,.35f)};
            float flash=i==touchedIce?Mathf.Clamp01(1-(Time.time-iceTouchTime)/IceGlintDuration):0;
            Color32 face=new(114,202,227,(byte)((layers==2?110:64)+flash*35));
            float inset=layers==2?.79f:.88f;
            int center=ink.currentVertCount;
            ink.AddVert(c,face,Vector2.zero);
            foreach(var corner in rim)ink.AddVert(Vector2.Lerp(c,corner,inset),face,Vector2.zero);
            for(int j=0;j<8;j++)
            {
                var a=rim[j];var b=rim[(j+1)%8];
                var innerA=Vector2.Lerp(c,a,inset);var innerB=Vector2.Lerp(c,b,inset);
                Color32 edge=j>=4?new Color32(191,242,249,217):new Color32(71,149,185,220);
                ink.AddTriangle(center,center+1+j,center+1+(j+1)%8);
                Quad(a,b,innerB,innerA,Color.Lerp(edge,Color.white,flash));
            }
            var frost=new Color32(223,249,255,241);
            Line(At(-.35f,.405f),At(-.04f,.405f),.026f,frost);
            if(layers==1)
            {
                Line(At(-.43f,.30f),At(-.25f,.16f),.033f,frost);
                Line(At(-.25f,.16f),At(-.11f,.22f),.021f,frost);
                Line(At(-.25f,.16f),At(-.17f,.05f),.019f,frost);
                Line(At(.44f,-.23f),At(.26f,-.32f),.028f,frost);
            }
            else
            {
                Line(At(-.29f,-.36f),At(.28f,-.36f),.035f,frost);
                Line(At(.36f,-.25f),At(.36f,.22f),.019f,frost);
            }
        }
        void FrostTrace(int cell)
        {
            var center=Cell(cell);
            var trace=new Color32(207,245,251,225);
            for(int side=-1;side<=1;side+=2)
            {
                var corner=center+new Vector2(side*.40f,-side*.40f)*pitch;
                Line(corner,corner+Vector2.left*(side*.22f*pitch),.039f,trace);
                Line(corner,corner+Vector2.up*(side*.22f*pitch),.039f,trace);
            }
        }
        void Bulb(Vector2 c)
        {
            Vector2 At(float x,float y)=>c+pitch*new Vector2(x,y);
            Disc(c,.137f,.125f,Rope);
            Disc(At(-.008f,.01f),.115f,.10f,Petal);
            Line(At(-.058f,-.034f),At(-.073f,.047f),.018f,Ivory);
            Quad(At(-.016f,.083f),At(-.091f,.201f),At(-.021f,.167f),At(.006f,.091f),Leaf);
            Quad(At(0,.085f),At(.025f,.186f),At(.107f,.223f),At(.050f,.106f),Mint);
            Line(At(-.032f,-.096f),At(-.051f,-.148f),.019f,Ivory);
            Line(At(.027f,-.099f),At(.047f,-.143f),.018f,Ivory);
        }
        void Flower(Vector2 c,float r,bool open=true)
        {
            if(!open)
            {
                Vector2 At(float x,float y)=>c+pitch*r*new Vector2(x,y);
                Disc(At(0,-.71f),.66f*r,.25f*r,Rope);
                Line(At(-.08f,-.68f),At(.03f,.51f),.036f,Leaf);
                Line(At(.03f,.51f),At(.46f,.39f),.034f,Leaf);
                Quad(At(-.03f,-.35f),At(-.74f,-.03f),At(-.72f,.21f),At(-.03f,-.10f),Mint);
                Disc(At(.47f,.27f),.43f*r,.53f*r,Petal);
                Disc(At(.34f,.39f),.19f*r,.35f*r,Ivory);
                return;
            }
            Disc(c,.90f*r,.90f*r,Dark);
            for(int j=0;j<5;j++)
            {
                float a=2*Mathf.PI*j/5;
                Disc(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*pitch*r*.59f,r*.48f,r*.45f,Ivory);
            }
            Disc(c,r*.35f,r*.35f,Brass);
        }
        void Canal(int cell,WorkshopBoard puzzle)
        {
            Vector2 c=Cell(cell);
            Vector2 At(float x,float y)=>c+pitch*new Vector2(x,y);
            Quad(At(-.48f,-.48f),At(.48f,-.48f),At(.48f,.48f),At(-.48f,.48f),new Color32(32,181,180,54));
            Vector2[] rim={At(-.43f,-.43f),At(.43f,-.43f),At(.43f,.43f),At(-.43f,.43f)};
            int[] near={cell-RuneBoard.Width,cell+1,cell+RuneBoard.Width,cell-1};
            for(int j=0;j<4;j++)
                if(!RuneBoard.Adjacent(cell,near[j]) || !puzzle.Water[near[j]])Line(rim[j],rim[(j+1)%4],.043f,Water);
            Line(At(-.35f,-.30f),At(-.18f,-.30f),.023f,Mint);
        }
        void WindHub(int i)
        {
            Vector2 c=(Cell(i)+Cell(i+RuneBoard.Width+1))*.5f;
            bool chosen=i==selectedHub;
            if(chosen)
            {
                var corner=c-Vector2.one*pitch*.96f;
                var ex=Vector2.right*pitch*1.92f;var ey=Vector2.up*pitch*1.92f;
                Line(corner,corner+ex,.045f,Ivory);Line(corner+ex,corner+ex+ey,.045f,Ivory);
                Line(corner+ex+ey,corner+ey,.045f,Ivory);Line(corner+ey,corner,.045f,Ivory);
            }
            var puzzle=game.Battle.Workshop;
            bool active=puzzle.MarkedHubs && puzzle.HubInChannel(i);
            bool hint=hintedHub==i && selectedHub<0;
            if(hint)Disc(c,.217f,.217f,Dark,20);
            float radius=(chosen || hint) ? .19f : active ? .158f : .126f;
            for(int j=0;j<4;j++)
            {
                Vector2 u=new Vector2(Mathf.Cos(j*Mathf.PI/2),Mathf.Sin(j*Mathf.PI/2))*radius*pitch;
                Vector2 v=Vector2.Perpendicular(u);
                var blade=active?(j%2==0?Mint:Brass):(j%2==0?Ivory:Rope);
                Quad(c,c+u*.47f-v*.16f,c+u+v*.37f,c+v*.52f,blade);
            }
            Disc(c,.034f,.034f,Brass,8);
        }

        public override bool Raycast(Vector2 pos,Camera cam)=>game && game.ReadyForMove && base.Raycast(pos,cam);
        int Hub(PointerEventData e)
        {
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p))return -1;
            var origin=Cell(0);
            float x=(p.x-origin.x)/(Cell(1).x-origin.x), y=(p.y-origin.y)/(Cell(RuneBoard.Width).y-origin.y);
            if(x<-.5f || x>RuneBoard.Width-.5f || y<-.5f || y>RuneBoard.Height-.5f)return -1;
            return Mathf.Clamp(Mathf.FloorToInt(x),0,RuneBoard.Width-2)+
                RuneBoard.Width*Mathf.Clamp(Mathf.FloorToInt(y),0,RuneBoard.Height-2);
        }
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left || Hub(e)<0 || !game.BeginBoardGesture(e.pointerId))return;
            version=game.hud.InputVersion;pointer=e.pointerId;selectedHub=Hub(e);Refresh();
        }
        public void OnDrag(PointerEventData e)
        {
            if(version!=game.hud.InputVersion || pointer!=e.pointerId)return;
            selectedHub=Hub(e);Refresh();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(version!=game.hud.InputVersion || pointer!=e.pointerId)return;
            int target=Hub(e);
            version=selectedHub=-1;game.EndBoardGesture(pointer);Refresh();
            if(target>=0)game.TryTurnRotor(target);
        }
        void Update()
        {
            if(game && game.Battle?.Dungeon==WorkshopDungeon.Ferry && hintedHub!=game.SuggestedHub){
                hintedHub=game.SuggestedHub;
                Refresh();
            }
            if(touchedIce>=0)
            {
                if(Time.time-iceTouchTime>=IceGlintDuration)touchedIce=-1;
                Refresh();
            }
            if(version>=0 && game.hud.InputVersion!=version){version=selectedHub=-1;Refresh();}
        }
    }
}
