using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // One shared, non-interactive layer in map coordinates. A pair of paper cannons
    // frames the finished building. The lettering stays clear of the roof and the HUD.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class VillageCelebration : MaskableGraphic
    {
        const float Duration=1.62f;
        static readonly Color Ink=new Color32(48,35,47,255), Gold=new Color32(255,189,56,255),
            Cream=new Color32(255,247,193,255);
        static readonly Color32[] Paper={
            new(255,197,46,255),new(252,80,91,255),new(66,233,203,255),
            new(255,244,156,255),new(78,172,255,255),new(255,138,47,255)
        };
        // Wheat, embers, petals, amethyst, river, market awnings, guard blue, starlight and guild gold.
        static readonly Color32[] Accent={
            new(255,173,24,255),new(255,74,37,255),new(255,86,162,255),new(177,104,255,255),
            new(25,196,253,255),new(242,58,74,255),new(64,134,249,255),new(135,100,255,255),new(255,182,16,255)
        };
        Color accent;
        Text caption;
        CanvasGroup group;
        float age=Duration,span,bannerY;
        Vector2 foot,banner;
        float width,height;
        bool still;
        VertexHelper mesh;

        internal void Setup()
        {
            raycastTarget=false;
            group=gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false;
            caption=UiKit.Label("Completed",transform,UiKit.SemiBold,39,GuildPostcardGraphic.WalnutInk,TextAnchor.MiddleCenter);
            caption.alignByGeometry=true;
            caption.horizontalOverflow=HorizontalWrapMode.Overflow;
            gameObject.SetActive(false);
        }

        internal void Play(VillageSite plot,int rank,bool reduced)
        {
            age=0;
            still=reduced;
            foot=plot.Foot;
            accent=Accent[plot.Index];
            width=plot.Width;
            height=plot.Height;
            string name=plot.Index==TownBook.Plaza?"광장":TownBook.Places[plot.Index];
            caption.text=rank==1?name+" 완공!":name+" Lv."+rank+" 증축 완료!";
            gameObject.SetActive(true);
            span=Ceil(caption.preferredWidth*.5f)+55;
            float limit=foot.y<500?915:1164;
            banner.x=Clamp(foot.x,span-65,limit-span);
            bannerY=foot.y<500 || plot.Index==3?foot.y+66:foot.y-height-44;
            // Keep the ribbon tails clear of the central rank and construction clock.
            if(plot.Index is 2 or 3 or 5)bannerY=Mathf.Min(bannerY,850);
            Present();
            GameSfx.Play("Guild/fanfare",.68f,priority:124);
        }

        // A covered map pauses an in-flight celebration, and cannot consume another.
        internal bool Advance(float dt,bool visible,bool reduced)
        {
            if(age>=Duration)return visible;
            if(!visible){group.alpha=0;return false;}
            age+=dt;
            if(age>=Duration){gameObject.SetActive(false);return true;}
            still|=reduced;
            Present();
            return false;
        }

        void Present()
        {
            group.alpha=still?1:Clamp01((Duration-age)/.23f);
            float t=still?1:Clamp01((age-.09f)/.23f);
            banner.y=bannerY+10*(1-UiKit.Back(t));
            caption.canvasRenderer.SetAlpha(Clamp01(3*t-.58f));
            PlazaVillage.Spot(caption.rectTransform,banner.x,banner.y-3,span*2,68);
            SetVerticesDirty();
        }

        static Color Alpha(Color c,float a){c.a=Clamp01(a);return c;}
        int Point(Vector2 p,Color c)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(new Vector3(p.x,-p.y,0),c,Vector2.zero);
            return i;
        }
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom)
        {
            int n=Point(a,top);
            Point(b,top);Point(c,bottom);Point(d,bottom);
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
        void Spark(Vector2 at,float size,float alpha)
        {
            if(size<.5f)return;
            int center=Point(at,Alpha(Color.white,alpha));
            for(int i=0;i<8;i++)
            {
                float angle=i*PI*.25f;
                float radius=(i&1)==0?size:size*.31f;
                Point(at+new Vector2(.78f*Cos(angle),Sin(angle))*radius,Alpha(Gold,alpha));
                mesh.AddTriangle(center,center+1+i,center+1+(i+1)%8);
            }
        }
        // Each end folds back under the vellum. The lettering sits on the almost
        // flat centre, while the two hems curve down towards the tails.
        void Ribbon()
        {
            float a=still?1:Clamp01((age-.09f)*14);
            if(a<=0)return;
            float open=still?1:SmoothStep(0,1,Clamp01((age-.09f)/.17f));
            float half=span-20*(1-open);
            Color dye=Alpha(new Color32(191,56,42,255),a),fold=Alpha(new Color32(113,37,25,255),a);
            Color braid=Alpha(new Color32(255,201,86,255),a),light=Alpha(new Color32(255,240,156,255),a);
            for(int side=-1;side<=1;side+=2)
            {
                Vector2 Tail(float x,float y)=>banner+new Vector2(side*(half+x*open),y);
                Quad(Tail(-21,-10),Tail(44,-17),Tail(26,11),Tail(-21,14),dye,fold);
                Quad(Tail(-21,14),Tail(26,11),Tail(42,42),Tail(-21,48),dye,fold);
                Quad(Tail(-21,-7),Tail(40,-14),Tail(38,-10),Tail(-21,-3),braid,braid);
                Quad(Tail(-21,41),Tail(38,35),Tail(40,39),Tail(-21,45),braid,braid);
                Quad(Tail(-21,10),Tail(0,6),Tail(0,34),Tail(-21,48),fold,Alpha(Ink,a));
            }

            // A single curved strip with a thin gold selvedge and rolled ends.
            Vector2 Edge(float u,float v)
            {
                float roll=u*u;
                return banner+new Vector2(half*u,v+10*roll*roll-3);
            }
            void Band(float top,float bottom,Color hi,Color lo)
            {
                for(int j=0;j<18;j++){
                    float l=(j-9)/9f,r=(j-8)/9f;
                    Quad(Edge(l,top),Edge(r,top),Edge(r,bottom),Edge(l,bottom),hi,lo);
                }
            }
            Band(-37,40,Alpha(new Color32(150,78,26,255),a),Alpha(new Color32(96,44,14,255),a));
            Band(-34,35,light,braid);
            Band(-29,30,Alpha(new Color32(255,252,222,255),a),Alpha(new Color32(255,224,154,255),a));
            Band(-31,-29,braid,braid);
            Band(28,30,light,light);
            for(int side=-1;side<=1;side+=2){
                var p=banner+new Vector2(side*(half-27),2);
                var x=Vector2.right*11;
                var y=Vector2.up*16;
                Quad(p-x,p-y,p+x,p+y,fold,dye);
                Quad(p-x*.7f,p-y*.7f,p+x*.7f,p+y*.7f,light,braid);
                Spark(p,7,a);
            }
        }

        // Each ribbon unspools along its own ballistic arc, turning over in flight.
        void Streamer(Vector2 origin,int side,float t,float scale,float lift,int index)
        {
            if(t<=0 || t>=1.12f)return;
            var ink=index==0?Gold:index==1?accent:Paper[2];
            float fade=Clamp01((1.12f-t)*3);
            float first=Max(0,t-.32f);
            Vector2 prev=origin,edge=Vector2.zero;
            for(int i=0;i<=16;i++)
            {
                float u=Lerp(first,t,i/16f);
                float curl=35*u+index*3;
                float x=(320-118*index)*u*(1-.27f*u)+12*Sin(curl);
                float y=u*(596*u-587-72*index)*lift+7*Cos(curl);
                var pos=origin+new Vector2(side*x,y)*scale;
                var wing=new Vector2(1,.42f*side)*(scale*(4+3*Cos(curl)));
                var front=Color.Lerp(ink,Cream,.44f+.40f*Sin(curl));
                if(i>0)Quad(prev-edge,prev+edge,pos+wing,pos-wing,
                    Alpha(ink,fade*Min(1,i*.19f)),Alpha(front,fade*Min(1,i*.19f)));
                edge=wing;
                prev=pos;
            }
            Spark(prev,24*scale,fade);
        }

        // Different flight, rotation and drop for each strip. No random state is
        // shared with the simulation and no particle creates a canvas object.
        void Shower(int side,float t)
        {
            if(t<=0)return;
            float scale=Clamp(width/313,.92f,1.2f);
            Vector2 origin=foot+new Vector2(side*width*.37f,-height*.32f);
            float lift=Clamp((origin.y+188)/268,.46f,1);
            float flash=Clamp01(t/.065f)*(1-Clamp01((t-.065f)/.22f));
            if(flash>0)
            {
                for(int ray=0;ray<10;ray++)
                {
                    float angle=ray*PI*.2f;
                    var dir=new Vector2(Cos(angle),Sin(angle));
                    var normal=new Vector2(-dir.y,dir.x);
                    float radius=(ray%2==0?94:63)*scale;
                    var tip=origin+dir*(radius*(1-Exp(-14*t)));
                    var stem=origin+dir*(radius*Clamp01(t*3.2f));
                    var wing=normal*(10*flash);
                    Quad(stem-wing,stem+wing,tip,tip,Alpha(Cream,flash),Alpha(Gold,flash));
                }
                Spark(origin,61*flash*scale,flash);
            }
            for(int i=0;i<3;i++)Streamer(origin,side,t-.032f*i,scale,lift,i);
            for(int i=0;i<30;i++)
            {
                float seed=Repeat(i*.618034f+side*.21f,1);
                float spin=Repeat(i*.414214f+side*.37f,1);
                float ageHere=t-.105f*spin;
                if(ageHere<=0)continue;
                float life=Clamp01(ageHere/(1+.45f*seed));
                float fade=Clamp01((1-life)*4)*Clamp01(ageHere*26);
                if(fade<=0)continue;
                float x=side*(seed-.35f)*443*(1-Exp(-2.4f*ageHere));
                float y=ageHere*(550*ageHere-475-320*spin)*lift;
                var p=origin+new Vector2(x+11*Sin(13*ageHere+8*i),y)*scale;
                if(i%4==0)
                {
                    Spark(p,(22+12*seed)*scale*(.68f+.32f*Cos(t*18+i)),fade);
                    continue;
                }
                float turn=spin*6+t*(5+10*seed);
                var along=new Vector2(Cos(turn),Sin(turn));
                var across=new Vector2(-along.y,along.x)*(3+4*Abs(Cos(17*t+i)))*scale;
                along*=scale*(10+6*spin);
                Color ink=i%3==1?accent:Paper[i%Paper.Length];
                var offset=Vector2.up*3;
                var shade=Alpha(Ink,fade*.54f);
                Quad(p-along-across+offset,p-along+across+offset,p+along+across+offset,p+along-across+offset,shade,shade);
                Quad(p-along-across,p-along+across,p+along+across,p+along-across,
                    Alpha(Color.Lerp(ink,Color.white,.32f),fade),Alpha(ink,fade));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(age>=Duration)return;
            mesh=vh;
            if(!still){Shower(-1,age);Shower(1,age-.093f);}
            Ribbon();
            mesh=null;
        }
    }
}
