using UnityEngine;

namespace SevenBells
{
    internal static class StarterAugmentAttacks
    {
        const float Tau = Mathf.PI * 2;
        static readonly Color Ink = new Color32(32, 31, 56, 255);
        static readonly Color Pearl = new Color32(255, 249, 222, 255);
        static readonly Color Brass = new Color32(255, 190, 76, 255);
        static readonly Color Steel = new Color32(107, 135, 166, 255);
        static readonly Color Teal = new Color32(50, 203, 188, 255);
        static readonly Color Cinder = new Color32(240, 97, 57, 255);
        static readonly Color Rose = new Color32(225, 63, 109, 255);
        static readonly Color[] enamel = {
            new Color32(255, 111, 58, 255), new Color32(79, 216, 250, 255),
            new Color32(185, 122, 255, 255), new Color32(101, 210, 112, 255),
            new Color32(255, 215, 91, 255)
        };

        public static void Draw(AugmentInk ink, int id, int element, Vector3 origin, Vector3 target,
            Vector3[] footprint, int radius, float age, float contact, float life, float cellSize)
        {
            if (age < 0 || age >= life) return;
            var f = new Frame {
                ink = ink, s = cellSize, from = origin, at = target, footprint = footprint,
                tint = enamel[Mathf.Clamp(element, 0, enamel.Length - 1)],
                fly = Mathf.Clamp01(age / Mathf.Max(.001f, contact)),
                after = Mathf.Clamp01((age - contact) / Mathf.Max(.001f, life - contact)),
                landed = age >= contact
            };
            switch (id)
            {
                case 0: case 36: f.Rocket(id == 36, radius); break;
                case 17: case 22: f.Rail(id == 17); break;
                case 24: f.GroundWave(radius); break;
                case 25: f.Breaker(radius > 0); break;
                case 40: f.Shackle(radius >= 5); break;
                case 43: f.Bastion(); break;
                case 54: f.Mortar(); break;
                case 65: f.Siphon(radius > 0); break;
                case 73: f.Marksman(); break;
                case 88: f.Scatter(); break;
            }
        }

        struct Frame
        {
            public AugmentInk ink;
            public Vector3 from, at;
            public Vector3[] footprint;
            public float s, fly, after;
            public bool landed;
            public Color tint;
            Vector3 R => ink.Right;
            Vector3 U => ink.Up;
            Vector3 Front => -ink.Forward;
            Vector3 Radial(float a) => R * Mathf.Cos(a) + U * Mathf.Sin(a);
            static Vector3 FloorRadial(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            static float Out(float t) { t = Mathf.Clamp01(t); return t * (2 - t); }
            static float Fall(float t) { t = 1 - Mathf.Clamp01(t); return t * t; }
            static float Fade(float t) => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.50f, 1, t));
            static Color Shadow(Color c) => Color.Lerp(Ink, c, .48f);
            Vector3 Advance(Vector3 a, Vector3 b, float t, float bend, float height)
            {
                float bow = 4 * t * (1 - t);
                return Vector3.Lerp(a, b, t) + (R * bend + Vector3.up * height) * (bow * s);
            }
            Vector3 Along(Vector3 a, Vector3 b, float t, float bend, float height)
            {
                var tangent = Vector3.ProjectOnPlane(b - a + 4 * s * (1 - 2 * t) * (R * bend + Vector3.up * height), Front);
                return tangent.sqrMagnitude > .00001f ? tangent.normalized : U;
            }
            Vector3 Across(Vector3 axis) => Vector3.Cross(axis, Front).normalized;
            Vector3 Ground()
            {
                if (footprint == null || footprint.Length == 0) return at;
                var nearest = footprint[0];
                float best = float.MaxValue;
                foreach (var p in footprint) {
                    float distance = (p.x-at.x)*(p.x-at.x) + (p.z-at.z)*(p.z-at.z);
                    if (distance < best) { best = distance; nearest = p; }
                }
                return nearest;
            }

