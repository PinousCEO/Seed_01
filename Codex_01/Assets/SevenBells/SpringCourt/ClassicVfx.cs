using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // Flow-mapped flames, smoke and light share a dynamic mesh. Unity particle systems
    // draw the tumbling fragments and trailing sparks. Both use the battle clock.
    internal sealed partial class ClassicVfx
    {
        internal enum Face { Billboard, Ground, Velocity, Upright }
        internal enum Sprite { Glow, FlameA, FlameB, Smoke, Ring, Streak, Star, Shard, BoltA, BoltB, Crack, Circle, Snow, Beam, Leaf, Thorn, Rays, Flare, Shock, Slash }

        internal struct Particle
        {
            public Vector3 pos, vel, axis, center;
            public float age, life, size0, size1, grow, rot, spin, gravity, drag, stretch, length;
            public float erode0, erode1, soft, hold, fadeIn, add, heat, bright, flow, seed, turb, pull, swirl, trail, flicker;
            public Color32 c0, c1;
            public Sprite sprite; public Face face; public int layer; public bool flip;
        }
        struct Ripple { public Vector3 pos; public float age, life, size0, size1, power; public Color32 tint; }
        struct Jolt { public float at, power; }

        readonly List<Particle> live=new List<Particle>(1024);
        readonly List<Ripple> ripples=new List<Ripple>(16);
        readonly List<Jolt> jolts=new List<Jolt>(8);
        readonly List<Vector3> verts=new List<Vector3>(4096);
        readonly List<Color32> tints=new List<Color32>(4096);
        readonly List<Vector4> uv0=new List<Vector4>(4096), uv1=new List<Vector4>(4096), uv2=new List<Vector4>(4096);
        readonly List<Vector2> rippleUv=new List<Vector2>(64);
        readonly List<int> tris=new List<int>(6144);
        readonly Mesh mesh, rippleMesh; readonly Material material, rippleMaterial; readonly Texture2D atlas, noise;
        readonly GameObject holder, rippleHolder;
        readonly Camera lens;
        bool needsTick;
        Vector3 shakeOffset; float shake, clock;
        uint state=0x9E3779B9;

        static Texture2D Load(string path,TextureWrapMode wrap)
        {
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true,true){name=path,wrapMode=wrap,filterMode=FilterMode.Bilinear};
            t.LoadImage(GameContent.Load<TextAsset>(path).bytes,true);
            return t;
        }
        GameObject Holder(string name,Transform parent,int layer,Mesh m,Material mat)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=layer;go.transform.SetParent(parent,false);
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            go.GetComponent<MeshFilter>().sharedMesh=m;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return go;
        }
        internal ClassicVfx(Transform parent,int layer,Camera lens,SpellParticleArt particleArt)
        {
            this.lens=lens;this.particleArt=particleArt;iceParent=parent;iceLayer=layer;
            atlas=Load("Expedition/ClassicVfxAtlas",TextureWrapMode.Clamp);
            noise=Load("Expedition/ClassicVfxNoise",TextureWrapMode.Repeat);
            material=new Material(Resources.Load<Shader>("Expedition/ClassicVfx")){name="Classic spell sprites",mainTexture=atlas};
            material.SetTexture("_FlowTex",noise);
            rippleMaterial=new Material(Resources.Load<Shader>("Expedition/ClassicVfxWarp")){name="Classic spell shock"};
            mesh=new Mesh{name="Classic spell sprites"};mesh.MarkDynamic();
            rippleMesh=new Mesh{name="Classic spell shock"};rippleMesh.MarkDynamic();
            holder=Holder("ClassicVfx",parent,layer,mesh,material);
            rippleHolder=Holder("ClassicVfxShock",parent,layer,rippleMesh,rippleMaterial);
        }

        internal float Rand(){state^=state<<13;state^=state>>17;state^=state<<5;return (state>>8)*(1f/16777216f);}
        internal float Rand(float a,float b)=>a+(b-a)*Rand();
        internal Vector3 U=>lens.transform.up;
        internal Vector3 R=>lens.transform.right;

        // Defaults describe a soft additive puff; callers override what differs.
        internal Particle New(Sprite sprite,Vector3 pos,float size0,float size1,float life,Color32 c0,Color32 c1)
        {
            return new Particle{sprite=sprite,pos=pos,size0=size0,size1=size1,life=life,c0=c0,c1=c1,
                face=Face.Billboard,grow=1,stretch=1,erode0=0,erode1=0,soft=.35f,hold=0,fadeIn=0,add=1,heat=0,bright=1,layer=1,
                rot=Rand()*360,axis=Vector3.up,seed=Rand()*8};
        }
        internal void Add(in Particle p){if(live.Count<6000){live.Add(p);needsTick=true;}}
        internal void Warp(Vector3 pos,float size0,float size1,float life,float power,Color32 tint,float at)
        {
            ripples.Add(new Ripple{pos=pos,size0=size0,size1=size1,life=life,power=power,tint=tint,age=-at});
        }
        internal void Shake(float at,float power){jolts.Add(new Jolt{at=clock+at,power=power});}

        internal void Clear()
        {
            ClearIce();ClearStickers();bursts.Clear();frostForms.Clear();
            foreach(var emitter in ejecta)emitter?.Clear();
            live.Clear();ripples.Clear();jolts.Clear();mesh.Clear();rippleMesh.Clear();
            if(lens && shakeOffset!=Vector3.zero)lens.transform.position-=shakeOffset;
            shakeOffset=Vector3.zero;shake=0;needsTick=false;
        }

        // One reusable pair of Shuriken systems per active element. The holder has an
        // identity world transform, so the emitters use the same coordinates as the mesh.
        readonly SpellParticleArt particleArt;
        readonly SpellParticleEmitter[] ejecta=new SpellParticleEmitter[5];
        struct ImpactBurst { public Vector3 pos; public float when,scale; public int school,count,form; }
        readonly List<ImpactBurst> bursts=new(32);

        void Fragments(int school,Vector3 pos,float scale,float delay,int count,int form=-1)
        {
            if((uint)school>=ejecta.Length || bursts.Count>=128)return;
            needsTick=true;
            bursts.Add(new ImpactBurst{school=school,pos=pos,scale=scale,when=clock+delay,count=count,form=form});
        }

        bool TickBursts(float dt,Vector3 forward)
        {
            bool visible=false;
            foreach(var system in ejecta)if(system!=null)visible|=system.Advance(dt);
            for(int i=bursts.Count-1;i>=0;i--){
                var b=bursts[i];
                if(b.when>clock)continue;
                bursts.RemoveAt(i);
                int e=b.school;
                var emitter=ejecta[e];
                if(emitter==null){
                    emitter=ejecta[e]=new SpellParticleEmitter(holder.transform,particleArt);
                    emitter.Begin(e,true);
                }
                var pigment=SpellParticleArt.Palette[e];
                var edge=pigment.edge;
                var body=pigment.body;
                // Keep late fragments in the colours of the cast that produced them.
                if((uint)b.form<10){
                    switch(e){
                        case 0:edge=Flames[b.form].core;body=Flames[b.form].mantle;break;
                        case 1:edge=FrostColors[b.form].light;body=FrostColors[b.form].mid;break;
                        case 2:edge=VoltColors[b.form].edge;body=VoltColors[b.form].haze;break;
                    }
                }
                float drift=Rand(0,6.28f);
                for(int j=0;j<b.count;j++){
                    bool trail=(j%3)!=0;
                    float a=j*2.4f+drift+Rand(-.22f,.22f);
                    var dir=R*Mathf.Cos(a)+U*(Mathf.Sin(a)+(e==0?.56f:.18f))+forward*Rand(-.3f,.3f);
                    float speed=Rand(2.1f,5.6f)*(e==2?1.42f:e==3?.72f:1f);
                    var color=trail?Color32.Lerp(edge,C(255,255,240),Rand(.08f,.55f)):body;
                    var angles=new Vector3(Rand(0,360),Rand(0,360),Rand(0,360));
                    emitter.Emit(trail?SpellParticleArt.Layer.Glint:SpellParticleArt.Layer.Fragment,
                        b.pos-forward*1.75f+dir*(.13f*b.scale),dir*(speed*b.scale),
                        (trail?Rand(.095f,.19f):Rand(.112f,.235f))*b.scale,
                        Rand(.31f,.71f)*(e==2?.72f:1),color,angles,state|1u);
                }
                visible=true;
            }
            return visible || bursts.Count!=0;
        }

        void Quad(Vector3 o,Vector3 x,Vector3 y){verts.Add(o-x-y);verts.Add(o-x+y);verts.Add(o+x+y);verts.Add(o+x-y);}
        void Indices(int n){tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);}

        internal void Tick(float dt)
        {
            if(!needsTick || dt<=0)return;
            clock+=dt;
            // The view kicks on heavy hits. Remove last frame's offset before applying the new one.
            if(shakeOffset!=Vector3.zero)lens.transform.position-=shakeOffset;
            for(int i=jolts.Count-1;i>=0;i--)if(jolts[i].at<=clock){shake=Mathf.Max(shake,jolts[i].power);jolts.RemoveAt(i);}
            shake=Mathf.Max(0,shake-dt*(.9f+shake*5f));
            shakeOffset=shake>.002f?(lens.transform.right*Mathf.Sin(clock*71)+lens.transform.up*Mathf.Sin(clock*93+1.3f))*shake:Vector3.zero;
            if(shakeOffset!=Vector3.zero)lens.transform.position+=shakeOffset;

            var right=R;var up=U;var forward=lens.transform.forward;
            bool flying=TickBursts(dt,forward);
            TickIce(dt,forward);
            TickStickers(dt,right,up,forward);
            verts.Clear();tints.Clear();rippleUv.Clear();tris.Clear();
            for(int i=ripples.Count-1;i>=0;i--){
                var w=ripples[i];
                if(w.age>=w.life){ripples.RemoveAt(i);continue;}
                if(w.age>=0){
                    float k=w.age/w.life,g=1-(1-k)*(1-k);
                    float size=Mathf.Lerp(w.size0,w.size1,g);
                    var c=w.tint;c.a=(byte)(255*Mathf.Clamp01(w.power*(1-k)));
                    int n=verts.Count;
                    Quad(w.pos-forward*1.4f,right*(size*.5f),up*(size*.5f));
                    rippleUv.Add(new Vector2(0,0));rippleUv.Add(new Vector2(0,1));rippleUv.Add(new Vector2(1,1));rippleUv.Add(new Vector2(1,0));
                    for(int j=0;j<4;j++)tints.Add(c);
                    Indices(n);
                }
                w.age+=dt;ripples[i]=w;
            }
            rippleMesh.Clear();
            if(verts.Count>0){
                rippleMesh.SetVertices(verts);rippleMesh.SetColors(tints);rippleMesh.SetUVs(0,rippleUv);rippleMesh.SetTriangles(tris,0,false);
                rippleMesh.bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            }

            verts.Clear();tints.Clear();uv0.Clear();uv1.Clear();uv2.Clear();tris.Clear();
            int write=0;
            for(int i=0;i<live.Count;i++){
                var p=live[i];
                if(p.age>=p.life && p.age>0)continue;
                if(write!=i)live[write]=p;
                write++;
            }
            live.RemoveRange(write,live.Count-write);
            for(int layer=0;layer<3;layer++){
                if(layer==2)DrawFrostForms(dt,right,up,forward);
                for(int i=0;i<live.Count;i++){
                    var p=live[i];
                    if(p.layer!=layer || p.age<0)continue;
                    float k=Mathf.Clamp01(p.age/Mathf.Max(.0001f,p.life));
                    float g=Mathf.Clamp01(k/Mathf.Max(.0001f,p.grow));g=1-(1-g)*(1-g)*(1-g);
                    float size=Mathf.LerpUnclamped(p.size0,p.size1,g);
                    float fade=Mathf.Clamp01((k-p.hold)/Mathf.Max(.0001f,1-p.hold));
                    Color32 c=Color32.Lerp(p.c0,p.c1,fade);
                    if(p.fadeIn>0)c.a=(byte)(c.a*Mathf.Clamp01(p.age/p.fadeIn));
                    if(p.flicker>0)c.a=(byte)(c.a*(1-p.flicker*(.5f+.5f*Mathf.Sin(clock*41+p.seed*23))));
                    float erode=Mathf.Lerp(p.erode0,p.erode1,fade);
                    // Lift everything but ground decals towards the lens so a hit covers its target.
                    Vector3 x,y,o=p.layer>0?p.pos-forward*1.4f:p.pos;
                    switch(p.face){
                        case Face.Ground:
                            var q=Quaternion.Euler(0,p.rot,0);x=q*Vector3.right*(size*.5f);y=q*Vector3.forward*(size*.5f*p.stretch);break;
                        case Face.Velocity:
                            var d=p.vel.sqrMagnitude>.0001f?p.vel:p.axis;
                            var flat=(right*Vector3.Dot(d,right)+up*Vector3.Dot(d,up)).normalized;
                            if(flat.sqrMagnitude<.01f)flat=up;
                            float tail=p.trail>0?Mathf.Max(size*1.5f,d.magnitude*p.trail):p.length>0?p.length:size*p.stretch;
                            y=flat*(tail*.5f);x=Vector3.Cross(flat,forward)*(size*.5f);break;
                        case Face.Upright:
                            // Anchored at its foot and extended along the axis.
                            var a=p.axis.normalized;var side=Vector3.Cross(a,forward);
                            side=side.sqrMagnitude<.0001f?right:side.normalized;
                            y=a*(p.length>0?p.length*.5f:size*.5f*p.stretch);x=side*(size*.5f);o+=y;break;
                        default:
                            float rad=p.rot*Mathf.Deg2Rad,cs=Mathf.Cos(rad),sn=Mathf.Sin(rad);
                            x=(right*cs+up*sn)*(size*.5f);y=(up*cs-right*sn)*(size*.5f*p.stretch);break;
                    }
                    if(p.flip)x=-x;
                    int cell=(int)p.sprite;
                    int n=verts.Count;
                    Quad(o,x,y);
                    var fx=new Vector4(p.add,p.heat*(1-.8f*fade),p.bright,0);
                    var where=new Vector4(cell%4,4-cell/4,p.seed,p.flow);
                    uv0.Add(new Vector4(0,0,erode,p.soft));uv0.Add(new Vector4(0,1,erode,p.soft));
                    uv0.Add(new Vector4(1,1,erode,p.soft));uv0.Add(new Vector4(1,0,erode,p.soft));
                    for(int j=0;j<4;j++){tints.Add(c);uv1.Add(fx);uv2.Add(where);}
                    Indices(n);
                }
            }
            mesh.Clear();
            if(verts.Count>0){
                mesh.SetVertices(verts);mesh.SetColors(tints);mesh.SetUVs(0,uv0);mesh.SetUVs(1,uv1);mesh.SetUVs(2,uv2);
                mesh.SetTriangles(tris,0,false);
                mesh.bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            }
            // Integrate after drawing so a particle born this frame is seen at age zero.
            for(int i=0;i<live.Count;i++){
                var p=live[i];
                bool born=p.age>=0;
                p.age+=dt;
                if(born){
                    if(p.turb>0){float t=clock*3.1f+p.seed*7;p.vel+=(right*Mathf.Sin(t+p.pos.x*2.3f+p.pos.z)+up*Mathf.Cos(t*1.37f+p.pos.z*1.9f-p.pos.x))*(p.turb*dt);}
                    if(p.pull!=0 || p.swirl!=0){var to=p.center-p.pos;p.vel+=to*(p.pull*dt)+Vector3.Cross(forward,to)*(p.swirl*dt);}
                    p.vel-=up*(p.gravity*dt);p.vel*=Mathf.Max(0,1-p.drag*dt);
                    p.pos+=p.vel*dt;p.rot+=p.spin*dt;
                }
                live[i]=p;
            }
            needsTick=flying || frostForms.Count!=0 || live.Count!=0 || exposures.Count!=0 || jolts.Count!=0 || shakeOffset!=Vector3.zero ||
                ripples.Count!=0 || stickers.Count!=0 || ribbons.Count!=0 || solids.Count!=0 || chunks.Count!=0 || vines.Count!=0 || rimes.Count!=0;
        }

        internal void Dispose()
        {
            if(lens)lens.transform.position-=shakeOffset;
            DisposeIce();DisposeStickers();
            Object.Destroy(mesh);Object.Destroy(rippleMesh);Object.Destroy(material);Object.Destroy(rippleMaterial);
            Object.Destroy(atlas);Object.Destroy(noise);
            if(holder)Object.Destroy(holder);if(rippleHolder)Object.Destroy(rippleHolder);
        }
    }
}
