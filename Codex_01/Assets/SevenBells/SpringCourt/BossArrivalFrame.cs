using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Gilded aperture and travelling motes leave the centre of the live portrait open.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BossArrivalFrame : MaskableGraphic
    {
        public Color accent;
        public int Region;
        float age;
        public float TimeIntoShot { set {age=value;SetVerticesDirty();} }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Vector2 P(float x,float y)=>r.min+Vector2.Scale(r.size,new Vector2(x,y));
            Color Ink(float a)=>new Color(.035f,.047f,.084f,a);
            Color Gold(float a){var c=accent;c.a=a;return c;}
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
            {
                int index=vh.currentVertCount;
                vh.AddVert(a,ca,Vector2.zero);vh.AddVert(b,cb,Vector2.zero);
                vh.AddVert(c,cc,Vector2.zero);vh.AddVert(d,cd,Vector2.zero);
                vh.AddTriangle(index,index+1,index+2);vh.AddTriangle(index,index+2,index+3);
            }
            void Line(Vector2 a,Vector2 b,float width,Color color)
            {
                var delta=b-a;var side=new Vector2(-delta.y,delta.x).normalized*width*.5f;
                Quad(a+side,b+side,b-side,a-side,color,color,color,color);
            }
            void Glint(Vector2 p,float w,float h,Color c)
                =>Quad(p+Vector2.up*h,p+Vector2.right*w,p-Vector2.up*h,p-Vector2.right*w,c,c,c,c);
            void Shade(float lo,float hi,Color from,Color to)
                =>Quad(P(0,lo),P(1,lo),P(1,hi),P(0,hi),from,from,to,to);

            Shade(0,.20f,Ink(.98f),Ink(.94f));Shade(.20f,.33f,Ink(.94f),Ink(.72f));Shade(.33f,.51f,Ink(.72f),Ink(0));
            Shade(.78f,1,Ink(0),Ink(.65f));
            float open=Mathf.SmoothStep(0,1,age/.52f);
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 A(float x,float y)=>P(.5f+side*x,y);
                Line(A(.10f,.277f),A(.10f+.23f*open,.277f),1.35f,Gold(.87f));
                Glint(A(.10f+.23f*open,.277f),3,3,Gold(1));
                Line(A(.46f,.14f),A(.46f,.085f),1.4f,Gold(.75f));
                Line(A(.46f,.085f),A(.429f,.055f),1.4f,Gold(.75f));
                Line(A(.429f,.055f),A(.375f,.055f),1.4f,Gold(.75f));
            }
            float burst=Mathf.Clamp01(age/.78f);
            for(int i=0;i<28;i++)
            {
                float a=i*2.39996f;
                Vector2 dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                Vector2 centre=P(.50f,.59f);
                float span=r.width*(.14f+.034f*(i%5)+.26f*burst);
                if(burst<1)Line(centre+dir*span,centre+dir*(span+.055f*r.width*(1-burst)),1.8f,Gold(.66f*(1-burst)));
                float t=Mathf.Repeat(i*.319f+age*(.13f+.016f*(i%4)),1);
                var p=P(.5f+Mathf.Cos(a)*(.22f+t*.23f),.48f+Mathf.Sin(a)*.19f+t*.23f);
                float size=(1.2f+i%3)*Mathf.Sin(t*Mathf.PI);
                var glow=Gold(.83f*Mathf.Sin(t*Mathf.PI));
                if(Region==1 || Region==10 || Region==13)
                {
                    var tail=p+new Vector2(2.5f,-size*3.4f);
                    Line(tail,p,size*.8f,Gold(glow.a*.57f));Glint(p,size*.72f,size*1.6f,glow);
                }
                else if(Region==5 || Region==8 || Region==11 || Region==14 || Region==18)
                {
                    var axis=new Vector2(Mathf.Cos(a+age),Mathf.Sin(a+age))*size*1.8f;
                    var wing=new Vector2(-axis.y,axis.x)*.48f;
                    Quad(p-axis,p+wing,p+axis,p-wing,glow,glow,Gold(glow.a*.47f),glow);
                }
                else if(Region==2 || Region==4 || Region==17 || Region==19)
                {
                    Glint(p,size*.69f,size*2.2f,glow);
                    Glint(p,size*1.65f,size*.43f,Gold(glow.a*.63f));
                }
                else Glint(p,size,size*1.85f,glow);
            }
        }
    }
}
