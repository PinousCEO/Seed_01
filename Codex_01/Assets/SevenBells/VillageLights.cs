using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // Small untextured lights, contact shadows and particles. No per-spark objects or materials.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class VillageLights : MaskableGraphic
    {
        static readonly Color Amber=new Color32(255,185,65,255), Warm=new Color32(255,247,185,255),
            Cyan=new Color32(113,244,255,255), Smoke=new Color32(251,242,215,255);
        VertexHelper mesh;
        VillageSite site;
        bool under;
        float w,h,t;
        internal bool Fading{get;private set;}
        internal void Bind(VillageSite host,bool behind){site=host;under=behind;}
        static Color Fade(Color c,float a){c.a=Clamp01(a);return c;}
        int Point(float x,float y,Color ink)
        {
            int n=mesh.currentVertCount;
            mesh.AddVert(new Vector3(x-.5f*w,.5f*h-y,0),ink,Vector2.zero);
            return n;
        }
        void Oval(float x,float y,float rx,float ry,Color fill,float alpha,float edge=0,int sides=14)
        {
            if(alpha<=.004f || rx<=0 || ry<=0)return;
            int center=Point(x,y,Fade(fill,alpha));
            Color rim=Fade(fill,edge);
            for(int i=0;i<sides;i++)
            {
                float a=i*(2*PI/sides);
                Point(x+Cos(a)*rx,y+Sin(a)*ry,rim);
                mesh.AddTriangle(center,center+1+i,center+1+(i+1)%sides);
            }
        }

        void Star(float x,float y,float size,Color c,float alpha)
        {
            if(size<.3f || alpha<.01f)return;
            Oval(x,y,size*1.7f,size*1.7f,c,.46f*alpha);
            int center=Point(x,y,Fade(Color.white,alpha));
            for(int i=0;i<8;i++){
                float a=i*PI*.25f;
                float r=(i&1)==0?size:size*.23f;
                Point(x+Cos(a)*r*.72f,y+Sin(a)*r,Fade(c,alpha));
                mesh.AddTriangle(center,center+i+1,center+1+(i+1)%8);
            }
        }
        void HearthSmoke(float x,float y,float rate)
        {
            for(int n=0;n<6;n++)
            {
                float a=Repeat(t*rate+n/6f,1);
                float radius=6+22*a;
                float dx=(28+11*Sin(2.3f*t+a*4))*a*a;
                float dy=92*a;
                Oval(x+dx,y-dy,radius,radius*.91f,Smoke,.61f*(1-a),0,10);
                Oval(x+dx-radius*.21f,y-dy-radius*.16f,radius*.6f,radius*.52f,Smoke,.39f*(1-a),0,10);
            }
        }
        void Lantern(float x,float y,float phase)
        {
            float r=24+5*Sin(t*2.08f+phase)+4*Sin(t*3.5f+phase*2);
            Oval(x*w,y*h,r*1.32f,r*1.50f,Amber,.37f);
            Oval(x*w,y*h,r*.38f,r*.5f,Warm,.55f);
        }

        void Ground()
        {
            float a=site.Reveal;
            int id=site.Index;
            var earth=new Color32(44,63,33,255);
            float y=id==4?.73f:id==0?.80f:.84f;
            Oval(.56f*w,y*h,.58f*w,.21f*h,earth,.59f*a,0,24);
            Oval(.51f*w,(y+.056f)*h,.46f*w,.117f*h,earth,.72f*a,0,22);
            if(id!=4)return;
            float opacityBoat=site.BoatOpacity;
            if(opacityBoat<=0 || site.BoatAway>=1)return;
            float boatX=site.Waterline.x;
            float boatY=-site.Waterline.y;
            Oval(boatX,boatY,83,20,new Color32(8,49,58,255),.77f*opacityBoat);
            for(int ring=0;ring<3;ring++)
            {
                float age=Repeat(t*.47f+ring/3f,1);
                float opacity=.76f*Sin(age*PI)*opacityBoat;
                for(int j=0;j<2;j++){
                    float x=boatX+(j==0?-1:1)*(43+age*27),yy=boatY+14*age;
                    Oval(x,yy,32,3.2f,Cyan,opacity);
                    Oval(x-4,yy,25,1.5f,Color.white,opacity);
                }
            }
        }

        void Construction()
        {
            float p=site.Progress;
            if(site.Index==TownBook.Plaza)
            {
                // Pick out the key on the open map.
                float sheen=Sin(InverseLerp(.32f,.9f,p)*PI);
                float x=w*(site.Rank>=4?.603f:.642f);
                float rim=h*(site.Rank>=7?.61f:site.Rank>=4?.434f:.40f);
                Oval(x,rim,28,14,Amber,.28f*sheen);
                Star(x,rim,12*sheen,Warm,.9f*sheen);
                return;
            }
            float f=SmoothStep(0,1,Clamp01((p-.06f)/.72f));
            float y=(1-f)*h;
            float alpha=Sin(p*PI);
            Color gleam=site.Index==3?Cyan:Warm;
            float width=w*(.38f+.22f*(1-f));
            Oval(.5f*w,y,width*1.22f,33,gleam,.65f*alpha);
            Oval(.5f*w,y,width,6,Color.white,alpha);
            for(int i=0;i<14;i++)
            {
                float seed=Repeat(i*.618f+.35f*site.Index,1);
                float life=Clamp01((p-.33f*seed)*1.55f);
                float x=w*(.5f+(seed-.5f)*(.78f+.52f*life));
                float r=(11+seed*17)*(1+life*.46f);
                Oval(x,h*(.90f+.05f*Sin(i*2))-42*life,r,r*.72f,Smoke,.86f*Sin(life*PI));
                float sparkle=Repeat(i*.552f+2*p,1);
                Star(x,y+27*Sin(i*7)-38*sparkle,12*Sin(PI*sparkle),gleam,alpha);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!site || site.Rank==0)return;
            mesh=vh;
            w=rectTransform.rect.width;h=rectTransform.rect.height;t=site.Clock;
            Fading=site.Building;
            if(under)Ground();
            else
            {
                if(site.Building)Construction();
                if(site.Reveal>.96f)Life();
            }
            mesh=null;
        }
        void Life()
        {
            float glow=site.Accent;
            switch(site.Index)
            {
                case 8:
                    if(site.Rank>=8){
                        float gleam=GuildSettings.Motion?Mathf.Pow(.5f+.5f*Cos(t*1.78f),5):.4f;
                        Oval(.49f*w,.074f*h,41,38,Amber,.2f+.18f*gleam);
                        Star(.484f*w,.062f*h,15*gleam,Warm,.97f*gleam);
                    }
                    if(site.Rank>=13){Lantern(.277f,.47f,.5f);Lantern(.732f,.47f,1.9f);}
                    if(site.Rank>=19 && GuildSettings.Motion)
                        for(int k=0;k<10;k++){
                            float rise=Repeat(t*.29f+k*.618f,1);
                            float x=w*(k%2==0?.095f:.89f)+39*Sin(3*k+rise*3);
                            float pulse=Sin(PI*rise);
                            Star(x,h*(.78f-.54f*rise),7*pulse,Warm,.88f*pulse);
                        }
                    break;
                case 0:
                    HearthSmoke(.431f*w,.055f*h,.45f);
                    Lantern(.298f,.47f,1);
                    if(site.HasFlour)Star(.22f*w,.83f*h,13,Warm,Sin(t*2.62f)*1.6f-.61f);
                    break;
                case 1:
                    HearthSmoke(.385f*w,.06f*h,.54f);
                    float heat=.44f+.14f*Sin(12*t)+.11f*Sin(21*t);
                    Oval(.62f*w,.66f*h,61,52,Amber,heat);
                    Oval(.62f*w,.65f*h,34,29,Warm,.76f*heat);
                    for(int i=0;i<9;i++)
                    {
                        float a=Repeat(t*(.79f+.06f*i)+i*.638f,1);
                        float x=w*.63f+Sin(i*67.5f)*21+8*Sin(8*a+i);
                        Oval(x,h*.68f-52*a,2.8f,4.2f,Warm,Sin(a*PI));
                    }
                    Star(.792f*w,.729f*h,11,Color.white,Sin(t*2.21f)*2-1.1f);
                    break;
                case 2:
                    float wave=Repeat(t*.85f,1);
                    Oval(.304f*w,.52f*h,27*wave,5,Cyan,.76f*Sin(wave*PI));
                    Star(.32f*w,.50f*h,7,Warm,Sin(t*2.8f));
                    break;
                case 3:
                    float y=.035f*h-37-7*Sin(t*2.42f);
                    Oval(w*.49f,y,56,64,Cyan,.3f+.16f*Sin(t*2.42f));
                    for(int i=0;i<4;i++)
                    {
                        float a=t*1.84f+i*PI*.5f;
                        Star(.49f*w+Cos(a)*41,y+16*Sin(a)-7*Cos(a),5+glow*2,Cyan,.5f+.48f*Sin(a));
                    }
                    Lantern(.17f,.58f,0);Lantern(.57f,.58f,2.8f);
                    break;
                case 4:
                    if(site.HasDelivery && site.BoatAway<.02f)Star(.55f*w,.265f*h,15,Cyan,Sin(3.45f*t)*1.3f-.37f);
                    if(site.BoatAway<1)
                        Star(site.Waterline.x+18,-site.Waterline.y-93,9,Color.white,Sin(t*1.83f)*2-1.06f);
                    break;
                case 5:
                    Lantern(.15f,.491f,.6f);Lantern(.896f,.425f,3.2f);
                    // A firefly makes a slow figure of eight above the fruit.
                    float bx=w*(.5f+.24f*Sin(t*1.54f)),by=h*(.43f+.08f*Sin(t*3.08f)) + 3*Sin(8*t);
                    Oval(bx,by,16,16,Amber,.58f);
                    Oval(bx,by,3.8f,3.8f,Warm,1,.66f,7);
                    break;
                case 6:
                    Lantern(.135f,.516f,.2f);Lantern(.883f,.496f,3.3f);
                    Star(.51f*w,.255f*h,9,Warm,Sin(t*2.5f)*2-1.08f);
                    break;
                case 7:
                    Lantern(.64f,.722f,1.3f);
                    float angle=(-3+10*Sin(t*.82f)+2.9f*Sin(t*1.45f))*Deg2Rad;
                    Star(w*.42f+61*Cos(angle)-16*Sin(angle),h*.39f-61*Sin(angle)-16*Cos(angle),
                        14,Cyan,Sin(t*2.47f)*1.73f-.77f);
                    break;
            }
        }
    }
}
