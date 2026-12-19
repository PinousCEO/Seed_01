using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // All lengths are in wheel radii. +X points up the millrace, and the front bearing is on -Z.
    internal sealed class MillwheelModel
    {
        const float Step = 2 * Mathf.PI / PlazaMillwheel.Buckets;
        const float Cheek = .31f, InletZ = PlazaMillwheel.InletZ;
        const float CatchAngle = 104f * Mathf.Deg2Rad;
        static readonly Vector3 OldLip = PlazaMillwheel.AtDepth(new Vector2(223, 118), InletZ);
        static readonly Vector3 Lip = new(.075f, OldLip.y - .022f * (OldLip.x - .075f), InletZ);
        static readonly Vector3 Catch = Polar(CatchAngle, .945f, InletZ);

        static readonly Color32 Oak = new(201, 139, 82, 255), LightOak = new(217, 154, 94, 255);
        static readonly Color32 EndGrain = new(147, 91, 54, 255), Inside = new(144, 96, 63, 255);
        static readonly Color32 Iron = new(103, 92, 74, 12);
        static readonly Color32 Stream = new(255, 255, 255, 255), Spill = new(255, 255, 255, 192);
        static readonly Color32 Pool = new(180, 222, 214, 112), Foam = new(248, 253, 238, 0);
        static readonly Vector3 Front = Vector3.back;
        readonly Geometry wood = new();

        static Vector3 Polar(float angle, float radius, float z) => new(Mathf.Cos(angle)*radius, Mathf.Sin(angle)*radius, z);
        static Vector3 WithZ(Vector3 p, float z) => new(p.x, p.y, z);
        static Color32 Shade(Color32 c, float k) => new((byte)Mathf.Min(255, c.r*k), (byte)Mathf.Min(255, c.g*k), (byte)Mathf.Min(255, c.b*k), c.a);

        internal Mesh Rotor()
        {
            wood.Clear();
            // Two joined wooden cheeks leave the mouths of the buckets exposed beyond their rims.
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * Cheek;
                for (int i = 0; i < PlazaMillwheel.Buckets; i++)
                {
                    float a = (i + .26f) * Step;
                    RimSegment(a + .0055f, a + Step - .0055f, z, Shade(Oak, 1 + .045f * Mathf.Sin(i * 2.4f)));
                    Vector3 pin = Polar(a + Step * .15f, .819f, z + side * .036f);
                    Stud(pin, side, .023f, .011f, Iron);
                }
                for (int i = 0; i < 6; i++)
                {
                    float a = .38f + i * Mathf.PI / 3;
                    Vector3 across = Polar(a + Mathf.PI * .5f, 1, 0);
                    Beam(Polar(a, .044f, z * .81f), Polar(a, .839f, z * .81f), across,
                        .084f, .054f, .040f, side < 0 ? LightOak : Oak);
                }
            }

            for (int i = 0; i < PlazaMillwheel.Buckets; i++)
            {
                float a = i * Step;
                Vector3 root = Polar(a + .17f, .687f, 0), bend = Polar(a + .048f, .838f, 0), tip = Polar(a - .105f, 1f, 0);
                // The floor and the raked lip are separate planks. Their ends run into both cheeks.
                Vector3 next = Polar(a + Step + .17f, .687f, 0);
                Beam(root, next, Vector3.forward, .307f, .307f, .027f, Inside);
                Color32 plank = Shade(Oak, .97f + .055f * Mathf.Sin(i * 1.7f));
                Beam(root, bend + (bend-root).normalized * .008f, Vector3.forward, .318f, .334f, .026f, Shade(plank,.92f));
                Beam(bend, tip, Vector3.forward, .334f, .349f, .025f, plank);
            }
            Axle(-.43f, .99f, .081f, 10, EndGrain, Vector3.zero);
            Axle(-.352f, .351f, .157f, 8, Oak, Vector3.zero);
            Axle(-.366f, -.336f, .155f, 8, Iron, Vector3.zero);
            Axle(.324f, .354f, .151f, 8, Iron, Vector3.zero);
            return wood.Mesh("Mill wheel, scoops and axle");
        }

        static readonly int[] Sides = { -1, 1 };
        void RimSegment(float start, float end, float z, Color32 pigment)
        {
            // Chamfers catch the fixed sun. The joints are cut across the ring like real felloes.
            const float inner = .740f, outer = .925f, half = .037f, bevel = .014f;
            wood.NextBoard();
            Vector2[] section = {
                new(inner+bevel,-half), new(outer-bevel,-half), new(outer,-half+bevel), new(outer,half-bevel),
                new(outer-bevel,half), new(inner+bevel,half), new(inner,half-bevel), new(inner,-half+bevel)
            };
            const int parts = 4;
            for (int j = 0; j < parts; j++)
            {
                float a = Mathf.Lerp(start,end,j/(float)parts), b = Mathf.Lerp(start,end,(j+1f)/parts);
                Vector3 radial = Polar((a+b)*.5f,1,0);
                for (int n = 0; n < section.Length; n++)
                {
                    Vector2 p = section[n], q = section[(n+1)%section.Length];
                    Vector3 normal = radial*(q.y-p.y) - Vector3.forward*(q.x-p.x);
                    Color32 color = n==6 ? Shade(pigment,.86f) : pigment;
                    wood.Quad(Polar(a,p.x,z+p.y), Polar(b,p.x,z+p.y), Polar(b,q.x,z+q.y), Polar(a,q.x,z+q.y),
                        normal,color,j/(float)parts,(j+1f)/parts,edged:n==0 || n==4);
                }
            }
            foreach (float a in new[]{start,end})
            {
                Vector3 centre = Polar(a,(inner+outer)*.5f,z);
                Vector3 outward = Polar(a + (a==start ? -1:1)*Mathf.PI*.5f,1,0);
                for (int n=0;n<section.Length;n++)
                {
                    Vector2 p=section[n], q=section[(n+1)%section.Length];
                    wood.Tri(centre,Polar(a,p.x,z+p.y),Polar(a,q.x,z+q.y),outward,EndGrain);
                }
            }
        }

        static readonly Vector2[] Octagon = {
            new(.75f,-1), new(1,-.75f), new(1,.75f), new(.75f,1),
            new(-.75f,1), new(-1,.75f), new(-1,-.75f), new(-.75f,-1)
        };
        void Beam(Vector3 a, Vector3 b, Vector3 width, float widthA, float widthB, float halfDepth, Color32 tone)
        {
            wood.NextBoard();
            Vector3 along=(b-a).normalized;
            Vector3 sideways=(width-along*Vector3.Dot(width,along)).normalized;
            Vector3 depth=Vector3.Cross(along,sideways);
            Vector3 Edge(Vector3 p,Vector2 uv,float w)
            {
                float bevel=Mathf.Min(.014f,halfDepth*.38f,w*.38f);
                float dx=Mathf.Sign(uv.x)*(w-(Mathf.Abs(uv.x)<1?bevel:0));
                float dy=Mathf.Sign(uv.y)*(halfDepth-(Mathf.Abs(uv.y)<1?bevel:0));
                return p+sideways*dx+depth*dy;
            }
            for(int i=0;i<Octagon.Length;i++)
            {
                Vector2 p=Octagon[i], q=Octagon[(i+1)%Octagon.Length];
                Vector3 ap=Edge(a,p,widthA),aq=Edge(a,q,widthA),bp=Edge(b,p,widthB),bq=Edge(b,q,widthB);
                wood.Quad(ap,bp,bq,aq,(ap+aq)*.5f-a,tone,edged:(ap-aq).sqrMagnitude>.0036f && (ap-bp).sqrMagnitude>.0064f);
                wood.Tri(a,aq,ap,-along,Shade(tone,.88f));
                wood.Tri(b,bp,bq,along,Shade(tone,.91f));
            }
        }

        void Axle(float z0,float z1,float r,int sides,Color32 c,Vector3 centre)
        {
            Vector3 offset=WithZ(centre,0);
            for(int j=0;j<sides;j++)
            {
                Vector3 a=Polar(2*Mathf.PI*j/sides,r,0), b=Polar(2*Mathf.PI*(j+1)/sides,r,0);
                Vector3 p=offset+WithZ(a,z0),q=offset+WithZ(b,z0),s=offset+WithZ(a,z1),t=offset+WithZ(b,z1);
                wood.Quad(p,s,t,q,a+b,c);
                wood.Tri(offset+Vector3.forward*z0,q,p,Front,c);
                wood.Tri(offset+Vector3.forward*z1,s,t,-Front,c);
            }
        }

        void Stud(Vector3 centre,int side,float radius,float height,Color32 tint)
        {
            float end=centre.z+side*height;
            Axle(Mathf.Min(centre.z,end),Mathf.Max(centre.z,end),radius,6,tint,centre);
        }

        internal Mesh RiverStand()
        {
            wood.Clear();
            foreach (int side in Sides)
            {
                float z=side<0?-.58f:.75f;
                foreach(int leg in Sides)
                    Beam(new Vector3(leg*.49f,-.99f,z),new Vector3(0,.06f,z),Vector3.forward,.076f,.068f,.07f,Oak);
                Beam(new Vector3(-.41f,-.63f,z),new Vector3(.41f,-.63f,z),Vector3.forward,.078f,.078f,.053f,LightOak);
            }
            Axle(-.74f,.90f,.092f,10,Iron,Vector3.zero);
            return wood.Mesh("Riverside trestles");
        }

        internal Mesh SupportAndSpout()
        {
            wood.Clear();
            Beam(new Vector3(0,-.19f,.92f),new Vector3(0,-.012f,.92f),Vector3.right,.137f,.128f,.086f,Oak);
            Axle(.85f,.985f,.102f,10,Iron,new Vector3(0,-.008f,0));
            // The removable wooden nose fits inside the existing race and reaches over the crest.
            Vector3 back = OldLip+new Vector3(.12f,.0025f,0);
            Beam(back+Vector3.down*.040f,Lip+Vector3.down*.040f,Vector3.forward,.226f,.190f,.030f,LightOak);
            foreach(int side in Sides)
            {
                Vector3 from = back+new Vector3(0,.009f,side*.221f);
                Vector3 to = Lip+new Vector3(-.022f,.010f,side*.187f);
                Vector3 shoulder = to + new Vector3(.081f,.005f,side*.003f);
                Beam(from,shoulder,Vector3.up,.071f,.054f,.040f,Oak);
                Beam(shoulder,to,Vector3.up,.054f,.037f,.040f,Oak);
                Stud(Vector3.Lerp(to,from,.22f)+Vector3.forward*(side*.039f),side,.016f,.009f,Iron);
            }
            Vector3 batten=Vector3.Lerp(Lip,back,.22f)+Vector3.down*.071f;
            Beam(batten-Vector3.forward*.202f,batten+Vector3.forward*.202f,Vector3.right,.04f,.04f,.017f,EndGrain);
            return wood.Mesh("Mill headrace and bearing seat");
        }

        readonly struct WaterRow
        {
            internal readonly Vector3 centre, near, far;
            internal readonly float time, air, opacity;
            internal WaterRow(Vector3 point,float halfWidth,float travel,float aeration,float density)
            {
                centre=point; near=point-Vector3.forward*halfWidth; far=point+Vector3.forward*halfWidth;
                time=travel; air=aeration; opacity=density;
            }
        }

        // Water centres and apparent half widths in the original painting, from the stone spring to the wooden race.
        // The fourth value describes the white water at the two stone steps.
        static readonly Vector4[] Headrace = {
            new(409,23,2.5f,.04f), new(408,27,4,.12f), new(406,31.5f,4.4f,.44f),
            new(401.5f,36.4f,3.9f,.26f), new(393,39.4f,3.2f,.10f), new(382,43.4f,3.8f,.20f),
            new(376,46.4f,4.6f,.46f), new(371.5f,50,6.2f,.83f), new(367.5f,55.2f,6.6f,.91f),
            new(361.5f,61.5f,4.5f,.58f), new(356,65,3.2f,.34f), new(344,68.8f,3.6f,.18f),
            new(325.6f,75,3.8f,.13f), new(305.5f,81.8f,3.8f,.11f), new(285,88.6f,3.6f,.12f),
            new(264,95.5f,3.9f,.12f), new(253.5f,99.5f,4.1f,.13f), new(241.5f,103.7f,4.3f,.22f),
            new(235.25f,110,4.3f,.37f), new(223,118,6.4f,.13f)
        };

        internal Mesh FeedWater(out float feedTime)
        {
            wood.Clear();
            WaterRow previous=default;
            bool started=false;
            float travel=0;
            void Add(Vector3 point,float width,float air,float opacity,float speed)
            {
                if(started)travel+=Vector2.Distance(PlazaMillwheel.Paper(previous.centre),PlazaMillwheel.Paper(point))/speed;
                var row=new WaterRow(point,width,travel,air,opacity);
                if(started)wood.Ribbon(previous,row,Stream);
                previous=row;started=true;
            }
            float paperWidth=Mathf.Abs(PlazaMillwheel.Paper(Vector3.forward).x-PlazaMillwheel.Paper(Vector3.zero).x);
            void PaintedRow(Vector4 p)
            {
                Add(PlazaMillwheel.AtDepth(new Vector2(p.x,p.y),InletZ),p.z/paperWidth,p.w,
                    Mathf.InverseLerp(23,36,p.y),Mathf.Lerp(55,88,p.w));
            }
            // Round the bends inside the painted banks. Both the water edges and the travelling highlights follow these turns.
            Vector4 Inset(Vector4 corner,Vector4 neighbour)
            {
                float length=Vector2.Distance(new Vector2(corner.x,corner.y),new Vector2(neighbour.x,neighbour.y));
                return Vector4.Lerp(corner,neighbour,Mathf.Min(.26f,2.1f/length));
            }
            Vector2 nose=PlazaMillwheel.Paper(Lip);
            var outlet=new Vector4(nose.x,nose.y,.156f*paperWidth,.14f);
            PaintedRow(Headrace[0]);
            for(int n=1;n<Headrace.Length;n++)
            {
                Vector4 corner=Headrace[n], before=Inset(corner,Headrace[n-1]);
                Vector4 after=Inset(corner,n+1<Headrace.Length?Headrace[n+1]:outlet);
                PaintedRow(before);
                for(int j=1;j<=3;j++)
                {
                    float t=j/3f;
                    PaintedRow(Vector4.Lerp(Vector4.Lerp(before,corner,t),Vector4.Lerp(corner,after,t),t));
                }
            }
            for(int j=1;j<=8;j++)
            {
                float t=j/8f;
                Add(Vector3.Lerp(OldLip,Lip,t),Mathf.Lerp(.180f,.156f,t),.14f,.98f,58);
            }
            // Follow the jet below the rotating rim. Depth testing lets each passing paddle interrupt it at the actual contact.
            for(int j=1;j<=16;j++)
            {
                float t=j/12f,initial=(Lip.x-Catch.x)*.022f;
                float y=Lip.y-initial*t-(Lip.y-Catch.y-initial)*t*t;
                var point=new Vector3(Mathf.LerpUnclamped(Lip.x,Catch.x,t),y,InletZ);
                Add(point,Mathf.Lerp(.156f,.124f,t),Mathf.SmoothStep(.16f,.94f,t),
                    1-Mathf.InverseLerp(1.23f,1.34f,t),Mathf.Lerp(58,106,t));
            }
            feedTime=travel;
            return wood.Mesh("Continuous water from the stone spring into the wheel");
        }

        internal sealed class Water
        {
            const float Omega=2*Mathf.PI/PlazaMillwheel.TurnSeconds, Gravity=7.8f;
            const float SpillStart=143*Mathf.Deg2Rad, SpillEnd=190*Mathf.Deg2Rad;
            readonly Geometry surface=new();
            readonly Vector2[] section=new Vector2[6];
            readonly float feedTime;
            internal readonly Vector4[] Landings=new Vector4[3];
            internal readonly Mesh Mesh=new(){name="Water carried by the mill"};
            internal Water(float travel) { feedTime=travel; Mesh.MarkDynamic(); }

            internal void Fill(float turn)
            {
                surface.Clear();
                System.Array.Clear(Landings,0,Landings.Length);
                int landing=0;
                for(int i=0;i<PlazaMillwheel.Buckets;i++)
                {
                    float a=Mathf.Repeat(turn+i*Step,2*Mathf.PI);
                    if(a>1.45f && a<3.95f) Pocket(a);
                    if(a>SpillStart && a<SpillEnd+.28f)
                        Pour(a,feedTime+(SpillStart-CatchAngle)/Omega+i*.113f,ref landing);
                }
                float beat=Mathf.Repeat((turn-.105f-CatchAngle)/Step,1f);
                for(int k=0;k<4;k++)
                {
                    float t=Mathf.Repeat(beat+.23f*k,1);
                    var at=Catch+new Vector3(-(.055f+k*.021f)*t,.018f+(.22f+.036f*k)*t-.41f*t*t,(k-1.5f)*.048f);
                    Drop(at,.016f*Mathf.Sin(Mathf.PI*t),1.35f);
                }
                surface.Upload(Mesh);
                Mesh.bounds=new Bounds(Vector3.zero,Vector3.one*3.2f);
            }

            static float TimeToWater(float angle)
            {
                float down=Omega*Mathf.Cos(angle)-.05f;
                float height=Mathf.Max(0,1.01f*Mathf.Sin(angle)-PlazaMillwheel.WaterLevel);
                return (down+Mathf.Sqrt(down*down+2*Gravity*height))/Gravity;
            }

            void Pour(float angle,float startTime,ref int landing)
            {
                WaterRow previous=default;
                // Each slice left this particular lip earlier. Its departure position follows the turning bucket.
                for(int j=0;j<=12;j++)
                {
                    float u=j/12f,lip=angle+Step-.105f;
                    float flight=u*TimeToWater(lip);
                    for(int n=0;n<2;n++)flight=u*TimeToWater(lip-Omega*flight);
                    float emission=angle-Omega*flight;
                    lip=emission+Step-.105f;
                    float strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(SpillStart,SpillStart+.21f,emission))*
                        (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(SpillEnd-.27f,SpillEnd,emission)));
                    Vector3 at=Polar(lip,1.01f,InletZ);
                    at.x+=(-.29f-Omega*Mathf.Sin(lip))*flight;
                    at.y+=(Omega*Mathf.Cos(lip)-.05f)*flight-.5f*Gravity*flight*flight;
                    if(j==12)at.y=PlazaMillwheel.WaterLevel+.003f;
                    var row=new WaterRow(at,(.055f+.115f*strength)*Mathf.Lerp(1,.67f,u),
                        startTime+flight,Mathf.Lerp(.32f,.91f,u),strength);
                    if(j>0)surface.Ribbon(previous,row,Spill);
                    previous=row;
                    if(j==12 && strength>.0001f && landing<Landings.Length)
                    {
                        Vector2 p=PlazaMillwheel.Paper(at);
                        Landings[landing++]=new Vector4(p.x,p.y,strength,row.time);
                    }
                }
            }

            void Pocket(float a)
            {
                Vector2 XY(float angle,float radius)=>Polar(angle,radius,0);
                section[0]=XY(a+.17f,.717f);section[1]=XY(a+.048f,.85f);section[2]=XY(a-.105f,.986f);
                section[3]=XY(a+Step-.105f,.986f);section[4]=XY(a+Step+.048f,.85f);section[5]=XY(a+Step+.17f,.717f);
                float bottom=Mathf.Min(section[0].y,section[5].y);
                float sill=Mathf.Min(section[2].y,section[3].y);
                if(sill-bottom<.05f)return;
                float fill=.24f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.45f,1.85f,a));
                float y=bottom+Mathf.Min(sill-bottom-.001f,fill);
                float left=float.PositiveInfinity,right=float.NegativeInfinity;
                for(int j=0;j<section.Length;j++)
                {
                    Vector2 p=section[j],q=section[(j+1)%section.Length];
                    if((p.y<y)==(q.y<y))continue;
                    float x=Mathf.Lerp(p.x,q.x,(y-p.y)/(q.y-p.y));
                    left=Mathf.Min(x,left);right=Mathf.Max(x,right);
                }
                if(right-left<.04f)return;
                surface.Quad(new(left,y,-.281f),new(right,y,-.281f),new(right,y,.281f),new(left,y,.281f),
                    Vector3.up,Pool);
            }

            void Drop(Vector3 p,float r,float stretch)
            {
                Vector3 top=p+Vector3.up*r*stretch,bottom=p-Vector3.up*r*stretch;
                for(int j=0;j<4;j++)
                {
                    float a=j*Mathf.PI*.5f;
                    Vector3 v=new(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r),w=new(-v.z,0,v.x);
                    surface.Tri(top,p+v,p+w,v+w+Vector3.up*r,Foam);
                    surface.Tri(bottom,p+w,p+v,v+w-Vector3.up*r,Foam);
                }
            }
        }

        sealed class Geometry
        {
            readonly List<Vector3> positions=new(),normals=new();
            readonly List<Vector4> texcoords=new();
            float board;
            public void NextBoard() => board=Mathf.Repeat(board+.381966f,1);
            readonly List<Color32> colors=new();
            readonly List<int> indices=new();
            public void Clear(){positions.Clear();normals.Clear();texcoords.Clear();colors.Clear();indices.Clear();}
            void Vertex(Vector3 p,Vector3 n,Color32 c,float u,float v,bool edged=false)
            { positions.Add(p);normals.Add(n);colors.Add(c);texcoords.Add(new Vector4(u,v,board,edged?1:0)); }
            public void Ribbon(WaterRow a,WaterRow b,Color32 kind)
            {
                int index=positions.Count;
                void Corner(Vector3 point,WaterRow row,float across)
                {
                    positions.Add(point);normals.Add(Vector3.up);colors.Add(kind);
                    texcoords.Add(new Vector4(row.time,across,row.air,row.opacity));
                }
                Corner(a.near,a,0);Corner(b.near,b,0);Corner(b.far,b,1);Corner(a.far,a,1);
                indices.Add(index);indices.Add(index+1);indices.Add(index+2);
                indices.Add(index);indices.Add(index+2);indices.Add(index+3);
            }
            static Vector3 Normal(Vector3 a,Vector3 b,Vector3 c,Vector3 side)
            {
                Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
                return Vector3.Dot(normal,side)<0?-normal:normal;
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 c,Vector3 d,Vector3 side,Color32 color,
                float u0=0,float u1=1,float v0=0,float v1=1,bool edged=false)
            {
                int n=positions.Count; Vector3 normal=Normal(a,b,c,side);
                Vertex(a,normal,color,u0,v0,edged);Vertex(b,normal,color,u1,v0,edged);Vertex(c,normal,color,u1,v1,edged);Vertex(d,normal,color,u0,v1,edged);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);
            }
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 side,Color32 tint)
            {
                int n=positions.Count;Vector3 normal=Normal(a,b,c,side);
                Vertex(a,normal,tint,.5f,.5f);Vertex(b,normal,tint,0,0);Vertex(c,normal,tint,1,0);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
            }
            public Mesh Mesh(string label)
            {
                var mesh=new Mesh{name=label};Upload(mesh);mesh.RecalculateBounds();return mesh;
            }
            public void Upload(Mesh mesh)
            {
                mesh.Clear(false);mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetColors(colors);
                mesh.SetUVs(0,texcoords);mesh.SetTriangles(indices,0,false);
            }
        }
    }
}
