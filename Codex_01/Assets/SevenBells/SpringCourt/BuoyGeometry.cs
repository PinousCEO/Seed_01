using System;
using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // The six contours trace the alpha silhouettes of the painted emblems.
    internal static partial class BuoyGeometry
    {
        [Serializable] internal sealed class Outline { public Vector2[] edge; }
        [Serializable] internal sealed class Outlines { public Outline[] symbols; }

        sealed class Surface
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<int> triangles = new List<int>();

            public int Point(Vector3 v, Vector2 uv, Color color)
            {
                vertices.Add(v); uvs.Add(uv); colors.Add(color); return vertices.Count - 1;
            }
            public void Tri(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
            public void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }
            public Mesh Finish(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(vertices); m.SetUVs(0, uvs); m.SetColors(colors); m.SetTriangles(triangles, 0);
                m.RecalculateBounds(); return m;
            }
        }

        public static Mesh Float()
        {
            const int sides = 28;
            var s = new Surface();
            float[] radii = { .32f, .38f, .407f, .418f, .417f, .392f, .365f };
            float[] depths = { .115f, .09f, .047f, .021f, -.023f, -.071f, -.087f };
            Color[] tones = { new Color32(86,57,34,255), new Color32(172,99,45,255), new Color32(229,187,124,255),
                new Color32(155,91,44,255), new Color32(243,165,72,255), new Color32(247,195,111,255), new Color32(224,158,83,255) };
            for (int ring = 0; ring < radii.Length; ring++)
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var tone = tones[ring];
                if ((ring == 2 || ring == 3) && i % 7 <= 1) tone = new Color32(239, 106, 45, 255);
                float sun = .86f + .12f * Vector2.Dot(d, new Vector2(-.7f,.7f)) + .025f * Mathf.Cos(a*8);
                s.Point(new Vector3(d.x*radii[ring], d.y*radii[ring], depths[ring]), Vector2.zero, tone * sun);
                if (ring > 0)
                {
                    int n=(i+1)%sides, k=(ring-1)*sides;
                    s.Quad(k+i,k+n,k+n+sides,k+i+sides);
                }
            }
            int center=s.Point(new Vector3(0,0,-.09f),Vector2.zero,tones[6]);
            for (int i = 0; i < sides; i++) s.Tri(center,6*sides+i,6*sides+(i+1)%sides);
            return s.Finish("코르크 부표 · 황동 테");
        }

        public static Mesh FireflyBead()
        {
            var surface=new Surface();
            Color teal=new Color32(37,117,119,255), mint=new Color32(127,227,198,255);
            Color glint=new Color32(239,255,214,255), amber=new Color32(255,186,77,255);
            void Dome(Vector2 center,float radius,float depth,Color rim,Color core)
            {
                const int n=18;
                int tip=surface.Point(new Vector3(center.x,center.y,depth-.13f),Vector2.zero,core);
                for(int ring=1;ring<=3;ring++){
                    float r=ring/3f;
                    for(int j=0;j<n;j++){
                        float a=j*2*Mathf.PI/n;
                        var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        var p=center+radius*r*dir;
                        Color c=Color.Lerp(core,rim,r*(.84f+.16f*(dir.x-dir.y)));
                        int v=surface.Point(new Vector3(p.x,p.y,depth-.13f*(1-r*r)),Vector2.zero,c);
                        int next=j==n-1?v-n+1:v+1;
                        if(ring==1)surface.Tri(tip,v,next);else surface.Quad(v-n,v,next,next-n);
                    }
                }
            }
            Dome(Vector2.zero,.43f,.02f,teal,mint);
            Dome(new Vector2(.025f,-.035f),.15f,-.125f,amber,glint);
            Dome(new Vector2(-.17f,.18f),.062f,-.11f,mint,glint);
            return surface.Finish("Handblown firefly bead");
        }

        // Pierced gold coin. Stepped rims and the fluted edge catch the board's upper-left light.
        public static Mesh VaultCoin()
        {
            var s = new Surface();
            const int sides = 48;
            Color gold = new Color32(238, 172, 56, 255);
            Color patina = new Color32(125, 70, 26, 255);
            Color polished = new Color32(255, 231, 154, 255);
            void Ring(float radius, float z, Color tint, bool square = false, bool fluted = false)
            {
                int first = -1;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * 2 * Mathf.PI / sides;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float r = square ? radius / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y)) : radius;
                    float light = .88f + .12f * Vector2.Dot(dir, new Vector2(-.707f,.707f));
                    if (fluted && i % 2 == 0) { r -= .012f; light *= .71f; }
                    int vertex = s.Point(new Vector3(dir.x*r, dir.y*r, z), Vector2.zero, tint*light);
                    if (i == 0) first = vertex;
                    if (first == 0) continue;
                    int n = (i+1)%sides;
                    s.Quad(first+i-sides,first+n-sides,first+n,first+i);
                }
            }
            Ring(.44f,.09f,patina);
            Ring(.48f,.052f,gold,false,true);
            Ring(.48f,-.028f,gold,false,true);
            Ring(.455f,-.068f,polished);
            Ring(.42f,-.07f,gold);
            Ring(.398f,-.045f,patina);
            Ring(.382f,-.057f,gold);
            Ring(.195f,-.057f,gold,true);
            Ring(.173f,-.079f,polished,true);
            Ring(.145f,-.076f,gold,true);
            Ring(.136f,.075f,patina,true);
            // Four raised mint marks around the square hole, each with a bright and a shaded facet.
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 2;
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 tangent = new Vector2(-radial.y, radial.x);
                int Mark(float x, float y, float z, Color tint)
                {
                    Vector2 p = radial * (.29f + y) + tangent * x;
                    return s.Point(new Vector3(p.x,p.y,z),Vector2.zero,tint);
                }
                int a = Mark(-.085f,0,-.061f,patina);
                int b = Mark(0,.049f,-.061f,gold);
                int c = Mark(.085f,0,-.061f,patina);
                int d = Mark(0,-.049f,-.061f,patina);
                int peak = Mark(-.012f,.005f,-.097f,polished);
                s.Tri(a,b,peak); s.Tri(b,c,peak); s.Tri(c,d,peak); s.Tri(d,a,peak);
            }
            return s.Finish("Pierced vault gold");
        }

        public static Mesh Emblem(Sprite sprite, Vector2[] edge)
        {
            var s = new Surface();
            var aspect = sprite.rect.size / Mathf.Max(sprite.rect.width, sprite.rect.height);
            var mid = Vector2.one * .5f;
            float[] widths = { .94f, 1f, .97f };
            float[] depths = { .06f, -.024f, -.056f };
            for (int ring=0; ring<3; ring++)
            for (int i=0;i<edge.Length;i++)
            {
                var offset=edge[i]-mid;
                Vector2 xy=offset*aspect*widths[ring];
                float value=ring==0?.50f:ring==1?.75f:1f;
                s.Point(new Vector3(xy.x,xy.y,depths[ring]), mid+offset*(ring==2?.98f:.92f),Color.white*value);
                if (ring>0)
                {
                    int k=(ring-1)*edge.Length, n=(i+1)%edge.Length;
                    s.Quad(k+i,k+n,k+n+edge.Length,k+i+edge.Length);
                }
            }
            int center=s.Point(new Vector3(0,0,-.084f),mid,Color.white);
            for (int i=0;i<edge.Length;i++) s.Tri(center,2*edge.Length+i,2*edge.Length+(i+1)%edge.Length);
            return s.Finish(sprite.name + " · 양각");
        }

        public static Mesh Water(Sprite art, Color tint)
        {
            var s=new Surface();
            var rect=art.textureRect;
            var texture=art.texture;
            // Map the photographed divider centers to the six logical columns. Compress the banks into the touch-safe margin.
            float[] heights={-2.62f,-2.39f,2.34f,2.62f};
            float[] uvY={0,.077f,.847f,1};
            const float width=8.25f, centerU=.51f;
            for (int j=0;j<heights.Length;j++)
            {
                float v=(rect.y+uvY[j]*rect.height)/texture.height;
                s.Point(new Vector3(-centerU*width, heights[j], 1),new Vector2(rect.xMin/texture.width,v),tint);
                s.Point(new Vector3((1-centerU)*width, heights[j], 1),new Vector2(rect.xMax/texture.width,v),tint);
                if(j>0)s.Quad(j*2-2,j*2-1,j*2+1,j*2);
            }
            return s.Finish(art.name);
        }

        public static Mesh Moorings()
        {
            var s=new Surface();
            Color shade=new Color32(66,99,87,255), rope=new Color32(211,196,140,255), glint=new Color32(240,227,178,255);
            for(int row=1;row<RuneBoard.Height;row++)
            for(int col=0;col<RuneBoard.Width;col++)
            {
                float left=col-RuneBoard.Width*.5f, top=row-RuneBoard.Height*.5f;
                int previous=-1;
                for(int step=0;step<=12;step++)
                {
                    float u=step/12f, y=top-.04f*Mathf.Sin(u*Mathf.PI);
                    float x=left+u;
                    int first=s.Point(new Vector3(x,y-.019f,.53f),Vector2.zero,shade);
                    s.Point(new Vector3(x,y,.53f),Vector2.zero,step%2==0?rope:glint);
                    s.Point(new Vector3(x,y+.012f,.53f),Vector2.zero,glint);
                    if(previous>=0){s.Quad(previous,first,first+1,previous+1);s.Quad(previous+1,first+1,first+2,previous+2);}
                    previous=first;
                }
            }
            return s.Finish("수로 계류줄 · 다섯 줄의 부표");
        }
        public static Mesh Card(Sprite sprite)
        {
            var s=new Surface();
            var vertices=sprite.vertices; var uv=sprite.uv;var triangles=sprite.triangles;
            float span=Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);
            for(int i=0;i<vertices.Length;i++)s.Point(((Vector3)vertices[i]-sprite.bounds.center)/span,uv[i],Color.white);
            for(int i=0;i<triangles.Length;i+=3)s.Tri(triangles[i],triangles[i+1],triangles[i+2]);
            return s.Finish(sprite.name);
        }
    }
}
