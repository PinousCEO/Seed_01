using UnityEngine;
using static SevenBells.GuardianRig.Joint;

namespace SevenBells
{
    public sealed partial class GuardianRig
    {
        internal enum Joint { Head, Foot, Wing, Tail, Pincer, Mantle, Tendril }
        readonly struct Limb
        {
            public readonly Joint type;
            public readonly Vector3 pivot,tip;
            public readonly float radius,side;
            public Limb(Joint type,Vector3 pivot,Vector3 tip,float radius)
            {
                this.type=type; this.pivot=pivot; this.tip=tip; this.radius=radius;
                side=tip.x<0?-1:1;
            }
        }
        // Joint centres and tips are in centimetres in MonsterSculptor's modelling space.
        // FitToCell and any whole-animal pose are applied to the bones and skin together.
        static Limb L(Joint type,int x,int y,int z,int tx,int ty,int tz,int radius)
            =>new(type,new Vector3(x,y,z)*.01f,new Vector3(tx,ty,tz)*.01f,radius*.01f);
        static readonly Limb[] vaultStag={
            L(Pincer,-10,28,-40,-32,63,-85,25),L(Pincer,10,28,-40,32,63,-85,25),
            L(Foot,-25,25,-20,-50,3,-30,13),L(Foot,25,25,-20,50,3,-30,13),
            L(Foot,-25,25,20,-50,3,11,13),L(Foot,25,25,20,50,3,11,13)
        };
        static readonly Limb[][] finals={
            new[]{L(Pincer,-15,20,-18,-33,25,-64,18),L(Pincer,15,20,-18,33,25,-64,18),L(Tail,0,18,19,0,11,69,19)},
            new[]{L(Head,0,21,-25,0,22,-61,31),L(Foot,-16,19,-20,-43,6,-31,15),L(Foot,16,19,-20,43,6,-31,15),L(Tail,4,14,38,42,23,49,20)},
            new[]{L(Foot,-10,45,-6,-59,33,-31,35),L(Foot,10,45,-6,59,33,-31,35),L(Foot,-9,45,5,-61,32,30,28),L(Foot,9,45,5,61,32,30,28),L(Mantle,0,53,13,0,86,32,21)},
            new[]{L(Head,0,31,-34,0,33,-87,26),L(Wing,-15,32,-9,-46,30,9,22),L(Wing,15,32,-9,46,30,9,22),L(Tail,0,34,30,0,46,62,21)},
            new[]{L(Head,0,47,-31,0,32,-64,36),L(Foot,-24,53,-19,-34,9,-47,15),L(Foot,24,53,-19,34,9,-47,15),L(Mantle,0,69,-9,0,102,11,30)},
            new[]{L(Head,0,25,-39,0,32,-72,22),L(Foot,-24,19,-15,-39,9,-26,15),L(Foot,24,19,-15,39,9,-26,15),L(Mantle,0,33,9,0,80,9,51)},
            new[]{L(Head,0,43,-30,0,35,-64,33),L(Foot,-22,48,-14,-28,8,-28,14),L(Foot,22,48,-14,28,8,-28,14),L(Foot,18,41,31,24,9,36,15)},
            new[]{L(Wing,-2,61,0,-38,87,3,34),L(Wing,2,61,0,38,87,3,34),L(Tendril,-11,51,-17,-28,11,-31,15),L(Tendril,11,51,17,42,10,32,15)},
            new[]{L(Head,0,79,-4,0,105,-9,30),L(Pincer,-23,73,-2,-42,51,-12,16),L(Pincer,23,74,-3,48,100,-15,17),L(Foot,-20,30,5,-21,9,-7,14)},
            new[]{L(Wing,-18,35,0,-87,43,8,32),L(Wing,18,35,0,87,62,8,35),L(Tail,0,35,31,-19,57,75,18),L(Tendril,0,45,-16,4,62,-47,15)},
            new[]{L(Tendril,-17,31,0,-42,67,10,25),L(Tendril,17,31,0,42,67,-1,25),L(Tendril,-9,31,-12,-24,13,-39,16),L(Tendril,9,31,-12,24,13,-39,16),L(Head,0,45,3,0,76,4,23)},
            new[]{L(Mantle,-4,35,16,-65,100,24,48),L(Mantle,4,35,16,65,100,24,48),L(Head,0,57,-14,0,83,-25,14)},
            new[]{L(Pincer,-17,24,-17,-41,30,-48,27),L(Pincer,17,24,-17,41,30,-48,27),L(Tail,0,27,30,-16,76,34,25),L(Head,0,25,-18,0,23,-37,15)},
            new[]{L(Head,0,62,-30,0,55,-65,46),L(Foot,-22,59,-22,-26,10,-30,15),L(Foot,22,59,-22,26,10,-30,15),L(Foot,16,46,43,25,8,49,13)},
            new[]{L(Head,0,60,-26,0,56,-61,27),L(Foot,-13,50,-19,-22,16,-62,13),L(Foot,13,50,-19,22,16,-54,13),L(Mantle,0,72,-20,0,100,13,38)},
            new[]{L(Wing,-10,46,-9,-77,78,5,40),L(Wing,10,46,-9,77,78,5,40),L(Head,0,48,-32,0,58,-65,17),L(Tail,0,38,27,0,34,65,21)},
            new[]{L(Head,0,45,-29,0,43,-72,40),L(Wing,-24,39,-9,-66,15,27,21),L(Wing,24,39,-9,66,15,27,21),L(Tail,0,28,47,0,27,74,45)},
            new[]{L(Head,-24,18,-1,-22,12,-26,20),L(Tail,32,57,3,20,17,-3,23),L(Mantle,-22,72,2,6,88,6,25)},
            new[]{L(Pincer,-6,69,-3,-31,82,-30,22),L(Pincer,6,69,-3,35,92,-31,22),L(Head,0,81,-6,0,102,-14,18),L(Foot,12,36,8,40,14,23,20)},
            new[]{L(Head,-17,90,0,0,98,-28,25),L(Tail,16,17,-8,-33,9,-6,18),L(Mantle,0,98,-9,-5,126,9,32)}
        };
        // The intermediate bosses reuse regular monsters. Their landmarks use the mesh's
        // plan-view bounds (0..1), so feet and fins follow the individual body lengths.
        static Limb Plan(Joint type,int x,int z,int tx,int tz,int radius)
            =>new(type,new Vector3(x-50,0,z)*.01f,new Vector3(tx-50,0,tz)*.01f,radius*.01f);
        static readonly Limb[] walker={Plan(Head,50,56,50,90,23),Plan(Foot,37,54,20,72,13),Plan(Foot,63,54,80,72,13),Plan(Foot,42,39,22,26,12),Plan(Foot,58,39,78,26,12)};
        static readonly Limb[] swimmer={Plan(Head,50,58,50,87,23),Plan(Wing,37,48,14,57,18),Plan(Wing,63,48,86,57,18),Plan(Tail,50,38,50,10,18)};
        static readonly Limb[] snail={Plan(Head,50,57,50,85,24),Plan(Tendril,36,69,17,85,14),Plan(Tendril,64,69,83,85,14)};
        static Limb[] Parts(int species)
        {
            if(species%5==3)return finals[species/5];
            switch(species){
                case 4: case 14: case 24: case 49: case 54: case 84:return swimmer;
                case 89:return snail;
                default:return walker;
            }
        }
    }
}
