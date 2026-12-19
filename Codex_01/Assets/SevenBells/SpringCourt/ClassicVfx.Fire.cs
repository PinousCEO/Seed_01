using UnityEngine;

namespace SevenBells
{
    internal sealed partial class ClassicVfx
    {
        // Bright centre, coloured mantle and cooling edge in weapon order.
        static readonly (Color32 core,Color32 mantle,Color32 ash)[] Flames={
            (C(255,240,98), C(255,153,9),  C(192,44,0)),
            (C(84,249,255), C(21,91,255),  C(17,15,114)),
            (C(255,171,80), C(203,63,17),  C(42,14,19)),
            (C(255,196,39), C(255,78,5),   C(141,21,3)),
            (C(255,255,232),C(255,218,34), C(218,92,9)),
            (C(255,134,212),C(252,14,105), C(137,6,68)),
            (C(157,255,203),C(0,210,157),  C(6,69,105)),
            (C(255,99,47),  C(233,8,27),   C(95,3,35)),
            (C(255,95,8),   C(161,14,3),   C(38,8,16)),
            (C(236,151,255),C(141,37,246), C(55,4,103))
        };

        // Each tongue has its own flow sample, direction and cooling curve. The
        // base travels with the fuel, leaving the tip free to peel away in the wind.
        void Tongue(Vector3 foot,Vector3 axis,Vector3 velocity,float width,float stretch,float at,float life,bool core,int tone=3)
        {
            var f=Flames[tone];
            var q=New(Rand()<.5f?Sprite.FlameA:Sprite.FlameB,foot,width,width*Rand(.26f,.58f),life,
                core?f.core:f.mantle,Clear(core?f.mantle:f.ash));
            q.c0.a=(byte)(core?231:213);
            q.face=Face.Upright;q.axis=axis;q.vel=velocity;q.stretch=stretch;q.age=-at;
            q.flip=Rand()<.5f;q.drag=.7f;q.turb=width*6;q.gravity=-width;
            q.add=core?.28f:.055f;q.heat=core?.65f:.18f;
            q.fadeIn=Mathf.Min(.034f,life*.14f);q.hold=Rand(.12f,.35f);
            q.flow=Rand(.73f,1.22f);q.soft=.23f;q.erode0=.14f;q.erode1=.76f;
            Add(q);
        }

        // Rising sparks brake and lose heat, with a few heavier flakes falling out of the plume.
        void Embers(Vector3 p,float size,int count,float at,float duration,int tone=3)
        {
            for(int i=0;i<count;i++){
                var v=(U*Rand(1.85f,4.7f)+R*Rand(-2,2))*size;
                var q=New(Sprite.Streak,p+Disc(size*.24f),Rand(.15f,.29f)*size,.049f*size,Rand(.36f,.85f),Flames[tone].core,Clear(Flames[tone].mantle));
                q.age=-at-Rand(0,duration);q.vel=v;q.face=Face.Velocity;q.trail=Rand(.044f,.11f);
                q.gravity=(i%4==0?6.4f:.5f)*size;q.turb=8*size;q.drag=1.52f;q.flicker=.3f;q.hold=.18f;
                q.add=.56f;q.layer=2;q.heat=.73f;Add(q);
            }
        }

        void Blaze(Vector3 foot,float height,float when,float life,float lean=0,int tone=3)
        {
            var wind=U+R*lean;
            // Fuel stays at the point of ignition while the hot air lifts away.
            var fuel=New(Sprite.FlameB,foot-U*(height*.11f),.59f*height,.38f*height,life,
                Flames[tone].mantle,Clear(Flames[tone].ash));
            fuel.age=-when;fuel.face=Face.Upright;fuel.axis=wind;fuel.stretch=1.23f;
            fuel.fadeIn=.04f;fuel.flow=1;fuel.erode0=.12f;fuel.erode1=.72f;fuel.hold=.48f;fuel.add=.07f;Add(fuel);
            int n=Mathf.Clamp(Mathf.CeilToInt(life*10),3,8);
            for(int i=0;i<n;i++){
                float t=when+life*.66f*i/n;
                var p=foot+R*(height*Rand(-.14f,.14f));
                var dir=wind+R*Rand(-.37f,.37f);
                float w=height*Rand(.36f,.62f);
                Tongue(p,dir,dir*(height*Rand(.45f,1.3f)),w,Rand(1.65f,2.45f),t,life*Rand(.34f,.56f),false,tone);
                Tongue(p,wind,wind*(height*.82f),w*.72f,1.8f,t+.012f,life*.4f,true,tone);
            }
            Embers(foot,height,n,when,life*.69f,tone);
        }

        static Color32 FireTint(Color32 colour,int opacity)
        {
            colour.a=(byte)opacity;
            return colour;
        }

        // Status fire is rebuilt in place. Use the battle clock to advect the wisps so
        // moving a foe or extinguishing a tile never leaves an emitter at the old point.
        void FireWisp(Vector3 foot,Vector3 axis,float width,float height,float age,float seed,
            Color32 shell,Color32 core,float opacity)
        {
            float glow=Mathf.Sin(age*Mathf.PI);
            float scale=.58f+.62f*glow;
            var at=foot+axis*(height*age*age*.51f);
            var flame=new Particle{sprite=Sprite.FlameB,face=Face.Upright,pos=at,axis=axis,layer=1,
                size0=width*(scale-.3f*age),length=height*scale,seed=seed,flow=1.09f,
                c0=FireTint(shell,(int)(opacity*glow)),soft=.30f,bright=1,heat=.18f,add=.05f,erode0=.09f+.36f*age*age};
            Add(flame);
            // The blue-white (or gold) centre cools before the outer flame lifts off.
            flame.sprite=Sprite.FlameA;flame.size0*=.64f;flame.length*=.72f;
            flame.seed+=.53f;flame.flow=.71f;flame.heat=.71f;flame.add=.27f;
            flame.c0=FireTint(core,(int)(opacity*(1-age)*glow));
            Add(flame);
        }

