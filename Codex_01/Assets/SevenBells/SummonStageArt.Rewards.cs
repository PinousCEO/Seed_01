using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonStageArt
    {
        // Only the three upper grades own an animated crest or card trim.
        internal static SummonStageArt Mount(RectTransform owner,int tier,bool card)
        {
            if(tier<Rare)return null;
            var art=UiKit.Rect(card?"CornerInlay":"SummonCrest",owner).gameObject.AddComponent<SummonStageArt>();
            art.raycastTarget=false;
            art.rectTransform.sizeDelta=card?new V(160,207):new V(590,400);
            art.Highlight=tier;
            art.plane=card?Plane.Card:Plane.Prize;
            art.t=1;
            return art;
        }

        internal void Open(float u,float seconds=0)
        {
            u=Clamp01(u);
            if(t==u && clock==seconds)return;
            t=u;clock=seconds;
            SetVerticesDirty();
        }

        // A cut jewel with an asymmetric highlight and a darker back face.
        void Jewel(V p,V axis,float size,Color hue)
        {
            V tip=axis*size,r=new V(-tip.y*.47f,tip.x*.47f);
            var edge=Color.Lerp(hue,white,.64f);
            Tri(p-tip,p+r,p+tip,hue,edge,white);
            Tri(p-tip,p-r,p+tip,hue,Color.Lerp(hue,H(0x412565),.31f),edge);
        }

        // A spectrum follows the rim instead of tinting the reward art.
        void PrizeCrest()
        {
            float unfold=Step(.04f,.83f);
            float glint=Sin(t*PI);
            float pulse=.5f+.5f*Sin(clock*3.6f);
            float span=139+13*unfold;
            float shimmer=.27f*clock+t*.31f;
            var tone=Lustre(Highlight==Legend?.596f:0);
            var light=Lustre(.5f);
            V center=V.zero;
            bool legend=Highlight==Legend;
            Glow(center,235,tone,.62f+.16f*glint);
            int facets=legend?12:6;
            for(int i=0;i<facets;i++)
            {
                float u=(float)i/facets;
                var d=Dir(2*PI*u);
                var c=Lustre(u+.13f-.14f*clock);
                Glow(d*113,120+14*pulse,c,legend?.48f:.63f);
            }
            if(legend)
            {
                PrismRays(center,333+27*pulse,.032f*clock,clock,.65f,32);
                PrismHalo(center,span-4,.945f,18+glint*7+pulse*4,1);
                Ring(center,span-12,.945f,2,A(white,.72f));
            }
            else
            {
                Flare(center,258+70*glint+27*pulse,shimmer*.6f,light,.54f);
                Ring(center,span,.945f,9,A(tone,.85f));
                Ring(center,span+1,.945f,3,A(light,.93f));
                Ring(center,span-10,.945f,2,A(white,.58f));
                if(Highlight==Epic)
                {
                    Orbit(center,span+68,.35f,shimmer*6,unfold);
                    Orbit(center,span+68,-.35f,shimmer*6+PI,unfold);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                if(legend)PrismWing(side,unfold);
                else
                {
                    for(int j=-1;j<=1;j++)
                    {
                        bool epic=Highlight==Epic;
                        V dir=new V(side,(epic?.59f:.33f)*j).normalized;
                        V q=dir*(span+(epic?(j==0?34:13):14)+4*pulse);
                        float h=(j==0?epic?39:29:17)*unfold;
                        V axis=epic?V.up:dir;
                        Glow(q,h*1.56f,tone,.86f);
                        Jewel(q,axis,h,light);
                        Jewel(q,axis,h*.74f,tone);
                    }
                }
                // Out-of-phase glints stay clear of the receipt along the lower edge.
                int stars=legend?5:Highlight==Epic?3:2;
                for(int i=0;i<stars;i++)
                {
                    float wave=Max(0,Cos(4*clock+2.5f*i+side*1.27f));
                    float a=.52f+.48f*i+.095f*Sin(clock*1.32f+i);
                    V q=new V(side*Sin(a),Cos(a))*(span+14+13*wave);
                    Color hue=legend?Prism(.53f+i*.22f+side*.14f-.14f*clock):light;
                    Glow(q,19+21*wave,hue,.5f+.36f*wave);
                    Twinkle(q,unfold*(4+wave*wave*12+glint*7),white);
                }
            }
            if(Highlight>=Epic)
            {
                float size=(legend?22:15)*unfold;
                V top=new V(0,span*.942f);
                Glow(top,43,legend?aqua:orchid,.76f);
                if(legend)
                {
                    for(int i=0;i<10;i++)
                    {
                        V Star(int k)=>top+Dir(PI*.5f+k*PI/5)*size*(k%2==0?1:.48f);
                        Tri(top,Star(i),Star(i+1),white,white,Prism(.1f*i-.14f*clock));
                    }
                }
                else Jewel(top,V.up,size,light);
            }
        }

        void PrismWing(int side,float u)
        {
            if(u<=0)return;
            V P(float x,float y)=>new V(side*(139+(x-139)*u),y*u);
            for(int i=2;i>=0;i--)
            {
                V root=P(136,36-i*34),tip=P(263-i*19,121-i*58);
                V bend=P(232-i*18,9-i*31);
                V top=root,vein=root,lower=root;
                float drift=.055f*Sin(clock*2.3f);
                Color Feather(float f)=>Prism((side<0?.33f:.93f)+side*(.125f-.15f*i-.265f*f)+drift);
                Color previous=Feather(0);
                for(int j=1;j<=17;j++)
                {
                    float f=j/17f;
                    V q=V.Lerp(V.Lerp(root,bend,f),V.Lerp(bend,tip,f),f);
                    V d=(V.Lerp(bend-root,tip-bend,f)).normalized;
                    V thick=new V(-d.y*side,d.x*side)*((29-3*i)*u*Sqrt((1-f)*(.46f+2*f)));
                    V a=q+thick,b=q+.17f*thick,c=q-thick;
                    Color hue=Feather(f);
                    Quad(top,a,b,vein,white,Color.Lerp(hue,white,.41f));
                    Quad(vein,lower,c,b,previous,hue);
                    Band(lower,c,2.8f*u,Color.Lerp(hue,H(0x35226f),.6f));
                    Band(top,a,2.5f*u,white);
                    top=a;vein=b;lower=c;previous=hue;
                }
                float gleam=Max(0,Cos(clock*4.3f-side-i*1.41f));
                Glow(tip,30*u,previous,.34f+.4f*gleam);
                Twinkle(tip,(4+11*gleam*gleam)*u,white);
            }
            V joint=P(154,1);
            Color jewel=Prism(.61f+side*.16f+.08f*Sin(clock*2));
            Glow(joint,32*u,jewel,.72f);
            Jewel(joint,V.up,30*u,jewel);
            Jewel(joint,V.up,25*u,white);
            Jewel(joint,V.up,17*u,jewel);
        }

        void CardInlay()
        {
            float flash=Sin(PI*t);
            bool legend=Highlight==Legend;
            float progress=Repeat(.39f*clock+.5f*t,1);
            for(int side=-1;side<=1;side+=2)
            {
                for(int end=-1;end<=1;end+=2)
                {
                    V p=new V(side*75,end*99);
                    V x=V.right*(-side),y=V.up*(-end);
                    V a=p+10*x,b=p+10*y;
                    float phase=(side>0?end>0?.125f:.875f:end>0?.375f:.625f)-.17f*clock;
                    Color tint=Lustre(phase),rim=Color.Lerp(tint,white,.28f+.5f*flash);
                    Band(a,b,4,rim);
                    if(legend)
                    {
                        // Fit the gradient to the existing rounded card edge.
                        for(int j=0;j<=5;j++)
                        {
                            float f=j/5f;
                            float delta=side*end*.125f*f;
                            var h=Prism(phase+delta);
                            var v=Prism(phase-delta);
                            Point(p+x*(10+65*f)-y*2,h);
                            Point(p+x*(10+65*f)+y*4,h);
                            Point(p+y*(10+89*f)+x*4,v);
                            Point(p+y*(10+89*f)-x*2,v);
                            if(j==0)continue;
                            int n=mesh.currentVertCount-8;
                            for(int k=n;k<n+4;k+=2)
                            {
                                mesh.AddTriangle(k,k+1,k+4);
                                mesh.AddTriangle(k+1,k+5,k+4);
                            }
                        }
                    }
                    else
                    {
                        Band(a,p+x*(Highlight==Epic?48:32),3,rim);
                        Band(b,p+y*(Highlight==Epic?48:32),3,rim);
                    }
                    if(Highlight>=Epic)Jewel(p+(x+y)*6,V.up,8,tint);
                }
                float shine=Max(flash,Pow(Max(0,Sin(2*PI*progress)),5));
                V q=new V(side*74,(flash>0?(2*t-1):Sin(progress*2*PI-.87f))*88*side);
                Color hue=Lustre(.19f*side-.17f*clock);
                Glow(q,23,hue,shine);
                Twinkle(q,shine*(legend?14:Highlight==Epic?11:9),white);
            }
        }
    }
}
