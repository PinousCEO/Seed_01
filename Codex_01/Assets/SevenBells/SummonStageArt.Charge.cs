using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonStageArt
    {
        // Never hint at a result while the player is still dragging.
        bool Special=>t>=0 && Highlight>=Rare;
        static readonly Color blue=H(0x227aff),ice=H(0x5cefff),violet=H(0x8638ff),orchid=H(0xff72ec);
        static Color GradeLight(int tier,float phase)
        {
            if(tier==Legend)return Prism(phase);
            float f=.5f-.5f*Cos(phase*2*PI);
            return tier==Epic?Color.Lerp(violet,orchid,f):Color.Lerp(blue,ice,f);
        }
        Color Lustre(float phase)=>GradeLight(Highlight,phase);

        // Each action has its own point of contact and anticipation.
        float Gather=>pool==0?Step(.12f,.68f):pool==1?Step(.11f,.87f):Step(.21f,.93f);
        float Radiance=>Gather*(1-(pool==0?Step(.84f,.998f):pool==1?Step(1.28f,1.51f):Step(1.06f,1.34f)));
        float ChargeSize=>pool==0?cast.Units(42):pool==1?63+cast.Raise*42:cast.Units(114);
        V ChargeCenter=>pool==0?cast.HammerCenter:pool==1?cast.Focus:V.Lerp(cast.Source,cast.Tip,.38f);

        // Layer the broad coloured light under the cast. Bright details above the art
        // stay away from the hand, the gem cut and the break in the shell.
        void ChargeLight()
        {
            float k=Radiance;
            if(k<=0)return;
            V p=ChargeCenter;
            float r=ChargeSize;
            Glow(p,r*2.12f,Lustre(Highlight==Legend?.57f:0),.74f*k);
            int n=Highlight==Legend?12:6;
            for(int i=0;i<n;i++)
            {
                float a=(float)i/n;
                V d=Dir(a*2*PI);
                Color hue=Lustre(a+.13f-.14f*t);
                V point=p+d*(r*.89f);
                Glow(point,r*1.18f,hue,k*.54f);
            }
            if(Highlight==Legend)PrismRays(p,r*2.92f,t*.068f,t,k*.88f,24);
            else if(Highlight==Rare)Flare(p,r*2.38f,t*.42f,ice,k*.84f);
            // The egg is flanked by two faces. Let them occlude the orbit.
            if(pool==2)ChargeSpark();
        }

        void ChargeSpark()
        {
            float k=Radiance;
            if(k<=0)return;
            V p=ChargeCenter;
            float r=ChargeSize;
            float pulse=.5f+.5f*Sin(15*t);
            float radius=r*(1.32f-.32f*Gather+.07f*pulse);
            float open=Gather;
            int count=Highlight==Legend?32:Highlight==Epic?22:14;
            for(int i=0;i<count;i++)
            {
                float u=Clamp01((open-.48f*Noise(i+8))/.52f);
                if(u<=0||u>=1)continue;
                float fade=Sin(PI*u),a=i*.381966f+.15f*u;
                V d=Dir(2*PI*a);
                V q=p+d*r*(1+(.75f+1.16f*Noise(i))*(1-u*u));
                V w=new V(-d.y,d.x);
                V tail=q+(d*.58f-w*.24f)*r*fade;
                var c=Lustre(a);
                Tri(q+w*3,q-w*3,tail,A(white,fade),A(c,fade),A(c,0));
                Glow(q,21,c,fade*.88f);
                Twinkle(q,fade*(4+7*Noise(i+1)),white);
            }
            switch(Highlight)
            {
                case Rare:
                    for(int i=0;i<6;i++)
                    {
                        V d=Dir(i*PI/3+.65f*t);
                        V q=p+d*radius;
                        float size=(i%2==0?21:13)*k;
                        Glow(q,size*2,blue,k);
                        Jewel(q,d,size,ice);
                        Twinkle(q+d*size,12*k*(i%2==0?pulse:1-pulse),white);
                    }
                    break;
                case Epic:
                    for(int i=0;i<2;i++)
                        Orbit(p,radius*1.38f,i==0?-.62f:.62f,6*t+i*PI,k);
                    break;
                case Legend:
                    for(int i=0;i<3;i++)PrismArc(p,radius,i/3f+.59f*t,k);
                    break;
            }
            if(Highlight>=Epic)
            {
                int stars=Highlight==Legend?18:9;
                for(int i=0;i<stars;i++)
                {
                    float u=Repeat(Noise(i+2)+t*(.79f+.58f*Noise(i+10)),1);
                    float a=i*.381966f+.083f*t;
                    float fade=Sin(PI*u)*k;
                    V q=p+Dir(a*2*PI)*r*(1.16f+.84f*u);
                    Glow(q,24,Lustre(a),fade*.91f);
                    Twinkle(q,(6+8*Noise(i))*fade*fade,white);
                }
            }
            if(pool!=2)ChargeGlint(pool==0?p:p+new V(-12,14),r,k);
        }

        void ChargeGlint(V glint,float r,float k)
        {
            float pulse=.5f+.5f*Sin(15*t);
            Glow(glint,.54f*r,Lustre(.51f),k*.72f);
            Twinkle(glint,r*(.15f+.17f*pulse)*k,white);
        }

        // Only the near side of the arcs crosses the shell. Anchor these short
        // sweeps low so even a tilted egg leaves the two faces unobstructed.
        void ShellLight()
        {
            float k=Radiance;
            if(k<=0)return;
            float r=ChargeSize;
            ChargeGlint(V.Lerp(cast.Source,cast.Tip,.79f),r,k);
            V center=cast.Source+V.down*(.15f*r);
            for(int path=0;path<(Highlight==Epic?2:1);path++)
            {
                float tilt=Highlight==Epic?(path==0?.21f:-.21f):.06f*Sin(9*t);
                V Along(float f)
                {
                    float angle=(f-.5f)*PI;
                    float x=Sin(angle);
                    return center+r*new V(x,.86f*tilt*x-.37f*Cos(angle));
                }
                if(Highlight==Rare)
                {
                    for(int i=0;i<5;i++)
                    {
                        float u=(i+.5f)/5;
                        V p=Along(u);
                        float size=k*(7+9*Pow(Max(0,Cos(14*t-6*u)),3));
                        Glow(p,19,blue,.81f*k);
                        Jewel(p,V.up,size,ice);
                    }
                    return;
                }
                float travel=Repeat(1.38f*t+.5f*path,1);
                for(int j=0;j<=32;j++)
                {
                    float u=j/32f,phase=path==0?u:1-u;
                    V p=Along(u);
                    Color hue=Lustre(.83f*phase-.44f*t);
                    float gleam=1-SmoothStep(0,1,Abs(phase-travel)*4);
                    float opacity=Sin(PI*u)*k;
                    V w=V.up*(r*(.08f+.05f*gleam));
                    Point(p-w*2,A(hue,0));
                    Point(p-w*.44f,A(hue,opacity));
                    Point(p,A(white,opacity));
                    Point(p+w*.27f,A(hue,opacity));
                    Point(p+w*1.5f,A(hue,0));
                    if(j>0)JoinSections(5);
                }
                Twinkle(Along(path==0?travel:1-travel),16*k*Sin(PI*travel),white);
            }
        }

        // Tapered, tilted arcs with a travelling comet at the leading end.
        void Orbit(V p,float radius,float tilt,float phase,float strength)
        {
            V x=Dir(tilt),y=new V(-x.y,x.x);
            for(int j=0;j<=30;j++)
            {
                float f=j/30f,angle=phase-4.87f*(1-f);
                V d=x*Cos(angle)+y*(.53f*Sin(angle));
                V w=(.53f*x*Cos(angle)+y*Sin(angle)).normalized;
                V q=p+d*radius;
                float a=f*strength;
                Color c=Color.Lerp(violet,orchid,f);
                Point(q-w*(.14f*radius*f),A(violet,0));
                Point(q-w*(.041f*radius*f),A(c,a*.86f));
                Point(q,A(white,a*a));
                Point(q+w*(.017f*radius*f),A(c,a));
                Point(q+w*(.10f*radius*f),A(violet,0));
                if(j>0)JoinSections(5);
                if(j==30)
                {
                    Glow(q,30,orchid,a);
                    Twinkle(q,14*a,white);
                }
            }
        }
    }
}
