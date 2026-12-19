using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // All glints are anchored in the coordinates of the title illustration.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DawnLight : MaskableGraphic
    {
        VertexHelper mesh;
        Rect area;
        float clock;
        const float ArtWidth=941,ArtHeight=1672;
        static readonly Color Gold=new Color32(255,197,72,255),Sun=new Color32(255,246,186,255);
        internal RectTransform LoadingBar { private get; set; }

        // Pin the main reflections to the upper facets, bell, and gold leaf.
        static readonly (Vector2 at,Color tint,float peak)[] Highlights={
            (new Vector2(383,409),new Color32(161,243,255,255),.19f),
            (new Vector2(570,408),new Color32(207,255,156,255),1.45f),
            (new Vector2(622,418),new Color32(255,238,154,255),1.97f),
            (new Vector2(705,312),new Color32(255,221,149,255),3.45f),
            (new Vector2(316,411),new Color32(255,190,134,255),4.72f),
            (new Vector2(468,400),new Color32(243,204,255,255),5.54f),
            (new Vector2(257,168),Sun,2.40f),
            (new Vector2(695,188),Sun,6.62f)
        };
        float above,below,margin;
        public void Frame(float sky,float height,float screenHeight,float side)
        {
            float scale=ArtHeight/height;
            above=scale*sky;
            below=scale*Max(0,screenHeight-height-sky);
            margin=scale*side;
            SetVerticesDirty();
        }
        void Update()
        {
            if(!GuildSettings.Motion && clock==0)return;
            clock=GuildSettings.Motion?clock+Min(Time.unscaledDeltaTime,.0667f):0;
            SetVerticesDirty();
        }
        int Point(float x,float y,Color color,float alpha=1)
        {
            int ix=mesh.currentVertCount;
            color.a*=Clamp01(alpha);
            mesh.AddVert(new Vector3(area.xMin+x*area.width/ArtWidth,area.yMax-y*area.height/ArtHeight),color,Vector2.zero);
            return ix;
        }
        void Halo(float x,float y,float w,float h,Color color,float intensity)
        {
            if(intensity<.01f)return;
            int c=Point(x,y,color,intensity);
            for(int i=0;i<=12;i++)
            {
                float a=i*PI/6;
                Point(x+w*Cos(a),y+h*Sin(a),color,0);
                if(i>0)mesh.AddTriangle(c,c+i,c+i+1);
            }
        }
        void Star(float x,float y,float r,Color color,float intensity)
        {
            if(intensity<.03f)return;
            Halo(x,y,r*1.44f,r*1.44f,color,intensity*.42f);
            int c=Point(x,y,Color.white,intensity);
            for(int i=0;i<=8;i++)
            {
                float a=i*PI*.25f;
                float d=r*((i&1)==0?1:.21f);
                Point(x+.79f*d*Cos(a),y+d*Sin(a),color,intensity);
                if(i>0)mesh.AddTriangle(c,c+i,c+i+1);
            }
        }
        void Band(float left,float right,float y0,float y1,Color start,Color end)
        {
            int a=Point(left,y0,start); Point(right,y0,start);
            Point(right,y1,end); Point(left,y1,end);
            mesh.AddTriangle(a,a+1,a+2); mesh.AddTriangle(a,a+2,a+3);
        }

        // Fade the paving into the controls. A taller screen continues the same shade
        // below the illustration, while wide screens frame the sides of the plaza.
        void FrameLight()
        {
            Color navy=new Color32(6,12,29,255);
            if(above>0)
            {
                Color blue=new Color32(15,133,234,255);
                Band(0,ArtWidth,-above-1,0,new Color32(42,159,255,255),blue);
                Band(0,ArtWidth,0,42,blue,new Color(blue.r,blue.g,blue.b,0));
            }
            float shade=Lerp(.86f,1,Clamp01(below/35));
            Color tint=navy;
            tint.a=0;
            const int slices=12;
            float start=ArtHeight*.715f;
            for(int i=1;i<=slices;i++)
            {
                Color end=navy;
                end.a=SmoothStep(0,shade,i/(float)slices);
                Band(0,ArtWidth,Lerp(start,ArtHeight,(i-1f)/slices),Lerp(start,ArtHeight,i/(float)slices),tint,end);
                tint=end;
            }
            if(below>0)Band(0,ArtWidth,ArtHeight,ArtHeight+below+1,navy,navy);
            if(margin>0)
            {
                for(int side=0;side<2;side++)
                {
                    float edge=side==0?0:ArtWidth;
                    float x=side==0?-margin:ArtWidth;
                    Band(x,x+margin,-above,ArtHeight+below,new Color32(16,66,119,255),navy);
                    Band(edge-1,edge+1,-above,ArtHeight+below,new Color32(255,212,121,236),new Color32(214,146,47,80));
                }
            }
        }

        void SignLight(float t)
        {
            foreach(var light in Highlights)
            {
                float age=Repeat(t-light.peak+3.75f,7.5f)-3.75f;
                if(Abs(age)>.71f)continue;
                float shine=SmoothStep(1,0,Abs(age)/.71f);
                float x=light.at.x+age*13,y=light.at.y-age*4;
                Halo(x,y,49,31,light.tint,.32f*shine);
                Star(x,y,10+18*shine,light.tint,shine);
                Star(x+20,y-11,9,Color.white,Max(0,1-Abs(age-.21f)*3));
            }
        }

        // A pale underside and a darker folded edge appear as each petal tumbles.
        void Blossom(Vector2 at,float radius,float angle,float alpha)
        {
            if(radius<1 || alpha<.02f)return;
            var axis=new Vector2(Cos(angle),Sin(angle))*radius;
            var side=Vector2.Perpendicular(axis)*(.13f+.55f*Abs(Cos(angle*.73f)));
            Color rose=new Color32(255,119,168,255),light=new Color32(255,230,236,255);
            int n=Point(at.x,at.y,new Color32(255,184,208,255),alpha);
            void Rim(float x,float y,Color c)
            {
                var p=at+axis*x+side*y;
                int i=Point(p.x,p.y,c,alpha);
                if(i>n+1)mesh.AddTriangle(n,i-1,i);
            }
            Rim(-1,0,rose);Rim(-.42f,-.85f,rose);Rim(.3f,-1,light);Rim(.93f,-.55f,light);
            Rim(.62f,-.06f,rose);Rim(1,.28f,light);Rim(.6f,.88f,light);
            Rim(-.13f,.9f,Color.white);Rim(-1,0,rose);
        }

        // Pre-spread the particles so a returning guest sees the full effect on frame one.
        static float Envelope(float u)=>SmoothStep(0,1,Min(u,1-u)*7);
        // Leave the sign and faces clear. The wind carries petals farther into
        // the open sky across the gate, then across the cobbles below the party.
        static float Inset(float y)
        {
            float gate=SmoothStep(1,0,Abs(y-621)/164);
            float street=SmoothStep(0,1,InverseLerp(1030,1270,y));
            return 124+247*gate+106*street;
        }
        void Petals(float t)
        {
            for(int i=0;i<14;i++)
            {
                float u=Repeat(.28f+i*.618f+t*(.084f+.007f*(i%4)),1);
                float phase=i*2.37f+t*1.65f;
                float y=506+143*u+38*Sin(phase*.7f);
                Blossom(new(84+778*u,y),5+i%5,phase,.84f*Envelope(u));
            }
            for(int i=0;i<34;i++)
            {
                float depth=Repeat(.32f+i*.382f,1);
                float u=Repeat(i*.732f+.22f+t*(.055f+.051f*depth),1);
                float turn=i*2.27f+t*(1.57f+.24f*(i%4));
                float y=-20+1482*u+15*Sin(turn);
                float drift=.46f+.23f*Sin(turn*.62f)+.19f*Sin(.92f*t-8*u+i);
                float x=25+Inset(y)*drift;
                if((i&1)==0)x=ArtWidth-x;
                float r=8+15*depth*depth;
                Blossom(new(x,y),r,turn,Envelope(u)*(.72f+.28f*depth));
            }
        }

        // Small lights rise from the flower boxes and sunlit paving.
        void Fireflies(float t,bool loading)
        {
            for(int i=0;i<58;i++)
            {
                float phase=2.4f*i;
                float u=Repeat(t*(.108f+.018f*(i%5))+.618f*i,1);
                float y=Repeat(1430*Repeat(.77f+i*.414f,1)-231*u,1430);
                float x=16+Inset(y)*(.53f+.26f*Cos(phase)+.19f*Sin(phase+u*6));
                if((i&1)==0)x=ArtWidth-x;
                float pulse=.67f+.33f*Sin(phase+3*t);
                float a=Envelope(u)*pulse*Clamp01(Min(y,1430-y)/60);
                float size=(2.6f+i%4)*(loading?1.32f:1);
                Halo(x,y,size*4,size*4,Gold,.54f*a);
                Halo(x,y,size,size,Sun,a);
                if(i%3==0)Star(x,y,size*2.85f,Sun,a);
            }
        }

        static readonly Color32[] Facets={
            new(255,122,75,255),new(75,236,255,255),new(224,141,255,255),
            new(178,255,62,255),new(255,210,61,255)
        };
        // Reflected flecks escape the lower edge of each stone, into the sky above the gate.
        void GemDust(float t,bool loading)
        {
            for(int i=0;i<20;i++)
            {
                int gem=i%5;
                float phase=i*2.39f;
                float u=Repeat(.618f*i+t*(.42f+.046f*(i%4)),1);
                float x=323+78*gem+(8+32*u)*Sin(phase+2.2f*u);
                float y=464+u*(62+24*Cos(phase))+8*Sin(phase+u*3);
                float a=Sin(PI*u);
                float r=(loading?5.4f:4.1f)*(1+.35f*Sin(t*5+phase));
                Halo(x,y,r*3.3f,r*3.3f,Facets[gem],.8f*a);
                if(i%3==0)Star(x,y,r*2.3f,Color.white,a);
                else Halo(x,y,r,r,Color.white,a);
            }
        }

        // Track the real fill edge, including on taller screens where the rail
        // sits below the illustration. Keep the sparks in the gap between labels.
        void LoadingSparks(float t)
        {
            var rect=LoadingBar.rect;
            Vector3 end=rectTransform.InverseTransformPoint(LoadingBar.TransformPoint(new Vector2(rect.xMax,rect.center.y)));
            float scale=ArtWidth/area.width;
            float x=(end.x-area.xMin)*scale,y=(area.yMax-end.y)*scale;
            Halo(x,y,53,28,Gold,.8f);
            Star(x,y,24+4*Sin(8*t),Sun,1);
            for(int i=0;i<25;i++)
            {
                float u=Repeat(i*.618f+t*(.92f+.13f*(i%4)),1);
                float dx=Min(rect.width,98)*(i%5==0?.17f:-1)*u;
                float dy=(10+u*(12+i%8))*(i%2==0?1:-1);
                float a=Sin(PI*u);
                if(i%4==0)Star(x+dx,y+dy,7,Sun,a);
                else Halo(x+dx,y+dy,4,4,Sun,a);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();mesh=vh;area=rectTransform.rect;
            FrameLight();
            if(GuildSettings.Motion && area.width>0)
            {
                bool loading=LoadingBar && LoadingBar.gameObject.activeInHierarchy;
                Fireflies(clock,loading);
                SignLight(clock);
                GemDust(clock,loading);
                Petals(clock);
                if(loading)LoadingSparks(clock);
            }
            mesh=null;
        }
    }
}
