using UnityEngine;

namespace SevenBells
{
    internal sealed partial class ClassicVfx
    {
        // Keep the colours with the scheduled particles. A chain may still be in the air
        // when a second weapon, a gem or a lingering storm starts another discharge.
        readonly struct Voltage
        {
            internal readonly Color32 core, edge, haze;
            internal Voltage(Color32 core, Color32 edge, Color32 haze)
            {
                this.core=core;this.edge=edge;this.haze=haze;
            }
        }
        static readonly Voltage[] VoltColors={
            new(C(246,234,255),C(189,123,255),C(82,31,221)),   // 라이트닝 볼트
            new(C(210,255,255),C(58,224,255),C(0,88,220)),     // 갈래 번개
            new(C(255,236,156),C(255,108,51),C(193,21,51)),    // 과부하
            new(C(191,255,235),C(25,248,193),C(0,117,141)),    // 전도
            new(C(255,254,220),C(255,211,53),C(225,104,9)),     // 낙뢰
            new(C(220,245,255),C(90,156,255),C(33,48,211)),     // 체인 라이트닝
            new(C(255,221,244),C(255,64,180),C(125,9,190)),     // 축전
            new(C(251,255,206),C(206,255,68),C(69,144,20)),     // 감전
            new(C(199,255,255),C(71,240,255),C(177,21,224)),    // 연쇄 폭풍
            new(C(240,252,255),C(149,189,255),C(53,55,151))     // 썬더스톰
        };

        // A tinted falloff against the bright field keeps the hot centres distinct at phone size.
        void Corona(Voltage ink,Vector3 p,float size,float when,float life)
        {
            var q=New(Sprite.Glow,p,size*.65f,size,life,ink.haze,Clear(ink.edge));
            q.age=-when;q.add=.09f;q.soft=.67f;q.flow=.21f;q.hold=.27f;q.c0.a=209;Add(q);
        }

        void Filament(Voltage ink,Vector3 a,Vector3 b,float width,float when,float life)
        {
            var d=b-a;
            if(d.sqrMagnitude<.00001f)return;
            var q=New(Rand()<.5f?Sprite.BoltA:Sprite.BoltB,a,width,width*.72f,life,ink.edge,Clear(ink.haze));
            q.face=Face.Upright;q.axis=d;q.length=d.magnitude;q.flip=Rand()<.5f;
            q.age=-when;q.layer=2;q.flow=.33f;q.soft=.27f;q.heat=.5f;q.erode1=.45f;
            q.hold=.2f;q.bright=1.55f;Add(q);
        }

        // Follow the path as it forms. Forks grow from real bends and the head reaches b at hit.
        // The shorter jumps of a chain leave a clean thread instead of a second full bolt.
        void Discharge(Voltage ink,Vector3 a,Vector3 b,float width,float hit,float reach,float life,float u,
            int forks=1,float bow=0,float jag=.16f)
        {
            var path=b-a;
            float distance=path.magnitude;
            if(distance<.01f)return;
            var side=Vector3.Cross(lens.transform.forward,path).normalized;
            int steps=Mathf.Clamp(Mathf.CeilToInt(distance/(.42f*u)),3,19);
            var last=a;
            float offset=Rand()<.5f?-1:1;
            int fork=1;
            for(int i=1;i<=steps;i++){
                float f=i/(float)steps,at=hit-reach*(1-f);
                offset=-offset;
                var p=i==steps?b:a+path*f+side*(bow*4*f*(1-f)+offset*Rand(.22f,1)*jag*u);
                var d=p-last;
                // A thin white arc over a wider, saturated envelope.
                var q=New(Sprite.Beam,last-d*.09f,width*2.2f,width*.92f,life,ink.haze,Clear(ink.edge));
                q.face=Face.Upright;q.axis=d;q.length=d.magnitude*1.18f;q.layer=1;
                q.age=-at;q.add=.1f;q.soft=.55f;q.hold=.49f;q.flow=.13f;Add(q);
                q.size0=width*1.3f;q.size1=.07f*u;q.add=.93f;q.heat=.7f;q.bright=1.44f;
                q.layer=2;q.life=life*.8f;q.c0=ink.edge;q.c1=Clear(ink.edge);q.flicker=.27f;Add(q);
                if(i%2==0 || i==steps)Glow(p,.81f*u,.24f*u,.15f,ink.edge,at,.27f);
                if(fork<=forks && i==Mathf.RoundToInt(steps*fork/(forks+1f)) && i<steps){
                    var tip=p+path.normalized*Mathf.Min((b-p).magnitude*.8f,.78f*u)+side*(offset*Rand(.42f,.86f)*u);
                    Filament(ink,p,tip,.74f*u,at+.012f,.16f);
                    fork++;
                }
                // A second pulse flickers back along the longer channels after the head lands.
                if(life>.22f && i%2==0)
                    Filament(ink,p,last,.62f*u,hit+.04f+life*.38f*(1-f),.13f);
                var spark=New(Sprite.Streak,p,.29f*u,.08f*u,Rand(.24f,.41f),ink.core,Clear(ink.edge));
                spark.age=-at;spark.face=Face.Velocity;spark.trail=.11f;spark.heat=.74f;spark.layer=2;
                spark.hold=.38f;spark.grow=1.6f;spark.bright=1.7f;
                spark.vel=side*(offset*Rand(1.5f,4)*u)+Disc(.62f*u);spark.drag=3;spark.turb=7;Add(spark);
                last=p;
            }
        }

