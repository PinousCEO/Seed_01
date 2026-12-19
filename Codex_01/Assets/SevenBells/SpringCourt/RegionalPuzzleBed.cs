using UnityEngine;

namespace SevenBells
{
    internal static partial class BuoyGeometry
    {
        // Coordinates follow the puzzle camera: x/y span the board and smaller z is nearer the gems.
        internal sealed class RegionalBed
        {
            readonly int region;
            readonly Color ground,stone,light,metal,accent;
            Surface s;
            static readonly int[] Ground={0,0x473237,0x253D59,0x83583B,0x435E7B,0x364B42,0x463B35,0x413746,0x614723,0x285658,0x384B53,0x375D58,0x675241,0x353E4C,0x45563B,0x565452,0x41415A,0x3F3B51,0x504054,0x253344};
            static readonly int[] Face={0,0x684545,0x3B566F,0xAD8054,0x638499,0x55705B,0x816746,0x6F5660,0x927044,0x487C78,0x6D6156,0x57918B,0x997C56,0x625B55,0x736953,0x8C775F,0x5F647D,0x66627E,0x786478,0x465374};
            static readonly int[] Trim={0,0xCE875D,0xC0B6A0,0xDABC80,0xAACFDC,0xA3A877,0xD0A05D,0xC0A77A,0xDAAF61,0xD3B57D,0xBE955D,0xAEC6A7,0xD3AF79,0xA3AFAC,0xC0A270,0xC3AF8B,0xD5B794,0xB8ABB5,0xC7AD83,0xD6B577};
            static readonly int[] Accent={0,0xF58E4D,0xAFBDE4,0xDDA76D,0xC6E8F1,0xA2C079,0xF2C273,0xCB9298,0xF2BF54,0xE69878,0xFFCA7E,0xCAB7DD,0xC77C69,0xE8B75E,0xDB8B73,0xDAD1A6,0xC193B5,0x99D0CB,0xD399B4,0xAEB8E9};
            static Color C(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            static Vector2 P(float x,float y)=>new Vector2(x,y);
            public RegionalBed(int id,WorkshopDungeon site=null)
            {
                region=id;
                (int shade,int face,int rim,int inlay)=site?.Materials ?? (Ground[id],Face[id],Trim[id],Accent[id]);
                ground=C(shade);stone=C(face);metal=C(rim);accent=C(inlay);light=Color.Lerp(stone,metal,.45f);
            }
            public Color BaseColor=>ground;
            static Color Mix(Color a,Color b,float t)=>Color.Lerp(a,b,t);

            void Relief(Vector2 center,Vector2[] rim,float z,float depth,Color top,float bevel=.07f)
            {
                int count=rim.Length,first=s.Point(new Vector3(center.x,center.y,z),Vector2.zero,top);
                for(int i=0;i<count;i++){
                    var v=rim[i];var inner=center+v*(1-bevel);
                    Color edge=Mix(top,v.x-v.y>0?ground:metal,v.x-v.y>0?.40f:.28f);
                    s.Point(new Vector3(inner.x,inner.y,z),Vector2.zero,Mix(top,v.y-v.x>0?metal:ground,.09f));
                    s.Point(new Vector3(center.x+v.x,center.y+v.y,z+depth*.48f),Vector2.zero,edge);
                    s.Point(new Vector3(center.x+v.x,center.y+v.y,z+depth),Vector2.zero,Mix(ground,top,.20f));
                }
                for(int j=0;j<count;j++){
                    int a=first+1+j*3,b=first+1+(j+1)%count*3;
                    s.Tri(first,a,b);s.Quad(a,a+1,b+1,b);s.Quad(a+1,a+2,b+2,b+1);}
            }

            void Tile(Vector2 at,float w,float h,float z,Color color,float corner=.06f,float angle=0)
            {
                float x=w*.5f,y=h*.5f,k=Mathf.Min(corner,Mathf.Min(x,y)*.55f);
                var pts=new[]{P(-x+k,-y),P(x-k,-y),P(x,-y+k),P(x,y-k),P(x-k,y),P(-x+k,y),P(-x,y-k),P(-x,-y+k)};
                var rotation=Quaternion.Euler(0,0,angle);
                for(int j=0;j<pts.Length;j++)pts[j]=rotation*pts[j];
                Relief(at,pts,z,.096f,color);
            }

            void Disc(Vector2 at,float rx,float ry,int sides,float z,Color color,float rotation=0)
            {
                var rim=new Vector2[sides];
                for(int j=0;j<sides;j++){float a=rotation+j*2*Mathf.PI/sides;rim[j]=P(rx*Mathf.Cos(a),ry*Mathf.Sin(a));}
                Relief(at,rim,z,.095f,color,.13f);
            }

            void Bar(Vector2 a,Vector2 b,float width,float z,Color color)
            {
                var v=b-a;
                Tile((a+b)*.5f,v.magnitude+width*.3f,width,z,color,width*.24f,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
            }

            void Leaf(Vector2 p,float length,float width,float angle,float z,Color tone)
            {
                float a=angle*Mathf.Deg2Rad;var u=P(Mathf.Cos(a),Mathf.Sin(a));var v=P(-u.y,u.x);
                var shape=new[]{-u*length*.48f,u*(-length*.15f)+v*width,u*length*.50f,u*(-length*.035f)-v*width};
                Relief(p,shape,z,.13f,tone,.19f);
                Bar(p-u*length*.26f,p+u*length*.30f,.013f,z-.012f,light);
            }

            void Cluster(Vector2 p,float size,float z)
            {
                for(int j=-1;j<=1;j++){
                    var d=P(j*.19f,j==0?.42f:.21f)*size;
                    Leaf(p+d*.5f,d.magnitude+.12f,.078f*size,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,z-Mathf.Abs(j)*.012f,j==0?accent:light);}
            }

            void Gear(Vector2 p,float r,float z)
            {
                for(int j=0;j<12;j++){
                    float a=j*Mathf.PI/6;var u=P(Mathf.Cos(a),Mathf.Sin(a));Bar(p+u*r*.80f,p+u*r,r*.24f,z,metal);}
                Disc(p,r*.88f,r*.88f,24,z-.012f,metal);
                Disc(p,r*.67f,r*.67f,24,z-.025f,ground);
                for(int j=0;j<5;j++){
                    float a=j*2*Mathf.PI/5;Bar(p,p+P(Mathf.Cos(a),Mathf.Sin(a))*r*.69f,r*.12f,z-.037f,light);}
                Disc(p,r*.22f,r*.22f,12,z-.06f,accent);
            }

            // Continuous relief sampled by the regional surface shader. The narrow
            // upper and lower banks leave room for the first and last rows of runes.
            public Mesh Terrain(float width, float height,Texture art)
            {
                Rect crop=WatermillArt.Cover(art,width/height,.62f,.5f);
                const int columns=72, rows=48;
                var bed=new Surface();
                for(int row=0;row<=rows;row++)
                {
                    float v=(float)row/rows;
                    // Keep painted parapets outside the grid even when the UI has a taller margin.
                    float y=v < .125f ? Mathf.Lerp(-height*.5f,-2.48f,v/.125f)
                        : v > .875f ? Mathf.Lerp(2.48f,height*.5f,(v-.875f)/.125f)
                        : Mathf.Lerp(-2.48f,2.48f,(v-.125f)/.75f);
                    for(int col=0;col<=columns;col++)
                    {
                        float u=(float)col/columns;
                        float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                        float bank=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.18f,edge));
                        Vector2 uv=region==9
                            ? new Vector2(crop.x+crop.width*u,crop.y+crop.height*(y/height+.5f))
                            : new Vector2(u,v);
                        int i=bed.Point(new Vector3((u-.5f)*width,y,1.06f-bank*.27f),uv,Color.white);
                        if(col>0 && row>0)bed.Quad(i-columns-2,i-columns-1,i,i-1);
                    }
                }
                return bed.Finish(RaidCodex.Routes[region]+" Puzzle Relief");
            }

