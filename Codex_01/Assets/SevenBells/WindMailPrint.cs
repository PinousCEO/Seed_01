using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Screen-printed envelope, postage marks and foil for the reveal.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WindMailPrint : MaskableGraphic
    {
        public enum Print { Envelope, SlipEdge, Foil, Postmark, Cancellation }
        public Print kind;
        public Color stamp;
        
        public float flap, heat, revealAge;
        public int grade;
        static readonly Color Navy=new Color32(39,64,74,255), Ivory=new Color32(255,241,201,255),
            Red=new Color32(214,67,44,255), GoldInk=new Color32(252,186,64,255), Blue=new Color32(54,123,145,255);
        VertexHelper mesh;

        void Triangle(Vector2 a,Vector2 b,Vector2 c,Color tint)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,tint,Vector2.zero);mesh.AddVert(b,tint,Vector2.zero);mesh.AddVert(c,tint,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
        }
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
        {
            Triangle(a,b,c,tint);Triangle(a,c,d,tint);
        }
        void Line(Vector2 a,Vector2 b,float thickness,Color tint)
        {
            Vector2 d=(b-a).normalized,n=new Vector2(-d.y,d.x)*(thickness*.5f);
            Quad(a+n,b+n,b-n,a-n,tint);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();mesh=vh;
            switch(kind){
                case Print.Envelope: Envelope();break;
                case Print.SlipEdge: Airmail();break;
                case Print.Foil: Foil();break;
                case Print.Postmark: Postmark();break;
                case Print.Cancellation: Cancellation();break;

            }
        }
        void Cancellation()
        {
            Color ink=new Color32(166,76,55,172);
            Vector2 center=new Vector2(24,0);
            for(int i=0;i<40;i++){
                float a=i*Mathf.PI/20, b=(i+1)*Mathf.PI/20;
                Vector2 u=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),v=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Line(center+u*29,center+v*29,1.8f,ink);
                Line(center+u*24,center+v*24,1,ink);
            }
            for(int row=-1;row<=1;row++)
                for(int i=0;i<15;i++){
                    float x=-55+3.5f*i;
                    Line(new Vector2(x,row*7+3*Mathf.Sin(i*.36f)),new Vector2(x+3.5f,row*7+3*Mathf.Sin((i+1)*.36f)),1.5f,ink);
                }
            Triangle(center+new Vector2(-11,-1),center+new Vector2(0,15),center+new Vector2(0,-1),ink);
            Triangle(center+new Vector2(3,-1),center+new Vector2(3,11),center+new Vector2(12,-1),ink);
            Quad(center+new Vector2(-16,-4),center+new Vector2(16,-4),center+new Vector2(9,-11),center+new Vector2(-9,-11),ink);
        }
        void Postmark()
        {
            float unit=rectTransform.rect.width/88f;
            Vector2 P(float x,float y)=>new Vector2(x,y)*unit;
            Color ink=new Color32(35,83,90,255);
            for(int feather=0;feather<3;feather++){
                float y=14-feather*6;
                Quad(P(-43+5*feather,y+2),P(-16,y-2),P(-17,y-6),P(-35+4*feather,y-3),ink);
                Quad(P(15,y-2),P(43-4*feather,y+8),P(36-4*feather,y+1),P(16,y-6),ink);
            }
            Vector2 tl=P(-19,8),tr=P(19,12),bl=P(-16,-17),br=P(22,-13);
            Quad(tl,tr,br,bl,Ivory);
            Line(tl,tr,2.8f*unit,ink);Line(tr,br,2.8f*unit,ink);
            Line(br,bl,2.8f*unit,ink);Line(bl,tl,2.8f*unit,ink);
            Line(tl,P(1,-6),2.5f*unit,ink);Line(P(1,-6),tr,2.5f*unit,ink);
            Line(bl,P(-6,-1),1.7f*unit,ink);Line(br,P(8,0),1.7f*unit,ink);
        }
        void Envelope()
        {
            float s=rectTransform.rect.width/220f;
            Vector2 seam=new Vector2(0,-12)*s,a=new Vector2(-109,65)*s,b=new Vector2(-109,-65)*s,
                c=new Vector2(0,-65)*s,d=new Vector2(109,-65)*s,e=new Vector2(109,65)*s;
            Triangle(seam,a,b,new Color32(228,204,161,255));Triangle(seam,b,c,Ivory);
            Triangle(seam,c,d,Ivory);Triangle(seam,d,e,new Color32(247,218,165,255));
            Triangle(a,e,seam,Color.Lerp(Navy,stamp,.55f));
            Vector2 tip=seam+Vector2.up*(139*s*flap),top=(a+e)*.5f,lip=Vector2.Lerp(tip,top,.08f);
            Triangle(a,e,tip,Color.Lerp(PaperFace,new Color32(184,153,110,255),flap));
            Color thread=Opacity(Color.Lerp(GoldInk,Ivory,.52f),.85f);
            Line(Vector2.Lerp(a,top,.07f),lip,s,thread);Line(lip,Vector2.Lerp(e,top,.07f),s,thread);
            Line(Vector2.Lerp(b,a,.08f),Vector2.Lerp(b,seam,.86f),1.5f*s,PaperFace);
            Line(Vector2.Lerp(d,e,.08f),Vector2.Lerp(d,seam,.86f),1.5f*s,PaperFace);
            Line(a,tip,1.7f*s,Navy);Line(tip,e,1.7f*s,Navy);Line(a,e,1.6f*s,Navy);
            Line(a,b,2*s,Navy);Line(b,c,2*s,Navy);Line(c,d,2*s,Navy);Line(d,e,2*s,Navy);
            Line(b,seam,1.1f*s,Navy);Line(d,seam,1.2f*s,Navy);
            Color light=Opacity(Color.Lerp(stamp,Color.white,heat*.45f),heat*(1-flap));
            Line(a,tip,3.7f*s,light);Line(tip,e,3.7f*s,light);
            for(int i=0;i<9;i++){
                float x=(-101+i*23)*s;
                Quad(new Vector2(x,-62*s),new Vector2(x+9*s,-62*s),new Vector2(x+15*s,-55*s),new Vector2(x+6*s,-55*s),i%2==0?Red:Blue);
            }
            if(flap<.93f){
                float r=17*s*(1-flap);
                Vector2 pin=seam+Vector2.up*(139*s*flap);
                for(int i=0;i<24;i++){
                    float f=i*Mathf.PI/12,g=(i+1)*Mathf.PI/12;
                    Vector2 u=new Vector2(Mathf.Cos(f),Mathf.Sin(f)),v=new Vector2(Mathf.Cos(g),Mathf.Sin(g));
                    Triangle(pin,pin+u*r,pin+v*r,Color.Lerp(Red,stamp,heat));
                    Line(pin+u*r*.79f,pin+v*r*.79f,s,Ivory);
                }
                Star(pin,r*.51f,Ivory);
            }
        }
        static readonly Color PaperFace=new Color32(255,238,197,255);
        void Star(Vector2 p,float size,Color tint)
        {
            var x=Vector2.right*size;var y=Vector2.up*size*1.24f;
            Quad(p+y,p+x*.18f,p-y,p-x*.18f,tint);
            Quad(p+x,p+y*.19f,p-x,p-y*.19f,tint);
        }
        void Foil()
        {
            // Ribbon slivers sail away from the opening. The spacing around the
            // prize stays clear as the longer-lived, stationary glints take over.
            float t=revealAge;
            if(t<=0)return;
            int count=24+grade*8;
            for(int i=0;i<count;i++){
                float age=t-(i%5)*.023f;
                if(age<=0 || age>1.55f)continue;
                float angle=i*2.399963f+.18f*Mathf.Sin(i*2.12f);
                Vector2 dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),n=new Vector2(-dir.y,dir.x);
                float travel=(1-Mathf.Exp(-3*age))*(176+((i*73)%419)+grade*23);
                Vector2 origin=dir*travel+Vector2.down*(age*age*(28+i%7*11));
                float len=(7+i%7*2)*(1-age/1.55f);
                Color shade=Opacity(i%3==0?stamp:i%3==1?Ivory:GoldInk,Mathf.Clamp01(age*24)*(1-age/1.55f));
                if(i%5==1)Star(origin,len*.65f,shade);
                else Quad(origin-dir*len,origin+n*len*.17f,origin+dir*len,origin-n*len*.25f,shade);
            }
            for(int i=0;i<8+grade*2;i++){
                float phase=t*.52f+i*.618034f, strength=Mathf.Pow(Mathf.Max(0,Mathf.Sin(phase*6.283f)),5);
                float angle=i*2.399963f;
                Vector2 pos=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(133+(i*41)%174);
                pos.y+=Mathf.Sin(t*.65f+i)*9;
                Star(pos,(4+4*strength),Opacity(Ivory,strength*.8f*Mathf.Clamp01(t*2)));
            }
        }

        void Airmail()
        {
            Rect r=rectTransform.rect;
            for(float x=r.xMin+4; x<r.xMax-27;x+=50){
                foreach(float y in new[]{r.yMin,r.yMax-8}){
                    Quad(new Vector2(x,y),new Vector2(x+14,y),new Vector2(x+23,y+8),new Vector2(x+9,y+8),Red);
                    Quad(new Vector2(x+24,y),new Vector2(x+37,y),new Vector2(x+45,y+8),new Vector2(x+32,y+8),Blue);
                }
            }
        }
        static Color Opacity(Color c,float a){c.a=Mathf.Clamp01(a);return c;}
    }
}