        // Shared by gem and area impacts. Weapon hits supply their own spectrum.
        void Zap(Vector3 at,float size,float when,int sparks=5)=>Zap(VoltColors[0],at,size,when,sparks);
        void Zap(Voltage ink,Vector3 at,float size,float when,int sparks)
        {
            Corona(ink,at,size*1.53f,when,.42f);
            var flash=New(Sprite.Rays,at,.45f*size,1.38f*size,.16f,ink.core,Clear(ink.edge));
            flash.age=-when;flash.heat=.74f;flash.layer=2;flash.spin=220;flash.erode1=.6f;Add(flash);
            Spray(at,sparks*3,4.6f*size,.49f,ink.edge,ink.haze,when,5,3,.057f*size,.12f,6);
            Motes(at,sparks,.42f*size,.15f*size,.67f,ink.edge,ink.haze,when,.12f,U*.8f,7);
            if(sparks<3)return;
            float phase=Rand(0,6.28f);
            for(int i=0;i<sparks;i++){
                float angle=phase+i*2.4f;
                var offset=(R*Mathf.Cos(angle)+U*Mathf.Sin(angle))*Rand(.39f,.79f)*size;
                float t=when+Rand(.045f,.26f);
                if(i%2==0)Filament(ink,at+offset*.13f,at+offset,.52f*size,t,Rand(.12f,.2f));
                var star=New(Sprite.Star,at+offset,.3f*size,.05f*size,.39f,ink.core,Clear(ink.edge));
                star.age=-t;star.vel=offset*1.3f;star.drag=2;star.hold=.4f;star.flicker=.38f;
                star.spin=280;star.heat=.78f;star.bright=1.7f;star.layer=2;Add(star);
            }
        }

        // A charge swells in place. Keep the colour until release.
        void Knot(Voltage ink,Vector3 at,float size,float when,float life,float grow=0)
        {
            float radius=size*(1+grow*life);
            Corona(ink,at,radius*2,when,life+.1f);
            var plasma=New(Sprite.Glow,at,size,radius*1.32f,life,ink.edge,Clear(ink.haze));
            plasma.age=-when;plasma.heat=.15f;plasma.soft=1;plasma.flow=.36f;plasma.layer=2;
            plasma.hold=.78f;plasma.flicker=.23f;Add(plasma);
            var star=New(Sprite.Star,at,size*.65f,radius*.91f,life,ink.core,Clear(ink.edge));
            star.age=-when;star.spin=260;star.heat=.75f;star.hold=.74f;star.layer=2;Add(star);
        }

        // Ground currents spiral in for overload and radiate out after impact.
        void Earthing(Voltage ink,Vector3 p,int n,float radius,float when,float life,bool inward=false)
        {
            float turn=Rand(0,6.28f);
            for(int i=0;i<n;i++){
                float a=turn+i*6.2832f/n;
                var outer=p+(FloorAcross*Mathf.Cos(a)+FloorAway*Mathf.Sin(a))*radius;
                var inner=p+(FloorAcross*Mathf.Cos(a+.65f)+FloorAway*Mathf.Sin(a+.65f))*(radius*.46f);
                float t=when+i*life*.42f/n;
                Filament(ink,inward?outer:p,inner,.53f*radius,t,life*.38f);
                Filament(ink,inner,inward?p:outer,.47f*radius,t+life*.20f,life*.38f);
            }
        }

