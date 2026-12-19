using UnityEngine;

namespace SevenBells
{
    // Ice spells. Ice does not flicker or flow: it grows. Spikes are driven up through the floor,
    // frost creeps from tile to tile, a block closes round a monster; it stands for a moment, and
    // then it cracks and flies apart.
    // No two of the ten do the same thing: a volley at whoever is nearest, shackles on the two in front,
    // a block that holds one fast, a lance down a lane, a ring over the first two rows, icicles out of the
    // sky lane by lane, a slab of glacier, a wall that shoves a row back, a slide that shoves a lane back,
    // and a blizzard. u is the width of one tile; k is u scaled to the cast.
    internal sealed partial class ClassicVfx
    {
        // Line colours beyond the five schools.
        const int RootTone=6,VenomTone=7,PetalTone=8;
        // The height of the field's floor, kept from the last cast that left the gate.
        float floorLevel;
        // The floor under a point on a monster's body.
        Vector3 Feet(Vector3 body)=>new Vector3(body.x,floorLevel,body.z);

        // Light, body and refracted edge for each of the ten weapons, in codex order.
        static readonly (Color32 light,Color32 mid,Color32 deep)[] FrostColors={
            (C(188,255,255),C(12,218,228),C(6,86,136)),
            (C(237,227,255),C(159,106,252),C(56,29,135)),
            (C(197,246,255),C(76,171,255),C(24,62,196)),
            (C(184,230,255),C(64,110,255),C(22,31,168)),
            (C(255,234,255),C(209,160,253),C(128,79,212)),
            (C(226,255,255),C(129,202,255),C(111,67,204)),
            (C(158,207,255),C(42,103,189),C(23,40,96)),
            (C(173,255,227),C(18,205,163),C(9,88,102)),
            (C(246,250,255),C(181,202,225),C(89,118,145)),
            (C(195,254,248),C(133,148,253),C(80,43,182))
        };

        // Time the moving point, not the centre of a projectile. Facets share the
        // particle mesh so mist can sit behind the edges and glints in front.
        internal Vector3 BackLine;
        struct FrostForm {
            public Vector3 from,to,far;
            public int form;
            public float age,flight,extra,length,width,phase;
        }
        readonly System.Collections.Generic.List<FrostForm> frostForms=new(12);

        void FacetVertex(Vector3 point,Color32 tint)
        {
            verts.Add(point);tints.Add(tint);
            // Solid sample at the centre of the glow cell.
            uv0.Add(new Vector4(.5f,.5f,0,.5f));
            uv1.Add(new Vector4(.015f,0,1,0));
            uv2.Add(new Vector4(0,4,0,0));
        }
        void Facet(Vector3 a,Vector3 b,Vector3 c,Color32 top,Color32 baseColor,float opacity)
        {
            int n=verts.Count;
            top.a=baseColor.a=(byte)(255*Mathf.Clamp01(opacity));
            FacetVertex(a,top);FacetVertex(b,baseColor);FacetVertex(c,baseColor);
            tris.Add(n);tris.Add(n+1);tris.Add(n+2);
        }
        void FrostBand(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 crest,Color32 baseColor,float opacity)
        {
            int n=verts.Count;
            crest.a=baseColor.a=(byte)(255*Mathf.Clamp01(opacity));
            FacetVertex(a,crest);FacetVertex(b,baseColor);FacetVertex(c,baseColor);FacetVertex(d,crest);
            Indices(n);
        }

