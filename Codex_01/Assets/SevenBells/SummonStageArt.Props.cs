using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonStageArt
    {
        void Shadows()
        {
            void Shade(float x,float y,float w,float h,float alpha)
            {
                var ink=H(0x251528);
                Oval(cast.CanvasPoint(x,y),cast.Units(w),cast.Units(h),A(ink,alpha),A(ink,0));
            }
            if(pool==0)
            {
                // Darken the stone behind the lit hammer, leaving the artisan in front.
                float amount=.49f*cast.Charge;
                if(amount>0)
                {
                    var rect=rectTransform.rect;
                    Color ink=A(H(0x110e25),amount);
                    Quad(new V(rect.xMin,rect.yMax),rect.max,new V(rect.xMax,rect.yMin),rect.min,ink,ink);
                }
                Furnace(cast.Secondary,1);
                Shade(181,575,98,23,.82f);Shade(340,581,87,19,.91f);
                Shade(129,577,35,8,.84f);Shade(232,573,35,9,.84f);Shade(340,582,56,14,.76f);
            }
            else if(pool==1)
            {
                Furnace(cast.PlatePoint(.797f,.41f),.85f);
                Shade(422,1137,212,56,.7f);Shade(333,1137,65,20,.68f);
                Shade(751,1195,242,58,.9f);
                Shade(580,1209,67,13,.77f);Shade(866,1217,70,14,.82f);
            }
            else
            {
                Glow(cast.PlatePoint(.74f,.343f),cast.Units(140),gold,.135f+.025f*Sin(clock*4));
                Shade(557,1143,412,62,.87f);
                Shade(308,1162,94,20,.78f);
                Shade(804,1162,94,20,.78f);
            }
        }

        void Furnace(V center,float gain)
        {
            float heat=.5f+.28f*Sin(clock*5)+.19f*Sin(clock*11);
            Glow(center,144*gain,gold,(.1f+.18f*heat)*gain);
            for(int i=0;i<14;i++)
            {
                float u=Repeat(Noise(i)+clock*.55f,1);
                V p=center+gain*new V(128*(Noise(i+5)-.5f)+6*Sin(clock*6+i),u*167);
                Glow(p,5,gold,.72f*Sin(PI*u));
                Dot(p,1.6f,A(milk,Sin(PI*u)));
            }
        }
        void Contacts()
        {
            Color ink=H(0x371823);
            if(Special)ChargeLight();
            if(pool==0)
            {
                V seat=cast.Focus+V.down*cast.Units(15);
                Oval(seat,cast.Units(35),cast.Units(4.5f),A(ink,.91f),A(ink,0));
                Oval(seat,cast.Units(24),cast.Units(3.7f),A(gold,.56f),A(gold,0));
                // The handle, fist and tool face stay silhouetted against the light.
                if(!Special && cast.Charge>0)
                    Glow(cast.HammerCenter,cast.Units(44),gold,.27f*cast.Charge);
                if(t>=0 && cast.HitTime>=0)Backlight(cast.HitTime);
                return;
            }
            if(pool==1)
            {
                var spot=cast.TablePoint(new V(461,601));
                Oval(spot,cast.Units(65),cast.Units(18),A(ink,.72f-.6f*cast.Raise),A(ink,0));
                Glow(cast.TablePoint(new V(674,270)),cast.Units(90),milk,.15f+.03f*Sin(clock*4));
                return;
            }
            void Pair(float x,float lift)
            {
                float opacity=.82f-.55f*lift;
                Oval(cast.CanvasPoint(x,1012),cast.Units(105),cast.Units(24),A(ink,opacity),A(ink,0));
                for(int foot=-1;foot<=1;foot+=2)
                    Oval(cast.CanvasPoint(x+foot*40,1016),cast.Units(42),cast.Units(12),A(ink,opacity*(1-lift)),A(ink,0));
            }
            Pair(338,cast.Jump);
            Pair(776,cast.BirdJump);
        }

        void Forge()
        {
            V point=cast.Focus;
            float heat=.5f+.28f*Sin(clock*5)+.19f*Sin(clock*11);
            // Catch the moving hammer light on the billet. Keep the hot metal
            // and sparks at contact, then let the reflection follow the prize.
            float reflection=Special?Max(Radiance,Ease(cast.HitTime,.05f,.21f)):0;
            Glow(point,cast.Units(42),gold,(.46f+.18f*heat)*(1-reflection));
            float shine=reflection*(1-Step(Reveal,Reveal+.34f));
            if(shine>0)
            {
                for(int i=-1;i<=1;i++)
                {
                    var glint=point+cast.Units(1)*new V(i*13,-5);
                    var light=Lustre(.52f+.23f*i+.15f*Sin(5*t));
                    Oval(glint,cast.Units(28),cast.Units(20),A(light,shine*.86f),A(light,0));
                    Oval(glint,cast.Units(19),cast.Units(3),A(white,shine*.77f),A(light,0));
                }
            }
            if(cast.Charge>0)Temper();
            if(Special && cast.Sweep>0)HammerTrail();
            float dt=cast.HitTime;
            if(dt>=0 && t>=0)ReleaseLight();
            if(dt<0 || dt>.66f)return;
            float strength=t<0?.62f:Special?1+.068f*Highlight:1;
            Color sparks=Color.Lerp(gold,ImpactMetal,.73f);
            float flash=Exp(-11*dt);
            Oval(point+V.down*cast.Units(18),cast.Units(54),cast.Units(7),A(gold,.73f*flash),A(gold,0));
            Glow(point,92*strength,sparks,.18f*flash);
            Glow(point,38,white,.80f*flash);
            Oval(point,167*strength,7,A(milk,flash),A(gold,0));
            for(int i=0;i<11;i++)
            {
                float angle=.06f+(i%2==0?.83f*Noise(i+2):PI-.9f*Noise(i+4));
                V d=Dir(angle),w=new V(d.y,-d.x)*2*flash;
                V start=point+d*16;
                Tri(start-w,start+w,point+d*((68+119*Noise(i+3))*flash),A(milk,flash),A(milk,flash),A(gold,0));
            }
            for(int i=0;i<43;i++)
            {
                float k=Noise(i),life=.22f+.43f*Noise(i+2);
                if(dt>life)continue;
                float a=1-dt/life;
                V force=Dir(.062f+3.02f*k)*(195+478*Noise(i+4))*strength;
                V p=point+force*(dt+.026f)+V.down*(680*dt*dt);
                V tail=p-(force+V.down*(1360*dt))*(.01f+.045f*k)*a;
                var spark=i%4==0?gold:sparks;
                Glow(p,10+9*k,spark,.84f*a);
                Band(p,tail,3.4f,A(spark,a));Band(p,tail,1.7f,A(milk,Sqrt(a)));
                if(i%4==0)Twinkle(p,6*a,white);
            }
        }

        // The streaks narrow along the return arc of the moving head.
        void HammerTrail()
        {
            V axis=cast.HammerAxis;
            V spoke=new V(-axis.y,axis.x);
            float weight=cast.Sweep;
            for(int k=0;k<2;k++)
            {
                float radius=cast.Units(126-13*k);
                V center=cast.HammerCenter+spoke*(cast.Units(11)-radius);
                float width=cast.Units(k==0?15:3.2f);
                V last=V.zero,edge=V.zero;
                Color previous=Color.clear;
                for(int i=0;i<=12;i++)
                {
                    float u=i/12f;
                    float a=-.135f-u*weight*(k==0?1.19f:1.38f);
                    V radial=spoke*Cos(a)+axis*Sin(a);
                    V q=center+radial*radius;
                    V next=q+radial*(width*(1-u));
                    Color tint=A(k==0?Lustre(u):white,weight*(1-u)*.79f);
                    if(i>0)Quad(last,edge,next,q,previous,tint);
                    last=q;edge=next;previous=tint;
                }
            }
        }

        void Facet()
        {
            float polish=Step(.08f,.34f)*(1-Step(.38f,.71f));
            float turn=cast.Raise;
            V lens=cast.Secondary,gem=cast.Focus;
            float glint=Pow(Max(0,Sin(clock*3.6f)),9);
            Color focus=Special?Lustre(.27f+t):aqua;
            Glow(lens,48,focus,.17f+polish*.49f);
            Twinkle(lens+V.up*10,(glint*.4f+polish)*26,white);
            if(polish>0)
            {
                Tri(lens,gem+V.left*27,gem+V.right*29,A(white,polish*.7f),A(focus,0),A(focus,0));
                Twinkle(cast.Tip,22*polish,white);
            }
            if(Special)ChargeSpark();
            if(t>=1.51f)return;
            Glow(gem,74+turn*43,focus,(.31f+.47f*polish)*(1-Step(1.33f,1.51f)));
            V shine=gem+new V(-12,14);
            Twinkle(shine,7+glint*15+23*polish,white);
            Glow(shine,17,white,.66f);
        }

        void Nest()
        {
            float pulse=.5f+.5f*Sin(clock*4);
            V egg=cast.Source;
            if(Special)ShellLight();
            float hatch=Step(.65f,1.11f)*(1-Step(1.11f,1.43f));
            Color c=Special?Lustre(.32f):milk;
            Glow(egg,81+64*hatch,c,(.12f+.15f*pulse+.16f*hatch)*(1-Step(1.11f,1.38f)));
            Oval(egg,121*hatch,16,A(white,hatch),A(c,0));
            if(t>=0)return;
            for(int i=0;i<25;i++)
            {
                float phase=Repeat(Noise(i+2)+clock*.2f,1);
                var p=cast.CanvasPoint(162+Noise(i)*807+31*Sin(clock*1.6f+i),1083-phase*676);
                if(p.y>egg.y && p.y<egg.y+cast.Units(262) && Abs(p.x-egg.x)<cast.Units(333))continue;
                Glow(p,16,gold,.65f*Sin(PI*phase));
                Dot(p,2,A(milk,Sin(PI*phase)));
            }
        }
    }
}