            // A tapered painted wake. Both edges follow the flight curve; the final
            // segment terminates inside the casing so the tail remains attached.
            void Wake(Vector3 a, Vector3 b, float t, float bend, float height, float length, float width, Color color)
            {
                float tail = Mathf.Max(0, t - length);
                if (t <= tail) return;
                Vector3 previous = Advance(a,b,tail,bend,height);
                Vector3 previousSide = Vector3.zero;
                for (int i=1; i<=6; i++) {
                    float k = i/6f, time = Mathf.Lerp(tail,t,k);
                    var point = Advance(a,b,time,bend,height);
                    var side = Across(Along(a,b,time,bend,height)) * (k*width*s);
                    ink.Quad(previous-previousSide,point-side,point+side,previous+previousSide,Ink);
                    var lift = Front * (.014f*s);
                    ink.Quad(previous-previousSide*.63f+lift,point-side*.63f+lift,point+side*.63f+lift,previous+previousSide*.63f+lift,color);
                    previous = point; previousSide = side;
                }
            }

            // Faceted cross-section through the camera plane. The dark running edge
            // separates the silhouette from both pale paving and dark enemies.
            void Blade(Vector3 tail, Vector3 tip, float width, Color color, float shoulder=.62f)
            {
                var axis = Vector3.ProjectOnPlane(tip-tail, Front);
                if (axis.sqrMagnitude < .00001f || width <= .001f) return;
                var side = Across(axis.normalized) * (width*s);
                var middle = Vector3.Lerp(tail,tip,shoulder);
                ink.Quad(tail,middle-side,tip,middle+side,Ink);
                var lift = Front * (.016f*s);
                var back = Vector3.Lerp(tail,middle,.14f) + lift;
                var head = Vector3.Lerp(tip,middle,.11f) + lift;
                var ridge = middle + Front*(width*.49f*s) + lift;
                var left = middle-side*.76f+lift;
                var right = middle+side*.76f+lift;
                ink.Tri(back,left,ridge,Shadow(color)); ink.Tri(left,head,ridge,color);
                ink.Tri(head,right,ridge,Color.Lerp(color,Pearl,.68f)); ink.Tri(right,back,ridge,color);
            }
            void Bar(Vector3 a, Vector3 b, float width, Color color)
            {
                if (width < .003f) return;
                ink.Stroke(a,b,width*s,Ink);
                var lift = Front*(.015f*s);
                ink.Stroke(a+lift,b+lift,width*.59f*s,color);
            }
            void Arc(Vector3 p, Vector3 x, Vector3 y, float start, float end, float radius, float width, Color color, int steps)
            {
                if (width < .003f) return;
                var prev = p+(x*Mathf.Cos(start)+y*Mathf.Sin(start))*(radius*s);
                for(int i=1;i<=steps;i++) {
                    float a = Mathf.Lerp(start,end,i/(float)steps);
                    var next = p+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*(radius*s);
                    Bar(prev,next,width,color);prev=next;
                }
            }
            void Chips(Vector3 p, float t, int count, float reach, Color color, float rotation)
            {
                float fade=Fade(t), travel=Out(t);
                for(int i=0;i<count;i++) {
                    float angle = i*2.39996f + rotation;
                    var ray = Radial(angle);
                    float extent = reach*(.65f+.35f*Mathf.Abs(Mathf.Cos(i*2.14f)));
                    var center=p+s*(ray*(.10f+extent*travel)+U*(.15f*travel-.30f*t*t));
                    var skew=Radial(angle+.48f*t);
                    float size=(i%3==0?.125f:.078f)*fade;
                    Blade(center-skew*(size*s),center+skew*(size*s),size*.46f,i%3==1?Pearl:color);
                }
            }
            void Rivet(Vector3 p,Vector3 direction,float length,float width,Color color)
            {
                Blade(p-direction*(length*.55f*s),p+direction*(length*.45f*s),width,color,.44f);
                var flank=Across(direction);
                var body=p-direction*(length*.15f*s)+Front*(width*.54f*s);
                Bar(body-flank*(width*.69f*s),body+flank*(width*.69f*s),.042f,Brass);
            }
            // Revolved enamel sections keep the round contour at game size. Each
            // face has a held lighting value so rolling shells keep a clean glint.
            void SpunBand(Vector3 p, Vector3 axis,float z0,float r0,float z1,float r1, Color color)
            {
                var flank=Across(axis); var a=p+axis*(z0*s); var b=p+axis*(z1*s);
                ink.Quad(a-flank*(r0*1.11f*s),a+flank*(r0*1.11f*s),b+flank*(r1*1.11f*s),b-flank*(r1*1.11f*s),Ink);
                var radial=flank;
                for(int i=1;i<=8;i++) {
                    float angle=i*Tau/8;
                    var next=flank*Mathf.Cos(angle)+Front*Mathf.Sin(angle);
                    var facing=(radial+next)*.5f;
                    float light=Vector3.Dot(facing,(-R+U+Front)*.58f);
                    var paint=light>.65f?Color.Lerp(color,Pearl,.63f):light>.18f?color:Shadow(color);
                    ink.Quad(a+radial*(r0*s),a+next*(r0*s),b+next*(r1*s),b+radial*(r1*s),paint);
                    radial=next;
                }
            }
            void Ignition(Vector3 p,Vector3 direction,float t,Color color,bool twin)
            {
                float pulse=Fall(t/.66f);
                if(pulse<.015f)return;
                var side=Across(direction);
                for(int i=0;i<7;i++){
                    float a=i*Tau/7+.09f;
                    var ray=side*Mathf.Cos(a)+direction*Mathf.Sin(a);
                    var next=side*Mathf.Cos(a+Tau/14)+direction*Mathf.Sin(a+Tau/14);
                    var prev=side*Mathf.Cos(a-Tau/14)+direction*Mathf.Sin(a-Tau/14);
                    float reach=(i==2?.58f:i%2==0?.41f:.28f)*(twin?.80f:1);
                    var tip=p+ray*((.10f+reach*pulse)*s);
                    var a0=p+prev*((.09f+.09f*pulse)*s);
                    var a1=p+next*((.09f+.09f*pulse)*s);
                    ink.Quad(p,a0,tip,a1,Ink);
                    var lift=Front*(.018f*s);
                    var smaller=Vector3.Lerp(p,tip,.78f)+lift;
                    ink.Tri(p+lift,Vector3.Lerp(p,a0,.79f)+lift,smaller,color);
                    ink.Tri(p+lift,smaller,Vector3.Lerp(p,a1,.79f)+lift,i%3==0?Pearl:Brass);
                }
            }
            void Bullet(Vector3 p,Vector3 axis,float scale,Color body)
            {
                var side=Across(axis);
                var back=p-axis*(.22f*s*scale);
                for(int sign=-1;sign<=1;sign+=2) {
                    var root=p+side*(sign*.034f*s*scale);
                    var corner=back+side*(sign*.23f*s*scale)-axis*(.07f*s*scale);
                    var heel=back+side*(sign*.035f*s*scale);
                    ink.Tri(root,corner,heel,Ink);
                    var centre=(root+corner+heel)/3+Front*(.012f*s);
                    ink.Tri(Vector3.Lerp(root,centre,.17f)+Front*.009f*s,Vector3.Lerp(corner,centre,.19f)+Front*.009f*s,
                        Vector3.Lerp(heel,centre,.19f)+Front*.009f*s,Brass);
                }
                p+=Front*(.019f*s);
                SpunBand(p,axis,-.27f*scale,.084f*scale,-.19f*scale,.12f*scale,Steel);
                SpunBand(p,axis,-.19f*scale,.12f*scale,.075f*scale,.13f*scale,body);
                SpunBand(p,axis,.075f*scale,.134f*scale,.115f*scale,.133f*scale,Brass);
                SpunBand(p,axis,.115f*scale,.128f*scale,.36f*scale,.008f*scale,body);
                var vent=p+Front*(.139f*s*scale)-axis*(.055f*s*scale);
                Bar(vent-axis*(.046f*s*scale),vent+axis*(.046f*s*scale),.048f*scale,Pearl);
            }
            public void Rocket(bool twin,int ordinal)
            {
                float bend=twin?(ordinal%2==0?-.64f:.64f):.26f;
                if(!landed) {
                    float t=fly*(.70f+.30f*fly);
                    var p=Advance(from,at,t,bend,.25f);
                    var axis=Along(from,at,t,bend,.25f);
                    Wake(from,at,t,bend,.25f,.32f,twin?.081f:.11f,tint);
                    var side=Across(axis);
                    for(int i=0;i<3;i++){
                        float k=Mathf.Repeat(t*3.5f+i/3f,1);
                        var spark=p-axis*((.27f+k*.36f)*s)+side*(Mathf.Sin(i*2.63f+k*2)*(.055f+.08f*k)*s);
                        Blade(spark-axis*.065f*s,spark+axis*.05f*s,.040f*(1-k),i==0?Pearl:Brass);
                    }
                    Bullet(p,axis,twin?.85f:1,twin?Color.Lerp(Brass,tint,.55f):tint);
                    return;
                }
                var incoming=Along(from,at,1,bend,.25f);
                if(after<.32f) Wake(from,at,1,bend,.25f,.20f*Fall(after/.32f),.071f*Fall(after/.32f),Pearl);
                var normal=Across(incoming);
                float spread=Out(after);
                Ignition(at,incoming,after,tint,twin);
                // Two swept wings split away from the actual hit like an opening nib.
                for(int sign=-1;sign<=1;sign+=2) {
                    var v=normal*sign*.88f-incoming*.48f;
                    var start=at+v*(.40f*spread*s);
                    Blade(start,start+v*(.32f*Fade(after)*s),.095f*Fade(after),tint);
                }
                Blade(at-incoming*.22f*s,at+incoming*(.56f*Fade(after)*s),.17f*Fall(after),Pearl);
                Chips(at,after,twin?5:7,twin?.52f:.69f,tint,twin?ordinal*1.22f:.25f);
            }
            public void Rail(bool horizontal)
            {
                var ground=Ground();
                Color color=horizontal?Teal:Brass;
                if(!landed) {
                    float t=fly*fly;
                    var p=Advance(from,at,t,0,.13f);
                    var incoming=Along(from,at,t,0,.13f);
                    if(horizontal) {
                        var wing=Radial(fly*4.9f);
                        for(int sign=-1;sign<=1;sign+=2)
                            Blade(p-wing*sign*.06f*s,p+(wing*sign*.36f-incoming*.15f)*s,.115f,color,.38f);
                        ink.Gem(p-incoming*.10f*s,p+incoming*.17f*s,.094f*s,Pearl);
                    }else Rivet(p,incoming,.82f,.105f,color);
                    Wake(from,at,t,0,.13f,.19f,.055f,tint);
                    return;
                }
                var axis=horizontal?Vector3.right:Vector3.forward;
                var side=horizontal?Vector3.forward:Vector3.right;
                float lo=0,hi=0,pitch=float.MaxValue;
                foreach(var cell in footprint) {
                    float along=Vector3.Dot(cell-ground,axis);
                    lo=Mathf.Min(lo,along);hi=Mathf.Max(hi,along);
                    if(Mathf.Abs(along)>.01f)pitch=Mathf.Min(pitch,Mathf.Abs(along));
                }
                if(pitch==float.MaxValue)pitch=s;
                lo=-lo+pitch*.46f;hi+=pitch*.46f;
                float far=Mathf.Max(lo,hi);
                // The wake is one continuous strip from the struck enemy to the
                // travelling edge. Clip its head and tail at each end of the field.
                float travel=Out(after*.97f);
                float head=.13f*s+(far+2.05f*s)*travel;
                var centre=ground+Vector3.up*.16f*s;
                DrawLane(centre,axis,side,hi,head,horizontal);
                DrawLane(centre,-axis,-side,lo,head,horizontal);
            }
            void DrawLane(Vector3 centre,Vector3 axis,Vector3 side,float extent,float head,bool sweep)
            {
                float reach=(sweep?2.55f:2.12f)*s;
                float tail=Mathf.Max(0,head-reach), end=Mathf.Min(head,extent);
                if(end-tail<.002f)return;
                float fade=Fade(after);
                var start=centre+axis*tail;
                var previous=start;float previousWidth=0;
                for(int j=0;j<=12;j++) {
                    float d=Mathf.Lerp(tail,end,j/12f);
                    float q=Mathf.Clamp01(1-(head-d)/reach);
                    float width=Mathf.Sin(Mathf.PI*Mathf.Pow(q,sweep?2.5f:3.6f))*(sweep?.19f:.17f)*s*fade;
                    float curve=sweep?Mathf.Sin(q*Tau+.25f)*.10f*s*fade:0;
                    var p=centre+axis*d+side*curve;
                    if(j>0){
                        var a=previous;var w=previousWidth;
                        ink.Quad(a-side*w,p-side*width,p+side*width,a+side*w,Ink);
                        var lift=Vector3.up*.024f*s;
                        var hue=sweep?Teal:Brass;
                        ink.Quad(a-side*(w*.75f)+lift,p-side*(width*.75f)+lift,p+side*(width*.76f)+lift,a+side*(w*.76f)+lift,hue);
                        ink.Quad(a-side*(w*.25f)+lift*2,p-side*(width*.25f)+lift*2,p+side*(width*.10f)+lift*2,a+side*(w*.10f)+lift*2,Pearl);
                        // A second, narrower wake trails the blade on the outside.
                        var edge=side*(sweep?-.19f:.17f)*s*fade;
                        ink.Quad(a+edge-side*(w*.18f),p+edge-side*(width*.18f),p+edge+side*(width*.18f),a+edge+side*(w*.18f),Shadow(hue));
                    }
                    previous=p;previousWidth=width;
                }
            }
            public void GroundWave(int radius)
            {
                var ground=Ground();
                if(!landed) {
                    float t=fly*fly;
                    var p=Advance(from,ground,t,0,.62f);
                    var axis=Along(from,ground,t,0,.62f);
                    Wake(from,ground,t,0,.62f,.22f,.085f,Brass);
                    Rivet(p,axis,.48f,.20f,Brass);
                    return;
                }
                float dx=float.MaxValue,dz=float.MaxValue;
                var lo=ground;var hi=ground;
                foreach(var p in footprint) {
                    lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);
                    float x=Mathf.Abs(p.x-ground.x),z=Mathf.Abs(p.z-ground.z);
                    if(x>.01f)dx=Mathf.Min(dx,x);
                    if(z>.01f)dz=Mathf.Min(dz,z);
                }
                if(dx==float.MaxValue)dx=s;
                if(dz==float.MaxValue)dz=s;
                // The Manhattan front reaches the outermost affected cell centres.
                // The board limits cut the front off rather than bending it along an edge.
                float crest=Mathf.Lerp(.12f,radius,Out(Mathf.Clamp01(after/.80f)));
                float width=Mathf.Min(crest*.62f,(.18f+.08f*crest)*Fade(after));
                for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2) {
                    float maxX=(sx<0?ground.x-lo.x:hi.x-ground.x)/dx+.48f;
                    float maxZ=(sz<0?ground.z-lo.z:hi.z-ground.z)/dz+.48f;
                    var x=Vector3.right*(sx*dx);
                    var z=Vector3.forward*(sz*dz);
                    var p=ground+Vector3.up*.075f*s;
                    WaveBand(p,x,z,maxX,maxZ,crest-width,crest,Ink);
                    WaveBand(p+Vector3.up*.036f*s,x,z,maxX,maxZ,crest-width*.84f,crest-width*.12f,
                        sz<0?Cinder:Color.Lerp(Cinder,Brass,.48f));
                    WaveBand(p+Vector3.up*.074f*s,x,z,maxX,maxZ,crest-width*.47f,crest-width*.20f,Pearl);
                    if(crest>.36f)WaveBand(p,x,z,maxX,maxZ,crest-width*1.42f,crest-width*1.17f,Shadow(Cinder));
                }
                foreach(var point in footprint) {
                    var delta=point-ground;delta.y=0;
                    float d=Mathf.Abs(delta.x/dx)+Mathf.Abs(delta.z/dz);
                    if(d<.1f)continue;
                    float t=Mathf.Clamp01((crest-d+.34f)/.65f);
                    float pop=Mathf.Sin(t*Mathf.PI)*Fade(after);
                    if(pop<.05f)continue;
                    var dir=delta.normalized;
                    var p=point-dir*(.08f*s)+Vector3.up*((.08f+.20f*pop)*s);
                    ink.Gem(p,p+(dir*.09f+Vector3.up*.17f)*(s*pop),.07f*pop*s,Brass);
                }
                float fade=Fall(after);
                Chips(ground+Vector3.up*.13f*s,after,5,.31f,tint,.24f);
                if(fade>.05f)ink.Gem(ground,ground+Vector3.up*(.51f*fade*s),.11f*fade*s,Brass);
            }
            void WaveBand(Vector3 p,Vector3 x,Vector3 z,float maxX,float maxZ,float low,float high,Color color)
            {
                low=Mathf.Max(0,low);
                float start=Mathf.Max(0,low-maxZ),end=Mathf.Min(high,maxX);
                if(end<=start || high-low<.001f)return;
                // In one quadrant each side of the diamond follows z = radius - x.
                var first=p+x*start+z*Mathf.Clamp(low-start,0,maxZ);
                var second=p+x*start+z*Mathf.Clamp(high-start,0,maxZ);
                for(int j=1;j<=8;j++){
                    float a=Mathf.Lerp(start,end,j/8f);
                    var lower=p+x*a+z*Mathf.Clamp(low-a,0,maxZ);
                    var upper=p+x*a+z*Mathf.Clamp(high-a,0,maxZ);
                    ink.Quad(first,lower,upper,second,color);
                    first=lower;second=upper;
                }
            }
            public void Breaker(bool brokeArmor)
            {
                if(!landed) {
                    float t=fly*(.52f+.48f*fly);
                    var p=Advance(from,at,t,-.09f,.39f);
                    var axis=Along(from,at,t,-.09f,.39f);var cross=Across(axis);
                    Wake(from,at,t,-.09f,.39f,.20f,.09f,Cinder);
                    Rivet(p,axis,.73f,.21f,Steel);
                    for(int i=0;i<3;i++) {
                        var mid=p+axis*((i-1)*.11f*s)+Front*.11f*s;
                        var edge=cross*((.18f-i*.032f)*s);
                        Bar(mid-edge-axis*.05f*s,mid+edge+axis*.05f*s,.049f,Brass);
                    }
                    return;
                }
                if(!brokeArmor) {
                    var deflect=Radial(.64f);
                    var spark=at+deflect*(.38f*Out(after)*s);
                    Blade(spark-deflect*.16f*Fade(after)*s,spark+deflect*.12f*Fade(after)*s,.069f*Fade(after),Brass);
                    return;
                }
                float fade=Fade(after),k=Out(after);
                // Jagged central seam leaves two separate pieces of buckler on screen.
                for(int sign=-1;sign<=1;sign+=2) {
                    var axis=Radial(sign*(.18f+.55f*after))*sign;
                    var up=Radial(Mathf.PI*.5f+sign*(.18f+.55f*after));
                    var p=at+R*(sign*(.048f+.34f*k)*s)-U*(after*after*.23f*s);
                    var a=p+up*(.23f*fade*s);
                    var b=p+(axis*.23f+up*.15f)*(fade*s);
                    var c=p+(axis*.19f-up*.15f)*(fade*s);
                    var d=p-up*(.30f*fade*s);var dent=p+(axis*.072f-up*.01f)*(fade*s);
                    ink.Quad(a,b,c,dent,Shadow(Brass));ink.Tri(dent,c,d,Steel);
                    Bar(a,b,.056f*fade,Brass);Bar(b,c,.050f*fade,Steel);
                    Bar(a,dent,.052f*fade,Pearl);Bar(dent,d,.049f*fade,Pearl);
                }
                Chips(at,after,6,.65f,Cinder,.35f);
            }
            public void Shackle(bool heavy)
            {
                if(!landed) {
                    float t=fly*fly;
                    var shell=Advance(from,at,t,.16f,.66f);
                    var axis=Along(from,at,t,.16f,.66f);
                    Wake(from,at,t,.16f,.66f,.24f,.068f,Teal);
                    Rivet(shell,axis,.56f,.19f,Teal);
                    return;
                }
                float fade=Fade(after),k=Out(Mathf.Clamp01(after*3.5f));
                var p=at-U*(.13f*s);
                int anchors=heavy?5:3;
                for(int i=0;i<anchors;i++) {
                    var ray=FloorRadial((i+.5f)*Tau/anchors);
                    var basePoint=p+ray*((.18f+.29f*k)*s);
                    var tip=basePoint+(Vector3.up*(heavy?.70f:.54f)-ray*.12f)*(fade*s);
                    ink.Gem(basePoint-ray*.03f*s,tip,.105f*fade*s,i%2==0?Teal:Steel);
                    var bend=Vector3.Cross(Vector3.up,ray)*.045f;
                    for(int j=0;j<3;j++) {
                        float q=j*.26f+.12f;
                        var anchor=p+ray*(q*.43f*k*s)+Vector3.up*((.19f-.13f*Mathf.Sin(q*Mathf.PI))*s);
                        var span=(ray*.080f+Vector3.up*.022f)*(k*fade*s);
                        var shoulder=(j%2==0?Vector3.up*.056f:bend)*(fade*s);
                        Bar(anchor-span,anchor+shoulder,.044f*fade,Brass);
                        Bar(anchor+shoulder,anchor+span,.044f*fade,Brass);
                        Bar(anchor+span,anchor-shoulder,.044f*fade,Steel);
                        Bar(anchor-shoulder,anchor-span,.044f*fade,Steel);
                    }
                }
                Chips(p,after,6,.42f,Teal,.71f);
            }
            public void Bastion()
            {
                if(!landed) {
                    float t=fly*fly;
                    var p=Advance(from,at,t,0,.68f);
                    var axis=Along(from,at,t,0,.68f);
                    Wake(from,at,t,0,.68f,.26f,.12f,Teal);
                    Rivet(p,axis,.62f,.255f,Teal);
                    var flank=Across(axis);
                    for(int i=0;i<2;i++) {
                        var collar=p-axis*((.06f+i*.14f)*s);
                        Arc(collar,flank,axis*.38f+Front*.35f,.2f,Tau+.2f,.215f-i*.035f,.064f,Brass,8);
                    }
                    return;
                }
                float k=Out(after),fade=Fade(after);
                // Segmented heraldic plates concertina away from a warm centre.
                for(int i=0;i<3;i++) {
                    float angle=Tau*i/3+.36f;
                    var d=Radial(angle);var side=Radial(angle+Mathf.PI*.5f);
                    var p=at+d*((.12f+.25f*k)*s);
                    var tip=p+d*(.26f*fade*s);
                    var left=p+side*(.17f*fade*s);
                    var right=p-side*(.17f*fade*s);
                    var heel=p-d*(.10f*fade*s);
                    ink.Quad(heel,left,tip,right,Shadow(Teal));
                    ink.Tri(left,tip,p+Front*.04f*s,Teal);ink.Tri(p+Front*.04f*s,tip,right,Brass);
                    Bar(left,tip,.047f*fade,Pearl);
                }
                Chips(at,after,7,.66f,Brass,.52f);
            }
            public void Mortar()
            {
                var ground=at-Vector3.up*(.065f*s);
                if(!landed) {
                    float t=fly;
                    var p=Advance(from,at,t,-.19f,1.75f);
                    var axis=Radial(.85f+fly*4.0f);
                    Wake(from,at,t,-.19f,1.75f,.27f,.075f,Brass);
                    Color iron=Color.Lerp(Ink,Steel,.66f);
                    SpunBand(p,axis,-.22f,.07f,-.135f,.193f,iron);
                    SpunBand(p,axis,-.135f,.193f,-.012f,.229f,iron);
                    SpunBand(p,axis,-.012f,.23f,.039f,.224f,Brass);
                    SpunBand(p,axis,.039f,.224f,.15f,.172f,iron);
                    SpunBand(p,axis,.15f,.172f,.21f,.080f,iron);
                    SpunBand(p,axis,.21f,.085f,.27f,.07f,Brass);
                    var fuse=p+axis*.37f*s;
                    Bar(p+axis*.16f*s,fuse,.062f,Brass);
                    Blade(fuse-axis*.09f*s,fuse+axis*.13f*s,.066f,Cinder);
                    return;
                }
                foreach(var point in footprint) {
                    var delta=point-ground;delta.y=0;
                    if(delta.sqrMagnitude<.01f)continue;
                    float k=Out(after);
                    var p=Vector3.Lerp(ground,point,k)+Vector3.up*((.11f+.27f*Mathf.Sin(after*Mathf.PI))*s);
                    var axis=delta.normalized;
                    ink.Gem(p-axis*.19f*Fade(after)*s,p+axis*.14f*Fade(after)*s,.085f*Fade(after)*s,Brass);
                }
                // Angular, dark-edged smoke lobes are delayed behind the upward blast.
                var hot=ground+Vector3.up*.20f*s;
                for(int i=0;i<6;i++) {
                    float a=Tau*i/6+.31f;
                    var dir=FloorRadial(a);
                    var p=hot+dir*((.10f+.32f*Out(after))*s)+Vector3.up*((.19f+.40f*after)*s);
                    float puff=(.12f+(i%3)*.045f)*Fade(after);
                    ink.Gem(p-U*puff*s,p+U*puff*s,puff*s,after<.27f?Cinder:Steel);
                }
                for(int i=-1;i<=1;i++) {
                    var axis=(U+R*(i*.60f)).normalized;
                    Blade(hot,hot+axis*((i==0?.83f:.60f)*Fall(after)*s),.13f*Fall(after),i==0?Pearl:Brass);
                }
                Chips(hot,after,8,.72f,Cinder,0);
            }
            public void Siphon(bool returned)
            {
                if(!landed) {
                    float t=fly;
                    var p=Advance(from,at,t,-.38f,.59f);
                    var axis=Along(from,at,t,-.38f,.59f);var side=Across(axis);
                    Wake(from,at,t,-.38f,.59f,.26f,.061f,Rose);
                    for(int sign=-1;sign<=1;sign+=2) {
                        var wing=p+side*(sign*.24f*s)-axis*.10f*s;
                        Blade(wing,p+axis*.25f*s,.082f,Rose);
                        Blade(wing,p-axis*.27f*s,.067f,Shadow(Rose));
                    }
                    return;
                }
                Chips(at,after,4,.37f,Rose,.76f);
                if(!returned)return;
                for(int i=0;i<3;i++) {
                    float t=(after-.065f*i)/(.80f-.035f*i);
                    if(t<0 || t>=1)continue;
                    t=t*t*(3-2*t);
                    var p=Advance(at,from,t,.40f,.36f);
                    var axis=Along(at,from,t,.40f,.36f);
                    float size=1-.16f*i;
                    Blade(p-axis*(.22f*s*size),p+axis*(.13f*s*size),.095f*size,i==1?Pearl:Rose,.71f);
                }
            }
            public void Marksman()
            {
                if(!landed) {
                    float aim=1-Out(fly);
                    for(int i=0;i<4;i++) {
                        float a=Tau*i/4+.28f+aim*.57f;
                        Arc(at,R,U,a-.30f,a+.30f,.24f+.27f*aim,.051f,Brass,3);
                        var ray=Radial(a);
                        Bar(at+ray*(.30f+.29f*aim)*s,at+ray*(.38f+.29f*aim)*s,.055f,Pearl);
                    }
                    if(fly>.36f) {
                        float t=(fly-.36f)/.64f;
                        var p=Advance(from,at,t,0,0);var axis=Along(from,at,t,0,0);
                        Wake(from,at,t,0,0,.28f,.038f,Cinder);
                        Blade(p-axis*.42f*s,p+axis*.30f*s,.072f,Pearl);
                    }
                    return;
                }
                float fade=Fade(after);
                var slash=Radial(.98f);
                Blade(at-slash*((.12f+.24f*Out(after))*s),at+slash*(.46f*s),.12f*fade,Brass,.32f);
                for(int sign=-1;sign<=1;sign+=2) {
                    var curl=at+R*(sign*.16f*Out(after)*s);
                    float a=sign>0?0:Mathf.PI;
                    Arc(curl,R,U,a-.64f,a+.64f,.26f+after*.15f,.058f*fade,Cinder,4);
                }
            }
            public void Scatter()
            {
                if(footprint == null) return;
                for(int i=0;i<footprint.Length;i++) {
                    var hit=footprint[i];
                    float bend=footprint.Length==1?.28f:(i-(footprint.Length-1)*.5f)*.48f;
                    if(!landed) {
                        float t=fly*(.75f+.25f*fly);
                        var p=Advance(from,hit,t,bend,.35f);
                        var axis=Along(from,hit,t,bend,.35f);
                        Wake(from,hit,t,bend,.35f,.20f,.054f,tint);
                        Rivet(p,axis,.41f,.12f,Brass);
                    }else{
                        Chips(hit,after,5,.46f,Brass,i*.9f);
                        var axis=Along(from,hit,1,bend,.35f);
                        Blade(hit-axis*.24f*s,hit+axis*.35f*s,.12f*Fall(after),tint);
                    }
                }
            }
        }
    }
}
