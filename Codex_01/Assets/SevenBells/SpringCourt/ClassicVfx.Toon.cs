using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    internal sealed partial class ClassicVfx
    {
        enum Drawing { Firebird, FallingSun, IceJaw, SnowSpiral, Chain, Fork, Briar, Venom, Oculus, Sanctuary, Wake, Ember, Splinter, Seed, Star }
        struct Exposure
        {
            public Drawing drawing;
            public Vector3 start, end, up;
            public float age, life, width, height, arc, seed;
            public bool flight;
        }
        readonly List<Exposure> exposures=new List<Exposure>(96);

        void Expose(Drawing art,Vector3 a,Vector3 b,Vector3 up,float width,float height,float at,float duration,bool flight=false,float arc=0)
        {
            exposures.Add(new Exposure{drawing=art,start=a,end=b,up=up,width=width,height=height,age=-at,
                life=Mathf.Max(.035f,duration),flight=flight,arc=arc,seed=Rand()});
        }

        void TickExposures(float dt,Vector3 forward)
        {
            int alive=0;
            for(int i=0;i<exposures.Count;i++){
                var e=exposures[i];e.age+=dt;
                if(e.age>=e.life)continue;
                exposures[alive++]=e;
                if(e.age<0)continue;
                float t=e.age/e.life, k=e.flight?t*t:0;
                var centre=Vector3.Lerp(e.start,e.end,k)+U*(4*e.arc*k*(1-k))-forward*1.11f;
                var up=Vector3.ProjectOnPlane(e.up,forward).normalized;
                if(up.sqrMagnitude<.1f)up=U;
                var right=Vector3.Cross(up,forward).normalized;
                int first=iceVerts.Count;
                for(int j=0;j<4;j++){
                    float x=j<2?-1:1,y=j==0||j==3?-1:1;
                    IceVertex(centre+right*(x*e.width)+up*(y*e.height),Vector3.zero,10+(int)e.drawing,
                        new Vector4(x,y,t,e.seed),Color.white);
                }
                IceQuad(first,first+1,first+2,first+3);
            }
            exposures.RemoveRange(alive,exposures.Count-alive);
        }

        void Pop(Vector3 to,float e,float at,Color32 c)
        {
            Ring(to,.4f*e,2.6f*e,.3f,c,at);
            Warp(to+U*.4f,.5f*e,3.4f*e,.32f,.45f,c,at);
            Glow(to+U*.4f,.4f*e,1.4f*e,.07f,c,at,1);
        }

        void ToonBlizzard(Vector3 to,float s,float delay,float T,bool primary)
        {
            if(primary){
                var wind=(-U*5.5f-R*3.4f);
                for(int i=0;i<60;i++){
                    var start=to+R*Rand(-3.2f,6.2f)+U*Rand(.5f,7.5f);
                    var q=New(Sprite.Snow,start,Rand(.3f,.55f)*s,.2f*s,Rand(.7f,1.2f),IceWhite,Clear(IceMid));
                    q.age=-delay-Rand(0,.75f);q.vel=wind*Rand(.7f,1.2f);q.spin=Rand(-240,240);q.heat=.8f;q.fadeIn=.08f;q.soft=.15f;q.layer=2;Add(q);
                }
                for(int i=0;i<22;i++){
                    var start=to+R*Rand(-2.5f,7f)+U*Rand(0,7.5f);
                    var q=New(Sprite.Streak,start,.24f*s,.2f*s,Rand(.3f,.45f),C(214,238,255,150),C(200,230,255,0));
                    q.age=-delay-Rand(0,.85f);q.face=Face.Velocity;q.vel=wind*2.1f;q.length=3.2f*s;q.fadeIn=.08f;q.layer=2;Add(q);
                }
            }
            // Three icicles drive in, tip first; the first lands with the hit. Each roots a small crystal.
            for(int j=0;j<3;j++){
                float land=T+j*.075f,fall=.2f;
                var foot=to+R*((j-1)*.26f*s)+U*(j==0?0:.1f);
                var tip=foot+U*.25f;var start=tip+U*5.2f+R*3.1f;
                var v=(tip-start)/fall;
                solidVel=v;
                Spike(start-v.normalized*.9f*s,v,.3f*s,.95f*s,land-fall,fall+.02f,true,IceBody,0);
                solidVel=Vector3.zero;
                Erupt(foot,(U+R*((j-1)*.4f)).normalized,.36f*s,(j==0?1.05f:.75f)*s,land,.85f,j!=1);
            }
            Frost(to,2.2f*s,T,1.7f,.3f);
            Pop(to,.7f*s,T,IceMid);
        }

        void DrawCast(int id,Vector3 from,Vector3 to,float s,float delay,float travel,bool primary)
        {
            PrepareIce();
            float hit=delay+travel;
            var p=to+U*.14f*s;
            void Impact(Drawing art,float width,float height,float life,float rise=0){
                var centre=p+U*rise*s;
                Expose(art,centre,centre,U,width*s,height*s,hit,life);
            }
            void Fly(Drawing art,Vector3 a,float width,float height,float arc){
                Expose(art,a,p,p-a,width*s,height*s,delay,travel,true,arc*s);
            }
            void Stroke(Drawing art,Vector3 a,Vector3 b,float width,float at,float life){
                var mid=(a+b)*.5f;
                Expose(art,mid,mid,b-a,width*s,Vector3.ProjectOnPlane(b-a,lens.transform.forward).magnitude*.5f,at,life);
            }
            Color32 light,dark;
            switch(id){
                case 0:
                    Fly(Drawing.Ember,from,.40f,.72f,.45f);
                    Impact(Drawing.Firebird,1.30f,.97f,.60f,.16f);
                    light=C(255,202,68);dark=C(223,54,36);break;
                case 2:
                    Fly(Drawing.FallingSun,p+U*4*s-R*1.5f*s,.54f,1.20f,0);
                    Impact(Drawing.Wake,1.42f,1.01f,.56f);
                    light=C(255,224,123);dark=C(175,53,84);break;
                case 12:
                    Impact(Drawing.IceJaw,1.06f,1.14f,.69f,.15f);
                    light=IceWhite;dark=IceMid;break;
                case 19:
                    Swarm(id,from,to,s,delay,travel,primary);
                    ToonBlizzard(to,s,delay,hit,primary);
                    return;
                case 25:case 26:
                    var source=id==26?p+(U*3.65f+R*.28f)*s:from;
                    Stroke(id==26?Drawing.Fork:Drawing.Chain,source,p,id==26?.65f:.40f,delay,travel+.26f);
                    Impact(Drawing.Star,.72f,.68f,.28f);
                    light=C(245,224,255);dark=C(144,85,237);break;
                case 33:
                    Fly(Drawing.Seed,from,.24f,.45f,.23f);
                    Impact(Drawing.Briar,1.04f,1.05f,.75f,.29f);
                    light=C(227,176,133);dark=C(159,59,105);break;
                case 36:
                    Fly(Drawing.Seed,from,.32f,.43f,.82f);
                    Impact(Drawing.Venom,1.05f,1.15f,.83f,.28f);
                    light=C(188,245,102);dark=C(117,64,165);break;
                case 42:
                    Stroke(Drawing.Oculus,p+U*3.25f*s,p,.94f,delay,travel+.43f);
                    Impact(Drawing.Star,.97f,.77f,.37f);
                    light=C(255,224,138);dark=C(231,141,55);break;
                case 47:case 50:
                    var gate=(id==47?from:to)+U*1.45f;
                    if(primary)Expose(Drawing.Sanctuary,gate,gate,U,1.04f*s,1.04f*s,delay,.84f);
                    if(id==50)return;
                    Fly(Drawing.Star,gate,.21f,.49f,0);
                    Impact(Drawing.Star,.68f,.58f,.29f);
                    light=C(255,229,154);dark=C(69,187,180);break;
                default:return;
            }
            Spray(p,primary?25:10,2.85f*s,.43f,light,dark,hit,6,2.2f,.07f*s);
        }
    }
}