            public Mesh VaultLattice()
            {
                s=new Surface();
                Color oak=C(0x71512e),gold=C(0xae8543);
                for(int x=-3;x<=3;x++)
                    Bar(P(x,-2.49f),P(x,2.49f),.039f,.64f,oak);
                for(int y=0;y<=5;y++)
                    Bar(P(-3,y-2.5f),P(3,y-2.5f),.043f,.62f,oak);
                for(int x=-3;x<=3;x++)
                for(int y=0;y<=5;y++)
                    Disc(P(x,y-2.5f),.035f,.035f,8,.60f,gold);
                return s.Finish("Vault timber lattice");
            }

            public Mesh VaultSetting()
            {
                s=new Surface();
                var shadow=C(0x112a22);var bronze=C(0x856439);var gilt=C(0xd3a75e);
                Disc(P(.018f,-.040f),.425f,.426f,32,.13f,shadow);
                Disc(Vector2.zero,.405f,.405f,40,.09f,bronze);
                Disc(Vector2.zero,.387f,.387f,40,.063f,gilt);
                Disc(Vector2.zero,.371f,.372f,40,.036f,C(0x263d32));
                Disc(P(0,-.01f),.326f,.332f,32,.014f,shadow);
                return s.Finish("Recessed brass collet");
            }