        void Stroke(Vector3 cloud,float cloudSize,Vector3 body,Vector3 ground,float size,float when,float u,float side=0)
        {
            var ink=VoltColors[9];
            var source=cloud-U*(.18f*cloudSize)+R*((side==0?Rand(-.32f,.32f):side*Rand(.27f,.43f))*u);
            Glow(source,cloudSize,cloudSize*1.5f,.18f,ink.core,when-.07f,.4f);
            Discharge(ink,source,body,.21f*u,when,.064f,.22f,u,2);
            // Brief return stroke on the same channel, without a second impact.
            Filament(ink,body,source,1.12f*u,when+.08f,.13f);
            Zap(ink,body,1.13f*size,when,4);
            Earthing(ink,ground,4,.8f*size,when,.29f);
        }

        void StormTrail(Vector3 start,Vector3 end,float k,float delay,float travel,float maxBow,bool outbound=false)
        {
            if(travel<=.02f)return;
            var ink=VoltColors[8];
            var path=end-start;
            var side=Vector3.Cross(lens.transform.forward,path).normalized;
            float bow=Mathf.Min(maxBow,path.magnitude*.28f)*(Vector3.Dot(side,U)<0?-1:1);
            if(outbound)bow=-bow;
            int steps=Mathf.Clamp(Mathf.CeilToInt(60*travel),4,16);
            for(int j=0;j<steps;j++){
                float f=j/(float)steps,t=delay+travel*f;
                var p=start+path*f+side*(4*bow*f*(1-f));
                Corona(ink,p,.98f*k,t,.16f);
                Glow(p,.8f*k,.21f*k,.083f,ink.edge,t,.35f);
                var point=New(Sprite.Star,p,.61f*k,.09f*k,.069f,ink.core,Clear(ink.edge));
                point.age=-t;point.heat=.77f;point.layer=2;point.spin=360;Add(point);
                if(j%3==0)Filament(ink,p,p+side*((j%2==0?.46f:-.46f)*k),.45f*k,t,.1f);
            }
        }

        // Spend the first half of a returning fork or bounce leaving the original hit.
        // The usual shot draws the other half, so there is just one impact at the original time.
        internal Vector3 VoltTurn(int form,Vector3 from,int cell,int branch,float u,float size,ref float delay,ref float travel)
        {
            int x=cell%BellBattle.Columns;
            bool edge=x==0 || x==BellBattle.Columns-1;
            float inward=x<BellBattle.Columns/2?1:-1;
            float rise=cell/BellBattle.Columns==BellBattle.BackRow?-1:1;
            // In a corner, make one fork taller and one wider so both stay on the field.
            float dx=branch==1?-.64f:.64f,dy=.64f;
            if(form==8){dx=.83f*inward;dy=.56f;}
            else if(edge){dx=(branch==1?.81f:.19f)*inward;dy=branch==1?.21f:.87f;}
            var tip=from+(R*dx+U*(rise*dy))*u;
            travel*=.5f;
            if(form==1)
                Discharge(VoltColors[1],from,tip,.18f*u,delay+travel,travel,.24f,u,0,-Mathf.Sign(dx)*.24f*u,.058f);
            else
                StormTrail(from,tip,u*Mathf.Clamp(.4f+.6f*size,.7f,1.15f),delay,travel,.62f*u,true);
            delay+=travel;
            return tip;
        }

