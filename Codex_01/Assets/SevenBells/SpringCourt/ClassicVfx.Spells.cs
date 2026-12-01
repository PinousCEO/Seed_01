using UnityEngine;

namespace SevenBells
{
    // Ten familiar spells, two per element. Each one is scheduled once at cast time:
    // a telegraph, the strike on the frame the battle resolves the hit, and a short aftermath.
    internal sealed partial class ClassicVfx
    {
        // id = element*10 + form, in RaidCodex.SpellNames order.
        internal static bool Handles(int element,int form)
        {
            if(form<0 || form>9)return element==4 && form==10;
            switch(element*10+form){
                case 0:case 2:case 12:case 19:case 25:case 26:case 33:case 36:case 42:case 47:return true;
                default:return false;
            }
        }

        static Color32 C(int r,int g,int b,int a=255)=>new Color32((byte)r,(byte)g,(byte)b,(byte)a);
        static Color32 Clear(Color32 c){c.a=0;return c;}
        Vector3 Disc(float radius){float a=Rand()*6.2832f,r=Mathf.Sqrt(Rand())*radius;return R*(Mathf.Cos(a)*r)+U*(Mathf.Sin(a)*r);}
        Vector3 Fan(float lift){float a=Rand()*6.2832f;return (R*Mathf.Cos(a)+U*(Mathf.Abs(Mathf.Sin(a))*.7f+lift)).normalized;}
        static Vector3 Flat(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));