        // Two articulated halves close behind the ankles, meet at the front and
        // snap into a cut crystal clasp. They loosen and sublimate at the sides.
        void DrawShackle(in FrostForm f,Vector3 centre,Vector3 right,Vector3 up)
        {
            var ink=FrostColors[1];
            float t=Mathf.Clamp01(f.age/f.flight),since=f.age-f.flight;
            float fade=Mathf.SmoothStep(0,1,(since-.39f)/.23f);
            float reach=Mathf.SmoothStep(0,1,t);
            float snap=since>0?Mathf.Sin(since*44)*Mathf.Exp(-since*18):0;
            float radius=f.length*(.46f+.32f*(1-reach)+.14f*fade-.038f*snap);
            var x=right*radius;
            var y=up*(radius*.28f);
            float alpha=(1-fade)*Mathf.Clamp01(4*t);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<10;j++){
                    float a=(j+.045f)*Mathf.PI*.1f;
                    float b=Mathf.Min((j+.97f)*Mathf.PI*.1f,reach*Mathf.PI);
                    if(b<=a)break;
                    var p=centre+side*x*Mathf.Sin(a)+y*Mathf.Cos(a);
                    var q=centre+side*x*Mathf.Sin(b)+y*Mathf.Cos(b);
                    float light=j<3?.1f:j<5?.42f:1;
                    float h=f.length*(.056f+.014f*Mathf.Sin(3.7f*j));
                    var bottom=up*h;
                    var bevel=up*(h*.9f);
                    var c=j%3==0?C(103,189,253):ink.mid;
                    FrostBand(p,p-bottom,q-bottom,q,c,ink.deep,alpha*light);
                    FrostBand(p+bevel,p,q,q+bevel,IceWhite,c,alpha*light);
                    if(j==6 || j==8){
                        var tip=(p+q)*.5f+up*h*3.8f+right*(side*h*.95f);
                        Facet(tip,p+bevel,q+bevel,IceWhite,ink.mid,alpha);
                    }
                }
            }
            float size=f.length*Mathf.SmoothStep(0,1,(t-.76f)*4.2f)*(1+.24f*snap);
            var clasp=centre-y;
            var rise=up*(.147f*size);
            var across=right*(.117f*size);
            Facet(clasp+rise,clasp-across,clasp+across,IceWhite,ink.mid,alpha);
            Facet(clasp-rise,clasp-across,clasp+across,ink.deep,ink.mid,alpha);
            Facet(clasp+rise,clasp-across,clasp-rise,IceWhite,C(83,203,255),alpha*.72f);
        }

        const float PrisonRise=.24f,PrisonSeal=.32f,PrisonSplit=.105f,PrisonRelease=.31f;

        // The rear panes grow first. Narrow bevels catch the light while the broad
        // front pane stays clear enough to see the captive and its hit reaction.
        void DrawPrison(in FrostForm f,Vector3 foot,Vector3 right,Vector3 up,Vector3 forward)
        {
            var ink=FrostColors[2];
            float size=f.length;
            float age=f.phase;
            float thaw=f.extra>0?f.age:0;
            float split=Mathf.Clamp01((thaw-PrisonSplit)/(PrisonRelease-PrisonSplit));
            float fade=Mathf.SmoothStep(0,1,age/.09f)*(1-Mathf.SmoothStep(0,1,split));
            if(fade<=0)return;
            float seal=Mathf.SmoothStep(0,1,(age-PrisonRise)/(PrisonSeal-PrisonRise));
            var x=right*size;
            var y=up*size;
            // The hexagon is shallow in projection so its front lip clears the health bar.
            Vector3 Corner(int i,float layer){
                float angle=(i%6)*Mathf.PI/3;
                float dx=Mathf.Cos(angle),dz=Mathf.Sin(angle);
                float rise=Mathf.SmoothStep(0,1,(age-.025f*(1-dz))/(PrisonRise-.02f));
                var radial=x*(dx*.48f)+y*(dz*.148f)+forward*(size*dz*.16f);
                return foot+radial*(.89f+layer*.11f*rise)+y*(layer*rise*(.713f+.024f*dx));
            }
            void Edge(Vector3 a,Vector3 b,float width,Color32 tint,float strength)
            {
                var rim=Vector3.Cross(forward,b-a).normalized*(width*size*.5f);
                FrostBand(a+rim,a-rim,b-rim,b+rim,tint,tint,strength*fade);
            }
            var crown=foot+y*(.878f*seal+.688f*(1-seal));
            for(int i=0;i<6;i++){
                bool rear=i<3;
                bool centre=i==4;
                float angle=(i+.5f)*Mathf.PI/3;
                float side=Mathf.Cos(angle);
                // Once fractured each panel peels out from its own edge, then drops.
                var shift=(x*(.41f*side)+y*(.23f+.21f*Mathf.Sin(angle)-.58f*split))*split;
                var tilt=x*(.31f*side*split)+y*(.14f*Mathf.Sin(angle*3)*split);
                var a=Corner(i,0)+shift;
                var b=Corner(i+1,0)+shift;
                var c=Corner(i+1,1)+shift+tilt;
                var d=Corner(i,1)+shift+tilt;
                float gleam=Mathf.Pow(.5f+.5f*Mathf.Cos(age*3.2f-i*1.09f),6);
                var light=Color32.Lerp(ink.light,IceWhite,gleam);
                float opacity=rear?.045f:centre?.14f:.36f;
                FrostBand(d,a,b,c,ink.light,ink.mid,opacity*fade);
                FrostBand(Vector3.Lerp(a,d,.13f),a,b,Vector3.Lerp(b,c,.13f),
                    ink.mid,ink.deep,fade*(rear?.12f:.62f));
                Edge(a,b,.022f,ink.light,rear?.33f:.84f);
                if(!rear){
                    var inner=Vector3.Lerp(b,a,.24f);
                    var reflection=Vector3.Lerp(d,c,.25f);
                    Facet(reflection,a,inner,IceWhite,ink.mid,(centre?.12f:.39f)*fade);
                    Facet(d,a,Vector3.Lerp(a,b,.15f),light,ink.deep,(centre?.23f:.59f)*fade);
                    Edge(a,d,.021f,light,.54f+gleam*.44f);
                    if(i==5)Edge(b,c,.023f,ink.light,.82f);
                }
                if(seal>0){
                    var peak=crown+shift+tilt;
                    Facet(peak,d,c,light,i%2==0?ink.mid:ink.light,seal*fade*(rear?.16f:.46f));
                    if(!rear)Edge(d,peak,.014f,light,.55f*seal);
                }
                Edge(d,c,.028f,light,rear?.48f:.92f);
            }
            if(thaw<=0 || age<.075f)return;
            // Branching fractures run across the clear pane before its edges part.
            float crack=thaw/PrisonSplit;
            y*=Mathf.SmoothStep(0,1,age/PrisonRise);
            var start=foot+y*.76f;
            var fork=foot+y*.48f-x*.08f;
            var joint=foot+y*.27f+x*.094f;
            void Fracture(Vector3 a,Vector3 b,float progress){
                if(progress<=0)return;
                var tip=Vector3.Lerp(a,b,progress);
                Edge(a,tip,.032f,ink.deep,.67f*(1-split));
                Edge(a,tip,.015f,IceWhite,1-split);
            }
            Fracture(start,fork,crack*3);
            Fracture(fork,foot-x*.414f+y*.26f,(crack-.32f)*2.1f);
            Fracture(fork,joint,(crack-.32f)*3);
            Fracture(joint,foot+x*.404f+y*.41f,(crack-.62f)*2.7f);
            Fracture(joint,foot-y*.075f-x*.064f,(crack-.62f)*2.7f);
        }

        void DrawFrostForms(float dt,Vector3 right,Vector3 up,Vector3 forward)
        {
            for(int i=frostForms.Count-1;i>=0;i--){
                var f=frostForms[i];
                float life=f.flight+f.extra;
                if(f.age>=life){frostForms.RemoveAt(i);continue;}
                var current=f;current.age+=dt;frostForms[i]=current;
                if(f.age<0)continue;
                var lift=-forward*1.52f;
                if(f.form==1){DrawShackle(f,f.to+lift,right,up);continue;}
                if(f.form==2){DrawPrison(f,f.to+lift,right,up,forward);continue;}
                var ink=FrostColors[f.form];
                float t=f.age/f.flight;
                bool drop=f.form==5;
                float fly=drop?Mathf.Clamp01((t-.24f)/.76f):t;
                var point=Vector3.Lerp(f.from,f.to,drop?fly*fly:fly);
                if(f.form==3 && t>1)point=Vector3.Lerp(f.to,f.far,(f.age-f.flight)/f.extra);
                var axis=Vector3.ProjectOnPlane(f.from-f.to,forward).normalized;
                float grow=Mathf.SmoothStep(0,1,t/(drop?.27f:.19f));
                float fracture=drop?Mathf.Clamp01((f.age-f.flight)/f.extra):0;
                float alpha=grow*(1-fracture);
                if(drop)point+=up*(f.length*(1-grow)*.76f);
                float spin=f.phase+f.age*(drop?6f:12f);
                var tip=point+lift;
                var h=axis*(f.length*alpha);
                var w=Vector3.Cross(axis,forward)*(f.width*grow);
                var shoulder=tip+h*(drop?.83f:.63f);
                var left=shoulder-w*.98f;
                var rightEdge=shoulder+w*.92f-h*.064f;
                var ridge=shoulder+w*(.5f*Mathf.Sin(spin))-h*.095f;
                var crown=tip+h+w*(drop?-.20f:.02f);
                var glint=Color32.Lerp(ink.light,IceWhite,.5f+.5f*Mathf.Cos(spin));
                Facet(tip,left,ridge,ink.light,ink.deep,alpha);
                Facet(tip,ridge,rightEdge,IceWhite,ink.mid,alpha);
                Facet(crown,left,ridge,glint,ink.mid,alpha);
                Facet(crown,ridge,rightEdge,ink.deep,ink.light,alpha);
                Facet(tip,ridge-w*.14f,ridge+w*.12f,ink.light,IceWhite,alpha);
                Facet(crown,ridge,rightEdge,glint,IceWhite,.32f*alpha);
                Facet(tip,left,left+w*.09f,ink.deep,ink.mid,alpha);
                if(drop){
                    // A broken crown with one short, offset spire along the flank.
                    var tooth=tip+h*.47f-w*.78f;
                    Facet(tooth,left-w*.24f,left+w*.33f,ink.light,ink.mid,alpha);
                    Facet(tooth,left,left+w*.33f,ink.mid,IceWhite,alpha);
                }
            }
        }

        void IceGleam(Vector3 at,float size,float when)
        {
            var p=New(Sprite.Star,at,size,size*.08f,Rand(.19f,.32f),IceWhite,Clear(IceMid));
            p.age=-when;p.rot=Rand(-26,26);p.spin=Rand(-110,110);p.fadeIn=.035f;p.hold=.26f;
            p.layer=2;p.bright=1.45f;p.soft=.7f;p.heat=1;Add(p);
        }

        // The finer ice dust rides the air long after the heavy splinters fall.
        void SnowDust(Vector3 at,float size,float when,int n,Vector3 wind)
        {
            for(int i=0;i<n;i++){
                bool flake=i%4==0;
                float w=(flake?Rand(.13f,.22f):Rand(.08f,.17f))*size;
                var p=New(flake?Sprite.Snow:Sprite.Glow,at+Disc(.27f*size),w,w*.5f,Rand(.38f,.82f),IceWhite,Clear(IceMid));
                p.age=-when-Rand(0,.09f);p.vel=wind*Rand(.65f,1.3f)+Disc(1.6f*size);
                p.turb=4f*size;p.gravity=Rand(.6f,2.1f)*size;p.drag=1.3f;p.spin=Rand(-230,230);
                p.fadeIn=.05f;p.hold=.38f;p.add=flake?.28f:.88f;p.flicker=flake?.18f:.58f;
                p.soft=flake?.24f:.72f;p.layer=2;p.heat=.8f;Add(p);
            }
        }

        // A brief blue flash at contact, then separate ballistic chips that spin and catch the light.
        void Shatter(Vector3 at,float size,float when,int snow=4)
        {
            Glow(at,.45f*size,1.13f*size,.14f,C(126,217,255,200),when,.9f);
            Spray(at,4+snow,4.5f*size,.31f,IceWhite,IceMid,when,3f*size,3f,.042f*size);
            for(int i=0;i<3+snow;i++){
                float a=(i+Rand())*6.2832f/(3+snow);
                var dir=R*Mathf.Cos(a)+U*(.6f+.78f*Mathf.Sin(a));
                float w=Rand(.075f,.16f)*size;
                var p=New(Sprite.Shard,at+Disc(.1f*size),w,.43f*w,Rand(.32f,.56f),
                    i%3==0?C(184,244,255):IceMid,Clear(IceDeep));
                p.age=-when-Rand(0,.034f);p.vel=dir*(Rand(1.45f,3.25f)*size);
                p.gravity=10.5f*size;p.drag=1.25f;p.spin=Rand(-690,690);p.stretch=Rand(.84f,1.65f);
                p.soft=.08f;p.heat=.8f;p.add=.08f;p.hold=.48f;p.layer=2;Add(p);
            }
            if(snow>0){
                IceGleam(at+Disc(.19f*size),.81f*size,when);
                SnowDust(at,size,when+.035f,snow,U*size*.4f);
            }
        }
        // The wisps move independently as their edges come apart.
        void Chill(Vector3 at,float size,float when,Vector3 vel=default)
        {
            for(int i=0;i<3;i++){
                var p=New(Sprite.Smoke,at+Disc(.19f*size),.37f*size,Rand(1.08f,1.55f)*size,
                    Rand(.43f,.76f),i==0?C(85,173,248,154):C(215,245,255,123),C(150,213,255,0));
                p.age=-when-i*.026f;p.vel=vel*Rand(.7f,1.2f)+Disc(.74f*size)+U*(.3f*size);
                p.spin=Rand(-68,68);p.drag=1.6f;p.turb=2.3f*size;p.stretch=Rand(.7f,1.2f);
                p.fadeIn=.065f;p.flow=.85f;p.soft=.45f;p.erode0=.11f;p.erode1=.72f;p.add=.18f;Add(p);
            }
        }

        // Emit along the flight path, on the same clock as the projectile.
        void FrostWake(Vector3 from,Vector3 to,float width,float when,float travel)
        {
            int n=Mathf.Clamp(Mathf.CeilToInt((to-from).magnitude/width*2.4f),4,16);
            for(int i=0;i<n;i++){
                float t=(i+Rand())/n;
                var at=Vector3.Lerp(from,to,t)+Disc(.063f*width);
                float time=when+travel*t;
                Glow(at,.45f*width,.13f*width,.22f,C(94,195,255,144),time,.5f);
                if(i%3==0)Chill(at,.43f*width,time,(from-to).normalized*(.56f*width));
                else IceGleam(at+Disc(.14f*width),Rand(.24f,.48f)*width,time+.045f);
            }
        }
        // Spikes driven up through the floor at `foot`. They shoot past their height, stand, and sink back.
        void Spikes(Vector3 foot,float height,float when,float life,float lean=0)
        {
            var dir=U-R*(lean*Mathf.Deg2Rad+Rand(-.16f,.16f));
            float h=height*Rand(.6f,.95f);
            Spike(foot,dir,Rand(.2f,.35f)*height,h,when,life,true,Color32.Lerp(IceBody,IceWhite,Rand(0,.38f)),.1f);
            int count=Rand()<.54f?2:3;
            for(int i=0;i<count;i++){
                float side=(i%2==0?-1:1)*Rand(.13f,.29f);
                Shard(foot+R*(side*height),dir+R*(side*Rand(1.3f,2.2f)),Rand(.19f,.41f)*height,
                    Rand(.26f,.71f)*height,when+Rand(.02f,.1f),life*Rand(.64f,.91f));
            }
            IceGleam(foot+dir.normalized*h,.54f*height,when+.135f);
        }
        // Separate patches of thin ground ice spread into one another and erode from the edges.
        void FrostFern(Vector3 ground,float size,float when,float life)
        {
            var floor=ground+Vector3.up*.09f;
            for(int i=0;i<4;i++){
                var outward=Flat(Rand()*6.2832f)*size;
                var p=New(Sprite.Smoke,floor+outward*Rand(.025f,.23f),.2f*size,Rand(.74f,1.25f)*size,
                    life*Rand(.68f,1.05f),i==0?C(48,143,232,126):C(135,219,255,96),Clear(IceMid));
                p.face=Face.Ground;p.layer=0;p.vel=outward*Rand(.15f,.4f);p.drag=2.3f;p.stretch=Rand(.52f,1.06f);
                p.age=-when-Rand(0,.07f);p.fadeIn=.08f;p.grow=.46f;p.hold=.27f;p.add=.09f;
                p.flow=.68f;p.erode0=.11f;p.erode1=.69f;p.soft=.53f;Add(p);
                if(i==0 || Rand()<.63f)IceGleam(floor+outward*Rand(.12f,.49f),
                    Rand(.18f,.46f)*size,when+Rand(.08f,life*.74f));
            }
        }
        // Airborne frost retains the local pigment as it thins out.
        void RimeCloud(int form,Vector3 centre,float size,Vector3 wind,float when,float life)
        {
            var ink=FrostColors[form];
            var tint=Color32.Lerp(ink.mid,ink.light,Rand(0,.5f));tint.a=172;
            var q=New(Sprite.Smoke,centre,size*.35f,size,life,tint,Clear(ink.deep));
            q.age=-when;q.vel=wind;q.spin=Rand(-110,110);q.drag=1.45f;q.turb=2.1f*size;
            q.fadeIn=.045f;q.flow=.92f;q.soft=.46f;q.erode0=.12f;q.erode1=.72f;q.add=.06f;
            q.hold=.18f;q.stretch=Rand(.66f,1.23f);Add(q);
        }

        void IceDart(Vector3 from,Vector3 to,float length,float delay,float flight)
        {
            frostForms.Add(new FrostForm{form=0,from=from,to=to,length=length,width=.13f*length,
                age=-delay,flight=flight,phase=Rand(0,6.28f)});
            var d=(to-from).normalized;
            for(int j=0;j<2;j++){
                var trail=New(Sprite.Streak,from-d*(length*.74f)+R*((j-.5f)*.115f*length),
                    .31f*length,.13f*length,flight,C(0,190,215,197),C(120,255,247,214));
                trail.age=-delay;trail.vel=(to-from)/flight;trail.face=Face.Velocity;
                trail.fadeIn=.06f;trail.length=(j==0?1.56f:1.11f)*length;trail.heat=.35f;trail.add=.4f;Add(trail);
            }
            for(int j=0;j<6;j++){
                float t=(j+Rand())/6;
                var at=Vector3.Lerp(from,to,t)+Disc(.083f*length);
                RimeCloud(0,at,.46f*length,-d*length,delay+t*flight,.29f);
            }
        }

        void IceBonds(Vector3 foot,float k,float delay,float flight)
        {
            var ink=FrostColors[1];
            var centre=foot+U*(.046f*k);
            frostForms.Add(new FrostForm{form=1,to=centre,length=k,age=-delay,flight=flight,extra=.62f});
            float hit=delay+flight;
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<10;j++){
                    float f=(j+Rand())/10;
                    float a=f*Mathf.PI;
                    var radial=R*(side*Mathf.Sin(a))+U*(.28f*Mathf.Cos(a));
                    var at=centre+radial*(k*Mathf.Lerp(.9f,.46f,f));
                    var q=New(Sprite.Glow,at,.38f*k,.1f*k,.23f,ink.mid,Clear(ink.deep));
                    q.age=-delay-flight*f;q.vel=-radial*k;q.fadeIn=.026f;q.soft=.8f;q.add=.19f;Add(q);
                    if(j%3==0)IceGleam(at,Rand(.25f,.44f)*k,-q.age);
                }
                var edge=centre+R*(side*.43f*k);
                RimeCloud(1,edge,.76f*k,R*(side*.64f*k),hit,.56f);
                Motes(edge,5,.15f*k,.084f*k,.53f,ink.light,ink.mid,hit+.21f,.32f,U*.65f*k,2.2f);
            }
            Decal(Sprite.Ring,foot,1.23f*k,.54f,C(131,86,224,133),hit,.1f);
            IceGleam(foot-U*.062f*k,.72f*k,hit);
            Skim(foot,6,3.1f*k,.28f,ink.light,ink.mid,hit);
            Spray(foot,6,2.6f*k,.31f,ink.light,ink.mid,hit+.48f,4f*k,2f,.027f*k);
        }

        void DropIcicle(Vector3 foot,float k,float delay,float flight)
        {
            var ink=FrostColors[5];
            var aim=foot+U*(.2f*k);
            // Keep the crown clear of the HUD on the rear ranks. Foreshorten
            // the fall there and lean slightly inward from the side of the field.
            float space=Vector3.Dot(BackLine-aim,U)+.69f*k;
            float room=Mathf.Clamp01((space/k-.5f)/1.55f);
            float h=Mathf.Clamp(space*.405f,.36f*k,Rand(1.15f,1.48f)*k);
            float rise=Mathf.Clamp(space-h,.20f*k,Rand(1.85f,2.47f)*k);
            float lean=Vector3.Dot(foot-lens.transform.position,R)<0?1:-1;
            var head=aim+U*rise+R*(lean*(1-room)*.32f*k+Rand(-.047f,.047f)*rise);
            float hit=delay+flight;
            frostForms.Add(new FrostForm{form=5,from=head,to=aim,length=h,width=Rand(.13f,.18f)*k*Mathf.Lerp(.64f,1,room),
                age=-delay,flight=flight,extra=.056f,phase=Rand(0,6.28f)});
            // Drops condense at the crown, accelerating together only after the point grows.
            var crown=head+(head-aim).normalized*(h*.76f);
            Gather(crown-U*.35f,8,(.26f+.42f*room)*k,flight*.42f,ink.light,delay);
            IceGleam(crown+R*.085f*k,.65f*k,delay+.12f*flight);
            Decal(Sprite.Glow,foot,1.29f*k,flight+.09f,C(40,63,157,130),delay,.03f);
            var mark=New(Sprite.Ring,foot+Vector3.up*.095f,1.26f*k,.54f*k,flight,
                C(148,208,255,147),Clear(ink.mid));
            mark.face=Face.Ground;mark.layer=0;mark.age=-delay;mark.fadeIn=.05f;
            mark.hold=.53f;mark.add=.31f;mark.soft=.75f;Add(mark);
            for(int i=0;i<8;i++){
                float s=(i+Rand())/8;
                var p=Vector3.Lerp(head,aim,s*s)+(crown-head)*.86f+Disc(.09f*k);
                float at=delay+flight*(.24f+.76f*s);
                if(i%2==0)RimeCloud(5,p,.57f*k,U*(.35f*k),at,.32f);
                var v=New(Sprite.Streak,p,.18f*k,.035f*k,.18f,ink.light,Clear(ink.mid));
                v.age=-at;v.vel=-U*Rand(1.1f,2.8f)*k;v.face=Face.Velocity;v.length=(.2f+.64f*s)*k;
                v.add=.62f;v.heat=.6f;v.fadeIn=.016f;Add(v);
            }
            // The splinters leave the actual point of impact, with no embedded hold.
            for(int j=0;j<2;j++)
                RimeCloud(5,aim+Disc(.1f*k),1.28f*k,R*((2*j-1)*1.82f*k)+U*.45f*k,hit,.44f);
            Shatter(aim,.89f*k,hit,3);
            Skim(foot,7,4.6f*k,.34f,ink.light,ink.mid,hit);
        }

        void IceSpell(int form,Vector3 start,Vector3 end,Vector3 body,float k,float u,float delay,float travel,bool primary)
        {
            float hit=delay+travel;
            bool flies=travel>.02f;
            switch(form){
                case 0:                            // 아이스 볼트
                    if(flies){
                        IceDart(start,end,Rand(.73f,.94f)*k,delay,travel);
                    }
                    Shatter(end,.85f*k,hit,primary?3:1);
                    if(primary)RimeCloud(0,end,1.1f*k,U*k,hit,.4f);
                    if(primary)Shake(hit,.025f);
                    return;
                case 1:                            // 얼음 족쇄
                    IceBonds(end,k,delay,Mathf.Max(.04f,travel));
                    if(primary)Shake(hit,.018f);
                    return;
                case 2:{                           // 얼음 감옥: six trails of frost meet at the prison's foot.
                    float gather=Mathf.Max(.08f,travel);
                    var ink=FrostColors[2];
                    for(int i=0;i<6;i++){
                        float angle=i*Mathf.PI/3;
                        var radial=(R*Mathf.Cos(angle)+U*(.52f*Mathf.Sin(angle)))*k;
                        var from=end+radial*1.04f;
                        var to=end+radial*.37f;
                        var q=New(Sprite.Streak,from,.14f*k,.29f*k,gather,ink.mid,ink.light);
                        q.age=-delay;q.vel=(to-from)/gather;q.fadeIn=.067f;q.face=Face.Velocity;
                        q.length=.55f*k;q.heat=.6f;q.add=.36f;Add(q);
                        RimeCloud(2,from,.53f*k,q.vel*.73f,delay,.36f);
                        IceGleam(to,.34f*k,hit-.04f);
                    }
                    FrostFern(end,1.18f*k,delay+gather*.58f,.83f);
                    Ring(end,.29f*k,1.48f*k,.28f,ink.light,hit);
                    Skim(end,9,3.4f*k,.38f,ink.light,ink.mid,hit);
                    SnowDust(end,.82f*k,hit,9,U*(1.42f*k));
                    Shake(hit,.024f);
                    return;}
                case 3:                            // the spear itself is IceLane; this is each one it runs through
                    Shatter(body,1.4f*k,hit,primary?4:3);
                    FrostFern(end,1.1f*k,hit,.7f);
                    return;
                case 8:                            // the slide is Avalanche; whatever stands in the lane is buried for a moment
                    Chill(body,1.48f*k,hit,Row*1.6f);
                    SnowDust(body,k,hit,8,Row*3.6f);
                    Spray(body,9,4f*k,.3f,IceWhite,IceMid,hit,2f);
                    return;
                case 4:{                           // 서리 고리: an echo in rose quartz round each struck foe
                    var ink=FrostColors[4];
                    var rim=New(Sprite.Ring,end+U*.11f*u,.34f*k,1.8f*k,.51f,ink.mid,Clear(ink.deep));
                    rim.age=-hit;rim.stretch=.57f;rim.rot=0;rim.add=.12f;rim.hold=.27f;rim.grow=.84f;Add(rim);
                    for(int j=0;j<6;j++){
                        float a=(j+Rand()*.4f)*1.0472f;
                        var outward=R*Mathf.Cos(a)+U*(.54f*Mathf.Sin(a));
                        var q=New(Sprite.Snow,body+outward*(.27f*k),Rand(.22f,.4f)*k,.09f*k,
                            Rand(.32f,.63f),ink.light,Clear(ink.mid));
                        q.age=-hit-Rand(0,.1f);q.vel=outward*1.88f*k+U*Rand(.55f,1.53f)*k;
                        q.drag=2.4f;q.spin=Rand(-190,190);q.add=.21f;q.hold=.33f;q.layer=2;Add(q);
                    }
                    return;}
                case 7:                            // the wall itself is IceWall; whatever stood there is struck by the slab as it comes up
                    Sparks(body,8,5f*k,.41f,IceWhite,hit,10f*k,.17f*k);
                    SnowDust(body,k,hit,6,Row*2.1f);
                    Chill(body,.8f*k,hit+.06f,U*(.5f*k));
                    return;
                case 5:                            // 고드름 낙하
                    DropIcicle(end,k,delay,Mathf.Max(.05f,travel));
                    if(primary)Shake(hit,.03f);
                    return;
                case 6:{                           // 빙하 강타: a tumbling glacier with a trail of slower fragments
                    PrepareStickers();needsTick=true;
                    travel=Mathf.Max(.05f,travel);hit=delay+travel;
                    var fall=body+(U*3.65f-R*.72f)*u;
                    var velocity=(body-fall)/travel;
                    // Start the dissolve when the core reaches the floor.
                    Ball(fall,1.15f*k,velocity,delay,travel+.045f,.045f,FrostColors[6].deep,.08f,pieces:8,spin:-295f);
                    for(int i=0;i<9;i++){
                        float f=(i+Rand())/9;
                        RimeCloud(6,Vector3.Lerp(fall,body,f)+Disc(.31f*k),1.46f*k,-velocity*.074f,delay+travel*f,.47f);
                    }
                    for(int i=0;i<6;i++){
                        var edge=R*((i%2==0?-1:1)*Rand(.31f,.71f)*k);
                        float lag=Rand(.015f,.12f);
                        Ball(fall+edge,Rand(.19f,.52f)*k,velocity,delay+lag,travel+.04f,.04f,
                            Color32.Lerp(FrostColors[6].mid,IceWhite,Rand(.12f,.87f)),.1f,pieces:2,spin:Rand(-620,620));
                        IceGleam(body+edge,.58f*k,hit+lag);
                    }
                    Glow(body,.54f*k,1.93f*k,.18f,IceWhite,hit);
                    Warp(body,.35f*k,3.3f*k,.32f,.32f,IceWhite,hit);
                    Ring(end,.55f*k,3.2f*k,.38f,IceMid,hit);
                    Skim(end,24,7.5f*k,.52f,IceWhite,IceMid,hit);
                    SnowDust(body,1.33f*k,hit,14,U*k);
                    Shatter(body,1.46f*k,hit+.02f,5);
                    for(int i=0;i<5;i++){
                        float a=i*1.2566f+Rand(-.45f,.45f);
                        var dir=Flat(a);
                        var at=end+dir*(Rand(.34f,.74f)*k);
                        Shard(at,U*.46f+dir,Rand(.22f,.52f)*k,Rand(.54f,1.04f)*k,hit+Rand(.02f,.09f),Rand(.33f,.56f));
                        Chill(at,.82f*k,hit+.035f,dir*(2.7f*k));
                    }
                    FrostFern(end,1.5f*k,hit+.1f,.9f);
                    for(int i=-1;i<=1;i++)Chill(body+R*(i*.5f*k),.9f*k,hit+.05f+.03f*(i+1),R*(i*.8f*k)+U*(.2f*k));
                    Stick(Sticker.Shadow,end,.5f*k,delay,travel,.1f,.02f,default,0,0,0,2.2f/travel,0,true);
                    Shake(hit,.07f);
                    return;}
                case 9:{                           // 블리자드: wind drives snow across the whole field and flings ice into every one from the side
                    var wind=(R-U*.25f).normalized;
                    for(int i=0;i<4;i++){
                        float fly=Rand(.14f,.23f),when=hit-fly+i*.042f;
                        var into=body+Disc(.18f*k);
                        var from=into-wind*(Rand(1.9f,3.3f)*u)+U*(Rand(-.4f,.4f)*u);
                        var p=New(Sprite.Shard,from,.33f*k,.23f*k,fly,FrostColors[9].mid,IceWhite);
                        p.age=-when;p.face=Face.Velocity;p.vel=(into-from)/fly;p.length=Rand(.58f,.97f)*k;
                        p.fadeIn=.06f;p.add=.13f;p.heat=.8f;p.soft=.11f;Add(p);
                        var tail=New(Sprite.Streak,from,.41f*k,.18f*k,fly,C(87,40,233,145),C(119,255,230,212));
                        tail.age=-when;tail.face=Face.Velocity;tail.vel=p.vel;tail.trail=.13f;tail.fadeIn=.06f;Add(tail);
                    }
                    Shatter(body,.96f*k,hit,2);
                    FrostFern(end,1.15f*k,hit+.1f,.85f);
                    RimeCloud(9,body,1.63f*k,wind*(1.86f*u),hit,.49f);
                    if(!primary)return;
                    // One wind across the field. Near flakes rush past slower drifting powder.
                    for(int i=0;i<98;i++){
                        bool gale=i%5==0,flake=i%3==0;
                        var startPoint=start+U*(Rand(.8f,7.4f)*u)+R*(Rand(-5f,1.3f)*u);
                        float w=(gale?Rand(.2f,.39f):flake?Rand(.13f,.29f):Rand(.08f,.2f))*u;
                        var p=New(gale?Sprite.Streak:flake?Sprite.Snow:Sprite.Glow,startPoint,w,w*.6f,
                            Rand(.4f,.73f),C(220,247,255,214),Clear(IceMid));
                        p.vel=wind*(Rand(5f,11f)*u)+U*(Rand(-1.3f,1.3f)*u);
                        p.age=-delay-Rand(0,.68f);p.spin=Rand(-300,300);p.turb=Rand(3f,10f)*u;
                        p.hold=.4f;p.fadeIn=.07f;p.add=flake?.35f:.77f;p.heat=.68f;p.layer=2;
                        if(gale){p.face=Face.Velocity;p.trail=.24f;p.vel*=1.45f;}
                        Add(p);
                        if(i%4==0){
                            var cloud=New(Sprite.Smoke,startPoint,.84f*u,Rand(2.3f,3.7f)*u,.73f,
                                i%12==0?C(64,222,202,83):C(103,87,209,100),Clear(FrostColors[9].mid));
                            cloud.age=p.age;cloud.rot=-14;cloud.vel=p.vel*.86f;cloud.stretch=Rand(.16f,.3f);
                            cloud.fadeIn=.11f;cloud.hold=.27f;cloud.add=.07f;cloud.flow=.93f;
                            cloud.erode0=.26f;cloud.erode1=.72f;Add(cloud);
                        }
                    }
                    Shake(hit,.05f);
                    return;}
                case 10:{                          // a wall at the gate: slabs come up one after another, a gleam runs along them, they sink back
                    PrepareStickers();needsTick=true;
                    var line=end+U*(.22f*u);
                    for(int i=0;i<5;i++){
                        float h=(Rand(1.28f,1.49f)-.14f*Mathf.Abs(i-2))*k;
                        var foot=line+R*((i-2)*.42f*k);
                        var dir=(U+R*((i-2)*.09f)).normalized;
                        Spike(foot,dir,.57f*k,h,delay+i*.05f,1.12f-i*.05f,true,IceBody,.1f);
                        IceGleam(foot+dir*h,.64f*k,delay+.28f+i*.075f);
                    }
                    SnowDust(line+U*(.5f*k),1.5f*k,delay+.1f,12,U*k);
                    Chill(line-R*(1.0f*k),.9f*k,delay+.2f,-R*(.4f*k));
                    Chill(line+R*(1.0f*k),.9f*k,delay+.3f,R*(.4f*k));
                    return;}
                default:                           // a plain splinter of the school
                    if(flies){
                        IceDart(start,end,.86f*k,delay,travel);
                        FrostWake(start,end,.68f*k,delay,travel);
                    }
                    Shatter(end,1.15f*k,hit,3);
                    return;
            }
        }

        // 얼음 창: spin a pair of ribbons behind the moving tip. Its speed changes
        // at the first enemy on the same frame as the battlefield's lane timer.
        void IceLane(Vector3 gate,Vector3 first,Vector3 far,float u,float T)
        {
            var lift=U*(.3f*u);
            float near=Mathf.Max(.01f,(first-gate).magnitude),beyond=(far-first).magnitude;
            float rest=beyond>.4f*u?Mathf.Clamp(beyond/(16f*u),.05f,.3f):0;
            var ink=FrostColors[3];
            frostForms.Add(new FrostForm{form=3,from=gate+lift,to=first+lift,far=far+lift,
                flight=T,extra=rest,length=1.82f*u,width=.18f*u});
            var axis=(far-gate).normalized;
            float reach=near+(rest>0?beyond:0);
            int steps=Mathf.CeilToInt(reach/u*8);
            for(int i=0;i<steps;i++){
                float d=reach*i/steps,angle=4.6f*d/u;
                float when=d<=near?T*d/near:T+rest*(d-near)/beyond;
                var point=gate+lift+axis*d;
                var vapor=New(Sprite.Streak,point,.53f*u,.11f*u,.31f,ink.mid,Clear(ink.deep));
                vapor.age=-when;vapor.face=Face.Velocity;vapor.axis=axis;vapor.length=1.3f*u;
                vapor.add=.09f;vapor.hold=.13f;vapor.fadeIn=.036f;Add(vapor);
                for(int side=-1;side<=1;side+=2){
                    var at=point+R*(side*.26f*u*Mathf.Sin(angle));
                    var q=New(Sprite.Streak,at,.18f*u,.05f*u,.26f,side==1?ink.light:ink.mid,Clear(ink.deep));
                    q.age=-when-.034f;q.face=Face.Velocity;q.axis=axis+R*(side*1.18f*Mathf.Cos(angle));q.length=.46f*u;
                    q.heat=.33f;q.add=.32f;q.layer=2;Add(q);
                    if(i%8==3)IceGleam(at,.47f*u,when+.085f);
                }
            }
            // The back edge is an exit, not another target. Let the shaft trail off there.
            SnowDust((rest>0?far:first)+lift-axis*(.35f*u),.64f*u,T+rest,5,axis*u);
        }

        // 서리 고리: two ripples cross the occupied rows, leaving crystalline flakes.
        void FrostRing(Vector3 gate,Vector3 left0,Vector3 right0,Vector3 left1,Vector3 right1,float u)
        {
            var ink=FrostColors[4];
            float RowsOut(Vector3 p)=>Vector3.Dot(p-gate,Row)/Mathf.Max(.0001f,Row.sqrMagnitude);
            float reach=RowsOut(left1)+.6f,T=reach/RingSpeed;
            var half=(right0-left0)*.5f+Col*.54f;
            for(int pass=0;pass<2;pass++){
                var hoop=New(Sprite.Ring,gate+Vector3.up*.1f,1.1f*u,6.8f*u,T+.12f,
                    pass==0?ink.mid:ink.light,Clear(ink.deep));
                hoop.age=-pass*.055f;hoop.face=Face.Ground;hoop.layer=0;hoop.hold=.38f;
                hoop.add=pass==0?.1f:.53f;hoop.vel=Row*RingSpeed*.67f;hoop.stretch=.45f;hoop.rot=0;Add(hoop);
            }
            for(int i=0;i<61;i++){
                float x=(i-30)/30f;
                var p=gate+half*x-Row*(.32f*x*x)+U*(.12f*u);
                bool mist=i%3==0;
                var q=New(mist?Sprite.Smoke:Sprite.Glow,p,(mist?.52f:.32f)*u,(mist?1.05f:.24f)*u,
                    T+.07f,mist?C(207,121,206,105):ink.light,Clear(ink.mid));
                q.age=-Rand(0,.028f);q.vel=Row*RingSpeed+Disc(.37f*u);q.hold=.64f;q.fadeIn=.05f;
                if(mist){q.add=.15f;q.flow=.84f;q.erode0=.16f;q.erode1=.63f;q.spin=Rand(-85,85);}
                else{q.add=.52f;q.soft=.86f;q.heat=.41f;}
                Add(q);
            }
            for(int row=0;row<2;row++){
                Vector3 l=row==0?left0:left1,rt=row==0?right0:right1;
                if(row==1 && (left1-left0).sqrMagnitude<.0001f)break;
                float when=RowsOut(l)/RingSpeed;
                for(int i=0;i<16;i++){
                    var tile=Vector3.Lerp(l,rt,Rand(0,1))+Row*Rand(-.35f,.35f);
                    RimeCloud(4,tile,Rand(.58f,1.05f)*u,Row*Rand(.3f,1.15f),when+Rand(0,.075f),.53f);
                    IceGleam(tile+Disc(.19f*u),Rand(.22f,.55f)*u,when+Rand(.11f,.36f));
                }
            }
            Shake(RowsOut(left0)/RingSpeed,.028f);
        }

        // 빙벽: frost runs up from the gate line, and a wall of ice is driven up through the whole row from `left` to `right`
        // (the middles of its end tiles): slab i stands after T+i*WallStep seconds. It stands where they stood, cracks and comes down.
        void IceWall(Vector3 gate,Vector3 left,Vector3 right,float u,float T)
        {
            PrepareStickers();needsTick=true;
            int n=Mathf.RoundToInt((right-left).magnitude/Mathf.Max(.01f,Col.magnitude))+1;
            var back=Vector3.Project(gate-left,Row);                // from the row to the gate line
            // Broad interlocking crystals, one ridge spanning the row.
            for(int i=0;i<n;i++){
                var tile=Vector3.Lerp(left,right,n>1?i/(n-1f):0);
                float when=T+i*WallStep,h=Rand(.78f,1.49f)*u;
                var basePoint=tile-U*(Rand(.11f,.29f)*u)+R*(Rand(-.13f,.13f)*u);
                var axis=(U+R*Rand(-.38f,.38f)).normalized;
                for(int j=0;j<5;j++){
                    float f=(j+Rand())*.2f;
                    var at=tile+back*(1-f)+R*(Rand(-.24f,.24f)*u);
                    RimeCloud(7,at,.88f*u,-back*.34f,when-T*(1-f),.37f);
                    IceGleam(at,.42f*u,when-T*(1-f)+.04f);
                }
                Spike(basePoint,axis,Rand(.5f,.92f)*u,h,when,Rand(.68f,.95f),true,Color32.Lerp(FrostColors[7].mid,FrostColors[7].deep,Rand(.05f,.49f)),.1f);
                if(i<n-1){
                    var seam=tile+Col*Rand(.32f,.63f)-U*(.21f*u);
                    Spike(seam,U+R*Rand(-.44f,.44f),Rand(.33f,.57f)*u,Rand(.47f,1.18f)*u,
                        when+Rand(.04f,.1f),Rand(.52f,.78f),true,FrostColors[7].mid,.12f);
                }
                Spike(basePoint,U+R*Rand(-.39f,.39f),.54f*u,Rand(.41f,.86f)*u,when+.03f,.68f,true,FrostColors[7].light,.12f);
                IceGleam(basePoint+axis*h,.74f*u,when+.26f);
                SnowDust(tile,u,when+.4f,4,Row);
                RimeCloud(7,tile,1.5f*u,-back.normalized*(1.16f*u),when+.08f,.68f);
            }
            Shake(T,.06f);
        }

        // 눈사태: a slide of snow comes up the lane from the gate, growing as it goes, and runs out at `far`, the end of the lane.
        // Its front is `rows` rows from the gate after rows/SlideSpeed seconds.
        void Avalanche(Vector3 gate,Vector3 far,float u)
        {
            PrepareStickers();needsTick=true;
            var lift=U*(.3f*u);
            var path=far-gate;
            float rows=Mathf.Max(.5f,path.magnitude/Mathf.Max(.01f,Row.magnitude)),T=rows/SlideSpeed;
            // A few angular cores tumble inside the advancing plume.
            for(int j=0;j<4;j++){
                float lag=j*.045f,time=j==0?T:T*Rand(1f,1.18f);
                var off=lift+R*(Rand(-.31f,.31f)*u);
                Ball(gate+off,Rand(.38f,.66f)*u,path/time,lag,time,.12f,
                    j%2==0?FrostColors[8].mid:FrostColors[8].light,.1f,pieces:3,spin:Rand(-510,510));
            }
            for(int j=0;j<17;j++){
                var p=New(Sprite.Smoke,gate+lift+R*(Rand(-.37f,.37f)*u),.53f*u,Rand(.86f,1.67f)*u,
                    T+.12f,j%3==0?C(115,146,181,207):C(241,246,255,193),Clear(FrostColors[8].mid));
                p.age=-Rand(0,.21f);p.vel=path/T*Rand(.82f,1f);p.flow=.92f;p.hold=.65f;p.spin=Rand(-178,178);
                p.fadeIn=.08f;p.add=.035f;p.erode0=.19f;p.erode1=.74f;p.soft=.32f;Add(p);
            }
            for(float d=.5f;d<rows;d+=1f){
                var tile=gate+path*(d/rows);float when=d/SlideSpeed;
                for(int s=-1;s<=1;s+=2){
                    var puff=tile+lift+R*(s*Rand(.2f,.41f)*u);
                    var speed=Row*Rand(1.1f,2.4f)+R*(s*Rand(.65f,1.4f)*u);
                    RimeCloud(8,puff,Rand(1.23f,1.81f)*u,speed,when+Rand(0,.13f),Rand(.39f,.74f));
                    SnowDust(puff,.92f*u,when,4,speed);
                }
                FrostFern(tile,.95f*u,when+.05f,.85f);
            }
            SnowDust(far+lift-Row*.46f,.87f*u,T,8,Row*1.32f);
            Shake(T*.5f,.04f);
        }

        // The battlefield supplies the current pose once per frame, including movement
        // from shoves. Use its elapsed time so reapplying freeze never restarts the growth.
        internal void Frozen(Vector3 feet,float size,float age)
        {
            needsTick=true;
            frostForms.Add(new FrostForm{form=2,to=feet,length=size,phase=age,flight=Time.deltaTime});
            if(age==0){
                for(int side=-1;side<=1;side+=2){
                    var flank=feet+R*(side*.43f*size);
                    RimeCloud(2,flank,.54f*size,U*(1.82f*size),0,.39f);
                    SnowDust(flank,.69f*size,.025f,5,U*(1.65f*size));
                }
            }
            // Light catches one cut at a time. Emit on crossings even at low frame rates.
            float elapsed=age-PrisonRise;
            int beat=Mathf.FloorToInt((elapsed+Time.deltaTime)/.43f);
            if(beat<0 || beat==Mathf.FloorToInt(elapsed/.43f))return;
            float angle=(2-beat%6)*Mathf.PI/3;
            var at=feet+(R*(.46f*Mathf.Cos(angle))+U*(.71f+.14f*Mathf.Sin(angle)))*size;
            IceGleam(at,(beat==0?.53f:.35f)*size,0);
            Motes(at,3,.09f*size,.069f*size,.41f,FrostColors[2].light,IceMid,0,.11f,U*.34f*size,1.3f);
        }

        // Reuse the last frame at its actual height in case the foe died mid-growth.
        internal void Thaw(Vector3 feet,float size)
        {
            for(int i=frostForms.Count-1;i>=0;i--){
                var f=frostForms[i];
                if(f.form!=2 || f.extra>0 || f.to!=feet || f.age<=0)continue;
                f.age=0;f.flight=0;f.extra=PrisonRelease;
                frostForms[i]=f;
                float rise=Mathf.SmoothStep(0,1,f.phase/PrisonRise);
                var centre=feet+U*(.37f*size*rise);
                Shatter(centre,(.48f+.46f*rise)*size,PrisonSplit,4);
                for(int side=-1;side<=1;side+=2)
                    RimeCloud(2,centre+R*(side*.31f*size),.64f*size,R*(side*.94f*size),
                        PrisonSplit+.025f,.42f);
                break;
            }
        }

        // The gem bolt: a small splinter turning as it flies, with a stroke of cold behind it.
        void IceMissile(Vector3 from,Vector3 at,float rot,float size,float u)
        {
            float width=u*size;
            TailNow(1,from,at,.065f*width,u);
            Now(Sticker.Shard0,4,16f,at,.79f*width,rot,0);
            if(Rand()<Time.deltaTime*32f){
                Glow(at,.48f*width,.12f*width,.22f,C(102,188,255,174),0);
                IceGleam(at+Disc(.12f*width),.37f*width,.055f);
            }
        }
    }
}
