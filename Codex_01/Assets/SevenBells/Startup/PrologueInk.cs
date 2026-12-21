using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // Ink, paper and points of light are separate from the drawings. All
    // effect positions are relative to the visible panel, from the top left.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PrologueInk : MaskableGraphic
    {
        internal enum Kind { Frame, Lights, Tail, Arrow, Rays }
        static readonly Color Amber = new Color32(255,199,89,255), Cream = new Color32(255,246,204,255);
        Vector2 focus;
        Kind kind;
        int panel;
        Vector2[] corners;
        float inset;
        float time;
        VertexHelper mesh;
        bool animate;
        internal static PrologueInk Layer(Transform parent,Kind type,int index=0)
        {
            var layer = UiKit.Rect(type.ToString(),parent).gameObject.AddComponent<PrologueInk>();
            layer.raycastTarget=false;
            layer.panel=index;
            layer.animate=GuildSettings.Motion && type==Kind.Lights;
            layer.kind=type;
            UiKit.Fill(layer.rectTransform);
            return layer;
        }
        // Corners are fractions of this cut's own bounds, measured from its top left.
        internal static void Shape(RectTransform parent,Vector2 tl,Vector2 tr,Vector2 br,Vector2 bl,
            float inset,Color ink)
        {
            var shape = parent.gameObject.AddComponent<PrologueInk>();
            shape.kind=Kind.Frame;
            shape.raycastTarget=false;
            shape.corners=new[]{ tl,tr,br,bl };
            shape.inset=inset;
            shape.color=ink;
            var lo = Vector2.Min(Vector2.Min(tl,tr),Vector2.Min(br,bl));
            var hi = Vector2.Max(Vector2.Max(tl,tr),Vector2.Max(br,bl));
            for (int i=0; i<4; ++i) shape.corners[i]=(shape.corners[i]-lo)/(hi-lo);
        }
        internal static void Burst(RectTransform pane,float x,float y)
        {
            var layer=Layer(pane,Kind.Rays);
            layer.focus=new Vector2(x,y);
        }

        void Update()
        {
            if (!animate || canvasRenderer.cull) return;
            time+=Min(.1f,Time.unscaledDeltaTime);
            SetVerticesDirty();
        }

        int Vertex(float x,float y,Color ink,float opacity=1)
        {
            int n=mesh.currentVertCount;
            ink.a*=Clamp01(opacity);
            mesh.AddVert(new Vector3(x,y),ink,Vector2.zero);
            return n;
        }

        void Frame(Rect area)
        {
            for (int i=0; i<4; ++i)
            {
                var p = corners[i];
                Vertex(area.xMin+p.x*area.width+(i==0||i==3?inset:-inset),
                    area.yMax-p.y*area.height+(i<2?-inset:inset),color);
            }
            mesh.AddTriangle(0,1,2);
            mesh.AddTriangle(0,2,3);
        }

        void Triangle(Vector2 a,Vector2 b,Vector2 c,Color tint)
        {
            int n=Vertex(a.x,a.y,tint);
            Vertex(b.x,b.y,tint);
            Vertex(c.x,c.y,tint);
            mesh.AddTriangle(n,n+1,n+2);
        }

        void Star(float x,float y,float r,float strength)
        {
            if (strength<.02f) return;
            int n=Vertex(x,y,Amber,strength*.83f);
            for (int i=0;i<=12;++i)
            {
                float a=i*PI/6;
                Vertex(x+r*2*Cos(a),y+r*2*Sin(a),Amber,0);
                if (i>0) mesh.AddTriangle(n,n+i,n+i+1);
            }
            n=Vertex(x,y,Color.white,strength);
            for (int i=0;i<=8;++i)
            {
                float a=i*PI/4, d=(i%2==0?r:r*.23f);
                Vertex(x+Cos(a)*d*.78f,y+Sin(a)*d,Cream,strength);
                if (i>0) mesh.AddTriangle(n,n+i,n+i+1);
            }
        }

        void Rays(Rect area)
        {
            var o=new Vector2(area.xMin+area.width*focus.x,area.yMax-area.height*focus.y);
            float d=Max(area.width,area.height);
            for (int i=0;i<23;i++)
            {
                float angle=i*2*PI/23;
                var v = new Vector2(Cos(angle),Sin(angle));
                var side = new Vector2(-v.y,v.x)*d*(i%4==0?.042f:.016f);
                var end = o+v*d;
                Triangle(o+v*d*(.31f+.023f*(i%5)),end+side,end-side,new Color(1,.96f,.79f,.55f));
            }
        }

        void Panel(Rect area)
        {
            float w=area.width,h=area.height;
            void Glint(float x,float y,float r,float phase)
            {
                float peak=animate?Pow(Max(0,Cos(time*2.6f-phase)),6):.55f;
                Star(area.xMin+x*w,area.yMax-y*h,r*(.62f+.38f*peak),.68f+.32f*peak);
            }
            switch (panel)
            {
                case 0: Glint(.68f,.109f,16,0); Glint(.856f,.755f,11,1); break;
                case 2: Glint(.57f,.627f,16,2); break;
                case 12:
                    for (int i=0;i<3;i++) Glint(.195f+.30f*i,.67f,10,i*.72f);
                    return;
                case 13: Glint(.49f,.49f,21,1); break;
                case 14: Glint(.59f,.71f,9,2); return;
            }
            bool rain=panel>=5 && panel<=11;
            if (!rain && panel!=0 && panel!=13) return;
            for (int i=0;i<(rain?28:10);++i)
            {
                float t=Repeat(i*.618f+time*(rain?.85f:.093f)*(1+i%4*.16f),1);
                float x=area.xMin+w*Repeat(.315f+i*.427f,1)+(rain?(t-.5f)*-114:12*Sin(t*9+i));
                float y=area.yMin+h*(rain?1-t:t);
                float a=Sin(t*PI);
                if (rain)
                    Triangle(new Vector2(x,y),new Vector2(x+7,y+22),new Vector2(x-2,y),
                        new Color(.82f,.96f,1,.54f*a));
                else Star(x,y,3+i%5,a*a*.68f);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh=vh;
            mesh.Clear();
            Rect area=rectTransform.rect;
            switch (kind)
            {
                case Kind.Lights: Panel(area); break;
                case Kind.Rays: Rays(area); break;
                case Kind.Frame: Frame(area); break;
                case Kind.Tail:
                    float y=area.yMax;
                    float x=area.width*(panel==1?-.08f:.076f);
                    float tip=panel==1?-15:17;
                    Triangle(new(x-18,y-7),new(x+18,y-7),new(x+tip,y+22),new Color32(53,32,30,255));
                    Triangle(new(x-14,y-8),new(x+14,y-8),new(x+tip*.84f,y+15),Color.white);
                    break;
                case Kind.Arrow:
                    Triangle(new(-10,16),new(12,0),new(-1,0),color);
                    Triangle(new(-10,-16),new(-1,0),new(12,0),color);
                    break;
            }
            mesh=null;
        }
    }
}
