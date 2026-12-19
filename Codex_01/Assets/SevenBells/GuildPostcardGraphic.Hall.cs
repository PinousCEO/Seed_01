using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        void Bubble()
        {
            var p=bounds.center;
            float r=Mathf.Min(bounds.width,bounds.height)*.5f;
            Disc(p-Vector2.up*1.5f,r,r,new Color32(99,48,48,160),new Color32(99,48,48,110));
            Disc(p,r,r,new Color32(255,232,175,255),new Color32(255,222,140,255));
            Disc(p,r-2.6f,r-2.6f,new Color32(203,57,65,255),new Color32(175,39,55,255));
        }

        void Diamond()
        {
            var p=bounds.center;
            float r=bounds.width*.5f;
            Disc(p,r,r,ink,ink,4);
            if(ink.a==255)Disc(p+Vector2.up*r*.16f,r*.54f,r*.62f,
                new Color32(255,255,255,124),new Color32(255,255,255,0),4);
        }

        void Spark()
        {
            var p=bounds.center;
            for(int i=0;i<4;i++){
                var a=Quaternion.Euler(0,0,i*90);
                float r=bounds.width*.5f;
                Quad(p,p+(Vector2)(a*Vector3.up)*r,p+(Vector2)(a*new Vector3(.16f,.16f,0))*r,
                    p+(Vector2)(a*Vector3.right)*r,ink,ink);
            }
        }

        void Handbook()
        {
            // Size the stitching, clasp and bookmark with the cover, including on small shortcuts.
            float k=Mathf.Min(bounds.width/95,bounds.height/101);
            Rect cover=Inset(7*k);
            cover.y-=4*k;
            RoundedPanel(cover,8*k,new Color32(73,42,34,255),Edge,Edge);
            cover.y+=3*k;
            RoundedPanel(cover,8*k,Brass,Paper,Paper);
            cover.y+=6*k;
            RoundedPanel(cover,8*k,new Color32(18,56,73,255),new Color32(63,130,140,255),new Color32(30,85,98,255));
            var c=cover.center+Vector2.right*(6*k);
            Box(cover.xMin+10*k,cover.yMin+k,3*k,cover.height-2*k,Brass);
            Box(cover.xMin+14*k,cover.yMin+k,2*k,cover.height-2*k,new Color32(15,40,58,164));
            Ring(c,22*k,2.5f*k,Brass);
            Disc(c,16*k,19*k,Paper,Brass,4);
            Disc(c,9*k,11*k,new Color32(127,222,231,255),PostalBlue,4);
            Box(cover.xMax-19*k,cover.yMin-13*k,11*k,20*k,PostalRed);
            for(int i=0;i<2;i++)Box(cover.xMin+2*k,cover.yMin+13*k+i*(cover.height-30*k),11*k,4*k,Brass);
        }

        void UpgradeChevron()
        {
            var p=bounds.center;
            float r=bounds.width*.43f;
            for(int i=0;i<2;i++){
                var tip=p+Vector2.up*(i==0?.79f:-.06f)*r;
                for(int s=-1;s<=1;s+=2){
                    var end=tip+new Vector2(s*.84f,-.55f)*r;
                    Line(tip,end,6,new Color32(17,44,46,255));
                    Line(tip,end,3.4f,new Color32(116,252,177,255));
                }
            }
        }

        void Setting()
        {
            var center=bounds.center;
            float r=bounds.width*.5f;
            var baseInk=new Color32(21,38,64,255);
            Disc(center-Vector2.up*4,r,r,baseInk,new Color32(12,22,52,220));
            Disc(center,r,r,Brass,ink);
            Disc(center,r-3,r-3,ink,baseInk);
            Ring(center,r-8,1.2f,new Color32(240,220,164,98));
        }

        internal static Vector2 ElementPoint(int n){
            float a=(90-72*n)*Mathf.Deg2Rad;
            return new Vector2(194*Mathf.Cos(a),144*Mathf.Sin(a)+2);
        }
        void Orbit()
        {
            var c=bounds.center;
            var gold=new Color32(237,200,128,146);
            var dark=new Color32(17,36,62,255);
            RoundedPanel(bounds,21,dark,new Color32(31,72,88,255),new Color32(47,52,91,255));
            Disc(c,270,211,new Color32(50,159,176,124),new Color32(28,58,78,0));
            for(int i=0;i<72;i++){
                float a=i*Mathf.PI/36;
                Vector2 At(float phase,float t)=>c+new Vector2(Mathf.Cos(phase)*194,Mathf.Sin(phase)*144)*t+Vector2.up*2;
                Line(At(a,1),At(a+Mathf.PI/36,1),2,gold);
                Line(At(a,1.10f),At(a,i%3==0?1.16f:1.125f),1.6f,gold);
                float x=Mathf.Sin(i*572.2f)*248,y=Mathf.Cos(i*366.7f)*190;
                if(x*x+y*y>9000)Disc(c+new Vector2(x,y),1.6f,2.5f,new Color32(250,242,190,167),new Color32(255,229,148,23),4);
            }
            for(int n=0;n<5;n++){
                var p=c+ElementPoint(n);
                Line(p,c+ElementPoint((n+2)%5),1.6f,new Color32(164,216,222,82));
            }
            Disc(c,89,89,dark,new Color32(20,55,74,250));
            Ring(c,86,1.8f,gold,64);
            Ring(c,79,1,new Color32(165,222,218,78),64);
        }

        internal static Vector2 Waypoint(int i)=>i<4?new Vector2((i-1.5f)*136,82):new Vector2((5-i)*136,-82);
        void Arc()
        {
            var c=bounds.center;
            for(int i=0;i<6;i++){
                var a=c+Waypoint(i);var b=c+Waypoint(i+1);
                int length=i==3?17:11;
                for(int k=1;k<length;k++){
                    float t=(float)k/length;
                    var point=Vector2.Lerp(a,b,t);
                    if(i==3)point.x+=Mathf.Sin(t*Mathf.PI)*64;
                    Disc(point,3,3,ink,ink,12);
                }
            }
        }
    }
}
