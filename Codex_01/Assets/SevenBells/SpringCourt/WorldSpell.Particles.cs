using UnityEngine;
using static SevenBells.SpellParticleArt;

namespace SevenBells
{
    internal sealed partial class WorldSpell
    {
        enum Gesture { Lance, Shears, Fountain, Fan, Cross, Relay, Stamp, Wall, Rake, Coil, Splinter, Fork, Canopy, Inward, Rain, Spiral }
        readonly struct Score
        {
            public readonly Gesture strike,release;
            public readonly float width,beat;
            public Score(Gesture strike,Gesture release,float width,float beat){this.strike=strike;this.release=release;this.width=width;this.beat=beat;}
        }
        // Each row is a school, in RaidCodex.SpellNames order. The second gesture happens after contact.
        static readonly Score[] Scores={
            new(Gesture.Lance,Gesture.Fan,.74f,.10f), new(Gesture.Shears,Gesture.Splinter,.86f,.12f), default,
            new(Gesture.Fan,Gesture.Lance,1.08f,.14f), new(Gesture.Cross,Gesture.Fountain,1.12f,.16f),
            new(Gesture.Relay,Gesture.Fork,.86f,.085f), new(Gesture.Inward,Gesture.Stamp,.96f,.15f),
            new(Gesture.Wall,Gesture.Canopy,.96f,.17f), new(Gesture.Rake,Gesture.Splinter,1.02f,.095f), new(Gesture.Coil,Gesture.Fountain,1.15f,.20f),
            new(Gesture.Lance,Gesture.Splinter,.82f,.08f), new(Gesture.Shears,Gesture.Inward,.95f,.13f),
            new(Gesture.Fountain,Gesture.Splinter,1.14f,.12f), new(Gesture.Rake,Gesture.Lance,.93f,.10f),
            new(Gesture.Cross,Gesture.Splinter,1.12f,.13f), new(Gesture.Relay,Gesture.Spiral,.89f,.12f),
            new(Gesture.Inward,Gesture.Fountain,.91f,.16f), new(Gesture.Wall,Gesture.Splinter,1.04f,.14f),
            new(Gesture.Rain,Gesture.Rake,1.01f,.12f), new(Gesture.Stamp,Gesture.Cross,1.12f,.20f),
            new(Gesture.Lance,Gesture.Fork,.75f,.070f), new(Gesture.Shears,Gesture.Fork,.87f,.095f),
            new(Gesture.Fountain,Gesture.Fork,1.05f,.115f), new(Gesture.Lance,Gesture.Rake,.97f,.080f),
            new(Gesture.Cross,Gesture.Inward,1.03f,.12f), new(Gesture.Relay,Gesture.Fork,.91f,.085f),
            new(Gesture.Rain,Gesture.Stamp,1.04f,.11f), new(Gesture.Wall,Gesture.Fork,.96f,.13f),
            new(Gesture.Fork,Gesture.Rake,.95f,.105f), new(Gesture.Inward,Gesture.Rain,1.13f,.16f),
            new(Gesture.Lance,Gesture.Canopy,.81f,.14f), new(Gesture.Shears,Gesture.Canopy,.90f,.15f),
            new(Gesture.Fountain,Gesture.Canopy,1.10f,.19f), new(Gesture.Rake,Gesture.Fan,.98f,.14f),
            new(Gesture.Cross,Gesture.Canopy,1.04f,.19f), new(Gesture.Relay,Gesture.Spiral,.92f,.13f),
            new(Gesture.Inward,Gesture.Canopy,.98f,.20f), new(Gesture.Wall,Gesture.Fountain,1.02f,.18f),
            new(Gesture.Rake,Gesture.Canopy,.93f,.145f), new(Gesture.Spiral,Gesture.Canopy,1.14f,.22f),
            new(Gesture.Lance,Gesture.Rain,.84f,.11f), new(Gesture.Shears,Gesture.Fork,.91f,.13f),
            new(Gesture.Rain,Gesture.Fountain,1.04f,.145f), new(Gesture.Rake,Gesture.Lance,.94f,.11f),
            new(Gesture.Cross,Gesture.Spiral,1.05f,.16f), new(Gesture.Relay,Gesture.Inward,.93f,.13f),
            new(Gesture.Stamp,Gesture.Coil,.99f,.17f), new(Gesture.Wall,Gesture.Rain,1.03f,.145f),
            new(Gesture.Fan,Gesture.Rake,.94f,.125f), new(Gesture.Spiral,Gesture.Rain,1.12f,.21f)
        };
        SpellParticleEmitter particles;
        bool scored;
        uint grain;
        float NextGrain(){
            grain^=grain<<13;grain^=grain>>17;grain^=grain<<5;
            return (grain>>8)*(1f/16777216f);
        }
        float SignedGrain()=>2*NextGrain()-1;
        void ArmParticles()
        {
            scored=form>=0 && form<10 && !(element==0 && form==2);
            if(!scored && !Meteor)return;
            particles??=new SpellParticleEmitter(root,particleArt);
            particles.Begin(element);
            grain=1u+((uint)(element*10+form+1)*2654435761u ^ CastNumber*2246822519u ^ (primary?123u:9991u));
            if(grain==0)grain=1;
        }
        void Speck(Layer layer,Vector3 p,Vector3 v,float diameter,float life,Color32 color)
        {
            var angles=new Vector3(SignedGrain()*70,NextGrain()*360,NextGrain()*360);
            if(layer==Layer.Fragment && element==1)angles=new Vector3(SignedGrain()*24,NextGrain()*180,SignedGrain()*34);
            if(layer==Layer.Vapour && element==0)angles.z=SignedGrain()*26;
            particles.Emit(layer,p,v,diameter*size,life,color,angles,grain);
        }
        void FlightBeat(float phase)
        {
            Vector3 p=FlightPoint(phase,0);
            var dir=(FlightPoint(phase+.025f,0)-FlightPoint(phase-.025f,0)).normalized;
            var side=Vector3.Cross(dir,Mathf.Abs(dir.y)>.92f?Right:Up).normalized;
            var palette=Palette[element];float power=primary?1:.68f;
            // The wake samples the actual trajectory, including delayed links between enemies.
            int count=primary?3:1;
            for(int i=0;i<count;i++){
                float sign=(i%2==0?1:-1);
                var at=p+side*sign*(.04f+.12f*NextGrain())*size;
                var vel=(-dir*(.38f+.53f*NextGrain())+side*SignedGrain()*.56f+Up*.28f)*size;
                switch(element){
                    case 0:
                        if(i==0)Speck(Layer.Vapour,at,vel,.24f*power,.13f,palette.body);
                        Speck(Layer.Glint,at,vel+Up*.86f,.10f*power,.25f,palette.edge);break;
                    case 1:
                        Speck(Layer.Fragment,at,vel+side*sign*.43f,.28f*power,.33f,palette.body);
                        if(i==0)Speck(Layer.Vapour,p,vel*.4f,.68f*power,.31f,new Color32(144,217,248,157));break;
                    case 2:
                        Speck(Layer.Glint,at,vel*2.2f,.18f*power,.19f,palette.edge);break;
                    case 3:
                        Speck(Layer.Fragment,at,vel+side*sign*1.15f,.32f*power,.42f,i==1?new Color32(149,188,104,255):palette.body);break;
                    default:
                        Speck(Layer.Glint,at,vel+side*sign*.91f,.28f*power,.34f,palette.edge);
                        if(i==0)Speck(Layer.Fragment,at,vel,.23f*power,.32f,palette.body);break;
                }
            }
        }
        void CometCinders(float before,float now)
        {
            if(before>=travel)return;
            if(now>=travel){particles.Clear();return;}
            for(int i=0;i<7;i++){
                float t=(i+.38f)/7f;
                if(before>=t*travel || now<t*travel)continue;
                var axis=MeteorSky.normalized;
                var edge=Vector3.Cross(Up,axis).normalized*(i%2==0?1:-1);
                var at=FlightPoint(t,0)+(axis*.38f+edge*.20f)*MeteorSize;
                var v=(axis*.86f+edge*(.72f+NextGrain()*.45f))*MeteorSize;
                Speck(Layer.Fragment,at,v,.15f,Mathf.Min(.22f,travel-now),Honey);
                Speck(Layer.Glint,at,v*.81f,.095f,Mathf.Min(.16f,travel-now),Vermilion);
            }
        }
        void ScoreBetween(float before,float now)
        {
            if(Stormbolt){StormSparks(before,now);return;}
            var score=Scores[element*10+form];
            if(before>travel+2*score.beat)return;
            int samples=primary?7:3;
            for(int i=0;i<samples;i++){
                float t=(i+.40f)/samples,when=t*travel;
                if(before<when && now>=when)FlightBeat(t);
            }
            float impact=now-travel,prior=before-travel;
            if(prior<0 && impact>=0)Sweep(score.strike,score.width,0);
            if(prior<score.beat && impact>=score.beat)Sweep(score.release,score.width,1);
            float echo=score.beat*(element==2?1.62f:1.92f);
            if(primary && prior<echo && impact>=echo)Sweep(score.release,score.width,2);
        }
        void ThunderChannel(int beat)
        {
            var c=Up*.30f*size;var d=Incoming;var side=Vector3.Cross(Up,d);
            float life=beat==2?.12f:.16f;
            void Channel(Vector3 a,Vector3 b,float width){
                particles.Arc(a,b,width*size,NextGrain()*360,life,grain);
            }
            if(!primary && form!=5){Channel(c+(side*.5f+Up*.6f)*size,c,.8f);return;}
            switch(form){
                case 0:case 3:case 8:
                    Channel(c-d*(form==0?1.20f:1.58f)*size,c+d*(form==0?.55f:1.12f)*size,(beat==0?1.50f:1.0f));
                    if(form!=0)Channel(c,c+(side*(beat%2==0?1:-1)*.79f+d*.52f)*size,.84f);break;
                case 1:case 5:
                    var span=Vector3.ClampMagnitude(from,form==5?3.4f:1.9f);
                    Channel(c+span,c,1.48f);Channel(c,c+(side*(beat%2==0?1:-1)*.75f+Up*.35f)*size,.83f);break;
                case 2:case 6:case 9:
                    int fingers=form==9?3:form==2?2:1;
                    for(int i=0;i<fingers;i++){
                        var flank=Rad(i*Tau/fingers+.66f*beat);
                        Channel(c+(Up*(form==6?2.40f:1.74f)+flank*.48f)*size,c+flank*.13f*size,form==6?2.08f:1.44f);
                    }
                    break;
                case 4:
                    for(int i=0;i<4;i++)Channel(c,c+Rad(i*Tau/4)*1.18f*size,1.22f);break;
                case 7:
                    for(int i=-1;i<2;i++)Channel(from+c+(Right*i*.62f+Up*1.30f)*size,from+c+Right*i*.45f*size,1.18f);
                    Channel(c+Up*.86f*size,c,1.13f);break;
            }
        }
        void Sweep(Gesture gesture,float radius,int beat)
        {
            if(element==2)ThunderChannel(beat);
            int count=primary?(beat==0?12:beat==1?9:5):(beat==0?4:2);
            Vector3 d=Incoming,side=Vector3.Cross(Up,d);
            var origin=Up*(.24f*size);
            if(form==7 && primary && beat==0)origin+=from;
            for(int i=0;i<count;i++){
                float u=(i+.5f)/count, a=Tau*u,sign=(i%2==0?1:-1),hand=sign;
                float reach=(radius*(.8f+.27f*NextGrain()))*size;
                Vector3 radial=Rad(a+.17f*beat), tangent=Vector3.Cross(Up,radial);
                Vector3 offset,velocity;
                switch(gesture){
                    case Gesture.Lance:
                        offset=d*(u-.5f)*.80f+side*SignedGrain()*.13f;
                        velocity=d*(3.6f+3.6f*u)+side*(.9f*SignedGrain())+Up*(.2f+u);break;
                    case Gesture.Shears:
                        float arc=u*Mathf.PI*1.55f+beat*.5f;
                        offset=side*(hand*Mathf.Cos(arc)*.64f)+d*(Mathf.Sin(arc)*.49f)+Up*(.1f+.26f*u);
                        velocity=side*(-hand*Mathf.Sin(arc)*3.9f)+d*(Mathf.Cos(arc)*3.2f)+Up*.55f;break;
                    case Gesture.Fountain:
                        offset=radial*(.07f+.21f*u);velocity=radial*(1.45f+2.45f*NextGrain())+Up*(3.2f+3.25f*NextGrain());break;
                    case Gesture.Fan:
                        float fan=(u-.5f)*1.40f;
                        var finger=d*Mathf.Cos(fan)+side*Mathf.Sin(fan);
                        offset=-d*.42f+finger*.30f;velocity=finger*(3.8f+2.7f*NextGrain())+Up*(.85f+1.65f*NextGrain());break;
                    case Gesture.Cross:
                        var spoke=Rad((i%4)*Mathf.PI*.5f);
                        offset=spoke*(.13f+.53f*u);
                        velocity=spoke*(2.6f+2.8f*u)+Up*(.30f+.85f*NextGrain());break;
                    case Gesture.Relay:
                        float q=.20f+.80f*u;
                        offset=from*(1-q)/reach+side*Mathf.Sin(q*Tau*1.5f)*.13f;
                        velocity=d*(2.2f+2.6f*u)+side*sign*(.6f+u)+Up*(.24f+.75f*u);break;
                    case Gesture.Stamp:
                        offset=radial*(.55f+.16f*NextGrain())+Up*.82f;velocity=-Up*(2.8f+u)+radial*1.35f;break;
                    case Gesture.Wall:
                        offset=Right*((u-.5f)*1.95f)+Forward*(.17f*Mathf.Cos(u*Mathf.PI))+Up*.06f;
                        velocity=Up*(2.4f+3.0f*Mathf.Sin(u*Mathf.PI))+Right*((u-.5f)*1.3f);break;
                    case Gesture.Rake:
                        offset=d*((u-.5f)*1.67f)+side*SignedGrain()*.10f;
                        velocity=d*(2.3f+u)+side*sign*(1.24f+u)+Up*(1.25f+1.8f*u);break;
                    case Gesture.Coil:
                        offset=radial*(.54f+.20f*beat)+Up*(u*.69f);
                        velocity=tangent*(3.3f+.8f*u)-radial*.65f+Up*(1.65f+u);break;
                    case Gesture.Splinter:
                        offset=radial*(.13f+.31f*NextGrain());velocity=radial*(1.8f+3.4f*NextGrain())+Up*(1.25f+2.93f*NextGrain());break;
                    case Gesture.Fork:
                        var branch=Quaternion.AngleAxis((i%3-1)*44+beat*13,Up)*d;
                        offset=branch*(.10f+.64f*u);velocity=branch*(3.9f+2.2f*u)+side*SignedGrain()*.65f+Up*(.42f+u);break;
                    case Gesture.Canopy:
                        offset=radial*(.32f+.32f*u)+Up*(.34f+.22f*u);velocity=radial*(1.65f+1.35f*u)+tangent*1.15f+Up*(1.25f+NextGrain());break;
                    case Gesture.Inward:
                        offset=radial*(.88f+.31f*NextGrain())+Up*.38f;velocity=-radial*(3.1f+.8f*u)+Up*.23f;break;
                    case Gesture.Rain:
                        offset=radial*Mathf.Sqrt(u)*.89f+Up*(.85f+u*.96f);velocity=-Up*(4.2f+1.75f*u)+d*.65f;break;
                    default: // An uncoiling helix with a rising centre.
                        radial=Rad(a*1.65f+.82f*beat);offset=radial*(.18f+.72f*u)+Up*(.22f+.47f*u);
                        velocity=Vector3.Cross(Up,radial)*3.2f+radial*1.2f+Up*(1.5f+u);break;
                }
                ReleaseGrain(origin+offset*reach,velocity*reach,beat,i);
            }
        }
        void ReleaseGrain(Vector3 at,Vector3 v,int beat,int i)
        {
            var color=Palette[element];
            float s=(.78f+.44f*NextGrain())*(primary?1:.74f)*(beat==2?.64f:1f);
            float life=.32f+.23f*NextGrain();
            switch(element){
                case 0:
                    if(i%2==0)Speck(Layer.Vapour,at,v*.48f,(beat==0?1.0f:.73f)*s,life*.94f,color.body);
                    if(i%2==0)Speck(Layer.Glint,at,v,.12f*s,life*.72f,color.edge);
                    if(i%3==1)Speck(Layer.Fragment,at,v*.83f,.30f*s,life,new Color32(223,107,57,255));break;
                case 1:
                    if(CutIce){
                        if(i%2==0)Speck(Layer.Fragment,at,v*.81f,(beat==0?.53f:.31f)*s,life,
                            i%4==0?new Color32(105,182,202,255):new Color32(67,146,176,255));
                        if(beat==0 && i%4==1)Speck(Layer.Vapour,at,v*.20f,.71f*s,life*.86f,new Color32(119,193,206,137));
                        if(i%5==2)Speck(Layer.Glint,at,v*.80f,.16f*s,life*.60f,color.edge);
                        break;
                    }
                    Speck(Layer.Fragment,at,v,(beat==0?.69f:.42f)*s,life+.10f,i%3==0?color.edge:color.body);
                    if(i%3==0)Speck(Layer.Vapour,at,v*.27f,1.10f*s,life*.91f,new Color32(151,216,249,181));
                    if(i%2==0)Speck(Layer.Glint,at,v*.88f,.22f*s,life*.72f,color.edge);break;
                case 2:
                    if(i%2==0)Speck(Layer.Glint,at,v*1.18f,.16f*s,life*.45f,color.edge);
                    if(form==7 && i%4==0)Speck(Layer.Vapour,at,v*.21f,.39f*s,.13f,color.body);
                    if(i%2==0)Speck(Layer.Fragment,at,v*.83f,.21f*s,.19f,color.body);break;
                case 3:
                    // A clasp sheds a couple of small tips as its coils release.
                    if(form==5){
                        if(beat>0 && i<2)Speck(Layer.Fragment,at,v*.35f,.22f*s,life*.62f,color.edge);
                        break;
                    }
                    var petal=(form==6 || form==8 || form==9) && i%3==0;
                    var leaf=petal?(i%2==0?new Color32(232,159,141,255):new Color32(184,89,108,255)):color.body;
                    Speck(Layer.Fragment,at,v*.78f,(petal?.45f:.58f)*s,life+.15f,leaf);
                    if(form==4 && i%3==0)Speck(Layer.Vapour,at,v*.21f,.63f*s,life,new Color32(162,185,107,143));
                    if(beat==0 && i%5==0)Speck(Layer.Glint,at,v*.52f,.095f*s,life*.72f,color.edge);break;
                default:
                    if(i%3==0)Speck(Layer.Glint,at,v,.23f*s,life*.75f,color.edge);
                    if(i%3==1)Speck(Layer.Fragment,at,v*.67f,.34f*s,life,color.body);
                    if(form==4 && beat==0 && i%4==0)Speck(Layer.Vapour,at,v*.14f,.70f*s,.22f,color.body);break;
            }
        }
    }
}
