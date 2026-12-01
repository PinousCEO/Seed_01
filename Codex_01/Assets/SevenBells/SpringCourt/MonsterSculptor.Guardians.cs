using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            // Sections from nose to tail: z, centre height, half-width, half-height.
            // Across the jaw, neck and back the skin has a single continuous normal field.
            static Vector4 Section(float z,float y,float w,float h)=>new Vector4(z,y,w,h);
            static Vector4 Spline(Vector4 a,Vector4 b,Vector4 c,Vector4 d,float t)
                =>.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);

            void Mantle(int top,int underside,params Vector4[] sections)
            {
                const int sides=40, samples=5;
                int start=mesh.v.Count, rings=(sections.Length-1)*samples+1;
                Vector4 At(float u)
                {
                    u=Mathf.Clamp(u,0,sections.Length-1);
                    int j=Mathf.Min((int)u,sections.Length-2);
                    return Spline(sections[Mathf.Max(0,j-1)],sections[j],sections[j+1],
                        sections[Mathf.Min(sections.Length-1,j+2)],u-j);
                }
                Vector3 Point(Vector4 q,float x,float y)=>V(Mathf.Max(.003f,q.z)*x,q.y+Mathf.Max(.003f,q.w)*y,q.x);
                for(int i=0;i<rings;i++)
                {
                    float u=i/(float)samples;
                    var q=At(u);var before=At(u-.04f);var after=At(u+.04f);
                    for(int j=0;j<sides;j++)
                    {
                        float a=j*2*Mathf.PI/sides, x=Mathf.Cos(a), y=Mathf.Sin(a);
                        var tangent=V(-q.z*y,q.w*x,0);
                        var along=Point(after,x,y)-Point(before,x,y);
                        var n=Vector3.Cross(tangent,along).normalized;
                        float mask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.02f,-.57f,y));
                        var c=Color.Lerp(H(top),H(underside),mask);
                        c.a=.42f;Vertex(Point(q,x,y),n,c);
                        if(i==0)continue;
                        int k=start+(i-1)*sides+j,l=start+(i-1)*sides+(j+1)%sides;
                        Triangle(k,l,l+sides);Triangle(k,l+sides,k+sides);
                    }
                }
                for(int j=1;j<sides-1;j++){
                    Triangle(start,start+j+1,start+j);
                    int end=start+(rings-1)*sides;Triangle(end,end+j,end+j+1);}
            }

            // Bent tapered forms, sampled along the entire spine for the silhouette.
            void Curl(int tone,params Vector4[] knots)
            {
                const int steps=5;
                int count=(knots.Length-1)*steps+1;
                var points=new Vector3[count];var widths=new float[count];
                for(int i=0;i<count;i++){
                    int j=Mathf.Min(i/steps,knots.Length-2);float t=i/(float)steps-j;
                    var q=Spline(knots[Mathf.Max(0,j-1)],knots[j],knots[j+1],knots[Mathf.Min(knots.Length-1,j+2)],t);
                    points[i]=new Vector3(q.x,q.y,q.z);widths[i]=Mathf.Max(.003f,q.w);}
                Sweep(tone,points,widths,14);
            }
            static Vector4 Knot(float x,float y,float z,float radius)=>new Vector4(x,y,z,radius);

            // A cupped fin, feather or shell plate with broad planes and a fine rounded edge.
            void Blade(Vector3 root,Vector3 bend,Vector3 tip,Vector3 breadth,float thick,int baseColor,int edgeColor)
            {
                const int rings=12,sides=16;
                int first=mesh.v.Count;
                for(int i=0;i<=rings;i++){
                    float t=i/(float)rings,d=1-t;
                    var axis=(2*d*(bend-root)+2*t*(tip-bend)).normalized;
                    var wide=Vector3.ProjectOnPlane(breadth,axis).normalized;
                    var up=Vector3.Cross(axis,wide).normalized;
                    bool reverse=up.y<0;
                    if(reverse)up=-up;
                    var center=d*d*root+2*d*t*bend+t*t*tip;
                    float profile=.018f+.982f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.72f);
                    for(int j=0;j<sides;j++){
                        float a=2*Mathf.PI*j/sides,co=Mathf.Cos(a),si=Mathf.Sin(a);
                        var normal=(wide*(co*thick)+up*(si*breadth.magnitude)-axis*(.025f*Mathf.Cos(Mathf.PI*t))).normalized;
                        float rim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.73f,.97f,Mathf.Abs(co)));
                        var color=Color.Lerp(H(baseColor),H(edgeColor),.70f*rim+.24f*t);
                        Vertex(center+profile*(wide*(co*breadth.magnitude)+up*(si*thick)),normal,color);
                        if(i==0)continue;
                        int k=first+(i-1)*sides+j,l=first+(i-1)*sides+(j+1)%sides;
                        if(reverse){Triangle(k,l+sides,l);Triangle(k,k+sides,l+sides);}
                        else {Triangle(k,l,l+sides);Triangle(k,l+sides,k+sides);}}
                }
            }


            void InsetEye(int side,Vector3 anchor,float r,bool fierce)
            {
                var look=V(side*.43f,.23f,-1).normalized;
                var centre=anchor+look*r*.27f;
                Eye(mesh,centre,r*1.24f,look);
                if(fierce){
                    var inner=centre+V(-side*r*.78f,r*.57f,-r*.70f);
                    var outer=centre+V(side*r*.77f,r*1.04f,-r*.49f);
                    Stem(inner,outer,r*.23f,skin);
                }
            }
        }
    }
}