            public Mesh Rack()
            {
                s=new Surface();
                if(region==9)return TidalRack();
                Color shadow=Mix(ground,Color.black,.24f);
                Color rim=Mix(stone,metal,.58f);
                Bar(P(-3.06f,-2.46f),P(3.06f,-2.46f),.105f,.49f,rim);
                Bar(P(-3.06f,2.46f),P(3.06f,2.46f),.105f,.49f,rim);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*3.06f;
                    Bar(P(x,-2.46f),P(x,2.46f),.11f,.51f,shadow);
                    Bar(P(x,-2.46f),P(x,2.46f),.055f,.47f,metal);
                }
                for(int row=0;row<RuneBoard.Height;row++)
                    for(int col=0;col<RuneBoard.Width;col++)
                    {
                        var p=P(col-(RuneBoard.Width-1)*.5f,row-(RuneBoard.Height-1)*.5f);
                        bool even=(col+row)%2==0;
                        Color top=Mix(ground,stone,even?.78f:.65f);
                        switch(region)
                        {
                            case 1: // Fired ceramic slabs, with a hot vent between each pair
                                Tile(p,.95f,.94f,.76f,top,.16f);
                                for(int k=-1;k<=1;k++)Bar(p+P(k*.11f-.022f,-.39f),p+P(k*.11f+.039f,-.32f),.025f,.73f,accent);
                                break;
                            case 2:case 16: // Scalloped porcelain, pearl edging
                                for(int i=0;i<3;i++)Disc(p+P((i-1)*.23f,.08f),.275f,.42f,18,.79f-i*.009f,Mix(top,light,.09f*i));
                                Disc(p+P(0,-.37f),.046f,.035f,10,.69f,metal);
                                break;
                            case 3:case 5:case 14:case 18:
                                for(int k=-1;k<=1;k++)Tile(p+P(k*.29f,k*.024f),.291f,.91f,.77f, Mix(top,metal,k==0?.09f:.01f),.052f);
                                if(even)Leaf(p+P(.31f,-.31f),.21f,.04f,48,.70f,region==3?metal:light);
                                break;
                            case 4:case 11:case 17:
                                Disc(p,.52f,.49f,6,.78f,top,.52f);
                                Leaf(p+P(.29f,.29f),.35f,.073f,48,.71f,Mix(light,accent,.24f));
                                break;
                            case 6:case 13:
                                Tile(p,.90f,.95f,.78f,top,.09f);
                                for(int k=-1;k<=1;k+=2){
                                    Bar(p+P(k*.416f,-.47f),p+P(k*.416f,.47f),.046f,.72f,metal);
                                    Disc(p+P(k*.41f,-.32f),.032f,.032f,8,.69f,light);}
                                break;
                            case 7:case 12:case 15:case 10:
                                for(int k=-1;k<=1;k++)Tile(p+P(0,k*.31f),.95f,.292f,.79f,
                                    Mix(top,metal,((k+row+col+4)%3)*.055f),.033f);
                                Bar(p+P(-.43f,.30f),p+P(-.30f,.42f),.046f,.70f,metal);
                                break;
                            case 8:
                                Disc(p,.51f,.48f,6,.74f,metal);
                                Disc(p,.455f,.435f,6,.71f,top);break;
                            case 19:
                                Tile(p,.95f,.95f,.77f,top,.12f);
                                var star=p+P(even?.34f:-.34f,.33f);
                                Disc(star,.043f,.043f,8,.72f,accent);
                                Bar(star,p+P(even?.49f:-.49f,.13f),.018f,.73f,metal);break;
                        }
                    }
                return s.Finish("Puzzle Inlay");
            }

