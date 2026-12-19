using UnityEngine;

namespace SevenBells
{
    // Nature spells. Little here is thrown as a finished thing: vines grow, wind and are hauled tight,
    // roots tear up through the floor, flowers open, leaves and petals turn over on the air, spores
    // swell and hang, venom spatters and goes on bubbling.
    // This is the school that poisons, traps and drains, and no two of the ten do it the same way: darts piled
    // onto one, a bramble that leaves a snare, a vine that drinks, a seed that opens a turn later, a burst of
    // spores, two fangs, a cloud over the back row, a hedge before the gate, a storm of petals that opens
    // out in a spiral, and the whole field in leaf. u is the width of one tile; k is u scaled to the cast.
    internal sealed partial class ClassicVfx
    {
        // How much shorter a length on the floor looks when it runs away from the lens than when it runs across.
        float FloorFlat=>Mathf.Max(.2f,Vector3.Dot(FloorAway,U));
        // A line on the floor looks thinner the more it runs across the view. This is the width that makes it look `w` wide.
        float FloorWidth(Vector3 a,Vector3 b,float w)
        {
            var d=Vector3.ProjectOnPlane(b-a,Vector3.up);
            if(d.sqrMagnitude<.000001f)return w;
            var side=Vector3.Cross(Vector3.up,d.normalized);
            float x=Vector3.Dot(side,FloorAcross),y=Vector3.Dot(side,FloorAway)*FloorFlat;
            return w/Mathf.Max(.3f,Mathf.Sqrt(x*x+y*y));
        }
        // The way a direction in the world points on the screen.
        Vector3 Facing(Vector3 v)
        {
            var seen=Vector3.ProjectOnPlane(v,lens.transform.forward);
            return seen.sqrMagnitude<.000001f?U:seen.normalized;
        }
        // The turn that sets the top of a picture along a direction: in the air, and lying on the floor.
        float Bearing(Vector3 v)=>Mathf.Atan2(-Vector3.Dot(v,R),Vector3.Dot(v,U))*Mathf.Rad2Deg;
        float FloorBearing(Vector3 v)=>Mathf.Atan2(-Vector3.Dot(v,FloorAcross),Vector3.Dot(v,FloorAway))*Mathf.Rad2Deg;

        static readonly Color32 PollenGold=C(255,234,124),VenomGlow=C(233,147,255),PetalLight=C(255,192,212),PetalDeep=C(218,40,107);