        void VoltSpell(int form,Vector3 start,Vector3 end,Vector3 body,float k,float u,float delay,float travel,bool primary)
        {
            float hit=delay+travel;
            var ink=VoltColors[form>=0 && form<10?form:0];
            // Raise the launch point clear of the gate. Subsequent hops begin at the last contact.
            if(primary && form is 0 or 1 or 5 or 6 or 7 or 8)
                start+=U*Mathf.Clamp(Vector3.Dot(end-start,U)*.5f,0,(form==6?.68f:.32f)*u);
            switch(form){
                case 0:{                           // 라이트닝 볼트: compact, fast violet jumps.
                    float reach=Mathf.Min(primary?.125f:.095f,travel);
                    if(primary)Knot(ink,start,.55f*k,delay,travel-reach+.05f,1.35f);
                    Discharge(ink,start,end,.17f*k,hit,reach,.16f,u,1);
                    Zap(ink,end,1.18f*k,hit,3);
                    if(primary)Shake(hit,.025f);
                    return;}
                case 1:{                           // 갈래 번개: one blue trunk and two sweeping cyan branches.
                    if(!primary){
                        // The return leg bends around the opposite side of the outgoing path.
                        float side=Vector3.Dot(end-start,R)<0?-1:1;
                        Discharge(ink,start,end,.18f*u,hit,travel,.29f,u,0,side*.34f*u,.086f);
                        Zap(ink,end,1.22f*k,hit,3);
                        return;
                    }
                    float reach=Mathf.Min(.095f,travel);
                    Knot(ink,start,.6f*k,delay,travel-reach+.04f,1.6f);
                    Discharge(ink,start,end,.27f*k,hit,reach,.33f,u,1);
                    Knot(ink,end,.94f*k,hit,.3f);
                    Zap(ink,end,1.39f*k,hit,4);
                    Shake(hit,.035f);
                    return;}
                case 2:{                           // 과부하: a contracting red coil, then a hot shattering ring.
                    float fill=Mathf.Max(.1f,travel);
                    Earthing(ink,end,6,1.54f*k,delay,fill,true);
                    var coil=New(Sprite.Shock,end+Vector3.up*.08f,3.25f*k,.52f*k,fill,ink.edge,ink.core);
                    coil.age=-delay;coil.face=Face.Ground;coil.grow=2.26f;coil.spin=280;coil.layer=0;
                    coil.fadeIn=.06f;coil.flow=.23f;coil.add=.48f;Add(coil);
                    Gather(end,23,1.53f*k,fill,ink.edge,delay);
                    Knot(ink,body,.46f*k,delay,fill,2.22f/fill);
                    Zap(ink,body,1.75f*k,hit,7);
                    Earthing(ink,end,6,1.35f*k,hit,.32f);
                    Debris(body,12,5f*u,C(138,58,53),hit,.17f*u);
                    Ring(end,.55f*k,3.25f*k,.42f,ink.edge,hit);
                    Warp(body,.4f*k,3.6f*k,.32f,.36f,ink.core,hit);
                    Shake(hit,.07f);
                    return;}
                case 3:                            // 전도: leave the moving cross visible between hits.
                    Zap(ink,body,1.22f*k,hit,primary?4:2);
                    return;
                case 4:{                           // 낙뢰: a gold flash from above, with a white return stroke.
                    var sky=body+U*(7.5f*u)+R*(Rand(-.72f,.72f)*u);
                    Corona(ink,end,.91f*k,delay,travel);
                    Discharge(ink,sky,body,.31f*k,hit,.082f,.18f,u,3,0,.21f);
                    Filament(ink,body,sky,2.31f*k,hit+.035f,.13f);
                    Zap(ink,body,1.63f*k,hit,5);
                    Skim(end,19,7.4f*k,.41f,ink.core,ink.edge,hit);
                    Decal(Sprite.Crack,end,2.09f*k,.58f,ink.edge,hit,1,.25f);
                    Decal(Sprite.Crack,end,2.09f*k,.76f,C(89,54,31,159),hit+.04f,0);
                    Shake(hit,.055f);
                    return;}
                case 5:{                           // 체인 라이트닝: a connected blue path with a white travelling pulse.
                    float run=Mathf.Min(.14f,travel);
                    if(primary)Gather(start-U*.35f,12,.84f*k,Mathf.Max(.05f,travel-run),ink.edge,delay);
                    Discharge(ink,start,end,.145f*u,hit,run,.39f,u,0,0,.1f);
                    if(run>.01f){
                        var head=New(Sprite.Streak,start,.45f*k,.33f*k,run,ink.core,ink.edge);
                        head.age=run-hit;head.vel=(end-start)/run;head.face=Face.Velocity;
                        head.length=.92f*k;head.layer=2;head.heat=1;head.bright=1.7f;Add(head);
                    }
                    Knot(ink,end,.79f*u,hit,.33f);
                    Zap(ink,end,1.09f*u,hit,2);
                    return;}
                case 6:{                           // 축전: two revolving poles wind up, then release a single magenta arc.
                    float charge=Mathf.Max(.1f,travel-.093f);
                    Gather(start-U*.35f,29,1.48f*k,charge,ink.edge,delay);
                    for(int i=0;i<10;i++){
                        float f=i*.1f,angle=f*4.71f;
                        var arm=(R*Mathf.Cos(angle)+U*Mathf.Sin(angle))*((1.06f-.64f*f)*k);
                        var t=delay+f*charge;
                        for(int s=-1;s<=1;s+=2){
                            var p=start+arm*s;
                            Filament(ink,p,start,.61f*k,t,.082f);
                            Glow(p,.49f*k,.09f*k,.12f,ink.edge,t);
                        }
                    }
                    Knot(ink,start,.53f*k,delay,charge+.04f,2.17f/charge);
                    Discharge(ink,start,end,.37f*k,hit,.093f,.32f,u,3,0,.23f);
                    Zap(ink,end,1.92f*k,hit,7);
                    var ground=Feet(end);
                    Skim(ground,21,8f*k,.47f,ink.core,ink.edge,hit);
                    Burst(ground,.71f*k,hit,ink.core,ink.edge,.45f);
                    Shake(hit,.07f);
                    return;}
                case 7:{                           // 감전: intermittent green arcs lock around the target.
                    float run=Mathf.Min(.112f,travel);
                    Knot(ink,start,.5f*k,delay,travel-run+.04f,1.2f);
                    Discharge(ink,start,end,.175f*k,hit,run,.17f,u,1);
                    Zap(ink,end,1.22f*k,hit,3);
                    Vector3 Around(float angle)=>end+(R*Mathf.Cos(angle)+U*(Mathf.Sin(angle)*1.12f))*(.53f*k);
                    for(int i=0;i<12;i++){
                        float a=i*.78f,b=a+1.83f,t=hit+i*.062f;
                        var p=Around(a);
                        Filament(ink,p,Around(b),.78f*k,t,.14f);
                        Glow(p,.44f*k,.09f*k,.16f,ink.edge,t);
                        if(i%4==0)Corona(ink,end,1.35f*k,t,.22f);
                    }
                    Motes(end,15,.47f*k,.13f*k,.42f,ink.core,ink.edge,hit+.12f,.56f,U*.68f,8);
                    if(primary)Shake(hit,.03f);
                    return;}
                case 8:{                           // 연쇄 폭풍: a cyan ball bouncing along a curved pink trail.
                    StormTrail(start,end,k,delay,travel,(primary?.24f:.62f)*u);
                    Zap(ink,end,1.32f*k,hit,4);
                    Orbit(end,6,.55f*k,.29f,ink.edge,hit);
                    if(primary)Shake(hit,.03f);
                    return;}
                case 9:                            // 썬더스톰: one silver stroke per contact.
                    Stroke(StormAt,StormSize*u,body,end,1.26f*k,hit,u);
                    if(primary)Shake(hit,.05f);
                    return;
                case 10:{                          // a fence at the gate: three posts and whatever jumps between them
                    var line=end+U*(.3f*u);
                    for(int i=0;i<3;i++){
                        var foot=line+R*((i-1)*.78f*k);
                        var top=foot+U*(.98f*k);
                        stickers.Add(new Decal2{art=Sticker.Pylon,pos=foot,height=1.2f*k,age=-(delay+i*.05f),life=1.15f-i*.05f,pop=.14f,fade=.12f,foot=true});
                        Knot(ink,top,.5f*k,delay+.1f+i*.05f,1f-i*.05f);
                        if(i==2)break;
                        var next=top+R*(.78f*k);
                        Arc(top,next,.12f*k,delay+.16f,.9f,u,0,.13f,.03f);
                        Arc(top-U*(.3f*k),next-U*(.3f*k),.1f*k,delay+.2f,.86f,u,0,.13f,.03f);
                        Arc(top-U*(.58f*k),next-U*(.58f*k),.1f*k,delay+.24f,.82f,u,0,.13f,.03f);
                    }
                    PrepareStickers();needsTick=true;
                    Scatter(Sticker.SparkBit,line+U*(.6f*k),6,.26f*k,1.3f*k,delay+.14f,.4f);
                    return;}
                default:                           // a plain jolt of the school
                    Discharge(ink,start,end,.16f*k,hit,Mathf.Min(.08f,travel),.18f,u);
                    Zap(end,1.1f*k,hit,3);
                    return;
            }
        }

