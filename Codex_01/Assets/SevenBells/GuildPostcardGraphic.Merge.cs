using UnityEngine;

namespace SevenBells
{
    internal sealed partial class GuildPostcardGraphic
    {
        // The same enamel and brass as the guild crest, with the metal set in the item's colour.
        void MergeStage()
        {
            bool small = bounds.width < 300;
            float corner = small ? 14 : 23;
            Color night = new Color32(17, 29, 52, 255);
            Color shade = Color.Lerp(night, ink, .22f);
            Color sheen = Color.Lerp(ink, Color.white, .64f);
            RoundedPanel(bounds, corner, Leather, Leather, Leather);
            RoundedPanel(Inset(2), corner-2, ink, sheen, ink);
            RoundedPanel(Inset(5), corner-5, night, shade, Color.Lerp(night, ink, .34f));

            var c = bounds.center + Vector2.up * (small ? 6 : 7);
            float r = bounds.height * (small ? .359f : .372f);
            Disc(c, bounds.width*.48f, r*1.21f, ink, new Color(ink.r/255f,ink.g/255f,ink.b/255f,0));
            int rays = small ? 14 : 24;
            Vector2 Ray(float i) {
                float angle = Mathf.PI*2*i/rays;
                return Vector2.Scale(new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)),bounds.size)*.47f;
            }
            for (int i=0; i<rays; i++)
            {
                var a = Ray(i-.24f);
                var b = Ray(i+.24f);
                var beam = new Color(sheen.r,sheen.g,sheen.b,i%2==0 ? .46f : .24f);
                Quad(c+a*.22f,c+a,c+b,c+b*.22f,beam,new Color(beam.r,beam.g,beam.b,0));
            }

            int sides = small ? 40 : 72;
            Disc(c-Vector2.up*3,r+3,r+3,night,night,sides);
            Disc(c,r+1,r+1,SunGold,BronzeEdge,sides);
            Disc(c,r-2,r-2,sheen,ink,sides);
            Ring(c,r-2,small?1.5f:3,BrightEdge,sides);
            Ring(c,r-6,small?1:2,shade,sides);
            if (!small)
            {
                Ring(c,r+10,1.5f,new Color32(255,230,167,153),sides);
                for (int i=0; i<24; i++)
                {
                    float angle = Mathf.PI*2*i/24;
                    var dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                    Line(c+dir*(r+8), c+dir*(r+(i%3==0 ? 17 : 12)), 2, SunGold);
                }
            }

            // Glints are part of the static mesh, so reduced motion keeps the same grade cues.
            for(int side=-1; side<=1; side+=2)
            {
                int count = small ? 3 : 10;
                for(int i=0; i<count; i++)
                {
                    float u = .29f + .145f * Mathf.Repeat(i*.618f,1);
                    float v = Mathf.Sin(i*2.4f + side*.73f)*.36f;
                    var p = bounds.center + new Vector2(side*u*bounds.width,v*bounds.height);
                    if ((p-c).sqrMagnitude < r*r) continue;
                    float k = (small ? .58f : 1) * (i%4==0 ? 9 : 3);
                    Disc(p,k*.42f,k*1.35f,IvoryType,BrightEdge,4);
                    Disc(p,k,k*.26f,IvoryType,BrightEdge,4);
                }
            }
        }

        void MergeRibbon()
        {
            var c=bounds.center;
            float h=bounds.height*.41f, w=bounds.width*.34f;
            var deep=Color.Lerp(new Color32(12,22,47,255),ink,.33f);
            var light=Color.Lerp(ink,Color.white,.5f);
            for (int side=-1; side<=1; side+=2)
            {
                Vector2 At(float x,float y)=>c+new Vector2(side*x,y*h);
                float tip=bounds.width*.5f;
                var notch=At(tip-h*.55f,-.3f);
                Quad(At(w-1,0),At(w-1,.5f),At(tip,.5f),notch,deep,ink);
                Quad(At(w-1,-1.2f),At(w-1,0),notch,At(tip,-1.2f),deep,ink);
            }
            Rect plate = new Rect(c.x-w,c.y-h,w*2,2*h);
            Bevel(plate,h*.26f,Leather,Leather);
            plate=Rect.MinMaxRect(plate.xMin+1.5f,plate.yMin+1.5f,plate.xMax-1.5f,plate.yMax-1.5f);
            Bevel(plate,h*.23f,ink,light);
            plate=Rect.MinMaxRect(plate.xMin+2,plate.yMin+2,plate.xMax-2,plate.yMax-2);
            Bevel(plate,h*.19f,deep,Color.Lerp(deep,ink,.53f));
            for(int side=-1;side<=1;side+=2)
                Disc(c+Vector2.right*(side*w*.73f),h*.18f,h*.25f,IvoryType,SunGold,4);
        }
    }
}