        // Wind lifts the little blades first. They lose speed, tumble, and drift down under their own weight.
        Particle WildBlade(Vector3 at,float size,float when,float life,bool petal)
        {
            var tint=petal?(Rand()<.45f?PetalLight:C(255,92,143)):(Rand()<.45f?LeafLight:LeafMid);
            var q=New(Sprite.Leaf,at,size,size*.68f,life,tint,Clear(petal?PetalDeep:LeafDeep));
            q.age=-when;q.fadeIn=.025f;q.hold=.48f;q.spin=Rand(-560,560);q.stretch=petal?Rand(.48f,.8f):Rand(.86f,1.3f);
            q.flip=Rand()<.5f;q.soft=.14f;q.erode1=.36f;q.add=.11f;q.heat=.25f;
            return q;
        }
        void Leaves(Vector3 at,int n,float size,float reach,float when,float life=.55f,bool petal=false)
        {
            for(int i=0;i<n;i++){
                float a=(i+Rand(0,.8f))*6.2832f/n;
                var q=WildBlade(at+Disc(.22f*size),size*Rand(.8f,1.5f),when+Rand(0,.04f),life*Rand(.84f,1.24f),petal);
                q.vel=(R*Mathf.Cos(a)+U*(Mathf.Sin(a)+.55f))*(Rand(1f,1.85f)*reach/life);
                q.drag=2.4f;q.gravity=3.4f*reach/(life*life);q.turb=5*reach;Add(q);
            }
        }
        void Petals(Vector3 at,int n,float size,float reach,float when,float life=.6f)
        {
            Leaves(at,n,size,reach,when,life,true);
        }
        void Pollen(Vector3 at,int n,float u,float when)
        {
            Motes(at,n,.4f*u,.09f*u,.8f,PollenGold,LeafLight,when,.22f,U*(.85f*u),3f*u);
        }
        // Keep the centre of the wake on the flight path. The motes get their sideways kick
        // after release so there is no gap between the leading point and the vapour behind it.
        void WildWake(Vector3 from,Vector3 to,float delay,float time,float u,bool venom=false,float bow=0,bool fang=false)
        {
            var path=to-from;
            var side=Vector3.Cross(lens.transform.forward,path).normalized;
            var deep=venom?C(84,15,148):C(15,124,68);
            var tint=venom?C(160,55,220,151):C(81,207,72,143);
            float phase=Rand(0,6.28f);
            int count=Mathf.Clamp(Mathf.CeilToInt(path.magnitude/u*5),8,32);
            for(int i=0;i<count;i++){
                float f=i/(float)count,when=delay+time*f,a=phase+f*11;
                var pos=from+path*f+side*(4*bow*f*(1-f));
                var tangent=path+side*(4*bow*(1-2*f));
                var dir=Facing(tangent);
                float width=Rand(.57f,.94f)*u;
                var cloud=New(Sprite.Smoke,pos,.34f*u,width,Rand(.29f,.45f),tint,Clear(deep));
                cloud.age=-when;cloud.vel=side*(Mathf.Sin(a)*.72f*u);cloud.spin=Rand(-160,160);cloud.add=.13f;
                cloud.erode1=.6f;cloud.soft=.38f;cloud.flow=.75f;cloud.drag=2;cloud.turb=2*u;Add(cloud);
                float turn=(i%2==0?1:-1)*Mathf.Cos(a);
                var hot=venom?C(231,150,255,186):C(244,232,117,193);
                var q=New(i%4==1?Sprite.Streak:Sprite.Glow,pos+Disc(.11f*u),Rand(.16f,.36f)*u,.06f*u,Rand(.26f,.56f),hot,Clear(deep));
                q.age=-when;q.vel=(side*(turn*Rand(1.2f,2.7f))+dir*Rand(.2f,1.6f))*u;
                q.turb=4*u;q.drag=2;q.soft=.73f;q.heat=.42f;q.hold=.17f;q.layer=2;q.flicker=.28f;
                if(q.sprite==Sprite.Streak){q.face=Face.Velocity;q.trail=.115f;}
                Add(q);
                if(!venom && i%3==0){
                    var leaf=WildBlade(pos,Rand(.3f,.52f)*u,when,.56f,false);
                    leaf.vel=(dir+side*(Mathf.Cos(a)*2.3f))*u;leaf.spin=Rand(-560,560);leaf.turb=5*u;leaf.drag=2;Add(leaf);
                }
                if(!fang)continue;
                // Short segments of the fang follow the local tangent of the curve. Their tips
                // meet the target together; their thicker bases dissolve into the wake.
                var blade=New(Sprite.Thorn,pos-dir*(.37f*u),.62f*u,.21f*u,.075f,C(234,192,255,220),Clear(Violet));
                blade.age=-when;blade.face=Face.Velocity;blade.vel=tangent/time;
                blade.length=.89f*u;blade.drag=13;blade.hold=.26f;blade.add=.14f;blade.soft=.25f;blade.flip=bow<0;Add(blade);
            }
        }

        // Wisps cradle a smaller seed. They converge as the seed arrives and then break outward.
        void SporeFlight(Vector3 from,Vector3 to,float delay,float time,float u,bool venom)
        {
            WildWake(from,to,delay,time,u,venom);
            if(time<=0)return;
            var hot=venom?C(230,143,255,160):C(255,223,115,172);
            var velocity=(to-from)/time;
            var core=New(Sprite.Glow,from,.57f*u,1.08f*u,time,hot,hot);
            core.age=-delay;core.vel=velocity;core.layer=2;core.soft=1;core.heat=.34f;core.fadeIn=.05f;Add(core);
            for(int i=0;i<9;i++){
                float a=(i+Rand(-.25f,.25f))*6.2832f/9;
                var offset=(R*Mathf.Cos(a)+U*Mathf.Sin(a))*(Rand(.22f,.49f)*u);
                var drift=Vector3.Cross(lens.transform.forward,offset);
                var color=venom?C(137,54,195,171):C(133,196,55,178);
                var mist=New(Sprite.Smoke,from+offset,.21f*u,Rand(.54f,.96f)*u,time,color,color);
                mist.age=-delay;mist.vel=velocity+(drift*.63f-offset*.6f)/time;mist.spin=Rand(-110,110);
                mist.add=.12f;mist.flow=.64f;mist.fadeIn=.055f;mist.soft=.45f;Add(mist);
                if(venom || i%2==0)continue;
                var hull=WildBlade(from+offset,.43f*u,delay,time,false);
                hull.vel=velocity+(drift*.72f-offset*.5f)/time;hull.hold=.87f;hull.heat=.09f;Add(hull);
            }
        }