        void Glow(Vector3 p,float s0,float s1,float life,Color32 c,float at,float heat=.7f,int layer=2)
        {
            var q=New(Sprite.Glow,p,s0,s1,life,c,Clear(c));q.age=-at;q.heat=heat;q.layer=layer;q.soft=1;Add(q);
        }
        void Ring(Vector3 p,float s0,float s1,float life,Color32 c,float at)
        {
            var q=New(Sprite.Ring,p+Vector3.up*.1f,s0,s1,life,c,Clear(c));q.age=-at;q.face=Face.Ground;q.layer=0;q.soft=.5f;q.heat=.6f;
            q.erode1=.35f;Add(q);
        }
        void Decal(Sprite sprite,Vector3 p,float size,float life,Color32 c,float at,float add,float erode=0,float spin=0)
        {
            var q=New(sprite,p+Vector3.up*.09f,size*.85f,size,life,c,Clear(c));q.age=-at;q.face=Face.Ground;q.layer=0;q.add=add;
            q.grow=.12f;q.hold=.55f;q.soft=.4f;q.erode0=q.erode1=erode;q.spin=spin;q.heat=add>.5f?.2f:0;Add(q);
        }
        void Sparks(Vector3 p,int n,float speed,float life,Color32 c,float at,float gravity=9,float width=.3f)
        {
            for(int i=0;i<n;i++){
                var q=New(Sprite.Streak,p,width,width*.3f,life*Rand(.6f,1.1f),c,Clear(c));
                q.age=-at;q.face=Face.Velocity;q.vel=Fan(.15f)*(speed*Rand(.45f,1.1f));q.gravity=gravity;q.drag=1.6f;
                q.stretch=5;q.heat=.9f;q.layer=2;Add(q);
            }
        }
        void Smoke(Vector3 p,int n,float radius,float s0,float s1,float life,Color32 c0,Color32 c1,float at,float rise,float add=0)
        {
            for(int i=0;i<n;i++){
                var q=New(Sprite.Smoke,p+Disc(radius),s0*Rand(.8f,1.2f),s1*Rand(.8f,1.2f),life*Rand(.75f,1.15f),c0,c1);
                q.age=-at-i*.012f;q.vel=Disc(.5f)+U*rise;q.drag=1.2f;q.spin=Rand(-35,35);q.add=add;q.soft=.22f;
                q.erode1=.7f;q.fadeIn=.06f;q.layer=1;q.flow=.7f;Add(q);
            }
        }
        // The shared top layer of a hit: turning light rays, a lens streak, a pressure ring
        // that refracts the field, a wash of coloured light and a kick of the view.
        void Burst(Vector3 p,float e,float at,Color32 hot,Color32 mid,float power)
        {
            var c=p+U*(.45f*e);
            for(int k=0;k<2;k++){
                var q=New(Sprite.Rays,c,1.0f*e,(2.6f-.8f*k)*e,.22f+.06f*k,hot,Clear(mid));q.c0.a=130;q.soft=.2f;
                q.age=-at;q.spin=k==0?80:-120;q.heat=1;q.layer=2;q.soft=.6f;q.erode1=.45f;q.flow=.2f;q.grow=.5f;Add(q);
            }
            var streak=New(Sprite.Flare,c,6f*e,2.5f*e,.16f,hot,Clear(mid));
            streak.age=-at;streak.rot=0;streak.heat=1;streak.layer=2;streak.soft=1;streak.bright=1.3f;Add(streak);
            var ring=New(Sprite.Shock,c,.8f*e,5.4f*e,.32f,mid,Clear(mid));
            ring.age=-at;ring.heat=.8f;ring.soft=.6f;ring.erode1=.55f;ring.flow=.35f;ring.layer=2;ring.c0.a=210;Add(ring);
            var wash=mid;wash.a=(byte)(18+20*power);
            Glow(c,5f*e,9f*e,.3f,wash,at,.15f,1);
            Warp(c,1.0f*e,(5.5f+2.5f*power)*e,.4f,power,hot,at);
            if(power>.45f)Shake(at,.24f*power*power);
        }
        void Embers(Vector3 p,int n,float radius,Color32 hot,Color32 cool,float at,float spread,float rise)
        {
            for(int i=0;i<n;i++){
                var q=New(Sprite.Glow,p+Disc(radius),Rand(.1f,.2f),.03f,Rand(.8f,1.5f),hot,Clear(cool));
                q.age=-at-Rand(0,spread);q.vel=U*Rand(.5f,1f)*rise+R*Rand(-.7f,.7f);q.drag=.6f;q.heat=1;q.soft=1;q.layer=2;q.bright=1.4f;Add(q);
            }
        }
        // Tongues of fire that keep licking upwards after the blast.
        void Afterburn(Vector3 p,int n,float radius,float e,float at,float life,Color32 hot,Color32 deep)
        {
            for(int i=0;i<n;i++){
                var foot=p+R*Rand(-radius,radius)+U*Rand(-.15f,.2f);
                var q=New(i%2==0?Sprite.FlameA:Sprite.FlameB,foot,Rand(.5f,.8f)*e,Rand(.25f,.4f)*e,life*Rand(.7f,1.1f),hot,Clear(deep));
                q.age=-at-Rand(0,.15f);q.face=Face.Upright;q.axis=U;q.stretch=Rand(1.5f,2.2f);q.add=.45f;q.heat=.9f;q.soft=.1f;
                q.erode0=.12f;q.erode1=.8f;q.hold=.45f;q.flow=1.2f;q.fadeIn=.08f;q.flip=i%2==0;Add(q);
            }
        }
        // A cartoon fireball: hard-edged flame cards that erode from yellow into red, over dark smoke.
        void Explosion(Vector3 p,float e,float at,Color32 hot,Color32 mid,Color32 deep,int sparks)
        {
            var c=p+U*(.45f*e);
            Smoke(c,4,.3f*e,.8f*e,1.9f*e,.95f,C(58,44,46,215),C(44,38,42,0),at+.07f,.8f);
            for(int i=0;i<34;i++){
                var q=New(i%2==0?Sprite.FlameA:Sprite.FlameB,c+Disc(.5f*e),.35f*e,Rand(.6f,1.05f)*e,Rand(.3f,.6f),i<12?hot:mid,Clear(deep));
                q.age=-at-i*.004f;q.vel=Disc(3.4f*e)+U*(1.0f*e);q.drag=3.4f;q.turb=4;q.spin=Rand(-60,60);
                q.add=.3f;q.heat=i<12?1:.55f;q.soft=.07f;q.erode0=.1f;q.erode1=1.2f;q.grow=.35f;q.hold=.1f;q.flow=.9f;q.bright=1.15f;Add(q);
            }
            Glow(c,.6f*e,2.4f*e,.1f,hot,at,1);
            Ring(p,.6f*e,3.5f*e,.34f,mid,at);
            Sparks(c,sparks,6.5f*e,.55f,hot,at);
            Sparks(c,sparks/2,10f*e,.3f,C(255,255,255),at,3,.22f);
            Burst(p,e,at,hot,mid,Mathf.Clamp01(.35f*e));
            Embers(c,(int)(10*e),.9f*e,hot,deep,at+.1f,.4f,1.6f);
            Afterburn(p,(int)(4*e),.6f*e,e,at+.12f,.8f,mid,deep);
        }

        internal void Play(int element,int form,Vector3 from,Vector3 to,float size,float delay,float travel,bool primary)
        {
            needsTick=true;
            DrawCast(element*10+form, from, to, size, delay, travel, primary);
        }

        static readonly Color32 FireHot=C(255,232,150),FireMid=C(255,138,36),FireDeep=C(196,38,22);
        void Fireball(Vector3 from,Vector3 to,float s,float delay,float travel)
        {
            var a=from+U*.35f;var b=to+U*.35f;
            int steps=Mathf.Max(4,Mathf.CeilToInt(travel*60));
            for(int i=0;i<steps;i++){
                float t=i/(float)steps,at=delay+t*travel;
                var p=Vector3.Lerp(a,b,t)+U*(3.2f*t*(1-t));
                var head=New(Sprite.Glow,p,.95f*s,.8f*s,.035f,FireHot,FireMid);head.age=-at;head.heat=1;head.layer=2;head.soft=1;Add(head);
                var body=New(i%2==0?Sprite.FlameA:Sprite.FlameB,p,.85f*s,.2f*s,.26f,FireMid,FireDeep);
                body.age=-at;body.add=.6f;body.heat=.8f;body.soft=.12f;body.erode0=.1f;body.erode1=.95f;body.flow=1;body.vel=(a-b).normalized*1.2f+Disc(.4f);Add(body);
            }
            float T=delay+travel;
            Explosion(to,1.05f*s,T,FireHot,FireMid,FireDeep,12);
            Decal(Sprite.Crack,to,2.0f*s,1.3f,C(34,20,16,190),T,0);
        }

