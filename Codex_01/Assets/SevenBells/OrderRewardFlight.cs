using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        OrderRewardFlight orderFlight;
        SupplyAmounts? queuedWallet;
        int queuedPasses;
        Vector2 queuedOrigin;
        string rewardHeading;
        void QueueGain(SupplyAmounts before,int passes)
        {
            if(queuedWallet.HasValue)return;
            queuedWallet=before;
            queuedPasses=passes;
            queuedOrigin=GuildPress.Origin(root);
            rewardHeading=tab switch {
                Page.Shop=>"보급품 획득",Page.Dungeon=>"소탕 보상",Page.Summon=>"중복 소환 보상",_=>"보상 획득"
            };
        }

        // The same click may rebuild a page, replace its modal, or start a summon film.
        // Wait for the final visible wallet, including refunds after the film closes.
        void LateUpdate()
        {
            if(!queuedWallet.HasValue || leaving || (overlay && !overlay.GetComponent<GuildPostcard>()))return;
            var before=queuedWallet.Value;
            queuedWallet=null;
            int passes=Belfry.Passes-queuedPasses;
            if(!(profile.Wallet-before).Any && passes<=0)return;
            StartFlight(passes>0?"종탑 입장권":rewardHeading);
            if(passes>0)orderFlight.AddSideCounter(queuedOrigin,queuedPasses,passes,currentLocation.rectTransform,
                WatermillArt.Get("GuildUI/SupplyPass"));
            Deposit(before,null,queuedOrigin);
            orderFlight.Play();
        }

        void StartFlight(string heading,bool weekly=false)
        {
            FinishOrderFlight();
            var layer=UiKit.Rect("OrderRewards",root);
            UiKit.Fill(layer);
            orderFlight=layer.gameObject.AddComponent<OrderRewardFlight>();
            orderFlight.Begin(font,overlay?overlay.GetComponent<Image>():null,heading,weekly);
        }

        void FinishOrderFlight()
        {
            if(orderFlight)orderFlight.Finish();
            orderFlight=null;
        }

        // The award is already durable. Only interpolate the numbers that actually changed.
        void PlayOrderFlight(SupplyAmounts before,int extraBefore,Vector2[] sources,bool weekly)
        {
            StartFlight(weekly?"주간 의뢰 보상":"일일 의뢰 보상",weekly);
            int extra=(weekly?profile.Town.seasonXP:profile.Town.boosts)-extraBefore;
            if(extra>0)orderFlight.AddSideCounter(sources[3],extraBefore,extra,currentLocation.rectTransform);
            Deposit(before,sources,default);
            orderFlight.Play();
        }

        void Deposit(SupplyAmounts before,Vector2[] sources,Vector2 origin)
        {
            var gain=profile.Wallet-before;
            void Send(int slot,int amount,int prior){
                if(amount<=0)return;
                var w=wallet[slot];
                orderFlight.Add(slot,sources==null?origin:sources[slot],prior,amount,w.icon,w.amount);
            }
            Send(0,gain.Gold,before.Gold);
            Send(1,gain.Stones,before.Stones);
            Send(2,gain.Keys,before.Keys);
        }
    }

    // One UI mesh for the light trails, starbursts and sparks. Each moving token
    // uses the same sprite or printed ticket as the corresponding menu balance.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class OrderRewardFlight : MaskableGraphic
    {
        const float Launch=.55f, Travel=.48f, Step=.061f;
        const int Side=3;
        static readonly Color[] Tints={
            new Color32(255,190,53,255),new Color32(229,134,255,255),
            new Color32(255,219,112,255),new Color32(79,239,221,255)
        };
        sealed class Batch
        {
            internal int slot,prior,amount,arrived;
            internal RectTransform target,hero,delta;
            internal RectTransform[] tokens;
            internal Text total,added;
            internal Vector2 from,center,end;
            internal float launch,landed;
            internal bool sent;
            internal Color tint;
        }
        readonly Batch[] batches=new Batch[4];
        int count;
        Font font;
        Image shade;
        Color originalShade;
        CanvasGroup feature;
        RectTransform side;
        float age,duration;
        bool weekly,motion,done;
        string heading,sideName;
        Sprite sideSprite;

        internal void Begin(Font type,Image dimmer,string title,bool isWeekly=false)
        {
            font=type;weekly=isWeekly;heading=title;
            motion=GuildSettings.Motion;
            raycastTarget=false;
            // Leave the actual header visible while a fresh mission sheet is open.
            shade=dimmer;
            if(shade){originalShade=shade.color;shade.color=Color.clear;}
            feature=UiKit.Rect("Payout",transform).gameObject.AddComponent<CanvasGroup>();
            UiKit.Fill((RectTransform)feature.transform);
            feature.blocksRaycasts=false;
        }

        Text Label(Transform parent,string id,string value,int size,Color ink,float x,float y,float width)
        {
            var label=UiKit.Label(id,parent,font,size,ink,TextAnchor.MiddleCenter,FontStyle.Bold);
            label.text=value;label.raycastTarget=false;label.alignByGeometry=true;
            Pin(label.rectTransform,x,y,width,size*1.5f,.5f);
            label.resizeTextForBestFit=true;label.resizeTextMinSize=15;label.resizeTextMaxSize=size;
            return label;
        }
        RectTransform Token(int slot,Transform host,float size)
        {
            if(slot==Side && sideSprite)return Badge(host,sideSprite,0,0,size,.5f,"Prize").rectTransform;
            if(slot==Side && !weekly){
                var ticket=Goods(host,Supply.Speed,0,0,size);
                Pin(ticket,0,0,size,size,.5f);
                return ticket;
            }
            var sprite=slot==Side?WatermillArt.Rune(5):WatermillArt.Get("GuildUI/"+(slot==0?"CoinStack":slot==1?"SealStones":"ShopKey"));
            return Badge(host,sprite,0,0,size,.5f,"Token").rectTransform;
        }

        internal void AddSideCounter(Vector2 source,int before,int amount,RectTransform title,Sprite sprite=null,string itemName=null)
        {
            sideSprite=sprite;sideName=itemName;
            side=Plate(rectTransform,"ExtraBalance",0,0,184,60,Night,.5f);
            side.position=title.TransformPoint(title.rect.center);
            var icon=Token(Side,side,46);
            icon.anchoredPosition=Vector2.left*60;
            var total=Label(side,weekly?"SeasonStars":sprite?"ExtraTotal":"Boosts","",27,Warm,24,0,121);
            Add(Side,source,before,amount,icon,total);
        }

        internal void Add(int slot,Vector2 start,int before,int amount,RectTransform target,Text total)
        {
            var b=batches[count]=new Batch{
                slot=slot,prior=before,amount=amount,from=start,target=target,total=total,
                tint=weekly && slot==Side?new Color32(255,215,82,255):Tints[slot],
                launch=Launch+count*.098f
            };
            count++;
            var badge=b.delta=Plate(rectTransform,"Added"+slot,0,0,100,48,Night,.5f);
            b.added=Label(badge,"Amount","+"+amount,26,b.tint,0,0,94);
            Count(b,motion?before:before+amount);
            if(!motion)return;
            int n=Mathf.Min(amount,6);
            b.tokens=new RectTransform[n];
            b.landed=b.launch+Travel+(n-1)*Step;
            duration=Mathf.Max(duration,b.landed+.48f);
            b.hero=UiKit.Rect("Reward"+slot,feature.transform);
            Pin(b.hero,0,0,146,146,.5f);
            Token(slot,b.hero,105);
            bool gear=slot==Side && sideName!=null;
            var number=Label(b.hero,"Gain",gear?sideName:"+"+amount,gear?32:38,Color.white,0,-80,gear?445:141);
            var shadow=number.gameObject.AddComponent<Outline>();
            shadow.effectColor=new Color32(25,27,44,255);
            shadow.effectDistance=new Vector2(2,-2);
            for(int i=0;i<n;i++)b.tokens[i]=Token(slot,transform,slot==2?72:56);
        }

        internal void Play()
        {
            if(count==0){Finish();return;}
            GameSfx.Play("Guild/claim",.53f);
            if(motion){
                var title=Label(feature.transform,"Title",heading,36,Warm,0,180,295);
                title.gameObject.AddComponent<Shadow>().effectDistance=Vector2.down*3;
            }else duration=1.05f;
            Pose();
        }
        void Update()
        {
            age+=Time.unscaledDeltaTime;
            if(age>=duration || (motion && !GuildSettings.Motion)){Finish();return;}
            Pose();
        }
        internal void Finish()
        {
            if(done)return;
            done=true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        protected override void OnDisable()
        {
            // Also settle when another reward, a navigation action or a scene change cuts the flight short.
            for(int i=0;i<count;i++){
                var b=batches[i];
                if(b.total)Count(b,b.prior+b.amount);
            }
            if(shade)shade.color=originalShade;
            base.OnDisable();
        }

        void Count(Batch b,int n)=>b.total.text=(b.slot==Side && sideName!=null?"장비 ":"")+n.ToString("N0");
        static Vector2 Bend(Batch b,int index)
        {
            // A brief outward toss followed by acceleration toward the purse.
            float spread=index%2==0?1:-1;
            float bend=spread*(48+index*9)*(b.slot==2?-1:1);
            return new Vector2(bend,-50-index*8);
        }
        void Pose()
        {
            float fade=Mathf.Clamp01((duration-age)/.22f);
            feature.alpha=motion?Mathf.SmoothStep(0,1,age/.15f)*Mathf.Clamp01((.92f-age)/.22f):0;
            for(int k=0;k<count;k++){
                var b=batches[k];
                b.end=rectTransform.InverseTransformPoint(b.target.position);
                Vector2 center=rectTransform.InverseTransformPoint(b.target.parent.position);
                b.delta.anchoredPosition=new Vector2(center.x,rectTransform.rect.yMax-112);
                float visible=motion?Mathf.Clamp01((age-b.launch-Travel)/.10f):1;
                b.delta.localScale=Vector3.one*(visible*fade);
                if(!motion)continue;
                b.center=new Vector2((k-(count-1)*.5f)*155,42);
                float enter=Mathf.Clamp01((age-k*.04f)/.28f);
                float leave=Mathf.Clamp01((age-b.launch)/.21f);
                b.hero.anchoredPosition=Vector2.Lerp(b.from,b.center,1-Mathf.Pow(1-enter,3));
                b.hero.localScale=Vector3.one*((enter+.29f*Mathf.Sin(Mathf.PI*enter))*(1-leave));
                if(!b.sent && age>=b.launch){
                    b.sent=true;
                    GameSfx.Play("Guild/wind",.21f,1.25f+.09f*k,b.center.x/720f);
                }
                int hits=0;
                for(int i=0;i<b.tokens.Length;i++){
                    float t=(age-b.launch-i*Step)/Travel;
                    var token=b.tokens[i];
                    if(t>=1)hits++;
                    if(t<0 || t>=1){token.localScale=Vector3.zero;continue;}
                    token.anchoredPosition=Path(b.center,b.end,Bend(b,i),t);
                    token.localScale=Vector3.one*(1.14f-.55f*t);
                    token.localRotation=Quaternion.Euler(0,0,(i%2==0?1:-1)*42*Mathf.Sin(t*Mathf.PI));
                }
                if(hits>b.arrived){
                    b.arrived=hits;
                    int gained=(int)((long)b.amount*hits/b.tokens.Length);
                    Count(b,b.prior+gained);
                    b.added.text="+"+gained;
                    bool last=hits==b.tokens.Length;
                    GuildMotion.Pulse(b.target,last?.38f:.18f,0,last?.30f:.145f);
                    if(last)GuildGlint.Scatter(b.target);
                    if(last || (b.slot==0 && hits%2==0))
                        GameSfx.Play(b.slot==1?"Guild/stone":"Guild/coin",last?.41f:.19f,.93f+.048f*hits+.04f*k,b.end.x/720f);
                }
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(done || count==0)return;
            var area=rectTransform.rect;
            float fade=Mathf.Clamp01((duration-age)/.22f);
            float baseAlpha=shade?originalShade.a:0;
            float veil=motion?Mathf.Clamp01(age/.13f)*Mathf.Clamp01((duration-age-.13f)/.6f):0;
            var dim=new Color(.035f,.075f,.14f,Mathf.Lerp(baseAlpha,shade?.91f:.84f,veil));
            Quad(mesh,area.min,new Vector2(area.xMin,area.yMax-88),new Vector2(area.xMax,area.yMax-88),
                new Vector2(area.xMax,area.yMin),dim,dim);
            if(!motion)return;
            float show=feature.alpha;
            Halo(mesh,new Vector2(0,93),390,Alpha(new Color(.025f,.045f,.095f),.76f*show));
            for(int s=-1;s<=1;s+=2){
                var jewel=new Vector2(s*161,180);
                Star(mesh,jewel,11,Alpha(Warm,show));
                Beam(mesh,jewel+Vector2.right*s*16,jewel+Vector2.right*s*99,1.8f,Alpha(Warm,show),Alpha(Warm,0));
            }
            for(int k=0;k<count;k++){
                var b=batches[k];
                Vector2 origin=b.hero.anchoredPosition;
                float t=Mathf.Clamp01((age-k*.04f)/.63f);
                float radius=95*b.hero.localScale.x;
                if(radius>0){
                    Halo(mesh,origin,radius*1.36f,Alpha(b.tint,.73f*show));
                    Halo(mesh,origin,radius*.66f,Alpha(Color.white,.94f*show));
                    for(int i=0;i<16;i++){
                        Vector2 v=Direction(i*Mathf.PI/8+age*.58f);
                        Beam(mesh,origin+v*radius*.21f,origin+v*radius*(i%2==0?1.13f:.85f),9,Alpha(b.tint,.74f*show),Alpha(b.tint,0));
                    }
                }
                if(t>0 && t<1)Spray(mesh,origin,t,110,b.tint);
                for(int j=0;j<b.tokens.Length;j++){
                    float u=(age-b.launch-j*Step)/Travel;
                    if(u<0 || u>1.24f)continue;
                    Trail(mesh,b.center,b.end,Bend(b,j),u,b.tint);
                }
                float impact=(age-b.landed)/.39f;
                if(impact>0 && impact<1){
                    Halo(mesh,b.end,62,Alpha(b.tint,.56f*(1-impact)*fade));
                    Spray(mesh,b.end,impact,62,b.tint);
                }
            }
        }
        static Color Alpha(Color c,float a){c.a=a;return c;}
        internal static Vector2 Path(Vector2 start,Vector2 end,Vector2 bend,float t)=>
            Vector2.Lerp(start,end,t*t)+bend*(4*t*(1-t));
        internal static void Trail(VertexHelper mesh,Vector2 start,Vector2 end,Vector2 bend,float u,Color tint,float scale=1)
        {
            if(u<1)Halo(mesh,Path(start,end,bend,u),53*scale,Alpha(tint,.81f));
            for(int l=0;l<10;l++){
                float a=u-l*.024f,z=a-.024f;
                if(a<=0 || z>=1)continue;
                Vector2 p=Path(start,end,bend,Mathf.Min(a,1)),q=Path(start,end,bend,Mathf.Max(z,0));
                float w=1-l*.1f;
                Beam(mesh,p,q,18*w*scale,Alpha(tint,.45f*w),Alpha(tint,.45f*(w-.1f)));
                Beam(mesh,p,q,5*w*scale,Alpha(Color.white,.88f*w),Alpha(tint,.86f*(w-.1f)));
                if(l==4 || l==7)Star(mesh,q+Vector2.right*(l==4?15:-14),l==4?6:4,Color.white);
            }
        }
        static Vector2 Direction(float a)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        internal static void Spray(VertexHelper mesh,Vector2 center,float t,float distance,Color tint)
        {
            for(int i=0;i<13;i++){
                float progress=Mathf.Clamp01(1.2f*t-.065f*(i%4));
                float angle=2.39996f*i+.37f;
                Vector2 p=center+Direction(angle)*distance*(.28f+.8f*progress)*(i%2==0?1:.76f);
                p.y-=progress*progress*19;
                float size=Mathf.Sin(progress*Mathf.PI)*(i%3==0?13:7);
                Star(mesh,p,size*1.55f,Alpha(tint,.75f));
                Star(mesh,p,size,Color.white);
            }
        }
        static void Star(VertexHelper m,Vector2 c,float r,Color ink)
        {
            if(r<.3f)return;
            Vector2 x=Vector2.right*r,y=Vector2.up*r;
            Quad(m,c-x*.77f,c+y*.24f,c+x*.77f,c-y*.24f,ink,ink);
            Quad(m,c-x*.23f,c+y,c+x*.23f,c-y,ink,ink);
        }
        internal static void Halo(VertexHelper m,Vector2 c,float r,Color ink)
        {
            int n=m.currentVertCount;
            m.AddVert(c,ink,Vector2.zero);
            for(int i=0;i<24;i++){
                m.AddVert(c+Direction(i*Mathf.PI/12)*r,Alpha(ink,0),Vector2.zero);
                if(i>0)m.AddTriangle(n,n+i,n+i+1);
            }
            m.AddTriangle(n,n+24,n+1);
        }
        internal static void Beam(VertexHelper m,Vector2 p,Vector2 q,float width,Color a,Color b)
        {
            var d=Vector2.Perpendicular(q-p).normalized*width;
            Quad(m,p+d,p-d,q-d,q+d,a,b);
        }
        static void Quad(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color start,Color end)
        {
            int n=m.currentVertCount;
            m.AddVert(a,start,Vector2.zero);m.AddVert(b,start,Vector2.zero);
            m.AddVert(c,end,Vector2.zero);m.AddVert(d,end,Vector2.zero);
            m.AddTriangle(n,n+1,n+2);m.AddTriangle(n,n+2,n+3);
        }
    }
}
