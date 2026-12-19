using UnityEngine;

namespace SevenBells
{
    // Light spells. Light does not grow, burn or flow: it is simply there, in straight lines, and gone.
    // This is the school that shields, heals and judges, and no two of the ten do it the same way: arrows for
    // the weakest, a ball of light whose light comes home, a beam on the strongest, a seal pressed onto one,
    // a spear made of what the gate has borne, swords for everyone already half down, one sword that goes
    // through them in turn, a thrown shield, a wave that leaves the gate blessed, and a star over the field.
    // u is the width of one tile; k is u scaled to the cast.
    internal sealed partial class ClassicVfx
    {
        // Where the star of a holy nova hangs, kept from the cast that raised it for the blades that follow.
        Vector3 novaSun;

        // The flare has a brief hot core and a longer tail of drifting gold dust.
        void Flare(Vector3 at,float size,float when,int stars=4,float fps=20)
        {
            float life=6/fps;
            Glow(at,.45f*size,1.53f*size,life,C(255,188,69,161),when,.34f,1);
            var ray=New(Sprite.Flare,at,1.68f*size,.42f*size,life*.78f,C(255,233,166,187),Clear(Gold));
            ray.age=-when;ray.rot=Rand(-12,12);ray.layer=2;ray.soft=1;ray.heat=1;Add(ray);
            Glint(at,size*.73f,when,fps);
            if(stars==0)return;
            Spray(at,stars*2,3.8f*size,.55f,C(255,234,161,188),GoldDeep,when,2.8f,2,.046f*size,.2f,3);
            for(int i=0;i<stars*2;i++){
                var dir=Fan(.17f);
                var star=New(i%3==0?Sprite.Glow:Sprite.Star,at+dir*Rand(.09f,.4f)*size,Rand(.17f,.42f)*size,.04f*size,
                    Rand(.46f,.87f),i%3==0?HolyWhite:Gold,Clear(GoldDeep));
                star.age=-when-Rand(.04f,.24f);star.vel=dir*(Rand(.9f,2.6f)*size);
                star.drag=1.75f;star.gravity=1.2f;star.spin=Rand(-175,175);star.fadeIn=.055f;
                star.hold=.46f;star.grow=1.8f;star.flicker=.45f;star.heat=.62f;star.soft=.62f;star.bright=1.14f;star.layer=2;Add(star);
            }
        }

        void Glint(Vector3 at,float size,float when,float fps=16)
        {
            var q=New(Sprite.Star,at,size,.04f*size,5/fps,HolyWhite,Clear(Gold));
            q.age=-when;q.rot=Rand(-16,16);q.spin=Rand(68,152);q.heat=.79f;q.layer=2;q.bright=1.08f;Add(q);
        }

        void Halo(Vector3 at,float size,float when,float life=.28f,bool floor=false,float grow=6f)
        {
            float span=size*(1+grow*life);
            if(floor){Ring(at,size,span,life,Gold,when);return;}
            var q=New(Sprite.Shock,at,size,span,life,HolyWhite,Clear(Gold));
            q.age=-when;q.heat=.8f;q.erode1=.5f;q.flow=.2f;q.spin=60;q.layer=2;Add(q);
        }