        void Cinder(Vector3 foot,float size,float age,float phase,Color32 tint)
        {
            float light=Mathf.Sin(age*Mathf.PI);
            var lift=U+R*(.32f*Mathf.Sin(phase+6*age));
            var p=foot+(U*(.12f+.72f*age)+R*(.09f*Mathf.Sin(phase+age*5)))*size;
            Add(new Particle{sprite=Sprite.Streak,face=Face.Upright,axis=lift,pos=p,layer=2,
                size0=size*(.04f+.06f*light),length=size*(.04f+.13f*(1-age)),bright=1.25f,
                soft=.46f,add=.53f,heat=.77f,c0=FireTint(tint,(int)(232*light))});
        }

        internal void BurningTile(Vector3 ground,float u,int cell,bool bottle)
        {
            float seed=cell*2.39f;
            var right=R;var up=U;
            var p=ground+Vector3.up*.09f;
            var hue=Flames[bottle?1:3];
            float breath=Mathf.Sin(clock*6.1f+seed);
            float wind=.23f*Mathf.Sin(clock*4.7f+seed*.17f);
            // A stable, scorched footprint. The flame bed shifts over the same cracks.
            Add(new Particle{sprite=Sprite.Smoke,face=Face.Ground,pos=p,size0=1.12f*u,stretch=1,rot=seed*24,
                c0=bottle?C(36,16,79,191):C(95,31,10,187),soft=.38f,erode0=.14f,bright=1,seed=seed});
            Add(new Particle{sprite=Sprite.Crack,face=Face.Ground,pos=p,size0=.96f*u,stretch=1,rot=seed*24,
                c0=FireTint(hue.mantle,192),soft=.31f,heat=.28f,bright=1,erode0=.18f,seed=seed});
            Add(new Particle{sprite=Sprite.Smoke,face=Face.Ground,pos=p,size0=(.79f+.06f*breath)*u,
                stretch=.90f,rot=seed*18,flow=.89f,seed=seed,soft=.47f,erode0=.21f,
                c0=FireTint(hue.mantle,174),add=.16f,bright=1,heat=.19f});

            // One broad source of fuel, with tongues peeling away on different clocks.
            var root=ground-up*(.26f*u);
            var axis=up+right*wind;
            FireJet(root,axis,.75f*u,(.74f+.11f*breath)*u,hue.mantle,seed,false);
            FireJet(root,axis,.46f*u,(.44f+.075f*breath)*u,hue.core,seed+.51f,true);
            for(int i=0;i<6;i++){
                float phase=seed+2.40f*i;
                float age=Mathf.Repeat(clock*(1.59f+.118f*i)+.38f*i+seed,1);
                float side=Mathf.Cos(phase);
                float curl=Mathf.Sin(phase+clock*7.5f);
                var foot=root+right*(u*(.246f*side+.046f*curl))+up*(u*(.085f+.12f*Mathf.Sin(phase)));
                var dir=axis+right*(.31f*curl-.14f*side);
                FireWisp(foot,dir,(.46f+.08f*curl)*u,(.70f-.17f*Mathf.Abs(side)+.09f*curl)*u,
                    age,phase,hue.mantle,hue.core,230);
                if(i<3)Cinder(foot,u,Mathf.Repeat(clock*(1.32f+.21f*i)+phase,1),phase,hue.core);
            }
        }

        // Keep the eyes readable while the fire catches low on the silhouette and
        // runs up the flanks. Match the actor's live width even when the pose changes.
        internal void BurningFoe(Vector3 feet,float size,Bounds bounds,float phase,bool bottle)
        {
            var right=R;var up=U;
            var offset=bounds.center-feet;
            var centre=feet+up*Mathf.Clamp(Vector3.Dot(offset,up),.12f*size,.41f*size)
                +right*Mathf.Clamp(Vector3.Dot(offset,right),-.12f*size,.12f*size);
            float Radius(Vector3 d)=>Vector3.Dot(new Vector3(Mathf.Abs(d.x),Mathf.Abs(d.y),Mathf.Abs(d.z)),bounds.extents);
            float w=Mathf.Clamp(Radius(right),.24f*size,.43f*size);
            float h=Mathf.Clamp(Radius(up),.31f*size,.48f*size);
            var hue=Flames[bottle?1:3];
            float t=clock+phase;
            var low=centre-up*(.89f*h);
            Add(new Particle{sprite=Sprite.Glow,pos=centre-up*(.37f*h),layer=1,size0=2.84f*w,stretch=1.12f,
                c0=FireTint(hue.mantle,81),soft=.88f,bright=1,add=.33f,erode0=.04f});
            for(int i=0;i<6;i++){
                float age=Mathf.Repeat(t*(1.55f+.155f*i)+.39f*i,1);
                float wave=Mathf.Sin(t*7.3f+i*2.7f);
                float side=(i%2==0?-1:1);
                float reach=i<2?.73f:i<4?.52f:.20f;
                var foot=low+right*(w*side*(reach+.09f*wave))+up*(h*(i<2?.45f:i<4?.16f:0));
                var axis=up+right*(.26f*wave+.085f*side);
                float height=h*((i<2?1.24f:i<4?1f:.70f)+.18f*wave);
                FireWisp(foot,axis,w*(.86f+.16f*wave),height,age,phase+i*1.87f,
                    hue.mantle,hue.core,i<4?177:116);
                if(i<2)Cinder(foot,h*1.68f,Mathf.Repeat(t*1.58f+.46f*i,1),phase+i,hue.core);
            }
            // Two faint smoke wisps curl up from the shoulders.
            for(int i=0;i<2;i++){
                float age=Mathf.Repeat(t*1.27f+i*.5f,1);
                float drift=(i==0?-.43f:.43f)+age*.22f+.24f*Mathf.Sin(6*age+phase);
                var p=centre+right*(w*drift)+up*(h*(.38f+age*1.13f));
                Add(new Particle{sprite=Sprite.Smoke,pos=p,layer=1,size0=w*(.64f+age*.91f),stretch=1.14f,
                    rot=phase*68+i*113+age*44,seed=phase+i,flow=.52f,erode0=.11f+.20f*age,soft=.48f,
                    c0=C(74,67,73,(int)(78*Mathf.Sin(age*Mathf.PI))),bright=1});
            }
        }

