using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonStageArt
    {
        // Only the committed roll supplies a colour. Manual pulls glow like the hearth.
        Color ImpactMetal=>Special?EquipmentCodex.TierColors[Highlight]:gold;
        const int Rare=EquipmentCodex.RareTier, Legend=EquipmentCodex.MaxTier, Epic=Legend-1;

        internal static float ForgeReveal(int tier)=>SummonCast.StrikeTime+
            (tier switch { Legend=>.49f, Epic=>.39f, Rare=>.31f, _=>.22f });

        V ForgeOrigin()
        {
            if(Highlight==Legend)return PrismPoint(PrismProgress());
            float end=ForgeReveal(Highlight)+.32f;
            float f=Step(SummonCast.StrikeTime+.115f,end);
            return V.Lerp(cast.Focus,V.up*60,f)+V.right*(Sin(f*PI)*36);
        }

        // Follow the actual engraved star through the wind-up and the swing.
        void Temper()
        {
            V p=cast.HammerCenter;
            float charge=cast.Charge;
            float r=cast.Units(1);
            var hot=Special?Color.Lerp(Lustre(0),white,.57f):milk;
            if(Special)ChargeSpark();
            else Glow(p,r*21,hot,charge*.28f);
            // Illuminate just the inset, so the silhouette of the head stays readable.
            V axis=cast.HammerAxis,up=new V(-axis.y,axis.x);
            for(int i=0;i<10;i++)
            {
                V Corner(int n)
                {
                    float a=n*PI/5;
                    return p+(up*Cos(a)+axis*Sin(a))*r*(n%2==0?8.2f:4.2f);
                }
                Tri(p,Corner(i),Corner(i+1),A(white,charge),A(white,charge),A(hot,charge));
            }
        }

        void Backlight(float dt)
        {
            V impact=cast.Focus;
            float r=cast.Units(1);
            float wave=1-Pow(1-Clamp01(dt/.54f),3);
            var tint=ImpactMetal;
            var pale=Color.Lerp(tint,white,.53f);
            if(wave<1)
            {
                float fade=1-wave;
                Oval(impact,246*r,15*r,A(pale,fade),A(tint,0));
                Glow(impact,r*106,tint,.79f*fade);
                if(Special)
                {
                    Ring(impact,r*(23+wave*191),.23f,12*r,A(pale,fade));
                    Ring(impact,r*(22+wave*140),.23f,4*r,A(white,fade));
                    Flare(impact,r*(147+117*wave),.13f,tint,.9f*fade);
                }
            }
        }

        void Flare(V p,float radius,float rotation,Color tint,float opacity)
        {
            for(int i=0;i<19;i++)
            {
                V d=Dir(rotation+(i+.19f*Noise(31+i))*(2*PI/19));
                V tip=p+d*(radius*(.53f+.47f*Noise(i+7)));
                V w=new V(-d.y,d.x)*(radius*(.018f+.04f*Noise(i)));
                var root=A(tint,opacity);
                var inner=A(tint,opacity*.41f);
                var edge=A(tint,0);
                V core=V.Lerp(p,tip,.49f);
                for(int side=-1;side<=1;side+=2)
                {
                    V q=core+side*w*.5f;
                    Tri(p,q,core,root,edge,inner);
                    Tri(core,q,tip+side*w*.64f,inner,edge,edge);
                    Tri(core,tip+side*w*.64f,tip,inner,edge,edge);
                }
            }
        }

        // Share the reveal, but start the spray on the tool, stone or opening shell.
        void ReleaseLight()
        {
            float age=t-Reveal;
            if(Highlight==Legend)
            {
                PrismRelease(age);
                return;
            }
            if(age<-.39f)return;
            V core=Release;
            if(!Special)
            {
                float pulse=Ease(age,-.16f,.04f)*(1-Ease(age,.04f,.28f));
                if(pulse>0)Glow(core,87,white,pulse*.7f);
                return;
            }

            float dt=age+(Highlight==Rare?.31f:.39f);
            V impact=pool==2?cast.Source:cast.Focus;
            float r=pool==0?cast.Units(1):1.74f;
            var tint=Lustre(0);
            var pale=Lustre(.5f);
            float flash=Ease(dt,.10f,Highlight==Rare?.36f:.44f)*(1-Ease(age,.065f,.49f));
            // Blue crystal spray or violet comets.
            if(Highlight==Rare && dt<.57f)
            {
                for(int i=-3;i<=3;i++)
                {
                    float f=InverseLerp(.064f+.021f*Abs(i),.54f,dt);
                    if(f<=0 || f>=1)continue;
                    V axis=Dir(PI*.5f+i*.414f);
                    V p=impact+axis*((.18f+.82f*f*(2-f))*(102+54*Noise(5+i))*r);
                    var size=Sin(f*PI)*r;
                    V tail=impact+axis*18;
                    Tri(p+V.left*5*size,p+V.right*5*size,tail,A(pale,.41f),A(pale,.41f),A(tint,0));
                    Jewel(p,axis,12*size,pale);
                }
            }
            if(Highlight==Epic && dt<1.09f)
            {
                float flight=(dt-.058f)/.735f;
                for(int side=-1;side<=1;side+=2)
                {
                    V a=impact,b=impact;
                    for(int j=0;j<=18;j++)
                    {
                        float u=Clamp01(flight-.024f*(18-j)),k=j/18f;
                        float w=Sin(PI*u);
                        V q=V.Lerp(impact,V.up*60,1-(1-u)*(1-u))+new V(side*241*w,-171*Sin(2*PI*u)*w);
                        V d=Dir(PI*(.45f-u)*side)*(9+12*w)*k*w;
                        if(j>0)
                        {
                            Quad(a,b,q+d,q-d,A(tint,w*k*.81f),A(pale,w*k*.88f));
                            Band((a+b)*.5f,q,3*w*k,A(white,w*k));
                        }
                        a=q-d;b=q+d;
                        if(j==18)
                        {
                            Glow(q,31,tint,.82f*w);
                            Twinkle(q,13*w,white);
                        }
                    }
                }
            }

            if(flash>0)
            {
                Glow(core,116+Highlight*36,tint,flash*.85f);
                Glow(core,70+Highlight*12,pale,flash);
                Glow(core,46,white,flash);
                Flare(core,341+Highlight*49,clock*.28f,tint,.7f*flash);
            }
            if(age<-.03f)return;
            float burst=Clamp01((age+.03f)/.61f);
            if(burst<1)
            {
                float radius=1-Pow(1-burst,3);
                Ring(core,41+radius*353,1,5,A(pale,(1-burst)*.83f));
            }
            for(int i=0;i<12+Highlight*9;i++)
            {
                float k=Noise(i),u=InverseLerp(-.03f+Noise(i+4)*.1f,.55f+.41f*k,age);
                if(u<=0 || u>=1)continue;
                float alpha=1-u*u;
                V d=Dir(i*2.39996f+.3f);
                V p=core+d*((138+264*k)*u*(2-u))+V.down*(155*u*u);
                Color hue=i%2==0?tint:pale;
                if(u<.4f)Band(p,p-d*((.4f-u)*93),3,A(hue,.67f-u));
                Glow(p,12+15*k,hue,.83f*alpha);
                if(Highlight==Rare && i%2==0 || Highlight==Epic && i%5==0)
                    Jewel(p,d,(6+10*k)*alpha,hue);
                else Twinkle(p,(3+9*k)*alpha,A(white,alpha));
            }
        }

    }
}