        // Venom bursts into heavy drops while the violet vapour above them keeps rising.
        void Splat(Vector3 at,float size,float when,int leaves=3,float fps=14)
        {
            float life=6f/fps;
            Smoke(at,leaves>0?3:1,.13f*size,.32f*size,.96f*size,life*1.6f,C(126,39,170,147),Clear(Violet),when,.45f*size,.14f);
            Glow(at,.3f*size,1.1f*size,life*.55f,VenomGlow,when);
            for(int i=0;i<4+leaves;i++){
                var q=New(Sprite.Glow,at+Disc(.1f*size),Rand(.12f,.24f)*size,.07f*size,life*Rand(.7f,1.2f),VenomGlow,Clear(Violet));
                q.vel=(Disc(2.3f)+U*1.25f)*size;q.age=-when;q.face=Face.Velocity;q.trail=.055f;
                q.gravity=8.5f*size;q.drag=1.6f;q.hold=.55f;q.add=.15f;q.soft=.2f;q.heat=.6f;Add(q);
            }
            Leaves(at,leaves,.24f*size,.55f*size,when+.02f,.5f);
        }
        void Froth(Vector3 at,float size,float when,float life,Vector3 vel=default)
        {
            var q=New(Sprite.Ring,at,.25f*size,size,life,VenomGlow,Clear(Violet));
            q.age=-when;q.vel=vel;q.turb=6f*size;q.add=.25f;q.hold=.68f;q.soft=.22f;q.erode1=.8f;q.heat=.45f;Add(q);
        }
        // A loop of thorned vine thrown round a body: it closes, bites and lets go.
        void Snare(Vector3 body,float size,float when,float hold)
        {
            PrepareStickers();needsTick=true;
            const float close=.2f;
            stickers.Add(new Decal2{art=Sticker.Snare0,frames=4,fps=4/close,pos=body,height=size,age=-when,life=close+hold,pop=.05f,fade=.08f,sink=.12f,wobble=.16f});
        }
        // Inward thorns brake sharply on contact. Outward thorns flare out of the bramble and fade.
        void Bite(Vector3 at,int n,float size,float reach,float when)
        {
            Barbs(at,n,size,reach,when,.29f,true);
        }
        void Barbs(Vector3 at,int n,float size,float reach,float when,float life=.3f,bool inward=false)
        {
            for(int i=0;i<n;i++){
                float a=(i+Rand(-.3f,.3f))*6.2832f/n;
                var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                var q=New(Sprite.Thorn,at+dir*(reach*(inward?1:.14f)),size,size*1.12f,life*Rand(.86f,1.12f),LeafLight,Clear(LeafDeep));
                q.age=-when;q.vel=dir*(reach*(inward?-12f:Rand(4f,7f)));q.drag=inward?14f:4f;
                q.axis=inward?-dir:dir;q.face=Face.Velocity;q.stretch=1.35f;q.hold=.48f;q.add=.06f;q.soft=.18f;q.heat=.45f;Add(q);
            }
            Glow(at,.22f*reach,1.66f*reach,.24f,LeafLight,when+(inward?.07f:0));
        }
        // The field comes up green from the gate outwards: leaves unfold out of the floor all over it, and are gone again.
        void Overgrow(Vector3 gate,float u,float when,float span)
        {
            PrepareStickers();needsTick=true;
            // The field is as wide as the view; the gate is its near edge.
            var mid=gate+R*Vector3.Dot(lens.transform.position-gate,R);
            float flat=FloorFlat;
            for(int i=0;i<30;i++){
                float up=Rand(.3f,6.8f)*u;
                var p=mid+FloorAcross*(Rand(-3.2f,3.2f)*u)+FloorAway*(up/flat);
                float arrive=when+span*up/(6.8f*u)+Rand(0,.06f);
                Smoke(p,1,.15f*u,.36f*u,1.55f*u,.88f,C(86,198,96,103),Clear(LeafLight),arrive,.36f*u,.23f);
                Leaves(p,2,.29f*u,.46f*u,arrive,.85f);
                Pollen(p,2,u,arrive);
            }
        }