        void Meteor(Vector3 to,float s,float delay,float travel)
        {
            float T=delay+travel;
            // Telegraph: a closing target ring on the ground.
            var warn=New(Sprite.Ring,to+Vector3.up*.04f,3.6f*s,1.5f*s,travel,C(255,92,40,0),C(255,120,50,255));
            warn.age=-delay;warn.face=Face.Ground;warn.layer=0;warn.soft=.5f;warn.grow=1;Add(warn);
            var sky=to+U*(8.5f*s)-R*(3.2f*s);
            int steps=Mathf.CeilToInt(travel*60);
            for(int i=0;i<steps;i++){
                float t=i/(float)steps,at=delay+t*travel;
                var p=Vector3.Lerp(sky,to+U*.4f,t*t);
                var rock=New(Sprite.FlameA,p,1.9f*s,1.8f*s,.035f,C(255,170,60),FireDeep);rock.age=-at;rock.add=.35f;rock.heat=.9f;rock.soft=.1f;rock.erode0=.15f;rock.erode1=.15f;rock.rot=i*31;Add(rock);
                var head=New(Sprite.Glow,p,2.3f*s,2.1f*s,.035f,FireHot,FireMid);head.age=-at;head.heat=1;head.soft=1;head.layer=2;Add(head);
                var tail=New(i%2==0?Sprite.FlameB:Sprite.FlameA,p+Disc(.15f),1.25f*s,.3f*s,.34f,FireMid,FireDeep);
                tail.age=-at;tail.add=.6f;tail.heat=.7f;tail.soft=.12f;tail.erode0=.1f;tail.erode1=.96f;tail.flow=1;tail.vel=Disc(.5f);Add(tail);
                if(i%3==0)Smoke(p,1,.1f,.7f*s,1.5f*s,.7f,C(60,46,48,170),C(46,40,44,0),at+.05f,.3f);
            }
            Explosion(to,1.75f*s,T,FireHot,FireMid,FireDeep,22);
            var pillar=New(Sprite.Beam,to,2.6f*s,1.5f*s,.26f,C(255,190,80),C(230,60,20,0));
            pillar.age=-T;pillar.face=Face.Upright;pillar.axis=U;pillar.length=3.4f*s;pillar.heat=1;pillar.soft=.45f;pillar.erode1=.4f;pillar.layer=2;pillar.flow=.8f;Add(pillar);
            Afterburn(to,7,1.3f*s,1.5f*s,T+.2f,1.3f,FireMid,FireDeep);Embers(to,18,1.6f*s,FireHot,FireDeep,T+.2f,.9f,1.8f);Shake(T,.26f);
            Ring(to,1.2f*s,5.6f*s,.5f,FireMid,T+.07f);
            Decal(Sprite.Crack,to,3.6f*s,2.2f,C(30,18,14,215),T,0);
            Decal(Sprite.Crack,to,3.6f*s,1.1f,C(255,120,30,255),T,1,.6f);
            for(int i=0;i<10;i++){
                var e=New(Sprite.Glow,to+Disc(1.1f*s),.16f*s,.04f,Rand(.8f,1.3f),FireHot,Clear(FireDeep));
                e.age=-T-Rand(0,.3f);e.vel=U*Rand(.8f,1.9f)+R*Rand(-.4f,.4f);e.heat=1;e.soft=1;Add(e);
            }
        }

