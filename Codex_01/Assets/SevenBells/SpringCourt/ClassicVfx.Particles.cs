using UnityEngine;

namespace SevenBells
{
    // The moving mass of each spell: hundreds of small streaks and motes with their own
    // velocity, gravity, drag, turbulence and velocity-stretched tails.
    internal sealed partial class ClassicVfx
    {
        // A firework shell: streaks thrown in every direction, slowing and falling.
        void Spray(Vector3 p,int n,float speed,float life,Color32 hot,Color32 cool,float at,float gravity,float drag=2.2f,float width=.07f,float lift=.15f,float turb=0)
        {
            for(int i=0;i<n;i++){
                float a=Rand()*6.2832f,depth=Mathf.Sqrt(Rand());
                var dir=(R*Mathf.Cos(a)+U*(Mathf.Sin(a)+lift))*depth;
                var q=New(Sprite.Streak,p+dir*.12f,width*Rand(3f,5.5f),width*1.4f,life*Rand(.45f,1.1f),hot,Clear(cool));
                q.age=-at-Rand(0,.03f);q.face=Face.Velocity;q.vel=dir*(speed*Rand(.35f,1f));q.gravity=gravity;q.drag=drag;
                q.trail=.075f;q.heat=1;q.turb=turb;q.flicker=.35f;q.layer=2;q.bright=1.5f;Add(q);
            }
        }
        // Sparks that skim outwards along the floor.
        void Skim(Vector3 p,int n,float speed,float life,Color32 hot,Color32 cool,float at)
        {
            for(int i=0;i<n;i++){
                var dir=Flat(Rand()*6.2832f);
                var q=New(Sprite.Streak,p+dir*.2f+Vector3.up*.12f,.26f,.1f,life*Rand(.5f,1.1f),hot,Clear(cool));
                q.age=-at-Rand(0,.04f);q.face=Face.Velocity;q.vel=dir*(speed*Rand(.4f,1f))+U*Rand(0,.8f);q.drag=3.2f;q.gravity=1.5f;
                q.trail=.06f;q.heat=1;q.flicker=.3f;q.layer=2;q.bright=1.3f;Add(q);
            }
        }
        // Tiny twinkling lights that drift on the air.
        void Motes(Vector3 p,int n,float radius,float size,float life,Color32 hot,Color32 cool,float at,float spread,Vector3 drift,float turb)
        {
            for(int i=0;i<n;i++){
                var q=New(Sprite.Glow,p+Disc(radius),size*Rand(1.6f,3.2f),size*.5f,life*Rand(.6f,1.2f),hot,Clear(cool));
                q.age=-at-Rand(0,spread);q.vel=drift*Rand(.4f,1.1f)+Disc(.5f);q.drag=.8f;q.turb=turb;q.flicker=.8f;
                q.heat=1;q.soft=1;q.fadeIn=.05f;q.layer=2;q.bright=1.5f;Add(q);
            }
        }
        // Energy drawn out of the air: streaks spiral into a point and vanish as they arrive.
        void Gather(Vector3 p,int n,float radius,float duration,Color32 c,float at)
        {
            var eye=p+U*.35f;
            for(int i=0;i<n;i++){
                float life=duration*Rand(.45f,.9f);
                var q=New(Sprite.Streak,eye+Disc(radius*Rand(.6f,1.15f)),.3f,.16f,life,Clear(c),c);
                q.age=-at-Rand(0,duration-life);q.face=Face.Velocity;q.center=eye;q.pull=9f/(life*life);q.swirl=5f/life;q.drag=2.5f/life;
                q.trail=.07f;q.heat=.9f;q.flicker=.3f;q.layer=2;q.bright=1.3f;Add(q);
            }
        }
        // Lights that circle a point for a while.
        void Orbit(Vector3 centre,int n,float radius,float life,Color32 c,float at)
        {
            for(int i=0;i<n;i++){
                float a=Rand()*6.2832f,r=radius*Rand(.8f,1.15f);
                var offset=R*(Mathf.Cos(a)*r)+U*(Mathf.Sin(a)*r);
                var q=New(Sprite.Streak,centre+offset,.3f,.14f,life*Rand(.6f,1f),c,Clear(c));
                q.age=-at-Rand(0,.25f);q.face=Face.Velocity;q.center=centre;q.vel=Vector3.Cross(lens.transform.forward,offset).normalized*(-4.2f);
                q.pull=17.6f/(r*r)*r;q.trail=.09f;q.heat=1;q.flicker=.3f;q.fadeIn=.1f;q.layer=2;q.bright=1.3f;Add(q);
            }
        }
        // Heavy fragments tumbling out of a blast.
        void Debris(Vector3 p,int n,float speed,Color32 body,float at,float size)
        {
            for(int i=0;i<n;i++){
                var q=New(Sprite.Shard,p,size*Rand(.6f,1.3f),size*.7f,Rand(.6f,1f),body,body);
                q.age=-at;q.vel=Fan(.5f)*(speed*Rand(.4f,1f));q.gravity=16;q.drag=.6f;q.spin=Rand(-900,900);q.stretch=1.6f;
                q.add=0;q.heat=.2f;q.soft=.06f;q.hold=.8f;q.c1=Clear(body);q.layer=2;Add(q);
            }
        }