        void WildSpell(int form,Vector3 start,Vector3 end,Vector3 body,float k,float u,float delay,float travel,bool primary)
        {
            float hit=delay+travel;
            bool flies=travel>.02f;
            switch(form){
                case 0:{                           // 독침: a thorn dart, its leaves streaming; it sticks in and shivers, and the venom spatters and goes on bubbling. Every dart of the volley goes into the same one.
                    PrepareStickers();needsTick=true;
                    float h=.96f*k;
                    var dir=flies?Facing(end-start):U;
                    var stuck=end-dir*(h*.33f);
                    // The dart standing in it goes in first so that it is drawn over the venom.
                    stickers.Add(new Decal2{art=Sticker.Stinger,pos=stuck,height=h,age=-hit,life=.21f,fade=.12f,sink=.12f,veil=.22f,rot=Bearing(dir),sway=-.11f,phase=Rand(0,6.28f),wobble=.14f});
                    if(flies){
                        Soar(Sticker.Stinger,1,start,stuck,travel,h,delay,0,-.1f);
                        WildWake(start,stuck,delay,travel,.66f*k,true);
                    }
                    Splat(end,(primary?1.42f:1.12f)*k,hit,primary?3:1);
                    if(primary)Shake(hit,.02f);
                    return;}
                case 1:{                           // 가시 덫: a ball of bramble is bowled up the lane, bounding twice, and flies apart in thorns on the first thing it meets; what is left of it lies in wait on the tile in front (the snare is the battlefield's)
                    PrepareStickers();needsTick=true;
                    const float spin=-640;
                    float roll=Mathf.Max(.05f,travel);
                    float size=.8f*k,turn=Rand(0,360);
                    // The ball as it bursts.
                    Stick(Sticker.Bramble,body,size,hit,.1f,0,.1f,default,turn+spin*roll,spin,0,5f,1);
                    if(flies){
                        var from=start+U*(.3f*u);var mid=Vector3.Lerp(from,body,.55f);
                        float t1=roll*.55f,t2=roll-t1;
                        stickers.Add(new Decal2{art=Sticker.Bramble,pos=from,vel=(mid-from)/t1,height=size*.85f,age=-delay,life=t1,pop=.06f,fade=.001f,rot=turn,spin=spin,hop=.34f});
                        stickers.Add(new Decal2{art=Sticker.Bramble,pos=mid,vel=(body-mid)/t2,height=size*.85f,age=-(delay+t1),life=t2,fade=.001f,rot=turn+spin*t1,spin=spin,hop=.28f});
                        // Where it touches down between bounds, and what is torn off it on the way.
                        var ground=Vector3.Lerp(start,end,.55f);
                        Skim(ground,5,3f*k,.36f,PollenGold,LeafDeep,delay+t1);
                        Leaves(ground+U*(.2f*u),2,.26f*k,.5f*k,delay+t1,.4f);
                        WildWake(from,body,delay,roll,k);
                        Ring(ground,.21f*k,1.32f*k,.27f,LeafLight,delay+t1);
                    }
                    Barbs(body,11,.36f*u,1.25f*k,hit,.3f);
                    Leaves(body,5,.3f*k,1.0f*k,hit,.55f);
                    Shake(hit,.035f);
                    return;}
                case 2:{                           // 생명 흡수: leaves stream to the target and draw its life back to the gate
                    PrepareStickers();needsTick=true;
                    float reach=Mathf.Max(.05f,travel),hold=.08f,taut=.09f,drink=.5f,snap=hit+hold+taut;
                    float bow=(Rand()<.5f?-1:1)*.42f*u;
                    var line=end-start;
                    WildWake(start,end,delay,reach,u,false,bow);
                    WildWake(end,start+U*(.15f*u),snap,.34f,.74f*u);
                    Orbit(end,11,.7f*u,.57f,PetalLight,hit);
                    // The hook it catches hold with.
                    var into=Facing(line-Vector3.Cross(lens.transform.forward,line).normalized*(4*bow));
                    Stick(Sticker.Tendril,end+into*(.12f*u),.55f*u,hit,hold+taut+drink,.1f,.12f,default,Bearing(into),0,.15f);
                    Bite(end,4,.34f*u,.62f*u,hit);
                    Leaves(end,3,.28f*u,.7f*u,hit,.5f);
                    // What it takes: one after another, glowing brighter as they return.
                    var home=start+U*(.15f*u);
                    for(int i=0;i<7;i++){
                        var p=end+Disc(.47f*u);
                        float time=Rand(.29f,.38f);
                        float release=snap+i*.065f;
                        var q=New(Sprite.Glow,p,Rand(.38f,.57f)*u,.62f*u,time,PetalLight,C(130,246,182,209));
                        q.age=-release;q.vel=(home-p)/time;q.soft=1;q.heat=.85f;q.fadeIn=.04f;q.layer=2;Add(q);
                        q.sprite=Sprite.Streak;q.face=Face.Velocity;q.trail=.07f;q.size0=q.size1=.16f*u;Add(q);
                        Glow(home,.25f*u,1.1f*u,.25f,C(125,246,179,136),release+time,.4f);
                    }
                    Pollen(home,9,u,snap+.36f);
                    if(primary)Shake(hit,.03f);
                    return;}
                case 3:{                           // 기생 씨앗: a seed is flicked onto it and takes: it splits, grips, and a shoot comes out. It opens a turn later (BloomBurst); until then the battlefield keeps its mark on the host.
                    PrepareStickers();needsTick=true;
                    if(flies){
                        var from=start+U*(.25f*u);
                        WildWake(from,body,delay,travel,.83f*k);
                        var seed=New(Sprite.Leaf,from,.66f*k,1.08f*k,travel,LeafMid,LeafLight);
                        seed.age=-delay;seed.vel=(body-from)/travel;seed.face=Face.Velocity;seed.add=.04f;seed.soft=.16f;Add(seed);
                        seed.sprite=Sprite.Glow;seed.c0=seed.c1=C(253,209,107,169);seed.add=1;seed.heat=.48f;seed.soft=.85f;seed.layer=2;Add(seed);
                    }
                    // Pollen bursts even on a killing blow. Only a successful Seed cue grows a shoot.
                    Glow(body,.2f*k,1.5f*k,.36f,LeafLight,hit);
                    Pollen(body,9,k,hit+.08f);
                    Bite(body,3,.26f*u,.45f*u,hit+.04f);
                    Leaves(body,3,.26f*k,.7f*k,hit+.1f,.5f);
                    if(primary)Shake(hit,.02f);
                    return;}
                case 4:                            // 포자 폭발: a seed pod is lobbed in and bursts; the cloud of spores it lets out settles over every tile round it
                    if(flies)SporeFlight(start+U*(.2f*u),body,delay,travel,k,false);
                    Ring(end,.3f*u,3.2f*u,.42f,LeafLight,hit);
                    Glow(body,.4f*k,2.2f*k,.35f,PollenGold,hit);
                    // The cloud rolls away first, shedding slower pollen along the edge of its wake.
                    for(int i=0;i<9;i++){
                        float a=(i+Rand(-.24f,.24f))*6.2832f/9;
                        var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                        var q=New(Sprite.Smoke,body,.38f*k,Rand(.95f,1.55f)*u,Rand(.68f,1.1f),C(179,220,63,160),Clear(LeafDeep));
                        q.vel=dir*(3.6f*u);q.drag=2.7f;q.spin=Rand(-105,105);q.fadeIn=.05f;q.hold=.24f;
                        q.age=-hit;q.flow=.85f;q.add=.2f;q.soft=.38f;q.erode1=.62f;q.turb=1.2f*u;Add(q);
                        Pollen(body+dir*(.86f*u),4,u,hit+.18f);
                    }
                    Spray(body,14,5f*u,.6f,PollenGold,LeafLight,hit,4f*u,2.2f,.04f*u);
                    Leaves(body,3,.3f*k,.8f*k,hit,.5f);
                    Shake(hit,.035f);
                    return;
                case 5:{                           // 맹독: two curving fangs close from both flanks a beat apart, leaving crossed cuts
                    PrepareStickers();needsTick=true;
                    var path=end-start;
                    float swing=Mathf.Clamp(.29f*Vector3.ProjectOnPlane(path,lens.transform.forward).magnitude,.4f*u,.98f*u);
                    for(int s=-1;s<=1;s+=2){
                        float lag=s<0?0:.05f;
                        var from=start+R*(s*.18f*u);
                        if(flies)WildWake(from,end,delay+lag,travel,k,true,-s*swing,true);
                        var puncture=New(Sprite.Slash,end,.56f*k,1.57f*k,.19f,VenomGlow,Clear(Violet));
                        puncture.age=-(hit+lag);puncture.rot=Bearing(Facing(path))+s*47;
                        puncture.spin=s*114;puncture.heat=.45f;puncture.erode1=.52f;puncture.layer=2;Add(puncture);
                        Spray(end+R*(s*.12f*k),5,3.5f*k,.38f,VenomGlow,Violet,hit+lag,5f*k,2.2f,.04f*k);
                    }
                    Splat(end,1.55f*k,hit+.09f,4,13);
                    for(int i=0;i<4;i++)
                        Froth(end+R*(Rand(-.3f,.3f)*k)+U*(Rand(-.1f,.2f)*k),Rand(.22f,.32f)*k,hit+.2f+i*.09f,.36f,U*(.55f*k));
                    if(primary)Shake(hit,.03f);
                    return;}
                case 6:                            // the cloud itself is MiasmaRow; what stands under it is spattered and goes on bubbling
                    Splat(body,1.15f*k,hit,0,16);
                    Froth(body+U*(.3f*k)+R*(.15f*k),.26f*k,hit+.15f,.35f,U*(.5f*k));
                    Froth(body+U*(.2f*k)-R*(.2f*k),.22f*k,hit+.28f,.3f,U*(.5f*k));
                    return;
                case 7:                            // the hedge itself is Hedge; this is its whip landing on the nearest of them
                    Bite(body,5,.34f*u,.62f*u,hit);
                    Barbs(body,6,.3f*u,.9f*k,hit+.05f,.28f);
                    Leaves(body,4,.3f*k,.9f*k,hit,.5f);
                    Shake(hit,.035f);
                    return;
                case 8:{                           // 꽃잎 폭풍: petals stream out to the first of them and a storm winds up there; it opens out over the field in a spiral, and everyone its arms reach is cut
                    PrepareStickers();needsTick=true;
                    float turn=Vector3.Dot(end-start,R)>0?-1:1;
                    if(primary){
                        if(flies){
                            for(int j=0;j<11;j++){
                                float lag=Mathf.Min(travel*.55f,j*.012f),run=travel-lag;
                                var p=start+Disc(.36f*u);
                                var q=WildBlade(p,Rand(.2f,.45f)*u,delay+lag,run,true);
                                q.vel=(end-p)/run;q.spin=turn*Rand(480,820);q.turb=3f*u;Add(q);
                            }
                            Streak(PetalTone,start,end,travel,.05f*u,delay,.1f,u,.2f*u*turn);
                        }
                        // The eye turns as it releases three streams. The same wind bends the petals and the fine luminous dust.
                        for(int j=0;j<45;j++){
                            float lag=(j/3)*.019f,a=j%3*2.094f+turn*lag*10f+Rand(-.15f,.15f);
                            var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                            var tangent=Vector3.Cross(lens.transform.forward,dir)*turn;
                            var q=WildBlade(end+dir*(.22f*u),Rand(.25f,.57f)*u,hit+lag,3.3f/PetalSpeed*Rand(.8f,1.12f),true);
                            q.vel=(dir+tangent*.48f)*(PetalSpeed*u*Rand(.8f,1.12f));
                            q.center=end;q.pull=8;q.swirl=-turn*20;q.drag=.75f;q.turb=3f*u;Add(q);
                            if((j&1)==0){
                                q.sprite=Sprite.Glow;q.size0=.2f*u;q.size1=.07f*u;q.vel*=.84f;q.c0=PetalLight;
                                q.layer=2;q.add=1;q.stretch=1;q.heat=.8f;q.soft=1;q.flicker=.45f;Add(q);
                            }
                        }
                        Glow(end,.45f*u,2.1f*u,.39f,PetalLight,hit);
                        Leaves(end,4,.28f*u,1.2f*u,hit,.5f);
                        Shake(hit,.03f);
                    }else if(delay>.02f){
                        // Send an arm of the same spiral all the way to this target. It must arrive even
                        // when the target is beyond the central flurry, or follows a more distant hit.
                        var delta=end-start;
                        float dx=Vector3.Dot(delta,R),dy=Vector3.Dot(delta,U);
                        float radius=Mathf.Sqrt(dx*dx+dy*dy),core=.15f*u;
                        for(int j=0;j<2 && radius>core;j++){
                            float run=delay*(1-j*.09f),whirl=260+32*j;
                            float a=Mathf.Atan2(dy,dx)-whirl*run*Mathf.Deg2Rad;
                            stickers.Add(new Decal2{art=Sticker.Petal0,frames=4,fps=15,loop=true,pos=start,
                                arm=(R*Mathf.Cos(a)+U*Mathf.Sin(a))*core,whirl=whirl,fling=(radius/core-1)/run,
                                height=(.3f-.07f*j)*u,age=-(hit-run),life=run,pop=.04f,fade=.02f,spin=280});
                        }
                    }
                    // The cuts: two petals go through it edge on, one each way.
                    for(int i=0;i<2;i++){
                        float a=(i==0?.45f:-.45f)+Rand(-.15f,.15f),way=i==0?1:-1;
                        var dir=R*(way*Mathf.Cos(a))+U*Mathf.Sin(a);
                        Vector3 from=end-dir*(.75f*k),to=end+dir*(.75f*k);
                        float when=hit+i*.06f;
                        var q=New(Sprite.Streak,from,.32f*k,.19f*k,.13f,PetalLight,Clear(PetalDeep));
                        q.age=-when;q.face=Face.Velocity;q.vel=(to-from)/.1f;q.layer=2;q.trail=.06f;q.hold=.58f;q.heat=.85f;Add(q);
                    }
                    Petals(end,5,.36f*k,.9f*k,hit+.08f,.6f);
                    return;}
                case 9:{                           // 자연의 분노: the whole field comes up green; leaves race to each foe and scatter into thorns and petals
                    var root=Feet(start);
                    Barbs(body,primary?8:5,Rand(.43f,.58f)*k,.95f*k,hit,.43f);
                    Skim(end,5,4.2f*k,.48f,LeafLight,LeafDeep,hit);
                    Glow(body,.44f*k,1.7f*k,.5f,LeafLight,hit);
                    Leaves(body+U*(.3f*k),4,.3f*k,1.0f*k,hit+.05f,.6f);
                    if(flies){
                        // The secondary paths branch out of the first hit just before their own strike.
                        float run=primary?travel:Mathf.Min(travel,.12f),set=hit-run;
                        WildWake(root,end,set,run,primary?u:.78f*u);
                        float seen=Vector3.ProjectOnPlane(end-root,lens.transform.forward).magnitude;
                        int n=Mathf.Clamp(Mathf.RoundToInt(seen/(.8f*u)),1,7);
                        var side=Vector3.Cross(Vector3.up,(end-root).normalized);
                        for(int i=1;i<=n;i++){
                            float f=i/(n+1f),s=(i&1)==0?-1:1;
                            Pollen(Vector3.Lerp(root,end,f)+side*(s*.25f*u),2,.72f*u,set+run*f);
                        }
                    }
                    Petals(body,4,.34f*k,.72f*k,hit+.32f,.72f);
                    Pollen(end,4,k,hit+.27f);
                    if(!primary)return;
                    Overgrow(root,u,delay,travel+.25f);
                    Shake(hit,.06f);
                    return;}
                case 10:{                          // a hedge at the gate: briars climb from both ends towards the middle, lean in together, and their roses open
                    var line=end+U*(.2f*u);
                    for(int j=0;j<5;j++){
                        int i=j==0?2:j==1?1:j==2?3:j==3?0:4;       // the middle stands in front; the ends climb first
                        float wait=(2-Mathf.Abs(i-2))*.07f,h=(1.75f-.12f*Mathf.Abs(i-2))*k;
                        Rise(Sticker.Briar0,5,line+R*((i-2)*.46f*k),h,delay+wait,1.2f-wait,13,(i-2)*5f,.05f);
                    }
                    Stem(3,line-R*(1.15f*k),line+R*(1.15f*k),.12f*u,delay,1.15f,u,.2f,.1f,0,false,5f);
                    Leaves(line+U*(.5f*k),5,.3f*k,1.2f*k,delay+.1f,.6f);
                    Petals(line+U*(1.3f*k),6,.3f*k,1.1f*k,delay+.5f,.7f);
                    return;}
                default:                           // a plain thorn of the school
                    if(flies){
                        Soar(Sticker.Stinger,1,start,end,travel,1.15f*k,delay,0,-.1f);
                        Streak(3,start,end,travel,.06f*k,delay,.08f,u);
                    }
                    Splat(end,1.15f*k,hit,2,16);
                    return;
            }
        }

