using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        static Vector2 Spoke(int i,int count)
        {
            float a=i*2*Mathf.PI/count;
            return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        }

        // Hit targets and the inlaid lines share normalized positions in the available space.
        static readonly Vector2[] WeaponAnchors={new(.5f,1),new(1,.62f),new(.76f,0),new(.24f,0),new(0,.62f)};
        static readonly Vector2[] JewelryAnchors={new(0,1),new(1,1),new(.5f,0)};
        internal static Vector2 SocketAnchor(int i,int count)=>(count==3?JewelryAnchors:WeaponAnchors)[i];
        internal static Vector2 WheelHub(int count)=>Vector2.up*(count==3?52:-38);
        internal static float HubScale(float height)=>1+.28f*Mathf.InverseLerp(180,390,height);

        void WorkshopWheel(int count)
        {
            var c=bounds.center+WheelHub(count);
            Color dark=new Color32(14,25,39,225),gold=new Color32(249,204,125,255);
            Disc(bounds.center,bounds.width*.91f,bounds.height*1.32f,dark,new Color32(12,20,35,0),64);
            Vector2 Point(int i)=>Rect.NormalizedToPoint(bounds,SocketAnchor(i%count,count));
            for(int i=0;i<count;i++){
                Vector2 a=Point(i),b=Point(i+1);
                Quad(c,a,b,c,new Color32(17,54,62,205),new Color32(17,32,47,145));
            }
            for(int i=0;i<count;i++){
                Vector2 a=Point(i),b=Point(i+1),delta=b-a;
                Vector2 n=new Vector2(-delta.y,delta.x).normalized;
                Line(a,b,7,dark);
                Line(a,b,3,gold);
                Line(a-n*8,b-n*8,1.5f,Brass);
                Line(a,c,2,new Color32(252,213,148,130));
                var p=(a+b)*.5f;
                if((p-c).sqrMagnitude<65*65)continue;
                Disc(p,9,9,dark,dark,8);
                Disc(p,6,6,Paper,gold,4);
                for(int k=-2;k<=2;k++){
                    if(k==0)continue;
                    var q=p+delta.normalized*(k*14);
                    Disc(q,2,2,gold,Brass,8);
                }
            }
            float scale=HubScale(bounds.height);
            Disc(c,65*scale,65*scale,new Color32(245,189,91,155),new Color32(255,197,104,0));
            Disc(c,46*scale,46*scale,new Color32(42,108,107,255),new Color32(10,37,54,255));
            Ring(c,46*scale,3,gold);Ring(c,40*scale,1,Brass);
        }

        void SocketFace(bool selected)
        {
            var c=bounds.center;
            float r=bounds.height*.5f;
            Color edge=new Color32(33,23,31,255),gold=new Color32(255,188,66,255);
            Color light=selected?new Color32(255,248,184,255):new Color32(255,225,164,255);
            Color rim=selected?gold:new Color32(172,109,55,255);
            Color baseInk=new Color32(15,30,44,255);
            if(selected)Disc(c,r*1.42f,r*1.42f,gold,new Color32(255,166,21,0));
            void Hex(float size,float y,Color center,Color outside){
                var p=c+Vector2.up*y;
                for(int i=0;i<6;i++)
                    Quad(p,p+size*Spoke(i,6),p+size*Spoke(i+1,6),p,center,outside);
            }
            Hex(r,-4,edge,edge);
            Hex(r,0,edge,edge);
            for(int i=0;i<6;i++){
                var a=Spoke(i,6);var b=Spoke(i+1,6);
                var tint=Color.Lerp(rim,light,.5f+(a.y+b.y)*.32f);
                Quad(c+a*(r-11),c+a*(r-3),c+b*(r-3),c+b*(r-11),rim,tint);
            }
            Hex(r-9,0,edge,edge);
            Hex(r-12,0,ink,selected?light:ink);
            Hex(r-15,0,Color.Lerp(baseInk,ink,selected ? .60f : .36f),baseInk);
            var jewel=c+Vector2.down*(r-10);
            Disc(jewel,9,9,edge,edge,4);
            Disc(jewel,6,6,Paper,ink,4);
        }

        void SpellHalo()
        {
            var c=bounds.center;
            float r=bounds.width*.5f;
            Color light=new Color32(255,231,158,226),fade=new Color32(ink.r,ink.g,ink.b,0);
            Disc(c,r,r,ink,fade,64);
            Ring(c,r*.69f,2,light,64);
            Ring(c,r*.74f,1.5f,ink,64);
            for(int i=0;i<36;i++){
                var a=Spoke(i,36);var side=new Vector2(-a.y,a.x);
                var p=c+a*r*.72f;
                var length=i%6==0?.27f:i%3==0?.18f:.093f;
                Quad(p-side*3,p+a*(r*length),p+a*(r*length),p+side*3,light,fade);
                if(i%6==0){
                    Line(c+a*r*.68f,c+Spoke(i+12,36)*r*.68f,1.5f,light);
                    Disc(p,6,6,Paper,Brass,4);
                }
            }
        }

        // A pair of iron leaves under the stone arch. All dimensions follow the room illustration.
        void FurnaceDoors()
        {
            float u=bounds.width/100, floor=bounds.yMin, crown=bounds.yMax;
            float spring=crown-48*u;
            Color seam=new Color32(31,25,40,255), face=new Color32(72,70,86,255), rim=new Color32(145,127,124,255);
            Vector2 At(float x,float y)=>new(bounds.center.x+x*u,floor+y*u);
            Disc(At(0,42),112*u,110*u,new Color32(13,28,54,238),Color.clear);
            Disc(At(0,0),70*u,6*u,new Color32(16,12,29,245),Color.clear);
            void Arch(float radius,Color lo,Color hi){
                float r=radius*u;
                for(int i=0;i<32;i++){
                    float a=i*Mathf.PI/32,b=(i+1)*Mathf.PI/32;
                    float x=bounds.center.x-r*Mathf.Cos(a),z=bounds.center.x-r*Mathf.Cos(b);
                    Quad(new(x,floor),new(x,spring+r*Mathf.Sin(a)),new(z,spring+r*Mathf.Sin(b)),new(z,floor),lo,hi);
                }
            }
            Arch(51,seam,seam);
            Arch(48,face,rim);
            Arch(46,new Color32(49,44,65,255),face);
            Arch(43,seam,seam);
            Arch(41,new Color32(39,32,47,255),face);
            Disc(At(-22,51),50*u,47*u,new Color32(146,151,188,58),Color.clear);
            for(int j=1;j<=7;j++){
                float a=j*Mathf.PI/8;
                var pin=At(45*Mathf.Cos(a),0)+Vector2.up*(spring-floor+45*u*Mathf.Sin(a));
                Disc(pin,1.65f*u,1.65f*u,rim,seam,10);
            }
            for(int j=-2;j<=2;j++){
                float end=spring+u*Mathf.Sqrt(41*41-j*j*225);
                Box(At(j*15,0).x,floor,.8f*u,end-floor,new Color32(184,167,168,69));
                Box(At(j*15-1.5f,0).x,floor,1.5f*u,end-floor,seam);
            }
            for(int side=-1;side<=1;side+=2){
                foreach(int y in new[]{12,44}){
                    Vector2 from=At(side*49,y),to=At(side*24,y);
                    Line(from-Vector2.up*u,to-Vector2.up*u,8*u,seam);
                    Line(from,to,6*u,face);
                    Line(from+Vector2.up*2*u,to+Vector2.up*2*u,u,rim);
                    Bevel(new Rect(from.x-3*u,from.y-7*u,6*u,14*u),u,seam,rim);
                    Disc(to,4.1f*u,4.1f*u,seam,seam,14);
                    Disc(to,3.3f*u,3.3f*u,rim,face,14);
                    Disc(to,1.6f*u,1.6f*u,Brass,seam,12);
                }
                Ring(At(side*9,27),6*u,3.5f*u,seam,20);
                Ring(At(side*9,28),5*u,2*u,Brass,20);
                Disc(At(side*9,33),3*u,3*u,Brass,seam,14);
            }
            Bevel(new Rect(bounds.xMin-4*u,floor-2*u,bounds.width+8*u,5*u),u,seam,face);
            Box(bounds.xMin-2*u,floor+2*u,bounds.width+4*u,u,rim);
        }

        // Same brass, painted wood and enamel as the guild dock. The chains reach both sides of the page.
        void RestSign()
        {
            Color ink=new Color32(45,26,29,255), wood=new Color32(121,59,34,255), honey=new Color32(223,137,64,255);
            Color gold=new Color32(253,191,86,255), light=new Color32(255,241,166,255), bronze=new Color32(144,73,26,255);
            Color teal=new Color32(28,78,83,255), navy=new Color32(17,39,53,255);
            void Plate(float y,float w,float h,float cut,Color low,Color high)=>
                Bevel(new Rect(-w*.5f,y-h*.5f,w,h),cut,low,high);
            void Stud(Vector2 c,float r){
                Disc(c,r+2,r+2,ink,ink,16);
                Disc(c,r,r,gold,bronze,16);
                Disc(c+Vector2.up*r*.35f,r*.59f,r*.42f,light,gold,12);
            }
            for(int side=-1;side<=1;side+=2){
                Vector2 Link(float t)=>new(side*(199+179*t),74+28*t+45*t*t);
                // Round links seen face-on, connected by the intervening links seen on edge.
                for(int i=0;i<6;i++){
                    Vector2 a=Link(i/6f),b=Link((i+.58f)/6f);
                    void Band(float r,Color tint,float lift){
                        Vector2 x=a+Vector2.up*lift,y=b+Vector2.up*lift;
                        Line(x,y,r*2,tint);
                        Disc(x,r,r,tint,tint,16);
                        Disc(y,r,r,tint,tint,16);
                    }
                    Band(11,ink,0);
                    Band(8,bronze,0);
                    Band(7,gold,1);
                    Band(4,ink,0);
                }
                for(int i=1;i<6;i++){
                    Vector2 a=Link((i-.55f)/6f),b=Link((i+.12f)/6f);
                    Line(a,b,12,ink);
                    Line(a,b,7,bronze);
                    Line(a+Vector2.up,b+Vector2.up,4,gold);
                }
            }
            Plate(-10,554,205,27,new Color32(8,12,27,120),new Color32(8,12,27,150));
            Plate(-4,548,202,25,ink,ink);
            Plate(-3,539,193,22,wood,honey);
            Plate(0,535,179,20,bronze,light);
            Plate(0,530,174,18,ink,wood);
            Plate(0,517,163,16,bronze,gold);
            Plate(0,510,156,14,navy,teal);
            for(int side=-1;side<=1;side+=2){
                Stud(new Vector2(side*248,72),7);
                Stud(new Vector2(side*248,-72),7);
                float x=side*213;
                Quad(new(x,-10),new(x-9,5),new(x,20),new(x+9,5),gold,light);
                Line(new(side*38,-25),new(side*205,-25),1.5f,new Color32(255,213,136,138));
            }
            var seal=Vector2.up*93;
            Disc(seal,57,57,ink,ink);
            Disc(seal,53,53,gold,bronze);
            Disc(seal,48,48,teal,navy);
            Ring(seal,50,2,light);
            Ring(seal+Vector2.up*11,23,13,ink);
            Ring(seal+Vector2.up*12,20,8,gold);
            Ring(seal+Vector2.up*13,20,3,light);
            Plate(80,60,47,8,ink,ink);
            Plate(80,54,41,6,bronze,light);
            Plate(81,50,33,4,honey,gold);
            Disc(Vector2.up*85,7,7,ink,ink,20);
            Quad(new(-6,70),new(-3,83),new(3,83),new(6,70),ink,ink);
        }
    }
}
