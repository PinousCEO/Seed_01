using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        // The same two-subdivision icosphere is reused for small sculpted parts.
        static List<Vector3> regionalDirections;
        static List<int> regionalFaces;

        sealed partial class Creature
        {
            readonly B mesh;
            readonly bool guardian;
            struct Mass
            {
                public Vector3 centre, inverseRadii;
                public Quaternion worldToLocal;
            }
            readonly List<Mass> occluders=new List<Mass>();
            int skin, belly, accent, trim;
            const int Ink = 0x292336, Ivory = 0xFFEDCB, Brass = 0xE3A643;
            static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
            static readonly int[] Sides = { -1, 1 };

            Creature(B mesh,int species)
            {
                this.mesh=mesh;
                guardian=species%5==3;
            }

            void Vertex(Vector3 at, Vector3 normal, Color tint)
            {
                mesh.v.Add(at);mesh.n.Add(normal);mesh.c.Add(tint);
            }

            void Triangle(int a,int b,int c)
            {
                mesh.t.Add(a);mesh.t.Add(b);mesh.t.Add(c);
            }

            void Oval(float x,float y,float z,float rx,float ry,float rz,int color,float pitch=0,float yaw=0,float roll=0)
            {
                var center=V(x,y,z);
                var rot=Quaternion.Euler(pitch,yaw,roll);
                var top=H(color);
                var low=Color.Lerp(top,H(0x382B40),.22f);
                var scale=V(rx,ry,rz);
                var inverse=V(1/rx,1/ry,1/rz);
                if(guardian && rx>.125f && rz>.125f && ry>.095f)
                    occluders.Add(new Mass {centre=center,inverseRadii=inverse,worldToLocal=Quaternion.Inverse(rot)});
                int first=mesh.v.Count;
                bool round=guardian && Mathf.Max(rx,ry,rz)>.10f;
                var directions=round?icoV:regionalDirections;
                var faces=round?icoF:regionalFaces;
                foreach(var v in directions)
                {
                    var shade=Color.Lerp(low,top,.55f+.5f*v.y);
                    if(guardian && color==skin && Mathf.Max(rx,rz)>.17f)
                    {
                        // A paler jaw and darker temples model the coat around the eyes.
                        float mask=Mathf.SmoothStep(0,1,Mathf.Clamp01((-v.y-.08f)*2.3f));
                        shade=Color.Lerp(shade,H(belly),mask*.50f);
                        float flank=Mathf.Clamp01((Mathf.Abs(v.x)-.60f)*3.3f);
                        shade=Color.Lerp(shade,H(trim),flank*mask*.17f);
                    }
                    // Body and large shell plates receive a coat; eyes and bright trim stay clear.
                    if(guardian && Mathf.Max(rx,rz)>.12f && (color==skin || color==accent || color==belly))
                        shade.a=color==belly?.55f:1f;
                    Vertex(center+rot*Vector3.Scale(v,scale),rot*Vector3.Scale(v,inverse).normalized,shade);
                }
                foreach(var f in faces)mesh.t.Add(first+f);
            }

            // Continuous rings around a bent spine. Transporting the previous axis keeps sharp turns untwisted.
            void Sweep(int color,Vector3[] points,float[] radii,int facets=9)
            {
                int first=mesh.v.Count;
                var axis=Vector3.zero;
                var tint=H(color);
                for(int i=0;i<points.Length;i++)
                {
                    var tangent=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(i-1,0)]).normalized;
                    axis=Vector3.ProjectOnPlane(axis,tangent);
                    if(axis.sqrMagnitude<.0001f)axis=Vector3.Cross(tangent,Mathf.Abs(tangent.y)<.85f?Vector3.up:Vector3.right);
                    axis.Normalize();
                    var across=Vector3.Cross(tangent,axis);
                    for(int s=0;s<facets;s++)
                    {
                        float angle=s*2*Mathf.PI/facets;
                        var n=axis*Mathf.Cos(angle)+across*Mathf.Sin(angle);
                        Vertex(points[i]+n*radii[i],n,tint);
                        if(i==0)continue;
                        int a=first+(i-1)*facets+s, b=first+(i-1)*facets+(s+1)%facets;
                        Triangle(a,b,a+facets);Triangle(b,b+facets,a+facets);
                    }
                }
                for(int end=0;end<2;end++)
                {
                    int i=end*(points.Length-1);
                    int tip=mesh.v.Count;
                    Vertex(points[i],(points[i]-points[end==0?1:i-1]).normalized,tint);
                    int ring=first+i*facets;
                    for(int j=0;j<facets;j++)
                    {
                        int a=ring+j,b=ring+(j+1)%facets;
                        if(end==0)Triangle(tip,b,a);else Triangle(tip,a,b);
                    }
                }
            }

            void Horn(Vector3 basePoint,Vector3 elbow,Vector3 tip,float width,int color)
                => Sweep(color,new[]{basePoint,elbow,tip},new[]{width,width*.65f,.004f});
            void Stem(Vector3 a,Vector3 b,float width,int color)
                => Sweep(color,new[]{a,b},new[]{width,width});
            void Disc(Vector3 at,Vector3 axis,float radius,float height,int edge,int cap)
                => Cylinder(mesh,at,axis,radius,height,H(edge),H(cap));

            // A two-sided solid leaf, feather, fin or wing panel, with a raised central ridge.
            void Leaf(Vector3 root,Vector3 tip,Vector3 breadth,float thickness,int color)
            {
                var spine=tip-root;
                var normal=Vector3.Cross(spine,breadth).normalized;
                var center=root+spine*.47f;
                var rim=new[]{root,root+spine*.24f+breadth*.74f,center+breadth,root+spine*.74f+breadth*.60f,
                    tip,root+spine*.74f-breadth*.55f,center-breadth,root+spine*.24f-breadth*.74f};
                var tint=H(color);
                if(guardian && spine.sqrMagnitude>.032f)tint.a=.78f;
                for(int i=0;i<rim.Length;i++)
                {
                    int j=(i+1)%rim.Length;
                    Flat(rim[j],rim[i],center+normal*thickness,tint);
                    Flat(rim[i],rim[j],center-normal*thickness,tint);
                }
            }

            void Flat(Vector3 a,Vector3 b,Vector3 c,Color color)
            {
                int first=mesh.v.Count;
                var normal=Vector3.Cross(b-a,c-a).normalized;
                Vertex(a,normal,color);Vertex(b,normal,color);Vertex(c,normal,color);
                Triangle(first,first+1,first+2);
            }

            void Hoop(Vector3 at,Vector3 horizontal,Vector3 vertical,float tube,int color,float start=0,float end=360)
            {
                int count=Mathf.Max(5,Mathf.CeilToInt(Mathf.Abs(end-start)/15));
                var p=new Vector3[count+1];var widths=new float[p.Length];
                for(int i=0;i<=count;i++)
                {
                    float angle=Mathf.Lerp(start,end,i/(float)count)*Mathf.Deg2Rad;
                    p[i]=at+horizontal*Mathf.Cos(angle)+vertical*Mathf.Sin(angle);widths[i]=tube;
                }
                Sweep(color,p,widths,8);
            }

            void Block(Vector3 center,Vector3 half,int color,float yaw=0,float roll=0)
            {
                // Cut corners leave a bevel big enough to read from the battle camera.
                var rot=Quaternion.Euler(0,yaw,roll);
                var rim=new[]{V(-.78f,0,-1),V(.78f,0,-1),V(1,0,-.78f),V(1,0,.78f),
                    V(.78f,0,1),V(-.78f,0,1),V(-1,0,.78f),V(-1,0,-.78f)};
                Vector3 Pt(int i,float scale,float h) => center+rot*Vector3.Scale(rim[i]*scale+Vector3.up*h,half);
                Color c=H(color);
                if(guardian && color==accent)c.a=.88f;
                for(int i=0;i<8;i++)
                {
                    int j=(i+1)%8;
                    Vector3 a=Pt(i,1,-.8f),b=Pt(j,1,-.8f),d=Pt(i,1,.7f),e=Pt(j,1,.7f),f=Pt(i,.91f,1),g=Pt(j,.91f,1);
                    Flat(a,d,b,c);Flat(b,d,e,c);Flat(d,f,e,c);Flat(e,f,g,c);
                    Flat(f,center+rot*Vector3.up*half.y,g,c);Flat(b,center-rot*Vector3.up*.8f*half.y,a,c);
                }
            }

            void Eyes(float x,float y,float z,float r,bool fierce=false)
            {
                foreach(int s in Sides)
                {
                    if(guardian)
                    {
                        InsetEye(s,V(s*x,y,z),r,fierce);
                        continue;
                    }
                    int eye=mesh.v.Count;
                    var p=V(s*x,y,z);var look=V(s*.09f,.22f,-1).normalized;
                    Oval(p.x,p.y,p.z,r,r*.97f,r*.88f,Ivory);
                    p+=look*(r*.70f);
                    Oval(p.x,p.y,p.z,r*.62f,r*.70f,r*.45f,Ink,0,-s*18);
                    Oval(p.x-r*.16f,p.y+r*.28f,p.z-r*.37f,r*.19f,r*.19f,r*.13f,0xFFFFFF);
                    mesh.eyes.Add(new RangeInt(eye,mesh.v.Count-eye));
                    if(fierce)Stem(V(s*(x-.73f*r),y+r*.55f,z-r*.66f),V(s*(x+.76f*r),y+r*.97f,z-r*.45f),r*.23f,skin);
                }
            }

            Matrix4x4 FitToCell()
            {
                var bounds=new Bounds(mesh.v[0],Vector3.zero);
                foreach(var v in mesh.v)bounds.Encapsulate(v);
                float scale=Mathf.Min(1.05f/Mathf.Max(bounds.size.x,bounds.size.z),1.10f/bounds.size.y);
                var origin=V(bounds.center.x,bounds.min.y,bounds.center.z);


                for(int i=0;i<mesh.v.Count;i++)
                {
                    if(guardian)
                    {
                        // Bake broad contact shade beneath the head, armour and fins.
                        // A convex part never shades its own outward-facing vertices.
                        float contact=0;
                        foreach(var mass in occluders)
                        {
                            Vector3 toward=mass.centre-mesh.v[i];
                            float facing=Vector3.Dot(toward,mesh.n[i]);
                            if(facing<=0)continue;
                            float radius=Vector3.Scale(mass.worldToLocal*toward,mass.inverseRadii).sqrMagnitude;
                            contact=Mathf.Max(contact,Mathf.Clamp01((2.4f-radius)*.62f)*Mathf.Clamp01(facing*8));
                        }
                        mesh.c[i]*=1-.13f*contact;
                    }
                    mesh.v[i]=(mesh.v[i]-origin)*scale;
                }
                return Matrix4x4.Scale(Vector3.one*scale)*Matrix4x4.Translate(-origin);
            }
        }
    }
}