        // 가시 울타리: the whip hits one foe. Two winding stems sweep the gate
        // and fade, leaving only the rings placed by the actual Trap cues.
        void Hedge(Vector3 gate,Vector3 first,Vector3 left,Vector3 right,float u,float T)
        {
            PrepareStickers();needsTick=true;
            var body=first+U*(.3f*u);
            float bow=(Rand()<.5f?-1:1)*.5f*u;
            WildWake(gate+U*(.2f*u),body,0,T,u,false,bow);
            WildWake(left,right,0,T,u);
            float length=(right-left).magnitude,tile=Col.magnitude;
            stickers.Add(new Decal2{art=Sticker.Tendril,pos=left,vel=(right-left)/T,height=.62f*u,
                life=T,pop=.04f,fade=.05f,aim=true});
            int n=Mathf.Clamp(Mathf.RoundToInt(length/(.1f*tile)),2,80);
            int seed=(int)(Rand()*9000);
            for(int j=0;j<2;j++){
                var r=Path(Line.Stem,3,left,right,T,0,true);
                r.width=(j==0?.065f:.04f)*u;r.life=T+.3f;r.jag=.17f*u;r.rim=.012f*u;r.step=length/n;r.wave=6.2832f*r.step/tile;
                r.writhe=j==0?5f:-5f;r.seed=seed+j*8;
                ribbons.Add(r);
            }
            Leaves(left+U*(.2f*u),3,.28f*u,.6f*u,0,.45f);
        }

