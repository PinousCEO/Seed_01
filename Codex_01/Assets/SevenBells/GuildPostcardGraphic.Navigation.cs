using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        // Cream paper, a burnished edge and the blue-green braid on the plaza roofs.
        internal static readonly Color32 WalnutInk=new(82,46,26,255), IvoryType=new(255,249,213,255);
        internal static readonly Color32 Tide=new(14,82,88,255);
        static readonly Color32
            Leather=new(105,55,25,255), BronzeEdge=new(162,89,34,255),
            SunGold=new(255,209,102,255), BrightEdge=new(255,244,174,255),
            Lagoon=new(34,142,142,255);

        void Header()
        {
            Vellum(25);
        }

        void PlazaMenu()
        {
            // Three gilt tiles with a small ruby in the open corner.
            Vector2 c=bounds.center;
            for(int i=0;i<3;i++){
                Vector2 p=c+new Vector2(i==2?12:-12,i==0?11:-13);
                Rect Tile(float r)=>new(p.x-r,p.y-r,2*r,2*r);
                RoundedPanel(Tile(12),5,Leather,Leather,Leather);
                RoundedPanel(Tile(10.5f),4,BronzeEdge,BrightEdge,SunGold);
                RoundedPanel(Tile(8.5f),3,Tide,Lagoon,Tide);
                RoundedPanel(Tile(6.8f),2,new Color32(232,140,44,255),IvoryType,SunGold);
                Box(p.x-5,p.y+3,6,2,IvoryType);
            }
            var ruby=c+new Vector2(12,12);
            Disc(ruby,14,14,Leather,Leather,4);
            Disc(ruby,12,12,SunGold,BrightEdge,4);
            Disc(ruby,9,9,new Color32(255,122,78,255),new Color32(166,34,57,255),4);
            Disc(ruby+new Vector2(-1,2),4,5,IvoryType,new Color32(255,178,109,255),4);
        }

        void SettingsPaper()
        {
            Vellum(32);
            // The crest sits astride a blue-green band sewn into the top of the paper.
            var band=Inset(6.5f);
            band.yMin=bounds.yMax-120;
            RoundedPanel(band,25,Tide,Lagoon,new Color32(23,107,118,255));
            Box(band.xMin,band.yMin,band.width,26,Tide);
            Box(band.xMin,band.yMin-3,band.width,4,BronzeEdge);
            Box(band.xMin,band.yMin,band.width,3,SunGold);
            Box(band.xMin,band.yMin+9,band.width,1.5f,new Color32(255,227,141,172));
            var c=bounds.center;
            for(int side=-1;side<=1;side+=2){
                Vector2 edge=new(c.x+side*111,bounds.yMax-72);
                Line(edge,edge+Vector2.right*(side*128),1.5f,new Color32(255,233,156,182));
                Disc(edge,6,9,SunGold,SunGold,4);
                Disc(edge+Vector2.up,3,5,IvoryType,IvoryType,4);
                Disc(edge+Vector2.right*(side*15),3,4,BrightEdge,SunGold,4);
                var pin=new Vector2(c.x+side*(bounds.width*.5f-29),band.yMax-23);
                Disc(pin,6,6,Leather,Tide,16);
                Disc(pin+Vector2.up,4.5f,4.5f,BrightEdge,BronzeEdge,16);
            }
        }

        // A fine brass rule extending from the section name to the edge of the page.
        void SettingsRule()
        {
            var c=bounds.center;
            var gilding=new Color32(202,135,58,206);
            Box(bounds.xMin,c.y-1,bounds.width-5,2,gilding);
            var tip=new Vector2(bounds.xMax-5,c.y);
            Disc(tip,5,7,gilding,BronzeEdge,4);
            Disc(tip,2.5f,4,BrightEdge,SunGold,4);
        }

        void MotionBadge()
        {
            RoundedPanel(bounds,10,Leather,BronzeEdge,Leather);
            RoundedPanel(Inset(1),9,BronzeEdge,BrightEdge,SunGold);
            RoundedPanel(Inset(2.5f),8,new Color32(9,51,55,255),Lagoon,Tide);
            var c=bounds.center;
            void Twinkle(Vector2 p,float size){
                for(int i=0;i<4;i++){
                    var v=i==0?Vector2.up:i==1?Vector2.right:i==2?Vector2.down:Vector2.left;
                    var w=new Vector2(v.y,-v.x);
                    Quad(p,p+v*size,p+(v+w)*(size*.25f),p+w*size,SunGold,BrightEdge);
                }
            }
            Twinkle(c+new Vector2(5,1),13);
            Twinkle(c+new Vector2(-10,8),5);
            Twinkle(c+new Vector2(-9,-7),7);
        }

        void BrassKnob()
        {
            Vector2 p=bounds.center;
            float r=Mathf.Min(bounds.width,bounds.height)*.5f;
            Disc(p-Vector2.up*2,r,r,Leather,new Color32(88,48,18,110));
            Disc(p,r,r,Leather,Leather);
            Disc(p,r-1.5f,r-1.5f,BrightEdge,BronzeEdge);
            Disc(p+Vector2.up,r-3,r-3,SunGold,BrightEdge);
            Disc(p,r-6,r-6,Tide,Leather);
            Disc(p,r-7.5f,r-7.5f,new Color32(87,228,203,255),Tide);
            Disc(p+new Vector2(-3,4),3,2,IvoryType,new Color32(255,255,206,82),14);
        }

        void SwitchTrack(bool active)
        {
            float r=bounds.height*.5f;
            RoundedPanel(bounds,r,Leather,Leather,Leather);
            RoundedPanel(Inset(1.5f),r-1.5f,BronzeEdge,BrightEdge,SunGold);
            if(active)RoundedPanel(Inset(4),r-4,Tide,Lagoon,Tide);
            else RoundedPanel(Inset(4),r-4,new Color32(109,58,34,255),BronzeEdge,Leather);
        }

        void Choice(bool selected)
        {
            var lip=bounds;
            lip.y-=2;
            RoundedPanel(lip,16,BronzeEdge,BronzeEdge,BronzeEdge);
            RoundedPanel(bounds,16,Leather,BronzeEdge,Leather);
            RoundedPanel(Inset(1.5f),14.5f,new Color32(245,171,76,255),BrightEdge,SunGold);
            if(selected){
                RoundedPanel(Inset(4),12,Tide,Tide,Tide);
                RoundedPanel(Inset(6),10,Tide,Lagoon,new Color32(27,114,117,255));
                var c=new Vector2(bounds.xMin+31,bounds.center.y);
                Line(c+new Vector2(-9,0),c+new Vector2(-2,-7),5,SunGold);
                Line(c+new Vector2(-5,-7),c+new Vector2(10,8),5,BrightEdge);
            }else{
                RoundedPanel(Inset(4),12,new Color32(255,220,157,255),new Color32(255,252,225,255),IvoryType);
            }
        }


        void SettingsBezel()
        {
            var cast=bounds;
            cast.y-=4;
            var shade=new Color32(56,29,12,138);
            RoundedPanel(cast,41,shade,shade,shade);
            RoundedPanel(bounds,41,Leather,Leather,Leather);
            RoundedPanel(Inset(2),39,BronzeEdge,BrightEdge,SunGold);
            RoundedPanel(Inset(5),36,new Color32(242,174,60,255),SunGold,BrightEdge);
            RoundedPanel(Inset(7),34,new Color32(9,53,66,255),Tide,Tide);
            RoundedPanel(Inset(9),32,Tide,Lagoon,new Color32(29,112,122,255));
        }

        void Rule(Vector2 center,float height)
        {
            var stroke=new Color32(183,111,42,150);
            Box(center.x-.75f,center.y-height,1.5f,height*2,stroke);
            Disc(center,4,6,new Color32(211,139,57,255),new Color32(188,117,41,255),4);
            Disc(center+Vector2.up,2,3,BrightEdge,SunGold,4);
        }

        void FooterFade()
        {
            Quad(bounds.min, new(bounds.xMin,bounds.yMax), bounds.max, new(bounds.xMax,bounds.yMin),
                new Color32(53,23,14,92),new Color32(70,42,22,0));
        }

        void Vellum(float radius)
        {
            var cast=bounds;
            cast.y-=5;
            var shade=new Color32(62,30,9,129);
            RoundedPanel(cast,radius,shade,shade,shade);
            RoundedPanel(bounds,radius,Leather,Leather,Leather);
            RoundedPanel(Inset(2),radius-2,BronzeEdge,BrightEdge,SunGold);
            RoundedPanel(Inset(5),radius-5,new Color32(226,166,79,255),BronzeEdge,BronzeEdge);
            RoundedPanel(Inset(6.5f),radius-6.5f,new Color32(248,214,152,255),
                new Color32(255,250,224,255),new Color32(255,244,204,255));
        }

        void Dock()
        {
            Vellum(21);
            const int tabs=7;
            float cell=bounds.width/tabs;
            for(int i=1;i<tabs;i++)Rule(new(bounds.xMin+i*cell,bounds.center.y),24);
        }

        void Selection()
        {
            // A gilded fabric bookmark falls slightly below the paper edge.
            void Tab(float inset,float lift,Color low,Color high)
            {
                float left=bounds.xMin+inset,right=bounds.xMax-inset;
                float bottom=bounds.yMin-6+lift,top=bounds.yMax+3-lift;
                float x=bounds.center.x;
                var mid=Color.Lerp(low,high,.095f);
                Quad(new(left,bottom+10),new(left,top),new(right,top),new(right,bottom+10),mid,high);
                Quad(new(left,bottom),new(left,bottom+10),new(x,bottom+10),new(x,bottom+10),low,mid);
                Quad(new(right,bottom),new(x,bottom+10),new(x,bottom+10),new(right,bottom+10),low,mid);
            }
            Tab(6,0,Leather,BronzeEdge);
            Tab(7.5f,1.5f,SunGold,BrightEdge);
            Tab(10,4,Tide,Lagoon);
            var stitch=new Color32(255,228,145,152);
            for(int i=0;i<2;i++){
                float edge=i==0?bounds.xMin+13:bounds.xMax-14;
                Box(edge,bounds.yMin+3,1,bounds.height-7,stitch);
            }
            Disc(bounds.center+Vector2.up*15,38,36,new Color32(255,243,150,86),new Color32(255,230,126,0));
        }

        void PartyFlag()
        {
            var shadow=bounds;
            shadow.y-=3;
            Bevel(shadow,12,new Color32(50,24,10,120),new Color32(50,24,10,70));
            Bevel(bounds,12,Leather,Leather);
            Bevel(Inset(1.5f),11,SunGold,BrightEdge);
            Bevel(Inset(3.5f),10,Tide,new Color32(26,112,114,255));
            for(int i=0;i<2;i++){
                float x=i==0?bounds.xMin+19:bounds.xMax-19;
                var p=new Vector2(x,bounds.yMax-6);
                Disc(p,5.6f,5.6f,Leather,Leather,12);
                Disc(p,4.3f,4.3f,BrightEdge,BronzeEdge,12);
                Box(x-3,p.y,6,24,Leather);
                Box(x-2,p.y,4,24,SunGold);
                Box(x-1.5f,p.y,1.5f,23,BrightEdge);
            }
        }

        void GuildTag()
        {
            Bevel(bounds,10,Leather,Leather);
            Bevel(Inset(1.5f),9,SunGold,BrightEdge);
            Bevel(Inset(3),8,Tide,new Color32(22,105,108,255));
        }

        // A continuous gradient across the tray keeps the seven illustrated emblems on one surface.
        void RoundedPanel(Rect r, float radius, Color bottom, Color topLeft, Color topRight)
        {
            const int steps = 8;
            int first = mesh.currentVertCount;
            void Vertex(Vector2 p)
            {
                var top = Color.Lerp(topLeft, topRight, (p.x-r.xMin) / r.width);
                mesh.AddVert(p, Color.Lerp(bottom, top, (p.y-r.yMin) / r.height), Vector2.zero);
            }
            Vertex(r.center);
            for (int corner = 0; corner < 4; corner++)
            {
                float x = corner == 0 || corner == 3 ? r.xMax-radius : r.xMin+radius;
                float y = corner < 2 ? r.yMax-radius : r.yMin+radius;
                for (int step = 0; step <= steps; step++)
                {
                    float angle = (corner + (float)step / steps) * Mathf.PI / 2;
                    Vertex(new Vector2(x + Mathf.Cos(angle)*radius, y + Mathf.Sin(angle)*radius));
                }
            }
            const int count = 4*(steps+1);
            for (int i = 0; i < count; i++)
                mesh.AddTriangle(first, first+1+(i+1)%count, first+1+i);
        }
    }
}
