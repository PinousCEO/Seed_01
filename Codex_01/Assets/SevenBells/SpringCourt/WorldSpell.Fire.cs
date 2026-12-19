using UnityEngine;

namespace SevenBells
{
    internal sealed partial class WorldSpell
    {
        static readonly Color32 Soot=new(118,39,52,75), Vermilion=new(225,68,47,157), Honey=new(255,182,88,214);
        static readonly Color32 Cinder=new(79,46,58,83), Copper=new(209,92,51,155), Glass=new(75,44,63,98);
        Vector3 Incoming {
            get{
                var axis=Vector3.ProjectOnPlane(-from,Up);
                return axis.sqrMagnitude>.001f?axis.normalized:Forward;
            }
        }

        void Brush(Vector3 start,Vector3 bend,Vector3 end,Vector3 across,float width,Color32 ink,Color32 pigment,Color32 light)
        {
            if(scored)width*=.73f;
            if(width<.004f)return;
            const int count=10;
            for(int i=0;i<count;i++){
                float u=i/(count-1f),v=1-u;
                sweep[i]=start*(v*v)+bend*(2*u*v)+end*(u*u);
                breadth[i]=width*Mathf.Sin(Mathf.PI*u)*(.70f+.60f*u);
            }
            g.PaintedBand(sweep,breadth,count,across,ink,pigment,light);
        }
        void Crescent(Vector3 center,Vector3 u,Vector3 v,float angle,float span,float radius,float width,
            Color32 ink,Color32 pigment,Color32 light)
        {
            if(scored)width*=.54f;
            if(width<.004f || radius<.008f)return;
            for(int i=0;i<16;i++){
                float q=i/15f,a=angle+q*span;
                sweep[i]=center+(u*Mathf.Cos(a)+v*Mathf.Sin(a))*radius;
                breadth[i]=width*Mathf.Sin(q*Mathf.PI);
            }
            g.PaintedBand(sweep,breadth,16,Vector3.Cross(u,v),ink,pigment,light,true);
        }
        // Work in the flight plane. Alternating bends and a widening flame belly give
        // each tongue a torn tip while preserving its momentum along the attack.
        void FlameTongue(Vector3 foot,Vector3 vector,Vector3 across,float width,float curl,float beat)
        {
            if(width<.004f || vector.sqrMagnitude<.0001f)return;
            var axis=vector.normalized;
            across=Vector3.ProjectOnPlane(across,axis).normalized;
            if(across.sqrMagnitude<.01f)across=Vector3.Cross(axis,Mathf.Abs(axis.y)>.92f?Right:Up).normalized;
            var depth=Vector3.Cross(axis,across);
            for(int i=0;i<16;i++){
                float u=i/15f;
                float flow=Mathf.Sin(u*6.6f-beat)*u*u;
                sweep[i]=foot+vector*u+across*(Mathf.Sin(u*Mathf.PI)*curl+flow*width*1.52f)
                    +depth*(width*.63f*Mathf.Sin(Mathf.PI*u)*Mathf.Cos(beat*.51f+u*4));
                breadth[i]=width*(.08f+Mathf.Sin(Mathf.PI*Mathf.Pow(u,.83f)))*(1-.40f*u)*
                    (1+.26f*Mathf.Sin(u*10-beat));
            }
            g.FlameFold(sweep,breadth,across,depth,beat*.63f);
        }
        void FireApproach(float t,Vector3 head,Vector3 dir)
        {
            var p=Up*.16f*size;var d=Incoming;var side=Vector3.Cross(Up,d);
            float s=size,w=size*(.36f+.64f*Smooth(t/.25f));
            switch(form){
                case 0:
                case 1:
                {
                    // A round core, two trailing tongues and a small hot spot.
                    // Limit tail length to the distance travelled at launch.
                    float radius=w*(form==0?.265f:.225f);
                    var front=head+Up*radius*.29f;
                    var tail=FlightPoint(Mathf.Max(0,t-.17f),0);
                    var v=front-tail;
                    if(v.sqrMagnitude>.008f){
                        FlameTongue(tail,v,side,radius*.76f,radius*.44f,t*10);
                        FlameTongue(tail+v*.19f+side*radius*.92f,v*.77f,side,radius*.34f,-radius*.18f,t*12);
                    }
                    for(int k=0;k<7;k++){
                        float a=k*Mathf.PI/7,b=(k+1)*Mathf.PI/7;
                        g.Tube(front+Up*(Mathf.Cos(a)*radius),front+Up*(Mathf.Cos(b)*radius),
                            Mathf.Sin(a)*radius,Mathf.Max(.001f,Mathf.Sin(b)*radius),k<2?Honey:Vermilion,k<3?Honey:Soot,12);
                    }
                    var sun=front+(Up*.46f-Forward*.57f-Right*.21f)*radius;
                    g.Gem(sun-Up*radius*.59f,sun+Up*radius*.59f,radius*.55f,Honey,FrostWhite,.5f,1,10);
                    break;
                }
                case 3:
                    FlameTongue(head-d*.92f*s,d*1.05f*s,side,.28f*w,.12f*w,t*9);
                    break;
                case 4:
                    for(int i=0;i<4;i++){
                        float a=i*Tau/4;
                        Crescent(p,Right,Forward,a-.53f,1.05f,(.78f-.49f*t)*s,.095f*w,Cinder,Copper,Honey);
                    }
                    break;
                case 5: FireLink(t,Unit(t-.68f),1);break;
                case 6:
                    for(int i=0;i<3;i++){
                        float a=i*Tau/3+.54f*t;
                        Crescent(p+Up*((.15f+.82f*(1-t))*s),Right,Forward,a,1.02f,(.91f-.48f*t)*s,.12f*w,Cinder,Copper,Honey);
                    }
                    break;
                case 7:
                    FlameTongue(head-d*.50f*s,d*.62f*s+Up*.42f*s,side,.17f*w,.12f*s,t*7);
                    for(int i=-1;i<=1;i++)FlameTongue(from+p+Right*i*.37f*s,
                        Up*(.24f+.68f*t)*s,Right,.17f*w,i*.07f*s,t*5+i);
                    break;
                case 8:
                    for(int i=-1;i<=1;i++){
                        var front=head+side*i*.20f*s+Up*.19f*s;
                        g.Gem(front-dir*.54f*s,front+dir*(.37f-.13f*Mathf.Abs(i))*s,.13f*w,Glass,Copper,.60f,.45f,4);
                    }
                    break;
                case 9:
                    for(int i=0;i<3;i++){
                        var center=p+Up*((.34f+.86f*(1-t))*s);
                        Crescent(center,Right,Forward+Up*.44f,i*Tau/3+t*2.14f,1.78f,(.34f+.37f*t)*s,
                            .15f*w,Soot,Vermilion,Honey);
                    }
                    break;
            }
        }