            Mesh TidalRack()
            {
                // A single shallow pool with pearl pegs and individual lengths of line.
                // The rune positions and pick bounds are independent of all decoration.
                var deep=C(0x186E78);var sea=C(0x42B8AB);var sand=C(0xD6BC8C);
                var shade=C(0x415A56);var sunlight=C(0xFAE4B2);
                for(int y=0;y<5;y++)for(int x=0;x<6;x++){
                    var p=P(x-2.5f,y-2);
                    Color color=Mix(deep,sea,.39f+.079f*y+.09f*Mathf.Sin(x*.8f+y*.93f));
                    Tile(p,1.015f,1.015f,.85f,color,.012f);
                }
                for(int x=0;x<7;x++)for(int y=0;y<6;y++){
                    var p=P(x-3,y-2.5f);
                    void Joint(Vector2 step,bool bank){
                        float width=bank?.121f:.031f;
                        Bar(p,p+step,width+.025f,.69f,shade);
                        Bar(p,p+step,width,.61f,bank?sand:Mix(sand,sea,.41f));
                        if(bank)Bar(p+P(-.03f,.034f),p+step+P(-.03f,.034f),.024f,.57f,sunlight);
                    }
                    if(x<6)Joint(Vector2.right,y==0||y==5);
                    if(y<5)Joint(Vector2.up,x==0||x==6);
                    bool border=x==0||x==6||y==0||y==5;
                    float r=border?.09f:.042f;
                    Disc(p,r,r,10,.50f,shade);
                    Disc(p+P(-.006f,.01f),r*.80f,r*.8f,10,.46f,sand);
                    Disc(p+P(-.017f,.02f),r*.36f,r*.36f,8,.42f,sunlight);
                }
                return s.Finish("Lighthouse tide pool");
            }

            public Mesh Mount()
            {
                s=new Surface();
                bool crystal=region==4 || region==11 || region==17;
                bool gear=region==6 || region==13 || region==19;
                bool petal=region==5 || region==9 || region==14 || region==18;
                int facets=crystal?6:region==8?6:gear?12:region==1?8:24;
                int count=facets*4;
                // Six concentric bevels catch the upper-left key light. The lip
                // changes silhouette with the local craft, not the rune element.
                float[] radii={.37f,.43f,.455f,.452f,.408f,.364f,.339f};
                float[] depths={.17f,.13f,.058f,.008f,-.055f,-.082f,-.067f};
                Color[] tones={ground,stone,Mix(metal,stone,.49f),metal,Mix(metal,Color.white,.27f),accent,Mix(stone,ground,.41f)};
                if(region==9){
                    tones=new[]{C(0x18404A),C(0x245B63),C(0xAC8255),C(0xB88754),C(0xF2CE89),C(0xCA955B),C(0x356B66)};
                }
                for(int ring=0;ring<radii.Length;ring++)
                    for(int j=0;j<count;j++)
                    {
                        float a=(j+.5f)*Mathf.PI*2/count;
                        var dir=P(Mathf.Cos(a),Mathf.Sin(a));
                        float spoke=(j%4)/4f;
                        float shape=crystal || region==8 || region==1 ?
                            Mathf.Cos(Mathf.PI/facets)/Mathf.Cos((spoke-.5f)*2*Mathf.PI/facets) :
                            gear && ring<4 ? (j%4==0 || j%4==3?.93f:1) :
                            petal ? .969f+.031f*Mathf.Cos(a*5) : 1;
                        float sun=.83f+.17f*Vector2.Dot(dir,P(-.6f,.8f));
                        var color=tones[ring]*sun;color.a=1;
                        int v=s.Point(new Vector3(dir.x,dir.y,0)*radii[ring]*shape+Vector3.forward*depths[ring],Vector2.zero,color);
                        if(ring>0)
                        {
                            int next=ring*count+(j+1)%count;
                            s.Quad(v-count,next-count,next,v);
                        }
                    }
                int center=s.Point(new Vector3(0,0,-.064f),Vector2.zero,stone);
                for(int j=0;j<count;j++)s.Tri(center,6*count+j,6*count+(j+1)%count);
                int fasteners=gear?4:3;
                if(region==9)fasteners=0;
                for(int j=0;j<fasteners;j++)
                {
                    float angle=(j+.26f)*Mathf.PI*2/fasteners;
                    var at=P(Mathf.Cos(angle),Mathf.Sin(angle))*.399f;
                    Disc(at,.026f,.026f,8,-.075f,Mix(accent,Color.white,.55f));
                }
                return s.Finish("Regional Rune Setting");
            }

