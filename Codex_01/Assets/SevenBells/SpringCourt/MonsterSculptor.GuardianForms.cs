using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            // A closed enamel or metal plate: one broad face, a narrow bevel, and a dark return.
            // The supplied rim runs around a visible face in either winding.
            void Plate(Vector3 crest,Vector3 outward,int face,int bevel,int underside,params Vector3[] rim)
            {
                var dir=outward.normalized;
                float bevelDepth=outward.magnitude;
                for(int i=0;i<rim.Length;i++)
                {
                    var a=rim[i];var b=rim[(i+1)%rim.Length];
                    if(Vector3.Dot(Vector3.Cross(a-crest,b-crest),dir)<0){var tmp=a;a=b;b=tmp;}
                    var innerA=Vector3.Lerp(a,crest,.12f)+outward*.24f;
                    var innerB=Vector3.Lerp(b,crest,.12f)+outward*.24f;
                    Flat(crest,innerA,innerB,H(face));
                    Flat(innerA,a,b,H(bevel));Flat(innerA,b,innerB,H(bevel));
                    var backA=a-outward;var backB=b-outward;
                    Flat(a,backA,backB,H(underside));Flat(a,backB,b,H(underside));
                    Flat(crest-dir*(2*bevelDepth),backB,backA,H(underside));
                }
            }

            // Airfoil sections form an uninterrupted membrane; the trailing outline can scallop
            // independently of the wing spar. Mirrored wings share the same upper surface.
            void Sail(Vector3[] leading,Vector3[] trailing,float camber,int top,int lower,int piping)
            {
                for(int i=1;i<leading.Length;i++)
                {
                    var a=leading[i-1];var b=leading[i];var c=trailing[i];var d=trailing[i-1];
                    var middle=(a+b+c+d)*.25f+Vector3.up*camber;
                    Plate(middle,Vector3.up*Mathf.Max(.012f,camber*.52f),top,piping,lower,a,b,c,d);
                }
            }

            // The mesh and the volumes used for its contact shadows must follow the same pose.
            Matrix4x4 studioPose=Matrix4x4.identity;
            void TurnSculpt(int firstVertex,int firstMass,Vector3 pivot,Quaternion rotation)
            {
                if(firstVertex==0)
                    studioPose=Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(rotation)*Matrix4x4.Translate(-pivot)*studioPose;
                for(int k=firstVertex;k<mesh.v.Count;k++){
                    mesh.v[k]=pivot+rotation*(mesh.v[k]-pivot);
                    mesh.n[k]=rotation*mesh.n[k];
                }
                for(int k=firstMass;k<occluders.Count;k++){
                    var mass=occluders[k];mass.centre=pivot+rotation*(mass.centre-pivot);
                    mass.worldToLocal*=Quaternion.Inverse(rotation);occluders[k]=mass;
                }
            }

            void Hoof(Vector3 knee,Vector3 ankle,Vector3 toe,float width,int coat,int boot)
            {
                Curl(coat,Knot(knee.x,knee.y,knee.z,width*1.30f),
                    Knot(ankle.x,ankle.y,ankle.z,width*.73f),Knot(toe.x,toe.y+.04f,toe.z,width*.66f));
                Block(toe,V(width,.064f,width*1.15f),boot);
            }

            void JewelEye(Vector3 p,float radius,int iris)
            {
                Oval(p.x,p.y,p.z,radius,radius*.90f,radius*.58f,iris);
                Oval(p.x-radius*.26f,p.y+radius*.30f,p.z-radius*.48f,radius*.18f,radius*.15f,radius*.12f,0xFFF4C5);
            }
        }
    }
}
