using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        void Waterline()
        {
            // Shade only the foreground. The meadow remains visible between the two controls.
            void Stop(float a,float b,byte from,byte to)
            {
                float y=bounds.yMin+a*bounds.height,z=bounds.yMin+b*bounds.height;
                Quad(new(bounds.xMin,y),new(bounds.xMin,z),new(bounds.xMax,z),new(bounds.xMax,y),
                    new Color32(66,40,19,from),new Color32(66,40,19,to));
            }
            Stop(0,.39f,65,108);
            Stop(.39f,.54f,108,86);
            Stop(.54f,.81f,86,24);
            Stop(.81f,1,24,0);
        }

        // Smaller actions retain the brass edge, leaving the large ornaments to the departure button.
        void BrassFace()
        {
            float r=Mathf.Min(19,Mathf.Min(bounds.width,bounds.height)*.245f);
            var line=new Color32(91,51,32,255);
            RoundedPanel(bounds,r,line,line,line);
            var rim=Inset(2);
            RoundedPanel(rim,r-2,new Color32(177,88,33,255),new Color32(255,245,193,255),new Color32(255,225,150,255));
            var panel=Inset(4);
            panel.yMin+=Mathf.Min(4,bounds.height*.05f);
            RoundedPanel(panel,r-4,new Color32(255,167,40,255),new Color32(255,232,132,255),new Color32(255,204,77,255));
            if(panel.width>110)
                Box(panel.xMin+r,panel.yMax-1,Mathf.Min(49,panel.width*.27f),2,new Color32(255,250,214,221));
        }

        void RedFace()
        {
            float r=Mathf.Min(19,Mathf.Min(bounds.width,bounds.height)*.245f);
            var edge=new Color32(105,43,39,255);
            RoundedPanel(bounds,r,edge,edge,edge);
            RoundedPanel(Inset(2),r-2,new Color32(131,44,42,255),new Color32(255,207,148,255),new Color32(239,155,110,255));
            var face=Inset(4);
            face.yMin+=Mathf.Min(4,bounds.height*.05f);
            RoundedPanel(face,r-4,new Color32(161,47,51,255),new Color32(218,81,70,255),new Color32(196,66,63,255));
            if(face.width>110)
                Box(face.xMin+r,face.yMax-1,Mathf.Min(49,face.width*.27f),2,new Color32(255,229,176,205));
        }

        void Enamel(bool selected)
        {
            float r=Mathf.Min(16,Mathf.Min(bounds.width,bounds.height)*.25f);
            var edge=selected?new Color32(233,189,113,255):new Color32(71,92,105,255);
            RoundedPanel(bounds,r,selected?Brass:new Color32(22,34,49,255),edge,edge);
            float weight=selected?2.25f:1.5f;
            RoundedPanel(Inset(weight),r-weight,selected?new Color32(32,66,77,255):new Color32(42,59,77,255),
                selected?new Color32(64,115,119,255):new Color32(67,88,103,255),
                selected?new Color32(50,86,102,255):new Color32(57,73,95,255));
        }

        void Departure()
        {
            // The raised edge and the dark lower lip follow the same cut as the brass map pin.
            var r=bounds;
            r.y-=4;
            RoundedPanel(r,33,new Color32(24,23,33,131),Color.clear,Color.clear);
            var rim=new Color32(79,45,33,255);
            RoundedPanel(bounds,32,rim,rim,rim);
            RoundedPanel(Inset(3),29,new Color32(164,77,29,255),new Color32(255,245,182,255),new Color32(255,219,127,255));
            r=Inset(5);r.yMin+=6;
            RoundedPanel(r,25,new Color32(241,134,31,255),new Color32(255,229,142,255),new Color32(255,201,77,255));
            r=Inset(8);r.yMin+=6;
            RoundedPanel(r,22,new Color32(255,190,47,255),new Color32(255,246,181,255),new Color32(255,218,108,255));
            r=Inset(10);r.yMin+=6;
            RoundedPanel(r,20,new Color32(255,172,37,255),new Color32(255,228,115,255),new Color32(255,197,64,255));
            var p=r.center;
            Disc(p,122,37,new Color32(255,248,152,144),new Color32(255,231,100,0));
            var shine=new Color32(255,252,212,220);
            Line(new(r.xMin+22,r.yMax+1),new(r.xMin+73,r.yMax+1),3,shine);
            Line(new(r.xMin+79,r.yMax+1),new(r.xMin+89,r.yMax+1),3,shine);
            foreach(int side in new[]{-1,1}){
                Vector2 at=p+Vector2.right*(side*(r.width*.5f-28));
                Disc(at,9,12,new Color32(211,113,36,255),new Color32(218,115,34,255),4);
                Disc(at+Vector2.up,5,8,shine,shine,4);
            }
        }

        void RouteFlag()
        {
            Vector2 P(float x,float y)=>bounds.center+new Vector2(x,y)*(bounds.width/60);
            var inkLine=new Color32(67,37,31,255);
            var p=P(-10,-18);
            Disc(p,24,8,new Color32(14,21,27,205),new Color32(14,21,27,0));
            Line(p,P(-10,24),8,inkLine);
            Line(p,P(-10,24),4,Brass);
            Quad(P(-10,-4),P(-10,24),P(25,22),P(17,7),inkLine,inkLine);
            Quad(P(-9,-6),P(-8,13),P(17,12),P(23,-2),inkLine,inkLine);
            var red=new Color32(215,54,58,255);
            Quad(P(-7,-2),P(-7,21),P(19,19),P(13,7),red,new Color32(255,125,76,255));
            Quad(P(-7,-2),P(-7,10),P(13,7),P(17,1),red,red);
            Disc(P(3,9),5,7,Paper,Paper,4);
            Disc(P(-10,25),6,6,inkLine,inkLine,16);
            Disc(P(-10,25),3,3,Paper,Brass,16);
        }

        void Cog()
        {
            var c=bounds.center;
            float r=bounds.width*.49f;
            var edge=new Color32(52,35,43,255);
            var shade=new Color32(153,77,31,255);
            void Gear(float size,float tooth,Color tint)
            {
                for(int i=0;i<8;i++){
                    float a=i*Mathf.PI/4;
                    var spoke=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    Line(c+spoke*.54f,c+spoke*size,tooth*r,tint);
                }
                Disc(c,r*(size-.21f),r*(size-.21f),tint,tint,24);
            }
            Gear(1,.42f,edge);
            Gear(.92f,.27f,shade);
            Gear(.88f,.26f,Brass);
            Ring(c,r*.58f,r*.08f,Paper);
            Disc(c,r*.46f,r*.46f,shade,edge,20);
            Disc(c,r*.36f,r*.36f,new Color32(72,181,172,255),GuildTheme.Sea,16);
            Line(c+new Vector2(-.15f,-.15f)*r,c+new Vector2(.15f,.15f)*r,.09f*r,Paper);
        }

        void Waypoint()
        {
            var p=bounds.center;
            float r=bounds.width*.5f;
            Disc(p-Vector2.up*3,r,r,new Color32(26,27,38,224),new Color32(24,22,28,188));
            Disc(p,r,r,new Color32(255,203,101,255),new Color32(255,232,165,255));
            Ring(p,r-3,4,new Color32(104,62,39,255),48);
            Ring(p,r-7,1.8f,Brass,48);
        }

        void SealCheck()
        {
            var c=bounds.center;
            float r=bounds.width*.5f;
            Disc(c,r,r,ink,ink);
            Ring(c,r-3,1.5f,new Color32(255,248,201,148));
            var start=c+new Vector2(-.47f,-.01f)*r;
            var corner=c+new Vector2(-.11f,-.35f)*r;
            var end=c+new Vector2(.52f,.36f)*r;
            Line(start,corner,.20f*r,Paper);
            Line(corner,end,.20f*r,Paper);
            Disc(corner,.1f*r,.1f*r,Paper,Paper,10);
        }

        // Illustrated shortcuts share the dark linework and warm materials of the sealer and trunk.
        void GuildHall()
        {
            float u=bounds.width/100f;
            Vector2 P(float x,float y)=>bounds.center+new Vector2(x,y)*u;
            var edge=new Color32(59,36,34,255);
            var trim=new Color32(157,76,40,255);
            var sun=new Color32(255,212,106,255);
            var slate=new Color32(28,88,101,255);
            var sea=new Color32(86,182,170,255);
            void Board(float x,float y,float w,float h,Color col)
            {
                var p=P(x,y);Box(p.x,p.y,w*u,h*u,col);
            }
            void Roof(float x,float y,float w,float height)
            {
                var tip=P(x,y+height);
                Quad(P(x-w,y),tip,tip,P(x+w,y),slate,sea);
                foreach(int side in new[]{-1,1}){
                    var foot=P(x+w*side,y);
                    Line(foot,tip,8*u,edge);
                    Line(foot,tip,3*u,sea);
                    Line(foot,P(x+side*(w-5),y+height*5/w),4*u,sun);
                }
                Disc(tip,4*u,4*u,edge,edge,10);
            }
            Board(-2,23,4,26,edge);
            Quad(P(1,33),P(1,49),P(28,45),P(21,33),edge,edge);
            Quad(P(2,36),P(2,46),P(22,43),P(19,36),new Color32(203,58,56,255),new Color32(255,118,75,255));
            Board(-41,-38,82,40,edge);
            Board(-37,-31,74,31,sun);
            Quad(P(-49,-8),P(-33,16),P(33,16),P(49,-8),edge,edge);
            Quad(P(-43,-4),P(-31,12),P(31,12),P(43,-4),slate,sea);
            foreach(int side in new[]{-1,1}){
                Board(side*29-6,-26,12,15,trim);
                Board(side*29-3,-22,6,9,Paper);
            }
            Board(-21,-38,42,49,edge);
            Board(-17,-34,34,42,Paper);
            Roof(0,5,31,26);
            Quad(P(-20,4),P(0,22),P(0,22),P(20,4),Paper,sun);
            Disc(P(0,9),8*u,8*u,trim,edge,16);
            Disc(P(0,9),5*u,6*u,Paper,sun,4);
            Disc(P(0,-14),12*u,12*u,edge,edge,18);
            Board(-12,-37,24,24,edge);
            Disc(P(0,-14),9*u,9*u,slate,slate,16);
            Board(-9,-33,18,20,slate);
            Board(-1,-33,2,23,edge);
            Board(-23,-42,46,7,edge);
            Board(-20,-39,40,3,sun);
            Disc(P(-5,-20),2*u,2*u,sun,sun,8);
            Disc(P(5,-20),2*u,2*u,sun,sun,8);
        }

        void ChallengeCup()
        {
            float u=bounds.width/100;
            Vector2 P(float x,float y)=>bounds.center+new Vector2(x,y)*u;
            var edge=new Color32(69,37,32,255);
            var gold=new Color32(223,127,33,255);
            var lemon=new Color32(255,217,81,255);
            var gloss=new Color32(255,246,169,255);
            void Cup(float w,float y,float topWidth,float top,Color from,Color to)=>
                Quad(P(-w,y),P(-topWidth,top),P(topWidth,top),P(w,y),from,to);
            foreach(int side in new[]{-1,1}){
                var handle=P(28*side,17);
                Ring(handle,21*u,12*u,edge,24);
                Ring(handle,18*u,5*u,lemon,24);
                Quad(P(22*side,1),P(31*side,8),P(43*side,-28),P(30*side,-22),edge,edge);
                Quad(P(24*side,1),P(30*side,5),P(39*side,-21),P(32*side,-18),
                    new Color32(162,39,61,255),new Color32(243,67,74,255));
            }
            Cup(21,-30,8,-9,edge,edge);
            Cup(15,-28,5,-10,gold,lemon);
            Cup(31,-43,25,-25,edge,edge);
            Cup(26,-39,22,-29,new Color32(33,59,79,255),new Color32(55,113,123,255));
            Cup(13,-38,13,-30,gold,gloss);
            Cup(11,-16,25,-2,edge,edge);
            Cup(25,-2,34,39,edge,edge);
            Cup(11,-12,22,0,gold,gold);
            Cup(22,0,30,36,gold,lemon);
            Cup(36,30,36,43,edge,edge);
            Cup(33,33,33,40,lemon,gloss);
            Line(P(-22,28),P(-18,8),5*u,gloss);
            Disc(P(0,12),15*u,15*u,gold,new Color32(182,82,24,255),24);
            Disc(P(0,12),12*u,15*u,Paper,lemon,4);
            Disc(P(0,12),7*u,10*u,new Color32(152,244,237,255),new Color32(33,111,139,255),4);
        }
    }
}
