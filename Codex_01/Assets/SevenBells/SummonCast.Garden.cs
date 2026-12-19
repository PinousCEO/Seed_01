using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    internal sealed partial class SummonCast
    {
        static readonly V egg=new(557,965);
        internal V StandPoint(V p)=>Project(egg+(p-new V(768,429))*.50f);
        static readonly V[] fracture={
            new(607,863),new(654,844),new(696,878),new(728,846),new(773,879),
            new(810,844),new(845,878),new(909,858)};
        float beeTilt,birdTilt,hop,crack,wobble;
        V eggRoot;
        internal float BirdJump=>hop;
        void GardenPose()
        {
            float wait=Sin(clock*3.59f),rock=Step(.03f,.43f)-Step(.52f,.8f);
            float wake=Step(.49f,1.15f);
            Jump=Sin(PI*Step(.83f,1.75f));
            hop=Sin(PI*Step(1.06f,1.84f));
            beeTilt=1.28f*wait+2.8f*rock-6*Jump;
            birdTilt=-1.33f*Cos(clock*3.24f)-3*rock+5*hop;
            wobble=(1.8f+9*Step(0,.38f)+8*wake)*Sin(clock*4+Max(0,t)*15)*(1-Step(1,1.24f));
            crack=Step(1.05f,1.52f);
            eggRoot=egg+new V(0,-pull*16-13*Sin(PI*wake));
            Source=Project(eggRoot+Rotate(new V(0,-73),wobble));
            Focus=Source+V.up*Units(158*crack);
            Tip=Project(eggRoot+Rotate(new V(0,-120),wobble));
        }

        // Both parts share the same jagged edge until the moment of hatching.
        void Shell(bool top)
        {
            float opacity=1-Step(top?1.31f:1.24f,1.51f);
            if(opacity<=0)return;
            V pos=eggRoot+(top?new V(30,-128):new V(-26,20))*crack;
            float angle=wobble+(top?40:-22)*crack;
            Color32 alpha=new Color(1,1,1,opacity);
            void Point(V p)=>Vertex(pos+Rotate((p-new V(760,1016))*.585f,angle),p,alpha);
            int start=mesh.currentVertCount;
            foreach(var p in fracture)
            {
                Point(p);Point(new V(p.x,top?694:1024));
                int i=mesh.currentVertCount;
                if(i==start+2)continue;
                mesh.AddTriangle(i-4,i-3,i-2);
                mesh.AddTriangle(i-3,i-1,i-2);
            }
        }
        void Garden()
        {
            V beeBase=new V(338,1014)+new V(-17,-89)*Jump;
            V feet=new V(776,1014)+new V(17,-74)*hop;
            Draw(91,5,717,688,new V(413,670),beeBase,beeTilt,.595f);
            Draw(849,82,1467,688,new V(1091,670),feet,birdTilt,.595f);
            Shell(false);
            Shell(true);
        }
    }
}
