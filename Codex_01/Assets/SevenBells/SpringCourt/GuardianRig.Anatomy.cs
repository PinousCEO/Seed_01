using UnityEngine;
using static SevenBells.GuardianRig.Joint;

namespace SevenBells
{
    public sealed partial class GuardianRig
    {
        internal enum Joint { Head, Foot, Wing, Tail, Pincer, Mantle, Tendril }
        internal readonly struct Limb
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
        static readonly Limb[] vaultCat={
            L(Head,0,47,-14,0,76,-22,33),L(Tail,22,25,23,53,69,16,25),
            L(Foot,-16,22,-15,-16,6,-25,12),L(Foot,16,22,-15,16,6,-25,12)
        };
        static readonly Limb[][] workshopGuardians={
            new[]{L(Head,0,31,-19,0,42,-45,23),L(Tail,0,19,25,7,13,65,18),L(Foot,-17,16,-13,-25,6,-28,12),L(Foot,17,16,-13,25,6,-28,12)},
            new[]{L(Head,0,37,-18,0,68,-39,38),L(Foot,-18,25,-14,-20,5,-20,11),L(Foot,18,25,-14,20,5,-20,11)},
            new[]{L(Head,0,23,-22,0,25,-47,22),L(Tail,0,18,19,22,28,65,17),L(Foot,-18,15,-12,-32,7,-24,12),L(Foot,18,15,-12,32,7,-24,12)},
            new[]{L(Head,0,20,-21,0,25,-47,16),L(Mantle,0,25,3,0,48,7,31),L(Foot,-19,13,-12,-33,6,-21,12),L(Foot,19,13,-12,33,6,-21,12)},
            new[]{L(Wing,-16,40,0,-65,47,12,26),L(Wing,16,40,0,65,47,12,26),L(Head,0,45,-12,0,74,-44,25)}
        };
        static readonly Limb[][] finals={
            new[]{L(Pincer,-15,20,-18,-33,25,-64,18),L(Pincer,15,20,-18,33,25,-64,18),L(Tail,0,18,19,0,11,69,19)},
            new[]{L(Head,0,21,-25,0,22,-61,31),L(Foot,-16,19,-20,-43,6,-31,15),L(Foot,16,19,-20,43,6,-31,15),L(Tail,4,14,38,42,23,49,20)},
            new[]{L(Foot,-10,45,-6,-59,33,-31,35),L(Foot,10,45,-6,59,33,-31,35),L(Foot,-9,45,5,-61,32,30,28),L(Foot,9,45,5,61,32,30,28),L(Mantle,0,53,13,0,86,32,21)},
            new[]{L(Head,0,31,-34,0,33,-87,26),L(Wing,-15,32,-9,-46,30,9,22),L(Wing,15,32,-9,46,30,9,22),L(Tail,0,34,30,0,46,62,21)},
            new[]{L(Head,0,47,-31,0,32,-64,36),L(Foot,-24,53,-19,-34,9,-47,15),L(Foot,24,53,-19,34,9,-47,15),L(Mantle,0,69,-9,0,102,11,30),L(Foot,-21,41,25,-27,9,34,15),L(Foot,21,41,25,27,9,34,15)},
            new[]{L(Head,0,25,-39,0,32,-72,22),L(Foot,-24,19,-15,-39,9,-26,15),L(Foot,24,19,-15,39,9,-26,15),L(Mantle,0,33,9,0,80,9,51)},
            new[]{L(Head,0,43,-30,0,35,-64,33),L(Foot,-22,48,-14,-28,8,-28,14),L(Foot,22,48,-14,28,8,-28,14),L(Foot,18,41,31,24,9,36,15),L(Foot,-18,41,31,-24,9,36,15)},
            new[]{L(Wing,-2,61,0,-38,87,3,34),L(Wing,2,61,0,38,87,3,34),L(Tendril,-11,51,-17,-28,11,-31,15),L(Tendril,11,51,17,42,10,32,15)},
            new[]{L(Head,0,79,-4,0,105,-9,30),L(Pincer,-23,73,-2,-42,51,-12,16),L(Pincer,23,74,-3,48,100,-15,17),L(Foot,-20,30,5,-21,9,-7,14),L(Foot,20,30,5,21,9,-7,14)},
            new[]{L(Wing,-18,35,0,-87,43,8,32),L(Wing,18,35,0,87,62,8,35),L(Tail,0,35,31,-19,57,75,18),L(Tendril,0,45,-16,4,62,-47,15)},
            new[]{L(Tendril,-17,31,0,-42,67,10,25),L(Tendril,17,31,0,42,67,-1,25),L(Tendril,-9,31,-12,-24,13,-39,16),L(Tendril,9,31,-12,24,13,-39,16),L(Head,0,45,3,0,76,4,23)},
            new[]{L(Mantle,-4,35,16,-65,100,24,48),L(Mantle,4,35,16,65,100,24,48),L(Head,0,57,-14,0,83,-25,14)},
            new[]{L(Pincer,-17,24,-17,-41,30,-48,27),L(Pincer,17,24,-17,41,30,-48,27),L(Tail,0,27,30,-16,76,34,25),L(Head,0,25,-18,0,23,-37,15)},
            new[]{L(Head,0,62,-30,0,55,-65,46),L(Foot,-22,59,-22,-26,10,-30,15),L(Foot,22,59,-22,26,10,-30,15),L(Foot,16,46,43,25,8,49,13),L(Foot,-16,46,43,-25,8,49,13)},
            new[]{L(Head,0,60,-26,0,56,-61,27),L(Foot,-13,50,-19,-22,16,-62,13),L(Foot,13,50,-19,22,16,-54,13),L(Mantle,0,72,-20,0,100,13,38)},
            new[]{L(Wing,-10,46,-9,-77,78,5,40),L(Wing,10,46,-9,77,78,5,40),L(Head,0,48,-32,0,58,-65,17),L(Tail,0,38,27,0,34,65,21)},
            new[]{L(Head,0,45,-29,0,43,-72,40),L(Wing,-24,39,-9,-66,15,27,21),L(Wing,24,39,-9,66,15,27,21),L(Tail,0,28,47,0,27,74,45)},
            new[]{L(Head,-24,18,-1,-22,12,-26,20),L(Tail,32,57,3,20,17,-3,23),L(Mantle,-22,72,2,6,88,6,25)},
            new[]{L(Pincer,-6,69,-3,-31,82,-30,22),L(Pincer,6,69,-3,35,92,-31,22),L(Head,0,81,-6,0,102,-14,18),L(Foot,12,36,8,40,14,23,20)},
            new[]{L(Head,-17,90,0,0,98,-28,25),L(Tail,16,17,-8,-33,9,-6,18),L(Mantle,0,98,-9,-5,126,9,32)}
        };
        // Small creatures use local, unposed bounds, measured from the sole.
        // Negative z faces the gate. Keep paired limbs in the same order.
        static readonly Limb[] walker={
            L(Head,0,50,-12,0,69,-38,34),L(Tail,0,36,19,4,49,48,16),
            L(Foot,-17,31,-15,-26,7,-24,18),L(Foot,17,31,-15,26,7,-24,18),
            L(Foot,-17,31,15,-26,7,24,18),L(Foot,17,31,15,26,7,24,18)};
        static readonly Limb[] swimmer={
            L(Head,0,48,-14,0,55,-36,30),L(Wing,-13,42,0,-45,43,5,23),L(Wing,13,42,0,45,43,5,23),L(Tail,0,43,19,0,44,46,28)};
        static readonly Limb[] avian={
            L(Head,0,55,-14,0,68,-36,30),L(Wing,-10,57,-1,-46,72,10,27),L(Wing,10,57,-1,46,72,10,27),L(Tail,0,45,20,0,40,45,18)};
        static readonly Limb[] crawler={
            L(Head,0,34,-18,0,35,-38,25),L(Mantle,0,41,6,0,74,8,34),
            L(Tendril,-9,34,-26,-17,67,-37,11),L(Tendril,9,34,-26,17,67,-37,11)};
        static readonly Limb[] drifter={
            L(Mantle,0,51,0,0,78,0,37),L(Tendril,-14,38,-3,-32,7,-23,21),L(Tendril,14,38,-3,32,7,-23,21),
            L(Tendril,-12,38,8,-28,9,26,22),L(Tendril,12,38,8,28,9,26,22)};
        static readonly Limb[] crab={
            L(Head,0,43,-11,0,60,-24,25),L(Pincer,-17,37,-15,-40,39,-34,19),L(Pincer,17,37,-15,40,39,-34,19),
            L(Foot,-18,26,2,-41,6,22,19),L(Foot,18,26,2,41,6,22,19)};
        static Limb[] Parts(int id,int props)
        {
            int kind=id%5;
            if(props==Battlefield3D.VaultProps)return kind==3?vaultCat:kind==1?avian:walker;
            if(WorkshopDungeon.For(props)!=null){
                if(kind==3)return workshopGuardians[props-WorkshopDungeon.Lockyard];
                if(kind==1)return props switch{WorkshopDungeon.Lockyard=>crab,WorkshopDungeon.Ferry=>swimmer,_=>avian};
                return walker;
            }
            if(kind==3)return finals[id/5];
            switch(id){
                case 1:case 4:case 11:case 14:case 24:case 46:case 49:case 54:case 81:case 84:return swimmer;
                case 6:case 7:case 16:case 21:case 26:case 31:case 36:case 41:case 51:case 56:case 61:case 66:case 67:case 72:case 76:case 86:case 91:case 96:return avian;
                case 0:case 12:case 15:case 22:case 35:case 40:case 52:case 89:return crawler;
                case 2:case 10:case 17:case 27:case 42:case 62:case 82:case 97:return drifter;
                case 5:case 25:case 32:case 44:case 47:case 50:case 80:case 92:case 99:return crab;
                default:return walker;
            }
        }
    }
}