        // 독 구름: a bubble of venom is lobbed to the back of the field and bursts over `cell` after T seconds; the cloud it lets out
        // rolls both ways along the whole row, from `left` to `right` (the middles of its end tiles), at MiasmaSpeed tiles a second,
        // hangs there, and drips.
        void MiasmaRow(Vector3 gate,Vector3 cell,Vector3 left,Vector3 right,float u,float T)
        {
            PrepareStickers();needsTick=true;
            var over=U*(.75f*u);
            Vector3 hang=cell+over,from=gate+U*(.35f*u);
            int n=Mathf.RoundToInt((right-left).magnitude/Mathf.Max(.01f,Col.magnitude))+1;
            // Rolling wisps lie above a darker stain. Drops gather in the mist, then fall through it.
            for(int i=0;i<n;i++){
                var tile=Vector3.Lerp(left,right,n>1?i/(n-1f):0);
                float tiles=(tile-cell).magnitude/Mathf.Max(.01f,Col.magnitude),when=T+tiles/MiasmaSpeed;
                Decal(Sprite.Smoke,tile,1.56f*u,1.23f,C(78,27,132,146),when,.06f,.08f,23);
                for(int j=0;j<5;j++){
                    var q=New(Sprite.Smoke,tile+over+Disc(.31f*u),.36f*u,Rand(1.16f,1.76f)*u,Rand(.82f,1.22f),
                        j%2==0?C(96,33,153,158):C(193,86,214,122),Clear(Violet));
                    q.vel=(R*(Mathf.Sign(Vector3.Dot(R,tile-cell))*Rand(.24f,.84f))+U*Rand(-.58f,.05f))*u;
                    q.age=-(when+j*.046f);q.fadeIn=.08f;q.hold=.24f;q.drag=1.4f;q.spin=Rand(-78,78);q.turb=1.3f*u;
                    q.flow=.9f;q.erode1=.65f;q.soft=.36f;q.add=.16f;Add(q);
                }
                for(int j=0;j<3;j++){
                    var drip=tile+R*(Rand(-.36f,.36f)*u);
                    float fall=when+.22f+j*.16f+Rand(0,.12f);
                    var q=New(Sprite.Glow,drip+over,.18f*u,.12f*u,.36f,VenomGlow,Clear(Violet));
                    q.age=-fall;q.vel=-U*(.55f*u);q.gravity=8.5f*u;q.trail=.065f;q.face=Face.Velocity;
                    q.hold=.68f;q.heat=.6f;q.add=.34f;q.soft=.32f;q.layer=2;Add(q);
                    Ring(drip,.06f*u,.52f*u,.25f,VenomGlow,fall+.34f);
                }
            }
            Splat(hang,1.2f*u,T,0,18);
            SporeFlight(from,hang,0,T,u,true);
        }

