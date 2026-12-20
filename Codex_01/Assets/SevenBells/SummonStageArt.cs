using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    // Soft contact shadows below the cast and localized light above it.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed partial class SummonStageArt : MaskableGraphic
    {
        internal int Highlight;
        int pool;
        float t,clock;
        SummonCast cast;
        internal enum Plane { Room, Worktop, Effects, Prize, Card }
        Plane plane;
        internal static float RevealTime(int index,int tier)=>index==0?ForgeReveal(tier):1.50f;
        float Reveal=>RevealTime(pool,Highlight);
        internal V Release=>pool==0?ForgeOrigin():pool==2 && Highlight==Legend?PrismPoint(PrismProgress()):
            V.Lerp(cast.Focus,V.up*60,Step(1.32f,1.79f));
        VertexHelper mesh;
        V origin,right,up;
        float opacity;
        static readonly Color milk=H(0xfff6cd),white=Color.white,gold=H(0xffbc46),aqua=H(0x82fff9);

        internal static float Ease(float time,float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,time));
        float Step(float a,float b)=>Ease(t,a,b);
        static Color H(int hex)=>new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        static Color A(Color c,float a){c.a*=Clamp01(a);return c;}
        static V Dir(float a)=>new V(Cos(a),Sin(a));

        internal void Pose(int index,float phase,float seconds,SummonCast actors,Plane layer)
        {
            pool=index;t=seconds;cast=actors;clock=phase+Max(0,t);plane=layer;
            SetVerticesDirty();
        }

        void Basis(V pos,float scale=1,float degrees=0,float alpha=1)
        {
            origin=pos;
            right=Dir(Deg2Rad*degrees)*scale;
            up=new V(-right.y,right.x);
            opacity=alpha;
        }
        void Point(V p,Color c)
        {
            c.a*=opacity;
            mesh.AddVert(origin+right*p.x+up*p.y,c,V.zero);
        }
        void Tri(V a,V b,V c,Color x,Color y,Color z)
        {
            int n=mesh.currentVertCount;
            Point(a,x);Point(b,y);Point(c,z);
            mesh.AddTriangle(n,n+1,n+2);
        }
        void Tri(V a,V b,V c,Color ink)=>Tri(a,b,c,ink,ink,ink);
        void Quad(V a,V b,V c,V d,Color top,Color bottom)
        {
            int n=mesh.currentVertCount;
            Point(a,top);Point(b,top);Point(c,bottom);Point(d,bottom);
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
        void Band(V a,V b,float width,Color ink)
        {
            V axis=(b-a).normalized;
            V s=new V(-axis.y,axis.x);s*=width*.5f;
            Quad(a-s,b-s,b+s,a+s,ink,ink);
        }
        void Oval(V center,float w,float h,Color middle,Color rim,int steps=28)
        {
            int n=mesh.currentVertCount;
            Point(center,middle);
            for(int i=0;i<steps;i++)
            {
                Point(center+V.Scale(new V(w,h),Dir(i*2*PI/steps)),rim);
                mesh.AddTriangle(n,n+i+1,n+(i+1)%steps+1);
            }
        }
        void Dot(V p,float r,Color ink)=>Oval(p,r,r,ink,ink,12);
        void Glow(V p,float r,Color tint,float a)=>Oval(p,r,r,A(tint,a),A(tint,0));
        void Twinkle(V p,float size,Color light)
        {
            V x=V.right*size,y=V.up*size*1.42f;
            Tri(p-y,p-x*.22f,p+x*.22f,light);
            Tri(p+y,p-x*.22f,p+x*.22f,light);
            Tri(p-x,p-y*.17f,p+y*.17f,light);
            Tri(p+x,p-y*.17f,p+y*.17f,light);
        }
        void Ring(V p,float radius,float squash,float thick,Color ink,float turn=0,float arc=1)
        {
            V d=Dir(turn);
            int count=CeilToInt(60*arc);
            V lengths=new V(1,squash);
            d=V.Scale(d,lengths);
            for(int i=1;i<=count;i++)
            {
                V next=V.Scale(Dir(turn+arc*2*PI*i/count),lengths);
                Quad(p+d*radius,p+next*radius,p+next*(radius-thick),p+d*(radius-thick),ink,A(ink,.3f));
                d=next;
            }
        }
        static float Noise(int i)=>Repeat(7.317f*i*i+3.2981f*i+.1523f,1);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!cast && plane!=Plane.Prize && plane!=Plane.Card)return;
            mesh=vh;
            Basis(V.zero);
            if(plane==Plane.Prize)PrizeCrest();
            else if(plane==Plane.Card)CardInlay();
            else if(plane==Plane.Room)Shadows();
            else if(plane==Plane.Worktop)Contacts();
            else
            {
                if(pool==0)Forge();
                else if(pool==1)Facet();
                else Nest();
                if(t>=0 && pool!=0)ReleaseLight();
            }
            mesh=null;
        }
    }
}