        Vector3 Lob(Vector3 a,Vector3 b,float height,float t)=>Vector3.Lerp(a,b,t)+U*(height*4*t*(1-t));

        // Layered over the shapes of each spell in ClassicVfx.Spells.cs.
        void Swarm(int id,Vector3 from,Vector3 to,float s,float delay,float travel,bool primary)
        {
            float T=delay+travel;
            // The swarm follows the one-tile scale of the geometry.
            if(id!=12 && id!=19)s*=.62f;
            var hit=to+U*(.45f*s);
            switch(id){
                case 0:
                    for(int i=0;i<14;i++){
                        float t=i/14f;var p=Lob(from+U*.35f,to+U*.35f,.8f,t);
                        Spray(p,6,2.6f,.38f,FireHot,FireDeep,delay+t*travel,5,2.5f,.055f);
                        Motes(p,2,.15f,.12f,.5f,FireHot,FireDeep,delay+t*travel,0,U*.6f,3);
                    }
                    Spray(hit,120,10f*s,.62f,FireHot,FireDeep,T,10);
                    Spray(hit,60,4.2f*s,1.0f,FireMid,FireDeep,T+.03f,3.5f,1.4f,.06f,.5f,3);
                    Skim(to,46,8f*s,.5f,FireHot,FireDeep,T);
                    Motes(hit,60,1.0f*s,.13f,1.3f,FireHot,FireDeep,T+.08f,.5f,U*1.5f,5);
                    break;
                case 2:
                    Gather(to,80,3.4f*s,travel*.85f,C(255,150,60,230),delay);
                    var sky=to+U*(8.5f*s)-R*(3.2f*s);
                    for(int i=0;i<24;i++){
                        float t=i/24f;var p=Vector3.Lerp(sky,to+U*.4f,t*t);
                        Spray(p,9,3.4f,.45f,FireHot,FireDeep,delay+t*travel,4,2.2f,.065f);
                    }
                    Spray(hit,240,15f*s,.75f,FireHot,FireDeep,T,11);
                    Spray(hit,110,5.5f*s,1.3f,FireMid,FireDeep,T+.04f,3.5f,1.2f,.07f,.6f,3);
                    Skim(to,90,12f*s,.6f,FireHot,FireDeep,T);
                    Motes(hit,110,1.9f*s,.15f,1.7f,FireHot,FireDeep,T+.1f,.8f,U*1.8f,6);
                    Debris(hit,26,9f*s,C(74,52,48),T,.2f*s);
                    break;
                case 12:
                    Gather(to,50,1.7f*s,Mathf.Max(.15f,travel*.9f),C(170,225,255,230),delay);
                    Spray(hit,70,5.5f*s,.5f,IceWhite,IceMid,T,12,2.4f,.055f);
                    Skim(to,34,4.5f*s,.45f,IceWhite,IceMid,T);
                    Motes(hit+U*.4f,50,.8f*s,.09f,1.3f,IceWhite,IceMid,T+.05f,.6f,-U*.5f,4);
                    break;
                case 19:
                    if(primary)
                        for(int i=0;i<5;i++)
                            Motes(to+R*Rand(-2.5f,3.5f)+U*Rand(.5f,5f),44,2.6f,.11f,1.3f,IceWhite,IceMid,delay+i*.08f,.6f,-U*3.2f-R*2.4f,9);
                    Spray(hit,46,7f*s,.5f,IceWhite,IceMid,T,12,2.4f,.06f);
                    Skim(to,20,5f*s,.4f,IceWhite,IceMid,T);
                    break;
                case 25:
                    for(int i=0;i<8;i++)
                        Spray(Vector3.Lerp(from,to,(i+.5f)/8)+U*.45f,5,3.2f,.3f,BoltWhite,BoltDeep,T-.03f,5,3,.05f,0,6);
                    Spray(hit,60,9f*s,.4f,BoltWhite,BoltDeep,T,6,3,.055f,.1f,5);
                    Motes(hit,24,.8f*s,.11f,.6f,BoltWhite,BoltDeep,T,.2f,U*.5f,9);
                    break;
                case 26:
                    Gather(to,60,2.8f*s,Mathf.Max(.15f,travel*.9f),C(200,170,255,230),delay);
                    Spray(hit,170,13f*s,.5f,BoltWhite,BoltDeep,T,6,3,.06f,.1f,6);
                    Skim(to,80,11f*s,.5f,BoltWhite,BoltMid,T);
                    Motes(hit,60,1.5f*s,.12f,.9f,BoltWhite,BoltDeep,T+.05f,.4f,U*.8f,10);
                    break;
                case 33:
                    for(int i=0;i<6;i++)
                        Spray(Vector3.Lerp(from,to,i/6f)+U*.1f,7,3f,.4f,C(196,170,110),C(120,100,70),delay+travel*i/6f,8,2.5f,.06f,.6f);
                    Spray(hit,90,8.5f*s,.6f,LeafLight,LeafDeep,T,10,2.3f,.065f);
                    Skim(to,40,7f*s,.5f,LeafLight,LeafMid,T);
                    for(int i=0;i<46;i++){
                        var q=New(Sprite.Leaf,hit+Disc(.9f*s),.2f*s,.12f*s,Rand(.7f,1.3f),i%3==0?LeafLight:LeafMid,Clear(LeafDeep));
                        q.age=-T-Rand(0,.12f);q.vel=Fan(.3f)*Rand(1.5f,4f)*s;q.center=hit+U*.6f;q.swirl=9;q.pull=3;q.gravity=2.5f;q.drag=1.2f;
                        q.spin=Rand(-700,700);q.add=.05f;q.heat=.2f;q.soft=.06f;q.hold=.6f;q.turb=3;q.layer=2;Add(q);
                    }
                    Motes(hit,60,1.2f*s,.1f,1.4f,C(232,255,150),LeafMid,T+.1f,.6f,U*.9f,5);
                    break;
                case 36:
                    for(int i=0;i<16;i++){
                        float t=i/16f;
                        Spray(Lob(from+U*.35f,to+U*.3f,1.1f,t),4,1.8f,.4f,Toxic,ToxicMid,delay+t*travel,9,1.5f,.06f);
                    }
                    Spray(hit,110,7.5f*s,.6f,Toxic,ToxicMid,T,13,1.6f,.07f,.35f);
                    Skim(to,40,6f*s,.5f,Toxic,Violet,T);
                    Motes(hit,130,1.4f*s,.11f,1.8f,Toxic,Violet,T+.1f,1.1f,U*.7f,5);
                    for(int i=0;i<26;i++){
                        var q=New(Sprite.Ring,hit+Disc(1.0f*s),.08f*s,Rand(.16f,.34f)*s,Rand(.35f,.6f),Toxic,Clear(Toxic));
                        q.age=-T-Rand(.1f,1.3f);q.vel=U*Rand(.6f,1.6f);q.turb=3;q.soft=.4f;q.heat=.6f;q.layer=2;Add(q);
                    }
                    break;
                case 42:
                    Gather(to,90,3.2f*s,Mathf.Max(.15f,travel*.9f),C(255,226,140,230),delay);
                    for(int i=0;i<170;i++){
                        var q=New(Sprite.Streak,to+R*Rand(-.8f,.8f)*s+U*Rand(0,6f),.28f,.12f,Rand(.3f,.6f),HolyWhite,Clear(Gold));
                        q.age=-T-Rand(0,.5f);q.face=Face.Velocity;q.vel=U*Rand(5,12);q.trail=.08f;q.heat=1;q.flicker=.4f;q.fadeIn=.05f;q.layer=2;q.bright=1.4f;Add(q);
                    }
                    Spray(hit,110,10f*s,.6f,HolyWhite,GoldDeep,T,5,2.4f,.065f);
                    Skim(to,80,10f*s,.55f,HolyWhite,Gold,T);
                    Motes(hit,80,1.6f*s,.12f,1.5f,HolyWhite,Gold,T+.1f,.7f,U*1.4f,4);
                    break;
                case 47:
                    var guard=from+U*2.1f;
                    Orbit(guard,70,1.25f*s,1.0f,HolyWhite,delay);
                    Motes(guard,60,1.4f*s,.11f,1.2f,HolyWhite,Gold,delay,.6f,U*1.2f,4);
                    Skim(from+U*1.5f,50,7f*s,.5f,HolyWhite,Gold,delay);
                    float fly=Mathf.Min(.16f,travel);
                    for(int i=0;i<10;i++)
                        Spray(Vector3.Lerp(guard,hit,i/10f),5,2.4f,.35f,HolyWhite,Gold,T-fly+fly*i/10f,3,2.5f,.055f);
                    Spray(hit,70,8.5f*s,.5f,HolyWhite,GoldDeep,T,6,2.4f,.06f);
                    break;
                default:
                    Orbit(to+U*.75f,70,1.5f*s,1.0f,HolyWhite,delay);
                    Motes(to+U*.75f,60,1.4f*s,.11f,1.2f,HolyWhite,Gold,delay,.6f,U*1.2f,4);
                    break;
            }
        }
    }
}