        // The three cores have the same flight time as the awaited combat cue. A small
        // sideways arc keeps a shot down the column visible against the struck monster.
        void ScatterEmber(Vector3 from,Vector3 to,float u,float time)
        {
            var start=from+U*(.075f*u);
            var end=to+U*(.055f*u);
            var delta=end-start;
            float dx=Vector3.Dot(delta,R)/u,dy=Vector3.Dot(delta,U)/u;
            float side=Vector3.Dot(start-lens.transform.position,R)<0?1:-1;
            float bow=Mathf.Abs(dx)<.3f?side*(dy>0?.29f:-.31f):Mathf.Sign(dx)*.10f;
            float lift=(dy>.25f?.53f:dy<-.25f?.76f:.67f)*u;
            var path=new Solid{shape=Shape.Ember,foot=start,axis=delta,width=u,life=time,
                height=lift,spin=bow*u,seed=Rand(0,7)};
            solids.Add(path);
            var bend=U*lift+R*path.spin;
            // Leave short-lived wisps on the trajectory. The core itself stays
            // attached to the ballistic path even when a frame is skipped.
            for(int i=1;i<15;i++){
                float f=i/15f;
                var at=start+delta*f+bend*(4*f*(1-f));
                var back=-Facing(delta+bend*(4-8*f));
                var dir=back+U*.19f+R*Rand(-.34f,.34f);
                Tongue(at,dir,dir*(.48f*u),Rand(.23f,.35f)*u,Rand(1.32f,1.91f),time*f,
                    Rand(.085f,.15f),i%3==0,1);
                if(i%2==0)continue;
                var q=New(Sprite.Streak,at,.085f*u,.013f*u,.20f,Flames[1].core,Clear(Flames[1].mantle));
                q.vel=(U*Rand(.18f,.82f)+R*Rand(-.52f,.52f))*u;
                q.age=-time*f;q.gravity=4.4f*u;q.face=Face.Velocity;q.stretch=1.65f;q.heat=.67f;q.layer=2;Add(q);
            }
            Glow(end,.48f*u,1.14f*u,.20f,Flames[1].mantle,time,.58f);
            Skim(end,6,2.18f*u,.32f,Flames[1].core,Flames[1].mantle,time);
        }

        void BuildEmber(in Solid c)
        {
            float f=c.age/c.life,k=c.width;
            var bend=U*c.height+R*c.spin;
            var p=c.foot+c.axis*f+bend*(4*f*(1-f));
            var back=-Facing(c.axis+bend*(4-8*f));
            var jet=back+U*.19f+R*(.11f*Mathf.Sin(c.seed+f*11));
            float scale=k*(.92f+.19f*Mathf.Sin(f*Mathf.PI));
            FireJet(p-back*(.13f*scale),jet,.45f*scale,.63f*scale,Flames[1].mantle,c.seed,false);
            FireJet(p-back*(.12f*scale),jet,.27f*scale,.41f*scale,Flames[1].core,c.seed+.6f,true);
            Add(new Particle{sprite=Sprite.Glow,pos=p,layer=2,size0=.53f*scale,stretch=1,c0=Flames[1].mantle,
                soft=.81f,bright=1,add=.16f,heat=.23f,flow=.29f,seed=c.seed});
            Add(new Particle{sprite=Sprite.Glow,pos=p,layer=2,size0=.23f*scale,stretch=1,c0=C(156,255,255),
                soft=.63f,bright=1.17f,add=.35f,heat=.79f,flow=.42f,seed=c.seed});
        }

        void Boom(Vector3 at,float size,float when,int cinders=5,int tone=3)
        {
            var f=Flames[tone];
            var smoke=f.ash;smoke.a=146;
            Smoke(at,3,.17f*size,.36f*size,1.1f*size,.64f,smoke,C(49,40,51,0),when,.83f*size);
            float phase=Rand(0,6.28f);
            for(int i=0;i<5+cinders;i++){
                float a=phase+i*2.4f;
                var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                var v=dir*(size*Rand(.85f,2.1f))+U*(.44f*size);
                Tongue(at,dir,v,size*Rand(.28f,.63f),1.5f,when+Rand(0,.04f),Rand(.24f,.46f),i>=cinders,tone);
            }
            Glow(at,.54f*size,1.5f*size,.21f,f.mantle,when);
            Spray(at,cinders*2,4.8f*size,.54f,f.core,f.mantle,when,5*size,2,.037f*size,.15f,3);
        }

        // A moving, incandescent core with a wake that continues to cool after contact.
        void FireComet(Vector3 a,Vector3 b,float time,float size,float at,int tone=0)
        {
            if(time<=.001f)return;
            var hue=Flames[tone];
            var delta=b-a;
            var back=-Facing(delta);
            int steps=Mathf.Clamp(Mathf.CeilToInt(time*60),5,32);
            for(int i=0;i<steps;i++){
                float f=i/(float)steps,t=at+time*f;
                var p=a+delta*f+Disc(size*.09f);
                var axis=back+R*Rand(-.29f,.29f)+U*Rand(-.22f,.22f);
                Tongue(p,axis,axis*(.72f*size),size*Rand(.58f,.94f),Rand(1.24f,1.9f),t,Rand(.16f,.28f),i%3==1,tone);
                if((i&1)==0)Motes(p,2,size*.13f,size*.093f,.4f,hue.core,hue.mantle,t,.015f,Disc(size*2.5f),4);
                if(tone==0){
                    var side=Vector3.Cross(back,lens.transform.forward);
                    var spark=p+side*(Mathf.Sin(10*f)*.3f*size);
                    Glow(spark,.28f*size,.06f*size,.22f,hue.core,t,.4f);
                }
            }
            // Carry the leading span with the head, even at a low frame rate.
            var neck=New(Sprite.FlameB,a-back*(.28f*size),.68f*size,.93f*size,time,hue.mantle,hue.core);
            neck.age=-at;neck.vel=delta/time;neck.face=Face.Upright;neck.axis=back;
            neck.length=Mathf.Max(1.55f*size,delta.magnitude/time*.083f);
            neck.flow=1;neck.heat=.48f;neck.add=.14f;neck.erode0=neck.erode1=.13f;neck.soft=.26f;
            Add(neck);
            var ball=New(Sprite.Glow,a,1.08f*size,1.24f*size,time,hue.mantle,hue.core);
            ball.age=-at;ball.vel=delta/time;ball.add=.16f;ball.heat=.52f;ball.soft=.58f;ball.erode0=ball.erode1=.12f;
            ball.flow=.6f;ball.hold=.85f;Add(ball);
            ball.layer=2;ball.flow=.28f;ball.add=.55f;ball.soft=.86f;ball.size0=.51f*size;ball.size1=.63f*size;
            ball.c0=ball.c1=hue.core;Add(ball);
        }

