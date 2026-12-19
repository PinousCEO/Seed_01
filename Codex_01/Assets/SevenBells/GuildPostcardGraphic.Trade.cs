using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        // A split tail and two facets keep the direction legible even in the small stat line.
        void TradeArrow()
        {
            float u=Mathf.Min(bounds.width/56,bounds.height/34);
            Vector2 P(float x,float y)=>bounds.center+new Vector2(x,y)*u;
            // Blend the long diagonals over one screen pixel, including on scaled cards.
            float feather=.65f/Mathf.Max(.5f,canvas.scaleFactor);
            void Soften(Vector2 a,Vector2 b,int sign,Color tint){
                var d=(b-a).normalized;
                var n=new Vector2(-d.y,d.x)*(sign*feather);
                var clear=tint;
                clear.a=0;
                Quad(a-n,a+n,b+n,b-n,tint,clear);
            }
            void Half(int sign,float inset,Color edge,Color middle){
                float x=3+inset,tip=26-1.85f*inset,tail=-17+1.55f*inset;
                float fin=sign*(16-1.93f*inset),bar=sign*(8-inset);
                Quad(P(tail+4,0),P(tail,bar),P(x,bar),P(x,0),middle,edge);
                Quad(P(x,0),P(x,fin),P(tip,0),P(tip,0),middle,edge);
                Soften(P(x,fin),P(tip,0),sign,edge);
                Soften(P(tail+4,0),P(tail,bar),sign,edge);
            }
            var outline=new Color32(77,49,36,255);
            var light=new Color32(255,245,173,255);
            for(int s=-1;s<=1;s+=2){
                Half(s,0,outline,outline);
                Half(s,1.6f,s>0?Paper:Brass,light);
                Half(s,3.2f,s>0?new Color32(99,218,179,255):new Color32(13,77,83,255),
                    s>0?new Color32(25,151,139,255):new Color32(16,109,113,255));
                Quad(P(-22,0),P(-26,8*s),P(-20,8*s),P(-16,0),outline,outline);
                Soften(P(-22,0),P(-26,8*s),s,outline);
                Quad(P(-20,0),P(-23,6*s),P(-21,6*s),P(-18,0),Brass,light);
            }
        }

        // Red wax on a forked ribbon marks a fulfilled trade. This has no button face.
        void SoldStamp()
        {
            float u=Mathf.Min(bounds.width,bounds.height)/60;
            Vector2 P(float x,float y)=>bounds.center+new Vector2(x,y)*u;
            var dark=new Color32(76,34,39,255);
            var wine=new Color32(140,33,46,255);
            var red=new Color32(219,64,59,255);
            var gold=new Color32(255,211,107,255);
            var cream=new Color32(255,248,199,255);
            for(int s=-1;s<=1;s+=2){
                Quad(P(4*s,1),P(17*s,-4),P(25*s,-25),P(16*s,-22),wine,red);
                Quad(P(4*s,1),P(16*s,-22),P(10*s,-30),P(10*s,-30),wine,red);
                Line(P(15*s,-7),P(21*s,-22),1.5f*u,gold);
            }
            var c=P(0,4);
            for(int i=0;i<12;i++){
                float t=i*Mathf.PI/6;
                var petal=c+new Vector2(Mathf.Cos(t),Mathf.Sin(t))*(18.9f*u);
                Disc(petal,6*u,6*u,red,wine,12);
            }
            Disc(c,22*u,22*u,red,red);
            Ring(c,19*u,2*u,gold);
            Disc(c,17*u,17*u,red,wine);
            void Check(float y,float w,Color color){
                var joint=P(-3,y-2);
                Line(P(-11,y+6),joint,w*u,color);
                Line(joint,P(11,y+12),w*u,color);
                Disc(joint,w*u*.5f,w*u*.5f,color,color,12);
            }
            Check(-1.5f,6,dark);
            Check(0,5.5f,cream);
        }

        void Shortage()
        {
            var c=bounds.center;
            float r=Mathf.Min(bounds.width,bounds.height)*.5f;
            var red=new Color32(188,28,34,255);
            Disc(c,r,r,Paper,Paper,24);
            Disc(c,.87f*r,.87f*r,new Color32(227,52,39,255),red,24);
            Line(c+Vector2.up*(.56f*r),c,.32f*r,Paper);
            Disc(c-Vector2.up*(.4f*r),.16f*r,.16f*r,Paper,Paper,12);
        }
    }
}