        static readonly Color32 IceWhite=C(236,250,255),IceMid=C(96,186,255),IceDeep=C(54,132,236);
        void Shard(Vector3 foot,Vector3 axis,float width,float height,float at,float life)
        {
            var q=New(Sprite.Shard,foot,width*.25f,width,life,IceMid,C(110,180,255,0));
            q.age=-at;q.face=Face.Upright;q.axis=axis;q.stretch=height/width;q.grow=.11f;q.hold=.78f;q.add=.08f;q.heat=.45f;
            q.soft=.05f;q.erode1=.8f;q.layer=1;Add(q);
        }
        void FrostBurst(Vector3 p,float e,float at,int chips)
        {
            Glow(p+U*.3f,.5f*e,1.8f*e,.1f,IceWhite,at,1);
            Ring(p,.5f*e,3.0f*e,.34f,IceMid,at);
            for(int i=0;i<chips;i++){
                var q=New(Sprite.Shard,p+U*.4f,.16f*e,.1f*e,Rand(.4f,.65f),IceWhite,Clear(IceMid));
                q.age=-at;q.face=Face.Velocity;q.vel=Fan(.3f)*Rand(2.5f,5.5f)*e;q.gravity=10;q.drag=1;q.stretch=2.4f;q.heat=.6f;q.add=.3f;q.soft=.06f;q.layer=2;Add(q);
            }
            Smoke(p+U*.15f,4,.5f*e,.9f*e,1.9f*e,.9f,C(214,238,255,120),C(190,225,255,0),at,.25f,.25f);
            Burst(p,e*.6f,at,IceMid,IceDeep,Mathf.Clamp01(.45f*e));
        }
        void IceSpikes(Vector3 to,float s,float T)
        {
            const float life=1.25f;
            // Rime races over the floor ahead of the eruption.
            Frost(to,2.9f*s,Mathf.Max(0,T-.22f),2.3f,.55f);
            CrystalCluster(to,s,T,life);
            // A thin pressure ring and chips only: the crystals themselves carry the hit.
            Ring(to,.4f*s,2.6f*s,.3f,IceMid,T);Warp(to+U*.4f,.5f*s,3.4f*s,.32f,.45f,IceWhite,T);
            Glow(to+U*.3f,.4f*s,1.3f*s,.07f,IceWhite,T,1);
            // Cold air rolls out low and wide from the base.
            for(int i=0;i<16;i++){
                float side=i%2==0?1:-1;
                var q=New(Sprite.Smoke,to+R*(side*Rand(.1f,.4f))+U*Rand(-.1f,.25f),.5f*s,Rand(1.0f,1.5f)*s,Rand(1.0f,1.6f),C(226,244,255,60),C(200,232,255,0));
                q.age=-T-Rand(0,.18f);q.vel=R*(side*Rand(.8f,2.0f))+U*Rand(-.1f,.3f);q.drag=2.2f;q.spin=Rand(-25,25);q.add=.25f;q.soft=.4f;
                q.erode1=.6f;q.fadeIn=.08f;q.flow=.9f;q.layer=1;Add(q);
            }
            // Light catches the tips as they lock into place.
            float[] gx={0f,-.31f,.33f,-.52f,.55f},gy={1.5f,1.0f,.93f,.65f,.6f};
            for(int i=0;i<5;i++){
                var glint=New(Sprite.Star,to+(R*gx[i]+U*gy[i])*s,(i==0?1.1f:.7f)*s,.15f*s,.55f,IceWhite,Clear(IceMid));
                glint.age=-T-.13f-.04f*i;glint.rot=0;glint.spin=150;glint.heat=1;glint.layer=2;glint.bright=1.4f;Add(glint);
            }
            Embers(to+U*.5f,12,.8f*s,IceWhite,IceMid,T+.05f,.7f,.9f);
            // The cluster bursts apart: one last flash and a ring as the fragments fly.
            float end=T+life-.2f;
            Glow(to+U*.6f*s,.8f*s,2.4f*s,.16f,IceWhite,end,1);
            Ring(to,.5f*s,2.8f*s,.36f,IceMid,end);
            Warp(to+U*.5f,.6f*s,3.6f*s,.35f,.45f,IceWhite,end);
            Skim(to,36,5.5f*s,.45f,IceWhite,IceMid,end);
            Motes(to+U*.6f,40,.9f*s,.09f,1.1f,IceWhite,IceMid,end,.2f,-U*.7f,5);
        }

