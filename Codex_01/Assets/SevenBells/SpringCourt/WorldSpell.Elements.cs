using UnityEngine;

namespace SevenBells
{
    internal sealed partial class WorldSpell
    {
        readonly Vector3[] flamePath=new Vector3[9];
        readonly float[] flameWidths=new float[9];
        readonly Color32[] flameTints=new Color32[9];

        void FlyingEmber(Vector3 head,Vector3 dir,float s,float t,float flightSpread)
        {
            float radius=form==2?.23f:.16f;
            g.Gem(head-dir*(.59f*s),head,radius*s,Mid,Lit,.70f,.83f,7);
            var side=Vector3.Cross(dir,Mathf.Abs(dir.y)>.92f?Right:Up).normalized;
            var other=Vector3.Cross(dir,side);
            for(int i=0;i<4;i++)
            {
                for(int j=0;j<9;j++)
                {
                    float q=j/8f,angle=i*Tau/4+t*4+q*2.1f;
                    float trail=Mathf.Max(0,t-q*(i==0?.31f:.22f));
                    flamePath[j]=FlightPoint(trail,flightSpread)-dir*.08f*s
                        +(side*Mathf.Cos(angle)+other*Mathf.Sin(angle))*((.065f+.12f*q)*s);
                    flameWidths[j]=(.015f+.12f*(1-q))*s*(1-q);
                    flameTints[j]=Color32.Lerp(Lit,Mid,Mathf.Min(1,q*1.45f));
                }
                g.Stroke(flamePath,flameWidths,flameTints,9,.66f);
                if(HasWake && i%2==0)Firelight(9,side+other);
            }
        }

        void Firelight(int count,Vector3 across)
        {
            for(int j=0;j<count;j++)breadth[j]=flameWidths[j]*2.6f;
            lightGeometry.LightBand(flamePath,breadth,count,across,new Color32(255,135,38,157));
        }

        void FlyingIce(Vector3 head,Vector3 dir,float s,float t)
        {
            float length=form==2?1.5f:1.1f;
            g.Gem(head-dir*(length*s),head,(.17f+(form==2?.13f:0))*s,Dark,Lit,.40f,.83f,6);
            var wing=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Right:Up).normalized;
            for(int i=-1;i<=1;i+=2)
            {
                var p=head-dir*(.60f*s)+wing*(i*(.13f+.06f*Mathf.Sin(t*4))*s);
                g.Gem(p-dir*(.40f*s)+wing*(i*.16f*s),p+dir*.25f*s,.085f*s,Mid,Lit,.45f,.65f);
            }
        }

        void Glacier(float t)
        {
            for(int i=0;i<7;i++)
            {
                float lag=i==0?0:.055f+.053f*(i%3),q=Unit((t-lag)/(1-lag));
                if(q<=0)continue;
                var dir=Rad(i*2.40f+.38f);float side=i==0?0:.18f+.38f*Noise(i);
                var foot=dir*(side*size);
                float h=(i==0?1.7f:.69f+.65f*Noise(i+1))*size;
                float rise=1-Mathf.Pow(1-Unit(q/.38f),3);
                float split=Smooth((q-.54f)/.46f),remain=1-split;
                var axis=(Up+dir*(i==0?.13f:.35f+.70f*Noise(i))).normalized;
                var knee=foot+axis*(h*.66f*rise);
                float r=(i==0?.32f:.13f+.10f*Noise(i))*size*rise*remain;
                // The lower prismatic shaft stays embedded while the beveled tip breaks away.
                g.Tube(foot+Up*.03f,knee,r*.78f,r,Dark,Mid,6);
                var cap=knee+dir*(split*.48f*size)+Up*(Mathf.Sin(split*Mathf.PI)*.28f*size);
                g.Gem(cap-axis*.035f*size,cap+axis*(h*.36f*rise*remain)+dir*(.13f*split*size),r*1.04f,Mid,Lit,.10f,.94f,6);
                if(i>0 && q>.53f)
                {
                    var chip=cap+dir*(split*.58f*size)+Up*(.19f*remain*size);
                    g.Gem(chip,chip+(dir+Up)*(.21f*size*remain),r*.45f,Mid,Lit);
                }
            }
        }

