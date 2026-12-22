using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Draw at double resolution once. Only the straight middle section stretches.
    internal static class BattleGaugeArt
    {
        static Sprite band, healthFrame, experienceFrame, healthGlass, experienceGlass;

        internal static string Count(int current,int total) =>
            $"{current}<color=#8DA9B7>/</color><color=#C5D6DD>{total}</color>";

        static Sprite Slice(int cap,int height,System.Func<float,float,Color> sample)
        {
            int w=4*cap+2, h=2*height;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false) {
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave
            };
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
                pixels[y*w+x]=sample((x+.5f)/2,(y+.5f)/2);
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            var sprite=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,200,0,
                SpriteMeshType.FullRect,new Vector4(2*cap,0,2*cap,0));
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return sprite;
        }

        internal static void Backing(Image strip)
        {
            const int height=BattleSkin.GaugeStripHeight;
            if(!band)band=Slice(0,height,(_,y)=>{
                if(y<1 || y>height-1)return new Color32(18,31,40,255);
                if(y<2 || y>height-2)return new Color32(179,146,88,255);
                return Color.Lerp(new Color32(17,37,49,255),new Color32(40,65,75,255),y/height);
            });
            strip.sprite=band;
            strip.type=Image.Type.Simple;
            strip.color=Color.white;
            strip.raycastTarget=false;
        }

        // Distance inward from the rounded ends and straight sides of a capsule.
        static float Edge(float x,float y,float radius,float width)
        {
            float dx=Mathf.Max(0,radius-Mathf.Min(x,width-x));
            float dy=y-radius;
            return radius-Mathf.Sqrt(dx*dx+dy*dy);
        }

        static Sprite Frame(int height)
        {
            int cap=height/2;
            return Slice(cap,height,(x,y)=>{
                float d=Edge(x,y,cap,2*cap+1);
                Color ink=new Color32(10,23,31,255);
                var brass=Color.Lerp(new Color32(156,102,48,255),new Color32(255,224,141,255),y/height);
                var color=Color.Lerp(ink,brass,Mathf.Clamp01(d-.1f)*Mathf.Clamp01(2.55f-d));
                color.a=Mathf.Clamp01(d+.5f);
                return color;
            });
        }

        static Sprite Glass(int height)
        {
            int cap=2*height;
            int width=2*cap+1;
            return Slice(cap,height,(x,y)=>{
                float d=Edge(x,y,height*.5f,width);
                float t=y/height;
                // A bright upper facet, a shaded foot and a small cut highlight at the moving end.
                bool top=t>.54f;
                Color c=top ? new Color(1,.98f,.84f) : new Color(.15f,.01f,.18f);
                c.a=top ? Mathf.Lerp(.16f,.4f,(t-.54f)/.46f) : .55f*Mathf.Pow(1-t/.54f,2);
                if(top && d>1 && d<2)c.a=.7f;
                // The facets reflect the light at the same angle as the rune gems.
                float facet=x/height-.45f*t;
                if((facet>.53f && facet<1.08f) || (facet>1.2f && facet<1.35f))
                    c=Color.Lerp(c,new Color(1,1,.9f,1),.15f);
                float u=(width-x)/height;
                float glint=Mathf.Sqrt(Mathf.Abs(u-.65f))+Mathf.Sqrt(Mathf.Abs(t-.56f));
                c=Color.Lerp(c,new Color(1,1,.94f,1),Mathf.Clamp01((.74f-glint)*3.4f));
                c.a*=Mathf.Clamp01(d+.5f);
                return c;
            });
        }

        internal static void Dress(RectTransform track,RectTransform fill,int height,bool health)
        {
            ref Sprite frame=ref (health ? ref healthFrame : ref experienceFrame);
            ref Sprite glass=ref (health ? ref healthGlass : ref experienceGlass);
            if(!frame)frame=Frame(height+6);
            if(!glass)glass=Glass(height);
            var bezel=UiKit.Panel("Bezel",track.parent,Color.white,0);
            bezel.sprite=frame;
            bezel.type=Image.Type.Sliced;
            UiKit.Place(bezel.rectTransform,track.anchorMin,track.anchorMax,
                track.offsetMin-Vector2.one*3,track.offsetMax+Vector2.one*3);
            bezel.transform.SetSiblingIndex(track.GetSiblingIndex());
            var light=UiKit.Panel("Reflection",fill,Color.white,0);
            light.sprite=glass;
            light.type=Image.Type.Sliced;
            UiKit.Fill(light.rectTransform);
            if(!health)return;
            for(int i=1;i<4;i++)
            {
                var anchor=new Vector2(.25f*i,0);
                var tick=UiKit.Panel("Quarter",track,new Color32(255,234,192,170),1);
                UiKit.Place(tick.rectTransform,anchor,anchor,new Vector2(-1,0),new Vector2(1,i==2?8:6));
            }
        }
    }
}