            public Mesh Ornament()
            {
                s=new Surface();var origin=Vector2.zero;
                switch(region){
                    case 6: Gear(origin,.22f,.40f);break;
                    case 15: for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;var u=P(Mathf.Cos(a),Mathf.Sin(a));Leaf(u*.135f,.29f,.063f,i*90+15,.38f,metal);}Disc(origin,.049f,.049f,12,.34f,accent);break;
                    case 2:case 19: Disc(origin,.055f,.055f,12,.38f,accent);Disc(P(.11f,-.03f),.025f,.025f,8,.38f,metal);break;
                    case 1:case 8:case 10:case 17:
                        for(int i=0;i<5;i++)Disc(P(Mathf.Sin(i*7.13f)*.17f,Mathf.Cos(i*4.4f)*.23f),.023f+i*.003f,.040f,6,.37f,i%2==0?accent:metal);break;
                    case 4:case 11:case 16: Cluster(origin,.46f,.37f);break;
                    case 5:case 14: Leaf(origin,.215f,.059f,33,.37f,light);break;
                    case 7:case 12: Tile(origin,.157f,.104f,.39f,metal,.014f,22);Bar(P(-.057f,0),P(.060f,.027f),.012f,.37f,stone);break;
                    case 3:case 9: for(int j=0;j<4;j++)Disc(P(j*.07f,j*.023f),.020f,.023f,8,.38f,accent);break;
                    case 13: Disc(origin,.050f,.050f,10,.37f,accent);break;
                    case 18: Leaf(origin,.27f,.070f,8,.38f,metal);break;
                }
                return s.Finish("Regional Moving Detail");
            }

            public void Animate(Transform t,int side,float clock)
            {
                float phase=clock*(region==1?1.25f:.73f)+side*2.08f;
                float x=3.53f*side,y=side*.78f,angle=0,scale=1;
                switch(region){
                    case 6:case 15: y=0;angle=clock*(region==6?27:43)*side;break;
                    case 2:case 19: y=.25f*Mathf.Sin(phase);x+=.27f*Mathf.Cos(phase);break;
                    case 1:case 8:case 10: y+=Mathf.Repeat(phase,1.05f)-.45f;x+=.05f*Mathf.Sin(phase*2);scale=.35f+.65f*Mathf.Sin(Mathf.Repeat(phase,1.05f)*Mathf.PI/1.05f);break;
                    case 3:case 9:case 14:case 5:case 7: y-=.44f*Mathf.Sin(phase);x+=.16f*Mathf.Cos(phase);angle=20*Mathf.Sin(phase);break;
                    case 4:case 17:case 11:case 16:case 13: scale=.58f+.42f*(.5f+.5f*Mathf.Sin(phase*2));angle=region==16?18*Mathf.Sin(phase):0;break;
                    case 18:x+=.21f*Mathf.Sin(phase*2);angle=-12*side;break;
                    case 12:angle=18*Mathf.Sin(phase);break;
                }
                t.localPosition=new Vector3(x,y,0);t.localRotation=Quaternion.Euler(0,0,angle);t.localScale=Vector3.one*scale;
            }
        }
    }
}
