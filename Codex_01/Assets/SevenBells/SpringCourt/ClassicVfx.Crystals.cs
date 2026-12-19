using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // Real, cel-shaded geometry for the spells: irregular spikes that erupt with an overshoot,
    // faceted balls for fire, rock and bubbles, straight pillars of light, thorned vines that grow
    // along a curve, tumbling fragments when things break, and a stain spreading over the floor.
    internal sealed partial class ClassicVfx
    {
        enum Shape : byte { Spike, Ball, Pillar, Plate, Flask, Meteor, Ember }
        struct Solid
        {
            public Vector3 foot, axis, vel; public float width, height, age, life, seed, fade, gravity, drag, spin, glow;
            public bool front, broken; public Shape shape; public int pieces; public Color32 tint;
        }
        struct Chunk { public Vector3 pos, vel, spinAxis; public float angle, spin, size, age, life, seed, glow; public Color32 tint; }
        struct Rime { public Vector3 pos; public float size, age, life, spread; public Color32 tint; }
        struct Vine { public Vector3 a, b, c; public float width, age, life, seed; public bool front; public Color32 tint, thorn; }

        readonly List<Solid> solids=new List<Solid>(128);
        readonly List<Chunk> chunks=new List<Chunk>(256);
        readonly List<Rime> rimes=new List<Rime>(8);
        readonly List<Vine> vines=new List<Vine>(16);
        readonly List<Vector3> iceVerts=new List<Vector3>(4096);
        readonly List<Vector4> iceUv=new List<Vector4>(4096), iceOut=new List<Vector4>(4096);
        readonly List<Color32> iceTint=new List<Color32>(4096);
        readonly List<int> iceTris=new List<int>(16384);
        Mesh iceMesh, rimeMesh; Material iceMaterial, rimeMaterial; GameObject iceHolder, rimeHolder;
        Transform iceParent; int iceLayer;
        const float ShatterTime=.2f;
        // Set around a Spike call to launch it as a projectile.
        Vector3 solidVel;
        static readonly Color32 IceBody=new Color32(64,160,250,255);

        static float Hash(float seed,int i){float v=Mathf.Sin(seed*12.9898f+i*78.233f)*43758.5453f;return v-Mathf.Floor(v);}

        void PrepareIce()
        {
            if(iceMesh)return;
            iceMaterial=new Material(Resources.Load<Shader>("Expedition/ClassicVfxIce")){name="Classic spell solids"};
            iceMaterial.SetTexture("_FlowTex",noise);
            rimeMaterial=new Material(Resources.Load<Shader>("Expedition/ClassicVfxFrost")){name="Classic spell stain"};
            rimeMaterial.SetTexture("_FlowTex",noise);
            iceMesh=new Mesh{name="Classic spell solids",indexFormat=IndexFormat.UInt32};iceMesh.MarkDynamic();
            rimeMesh=new Mesh{name="Classic spell stain"};rimeMesh.MarkDynamic();
            iceHolder=Holder("ClassicVfxIce",iceParent,iceLayer,iceMesh,iceMaterial);
            rimeHolder=Holder("ClassicVfxRime",iceParent,iceLayer,rimeMesh,rimeMaterial);
        }

        internal void Erupt(Vector3 foot,Vector3 axis,float width,float height,float at,float life,bool front)=>
            Spike(foot,axis,width,height,at,life,front,IceBody,0);
        internal void Spike(Vector3 foot,Vector3 axis,float width,float height,float at,float life,bool front,Color32 tint,float glow)
        {
            PrepareIce();
            solids.Add(new Solid{foot=foot,axis=axis.normalized,width=width,height=height,age=-at,life=life,seed=Rand()*9+1,front=front,vel=solidVel,
                shape=Shape.Spike,fade=solidVel.sqrMagnitude>0?.03f:ShatterTime,pieces=Mathf.Clamp(Mathf.RoundToInt(height*5),3,10),tint=tint,glow=glow});
        }
        internal void Ball(Vector3 centre,float size,Vector3 vel,float at,float life,float fade,Color32 tint,float glow,bool front=true,float drag=0,float gravity=0,int pieces=0,float spin=0)
        {
            PrepareIce();
            solids.Add(new Solid{foot=centre,axis=(U+R*Rand(-.5f,.5f)).normalized,width=size,height=size,vel=vel,age=-at,life=life,seed=Rand()*9+1,front=front,
                shape=Shape.Ball,fade=fade,drag=drag,gravity=gravity,pieces=pieces,tint=tint,glow=glow,spin=spin});
        }
        internal void Pillar(Vector3 foot,float width,float height,float at,float life,Color32 tint,bool front)
        {
            PrepareIce();
            solids.Add(new Solid{foot=foot,axis=U,width=width,height=height,age=-at,life=life,seed=Rand()*9+1,front=front,
                shape=Shape.Pillar,fade=life*.4f,tint=tint,glow=1});
        }
        // A straight jet from foot along axis; it arrives whole and thins away.
        internal void Beam(Vector3 foot,Vector3 axis,float width,float length,float at,float life,Color32 tint,float glow)
        {
            PrepareIce();
            solids.Add(new Solid{foot=foot,axis=axis.normalized,width=width,height=length,age=-at,life=life,seed=Rand()*9+1,front=true,
                shape=Shape.Pillar,fade=life*.4f,tint=tint,glow=glow});
        }
        // A clean six-sided tile facing the lens, such as one cell of a honeycomb.
        internal void Plate(Vector3 centre,float size,float at,float life,Color32 tint,float glow,int pieces=0)
        {
            PrepareIce();
            solids.Add(new Solid{foot=centre,axis=-lens.transform.forward,width=size,height=size*.3f,age=-at,life=life,seed=Rand()*9+1,front=true,
                shape=Shape.Plate,fade=.16f,tint=tint,glow=glow,pieces=pieces});
        }
        internal void Frost(Vector3 pos,float size,float at,float life,float spread)=>Stain(pos,size,at,life,spread,new Color32(92,178,255,255));
        internal void Stain(Vector3 pos,float size,float at,float life,float spread,Color32 tint)
        {
            PrepareIce();
            rimes.Add(new Rime{pos=pos,size=size,age=-at,life=life,spread=spread,tint=tint});
        }
        // A vine that grows from a to c, bowing through b.
        internal void Grow(Vector3 a,Vector3 b,Vector3 c,float width,float at,float life,bool front,Color32 tint,Color32 thorn)
        {
            PrepareIce();
            vines.Add(new Vine{a=a,b=b,c=c,width=width,age=-at,life=life,seed=Rand()*9+1,front=front,tint=tint,thorn=thorn});
        }

        void Break(in Solid c,Vector3 forward)
        {
            for(int i=0;i<c.pieces;i++){
                float along=(i+Rand())/c.pieces;
                var from=c.shape==Shape.Ball || c.shape==Shape.Plate?c.foot+Disc(c.width*.3f):c.foot+c.axis*(c.height*along);
                var dir=(R*Rand(-1,1)+U*Rand(-.1f,1.2f)).normalized;
                chunks.Add(new Chunk{pos=from-(c.front?forward*.9f:Vector3.zero),vel=dir*Rand(1.2f,3.6f)+c.axis*Rand(0,1.4f)+c.vel*.15f,
                    spinAxis=Random.onUnitSphere,angle=Rand()*360,spin=Rand(-900,900),
                    size=c.width*Rand(.2f,.42f)*(c.shape==Shape.Ball?.6f:1),life=Rand(.5f,.9f),seed=Rand()*9+1,tint=c.tint,glow=c.glow});
            }
            if(c.glow>0 || c.shape!=Shape.Spike)return;
            var mid=c.foot+c.axis*(c.height*.5f);
            Spray(mid,(int)(5+c.height*7),3.2f,.45f,IceWhite,IceMid,0,10,2.4f,.055f);
            Motes(mid,(int)(4+c.height*5),c.height*.4f,.09f,.9f,IceWhite,IceMid,0,.15f,-U*.6f,4);
        }

        void IceQuad(int a,int b,int c,int d){iceTris.Add(a);iceTris.Add(b);iceTris.Add(c);iceTris.Add(a);iceTris.Add(c);iceTris.Add(d);}
        void IceVertex(Vector3 p,Vector3 outward,float glow,Vector4 uv,Color32 tint)
        {
            iceVerts.Add(p);iceOut.Add(new Vector4(outward.x,outward.y,outward.z,glow));iceUv.Add(uv);iceTint.Add(tint);
        }

        void BuildSolid(in Solid c,Vector3 forward)
        {
            if(c.shape==Shape.Ember){BuildEmber(c);return;}
            if(c.shape==Shape.Flask){BuildFlask(c,forward);return;}
            if(c.shape==Shape.Meteor){BuildMeteor(c,forward);return;}
            float t=c.age;
            float left=c.life-t;
            float dissolve=left<c.fade?1-left/c.fade:0;
            float height,girth,flash;
            if(c.shape==Shape.Spike){
                // Shoot up past full height, then settle.
                float k=Mathf.Clamp01(t/.17f),grow=1-Mathf.Pow(1-k,3);
                float settle=Mathf.Exp(-Mathf.Max(0,t-.1f)*13)*Mathf.Sin(Mathf.Max(0,t-.1f)*34)*.11f;
                height=c.height*(grow+settle+(k<1?.14f*Mathf.Sin(k*Mathf.PI):0));
                girth=c.width*.5f*Mathf.Clamp01(t/.09f)*(1-settle*.6f);
                flash=Mathf.Exp(-t*22f);
            }else if(c.shape==Shape.Plate){
                float k=Mathf.Clamp01(t/.12f),pop=1-Mathf.Pow(1-k,3)+(k<1?.22f*Mathf.Sin(k*Mathf.PI):0);
                height=c.height;girth=c.width*.5f*pop;
                flash=Mathf.Exp(-t*20f);
            }else if(c.shape==Shape.Ball){
                float k=Mathf.Clamp01(t/.1f),pop=1-Mathf.Pow(1-k,3)+(k<1?.18f*Mathf.Sin(k*Mathf.PI):0);
                height=c.height*pop*(1+.25f*Mathf.Clamp01(t/c.life));girth=height*.5f;
                flash=c.glow>0?Mathf.Exp(-t*26f):0;
            }else{
                // A pillar arrives at full height and thins to a thread.
                float k=Mathf.Clamp01(t/.06f);
                height=c.height;girth=c.width*.5f*k*(1-.75f*Mathf.Pow(Mathf.Clamp01(t/c.life),1.6f));
                flash=Mathf.Exp(-t*14f);
            }
            var a=c.spin!=0?Quaternion.AngleAxis(c.spin*t,forward)*c.axis:c.axis;
            var x=Vector3.Cross(a,forward);x=x.sqrMagnitude<.001f?R:x.normalized;var z=Vector3.Cross(x,a);
            var o=c.foot-(c.front?forward*.9f:Vector3.zero);
            if(c.shape==Shape.Ball)o-=a*(height*.5f);
            int first=iceVerts.Count;
            // Three uneven, twisted rings: no two solids match.
            for(int ring=0;ring<3;ring++){
                float hf,radius;
                switch(c.shape){
                    case Shape.Spike:
                        hf=ring==0?-.06f:ring==1?.42f+.12f*Hash(c.seed,40):.76f+.08f*Hash(c.seed,41);
                        radius=ring==0?.92f:ring==1?1.14f:.58f;break;
                    case Shape.Ball:
                        hf=ring==0?.16f:ring==1?.5f:.84f;radius=ring==1?1.0f:.76f;break;
                    case Shape.Plate:
                        hf=ring==0?0:ring==1?.55f:1;radius=ring==2?.7f:1;break;
                    default:
                        hf=ring*.5f;radius=1;break;
                }
                bool neat=c.shape==Shape.Plate;
                float wobble=neat?0:c.shape==Shape.Pillar?.08f:.4f;
                float twist=neat?0:ring*.36f+Hash(c.seed,50+ring)*.5f;
                for(int j=0;j<6;j++){
                    float ang=j*Mathf.PI/3+twist+(neat?0:(Hash(c.seed,ring*6+j)-.5f)*.42f);
                    float r=girth*radius*(1-wobble*.5f+wobble*Hash(c.seed,20+ring*6+j));
                    var spoke=x*Mathf.Cos(ang)+z*Mathf.Sin(ang);
                    IceVertex(o+a*(height*hf)+spoke*r,spoke,c.glow,new Vector4(c.shape==Shape.Spike?Mathf.Max(0,hf):.5f,c.seed,flash,dissolve),c.tint);
                }
            }
            IceVertex(o+a*height+x*(girth*.22f*(Hash(c.seed,60)-.5f)),a,c.glow,new Vector4(1,c.seed,flash,dissolve),c.tint);
            for(int ring=0;ring<2;ring++)
                for(int j=0;j<6;j++){
                    int p=first+ring*6+j,q=first+ring*6+(j+1)%6;
                    IceQuad(p,p+6,q+6,q);
                }
            int tip=first+18;
            for(int j=0;j<6;j++){iceTris.Add(first+12+j);iceTris.Add(tip);iceTris.Add(first+12+(j+1)%6);}
            if(c.shape!=Shape.Ball)return;
            int under=iceVerts.Count;
            IceVertex(o,-a,c.glow,new Vector4(.5f,c.seed,flash,dissolve),c.tint);
            for(int j=0;j<6;j++){iceTris.Add(first+j);iceTris.Add(first+(j+1)%6);iceTris.Add(under);}
        }

        void BuildChunk(in Chunk c)
        {
            var q=Quaternion.AngleAxis(c.angle,c.spinAxis);
            Vector3 ax=q*Vector3.up*(c.size*1.9f),bx=q*Vector3.right*(c.size*.6f),cx=q*Vector3.forward*(c.size*.45f);
            int n=iceVerts.Count;
            float fade=Mathf.Clamp01((c.age/c.life-.55f)/.45f);
            var uv=new Vector4(.7f,c.seed,Mathf.Exp(-c.age*10)*(c.glow>0?0:1),fade);
            IceVertex(c.pos+ax,ax.normalized*.5f,c.glow,uv,c.tint);IceVertex(c.pos-ax,-ax.normalized*.5f,c.glow,uv,c.tint);
            IceVertex(c.pos+bx,bx.normalized*.5f,c.glow,uv,c.tint);IceVertex(c.pos-bx,-bx.normalized*.5f,c.glow,uv,c.tint);
            IceVertex(c.pos+cx,cx.normalized*.5f,c.glow,uv,c.tint);IceVertex(c.pos-cx,-cx.normalized*.5f,c.glow,uv,c.tint);
            int[] f={0,2,4, 0,4,3, 0,3,5, 0,5,2, 1,4,2, 1,3,4, 1,5,3, 1,2,5};
            for(int i=0;i<f.Length;i++)iceTris.Add(n+f[i]);
        }

        void BuildVine(in Vine v,Vector3 forward)
        {
            const int Segments=9,Sides=5;
            float k=Mathf.Clamp01(v.age/.24f),grown=1-Mathf.Pow(1-k,3);
            float left=v.life-v.age,dissolve=left<.22f?1-left/.22f:0;
            var shift=v.front?-forward*.9f:Vector3.zero;
            int first=iceVerts.Count;
            for(int i=0;i<=Segments;i++){
                float t=grown*i/Segments;
                var p=(1-t)*(1-t)*v.a+2*t*(1-t)*v.b+t*t*v.c+shift;
                var tangent=(2*(1-t)*(v.b-v.a)+2*t*(v.c-v.b)).normalized;
                var x=Vector3.Cross(tangent,forward);x=x.sqrMagnitude<.001f?R:x.normalized;var z=Vector3.Cross(x,tangent);
                float radius=v.width*.5f*Mathf.Pow(1-i/(float)Segments,.7f)*(.85f+.3f*Hash(v.seed,i));
                var uv=new Vector4(i/(float)Segments,v.seed,Mathf.Exp(-v.age*20),dissolve);
                for(int j=0;j<Sides;j++){
                    float ang=j*6.2832f/Sides+i*.5f;
                    var spoke=x*Mathf.Cos(ang)+z*Mathf.Sin(ang);
                    IceVertex(p+spoke*radius,spoke,0,uv,v.tint);
                }
            }
            for(int i=0;i<Segments;i++)
                for(int j=0;j<Sides;j++){
                    int p=first+i*Sides+j,q=first+i*Sides+(j+1)%Sides;
                    IceQuad(p,p+Sides,q+Sides,q);
                }
            // Thorns sit on alternating sides and lean with the growth.
            for(int i=2;i<Segments-1;i+=2){
                float t=grown*i/Segments;
                var p=(1-t)*(1-t)*v.a+2*t*(1-t)*v.b+t*t*v.c+shift;
                var tangent=(2*(1-t)*(v.b-v.a)+2*t*(v.c-v.b)).normalized;
                var x=Vector3.Cross(tangent,forward);x=x.sqrMagnitude<.001f?R:x.normalized;
                var side=x*(i%4==0?1:-1);
                float size=v.width*(1.15f-.08f*i)*grown;
                var uv=new Vector4(.6f,v.seed,Mathf.Exp(-v.age*20),dissolve);
                int n=iceVerts.Count;
                IceVertex(p+tangent*(size*.35f),tangent,0,uv,v.thorn);IceVertex(p-tangent*(size*.35f),-tangent,0,uv,v.thorn);
                IceVertex(p-forward*(size*.3f),-forward,0,uv,v.thorn);IceVertex(p+side*(size*1.25f)+tangent*(size*.45f),side,0,uv,v.thorn);
                iceTris.Add(n);iceTris.Add(n+1);iceTris.Add(n+3);iceTris.Add(n);iceTris.Add(n+2);iceTris.Add(n+3);iceTris.Add(n+1);iceTris.Add(n+2);iceTris.Add(n+3);
            }
        }

        void TickIce(float dt,Vector3 forward)
        {
            if(!iceMesh)return;
            iceVerts.Clear();iceUv.Clear();iceOut.Clear();iceTint.Clear();iceTris.Clear();
            var down=-U;
            for(int i=solids.Count-1;i>=0;i--){
                var c=solids[i];
                if(c.age>=c.life){solids.RemoveAt(i);continue;}
                if(c.age>=0){
                    if(!c.broken && c.pieces>0 && c.life-c.age<c.fade){c.broken=true;Break(c,forward);}
                    BuildSolid(c,forward);
                    c.vel+=down*(c.gravity*dt);c.vel*=Mathf.Max(0,1-c.drag*dt);c.foot+=c.vel*dt;
                }
                c.age+=dt;solids[i]=c;
            }
            for(int i=vines.Count-1;i>=0;i--){
                var v=vines[i];
                if(v.age>=v.life){vines.RemoveAt(i);continue;}
                if(v.age>=0)BuildVine(v,forward);
                v.age+=dt;vines[i]=v;
            }
            for(int i=chunks.Count-1;i>=0;i--){
                var c=chunks[i];
                if(c.age>=c.life){chunks.RemoveAt(i);continue;}
                BuildChunk(c);
                c.vel+=down*(13*dt);c.vel*=Mathf.Max(0,1-.9f*dt);c.pos+=c.vel*dt;c.angle+=c.spin*dt;c.age+=dt;chunks[i]=c;
            }
            TickExposures(dt,forward);
            iceMesh.Clear();
            if(iceVerts.Count>0){
                iceMesh.SetVertices(iceVerts);iceMesh.SetColors(iceTint);iceMesh.SetUVs(0,iceUv);iceMesh.SetUVs(1,iceOut);iceMesh.SetTriangles(iceTris,0,false);
                iceMesh.bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            }

            iceVerts.Clear();iceUv.Clear();iceTint.Clear();iceTris.Clear();
            for(int i=rimes.Count-1;i>=0;i--){
                var r=rimes[i];
                if(r.age>=r.life){rimes.RemoveAt(i);continue;}
                if(r.age>=0){
                    float reach=1-Mathf.Pow(1-Mathf.Clamp01(r.age/r.spread),2.2f);
                    float alpha=Mathf.Clamp01((r.life-r.age)/.5f);
                    var o=r.pos+Vector3.up*.1f;float h=r.size*.5f;
                    int n=iceVerts.Count;
                    iceVerts.Add(o+new Vector3(-h,0,-h));iceVerts.Add(o+new Vector3(-h,0,h));iceVerts.Add(o+new Vector3(h,0,h));iceVerts.Add(o+new Vector3(h,0,-h));
                    iceUv.Add(new Vector4(0,0,reach,alpha));iceUv.Add(new Vector4(0,1,reach,alpha));iceUv.Add(new Vector4(1,1,reach,alpha));iceUv.Add(new Vector4(1,0,reach,alpha));
                    for(int j=0;j<4;j++)iceTint.Add(r.tint);
                    IceQuad(n,n+1,n+2,n+3);
                }
                r.age+=dt;rimes[i]=r;
            }
            rimeMesh.Clear();
            if(iceVerts.Count>0){
                rimeMesh.SetVertices(iceVerts);rimeMesh.SetColors(iceTint);rimeMesh.SetUVs(0,iceUv);rimeMesh.SetTriangles(iceTris,0,false);
                rimeMesh.bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            }
        }

        void ClearIce()
        {
            exposures.Clear();solids.Clear();chunks.Clear();rimes.Clear();vines.Clear();
            if(iceMesh){iceMesh.Clear();rimeMesh.Clear();}
        }
        void DisposeIce()
        {
            if(!iceMesh)return;
            Object.Destroy(iceMesh);Object.Destroy(rimeMesh);Object.Destroy(iceMaterial);Object.Destroy(rimeMaterial);
            if(iceHolder)Object.Destroy(iceHolder);if(rimeHolder)Object.Destroy(rimeHolder);
        }

        // Three waves burst outwards from the target: a tall core, a ring of blades, a low outer fringe.
        void CrystalCluster(Vector3 to,float s,float T,float life)
        {
            // Sized to the struck tile: the fringe stays inside one cell.
            s*=.5f;
            Erupt(to+U*.12f*s,(U+R*.06f).normalized,.95f*s,2.9f*s,T,life,false);
            Erupt(to+(R*-.34f+U*.02f)*s,(U-R*.28f).normalized,.7f*s,2.1f*s,T+.02f,life-.03f,true);
            Erupt(to+(R*.36f-U*.03f)*s,(U+R*.3f).normalized,.66f*s,1.9f*s,T+.035f,life-.05f,true);
            for(int i=0;i<7;i++){
                float a=i*6.2832f/7+.4f,cs=Mathf.Cos(a),sn=Mathf.Sin(a);
                var foot=to+(R*(cs*.82f)+U*(sn*.36f))*s;
                Erupt(foot,(U+R*(cs*.5f)+U*(sn*.1f)).normalized,Rand(.42f,.58f)*s,Rand(1.15f,1.75f)*s,T+.06f+Rand(0,.03f),life-.08f-Rand(0,.05f),sn<.1f);
            }
            for(int i=0;i<11;i++){
                float a=i*6.2832f/11+.15f,cs=Mathf.Cos(a),sn=Mathf.Sin(a);
                var foot=to+(R*(cs*1.42f)+U*(sn*.62f))*s;
                Erupt(foot,(U+R*(cs*.8f)).normalized,Rand(.26f,.38f)*s,Rand(.55f,1.0f)*s,T+.12f+Rand(0,.04f),life-.14f-Rand(0,.06f),sn<.1f);
            }
            for(int i=0;i<12;i++){
                var foot=to+(R*Rand(-1.2f,1.2f)+U*Rand(-.5f,.5f))*s;
                Erupt(foot,(U+R*Rand(-.5f,.5f)).normalized,Rand(.14f,.22f)*s,Rand(.25f,.48f)*s,T+Rand(.04f,.16f),life-Rand(.1f,.25f),foot.y<to.y);
            }
        }
    }
}
