using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    internal sealed class WorldSpellBank
    {
        readonly List<WorldSpell> active = new List<WorldSpell>();
        readonly Stack<WorldSpell> spare = new Stack<WorldSpell>();
        readonly SpellGeometry geometry = new SpellGeometry();
        readonly Transform parent;
        readonly int layer;
        readonly Material material, glow, wash;
        readonly SpellAtmosphere atmosphere;
        readonly SpellParticleArt particleArt=new SpellParticleArt();
        readonly SpellGeometry lightGeometry=new SpellGeometry();
        static readonly int LightPosition=Shader.PropertyToID("_SBSpellLight");
        static readonly int Radiance=Shader.PropertyToID("_SBSpellRadiance");

        readonly ClassicVfx classic;
        // Spells, gem bolts and wards are drawn art whenever the spell sheet is there.
        // Without it they keep the modelled look below.
        internal readonly bool Drawn;
        // The width of one battlefield tile, which is the measure for drawn art.
        internal float Tile=1;
        // An extra school for bolts thrown by monsters; drawn art only.
        internal const int Foe=5;
        public WorldSpellBank(Transform parent,int layer,Camera lens)
        {
            classic=new ClassicVfx(parent,layer,lens,particleArt);
            Drawn=classic.SpellArt;
            this.parent=parent;
            this.layer=layer;
            atmosphere=new SpellAtmosphere();
            material=new Material(Resources.Load<Shader>("Expedition/FacetedSpell")) { name="Expedition spell energy" };
            glow=new Material(Resources.Load<Shader>("Expedition/SpellWake")){name="World spell afterlight"};
            wash=new Material(glow){name="Painted spell trails"};
            wash.SetFloat("_Destination",(float)BlendMode.OneMinusSrcAlpha);
        }

        WorldSpell Take(int element,int form,float size)
        {
            var spell=spare.Count>0?spare.Pop():new WorldSpell(parent,layer,material,geometry,lightGeometry,glow,wash,atmosphere,particleArt);
            spell.Art=Drawn?classic:null;spell.Tile=Tile;
            spell.Begin(element,form,size);
            active.Add(spell);
            return spell;
        }
        public WorldSpell Missile(int element,float size) => Take(element,-1,size);

        public WorldSpell Cast(int element,int form,Vector3 start,Vector3 end,float size,float delay,float travel,bool primary)
        {
            var spell=Take(element,form,size);
            spell.Schedule(start,end,delay,travel,primary);
            if(Drawn)classic.Spell(element,form,start,end,size,delay,travel,primary,Tile);
            return spell;
        }

        internal void Cue(BattleCue cue,Vector3 from,Vector3 ground,float tile,bool sustain=false,int look=0) => classic.Cue(cue,from,ground,tile,sustain,look);
        // The drawn pictures, or null without the spell sheet.
        internal ClassicVfx Art => Drawn?classic:null;
        // Keeps time for drawn art that is not a spell of its own: it lands after `travel` seconds.
        internal WorldSpell Timer(Vector3 at,float travel)
        {
            var spell=Take(0,-1,0);
            spell.Schedule(at,at,0,travel,true);
            return spell;
        }

        public void Release(WorldSpell spell)
        {
            int index=active.IndexOf(spell);
            if(index>=0)ReleaseAt(index);
        }
        void ReleaseAt(int index)
        {
            var spell=active[index];
            spell.Hide();
            active.RemoveAt(index);
            spare.Push(spell);
        }
        public void Tick(float delta)
        {
            WorldSpell strongest=null;
            for(int i=active.Count-1;i>=0;i--)
            {
                var spell=active[i];
                if(spell.Tick(delta))ReleaseAt(i);
                else if(spell.Brightness>0 && (strongest==null || spell.Brightness>strongest.Brightness))strongest=spell;
            }
            if(strongest!=null)Shader.SetGlobalVector(LightPosition,strongest.LightPosition);
            Shader.SetGlobalColor(Radiance,strongest!=null?strongest.LightColor:Color.clear);
            classic.Tick(delta);
        }

        public void ClearAfterglow()
        {
            for(int i=active.Count-1;i>=0;i--)
                if(active[i].IsScheduled) ReleaseAt(i);
            Shader.SetGlobalColor(Radiance,Color.clear);
            classic.Clear();
        }
        public void Dispose()
        {
            foreach(var s in active) s.Dispose();
            foreach(var s in spare) s.Dispose();
            Shader.SetGlobalColor(Radiance,Color.clear);
            Object.Destroy(material);Object.Destroy(glow);Object.Destroy(wash);classic.Dispose();atmosphere.Dispose();particleArt.Dispose();
        }
    }

    internal sealed partial class WorldSpell
    {
        readonly Mesh mesh;
        readonly MeshRenderer surface;
        readonly MaterialPropertyBlock surfaceStyle=new MaterialPropertyBlock();
        static readonly int PaintedSchool=Shader.PropertyToID("_PaintedSchool");
        readonly Transform root;
        readonly SpellGeometry g;
        readonly SpellParticleArt particleArt;
        int element,form;
        float size,age,travel;
        bool scheduled,primary;
        Vector3 from;
        static readonly Vector3 Up=Vector3.up;
        static readonly Vector3 Right=Vector3.right;
        static readonly Vector3 Forward=Vector3.forward;
        const float Tau=Mathf.PI*2;

        // Vertex alpha controls self-illumination. It does not make the mesh transparent.
        static readonly Color32[] Shadow={new(113,39,48,28),new(32,90,145,25),new(61,43,105,39),new(33,81,67,10),new(132,80,39,22)};
        static readonly Color32[] Body={new(228,74,40,134),new(65,195,226,61),new(135,96,204,149),new(60,142,82,24),new(230,164,50,93)};
        static readonly Color32[] Edge={new(255,187,93,206),new(199,249,255,163),new(220,203,252,231),new(159,195,96,40),new(255,225,150,214)};
        bool CutIce => element==1 && form>0 && form<10;
        static readonly Color32 IceDepth=new(32,83,114,34),IceFace=new(60,151,180,69),IceEdge=new(171,222,225,141);
        Color32 Dark=>CutIce?IceDepth:Shadow[element];
        Color32 Mid=>CutIce?IceFace:Body[element];
        Color32 Lit=>CutIce?IceEdge:Edge[element];
        static Vector3 Rad(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
        static float Unit(float value)=>Mathf.Clamp01(value);
        static float Smooth(float value)=>Mathf.SmoothStep(0,1,Unit(value));
        static float Window(float t,float attack,float fall)=>Smooth(t/attack)*(1-Smooth((t-fall)/(1-fall)));
        static float Noise(int n)=>Mathf.Repeat(Mathf.Sin((n+11)*45.633f)*2178.13f,1);

        readonly Material wakeMaterial, washMaterial;
        MeshRenderer wakeRenderer;
        readonly SpellGeometry lightGeometry;
        internal uint CastNumber {get;private set;}
        internal bool Landed(uint number)=>number!=CastNumber || !scheduled || age>=travel;
        // Set when the spell is drawn art. This object then only keeps the moment of contact.
        internal ClassicVfx Art;
        internal float Tile=1;
        Mesh wakeMesh;
        GameObject wakeObject;

        public WorldSpell(Transform parent,int layer,Material material,SpellGeometry geometry,SpellGeometry lightGeometry,Material wakeMaterial,Material washMaterial,SpellAtmosphere atmosphere,SpellParticleArt particleArt)
        {
            this.particleArt=particleArt;
            this.atmosphere=atmosphere;g=geometry;this.lightGeometry=lightGeometry;this.wakeMaterial=wakeMaterial;this.washMaterial=washMaterial;
            var obj=new GameObject("WorldSpell",typeof(MeshFilter),typeof(MeshRenderer));
            obj.layer=layer;root=obj.transform;root.SetParent(parent,false);
            mesh=new Mesh {name="Animated spell volume"};mesh.MarkDynamic();
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            surface=obj.GetComponent<MeshRenderer>();surface.sharedMaterial=material;
            surface.receiveShadows=false;surface.shadowCastingMode=ShadowCastingMode.Off;
        }
        internal bool IsScheduled=>scheduled;
        public float Brightness {get;private set;}
        public Vector4 LightPosition {get;private set;}
        public Color LightColor=>((Color)Body[element]).linear*Brightness;

        void Illuminate(Vector3 local,float strength)
        {
            var p=root.position+local;
            float radius=(Meteor?1.70f:1.72f)*size;
            LightPosition=new Vector4(p.x,p.y,p.z,1/(radius*radius));
            float bounce=element switch{1=>1f,0=>.68f,2=>.60f,3=>.28f,_=>.62f};
            Brightness=size*strength*bounce;
        }

        public void Begin(int school,int pattern,float strength)
        {
            element=school;form=pattern;size=strength;
            if(Art!=null){
                unchecked {CastNumber++;}
                scheduled=false;scored=false;primary=true;Brightness=0;age=0;root.gameObject.SetActive(false);
                return;
            }
            ClearMedium();
            surfaceStyle.SetFloat(PaintedSchool,school==1 && !CutIce?0:school+1);
            surface.SetPropertyBlock(surfaceStyle);
            unchecked {CastNumber++;}
            if(wakeObject)wakeObject.SetActive(false);
            scheduled=false;scored=false;primary=true;Brightness=0;age=0;mesh.Clear();root.gameObject.SetActive(true);
        }
        public void Schedule(Vector3 start,Vector3 end,float delay,float flight,bool first)
        {
            root.position=end;from=start-end;primary=first;age=-delay;travel=flight;scheduled=true;
            if(Art!=null)return;
            ArmParticles();
            if(HasWake) PrepareWake();
            if(age>=0){if(scored)ScoreBetween(-.0001f,age);Draw();}
        }
        public void Volley(Vector3 start,Vector3 end,float t,float spread)
        {
            if(Art!=null){Art.Missile(element,start,end,t,spread,size,Tile);return;}
            root.position=end;
            var direction=(end-start).normalized;
            var side=Vector3.Cross(Up,direction).normalized;
            var tip=Vector3.Lerp(start-end,Vector3.zero,t)+side*(Mathf.Sin(Mathf.PI*t)*spread);
            g.Clear();
            float r=size*(.047f+.022f*Mathf.Sin(Mathf.PI*t));
            var tail=tip-direction*Mathf.Min((end-start).magnitude*t,.44f*size);
            g.Tube(tail,tip,r*.09f,r*.78f,Mid,Lit);
            g.Gem(tip-direction*r,tip+direction*r,r,Lit,FrostWhite,.48f);
            g.Upload(mesh);
        }
        public bool Tick(float dt)
        {
            if(!scheduled)return false;
            if(Art!=null){age+=dt;return age>=travel;}
            float before=age;
            age+=dt;
            bool fading=false;
            if(scored){
                fading=particles.Advance(dt);
                ScoreBetween(before,age);
            }else if(Meteor && before<travel){
                particles.Advance(dt);CometCinders(before,age);
            }
            if(age<travel+AfterTime){if(age>=0)Draw();return false;}
            if(scored && fading){
                if(mesh.vertexCount>0)mesh.Clear();
                if(wakeObject && wakeObject.activeSelf)wakeObject.SetActive(false);
                Brightness=0;return false;
            }
            return true;
        }
        float AfterTime=>Meteor?.88f:Stormbolt?.55f:element switch{0=>.53f,1=>.72f,2=>.34f,3=>.77f,_=>.65f};
        public void Hide(){if(Art==null && (scored || Meteor))particles?.Clear();scored=false;scheduled=false;root.gameObject.SetActive(false);}
        public void Dispose(){Object.Destroy(mesh);if(wakeMesh)Object.Destroy(wakeMesh);}

        void Draw()
        {
            g.Clear();
            if(Meteor){DrawMeteor();return;}
            if(Stormbolt){DrawStormbolt();return;}
            if(element==4 && form==9){DrawDaybreak();return;}
            if(HasWake)DrawWake();
            if(travel>0 && age<travel)
            {
                float t=Unit(age/travel);
                if(primary && element!=0 && (form==6 || form==7)) Formation(t);
                Moving(t,0);
            }
            else
            {
                // A short, solid contact silhouette gives way to the independently simulated debris.
                float t=Unit((age-travel)/(scored?AfterTime*.61f:AfterTime));
                Contact(t);
            }
            g.Upload(mesh);
            if(HasWake)UploadWake();
        }

        Vector3 FlightPoint(float t,float spread)
        {
            t=Unit(t);
            if(Meteor)return MeteorSky*((1-t)*(.99f+.48f*t))*size;
            if(element==2 && form==5)return Vector3.Lerp(from,Vector3.zero,t);
            // Push off slowly and carry speed into the contact point.
            float phase=t;
            t=t*(.59f+.41f*t);
            float bow=Mathf.Sin(Mathf.PI*t);
            var line=Vector3.Lerp(from,Vector3.zero,t);
            var side=Vector3.Cross(Up,-from).normalized;
            if(side.sqrMagnitude<.01f)side=Right;
            if(form==2 || form==6 || form==9)
            {
                // A weighted drop, a hovering brand and a sky shower have different anticipation.
                float height=form==2?2.8f:form==6?1.55f:2.05f;
                float plunge=form==6?phase*phase:phase;
                var lean= form==6?Vector3.zero:side*(form==2?-.65f:.53f);
                return (Up*height+lean)*size*(1-plunge*plunge);
            }
            if(form==4)return from*(1-t)+Up*(.62f*bow*size);
            if(form==7)line+=Up*(.76f*bow);
            if(form==1 || form==5)line+=side*(bow*(primary?.65f:-.55f)*size);
            if(element==0)line+=Up*((form<0?.50f:1.22f)*bow*size);
            if(element==1)line+=Up*(.24f*bow);
            if(element==3)line+=side*(Mathf.Sin(t*Tau)*bow*.24f*size);
            if(element==4)line+=Up*(.72f*bow*size);
            return line+side*spread*bow+Up*.09f*size*(1-t);
        }

        void Moving(float t,float spread)
        {
            var head=FlightPoint(t,spread);
            Illuminate(head,.65f);
            var tangent=FlightPoint(t+.012f,spread)-FlightPoint(t-.012f,spread);
            var dir=tangent.sqrMagnitude>.000001f?tangent.normalized:Vector3.down;
            float scale=size*(form<0?.67f:1f);
            if(element==0 && form>=0 && form<10){FireApproach(t,head,dir);return;}
            if(scheduled && primary && form>=0 && form<10)FlightAccents(head,dir,t);
            if(element==2 && form==5){
                // The channel advances from the preceding contact. Its afterstroke reuses the same knots.
                Discharge(from,Vector3.zero,scale,t,6,0,t);
                return;
            }
            if(form==0){
                g.Gem(head-dir*.96f*scale,head-dir*.08f*scale,.051f*scale,Dark,Mid,.32f);
                ElementTip(head,dir,scale,t);
                return;
            }
            if(form==1)
            {
                var side=Vector3.Cross(Up,dir).normalized;
                if(side.sqrMagnitude<.01f)side=Right;
                int sign=primary?1:-1;
                TwinEdge(head,dir,scale,sign,t);
                return;
            }
            switch(element)
            {
                case 0: FlyingEmber(head,dir,scale,t,spread);break;
                case 1: FlyingIce(head,dir,scale,t);break;
                case 2:
                    var tail=(form==2 || form==6 || form==9)?FlightPoint(0,spread):FlightPoint(Mathf.Max(0,t-.46f),spread);
                    Discharge(tail,head,scale,t,1);break;
                case 3: VineFlight(t,spread,scale);break;
                default: FlyingLight(head,dir,scale,t);break;
            }
        }
        void Contact(float t)
        {
            if(t>=1)return;
            Illuminate(Up*.16f*size,(primary?1.4f:.63f)*(1-Smooth(t/.68f)));
            if(form==10){Ward(t);return;}
            if(!primary && form!=5 && form!=0){Echo(t);return;}
            if(element==0){
                if(form<0)Echo(t);
                else FireImpact(t);
                return;
            }
            if(element==3 && form==5){IvyClasp(t);return;}
            if(element==1 && form==4){IceSurge(t);return;}
            if(form>=0 && primary){
                switch(element){
                    case 1: IceCuts(t);break;
                    case 2: StormStrike(t);break;
                    case 3: GardenStrike(t);break;
                    case 4: SolarStrike(t);break;
                }
            }
            if(!primary){
                if(form==5 && element==2)ChainArc(t);
                else Echo(t);
                return;
            }
            switch(form)
            {
                case 0: // The head pierces the target, then splinters out on the far side.
                    var axis=Vector3.ProjectOnPlane(-from,Up).normalized;
                    if(axis.sqrMagnitude<.1f)axis=Forward;
                    float f=Window(t,.09f,.45f);
                    ElementTip(axis*(.18f+.82f*t)*size+Up*.29f*size,axis,size*f,t);
                    for(int j=-1;j<=1;j++){
                        var outDir=Quaternion.AngleAxis(j*26,Up)*axis;
                        var p=outDir*(.2f+t*.84f)*size+Up*(.29f+.36f*Mathf.Sin(Mathf.PI*t))*size;
                        g.Gem(p,p+outDir*.44f*f*size,.095f*f*size,Mid,Lit);
                    }
                    return;
                case 1: case 5: case 6: case 7: ContactPattern(t);return;
                case 3: case 4: case 8: Front(t);return;
                case 9: ContactPattern(t);break;
            }
            switch(element)
            {
                
                case 1: Glacier(t);break;
                case 2: Thunder(t);break;
                case 3: Briar(t);break;
                default: Orrery(t);break;
            }
        }

        void TwinEdge(Vector3 p,Vector3 dir,float s,int hand,float t)
        {
            if(s<.008f)return;
            var wing=Vector3.Cross(Mathf.Abs(dir.y)>.9f?Right:Up,dir).normalized*hand;
            switch(element)
            {
                case 0: case 4:
                    float width=element==0?.16f:.10f;
                    g.Ray(p,dir,(element==0?.76f:1.10f)*s,width*s,Mid,Lit,Dark);
                    if(element==0) g.Gem(p-dir*.62f*s,p-dir*.43f*s+wing*.27f*s,.094f*s,Mid,Lit);
                    else g.Gem(p-dir*.52f*s-wing*.16f*s,p-dir*.52f*s+wing*.16f*s,.051f*s,Mid,Lit);
                    break;
                case 1:
                    for(int i=1;i<=7;i++){
                        float a=(i-1)*Mathf.PI/7,b=i*Mathf.PI/7;
                        Vector3 Crescent(float x)=>p+dir*((Mathf.Cos(x)-1)*.44f*s)+wing*(Mathf.Sin(x)*.24f*s);
                        g.Tube(Crescent(a),Crescent(b),(.018f+.109f*Mathf.Sin(a))*s,(.018f+.109f*Mathf.Sin(b))*s,Mid,Lit,4);
                    }
                    break;
                case 2:
                    Discharge(p-dir*.72f*s+wing*.17f*s,p,s,t,hand+4);break;
                default:
                    g.Gem(p-dir*.77f*s,p,.18f*s,Dark,Lit,.49f,.28f);
                    g.Gem(p-dir*.52f*s,p-dir*.35f*s+wing*.21f*s,.065f*s,Mid,Lit,.34f,.32f);
                    break;
            }
        }

        void ElementTip(Vector3 p,Vector3 axis,float s,float t)
        {
            if(s<.012f)return;
            switch(element)
            {
                case 0:
                    g.Gem(p-axis*.55f*s,p+axis*.16f*s,.19f*s,Mid,Lit,.64f,.75f);
                    g.Gem(p-axis*.4f*s,p-axis*.89f*s+Up*.25f*s,.12f*s,Lit,Mid,.23f);
                    break;
                case 1:g.Gem(p-axis*.31f*s,p+axis*.63f*s,.21f*s,Dark,Lit,.38f,.71f);break;
                case 2:Discharge(p-axis*.30f*s,p+axis*.67f*s,s,t,8);break;
                case 3:g.Gem(p-axis*.32f*s,p+axis*.55f*s,.22f*s,Dark,Lit,.21f,.43f);break;
                default:g.Ray(p+axis*.52f*s,axis,.98f*s,.13f*s,Mid,Lit,Dark);break;
            }
        }

        void Front(float t)
        {
            if(form==4){
                // Four moving lobes leave a hollow centre, matching the four adjacent cells.
                for(int j=0;j<4;j++)
                {
                    var d=Rad(j*Tau/4);var side=Vector3.Cross(Up,d);
                    float travel=Smooth(t/.79f)*1.24f;float w=Window(t,.11f,.69f)*size;
                    var p=d*(.19f+travel)*size+Up*.065f;
                    ElementTip(p,(d*.56f+Up).normalized,w*.74f,t);
                    g.Gem(p-side*.31f*w,p+side*.31f*w+d*.12f*w,.08f*w,Dark,Lit,.55f);
                }
                return;
            }
            var axis=form==3?Forward:Right;var transverse=Vector3.Cross(Up,axis);
            for(int j=0;j<6;j++)
            {
                float q=Unit((t-j*.068f)/.63f);
                float w=Window(q,.21f,.54f)*size;
                var foot=(axis*((j-2.5f)*.43f)+Up*.07f)*size;
                var dir=(axis*(form==3?.63f:-.64f)+Up*(form==3?1:.53f)).normalized;
                if(element==3 && w>.01f){
                    var elbow=foot+Up*.32f*w+transverse*(j%2==0?.20f:-.20f)*w;
                    var tip=elbow+(axis*.39f+Up*.43f)*w;
                    g.Tube(foot,elbow,.105f*w,.079f*w,Dark,Mid);
                    g.Tube(elbow,tip,.083f*w,0,Mid,Lit);
                    g.Gem(elbow,elbow+(transverse*.37f+Up*.14f)*w,.12f*w,Mid,Lit,.39f,.31f);
                    if(form==8)for(int k=0;k<4;k++)
                        g.Gem(tip,tip+(Rad(k*Tau/4)*.18f+Up*.08f)*w,.09f*w,new Color32(152,39,70,34),new Color32(255,138,132,102),.56f,.49f);
                }else ElementTip(foot+dir*w*.33f,dir,w,t);
                if(form==8)
                    g.Gem(foot-transverse*.34f*w,foot+transverse*.43f*w+Up*.16f*w,.14f*w,Dark,Lit,.58f,.42f);
            }
        }

        void Ward(float t)
        {
            float w=Window(t,.11f,.47f);
            for(int i=-2;i<=2;i++)
            {
                float x=i*.28f;
                var foot=(Right*x+Forward*(x*x*.52f))*size;
                var tip=foot+Up*((.83f-.17f*Mathf.Abs(i))*size*w);
                g.Gem(foot,tip,.17f*size*w,Dark,Lit,.64f,.38f,4);
            }
        }

        void Echo(float t)
        {
            float w=Window(t,.12f,.5f)*size;
            for(int i=0;i<3;i++)
            {
                var d=Rad(i*Tau/3+element*.6f);
                var foot=(d*(.16f+t*.49f)+Up*.07f)*size;
                switch(element)
                {
                    case 0:
                        var c=foot+Up*(Mathf.Sin(t*Mathf.PI)*.53f*size);
                        g.Gem(c-d*.12f*w,c+(d+Up)*w*.32f,.14f*w,Dark,Lit);break;
                    case 1: g.Gem(foot,foot+(Up+d*.55f)*.73f*w,.17f*w,Dark,Lit,.72f);break;
                    case 2:
                        var elbow=foot+Up*.47f*w+d*.18f*w;
                        g.Tube(foot,elbow,.064f*w,.042f*w,Mid,Lit);
                        g.Tube(elbow,elbow+(Up-d)*.32f*w,.042f*w,0,Lit,Mid);break;
                    case 3: g.Gem(foot,foot+(Up-d*.48f)*.63f*w,.12f*w,Dark,Lit,.24f,.57f);break;
                    default: g.Ray(foot,Vector3.down,.68f*w,.085f*w,Mid,Lit,Dark);break;
                }
            }
        }

        void ContactPattern(float t)
        {
            float w=size*Window(t,.06f,.62f);
            switch(form)
            {
                case 1:
                    for(int side=-1;side<=1;side+=2){
                        var frame=Quaternion.Euler(62,side*31,side*22);
                        var slash=(Right*side*.65f+Up*.74f).normalized;
                        var tip=Up*.47f*size+slash*((t*1.8f-.7f)*size);
                        TwinEdge(tip,slash,w,side,t);
                        g.Arc(Up*.33f*size,frame*Right,frame*Forward,side*.5f+t*3.5f,
                            side*1.85f,.78f*size,.055f*w,Mid,Lit,10);
                    }
                    break;
                case 5:
                    if(element==2){ChainArc(t);break;}
                    if(element==3){Briar(t);break;}
                    for(int i=0;i<2;i++){
                        var plane=Quaternion.Euler(36+i*48,t*120+i*60,0);
                        for(int j=0;j<3;j++){
                            float a=t*6+j*Tau/3+i;
                            var radial=plane*Rad(a);
                            ElementTip(Up*.35f*size+radial*.60f*size,Vector3.Cross(plane*Up,radial),w*.47f,t);
                        }
                        g.Arc(Up*.35f*size,plane*Right,plane*Forward,i*2.5f-t*4f,2.2f,.57f*size,.044f*w,Mid,Lit,10);
                    }
                    break;
                case 6:
                    if(element==2){Thunder(t);break;}
                    if(element==3){Briar(t);break;}
                    if(element==4){
                        g.Arc(Up*.09f*size,Right,Forward,t*2,Tau,.59f*size,.048f*w,Dark,Lit,22);
                        g.Gem(Up*.10f*size,(Up*.99f+Forward*.27f)*w,.14f*w,Mid,Lit,.27f,.44f);
                    }
                    for(int j=0;j<3;j++){
                        var d=Rad(j*Tau/3+.6f);
                        var h=Up*(1.35f*(1-Smooth(t/.35f))+.53f)*size;
                        ElementTip(d*.22f*size+h,(-Up-d*.45f).normalized,w*.87f,t);
                    }
                    break;
                case 7:
                    ElementTip(Up*(.13f+.84f*t)*size,Up,w*.75f,t);
                    for(int j=-1;j<=1;j++){
                        var p=from+Right*.36f*j*size;
                        var crest=p+Up*(.67f-.14f*Mathf.Abs(j))*w;
                        if(element==2){Discharge(p,crest+Up*.27f*w,w,t,3+j);continue;}
                        g.Gem(p,crest,.24f*w,Dark,Mid,.69f,.38f,4);
                        ElementTip(crest,Up,w*.60f,t);
                    }
                    break;
                case 9:
                    for(int j=0;j<5;j++){
                        var d=Rad(j*Tau/5+t*.5f);
                        var top=d*.84f*size+Up*(1.5f*(1-Smooth(t/.59f))+.12f)*size;
                        g.Gem(top+(Up+d*.29f)*w*.57f,top,.13f*w,Mid,Lit,.35f,.73f);
                    }
                    break;
            }
        }

        void Formation(float t)
        {
            float w=size*Window(t,.18f,.74f);
            if(w<.012f)return;
            switch(form)
            {
                case 2:
                    // Three converging ground splinters anticipate the heavy drop.
                    for(int i=0;i<3;i++){var d=Rad(i*Tau/3);g.Gem(d*(1.05f-.34f*t)*size,d*.37f*size+Up*.08f,w*.083f,Dark,Lit);}
                    break;
                case 3: case 8:
                    var axis=form==3?Forward:Right;
                    for(int i=-2;i<=2;i++){
                        var at=axis*(i*size*.54f)+Up*.045f;
                        g.Gem(at-axis*.21f*size,at+axis*.24f*size,w*.055f,Mid,Lit);
                    }
                    break;
                case 4:
                    for(int i=0;i<4;i++){var arm=Rad(i*Mathf.PI*.5f);g.Gem(arm*.18f*size,arm*(.25f+t*.86f)*size+Up*.11f,w*.12f,Mid,Lit);}
                    break;
                case 6:
                    for(int i=0;i<3;i++){var d=Rad(i*Tau/3+t*1.8f);g.Gem(d*(1-t*.72f)*size,Up*.15f+d*(.63f-t*.50f)*size,w*.08f,Dark,Lit);}
                    break;
                case 7:
                    for(int i=-1;i<=1;i++){
                        var at=from+Right*(.32f*i)*size;
                        g.Gem(at,at+Up*((.89f-.12f*Mathf.Abs(i))*size),w*.23f,Dark,Lit,.66f,.5f,4);
                    }
                    break;
                case 9:
                    var pivot=Up*(1.5f*size);
                    g.Arc(pivot,Right,Forward,t*3,Mathf.PI*1.75f,size*(.46f+.22f*t),.042f*w,Mid,Lit);
                    break;
            }
        }
    }
}