        // 전도: a bolt takes the first one after T seconds, and the current runs out from it along its whole row (`left`, `right`)
        // and its whole lane (`near`, `far`) at CurrentSpeed tiles a second.
        void VoltCross(Vector3 gate,Vector3 first,Vector3 left,Vector3 right,Vector3 near,Vector3 far,float u,float T)
        {
            var lift=U*(.3f*u);
            var ink=VoltColors[3];
            const float snap=.11f;
            Knot(ink,gate+lift,.6f*u,0,Mathf.Max(.02f,T-snap+.06f),1.4f);
            Discharge(ink,gate+lift,first+lift,.2f*u,T,snap,.26f,u,1);
            for(int way=0;way<4;way++){
                var end=way==0?left:way==1?right:way==2?near:far;
                float length=(end-first).magnitude;
                if(length<.4f*u)continue;
                float time=length/(CurrentSpeed*u);
                Discharge(ink,first+lift,end+lift,.21f*u,T+time,time,.32f,u,0,0,.072f);
                // A streak runs at the front of each arm of the cross.
                var current=New(Sprite.Streak,first+lift,.54f*u,.39f*u,time,ink.core,ink.edge);
                current.age=-T;current.vel=(end-first)/time;current.face=Face.Velocity;
                current.length=1.14f*u;current.heat=1;current.layer=2;Add(current);
                var step=(end-first)/length*u;
                for(int i=1;i*u<length+.1f*u;i++)
                    Skim(first+step*i,4,4f*u,.3f,ink.core,ink.edge,T+i/CurrentSpeed);
                Glow(end+lift,.8f*u,.19f*u,.2f,ink.edge,T+time);
            }
            Ring(first,.35f*u,2.1f*u,.4f,ink.edge,T);
            Shake(T,.04f);
        }