        // The head moves with the projectile. Dust and afterimages start as it passes.
        void RadiantTrail(Vector3 a,Vector3 b,float k,float at,float time,Color32 tint)
        {
            var d=b-a;
            if(time<=0 || d.sqrMagnitude<.0001f)return;
            var core=New(Sprite.Streak,a,.42f*k,.32f*k,time,HolyWhite,tint);
            core.age=-at;core.vel=d/time;core.face=Face.Velocity;core.length=1.55f*k;
            core.heat=.75f;core.layer=2;core.bright=1.1f;Add(core);
            var glow=tint;glow.a=174;
            var light=New(Sprite.Glow,a,.92f*k,1.32f*k,time,glow,glow);
            light.age=-at;light.vel=d/time;light.heat=.4f;light.soft=1;Add(light);
            int count=2*Mathf.Clamp(Mathf.CeilToInt(d.magnitude/k*2),3,12);
            for(int i=0;i<count;i++){
                float f=(i+Rand())/count;
                var p=a+d*f;
                bool sparkle=Rand()<.35f;
                var dust=New(sparkle?Sprite.Star:Sprite.Glow,p+Disc(.14f*k),Rand(.15f,.42f)*k,.05f*k,
                    Rand(.29f,.61f),sparkle?HolyWhite:tint,Clear(tint));
                dust.age=-(at+time*f);dust.vel=Disc(1.8f*k)+U*.36f*k;dust.spin=Rand(-170,170);
                dust.flicker=Rand(.2f,.68f);dust.heat=.51f;dust.soft=.67f;dust.layer=2;
                dust.turb=3;dust.grow=1.74f;dust.bright=1.05f;dust.hold=.31f;Add(dust);
                if(i%2==0){
                    var shaft=New(Sprite.Beam,a+d*(i/(float)count),.22f*k,.035f*k,.25f,tint,Clear(tint));
                    shaft.face=Face.Upright;shaft.axis=d;shaft.length=d.magnitude*2/count;
                    shaft.age=-(at+time*(i+1)/count);shaft.soft=.65f;shaft.flow=.26f;shaft.heat=.53f;
                    shaft.hold=.28f;shaft.layer=2;Add(shaft);
                }
            }
        }

