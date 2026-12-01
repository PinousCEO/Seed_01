using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // Rings are perpendicular to the stroke in world space. Even the thin trails have a closed cross-section.
    internal sealed class SpellGeometry
    {
        readonly List<Vector3> vertices = new List<Vector3>(1024);
        readonly List<Color32> colors = new List<Color32>(1024);
        readonly List<int> indices = new List<int>(4096);
        static readonly Vector2[][] circles = MakeCircles();

        static Vector2[][] MakeCircles()
        {
            var rings = new Vector2[11][];
            for (int sides = 3; sides < rings.Length; sides++)
            {
                rings[sides] = new Vector2[sides];
                for (int i = 0; i < sides; i++)
                {
                    float angle = 2 * Mathf.PI * i / sides;
                    rings[sides][i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
            }
            return rings;
        }

        public void Clear() { vertices.Clear(); colors.Clear(); indices.Clear(); }

        // A tapered, closed flame. Hard pigment seams wrap the entire section so it also reads from the side.
        public void CometFlame(Vector3[] path,float[] widths,Vector3 side,Vector3 depth,float thickness)
        {
            Color32 dark=new(154,43,51,150),red=new(245,77,35,202),gold=new(255,168,44,232),cream=new(255,233,144,250);
            var ring=circles[8];
            for(int j=0;j<8;j++){
                var a=ring[j];var b=ring[(j+1)%8];
                var tint=j switch {1 or 5=>cream,0 or 4 or 6=>gold,2 or 7=>red,_=>dark};
                int first=vertices.Count;
                for(int i=0;i<path.Length;i++){
                    Vertex(path[i]+(side*a.x+depth*(a.y*thickness))*widths[i],tint);
                    Vertex(path[i]+(side*b.x+depth*(b.y*thickness))*widths[i],tint);
                    if(i==0)continue;
                    int v=first+i*2;Triangle(v-2,v-1,v);Triangle(v,v-1,v+1);
                }
            }
        }

        // The two faces fold along a living midrib. The tip hooks as the leaf opens.
        public void Leaf(Vector3 foot,Vector3 axis,float length,float curl,Color32 shade,Color32 face,Color32 rim)
        {
            if(length<.008f)return;
            Axes(axis,out var side,out var normal);
            if(normal.y<0)normal=-normal;
            int previous=0;
            for(int j=0;j<=8;j++){
                float u=j/8f;
                float w=length*.32f*Mathf.Sin(Mathf.PI*Mathf.Pow(u,.81f))*(j%2==0?.87f:1);
                var centre=foot+axis*(length*u)+normal*(length*(.20f*Mathf.Sin(Mathf.PI*u)-.14f*u*u))+side*(length*.16f*curl*u*u);
                var ridge=centre+normal*(w*.37f);
                int row=Vertex(centre-side*w,shade);
                Vertex(ridge-side*.06f*w,face);Vertex(ridge+side*.055f*w,rim);Vertex(centre+side*w,face);
                if(j>0)for(int k=0;k<3;k++){
                    Triangle(previous+k,previous+k+1,row+k);Triangle(previous+k+1,row+k+1,row+k);
                }
                previous=row;
            }
        }

        // A closed, twisting fold. Apricot sits inside the curl and red on the outer skin.
        public void FlameFold(Vector3[] spine,float[] widths,Vector3 across,Vector3 depth,float beat)
        {
            Color32 ember=new(137,40,48,68),red=new(218,59,43,128),orange=new(252,122,51,201),apricot=new(255,202,114,233);
            int previous=0;
            for(int i=0;i<spine.Length;i++){
                float u=i/(spine.Length-1f),w=widths[i];
                float twist=.56f*Mathf.Sin(beat+u*4.4f);
                var wing=across*Mathf.Cos(twist)+depth*Mathf.Sin(twist);
                var rise=depth*Mathf.Cos(twist)-across*Mathf.Sin(twist);
                var p=spine[i];
                int row=Vertex(p-wing*w,red);
                Vertex(p-wing*(.65f*w)+rise*(.32f*w),orange);
                Vertex(p-wing*(.26f*w)+rise*(.47f*w),u<.56f?apricot:orange);
                Vertex(p+wing*(.08f*w)+rise*(.44f*w),orange);
                Vertex(p+wing*(.72f*w)+rise*(.19f*w),red);
                Vertex(p+wing*w,ember);Vertex(p-rise*(.26f*w),red);
                if(i>0)Join(previous,row,7);
                previous=row;
            }
        }

        public void Upload(Mesh mesh)
        {
            mesh.Clear();
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
        }

        int Vertex(Vector3 point, Color32 tint)
        {
            int i = vertices.Count;
            vertices.Add(point);
            colors.Add(tint);
            return i;
        }

        void Triangle(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }

        static void Axes(Vector3 dir, out Vector3 u, out Vector3 v)
        {
            var axis = dir.normalized;
            u = Vector3.Cross(Mathf.Abs(axis.y) > .92f ? Vector3.forward : Vector3.up, axis).normalized;
            v = Vector3.Cross(axis, u);
        }

        int Ring(Vector3 center, Vector3 u, Vector3 v, int sides, Color32 tint)
        {
            int start = vertices.Count;
            foreach (var xy in circles[sides]) Vertex(center + u * xy.x + v * xy.y, tint);
            return start;
        }

        void Join(int a, int b, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Triangle(a+i, a+j, b+j);
                Triangle(a+i, b+j, b+i);
            }
        }

        public void Tube(Vector3 a, Vector3 b, float r0, float r1, Color32 baseTint, Color32 tipTint, int sides = 5)
        {
            if (Mathf.Max(r0,r1) < .003f || (b-a).sqrMagnitude < .000001f) return;
            Axes(b-a,out var u,out var v);
            int lo=Ring(a,u*r0,v*r0,sides,baseTint);
            int hi=Ring(b,u*r1,v*r1,sides,tipTint);
            Join(lo,hi,sides);
        }

        public void Stroke(Vector3[] path,float[] widths,Color32[] tints,int count,float thickness)
        {
            int prev=0;Vector3 side=Vector3.zero;
            for(int i=0;i<count;i++)
            {
                var axis=(path[Mathf.Min(count-1,i+1)]-path[Mathf.Max(0,i-1)]).normalized;
                if(i==0)Axes(axis,out side,out _);
                else side=Vector3.ProjectOnPlane(side,axis).normalized;
                var ring=Ring(path[i],side*widths[i],Vector3.Cross(axis,side)*(widths[i]*thickness),6,tints[i]);
                if(i>0)Join(prev,ring,6);
                prev=ring;
            }
        }

        // A variable-width band swept along a spatial curve. Both outside edges fall to zero light.
        public void LightBand(Vector3[] path, float[] widths, int count, Vector3 spread, Color32 light)
        {
            if(count<2 || light.a==0)return;
            var clear=light;clear.a=0;
            int prev=0;
            for(int i=0;i<count;i++)
            {
                var axis=path[Mathf.Min(count-1,i+1)]-path[Mathf.Max(0,i-1)];
                var cross=Vector3.ProjectOnPlane(spread,axis).normalized;
                if(cross.sqrMagnitude<.01f)Axes(axis,out cross,out _);
                var half=cross*widths[i];
                int a=Vertex(path[i]-half,clear);
                Vertex(path[i],light);Vertex(path[i]+half,clear);
                if(i>0){
                    Triangle(prev,a,prev+1);Triangle(prev+1,a,a+1);
                    Triangle(prev+1,a+1,prev+2);Triangle(prev+2,a+1,a+2);
                }
                prev=a;
            }
        }

        public void Gem(Vector3 a, Vector3 b, float width, Color32 baseTint, Color32 tipTint, float shoulder=.54f, float thickness=1, int sides=6)
        {
            if (width < .003f || (b-a).sqrMagnitude < .000001f) return;
            Axes(b-a,out var u,out var v);
            var edge=Vector3.Lerp(a,b,shoulder);
            int lo=Vertex(a,baseTint);
            int ring=Ring(edge,u*width,v*(width*thickness),sides,Color32.Lerp(baseTint,tipTint,.43f));
            int tip=Vertex(b,tipTint);
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                Triangle(lo,ring+j,ring+i);
                Triangle(ring+i,ring+j,tip);
            }
        }

        public void Ray(Vector3 point,Vector3 direction,float length,float width,Color32 light,Color32 core,Color32 tail)
        {
            if(length<.002f || width<.002f)return;
            var axis=direction.normalized;
            var shoulder=point-axis*length*.27f;
            Tube(shoulder-axis*(length*.73f),shoulder,0,width,tail,light,6);
            Tube(shoulder,point,width,0,light,core,6);
        }

        // Raised centre and two hard pigment breaks make the stroke readable over a lit tile.
        // It is tessellated in world space and can wrap around or pass behind actors.
        public void PaintedBand(Vector3[] path,float[] widths,int count,Vector3 across,Color32 ink,Color32 face,Color32 highlight,bool inPlane=false)
        {
            int previous=0;
            for(int i=0;i<count;i++){
                var axis=(path[Mathf.Min(count-1,i+1)]-path[Mathf.Max(0,i-1)]).normalized;
                var side=(inPlane?Vector3.Cross(across,axis):Vector3.ProjectOnPlane(across,axis)).normalized;
                if(side.sqrMagnitude<.01f)Axes(axis,out side,out _);
                float width=widths[i];
                var lip=Vector3.Cross(axis,side)*(.12f*width);
                var p=path[i];
                int row=Vertex(p-side*width,ink);
                Vertex(p-side*(width*.79f),ink);
                Vertex(p-side*(width*.72f)+lip,face);
                Vertex(p-side*(width*.28f)+lip,face);
                Vertex(p-side*(width*.19f)+lip*1.35f,highlight);
                Vertex(p+side*(width*.36f)+lip,highlight);
                Vertex(p+side*(width*.48f)+lip*.8f,face);
                Vertex(p+side*width,face);
                if(i>0)for(int j=0;j<7;j++){
                    Triangle(previous+j,previous+j+1,row+j);
                    Triangle(previous+j+1,row+j+1,row+j);
                }
                previous=row;
            }
        }


        public void ImpactStar(Vector3 center,Vector3 horizontal,Vector3 vertical,float radius,float angle)
        {
            if(radius<.008f)return;
            const int points=18;
            int middle=Vertex(center,new Color32(255,251,207,238));
            int rings=vertices.Count;
            for(int j=0;j<points;j++){
                float a=j*Mathf.PI*2/points+angle;
                float peak=j%2==0?.86f+.14f*Mathf.Sin(j*33.7f):.33f+.075f*Mathf.Cos(j*7.1f);
                var spoke=(horizontal*Mathf.Cos(a)+vertical*Mathf.Sin(a))*radius*peak;
                Vertex(center+spoke*.43f,new Color32(255,246,184,244));
                Vertex(center+spoke*.46f,new Color32(255,202,78,233));
                Vertex(center+spoke*.73f,new Color32(255,202,78,233));
                Vertex(center+spoke*.76f,new Color32(238,78,40,202));
                Vertex(center+spoke*.91f,new Color32(238,78,40,202));
                Vertex(center+spoke*.93f,new Color32(132,52,65,154));
                Vertex(center+spoke,new Color32(132,52,65,154));
            }
            for(int j=0;j<points;j++){
                int row=rings+7*j,next=rings+7*((j+1)%points);
                Triangle(middle,row,next);
                for(int band=0;band<6;band++){
                    Triangle(row+band,row+band+1,next+band);
                    Triangle(row+band+1,next+band+1,next+band);
                }
            }
        }


        public void Arc(Vector3 center, Vector3 u, Vector3 v, float start, float sweep,float radius,float gauge,Color32 baseTint,Color32 edge,int steps=18)
        {
            Vector3 prev=center+(u*Mathf.Cos(start)+v*Mathf.Sin(start))*radius;
            for (int i=1;i<=steps;i++)
            {
                float t=(float)i/steps, angle=start+sweep*t;
                var next=center+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*radius;
                Tube(prev,next,gauge,gauge,Color32.Lerp(baseTint,edge,(i-1f)/steps),Color32.Lerp(baseTint,edge,t),4);
                prev=next;
            }
        }
    }
}