        // How wide a thunderstorm's cloud is, in tiles.
        const float StormSize=1.52f;
        // A thunderstorm that stays over the field, drawn frame by frame: it swells into place, hangs there turning a
        // little, and thins away as `fade` goes to nothing.
        internal void StormCloud(Vector3 at,float u,float age,float fade)
        {
            PrepareStickers();needsTick=true;
            float k=Mathf.Clamp01(age/.3f),swell=1-Mathf.Pow(1-k,3)+(k<1?.2f*Mathf.Sin(k*Mathf.PI):0);
            StormAt=at;
            // Rolling vapour, born below the cloud and carried sideways in the wind.
            float radius=StormSize*u*swell;
            if(fade>=1 && Rand()<Time.deltaTime*28f){
                var p=at+R*(Rand(-.48f,.48f)*radius)-U*Rand(0,.24f*radius);
                Smoke(p,1,.07f*u,.52f*radius,.98f*radius,.56f,C(28,35,85,132),C(70,101,168,0),0,.23f);
                var rain=New(Sprite.Streak,p,.16f*u,.07f*u,.34f,VoltColors[9].edge,Clear(VoltColors[9].haze));
                rain.face=Face.Velocity;rain.vel=(-U*2.4f+R*.47f)*u;rain.trail=.12f;
                rain.gravity=2.2f;rain.heat=.44f;rain.layer=2;Add(rain);
            }
            stickers.Add(new Decal2{art=Sticker.ThunderCloud,pos=at,height=radius*.84f,
                life=1,once=true,veil=1-.36f*fade});
            // Now and then something stirs inside it.
            if(fade>=1 && Rand()<Time.deltaTime*1.6f){
                var p=at+R*(Rand(-.6f,.6f)*u)-U*(Rand(.1f,.4f)*u);
                Filament(VoltColors[9],p,p+R*(Rand(-.5f,.5f)*u)-U*(Rand(.2f,.5f)*u),.43f*u,0,.12f);
            }
        }
        // Both strikes resolve together when the turn-end cue returns.
        internal void StormStrike(Vector3 cloud,Vector3[] feet,float u)
        {
            needsTick=true;
            StormAt=cloud;
            for(int i=0;i<feet.Length;i++){
                var body=feet[i]+U*(.3f*u);
                // Separate the origins even when both random strikes picked the same enemy.
                float side=feet.Length==1?0:i==0?-1:1;
                Stroke(cloud,StormSize*u,body,feet[i],1.3f*u,StormTime,u,side);
            }
            Shake(StormTime,.05f);
        }

        // The gem bolt: a length of lightning racing to its target with a knot at its head.
        void VoltMissile(Vector3 from,Vector3 at,float size,float u,int seed)
        {
            needsTick=true;
            ArcNow(from,at,.08f*u*size,u,seed,1,.17f);
            Glow(at,.68f*u*size,.2f*u*size,.068f,BoltMid,0);
            if(Rand()<Time.deltaTime*26)Spray(at,2,2.5f*u,.24f,BoltWhite,BoltMid,0,4,3,.034f*u);
        }
    }
}