        void HolySpell(int form,Vector3 start,Vector3 end,Vector3 body,float k,float u,float delay,float travel,bool primary)
        {
            float hit=delay+travel;
            bool flies=travel>.02f;
            switch(form){
                case 0:                            // 빛의 화살: an arrow of light, dead straight; the line it drew hangs in the air behind it and glints run down it
                    if(flies){
                        RadiantTrail(start,end,k,delay,travel,Gold);
                    }
                    Flare(end,(primary?1.51f:1.23f)*k,hit,primary?4:2);
                    if(primary)Shake(hit,.02f);
                    return;
                case 1:{                           // 치유의 빛: a ball of light goes out and bursts in a cross of rays; the light it struck out of them comes home to the gate
                    if(flies){
                        var from=start+U*(.3f*u);
                        RadiantTrail(from,body,k,delay,travel,HealGreen);
                    }
                    for(int i=0;i<4;i++){
                        var dir=i==0?R:i==1?-R:i==2?U:-U;
                        var beam=New(Sprite.Beam,body,.24f*u,.01f*u,.32f,C(147,255,179,205),Clear(HealGreen));
                        beam.age=-hit;beam.face=Face.Upright;beam.axis=dir;beam.length=1.12f*u;
                        beam.layer=2;beam.heat=.43f;beam.flow=.3f;Add(beam);
                    }
                    Flare(body,1.44f*k,hit,3);
                    Halo(end,.7f*k,hit,.3f,true);
                    var home=start+U*(.55f*u);
                    for(int i=0;i<12;i++){
                        var p=body+Disc(.45f*k);
                        float time=Rand(.32f,.4f);
                        var q=New(i%3==1?Sprite.Glow:Sprite.Streak,p,Rand(.24f,.41f)*k,.21f*k,time,HealGreen,Clear(HealLight));
                        q.age=-(hit+.1f+i*.02f);q.vel=(home+Disc(.16f*u)-p)/time;q.face=Face.Velocity;
                        q.hold=.8f;q.fadeIn=.045f;q.trail=i%3==1?.016f:.067f;q.layer=2;q.heat=.56f;Add(q);
                    }
                    Glow(home,.6f*u,2.1f*u,.62f,HealGreen,hit+.42f);
                    Motes(home,16,.6f*u,.13f*u,.74f,HealLight,HealGreen,hit+.42f,.32f,U*1.9f*u,3);
                    Shake(hit,.04f);
                    return;}
                case 2:{                           // 심판의 빛: a circle draws itself on the floor under the strongest of them, light climbs out of the circle, and the beam comes down into it
                    float draw=Mathf.Clamp(travel,.05f,.3f),set=hit-draw;
                    // Counter-rotating tracery leaves the target visible through the column.
                    Decal(Sprite.Circle,end,2.44f*k,draw+.78f,C(255,190,71,191),set,.9f,.03f,40);
                    Decal(Sprite.Ring,end,1.8f*k,draw+.51f,C(255,218,122,148),set,.8f,.1f,-58);
                    Motes(end,14,.9f*k,.085f*k,.42f,HolyWhite,Gold,set,draw,U*2.4f*k,3);
                    HolyBeam(end,.66f*k,delay,hit);
                    return;}
                case 3:{                           // 낙인: a needle of light finds it, and a seal is pressed onto it from above and burns there (the mark it leaves is the battlefield's)
                    float snap=Mathf.Min(travel,.07f),lit=hit-snap;
                    const float press=.12f;
                    if(flies){
                        RadiantTrail(start,end,.74f*k,lit,snap,Gold);
                        Glint(start,.8f*u,delay);
                    }
                    // The seal contracts to the size of the lasting mark without obscuring it.
                    var seal=New(Sprite.Circle,end,1.94f*k,.84f*k,press+.15f,C(255,178,44,202),Clear(GoldDeep));
                    seal.age=-hit;seal.spin=-128;seal.hold=.43f;seal.soft=.31f;seal.add=.52f;seal.layer=2;Add(seal);
                    for(int j=0;j<4;j++){
                        var axis=j==0?R:j==1?-R:j==2?U:-U;
                        var dash=New(Sprite.Streak,end+axis*(1.11f*k),.28f*k,.14f*k,press,Gold,Clear(GoldDeep));
                        dash.age=-hit;dash.vel=-axis*(.73f*k/press);dash.length=.51f*k;dash.face=Face.Velocity;
                        dash.hold=.62f;dash.layer=2;Add(dash);
                    }
                    Flare(end,1.18f*k,hit+press,3);
                    Orbit(end,10,.61f*k,.52f,Gold,hit);
                    if(primary)Shake(hit+press,.035f);
                    return;}
                case 4:{                           // 응징의 빛: what the gate has borne is gathered up out of it into a spear over the gate, and thrown at the nearest of them
                    PrepareStickers();needsTick=true;
                    float cast=Mathf.Max(.08f,travel),throwTime=Mathf.Min(.1f,cast*.4f),gather=cast-throwTime,loose=hit-throwTime;
                    // Leave room for a forward throw even if the foe is already at the gate.
                    var hand=start+U*Mathf.Min(.6f*u,.45f*Vector3.Dot(end-start,U));
                    var dir=Facing(end-hand);
                    float reach=Vector3.Dot(end-hand,dir);
                    float h=Mathf.Min(2.1f*k,1.65f*reach);
                    float rot=Bearing(dir);
                    var into=end-dir*(h*.3f);
                    // Thrown, then forming: the later picture is drawn under the earlier.
                    stickers.Add(new Decal2{art=Sticker.Spear,pos=hand,vel=(into-hand)/throwTime,height=h,age=-loose,life=throwTime,fade=.03f,rot=rot,veil=.13f});
                    stickers.Add(new Decal2{art=Sticker.Spear,pos=hand,height=h,age=-(loose-gather*.6f),life=gather*.6f,pop=gather*.5f,fade=.001f,rot=rot,flash=1});
                    Gather(hand-U*.35f,18,1.4f*u,gather,Gold,loose-gather);
                    Glow(hand,1.6f*k,.5f*k,gather,Gold,loose-gather);
                    Orbit(hand,13,.47f*k,gather+.23f,HolyWhite,loose-gather);
                    Halo(start+U*(.1f*u),.8f*u,loose-gather,.36f,true,4f);
                    RadiantTrail(hand,end,1.11f*k,loose,throwTime,GoldDeep);
                    Skim(end,15,6f*k,.35f,HolyWhite,Gold,hit);
                    Flare(end,1.8f*k,hit,5);
                    Halo(end,.45f*u,hit,.32f,false,5f);
                    Shake(hit,.055f);
                    return;}
                case 5:{                           // 단죄: over every one that is already half down, swords of light come out of the air in a ring, one after another, hang there pointing in, and are driven in all at once
                    PrepareStickers();needsTick=true;
                    int blades=primary?6:5;
                    const float stab=.06f;
                    float h=.78f*k,strike=hit-stab,phase=Rand(0,6.2832f);
                    for(int i=0;i<blades;i++){
                        float a=phase+i*6.2832f/blades;
                        var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                        // The hilt points out; the picture's middle is half a sword behind its point.
                        Vector3 hang=body+dir*(.5f*k+h*.5f),home=body+dir*(.08f*k+h*.5f);
                        float shows=Mathf.Min(strike-.02f,delay+Mathf.Max(0,strike-delay)*.8f*i/blades),rot=Bearing(dir);
                        float lightTime=Mathf.Max(.04f,hit-shows);
                        var aura=New(Sprite.Glow,hang,1.04f*k,.67f*k,lightTime,C(255,193,92,178),Clear(GoldDeep));
                        aura.age=-shows;aura.fadeIn=.055f;aura.hold=.78f;aura.soft=.86f;aura.heat=.45f;Add(aura);
                        var cut=New(Sprite.Streak,hang,.42f*k,.14f*k,stab,HolyWhite,Gold);
                        cut.age=-strike;cut.vel=(body-hang)/stab;cut.face=Face.Velocity;cut.length=.9f*k;
                        cut.layer=2;cut.heat=1;Add(cut);
                        stickers.Add(new Decal2{art=Sticker.LightSword,pos=hang,vel=(home-hang)/stab,height=h,age=-strike,life=stab,fade=.001f,rot=rot});
                        stickers.Add(new Decal2{art=Sticker.LightSword,pos=hang,height=h,age=-shows,life=Mathf.Max(.01f,strike-shows),pop=.1f,fade=.001f,rot=rot,veil=.34f});
                        Glint(hang+dir*(h*.35f),.5f*k,shows,18);
                    }
                    Flare(body,1.46f*k,hit,primary?5:2);
                    Halo(end,.7f*k,hit,.3f,true);
                    Shake(hit,primary?.06f:.03f);
                    return;}
                case 6:{                           // 빛의 검: one sword of light, point first. It goes through the nearest of them and on to the next, for as long as the blow lasts; each it passes is left cut
                    PrepareStickers();needsTick=true;
                    float h=1.3f*k;
                    var from=primary?start+U*(.3f*u):start;
                    var dir=flies?Facing(end-from):U;
                    // What is left hanging where it went through.
                    stickers.Add(new Decal2{art=Sticker.LightSword,pos=end,height=h,age=-hit,life=.115f,fade=.11f,veil=.28f,rot=Bearing(dir)+180});
                    if(flies){
                        // The point is the bottom of the picture, so it flies turned about.
                        stickers.Add(new Decal2{art=Sticker.LightSword,pos=from,vel=(end-from)/travel,height=h,age=-delay,life=travel,pop=primary?.08f:0,fade=.001f,aim=true,rot=180});
                        RadiantTrail(from,end,(primary?1.11f:.85f)*k,delay,travel,Gold);
                        var blade=New(Sprite.Rays,from,1.05f*k,1.48f*k,travel,C(248,185,59,132),C(255,217,124,161));
                        blade.age=-delay;blade.vel=(end-from)/travel;blade.spin=235;blade.heat=.85f;blade.layer=2;Add(blade);
                        if(primary)Glint(from,.7f*u,delay,18);
                    }
                    var cut=New(Sprite.Slash,end,.9f*k,2.1f*k,.28f,HolyWhite,Clear(GoldDeep));
                    cut.age=-hit;cut.rot=Bearing(dir)+Rand(-12,12);cut.spin=75;cut.layer=2;
                    cut.heat=1;cut.erode1=.52f;Add(cut);
                    cut.age-=.07f;cut.spin=-115;cut.rot+=55;cut.size1=2.24f*k;cut.c0=C(255,188,71,170);Add(cut);
                    Flare(end,1.25f*k,hit,3);
                    if(primary)Shake(hit,.03f);
                    return;}
                case 7:{                           // 신성 보호막: the shield is thrown spinning like a discus, rings off the nearest of them and springs back; it comes to stand at the gate as form 10
                    PrepareStickers();needsTick=true;
                    const float spin=-900;
                    float size=.94f*k;
                    if(flies){
                        var from=start+U*(.3f*u);
                        var ward=start+U*(.95f*k);
                        stickers.Add(new Decal2{art=Sticker.Aegis,pos=from,vel=(body-from)/travel,height=size,age=-delay,life=travel,pop=.06f,fade=.001f,spin=spin,hop=.16f,veil=.19f});
                        RadiantTrail(from,body,1.08f*k,delay,travel,C(133,222,255));
                        // Return to the centre of the unfolding ward instead of stalling beside the enemy.
                        const float back=.25f;
                        var disc=New(Sprite.Ring,body,.88f*k,.39f*k,back,C(144,221,255,202),Clear(Gold));
                        disc.age=-hit;disc.vel=(ward-body)/back;disc.soft=.53f;disc.hold=.67f;disc.layer=2;Add(disc);
                        RadiantTrail(body,ward,.61f*k,hit,back,C(137,216,255));
                    }
                    Flare(body,1.46f*k,hit,4);
                    Halo(body,.6f*k,hit,.24f,false,7f);
                    Shake(hit,.04f);
                    return;}
                case 8:{                           // 축복: a ring of light opens at the gate and wave after wave rolls up the lane over lit floor; it breaks on the first one it meets (the blessing it leaves at the gate is the battlefield's)
                    PrepareStickers();needsTick=true;
                    var lift=U*(.3f*u);
                    if(flies){
                        Halo(start+U*(.1f*u),.9f*u,delay,.4f,true,5f);
                        for(int j=0;j<3;j++){
                            float lag=j*.063f,size=(1.04f-.16f*j)*u;
                            var wave=New(Sprite.Slash,start+lift,size*1.24f,size*1.78f,travel,Gold,Clear(HolyWhite));
                            wave.age=-(delay+lag);wave.vel=(end-start)/travel;wave.rot=Bearing(Facing(end-start));
                            wave.layer=2;wave.heat=.61f;wave.hold=.64f;wave.flow=.27f;Add(wave);
                            var side=Vector3.Cross(lens.transform.forward,Facing(end-start));
                            for(int s=-1;s<=1;s+=2){
                                var edge=New(Sprite.Streak,start+lift+side*(s*.41f*size),.28f*size,.08f*size,
                                    travel,C(255,216,106,176),Clear(Gold));
                                edge.vel=(end-start+side*(s*.21f*size))/travel;edge.age=wave.age;edge.face=Face.Velocity;
                                edge.hold=.6f;edge.trail=.067f;edge.layer=2;Add(edge);
                            }
                        }
                        RadiantTrail(start+lift,body,k,delay,travel,Gold);
                        Motes(start+lift,14,.7f*u,.13f*u,.66f,HolyWhite,Gold,delay,.3f,U*1.7f*u,4);
                    }
                    Flare(body,1.7f*k,hit,4);
                    Sparkles(body,12,.52f*k,hit,.19f,k);
                    if(primary)Shake(hit,.03f);
                    return;}
                case 9:{                           // 홀리 노바: light gathers into a star over the first of them; it bursts, and a blade of light goes out from it to every one on the field
                    PrepareStickers();needsTick=true;
                    if(primary || novaSun==Vector3.zero){
                        // Near the back line the header would hide the star. Let
                        // it hover on the gate side and fire back at the same targets.
                        bool rear=Vector3.Dot(BackLine-body,U)<1.25f*u;
                        novaSun=body+U*((rear?-1.25f:1.25f)*u);
                    }
                    if(primary){
                        float grows=Mathf.Max(.05f,travel*.7f);
                        var star=New(Sprite.Rays,novaSun,.5f*u,2.9f*u,grows+.55f,HolyWhite,Clear(Gold));
                        star.age=-(hit-grows);star.fadeIn=grows;star.spin=-170;star.flow=.2f;
                        star.heat=1;star.layer=2;star.erode1=.5f;Add(star);
                        if(flies)Gather(novaSun-U*.35f,24,1.8f*u,travel,Gold,delay);
                        // A thin expanding rim carries the sunburst. Leave space between the spokes.
                        var rim=New(Sprite.Shock,novaSun,.57f*u,4.8f*u,.37f,C(255,209,94,172),Clear(GoldDeep));
                        rim.age=-hit;rim.spin=58;rim.flow=.32f;rim.erode1=.58f;rim.soft=.62f;rim.layer=2;Add(rim);
                        Warp(novaSun,.8f*u,5.5f*u,.34f,.4f,Gold,hit);
                        Shake(hit,.09f);
                        Spray(novaSun,23,7f*u,.68f,C(255,210,99,176),Gold,hit,1,2,.04f*u);
                    }
                    float run=Mathf.Min(travel,.07f);
                    RadiantTrail(novaSun,body,.65f*k,hit-run,run,Gold);
                    Flare(body,1.24f*k,hit,2);
                    Halo(end,.6f*k,hit,.3f,true,5f);
                    return;}
                case 10:{                          // the shield at the gate: a ring of light opens on the floor, the shield stands up in it and its wings unfold
                    PrepareStickers();needsTick=true;
                    var stand=end+U*(.95f*k);
                    float h=1.75f*k;
                    Shield(stand-U*.75f,.77f*k,delay);
                    Orbit(stand,16,.86f*k,.78f,Gold,delay+.1f);
                    stickers.Add(new Decal2{art=Sticker.Ward0,frames=4,fps=11,pos=stand,height=h,age=-(delay+.06f),life=.9f,pop=.14f,fade=.32f,veil=.25f});
                    for(int i=0;i<5;i++){
                        float a=.5f+i*.55f;
                        Glint(stand+R*(Mathf.Cos(a)*1.15f*k)+U*(Mathf.Sin(a)*.9f*k),Rand(.45f,.7f)*k,delay+.3f+i*.08f);
                    }
                    return;}
                default:                           // a plain arrow of the school
                    if(flies){
                        RadiantTrail(start,end,.9f*k,delay,travel,Gold);
                    }
                    Flare(end,1.15f*k,hit,3,22);
                    return;
            }
        }

        // The gem bolt: an arrow of light and the line it draws.
        void HolyMissile(Vector3 from,Vector3 at,float rot,float size,float u)
        {
            needsTick=true;
            float k=u*size;
            TailNow(4,from,at,.04f*k,u);
            Glow(at,.75f*k,.13f*k,.08f,Gold,0);
            var arrow=New(Sprite.Streak,at,.31f*k,.12f*k,.054f,HolyWhite,Clear(Gold));
            arrow.rot=rot;arrow.stretch=3.8f;arrow.layer=2;arrow.heat=1;Add(arrow);
            if(Rand()<Time.deltaTime*35)Sparkles(at,1,.1f*k,0,0,.72f*k);
        }
    }
}