        void Blizzard(Vector3 to,float s,float delay,float T,bool primary)
        {
            if(primary){
                var wind=(-U*5.5f-R*3.4f);
                {var veil=New(Sprite.Glow,to+U*1.5f,9f*s,11f*s,1.7f,C(120,190,255,0),C(120,190,255,0));veil.c0.a=70;veil.age=-delay;veil.fadeIn=.25f;veil.hold=.5f;veil.soft=1;veil.add=.6f;veil.layer=1;Add(veil);}
                for(int i=0;i<64;i++){
                    var start=to+R*Rand(-3.2f,6.2f)+U*Rand(.5f,7.5f);
                    var q=New(Sprite.Snow,start,Rand(.3f,.6f)*s,.2f*s,Rand(.7f,1.2f),IceWhite,Clear(IceMid));
                    q.age=-delay-Rand(0,.75f);q.vel=wind*Rand(.7f,1.2f);q.spin=Rand(-240,240);q.heat=.8f;q.fadeIn=.08f;q.layer=2;Add(q);
                }
                for(int i=0;i<26;i++){
                    var start=to+R*Rand(-2.5f,7f)+U*Rand(0,7.5f);
                    var q=New(Sprite.Streak,start,.26f*s,.2f*s,Rand(.3f,.45f),C(214,238,255,130),C(200,230,255,0));
                    q.age=-delay-Rand(0,.85f);q.face=Face.Velocity;q.vel=wind*2.1f;q.length=3.4f*s;q.fadeIn=.08f;q.layer=2;Add(q);
                }
                for(int i=0;i<9;i++){
                    var q=New(Sprite.Smoke,to+R*Rand(-3.5f,3.5f)+U*Rand(-.5f,3.5f),2.4f*s,3.6f*s,Rand(1.2f,1.6f),C(225,242,255,42),C(210,235,255,0));
                    q.age=-delay-Rand(0,.3f);q.vel=-R*Rand(.6f,1.4f);q.add=.2f;q.soft=.5f;q.fadeIn=.3f;q.hold=.4f;q.layer=1;Add(q);
                }
            }
            // Three icicles drive into each target; the first lands with the hit.
            for(int j=0;j<3;j++){
                float land=T+j*.075f,fall=.2f;
                var foot=to+R*((j-1)*.3f*s)+U*(j==0?0:.12f);
                var start=foot+U*5.2f+R*3.1f;
                var q=New(Sprite.Shard,start,.5f*s,.5f*s,fall,IceWhite,IceMid);
                q.age=-(land-fall);q.face=Face.Velocity;q.vel=(foot+U*.3f-start)/fall;q.length=1.5f*s;q.add=.15f;q.heat=.8f;q.soft=.05f;q.layer=2;Add(q);
                var streak=New(Sprite.Streak,start,.3f*s,.2f*s,fall,C(190,230,255,150),C(190,230,255,90));
                streak.age=-(land-fall);streak.face=Face.Velocity;streak.vel=q.vel;streak.length=3.0f*s;streak.layer=1;Add(streak);
                Erupt(foot,(U+R*((j-1)*.4f)).normalized,.42f*s,(j==0?1.35f:.95f)*s,land,.85f,j!=1);
            }
            FrostBurst(to,.85f*s,T,7);
        }

        static readonly Color32 BoltWhite=C(244,238,255),BoltMid=C(176,140,255),BoltDeep=C(108,70,236);
        void Bolt(Vector3 a,Vector3 b,float width,float at,float life,bool flip,Sprite sprite,Color32 c,float bright=1)
        {
            var q=New(sprite,a,width,width*.8f,life,c,BoltDeep);
            q.age=-at;q.face=Face.Upright;q.axis=b-a;q.length=(b-a).magnitude;q.flip=flip;q.heat=1;q.soft=.3f;
            q.erode0=.02f;q.erode1=.5f;q.bright=bright;q.layer=2;q.flow=.35f;Add(q);
            var halo=q;halo.size0*=2.3f;halo.size1*=2.3f;halo.c0=BoltDeep;halo.c0.a=120;halo.c1=Clear(BoltDeep);halo.heat=0;halo.soft=.9f;halo.erode0=0;halo.layer=1;Add(halo);
        }
        void GroundArcs(Vector3 p,float e,float at,int n)
        {
            for(int i=0;i<n;i++){
                var q=New(i%2==0?Sprite.BoltA:Sprite.BoltB,p+Flat(Rand()*6.28f)*(Rand(.2f,.7f)*e)+Vector3.up*.05f,1.5f*e,1.7f*e,.11f,BoltWhite,BoltMid);
                q.age=-at-i*.055f;q.face=Face.Ground;q.heat=1;q.soft=.3f;q.erode0=.25f;q.erode1=.6f;q.layer=0;Add(q);
            }
        }
        void Thunderbolt(Vector3 to,float s,float delay,float T)
        {
            var sky=to+U*(9f*s)+R*(.6f*s);
            Glow(sky,2.5f*s,4.5f*s,T-delay+.2f,C(150,110,255,150),delay,.4f);
            Bolt(to,sky,.9f*s,T-.075f,.05f,true,Sprite.BoltB,C(190,160,255,150));
            Bolt(to,sky,3.3f*s,T,.17f,false,Sprite.BoltA,BoltWhite,1.25f);
            Bolt(to,sky,2.9f*s,T+.06f,.14f,true,Sprite.BoltB,BoltWhite);
            Bolt(to,sky,2.1f*s,T+.14f,.1f,true,Sprite.BoltA,BoltMid);
            Glow(to+U*.3f,.8f*s,4.2f*s,.17f,BoltWhite,T,1);
            Glow(to+U*2f,9f*s,10f*s,.1f,C(190,165,255,70),T,.2f,1);
            Ring(to,.6f*s,3.8f*s,.3f,BoltMid,T);
            Sparks(to+U*.3f,14,8f*s,.4f,BoltWhite,T,6);
            GroundArcs(to,s,T+.03f,9);
            Bolt(to+R*.5f,sky+R*2.4f,1.6f*s,T+.02f,.1f,false,Sprite.BoltB,BoltMid);
            Bolt(to-R*.4f,sky-R*2.8f,1.5f*s,T+.09f,.1f,true,Sprite.BoltA,BoltMid);
            Burst(to,1.25f*s,T,BoltWhite,BoltMid,.85f);
            Embers(to+U*.4f,14,1.0f*s,BoltWhite,BoltDeep,T+.05f,.35f,1.2f);
            Decal(Sprite.Crack,to,2.4f*s,1.3f,C(30,22,40,190),T,0);
            Decal(Sprite.Crack,to,2.4f*s,.7f,C(190,150,255,255),T,1,.6f);
        }
        void ChainLightning(Vector3 from,Vector3 to,float s,float delay,float T,bool primary)
        {
            var a=from+U*.45f;var b=to+U*.45f;
            float w=Mathf.Clamp((b-a).magnitude*.6f,1.5f,2.6f)*s;
            if(primary)Glow(a,.3f,1.5f*s,T-delay+.05f,C(176,140,255,200),delay,.8f);
            Bolt(a,b,w,T-.045f,.085f,false,Sprite.BoltA,BoltWhite,1.2f);
            Bolt(a,b,w*.9f,T+.03f,.085f,true,Sprite.BoltB,BoltWhite);
            Bolt(a,b,w*.7f,T+.1f,.1f,true,Sprite.BoltA,BoltMid);
            Glow(b,.5f*s,2.5f*s,.16f,BoltWhite,T,1);
            Ring(to,.4f*s,2.3f*s,.26f,BoltMid,T);
            Sparks(b,9,6f*s,.35f,BoltWhite,T,6);
            GroundArcs(to,.7f*s,T+.02f,3);
            Burst(to,.6f*s,T,BoltWhite,BoltMid,.4f);
        }

