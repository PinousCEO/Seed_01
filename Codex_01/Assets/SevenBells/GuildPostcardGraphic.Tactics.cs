using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        int glyph=-1;
        bool aimed;
        internal void Mark(int value,bool focus=false)
        {
            if(glyph==value && aimed==focus)return;
            glyph=value;aimed=focus;SetVerticesDirty();
        }
        void Speaker()
        {
            float k=bounds.width/48;
            Vector2 P(float x,float y)=>bounds.center+new Vector2(x,y)*k;
            Color32 bronze=new(108,58,32,255), brass=new(255,206,94,255);
            Color32 deep=new(37,46,60,255), blue=new(43,133,139,255);
            Quad(P(-16,-6),P(-8,-7),P(-3,-19),P(-11,-19),deep,deep);
            Quad(P(-20,8),P(-12,8),P(-12,-7),P(-20,-7),deep,deep);
            Quad(P(-18,6),P(-11,6),P(-11,-5),P(-18,-5),brass,bronze);
            Quad(P(-13,8),P(3,18),P(3,-17),P(-13,-7),deep,deep);
            Quad(P(-11,7),P(3,15),P(3,-14),P(-11,-5),brass,bronze);
            Disc(P(3,1),6*k,18*k,deep,deep,20);
            Disc(P(3,1),4.4f*k,16*k,blue,brass,20);
            Disc(P(3,1),3.5f*k,13*k,blue,deep,20);
            if(glyph==0){
                Line(P(12,7),P(23,-5),4*k,PostalRed);
                Line(P(12,-5),P(23,7),4*k,PostalRed);
                return;
            }
            for(int i=0;i<2;i++)
            {
                float x=12+i*6,h=6+i*6;
                Line(P(x,h+1),P(x+3,1),3*k,blue);
                Line(P(x+3,1),P(x,1-h),3*k,blue);
            }
        }

        void Tactics()
        {
            var c=bounds.center;float r=bounds.width*.48f;
            bool enemy=glyph>=10;
            var shade=new Color32(35,37,54,250);
            var hot=new Color32(255,133,110,255);
            var cold=new Color32(138,222,236,255);
            var gold=new Color32(255,214,124,255);
            Color32 ink=enemy?(glyph==11 || glyph==12 || glyph==16?hot:glyph==10?Paper:cold):gold;
            if(aimed)ink=Color.white;
            Disc(c,r,r,aimed?PostalRed:shade,shade,16);
            Ring(c,r,aimed?2.6f:1.25f,aimed?gold:ink,20);
            float k=r/12;
            Vector2 V(float x,float y)=>c+new Vector2(x,y)*k;
            void Stroke(float x,float y,float u,float v)=>Line(V(x,y),V(u,v),k*2,ink);
            void Arrow(Vector2 dir){
                var side=new Vector2(-dir.y,dir.x);
                var tip=c+dir*(7*k);
                Line(c-dir*(6*k),tip,2*k,ink);
                foreach(int s in new[]{1,-1})Line(tip,tip+(-dir+side*s)*4*k,2*k,ink);
            }
            switch(glyph){
                case 1:Arrow(Vector2.right);Arrow(Vector2.left);break;
                case 2:Arrow(Vector2.up);Arrow(Vector2.down);break;
                case 3:Ring(c,6*k,2*k,ink,8);Disc(c,2*k,2*k,ink,ink,8);break;
                case 4:Stroke(-7,0,7,0);Stroke(0,-7,0,7);break;
                case 5:case 12:Ring(c,5*k,2*k,ink);Stroke(-8,0,-3,0);Stroke(8,0,3,0);Stroke(0,8,0,3);Stroke(0,-8,0,-3);break;
                case 6:
                    for(int i=0;i<5;i++){
                        float a=(.5f+i*.4f)*Mathf.PI,b=a+.8f*Mathf.PI;
                        Stroke(7*Mathf.Cos(a),7*Mathf.Sin(a),7*Mathf.Cos(b),7*Mathf.Sin(b));
                    }
                    break;
                case 7:Ring(c,4.6f*k,1.7f*k,ink,12);Stroke(-8,0,8,0);Stroke(0,8,0,-8);break;
                case 15:
                    Stroke(-7,0,7,0);Stroke(-4,6,4,-6);Stroke(4,6,-4,-6);break;
                case 10:Arrow(Vector2.down);break;
                case 11:Stroke(0,7,0,-2);Disc(V(0,-5),1.6f*k,1.6f*k,ink,ink,8);break;
                case 13:Stroke(-5,2,1,2);Stroke(-2,5,-2,-1);Stroke(1,-3,7,-3);Stroke(4,0,4,-6);break;
                case 14:Stroke(-5,5,5,5);Stroke(-5,5,-5,-2);Stroke(5,5,5,-2);Stroke(-5,-2,0,-7);Stroke(5,-2,0,-7);break;
                case 16:Stroke(2,7,-4,0);Stroke(-4,0,4,0);Stroke(4,0,-2,-7);break;
                default:Stroke(-3,5,-3,-5);Stroke(3,5,3,-5);break;
            }
        }
    }
}