        // These solids keep the full throw vector in axis. Evaluate the mesh and its
        // attached flame at the same instant, even on the last frame before contact.
        void FireFlight(Shape shape,Vector3 origin,Vector3 target,float size,float at,float time)
        {
            PrepareIce();
            solids.Add(new Solid{shape=shape,foot=origin,axis=target-origin,width=size,
                age=-at,life=time,seed=Rand(1,8)});
        }

        // The attached jet is redrawn once per tick. Detached embers have their own lifetimes.
        void FireJet(Vector3 root,Vector3 axis,float width,float length,Color32 tint,float seed,bool hot)
        {
            Add(new Particle{sprite=hot?Sprite.FlameA:Sprite.FlameB,face=Face.Upright,axis=axis,
                pos=root,size0=width,length=length,c0=tint,layer=1,bright=1,seed=seed,
                flow=hot?.65f:1.06f,add=hot?.26f:.035f,heat=hot?.58f:.15f,soft=.25f,erode0=.09f});
        }

        // Keep the silhouette and the red, gold-edged band readable even at one tile tall.
        static readonly (float y,float r,Color32 color)[] FlaskProfile={
            (-.51f,.17f,C(13,63,32)),(-.48f,.212f,C(14,102,50)),(-.44f,.22f,C(51,202,76)),
            (-.405f,.221f,C(252,145,12)),(-.32f,.221f,C(255,195,16)),(-.295f,.221f,C(170,56,8)),
            (-.29f,.23f,C(255,212,59)),(-.265f,.231f,C(255,173,24)),(-.26f,.231f,C(173,6,24)),
            (-.16f,.231f,C(240,22,24)),(-.045f,.231f,C(186,3,29)),(-.04f,.231f,C(255,187,36)),
            (-.015f,.23f,C(255,230,98)),(-.01f,.221f,C(201,81,0)),(.046f,.218f,C(255,173,8)),
            (.055f,.217f,C(24,139,35)),(.125f,.203f,C(6,117,49)),(.185f,.17f,C(30,198,69)),
            (.24f,.096f,C(7,112,53)),(.285f,.077f,C(11,87,35)),(.50f,.075f,C(16,179,60)),
            (.51f,.10f,C(142,59,7)),(.54f,.105f,C(255,185,32)),(.555f,.097f,C(255,234,121)),
            (.59f,.11f,C(228,103,8)),(.625f,.124f,C(255,193,42))
        };

        void BuildFlask(in Solid c,Vector3 forward)
        {
            float t=c.age/c.life,arc=4*t*(1-t),k=c.width;
            // Swing into the field at either edge. A tilted launch turns neck down just before the break.
            float side=Vector3.Dot(c.foot-lens.transform.position,R)<0?1:-1;
            var centre=c.foot+c.axis*t+(U*1.24f+R*(side*.33f))*(k*arc);
            float angle=side*(14+39*t+106*t*t)*Mathf.Deg2Rad;
            var neck=U*Mathf.Cos(angle)+R*Mathf.Sin(angle);
            // The lip, rather than the centre of the glass, touches the marked spot.
            centre-=neck*(.62f*k*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,1,t)));
            var across=Vector3.Cross(neck,forward);
            const int sides=16;
            var o=centre-forward*1.54f;
            int rows=FlaskProfile.Length;
            for(int j=0;j<sides;j++){
                float a=j*(2*Mathf.PI/sides);
                var radial=across*Mathf.Cos(a)+forward*Mathf.Sin(a);
                int first=iceVerts.Count,prev=first+(j==0?sides-1:-1)*rows;
                for(int i=0;i<rows;i++){
                    var ring=FlaskProfile[i];
                    bool crown=ring.y>.6f;
                    float h=ring.y+(crown && (j&1)==0?.047f:0);
                    var point=o+(neck*h+radial*ring.r)*k;
                    bool label=h>=-.29f && h<=-.015f;
                    var tint=ring.color;
                    if(!label && h<.51f){
                        if(j==10)tint=Color32.Lerp(tint,C(194,255,241),.76f);
                        if(j==9 || j==15)tint=C(7,101,45);
                        if(j==14)tint=Color32.Lerp(tint,C(52,238,98),.54f);
                    }
                    IceVertex(point,radial*.72f,0,new Vector4(label || j==10 || crown?.24f:.09f,0,0,0),tint);
                    if(i>0)IceQuad(prev+i-1,first+i-1,first+i,prev+i);
                }
            }
            // A small gilt flame on the front of the band.
            int n=iceVerts.Count;
            void Mark(float x,float y){
                var p=o+(across*x+neck*(y-.155f)-forward*.236f)*k;
                IceVertex(p,Vector3.zero,0,new Vector4(.5f,0,.6f,0),C(255,204,32));
            }
            Mark(-.02f,.015f);Mark(.035f,.105f);Mark(.065f,-.018f);Mark(.089f,.034f);
            Mark(.034f,-.083f);Mark(-.039f,-.087f);Mark(-.087f,-.042f);Mark(-.066f,.05f);
            IceQuad(n,n+1,n+2,n+4);IceQuad(n+2,n+3,n+4,n+4);
            IceQuad(n,n+4,n+5,n+6);IceQuad(n,n+6,n+7,n+7);