        // 기생 씨앗이 핀다: the shoot on the host bursts into flower, thorns tear out of it, and thorned runners whip from it to the
        // others. Contact after BloomTime.
        internal void BloomBurst(Vector3 host,Vector3[] others,float u)
        {
            PrepareStickers();needsTick=true;
            const float T=BloomTime;
            var body=host+U*(.3f*u);
            Gather(host,8,1.1f*u,T,PollenGold,0);
            Ring(host,.4f*u,2.1f*u,.44f,LeafLight,T);
            Pollen(body,12,u,T);
            Bite(body,6,.36f*u,.7f*u,T-.07f);
            Petals(body,8,.34f*u,1.15f*u,T,.65f);
            Leaves(body,4,.3f*u,.9f*u,T,.5f);
            Rise(Sticker.Bloom0,5,host,1.32f*u,T-.16f,.95f,16,Rand(0,360),0,true,.14f);
            foreach(var other in others){
                var to=other+U*(.3f*u);
                float bow=(Rand()<.5f?-1:1)*.35f*u;
                WildWake(body,to,T-.16f,.16f,.83f*u,false,bow);
                Bite(to,4,.32f*u,.58f*u,T);
                Leaves(to,3,.28f*u,.7f*u,T,.45f);
            }
            Shake(T,.04f);
        }

        // The gem bolt: a thorn dart; the leaves it is feathered with stream behind it.
        void WildMissile(Vector3 from,Vector3 at,float rot,float size,float u)
        {
            TailNow(3,from,at,.04f*u*size,u);
            if(Rand()<.42f)Motes(from,1,.06f*u,.085f*u,.3f,LeafLight,LeafDeep,0,0,U*.15f,1.3f*u);
            Now(Sticker.Stinger,1,1f,at,1.05f*u*size,rot,-.12f);
        }
    }
}
