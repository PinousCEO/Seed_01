using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonStageArt
    {
        // The pendant itself rises. For the anvil and the opening shell the star
        // carries the light from the source to the same point as the reward.
        static readonly Color[] Spectrum={
            H(0xff397e),H(0xff8437),H(0xffed55),H(0x47ffac),
            H(0x38eeff),H(0x5680ff),H(0xb659ff),H(0xff63e8)
        };
        static Color Prism(float turn)
        {
            float i=Repeat(turn,1)*Spectrum.Length;
            int n=FloorToInt(i)%Spectrum.Length;
            return Color.Lerp(Spectrum[n],Spectrum[(n+1)%Spectrum.Length],i-Floor(i));
        }
        internal const float PrismLaunch=SummonCast.StrikeTime+.112f;
        internal static float PrismStart(int index)=>RevealTime(index,Legend)-(ForgeReveal(Legend)-PrismLaunch);
        float PrismProgress()=>Step(PrismStart(pool)-.027f,Reveal-.025f);
        V PrismSource=>pool==2?cast.Source:cast.Focus;
        float PrismBend=>pool==2?-37:78;
        V PrismPoint(float u)=>V.Lerp(PrismSource,V.up*60,u)+V.right*(PrismBend*Sin(PI*u));

        // Share vertices and interpolate both the colour across each section and the
        // falloff along the curve. No temporary textures or per-frame particle objects.
        void JoinSections(int stride)
        {
            int first=mesh.currentVertCount-stride*2;
            for(int i=first;i<first+stride-1;i++)
            {
                mesh.AddTriangle(i,i+1,i+stride);
                mesh.AddTriangle(i+1,i+stride+1,i+stride);
            }
        }
        void PrismHalo(V p,float radius,float squash,float width,float alpha,float disperse=0)
        {
            for(int i=0;i<=112;i++)
            {
                float u=i/112f;
                V d=Dir(2*PI*u);d.y*=squash;
                Color c=Prism(u+.13f-.14f*(plane==Plane.Prize?clock:t));
                float fragment=.5f+.5f*Cos(u*14*PI+.68f*Sin(6*PI*u));
                float a=alpha*(1-Ease(disperse,fragment*.72f,.28f+fragment*.72f));
                Point(p+d*(radius-width*2),A(c,0));
                Point(p+d*(radius-width*.54f),A(c,a*.55f));
                Point(p+d*radius,A(c,a));
                Point(p+d*(radius+width*.16f),A(white,a));
                Point(p+d*(radius+width*.32f),A(c,a*.75f));
                Point(p+d*(radius+width*1.8f),A(c,0));
                if(i>0)JoinSections(6);
            }
        }

        void PrismComet(V head,float age)
        {
            float f=PrismProgress();
            float intensity=Ease(age,-.398f,-.25f)*(1-Ease(age,.015f,.23f));
            if(intensity<=0)return;
            float tail=Ease(age,-.138f,.195f);
            if(f<=tail)return;
            for(int j=0;j<=28;j++)
            {
                float s=j/28f,u=Lerp(tail,f,s);
                V q=PrismPoint(u);
                V tangent=V.up*60-PrismSource+V.right*(PrismBend*PI*Cos(PI*u));
                V d=new V(tangent.y,-tangent.x).normalized;
                float width=(3+36*Sin(PI*s*.96f))*(.11f+.89f*Ease(f,0,.82f))*intensity;
                float a=intensity*Min(1,s*3.2f);
                float edge=width*(1.34f+.19f*Sin(u*7));
                Point(q-d*edge*1.28f,A(Spectrum[0],0));
                Point(q-d*edge,A(milk,a*.91f));
                Point(q-d*edge*.92f,A(Spectrum[0],a*.34f));
                for(int i=0;i<Spectrum.Length;i++)
                    Point(q+d*((i-3.5f)*width/3.5f),A(Spectrum[i],a*.91f));
                Point(q+d*edge*.92f,A(Spectrum[7],a*.34f));
                Point(q+d*edge,A(white,a*.91f));
                Point(q+d*edge*1.28f,A(Spectrum[7],0));
                if(j>0)JoinSections(Spectrum.Length+6);
            }
            for(int i=0;i<26;i++)
            {
                float u=Noise(i+7);
                float life=(f-u)*2.1f;
                if(life<=0||life>=1)continue;
                int side=i%2==0?1:-1;
                V q=PrismPoint(u)+new V(side*(21+(51+Noise(i)*111)*life),33*life);
                float size=Sin(life*PI)*intensity;
                Glow(q,22*size,Spectrum[i%8],.9f);
                Twinkle(q,(6+5*Noise(i))*size,white);
            }
            Glow(head,92,H(0x71beff),intensity*.78f);
            Glow(head,47,milk,intensity);
            Oval(head,132,4,A(white,intensity),A(aqua,0));
            Twinkle(head,44*intensity,white);
        }

        void PrismRays(V p,float radius,float turnOffset,float seconds,float flare,int count)
        {
            for(int i=0;i<count;i++)
            {
                float turn=(i+.46f*Noise(i+7))/count+turnOffset;
                V d=Dir(turn*2*PI),cross=new V(-d.y,d.x);
                Color hue=Prism(turn+.13f-.14f*seconds);
                float length=radius*(.68f+.52f*Noise(i));
                V end=p+d*length,mid=p+d*(length*.37f);
                float width=length*(i%2==0?.097f:.014f)*(.7f+.4f*Noise(i+1));
                var bright=A(Color.Lerp(hue,white,.31f),flare);
                var dim=A(hue,0);
                var tint=A(hue,.85f*flare);
                for(int side=-1;side<=1;side+=2)
                {
                    V w=side*width*cross;
                    Tri(p,mid,mid+w,bright,tint,dim);
                    Tri(mid,mid+w,end,tint,dim,dim);
                }
            }
        }

        // Three separate, inward-curling streaks keep the source silhouette open.
        void PrismArc(V p,float radius,float turn,float k)
        {
            for(int j=0;j<=23;j++)
            {
                float f=j/23f;
                float angle=turn-(1-f)*.245f;
                V d=Dir(angle*2*PI);
                V q=p+d*radius*(1.73f-.73f*f);
                Color hue=Prism(angle+.13f-.14f*t);
                float a=k*f;
                Point(q-d*(radius*.23f),A(hue,0));
                Point(q-d*(radius*.07f*f),A(hue,a));
                Point(q,A(white,a));
                Point(q+d*(radius*.045f*f),A(hue,a));
                Point(q+d*(radius*.22f),A(hue,0));
                if(j>0)JoinSections(5);
                if(j==23)
                {
                    Glow(q,32,hue,k);
                    Twinkle(q,k*19,white);
                }
            }
        }

        void PrismRelease(float age)
        {
            V p=Release;
            if(pool!=1 && age<.23f)PrismComet(p,age);
            if(age<-.065f || age>=1)return;
            // Snap open with the reward. Leave space between the long coloured rays
            // for the fine white glints, then let the wings take over.
            float flare=Ease(age,-.065f,.026f)*(1-Ease(age,.15f,.76f));
            float spread=1-Pow(1-InverseLerp(-.045f,.58f,age),3);
            if(flare>0)
            {
                Glow(p,412,H(0x6632c9),.62f*flare);
                PrismRays(p,159+spread*532,spread*.046f+.063f*age,t,flare,40);
                PrismHalo(p,60+spread*389,1,24-12*spread,flare,Ease(age,.09f,.49f));
            }
            PrismSparks(p,age);
            if(flare>0)
            {
                float peak=1-Ease(age,.024f,.211f);
                Glow(p,217,milk,peak*flare);
                Glow(p,114,white,peak*flare);
                Oval(p,490*flare,12*peak,A(white,peak*flare),A(aqua,0));
                Oval(p,9*peak,643*flare,A(white,peak*flare),A(milk,0));
                Twinkle(p,(61+49*spread)*peak*flare,white);
            }
        }

        void PrismSparks(V p,float age)
        {
            for(int i=0;i<64;i++)
            {
                float k=Noise(i);
                float u=InverseLerp(.092f*Noise(i+4),.61f+.39f*k,age);
                if(u<=0||u>=1)continue;
                float turn=i*.381966f+.073f;
                V d=Dir(2*PI*turn);
                V q=p+d*((163+305*k)*(1-Pow(1-u,4)))+V.down*(174*u*u);
                float a=1-u*u;
                Color c=Prism(turn+.13f-.14f*t);
                float size=(6+11*k)*a;
                if(u<.47f)
                {
                    V w=new V(-d.y,d.x)*size*.24f;
                    V end=q-d*Min((.47f-u)*284,(q-p).magnitude);
                    Tri(q-w,q+w,end,A(c,a),A(c,a),A(c,0));
                    Tri(q-w*.4f,q+w*.4f,end,A(white,a),A(white,a),A(c,0));
                }
                Glow(q,size*2.4f,c,a*.89f);
                if(i%4==0)Jewel(q,d,size,c);
                else Twinkle(q,size*(.84f+.29f*Cos(21*u+i)),A(white,a));
            }
        }
    }
}
