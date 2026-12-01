using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // The draft uses flat inks on a single mesh per surface, including its shadow and selection seal.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AugmentCardFace : MaskableGraphic
    {
        public bool surround;
        internal enum Surface { Card, Note, Button }
        internal Surface surface;
        internal static readonly Color32 Ink = new Color32(36,49,63,255);
        internal static readonly Color32 BodyInk = new Color32(55,74,81,255);
        internal static readonly Color32 Honey = new Color32(255,205,91,255);
        static readonly Color32 Paper = new Color32(254,248,226,255);
        static readonly Color32 Tide = new Color32(53,165,162,255);
        static readonly Color32[] Washes = {
            new Color32(252,222,190,255),new Color32(205,231,245,255),
            new Color32(230,218,247,255),new Color32(210,234,194,255),
            new Color32(251,234,174,255),new Color32(239,219,230,255)
        };
        int school;
        bool picked, evolved;
        float pointer;

        public void SetSchool(int value, bool evolution)
        {
            school=Mathf.Clamp(value,0,Washes.Length-1);
            evolved=evolution; picked=false; SetVerticesDirty();
        }

        public void SetPicked(bool value)
        {
            if(picked==value)return;
            picked=value; SetVerticesDirty();
        }

        internal void PointAt(float x)
        {
            if(pointer==x)return;
            pointer=x; SetVerticesDirty();
        }

        static Rect Inset(Rect r,float n) => Rect.MinMaxRect(r.xMin+n,r.yMin+n,r.xMax-n,r.yMax-n);
        static Rect Centered(float x,float y,float w,float h) => new Rect(x-w*.5f,y-h*.5f,w,h);

        // All contours are computed in canvas points so their ink stays the same weight across the set.
        static void Round(VertexHelper mesh,Rect r,float radius,Color32 tint)
        {
            int start=mesh.currentVertCount;
            float rad=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);
            mesh.AddVert(r.center,tint,Vector2.zero);
            const int steps=7;
            for(int corner=0;corner<4;corner++)
            {
                float x=corner==0 || corner==3?r.xMax-rad:r.xMin+rad;
                float y=corner<2?r.yMax-rad:r.yMin+rad;
                for(int i=0;i<=steps;i++)
                {
                    float angle=(corner+(float)i/steps)*Mathf.PI*.5f;
                    mesh.AddVert(new Vector2(x+rad*Mathf.Cos(angle),y+rad*Mathf.Sin(angle)),tint,Vector2.zero);
                }
            }
            const int count=(steps+1)*4;
            for(int i=0;i<count;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%count);
        }

        static void Tri(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color32 tint)
        {
            int index=mesh.currentVertCount;
            mesh.AddVert(a,tint,Vector2.zero);mesh.AddVert(b,tint,Vector2.zero);mesh.AddVert(c,tint,Vector2.zero);
            mesh.AddTriangle(index,index+1,index+2);
        }

        static void Stroke(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color32 ink)
        {
            float radius=width*.5f;
            var direction=(b-a).normalized;
            var n=new Vector2(-direction.y,direction.x)*radius;
            Tri(mesh,a+n,b+n,b-n,ink);
            Tri(mesh,a+n,b-n,a-n,ink);
            Round(mesh,Centered(a.x,a.y,width,width),radius,ink);
            Round(mesh,Centered(b.x,b.y,width,width),radius,ink);
        }

        static void Plate(VertexHelper mesh,Rect r,float radius,float depth,Color32 shade,Color32 fill)
        {
            Round(mesh,r,radius,Ink);
            var inner=Inset(r,4);
            Round(mesh,inner,radius-4,shade);
            inner.yMin+=depth;
            Round(mesh,inner,radius-4,fill);
        }

        static void Tail(VertexHelper mesh,Rect bounds,float side,float inset,Color32 tint)
        {
            float edge=bounds.center.x+side*(bounds.width*.5f-inset);
            float y=bounds.center.y-8;
            var upper=new Vector2(edge,y+21-inset);
            var lower=new Vector2(edge+side*3,y-28+inset);
            var notch=new Vector2(edge-side*12,y-3);
            var innerUpper=new Vector2(edge-side*(60-inset),y+25-inset);
            var innerLower=new Vector2(innerUpper.x,y-27+inset);
            Tri(mesh,upper,innerUpper,notch,tint);
            Tri(mesh,innerUpper,innerLower,notch,tint);
            Tri(mesh,notch,innerLower,lower,tint);
        }

        static void Ribbon(VertexHelper mesh,Rect r)
        {
            var deepTeal=new Color32(39,111,123,255);
            Tail(mesh,r,1,0,Ink);Tail(mesh,r,-1,0,Ink);
            Tail(mesh,r,1,4,deepTeal);Tail(mesh,r,-1,4,deepTeal);
            r.xMin+=36;r.xMax-=36;
            Plate(mesh,r,27,6,deepTeal,Tide);
            // Two seam marks on each folded shoulder leave the lettering clear.
            float y=r.center.y+4;
            for(int side=-1;side<=1;side+=2)
            {
                float edge=r.center.x+side*(r.width*.5f-27);
                var stitch=new Color32(173,235,211,255);
                Stroke(mesh,new Vector2(edge-5,y+7),new Vector2(edge+1,y+14),3.2f,stitch);
                Stroke(mesh,new Vector2(edge+2,y+3),new Vector2(edge+7,y+9),3.2f,stitch);
            }
        }

        void DrawCard(VertexHelper mesh,Rect r)
        {
            var shade=picked?new Color32(214,147,61,255):new Color32(154,170,162,255);
            var edge=picked?Honey:new Color32(206,219,201,255);
            Plate(mesh,r,28,5,shade,edge);
            var inner=Inset(r,picked?9:6);
            inner.yMin+=4;
            Round(mesh,inner,21,Paper);
            var picture=Rect.MinMaxRect(inner.xMin+6,r.center.y-20,inner.xMax-6,inner.yMax-6);
            Color32 wash=picked?new Color32(255,225,156,255):Washes[school];
            Round(mesh,picture,18,wash);

            if(evolved)Round(mesh,Centered(r.center.x,inner.yMin+6,58,3),1.5f,Honey);
            if(!picked)return;
            var seal=Centered(r.xMax-19,r.yMax-18,35,35);
            Round(mesh,seal,18,Ink);
            Round(mesh,Inset(seal,3),15,Honey);
            var c=seal.center;
            Stroke(mesh,c+new Vector2(-7,0),c+new Vector2(-2,-5),4.5f,Ink);
            Stroke(mesh,c+new Vector2(-2,-5),c+new Vector2(7,6),4.5f,Ink);
        }

        void DrawNote(VertexHelper mesh,Rect r)
        {
            var fill=new Color32(42,83,89,255);
            var tip=new Vector2(Mathf.Clamp(pointer,r.xMin+34,r.xMax-34),r.yMax+10);
            Tri(mesh,tip,tip+new Vector2(-18,-18),tip+new Vector2(18,-18),Ink);
            Plate(mesh,r,31,4,new Color32(34,65,74,255),fill);
            Tri(mesh,tip+Vector2.down*5,tip+new Vector2(-15,-19),tip+new Vector2(15,-19),fill);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=GetPixelAdjustedRect();
            if(surround){Ribbon(mesh,r);return;}
            if(surface==Surface.Note){DrawNote(mesh,r);return;}
            if(surface==Surface.Button)
            {
                Plate(mesh,r,32,8,new Color32(220,146,58,255),Honey);
                Stroke(mesh,new Vector2(r.xMin+26,r.yMax-15),new Vector2(r.xMin+52,r.yMax-15),3.5f,Paper);
                return;
            }
            DrawCard(mesh,r);
        }
    }
}