        static readonly Color32 LeafLight=C(196,236,110),LeafMid=C(74,160,62),LeafDeep=C(46,112,58);
        void Thorn(Vector3 foot,float tilt,float width,float height,float at,float life,bool flip)
        {
            var q=New(Sprite.Thorn,foot,width*.3f,width,life,C(92,150,58),C(70,120,50,0));
            q.age=-at;q.face=Face.Upright;q.axis=(U+R*tilt).normalized;q.stretch=height/width;q.grow=.13f;q.hold=.74f;q.add=0;q.heat=.15f;
            q.soft=.05f;q.erode1=.8f;q.flip=flip;q.layer=1;Add(q);
        }
        void ThornLine(Vector3 from,Vector3 to,float s,float delay,float travel)
        {
            float T=delay+travel;
            // Small thorns race along the ground towards the target.
            for(int i=0;i<4;i++){
                float t=(i+.5f)/4.6f;
                var p=Vector3.Lerp(from,to,t);
                Thorn(p,i%2==0?.3f:-.3f,.55f*s,(.8f+.12f*i)*s,delay+travel*t,.55f,i%2==0);
                Smoke(p,1,.1f,.4f*s,.9f*s,.5f,C(132,150,92,150),C(120,140,90,0),delay+travel*t,.3f);
            }
            float[] xs={-.42f,.44f,-.16f,.2f},ys={.2f,.16f,0f,-.06f},hs={1.5f,1.65f,2.15f,1.9f},tilt={-.45f,.42f,-.14f,.2f};
            for(int i=0;i<4;i++)
                Thorn(to+(R*xs[i]+U*ys[i])*s,tilt[i],(.95f+.08f*i)*s,hs[i]*s,T+.025f*i,1.0f,i%2==1);
            Glow(to+U*.3f,.5f*s,2.4f*s,.16f,LeafLight,T,.8f);
            Burst(to,.85f*s,T,LeafLight,LeafMid,.55f);
            for(int i=0;i<3;i++){var cut=New(Sprite.Slash,to+U*.7f,1.6f*s,3.4f*s,.26f,C(232,255,170),Clear(LeafMid));cut.age=-T-i*.04f;cut.rot=i*120+20;cut.spin=520;cut.heat=1;cut.soft=.3f;cut.erode1=.5f;cut.layer=2;Add(cut);}
            Embers(to+U*.4f,10,1.0f*s,LeafLight,LeafDeep,T+.05f,.5f,1.1f);
            Ring(to,.5f*s,3.0f*s,.34f,LeafMid,T);
            Smoke(to,4,.5f*s,.7f*s,1.6f*s,.7f,C(132,150,92,160),C(120,140,90,0),T,.4f);
            for(int i=0;i<12;i++){
                var q=New(Sprite.Leaf,to+U*.5f,.3f*s,.22f*s,Rand(.6f,1f),i%3==0?LeafLight:LeafMid,Clear(LeafDeep));
                q.age=-T;q.vel=Fan(.35f)*Rand(2.2f,4.6f)*s;q.gravity=6;q.drag=1.8f;q.spin=Rand(-500,500);q.add=.05f;q.heat=.2f;q.soft=.06f;q.hold=.6f;q.layer=2;Add(q);
            }
        }