            var lip=centre+neck*(.62f*k);
            float sway=Mathf.Sin(c.age*39);
            var jet=neck*.7f+U*.82f-R*(side*(.57f+.23f*sway));
            FireJet(lip-neck*(.04f*k),jet,.39f*k,k*(.67f+.10f*sway),Flames[1].mantle,c.seed,false);
            FireJet(lip-neck*(.04f*k),jet,.23f*k,.43f*k,Flames[1].core,c.seed+1,true);
        }

        static float MeteorFall(float t)=>t*(.25f+.75f*t);

        void BuildMeteor(in Solid c,Vector3 forward)
        {
            float t=c.age/c.life,k=c.width;
            var centre=c.foot+c.axis*MeteorFall(t);
            var back=-Facing(c.axis);
            var across=Vector3.Cross(back,forward);
            var tumble=Quaternion.AngleAxis(117*t,(forward+R*.48f-U*.31f).normalized);
            // The shader samples cracks in stone space. Vary all three coordinates
            // across each facet so the seams stay on the turning surface.
            const int sides=11;
            for(int i=0;i<=6;i++){
                float z=Mathf.Cos(i*Mathf.PI/6);
                float section=Mathf.Sqrt(Mathf.Max(0,1-z*z));
                int first=iceVerts.Count;
                for(int j=0;j<sides;j++){
                    int n=i*sides+j;
                    float a=(j+.45f*(i%2)+Hash(c.seed,n)*.3f)*(2*Mathf.PI/sides);
                    float r=section*(.77f+.43f*Hash(c.seed,n+80));
                    var local=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.89f,z*.91f);
                    var offset=tumble*(R*local.x+U*local.y+forward*local.z);
                    // Cross two oblique fracture planes instead of wrapping a seam
                    // around the pole. Deform both along the edges of the facets.
                    float bend=(r-section)*.32f;
                    var uv=new Vector4(.65f*local.y+.21f*local.x+.16f*local.z+bend,
                        1.29f*local.x-.62f*local.y+.19f*local.z+c.seed,
                        .98f*local.y-.4f*local.x-.38f*local.z-bend,0);
                    IceVertex(centre-forward*1.69f+offset*(.84f*k),offset,3,uv,C(69,37,29));
                    if(i==0)continue;
                    int p=first+j,q=first+(j+1)%sides;
                    if((i&1)==0)IceQuad(p-sides,q-sides,q,p);
                    else IceQuad(q-sides,q,p,p-sides);
                }
            }
            // A wide bow of fire curls around both shoulders and stretches into the wake.
            float length=k*(2.55f+1.64f*t);
            for(int j=-2;j<=2;j++){
                float wave=Mathf.Sin(31*c.age+j*4.5f);
                var foot=centre+across*(j*.356f*k)-back*(.48f*k);
                var dir=back+across*(wave*.081f-.059f*j);
                float span=length*(1-.16f*Mathf.Abs(j)+wave*.066f);
                FireJet(foot,dir,1.25f*k,span,C(246,49,4),c.seed+j,false);
                FireJet(foot,dir,.91f*k,span*.82f,C(255,138,13),c.seed+j+3,true);
                FireJet(foot,dir,.58f*k,span*.57f,C(255,231,108),c.seed+j+5,true);
            }
        }

        void FireSpell(int form,Vector3 start,Vector3 end,Vector3 body,float k,float u,float delay,float travel,bool primary)
        {
            float hit=delay+travel;
            bool flies=travel>.02f;
            switch(form){
                case 0: // 파이어볼
                    FireComet(start,end,travel,.89f*k,delay);
                    Boom(end,1.14f*k,hit,5,0);
                    if(primary)Shake(hit,.025f);
                    return;
                case 1:{ // 화염병: the bottle breaks at the foot of the target. Only FireFloor leaves a coal bed.
                    var foot=end+U*(.075f*u);
                    if(flies)FireFlight(Shape.Flask,start+U*(.36f*u),foot,.82f*k,delay,travel);
                    Debris(foot,7,2.34f*k,C(47,205,105),hit,.108f*k);
                    Glow(foot,.28f*u,.95f*u,.17f,Flames[1].core,hit,.68f);
                    // The centre is a brief pop, leaving the three outgoing fragments visible.
                    Blaze(foot,.79f*u,hit,.28f,0,1);
                    Embers(foot,.43f*u,5,hit,.075f,1);
                    Shake(hit,.024f);
                    return;}
                case 2:{ // 메테오
                    if(!primary){
                        Skim(end,6,4*u,.42f,FireMid,FireDeep,hit);
                        Smoke(body,2,.23f*k,.32f*k,1.4f*k,.65f,C(154,54,19,168),C(50,42,37,0),hit,k);
                        return;
                    }
                    if(flies){
                        // Keep enough of the approach visible when aiming at an edge lane.
                        var relative=body-lens.transform.position;
                        float sideSign=Vector3.Dot(relative,R)<-u?1:-1;
                        float rise=Mathf.Clamp(lens.orthographicSize-Vector3.Dot(relative,U),1.34f*u,3.58f*u);
                        var sky=body+U*rise+R*(sideSign*2.68f*u);
                        var back=(sky-body).normalized;
                        var side=Vector3.Cross(back,lens.transform.forward);
                        FireFlight(Shape.Meteor,sky,body,k,delay,travel);
                        Ring(end,2.6f*u,.48f*u,travel,FireMid,delay);
                        Decal(Sprite.Smoke,end,1.7f*u,travel,C(64,19,18,180),delay,0,.12f);
                        for(int i=0;i<28;i++){
                            float f=i/28f,at=delay+travel*f;
                            var p=Vector3.Lerp(sky,body,MeteorFall(f));
                            var rim=p+side*((i%2==0?-1:1)*Rand(.55f,.85f)*k);
                            if(i%2==0)Smoke(p+back*(.68f*k),1,.31f*k,.88f*k,1.94f*k,.51f,C(79,42,31,171),C(62,51,49,0),at,.92f*k);
                            Tongue(rim,back,back*(2.23f*k),Rand(.56f,.96f)*k,Rand(1.85f,2.67f),at,.26f,i%3==0,2);
                            Motes(rim,2,.18f*k,.085f*k,.39f,FireHot,FireMid,at,.02f,back*(4.4f*k),5);
                        }
                    }
                    Decal(Sprite.Smoke,end,3.24f*u,1.34f,C(44,26,24,229),hit,0,.08f);
                    Decal(Sprite.Crack,end,3.7f*u,1.22f,C(42,22,16,231),hit,0,.12f);
                    Decal(Sprite.Crack,end,2.15f*u,.68f,C(255,91,15,223),hit+.02f,.41f);
                    Skim(end,24,9*k,.58f,FireHot,FireDeep,hit);
                    Ring(end,.56f*u,4.25f*u,.42f,FireMid,hit);
                    Warp(body,.8f*u,4.7f*u,.39f,.85f,FireMid,hit);
                    Boom(body,2.08f*k,hit,15,2);
                    Embers(body,1.63f*k,28,hit,.27f,2);
                    Debris(body,17,6*k,C(72,32,24),hit,.24f*k);
                    Shake(hit,.115f);
                    return;}
                case 3:case 7:case 8: // FireFan, FireCurtain and FireSea supply the mass of the spell.
                    Sparks(body,5,3.9f*k,.42f,Flames[form].core,hit,4*k,.125f*k);
                    return;
                case 4:{ // 화염 폭발
                    if(!primary){Glow(body,.28f*k,k,.18f,Flames[4].core,hit);return;}
                    if(flies){
                        Gather(body,23,1.62f*k,travel,Flames[4].mantle,delay);
                        Glow(body,.5f*k,1.6f*k,travel,Flames[4].mantle,delay);
                    }
                    Boom(body,1.43f*k,hit,9,4);
                    Warp(body,.49f*u,3.76f*u,.28f,.67f,Flames[4].mantle,hit);
                    for(int i=0;i<4;i++){
                        var axis=(i<2?Col:Row)*((i&1)==0?1:-1);
                        var ray=New(Sprite.Beam,body,.66f*k,.12f*k,.29f,Flames[4].core,Clear(Flames[4].mantle));
                        ray.age=-hit;ray.face=Face.Upright;ray.axis=axis;ray.length=1.32f*axis.magnitude;
                        ray.layer=2;ray.heat=.86f;ray.hold=.45f;ray.flow=.19f;ray.fadeIn=.046f;Add(ray);
                        for(int j=0;j<12;j++){
                            float f=j/12f;
                            Tongue(body+axis*f,axis,axis*Rand(1.6f,3.2f)+Disc(k),Rand(.39f,.77f)*k,1.68f,hit+.065f*f,Rand(.3f,.47f),j%2==0,4);
                        }
                    }
                    Shake(hit,.055f);
                    return;}
                case 5:{ // 번지는 불: paired sparks spiral together, then scatter from the host.
                    var side=Vector3.Cross(lens.transform.forward,Facing(end-start));
                    for(int i=0;i<22;i++){
                        float f=i/21f,at=delay+travel*f;
                        var offset=side*(.35f*k*Mathf.Sin(f*9.42f));
                        var centre=Vector3.Lerp(start,end,f);
                        for(int j=-1;j<=1;j+=2){
                            var p=centre+offset*j;
                            Tongue(p,start-end,Disc(.51f*k),Rand(.31f,.53f)*k,1.76f,at,.22f,i%4==0,5);
                            Glow(p,.33f*k,.11f*k,.14f,Flames[5].mantle,at,.36f);
                        }
                    }
                    Blaze(end-U*(.32f*k),1.15f*k,hit,.72f,0,5);
                    return;}
                case 6:{ // 불기둥: a twin helix of ghost fire
                    var f=Flames[6];
                    if(flies){
                        Gather(body,25,1.65f*k,travel,f.mantle,delay);
                        Ring(end,2.18f*k,.59f*k,travel,f.mantle,delay);
                        Smoke(end,5,.24f*k,.45f*k,1.38f*k,travel+.15f,C(0,138,124,186),Clear(f.ash),delay,.43f*k);
                    }
                    Ring(end,.35f*k,2.4f*k,.4f,f.core,hit);
                    Smoke(body+U*k,5,.36f*k,.65f*k,1.42f*k,.8f,C(0,91,110,170),Clear(f.ash),hit+.08f,1.84f*k);
                    for(int i=0;i<46;i++){
                        float phase=.31f*i,t=hit+i*.012f;
                        for(int j=-1;j<=1;j+=2){
                            var p=end+R*(j*Mathf.Sin(phase)*.52f*k)+U*(Mathf.Cos(phase)*.12f*k);
                            var axis=U+R*(j*Mathf.Cos(phase)*.23f);
                            Tongue(p,axis,axis*(Rand(4.7f,6.8f)*k),Rand(.56f,.96f)*k,
                                Rand(1.4f,2.25f),t,Rand(.39f,.57f),i%3==1,6);
                            if(i%4==0)Glow(p,.8f*k,.22f*k,.17f,f.mantle,t,.28f);
                        }
                    }
                    Embers(body,1.46f*k,37,hit,.58f,6);
                    Blaze(end,1.49f*k,hit,.77f,0,6);
                    Warp(body+U*k,.4f*k,3.1f*k,.46f,.45f,f.mantle,hit);
                    Shake(hit,.07f);
                    return;}
                case 9:{ // 인페르노
                    var hue=Flames[9];
                    if(primary){
                        Ring(end,.52f*u,7*u,.54f,hue.mantle,hit);
                        Warp(body,.62f*u,7*u,.56f,.49f,hue.mantle,hit);
                        Shake(hit,.092f);
                    }
                    // A darkening spiral gathers first. Each vortex turns past its own target.
                    if(flies){
                        Gather(end,8,1.65f*k,travel,hue.core,delay);
                        Smoke(end,2,.18f*k,.55f*k,1.66f*k,travel+.28f,C(68,7,124,180),Clear(hue.ash),delay,.37f*k);
                    }
                    int blades=23+(int)(Rand()*6);
                    float phase=Rand(0,6.28f);
                    Blaze(end,1.05f*k,hit,.62f,0,9);
                    for(int i=0;i<blades;i++){
                        float t=i/(float)blades,a=t*11f+phase;
                        var side=R*Mathf.Cos(a)+U*(Mathf.Sin(a)*.63f);
                        var tangent=U*(.63f*Mathf.Cos(a))-R*Mathf.Sin(a);
                        var p=body+side*((.83f-.54f*t)*k);
                        var v=(tangent*1.32f+U*.84f-side*1.46f)*k;
                        Tongue(p,tangent+U*.35f,v,Rand(.62f,.91f)*k,1.8f,hit+t*.48f,.38f,i%4==0,9);
                        if(i%2==0){
                            var q=New(Sprite.Streak,body+side*(.88f*k),.23f*k,.08f*k,.65f,hue.core,Clear(hue.mantle));
                            q.age=-hit-t*.25f;q.vel=(U*Mathf.Cos(a)-R*Mathf.Sin(a))*(4.3f*k);
                            q.center=body;q.pull=19;q.swirl=7;q.face=Face.Velocity;q.trail=.14f;q.heat=1;q.layer=2;Add(q);
                        }
                    }
                    Spray(body,8,k*4.1f,.74f,hue.mantle,hue.ash,hit,-k,2,.035f*k,.52f,6);
                    return;}
                case 10:
                    for(int i=-4;i<=4;i++)Blaze(end+R*(i*.38f*k),1.4f*k,delay+.04f*Mathf.Abs(i),.88f);
                    return;
                default:
                    FireComet(start,end,travel,.57f*k,delay);
                    Boom(end,.82f*k,hit,3);
                    return;
            }
        }

        // A continuous stream hits the first target then fans out over the next row.
        void FireFan(Vector3 gate,Vector3 first,Vector3 left,Vector3 right,float u,float T)
        {
            var lift=U*(.26f*u);
            var delta=first-gate;
            var axis=Facing(delta);
            if(T<=.001f)return;
            bool spread=(left-first).sqrMagnitude>.16f*u*u;
            // A narrow jet feeds the brighter centre of the cone.
            for(int i=0;i<15;i++){
                float f=i/15f;
                var core=New(Sprite.Streak,gate+lift+Disc(.07f*u),.22f*u,.48f*u,T+.03f,
                    Flames[3].core,Clear(Flames[3].mantle));
                core.vel=(delta+Disc(.12f*u))/T;core.age=-f*.31f;core.face=Face.Velocity;
                core.trail=.086f;core.hold=.68f;core.heat=.86f;core.layer=2;Add(core);
            }
            for(int i=0;i<48;i++){
                float at=.32f*i/48f;
                var p=gate+lift+Disc(.09f*u);
                var q=New(Rand()<.5f?Sprite.FlameA:Sprite.FlameB,p,Rand(.26f,.48f)*u,Rand(.69f,1.06f)*u,T+.064f,
                    i%4==0?Flames[3].core:Flames[3].mantle,Clear(Flames[3].ash));
                q.vel=(delta+Disc(.36f*u))/T;q.age=-at;q.face=Face.Velocity;q.stretch=2.1f;
                q.flow=1;q.erode0=.14f;q.erode1=.57f;q.hold=.7f;q.add=.08f;q.heat=.26f;Add(q);
                if(!spread)continue;
                var path=Vector3.Lerp(left,right,(i%8+Rand())/8f)-first;
                q.pos=first+lift+Disc(.17f*u);q.vel=path/FanSpread;q.age=-(at+T);q.life=FanSpread+.11f;
                q.stretch=1.72f;q.drag=1.5f;q.size1=Rand(.87f,1.25f)*u;q.hold=.53f;
                q.seed=Rand()*8;q.flip=Rand()<.5f;Add(q);
            }
            Embers(first+lift,u,21,T,.37f);
            Spray(first+lift,16,5*u,.48f,FireMid,FireDeep,T,-u,2,.035f*u,.6f,7);
            if(spread)for(int i=0;i<8;i++){
                float f=(i+Rand())/8;
                var p=Vector3.Lerp(left,right,f);
                Blaze(p,Rand(.64f,1.01f)*u,T+FanSpread+Rand(0,.07f),.42f,Vector3.Dot(axis,R)+.9f*(f-.5f));
            }
        }

        void FireCurtain(Vector3 left,Vector3 right,float u)
        {
            float width=(right-left).magnitude/Col.magnitude+1;
            float phase=Rand(0,6.28f);
            for(float x=.08f;x<width;x+=.24f){
                var foot=left+Col*(x-.5f)-U*(.26f*u);
                float t=x/CurtainSpeed;
                float wave=Mathf.Sin(phase+x*3.72f);
                float h=(1.38f+.34f*wave+Rand(-.15f,.15f))*u;
                Blaze(foot,h,t,Rand(.53f,.78f),.32f*wave-.29f,7);
                if(Rand()<.58f)Smoke(foot+U*(h*.74f),1,.13f*u,.38f*u,u,.6f,C(103,4,36,146),C(58,10,39,0),t+.06f,1.25f*u);
            }
            var front=New(Sprite.Streak,left-Col*.5f,.59f*u,.33f*u,width/CurtainSpeed,Flames[7].core,Flames[7].mantle);
            front.vel=Col*CurtainSpeed;front.face=Face.Velocity;front.trail=.18f;front.heat=.56f;front.layer=2;Add(front);
            Skim(left,11,5*u,.38f,Flames[7].core,Flames[7].mantle,0);
            Shake(width*.5f/CurtainSpeed,.04f);
        }

        // A low rolling wave of molten fuel and a short, outward spray at its rim.
        void FireSea(Vector3 gate,Vector3 first,Vector3[] tiles,float u,float T)
        {
            var lift=U*(.32f*u);
            var hue=Flames[8];
            FireComet(gate+lift,first+lift,T,.97f*u,0,8);
            Ring(first,.46f*u,3.42f*u,.34f,hue.mantle,T);
            Warp(first,.38f*u,3.9f*u,.29f,.51f,hue.core,T);
            foreach(var tile in tiles){
                var delta=tile-first;
                bool centre=delta.sqrMagnitude<.16f*u*u;
                float t=T+(centre?0:SeaStep);
                if(!centre)for(int i=0;i<6;i++){
                    var q=New(Sprite.Smoke,first+Disc(.29f*u),.51f*u,.85f*u,.26f,i%3==0?hue.core:hue.mantle,Clear(hue.ash));
                    q.vel=delta/SeaStep;q.drag=5;q.age=-(T+i*.01f);q.add=.07f;
                    q.flow=1;q.heat=.24f;q.erode0=.15f;q.erode1=.76f;Add(q);
                }
                // The molten bed spreads beyond the cell boundaries and cools in patches.
                for(int i=0;i<4;i++){
                    var offset=Flat(Rand()*6.2832f)*Rand(.04f,.36f)*u;
                    var q=New(Sprite.Smoke,tile+offset+Vector3.up*.08f,.64f*u,
                        Rand(1.63f,1.97f)*u,Rand(.74f,.97f),i==3?C(54,9,14,172):C(220,46,7,214),Clear(hue.ash));
                    q.age=-(t+i*.018f);q.face=Face.Ground;q.layer=0;q.vel=offset*.47f;
                    q.add=.075f;q.flow=.91f;q.erode0=.1f;q.erode1=.63f;q.soft=.4f;
                    q.hold=i==3?.29f:.58f;q.grow=.27f;q.fadeIn=.06f;q.spin=Rand(-34,34);Add(q);
                }
                // Incandescent currents split and drift radially across the cooling crust.
                float bearing=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                for(int i=0;i<6;i++){
                    var offset=Flat(Rand()*6.2832f)*Rand(.13f,.46f)*u;
                    var p=tile+offset+Vector3.up*.1f;
                    float w=Rand(.29f,.53f)*u;
                    var ribbon=New(Sprite.Beam,p,w*.55f,w,Rand(.53f,.78f),
                        i%2==0?C(255,182,34):C(255,83,3),C(227,32,4,0));
                    ribbon.age=-(t+Rand(0,.17f));ribbon.vel=(delta*.45f+offset)*.7f;ribbon.drag=2;
                    ribbon.face=Face.Ground;ribbon.layer=0;ribbon.rot=bearing+Rand(-63,63);
                    ribbon.spin=Rand(-46,46);ribbon.stretch=Rand(1.92f,3.24f);ribbon.flow=.94f;
                    ribbon.add=.34f;ribbon.heat=.37f;ribbon.fadeIn=.078f;ribbon.hold=.44f;
                    ribbon.erode0=.1f;ribbon.erode1=.83f;ribbon.soft=.29f;Add(ribbon);
                }
                for(int i=0;i<8;i++){
                    var p=tile+Flat(Rand()*6.2832f)*Rand(.11f,.47f)*u;
                    var dir=Facing(p-first);
                    float when=t+Rand(0,.32f);
                    Tongue(p,dir+U*.74f,(dir*.85f+U)*u,Rand(.38f,.73f)*u,1.54f,when,Rand(.4f,.63f),i>3,i%3==0?3:8);
                    if(i%2==0)Glow(p,.49f*u,.14f*u,.39f,hue.core,when,.5f);
                }
                Skim(tile,7,3*u,.57f,hue.core,hue.ash,t);
            }
            Shake(T,.055f);
        }

        internal float SpreadFire(Vector3 from,Vector3[] to,float u)
        {
            float last=0;
            var hue=Flames[5];
            foreach(var target in to){
                var path=target-from;
                float length=path.magnitude;
                if(length<.05f*u)continue;
                float time=Mathf.Clamp(length/(12f*u),.14f,.42f);
                var side=Vector3.Cross(Vector3.up,path/length);
                float bow=(Rand()<.5f?-1:1)*Rand(.21f,.51f)*u;
                int n=Mathf.Clamp(Mathf.CeilToInt(time*75),10,28);
                for(int i=0;i<=n;i++){
                    float f=i/(float)n;
                    var p=from+path*f+side*(4*bow*f*(1-f))+U*(.32f*u);
                    var tangent=path+side*(4*bow*(1-2*f));
                    Tongue(p,-Facing(tangent),U*(.67f*u)+Disc(.56f*u),Rand(.39f,.67f)*u,1.76f,time*f,.29f,i%3==0,5);
                    Glow(p,.49f*u,.14f*u,.148f,hue.mantle,time*f,.31f);
                    if(i%2==0)Motes(p,2,.12f*u,.092f*u,.48f,hue.core,hue.mantle,time*f,.04f,U*(1.3f*u),3);
                }
                Blaze(target,.94f*u,time,.46f,Rand(-.32f,.32f),5);
                last=Mathf.Max(last,time);
            }
            return last;
        }

        // Gem bolts are steered by the board every frame.
        void FireMissile(Vector3 at,Vector3 heading,float size,float u)
        {
            float k=u*size;
            var dir=-Facing(heading);
            var head=New(Sprite.Glow,at,.79f*k,.48f*k,.045f,FireMid,Clear(FireHot));
            head.soft=.46f;head.heat=1;head.add=.34f;Add(head);
            if(Rand()<Time.deltaTime*48f)
                Tongue(at,dir,dir*(1.4f*k)+Disc(k),.49f*k,1.9f,0,.19f,Rand()<.4f);
        }
    }
}