        // Clip a single channel for both the outgoing leader and the fading return stroke.
        void Discharge(Vector3 start,Vector3 end,float s,float time,int seed,float tail=0,float front=1)
        {
            Vector3 delta=end-start;
            float length=delta.magnitude;
            if(length<.002f || s<.004f || front<=tail)return;
            var dir=delta/length;
            var side=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Right:Up).normalized;
            var normal=Vector3.Cross(side,dir);
            int segments=Mathf.Clamp(Mathf.CeilToInt(length*4),4,19);
            float amplitude=Mathf.Min(.25f*size,length*.19f);
            Vector3 previous=start;
            for(int i=1;i<=segments;i++)
            {
                float v=(float)i/segments,u=(i-1f)/segments;
                int salt=i+seed*17;
                float bend=amplitude*Mathf.Sin(Mathf.PI*v);
                var knot=start+delta*v+(side*(Noise(salt)*2-1)+normal*(Noise(salt+47)*2-1))*bend;
                if(v>tail && u<front){
                    var a=Vector3.Lerp(previous,knot,Unit((tail-u)*segments));
                    var b=Vector3.Lerp(previous,knot,Unit((front-u)*segments));
                    float width=(.075f-.025f*v)*s;
                    g.Tube(a,b,width,width*.93f,Mid,Lit,5);
                    if(HasWake){
                        // Broad violet corona, narrow white channel. Keep a continuous backbone
                        // between targets as secondary forks flicker in and out.
                        float ion=width*(4.1f+.55f*Mathf.Sin(time*24+i*.4f));
                        Beam(a,b,ion,side,new Color32(113,69,255,219));
                        Beam(a,b,width*1.14f,normal,new Color32(230,223,255,255));
                    }
                    var edge=(side+normal)*(.68f*width);
                    g.Tube(a+edge,b+edge,width*.40f,width*.34f,Lit,new Color32(248,241,255,255),4);
                    if(i%4==2 && v<=front){
                        float reach=Unit((front-v)*segments)*s;
                        var branch=knot+(dir*.24f+side*((i%8==2?.30f:-.30f)+.04f*Mathf.Sin(time*7+i)))*reach;
                        g.Tube(knot,branch,.60f*width,.32f*width,Mid,Lit,4);
                        var twig=branch+(dir*.24f+normal*.11f)*reach;
                        g.Tube(branch,twig,.32f*width,0,Lit,Mid,4);
                        if(HasWake && reach>.01f){
                            var fork=branch+(normal*.44f-side*.28f+dir*.16f)*reach;
                            Beam(knot,branch,width*2.7f,normal,new Color32(157,113,255,197));
                            Beam(branch,fork,width*1.12f,side,new Color32(218,204,255,190));
                        }
                    }
                }
                if(v>=front)break;
                previous=knot;
            }
        }

        void ChainArc(float t)
        {
            float remaining=1-Smooth(t/.78f);
            Discharge(from,Vector3.zero,size*remaining,t,6,Smooth(t/.91f),1);
        }

        void Thunder(float t)
        {
            float pulse=t<.42f?1-t*.8f:t<.53f?.12f:1-Smooth((t-.53f)/.47f);
            float s=size;
            var flash=(t<.5f?new Vector3(-.84f,3.12f,.86f):new Vector3(1.03f,2.36f,.40f))*s;
            Discharge(flash,Up*.14f*s,s*pulse,t,3);
            for(int i=0;i<4;i++)
            {
                var d=Rad(i*Tau/4+.52f);
                var joint=(d*.40f+Up*.22f)*s;
                var end=(d*.88f+Vector3.Cross(Up,d)*(.26f*(i%2==0?1:-1))+Up*.04f)*s;
                g.Tube(Up*.14f*s,joint,s*.065f*pulse,s*.043f*pulse,Lit,Mid);
                g.Tube(joint,end,s*.043f*pulse,0,Mid,Dark);
            }
        }

        void VineFlight(float t,float spread,float s)
        {
            var prev=FlightPoint(Mathf.Max(0,t-.35f),spread);
            for(int i=1;i<=8;i++)
            {
                float u=i/8f,q=Mathf.Lerp(Mathf.Max(0,t-.35f),t,u);
                var next=FlightPoint(q,spread)+Up*(.11f*Mathf.Sin(u*Mathf.PI)*s);
                g.Tube(prev,next,(.022f+.072f*u)*s,(.028f+.073f*u)*s,Dark,Mid);
                if(i%3==0){var n=Rad(i+t*1.2f);g.Gem(next,next+(n*.24f+Up*.18f)*s,.085f*s,Mid,Lit,.5f,.33f);}
                prev=next;
            }
            var tip=FlightPoint(t,spread);
            var dir=(tip-FlightPoint(Mathf.Max(0,t-.05f),spread)).normalized;
            g.Gem(tip-dir*.23f*s,tip+dir*.19f*s,.14f*s,Dark,Lit,.60f,.65f);
            if(form<0)LeafBlade(tip-dir*.08f*s,(dir+Right*.55f+Up*.33f).normalized,.44f*s,.4f);
        }

        void IvyClasp(float t)
        {
            float growth=Smooth(t/.48f),release=Smooth((t-.58f)/.42f);
            float weight=(1-release)*size;
            for(int hand=-1;hand<=1;hand+=2){
                var previous=Right*(hand*.27f*size);
                for(int i=1;i<=16;i++){
                    float baseU=(i-1)/16f;
                    if(growth<=baseU)break;
                    float u=Mathf.Min(i/16f,growth);
                    float angle=(hand>0?0:Mathf.PI)+u*(3.84f+.42f*release);
                    var radial=Rad(angle);
                    var joint=(radial*(.29f+.22f*Mathf.Sin(Mathf.PI*u)-.08f*release)
                        +Up*(.08f+u*(.84f-.36f*release)))*size;
                    g.Tube(previous,joint,Mathf.Lerp(.073f,.027f,baseU)*weight,Mathf.Lerp(.073f,.027f,u)*weight,Dark,Mid,6);
                    if(i==4 || i==9 || i==14){
                        var tangent=Vector3.Cross(Up,radial);
                        var leaf=(radial*.64f+tangent*(.40f*hand)+Up*.57f).normalized;
                        float length=i==9?.50f:.34f;
                        LeafBlade(joint,leaf,length*weight*Smooth((growth-baseU)/.18f),hand*.8f);
                    }
                    previous=joint;
                }
            }
        }

        void Briar(float t)
        {
            for(int i=0;i<3;i++)
            {
                float q=Unit((t-i*.065f)/(1-i*.065f));
                float grow=1-Mathf.Pow(1-Unit(q/.64f),2);
                float wilt=Smooth((q-.63f)/.37f);
                float width=(1-wilt)*size;
                float phase=i*Tau/3+.34f;
                var prev=Up*.04f*size;
                for(int j=1;j<=13;j++)
                {
                    float baseU=(j-1)/13f;
                    if(baseU>=grow)break;
                    float u=Mathf.Min(j/13f,grow);
                    float angle=phase+u*2.68f;
                    var radial=Rad(angle); var across=Vector3.Cross(Up,radial);
                    var next=(radial*((.92f-.54f*u)*Smooth(u/.23f))+Up*(.04f+(1.05f+.27f*(i%2))*u*(1-.65f*wilt)))*size;
                    g.Tube(prev,next,(.107f-.064f*Mathf.Max(0,u-.08f))*width,(.107f-.064f*u)*width,Dark,Mid,6);
                    if(j%3==1){
                        var barb=next+(radial*.23f+Up*.13f-across*.13f)*width*u;
                        g.Gem(next,barb,.075f*width*u,Dark,Lit,.22f,.62f);
                    }
                    if(j%4==2 && u>.18f){
                        var leaf=(radial*.29f+Up*.21f+across*.21f)*width*grow;
                        LeafBlade(next,leaf.normalized,leaf.magnitude*1.38f*Smooth((grow-baseU)/.15f),Mathf.Sin(phase+u*4));
                    }
                    prev=next;
                }
                if(grow>.83f)
                {
                    float bloom=Smooth((grow-.83f)/.17f)*width;
                    for(int j=0;j<4;j++)g.Gem(prev,prev+(Rad(j*Tau/4+phase)*.17f+Up*.14f)*bloom,.073f*bloom,new Color32(151,52,82,32),new Color32(254,144,145,91),.60f,.48f);
                }
            }
        }

        void FlyingLight(Vector3 head,Vector3 dir,float s,float t)
        {
            g.Ray(head,dir,1.08f*s,.115f*s,Mid,Lit,Dark);
            var side=Vector3.Cross(dir,Mathf.Abs(dir.y)>.9f?Right:Up).normalized;
            var normal=Vector3.Cross(side,dir);
            g.Arc(head-dir*.53f*s,side,normal,t*4,Mathf.PI*1.65f,.29f*s,.036f*s,Mid,Lit,12);
        }

        void Orrery(float t)
        {
            float s=size,weight=Window(t,.14f,.65f);
            Vector3 pivot=Up*(.56f*s);
            for(int i=0;i<2;i++)
            {
                var rot=Quaternion.Euler(24+i*59,25+t*(i==0?100:-115),i*36);
                var u=rot*Right;var v=rot*Forward;
                float radius=s*(i==0?.84f:.66f)*(.49f+.51f*Smooth(t/.27f));
                float start=t*2+i*1.8f;
                g.Arc(pivot,u,v,start,Tau*.88f,radius,.045f*s*weight,Dark,Lit,20);
                var at=pivot+(u*Mathf.Cos(start)+v*Mathf.Sin(start))*radius;
                g.Gem(at-Up*.145f*s*weight,at+Up*.145f*s*weight,.082f*s*weight,Mid,Lit,.5f,.8f,4);
            }
            for(int i=0;i<3;i++){
                float q=Unit((t-.04f-i*.075f)/.60f);
                var dir=(Vector3.down+Rad(i*Tau/3)*.24f).normalized;
                var p=Rad(i*Tau/3)*(.30f*s)+Up*((1-Smooth(q/.63f))*1.9f+.12f)*s;
                float w=Window(t,.11f,.70f);
                g.Ray(p,dir,(i==0?1.18f:.79f)*s*w,.12f*s*w,Mid,Lit,Dark);
            }
        }
    }
}