        static readonly Color32 Toxic=C(170,236,70),ToxicMid=C(96,196,64),Violet=C(128,72,176);
        void PoisonCloud(Vector3 from,Vector3 to,float s,float delay,float travel)
        {
            float T=delay+travel;
            var a=from+U*.35f;var b=to+U*.3f;
            int steps=Mathf.Max(4,Mathf.CeilToInt(travel*60));
            for(int i=0;i<steps;i++){
                float t=i/(float)steps,at=delay+t*travel;
                var p=Vector3.Lerp(a,b,t)+U*(4.4f*t*(1-t));
                var head=New(Sprite.Glow,p,.75f*s,.65f*s,.035f,Toxic,ToxicMid);head.age=-at;head.heat=.8f;head.soft=1;head.layer=2;Add(head);
                var blob=New(Sprite.FlameB,p,.7f*s,.2f*s,.3f,ToxicMid,Violet);blob.age=-at;blob.flow=1;blob.add=.35f;blob.heat=.5f;blob.soft=.12f;blob.erode0=.1f;blob.erode1=.95f;Add(blob);
                if(i%2==1){var d=New(Sprite.Glow,p,.16f*s,.05f,.4f,Toxic,Clear(ToxicMid));d.age=-at;d.gravity=7;d.soft=1;d.heat=.6f;Add(d);}
            }
            Decal(Sprite.Glow,to,2.9f*s,1.9f,C(70,150,50,170),T,.15f);
            Glow(b,.5f*s,2.6f*s,.16f,Toxic,T,.9f);
            Ring(to,.5f*s,3.2f*s,.36f,ToxicMid,T);
            Burst(to,.8f*s,T,Toxic,ToxicMid,.45f);
            Embers(to+U*.4f,12,1.1f*s,Toxic,Violet,T+.2f,1.0f,.8f);
            for(int i=0;i<3;i++){var pulse=New(Sprite.Glow,to+U*.5f,1.2f*s,3.2f*s,.5f,C(150,235,80,110),C(128,72,176,0));pulse.age=-T-.25f-i*.33f;pulse.soft=1;pulse.heat=.3f;pulse.layer=2;Add(pulse);}
            for(int i=0;i<10;i++){
                var q=New(Sprite.Glow,b,.2f*s,.06f,Rand(.4f,.6f),Toxic,Clear(ToxicMid));
                q.age=-T;q.vel=Fan(.4f)*Rand(2f,4.5f)*s;q.gravity=11;q.heat=.7f;q.soft=1;q.layer=2;Add(q);
            }
            // The cloud lingers and turns from sickly green to violet.
            for(int i=0;i<11;i++){
                var q=New(Sprite.Smoke,to+U*.45f+Disc(.55f*s),.8f*s,Rand(1.6f,2.2f)*s,Rand(1.2f,1.7f),i%3==0?Toxic:ToxicMid,C(118,64,168,0));
                q.c0.a=205;q.age=-T-i*.03f;q.vel=Disc(.45f)+U*.3f;q.drag=.8f;q.spin=Rand(-45,45);q.add=.12f;q.soft=.14f;q.erode0=.05f;q.erode1=.75f;
                q.grow=.5f;q.hold=.3f;q.fadeIn=.05f;q.heat=.3f;q.layer=1;q.flow=1.1f;Add(q);
            }
            for(int i=0;i<9;i++){
                var q=New(Sprite.Ring,to+Disc(.8f*s)+U*.3f,.1f*s,.3f*s,.45f,Toxic,Clear(Toxic));
                q.age=-T-Rand(.1f,1.1f);q.vel=U*Rand(.6f,1.3f);q.soft=.4f;q.heat=.5f;q.layer=2;Add(q);
            }
        }