        void FireLink(float head,float tail,float strength){
            // Two separate runners braid along the real link between successive foes.
            var axis=(-from).normalized;
            var side=Vector3.Cross(Up,axis);
            for(int hand=-1;hand<=1;hand+=2){
                for(int j=0;j<16;j++){
                    float u=j/15f,q=Mathf.Lerp(tail,head,u);
                    var weave=(side*Mathf.Sin(q*Tau*1.4f)+Up*Mathf.Cos(q*Tau*1.4f))*
                        (hand*.21f*size*Mathf.Sin(q*Mathf.PI));
                    sweep[j]=from*(1-q)+weave+Up*(.22f+.28f*Mathf.Sin(q*Mathf.PI))*size;
                    breadth[j]=.13f*size*strength*Mathf.Sin(u*Mathf.PI);
                }
                g.PaintedBand(sweep,breadth,16,side+Up*.48f,Soot,hand<0?Copper:Vermilion,Honey);
            }
        }
        void FireImpact(float t)
        {
            var d=Incoming;var side=Vector3.Cross(Up,d);
            float s=size,w=Window(t,.09f,.52f)*s;
            var p=Up*(.31f*s);
            switch(form)
            {
                case 0:
                    float reach=s*(.10f+.53f*(1-(1-t)*(1-t)));
                    for(int i=0;i<5;i++){
                        var radial=Rad(i*Tau/5+.48f);
                        var basePoint=p+radial*reach*.44f;
                        FlameTongue(basePoint,radial*reach*.61f+Up*(.33f+.21f*(i%2))*w,side,
                            .095f*w,.064f*w,t*7+i);
                    }
                    g.Arc(p,Right,Forward,0,Tau,reach,.032f*w,Vermilion,Honey);
                    break;
                case 1: // Two passing cuts, with the second edge catching up after the first.
                    for(int h=-1;h<=1;h+=2){
                        float q=Unit((t-(h>0?.12f:0))/.86f);
                        var plane=(Forward*.59f+Up*.81f+Right*.27f*h).normalized;
                        Crescent(p+Up*.23f*s,Right*h,plane,-1.80f+2.6f*q,2.23f,.79f*s,
                            .21f*Window(q,.10f,.60f)*s,Soot,Vermilion,Honey);
                    }
                    break;
                case 3: // A horizontal blast of furnace flame, along the struck column.
                    for(int k=-1;k<=1;k++){
                        float q=Unit((t-.045f*Mathf.Abs(k))/.90f);
                        var start=p+d*((-1.05f+.62f*q)*s);
                        var tip=p+(d*(.12f+1.52f*Smooth(q/.55f)-.13f*Mathf.Abs(k))+
                            side*k*(.32f+.16f*q)+Up*(.24f+.11f*Mathf.Cos(k+q*8)))*s;
                        FlameTongue(start+side*k*.115f*s,tip-start,side,(k==0?.36f:.23f)*w,k*.18f*s,7*q+k);
                    }
                    break;
                case 4: // Four hollow wave fronts, leaving visible space between branches.
                    for(int i=0;i<4;i++){
                        float a=i*Tau/4;
                        float distance=(.20f+1.03f*(1-Mathf.Pow(1-t,3)))*s;
                        Crescent(p,Right,Forward+Up*.22f,a-.58f,1.16f,distance,.16f*w,Cinder,Copper,Honey);
                        var tip=p+Rad(a)*distance;
                        g.Gem(tip,tip+(Rad(a)*.12f+Up*.23f)*w,.053f*w,Cinder,Copper);
                    }
                    break;
                case 5: FireLink(1,Smooth(t/.85f),w/s);break;
                case 6: // A hot three-jawed brand closes around the leading foe and stamps down.
                    for(int i=0;i<3;i++){
                        var radial=Rad(i*Tau/3+.33f);var tangent=Vector3.Cross(Up,radial);
                        float close=1-Smooth(t/.30f);
                        var foot=p+radial*((.37f+.47f*close)*s)+Up*.62f*close*s;
                        Brush(foot+tangent*.30f*s,foot+radial*.33f*s,foot-tangent*.29f*s,Up,.13f*w,Cinder,Copper,Honey);
                        Brush(foot,foot-radial*.18f*s,foot-radial*.36f*w,Up,.075f*w,Soot,Vermilion,Honey);
                    }
                    break;
                case 7: // The gate draws a curtain while the leading foe receives a single lick.
                    for(int k=-2;k<=2;k++){
                        float h=.60f+.24f*(2-Mathf.Abs(k));
                        var foot=from+Right*k*.29f*s+p;
                        Brush(foot,foot+(Up*h*.65f+Right*.17f)*w,foot+(Up*h-Right*.07f)*w,
                            Right,.22f*w,Soot,Vermilion,Honey);
                    }
                    FlameTongue(p,Up*.85f*w,Right,.21f*w,.16f*w,t*6);
                    break;
                case 8: // Obsidian splinters split along the row. Black glass holds the orange edge.
                    for(int k=-3;k<=3;k++){
                        float q=Unit((t-Mathf.Abs(k)*.037f)/.85f);
                        float f=Window(q,.21f,.47f)*s;
                        var foot=p+d*(k*.29f*s);
                        var tip=foot+(d*(.23f+.21f*q)+Up*(.54f+.35f*Noise(k+5)))*f;
                        g.Gem(foot,tip,.14f*f,Glass,Copper,.68f,.44f,4);
                        Brush(foot+side*.05f*f,(foot+tip)*.50f+side*.11f*f,tip,side,.044f*f,Cinder,Vermilion,Honey);
                    }
                    break;
                case 9: // Three rotating tongues peel from the aperture, exposing the hollow hub.
                    for(int k=0;k<3;k++){
                        float a=k*Tau/3+2*t;
                        var radial=Rad(a);var tangent=Vector3.Cross(Up,radial);
                        var center=p+Up*.29f*s;
                        Crescent(center,Right,Forward+Up*.36f,a,1.88f,(.87f-.36f*t)*s,.20f*w,Soot,Vermilion,Honey);
                        Brush(center+radial*.22f*s,center+tangent*.58f*s+Up*.49f*w,center+radial*.84f*s,
                            Up,.12f*w,Copper,Vermilion,Honey);
                    }
                    break;
            }
        }
    }
}