        static readonly Color32 HolyWhite=C(255,248,214),Gold=C(255,206,92),GoldDeep=C(236,150,40);
        void Sparkles(Vector3 p,int n,float radius,float at,float spread,float s)
        {
            for(int i=0;i<n;i++){
                var q=New(Sprite.Star,p+Disc(radius),Rand(.28f,.5f)*s,.05f,Rand(.6f,1.1f),HolyWhite,Clear(Gold));
                q.age=-at-Rand(0,spread);q.vel=U*Rand(1f,2.6f);q.drag=1;q.spin=120;q.heat=1;q.layer=2;Add(q);
            }
        }
        void HolyBeam(Vector3 to,float s,float delay,float T)
        {
            float lead=T-delay;
            var guide=New(Sprite.Beam,to,.22f*s,.3f*s,lead,C(255,236,170,0),C(255,236,170,200));
            guide.age=-delay;guide.face=Face.Upright;guide.axis=U;guide.length=10*s;guide.heat=1;guide.soft=.5f;guide.layer=2;Add(guide);
            var outer=New(Sprite.Beam,to,2.7f*s,.5f*s,.55f,Gold,C(255,170,50,0));
            outer.age=-T;outer.face=Face.Upright;outer.axis=U;outer.length=10*s;outer.heat=.7f;outer.soft=.5f;outer.hold=.25f;outer.erode1=.3f;outer.layer=1;outer.flow=.7f;Add(outer);
            var core=New(Sprite.Beam,to,1.5f*s,.2f*s,.48f,HolyWhite,C(255,230,150,0));
            core.age=-T;core.face=Face.Upright;core.axis=U;core.length=10*s;core.heat=1;core.soft=.4f;core.hold=.25f;core.bright=1.3f;core.layer=2;Add(core);
            Glow(to+U*.3f,1f*s,4.6f*s,.22f,HolyWhite,T,1);
            Ring(to,.6f*s,4.0f*s,.36f,Gold,T);
            Ring(to,.5f*s,3.0f*s,.4f,HolyWhite,T+.1f);
            var flare=New(Sprite.Star,to+U*.35f,3.4f*s,.6f*s,.42f,HolyWhite,Clear(Gold));flare.age=-T;flare.rot=0;flare.spin=80;flare.heat=1;flare.layer=2;Add(flare);
            Sparkles(to+U*.3f,22,1.1f*s,T,.6f,s);
            Burst(to,1.3f*s,T,HolyWhite,Gold,.75f);
            for(int i=0;i<3;i++){var halo=New(Sprite.Shock,to+U*(1.2f+1.3f*i)*s,2.6f*s,(1.4f-.3f*i)*s,.5f,HolyWhite,Clear(Gold));halo.age=-T-.05f*i;halo.rot=0;halo.stretch=.32f;halo.heat=1;halo.soft=.5f;halo.vel=U*2.5f;halo.layer=2;Add(halo);}
            for(int i=0;i<8;i++){
                var q=New(Sprite.Streak,to+R*Rand(-.8f,.8f)*s,.14f*s,.08f*s,Rand(.3f,.5f),HolyWhite,Clear(Gold));
                q.age=-T-Rand(0,.2f);q.face=Face.Velocity;q.vel=U*Rand(5,9);q.length=1.3f*s;q.heat=1;q.layer=2;Add(q);
            }
        }
        void Shield(Vector3 at,float s,float delay)
        {
            var c=at+U*.75f;
            var dome=New(Sprite.Ring,c,1.0f*s,3.0f*s,1.0f,HolyWhite,Clear(Gold));
            dome.age=-delay;dome.rot=0;dome.grow=.22f;dome.hold=.6f;dome.heat=.8f;dome.soft=.4f;dome.layer=2;Add(dome);
            var fill=New(Sprite.Glow,c,1.0f*s,3.3f*s,1.0f,C(255,220,130,120),C(255,200,90,0));
            fill.age=-delay;fill.grow=.22f;fill.hold=.5f;fill.heat=.3f;fill.soft=1;fill.layer=1;Add(fill);
            Ring(at,.8f*s,4.2f*s,.4f,Gold,delay);
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3+.5f;
                var q=New(Sprite.Star,c+(R*Mathf.Cos(a)+U*Mathf.Sin(a))*(1.45f*s),.7f*s,.1f,.8f,HolyWhite,Clear(Gold));
                q.age=-delay-.12f-i*.03f;q.rot=0;q.spin=90;q.heat=1;q.layer=2;Add(q);
            }
            Sparkles(at,8,1.2f*s,delay+.1f,.5f,s);
            {var rays=New(Sprite.Rays,c,1.5f*s,5.2f*s,.9f,HolyWhite,Clear(Gold));rays.age=-delay;rays.spin=60;rays.heat=1;rays.soft=.6f;rays.hold=.3f;rays.erode1=.4f;rays.layer=1;Add(rays);}
            Warp(c,1f*s,6f*s,.45f,.5f,HolyWhite,delay);
        }
        void HolyLance(Vector3 from,Vector3 to,float s,float delay,float travel)
        {
            float T=delay+travel,fly=Mathf.Min(.16f,travel);
            var a=from+U*.75f;var b=to+U*.4f;
            var q=New(Sprite.Streak,a,1.1f*s,1.0f*s,fly,HolyWhite,Gold);
            q.age=-(T-fly);q.face=Face.Velocity;q.vel=(b-a)/fly;q.length=3.2f*s;q.heat=1;q.layer=2;Add(q);
            var orb=New(Sprite.Glow,a,.9f*s,.9f*s,fly,HolyWhite,Gold);orb.age=-(T-fly);orb.vel=q.vel;orb.heat=1;orb.soft=1;orb.layer=2;Add(orb);
            Glow(b,.5f*s,2.6f*s,.16f,HolyWhite,T,1);
            var flare=New(Sprite.Star,b,2.2f*s,.4f*s,.3f,HolyWhite,Clear(Gold));flare.age=-T;flare.rot=0;flare.spin=120;flare.heat=1;flare.layer=2;Add(flare);
            Ring(to,.4f*s,2.6f*s,.3f,Gold,T);
            Sparks(b,8,5.5f*s,.4f,HolyWhite,T,6);
            Burst(to,.7f*s,T,HolyWhite,Gold,.4f);
        }
    }
}
