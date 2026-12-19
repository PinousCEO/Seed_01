using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        internal static Mesh WorkshopCreature(WorkshopDungeon route,int kind)
        {
            var animal=new WorkshopAnimal();
            switch(route.Mode)
            {
                case WorkshopDungeon.Lockyard:
                    if(kind==1)animal.Hermit();else animal.Mason(kind==3);
                    break;
                case WorkshopDungeon.Glasshouse:
                    if(kind==1)animal.Tit();else animal.SnowGrazer(kind==3);
                    break;
                case WorkshopDungeon.Lampworks:
                    if(kind==1)animal.Firefly();else animal.Salamander(kind==3);
                    break;
                case WorkshopDungeon.Garden:
                    if(kind==1)animal.Strider();else animal.Pond(kind==3);
                    break;
                case WorkshopDungeon.Ferry:
                    if(kind==1)animal.KiteRay();else animal.Seabird(kind==3);
                    break;
            }
            return Finish(animal.b,route.Species(kind));
        }

        sealed class WorkshopAnimal
        {
            internal readonly B b=new();
            static readonly Color Ink=H(0x38404c), Oak=H(0x865634), Clay=H(0xb7784f),
                Honey=H(0xf4b958), Cream=H(0xffe3af), Blush=H(0xd88975), Ice=H(0x99d8ea),
                Snow=H(0xe8f4f1), Moss=H(0x799646), Fern=H(0x408168), Lagoon=H(0x418f9c),
                Glass=H(0x69c7b7), Ember=H(0xed7f44), Plum=H(0x6f4560), Sail=H(0xd45c43);
            static Vector3 P(float x,float y,float z)=>new(x,y,z);
            static Color Underside(Color c)=>Color.Lerp(c,Ink,.33f);
            void Oval(float x,float y,float z,float w,float h,float d,Color c,float yaw=0,float roll=0)
                =>Ellipsoid(b,P(x,y,z),P(w,h,d),c,Underside(c),Quaternion.Euler(0,yaw,roll));
            void Rod(Vector3 root,Vector3 bend,Vector3 tip,float thick,float end,Color c)
                =>Tube(b,new[]{root,bend,tip},new[]{thick,thick*.72f,end},c);
            void Round(float x,float y,float z,float r,float height,Color color)
                =>Cylinder(b,P(x,y,z),Vector3.up,r,height,Underside(color),color);
            void Eyes(float x,float y,float z,float r)
            {
                foreach(int s in new[]{-1,1})Eye(b,P(s*x,y,z),r,P(s*.10f,.65f,-.85f));
            }
            void Paws(float spread,float front,float rear,Color color)
            {
                foreach(int s in new[]{-1,1})
                foreach(float z in new[]{front,rear})Oval(s*spread,.093f,z,.092f,.08f,.138f,color,s*13);
            }
            void Blossom(float x,float y,float z,float r,Color petals)
            {
                for(int i=0;i<5;i++){
                    float a=i*Mathf.PI*2/5;
                    Oval(x+Mathf.Cos(a)*r*.55f,y,z+Mathf.Sin(a)*r*.55f,r*.53f,.035f,r*.42f,petals,-a*Mathf.Rad2Deg);
                }
                Oval(x,y+.032f,z,r*.34f,.028f,r*.34f,Honey);
            }
            // A folded feather, leaf or piece of sailcloth, seen from the puzzle camera.
            void Blade(Vector3 from,Vector3 to,float halfWidth,float fold,Color fabric,Color underside)
            {
                Vector3 span=to-from;
                var cross=Vector3.Cross(Vector3.up,span).normalized*halfWidth;
                var mid=from+span*.48f;
                var spine=mid+Vector3.up*fold;
                var edge=new[]{from,mid+cross,to,mid-cross};
                for(int i=0;i<4;i++)
                {
                    Vector3 a=edge[i],c=edge[(i+1)%4];
                    Triangle(spine,c,a,i%2==0?fabric:Color.Lerp(fabric,Cream,.18f));
                    Triangle(mid-Vector3.up*.024f,a,c,underside);
                }
            }
            void Triangle(Vector3 a,Vector3 c,Vector3 d,Color col)
            {
                int n=b.v.Count;Vector3 normal=Vector3.Cross(c-a,d-a).normalized;
                b.v.Add(a);b.v.Add(c);b.v.Add(d);
                for(int i=0;i<3;i++){b.n.Add(normal);b.c.Add(col);b.t.Add(n+i);}
            }
            internal void Mason(bool beaver)
            {
                var coat=beaver?Clay:Oak;
                if(beaver){
                    Blade(P(0,.16f,.27f),P(.11f,.19f,.77f),.18f,.082f,Oak,Ink);
                    for(int i=0;i<3;i++)Rod(P(-.08f,.215f,.40f+i*.10f),P(.04f,.246f,.43f+i*.10f),P(.14f,.215f,.45f+i*.10f),.014f,.009f,Clay);
                }
                Oval(0,.27f,.045f,.30f,.255f,.37f,coat);
                Paws(.22f,-.21f,.22f,Oak);
                Oval(0,.34f,-.27f,.255f,.21f,.22f,coat);
                foreach(int s in new[]{-1,1}){
                    Oval(s*.18f,.49f,-.19f,.077f,.088f,.059f,Oak);
                    Oval(s*.112f,.288f,-.448f,.103f,.076f,.057f,Cream);
                    if(beaver)Oval(s*.038f,.225f,-.483f,.035f,.079f,.024f,Snow);
                    else for(int i=0;i<3;i++)Oval(s*(.25f+i*.044f),.09f,-.35f,.026f,.039f,.093f,Cream);
                }
                Eyes(.125f,.407f,-.429f,.059f);
                Oval(0,.334f,-.485f,.067f,.043f,.043f,beaver?Ink:Blush);
                if(beaver){
                    // Lockkeeper's work apron and a timber gate strapped across its back.
                    for(int s=-1;s<=1;s+=2)Rod(P(s*.21f,.36f,-.05f),P(s*.14f,.51f,.08f),P(s*.22f,.36f,.24f),.043f,.040f,Honey);
                    for(int j=0;j<3;j++)Rod(P(-.30f,.48f+j*.092f,.19f),P(0,.49f+j*.092f,.19f),P(.30f,.48f+j*.092f,.19f),.06f,.06f,Oak);
                    foreach(int s in new[]{-1,1})Rod(P(s*.24f,.43f,.15f),P(s*.24f,.58f,.15f),P(s*.24f,.76f,.15f),.052f,.045f,Cream);
                }else{
                    Oval(0,.50f,-.25f,.243f,.08f,.20f,Honey);
                    Oval(0,.55f,-.24f,.16f,.093f,.14f,Clay);
                    Oval(0,.555f,-.377f,.066f,.061f,.027f,Cream);
                }
            }
            internal void Hermit()
            {
                Oval(0,.19f,-.12f,.25f,.15f,.26f,Ember);
                for(int s=-1;s<=1;s+=2){
                    for(int j=0;j<3;j++)Rod(P(s*.15f,.18f,j*.12f-.09f),P(s*.35f,.20f,j*.15f-.06f),P(s*.43f,.023f,j*.17f-.11f),.038f,.012f,Clay);
                    Oval(s*.28f,.23f,-.36f,.13f,.113f,.15f,Ember,s*24);
                    Rod(P(s*.27f,.23f,-.42f),P(s*.23f,.31f,-.49f),P(s*.21f,.32f,-.55f),.053f,.012f,Cream);
                }
                for(int j=0;j<3;j++)Oval(0,.29f+j*.104f,.115f,.29f-j*.052f,.118f,.28f-j*.048f,j%2==0?H(0xb29e77):H(0x897e70),j*33);
                Eyes(.105f,.33f,-.295f,.067f);
            }
            internal void SnowGrazer(bool deer)
            {
                var coat=deer?H(0x91a1b0):Snow;
                Oval(0,deer?.34f:.24f,.075f,.243f,deer?.23f:.208f,.32f,coat);
                foreach(int s in new[]{-1,1}){
                    foreach(float z in new[]{-.14f,.24f})
                    {
                        Rod(P(s*.15f,.30f,z),P(s*.19f,.17f,z+.04f),P(s*.19f,.053f,z-.035f),.058f,.042f,coat);
                        Oval(s*.19f,.054f,z-.045f,.055f,.043f,deer?.076f:.125f,deer?Ink:Ice);
                    }
                    Oval(s*.07f,.31f,.37f,.080f,.11f,.09f,Snow);
                }
                float y=deer?.50f:.34f;
                Oval(0,y,-.26f,.183f,.17f,.18f,Snow);
                Eyes(.117f,y+.05f,-.375f,.048f);
                Oval(0,y-.025f,-.429f,.049f,.037f,.031f,Plum);
                foreach(int s in new[]{-1,1}){
                    Oval(s*.11f,y+(deer?.105f:.215f),-.19f,.073f,deer?.13f:.215f,.059f,coat,0,-s*(deer?56:18));
                    if(!deer)Oval(s*.122f,y+.232f,-.24f,.033f,.137f,.019f,Blush,0,-s*18);
                    else{
                        Rod(P(s*.09f,.60f,-.20f),P(s*.19f,.84f,-.12f),P(s*.38f,.94f,.03f),.050f,.015f,Ice);
                        Rod(P(s*.18f,.80f,-.135f),P(s*.16f,.91f,-.19f),P(s*.19f,1.02f,-.225f),.032f,.009f,Cream);
                        Oval(s*.346f,.84f,.015f,.063f,.082f,.057f,Honey);
                    }
                }
                Blossom(0,deer?.586f:.446f,.12f,deer?.125f:.086f,Snow);
            }
            internal void Tit()
            {
                Oval(0,.24f,.03f,.189f,.19f,.27f,Ice);
                Oval(0,.33f,-.185f,.16f,.154f,.154f,Ink);
                Oval(0,.296f,-.28f,.144f,.089f,.082f,Snow);
                Eyes(.095f,.385f,-.287f,.041f);
                Blade(P(0,.318f,-.28f),P(0,.291f,-.44f),.051f,.033f,Honey,Oak);
                for(int s=-1;s<=1;s+=2){
                    Blade(P(s*.12f,.32f,-.12f),P(s*.38f,.24f,.28f),.103f,.067f,Lagoon,Ink);
                    for(int k=0;k<2;k++)Blade(P(s*.18f,.34f,.00f+k*.07f),P(s*(.31f+k*.035f),.28f,.16f+k*.09f),.044f,.018f,Snow,Ice);
                    Oval(s*.075f,.07f,-.075f,.059f,.035f,.100f,Oak);
                }
                Blade(P(0,.22f,.18f),P(0,.33f,.45f),.075f,.029f,Ink,Lagoon);
            }
            internal void Salamander(bool kiln)
            {
                Color coat=kiln?Ember:Glass;
                Oval(0,.20f,.005f,.24f,.167f,.31f,coat);
                Oval(0,.22f,-.275f,.232f,.153f,.192f,coat);
                Oval(0,.145f,-.33f,.192f,.066f,.155f,Cream);
                Eyes(.154f,.306f,-.36f,.055f);
                Rod(P(0,.19f,.22f),P(.20f,.17f,.40f),P(.34f,.29f,.51f),.13f,.023f,coat);
                Oval(.34f,.30f,.50f,.076f,.09f,.075f,kiln?Honey:Ice);
                for(int s=-1;s<=1;s+=2)
                foreach(float z in new[]{-.17f,.19f})
                {
                    Rod(P(s*.155f,.18f,z),P(s*.29f,.14f,z+.05f),P(s*.36f,.059f,z-.038f),.055f,.033f,coat);
                    Oval(s*.36f,.051f,z-.055f,.078f,.036f,.068f,Honey);
                }
                if(kiln){
                    Oval(0,.365f,.095f,.248f,.222f,.25f,Clay);
                    Round(0,.54f,.12f,.123f,.19f,Oak);Round(0,.638f,.12f,.15f,.057f,Clay);
                    Round(0,.673f,.12f,.104f,.015f,Honey);
                    Oval(0,.38f,-.105f,.133f,.108f,.047f,Ink);
                    Oval(0,.368f,-.141f,.082f,.071f,.025f,Honey);
                    for(int s=-1;s<=1;s+=2)Oval(s*.21f,.405f,.06f,.052f,.073f,.067f,Ember);
                }else for(int i=0;i<4;i++)Oval(0,.365f-i*.018f,i*.09f-.10f,.055f,.082f-i*.010f,.058f,i%2==0?Ice:Honey);
            }
            internal void Firefly()
            {
                Oval(0,.27f,.06f,.14f,.115f,.26f,Ink);
                Oval(0,.28f,.232f,.138f,.118f,.173f,Honey);
                for(int s=-1;s<=1;s+=2){
                    Blade(P(s*.055f,.35f,-.05f),P(s*.48f,.44f,.18f),.125f,.037f,Glass,Lagoon);
                    Blade(P(s*.07f,.32f,.075f),P(s*.33f,.31f,.34f),.088f,.025f,Ice,Glass);
                    Rod(P(s*.07f,.35f,-.21f),P(s*.135f,.48f,-.27f),P(s*.18f,.49f,-.34f),.022f,.016f,Ink);
                    Oval(s*.18f,.49f,-.34f,.035f,.04f,.035f,Honey);
                }
                Oval(0,.305f,-.17f,.14f,.12f,.145f,Lagoon);
                Eyes(.085f,.342f,-.27f,.056f);
            }
            internal void Pond(bool turtle)
            {
                Color coat=turtle?Fern:Moss;
                Paws(turtle?.26f:.24f,-.22f,.22f,coat);
                Oval(0,.205f,.025f,.28f,.18f,.34f,coat);
                Oval(0,.234f,-.288f,turtle?.149f:.254f,.14f,.15f,coat);
                Oval(0,.18f,-.335f,turtle?.122f:.214f,.067f,.123f,Cream);
                Eyes(turtle?.098f:.18f,turtle?.30f:.355f,-.353f,turtle?.049f:.069f);
                if(turtle){
                    Oval(0,.315f,.09f,.348f,.207f,.349f,Oak);
                    Oval(0,.402f,.09f,.305f,.151f,.30f,Lagoon);
                    for(int j=0;j<5;j++){
                        float a=j*2*Mathf.PI/5;
                        Oval(.20f*Mathf.Cos(a),.495f,.09f+.20f*Mathf.Sin(a),.10f,.039f,.086f,Moss,j*47);
                    }
                    Blossom(0,.555f,.11f,.16f,Blush);
                }else{
                    Rod(P(.025f,.36f,.07f),P(.046f,.45f,.08f),P(.08f,.51f,.04f),.028f,.018f,Fern);
                    for(int s=-1;s<=1;s+=2)Blade(P(.05f,.44f,.075f),P(s*.16f,.53f,.15f),.064f,.019f,Moss,Fern);
                }
            }
            internal void Strider()
            {
                Oval(0,.23f,0,.104f,.095f,.30f,Oak);
                for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++){
                    float z=(j-1)*.183f;
                    Rod(P(s*.07f,.25f,z*.52f),P(s*.30f,.30f,z),P(s*(.47f-.04f*Mathf.Abs(j-1)),.032f,z*1.67f),.035f,.013f,Ink);
                    Oval(s*(.47f-.04f*Mathf.Abs(j-1)),.03f,z*1.67f,.038f,.018f,.066f,Fern);
                }
                Oval(0,.27f,-.226f,.118f,.092f,.104f,Fern);
                Eyes(.067f,.30f,-.297f,.041f);
                Rod(P(0,.29f,.07f),P(0,.46f,.09f),P(.02f,.55f,.12f),.022f,.018f,Fern);
                Blossom(.02f,.55f,.12f,.183f,Cream);
            }
            internal void KiteRay()
            {
                Oval(0,.26f,-.045f,.175f,.104f,.26f,Lagoon);
                for(int s=-1;s<=1;s+=2){
                    Blade(P(s*.04f,.27f,-.21f),P(s*.51f,.35f,.055f),.16f,.07f,Ice,Lagoon);
                    Blade(P(s*.16f,.32f,-.14f),P(s*.37f,.365f,.02f),.055f,.023f,Sail,Oak);
                }
                Eyes(.092f,.303f,-.20f,.044f);
                Rod(P(0,.23f,.12f),P(.03f,.21f,.36f),P(-.10f,.30f,.54f),.049f,.015f,Lagoon);
                for(int s=-1;s<=1;s+=2)Blade(P(-.073f,.28f,.47f),P(-.073f+s*.11f,.31f,.53f),.041f,.023f,Sail,Clay);
            }
            internal void Seabird(bool heron)
            {
                float head=heron?.66f:.37f;
                Oval(0,.29f,.04f,.202f,.209f,.264f,heron?Snow:Ink);
                Oval(0,.25f,-.075f,.174f,.16f,.182f,Cream);
                if(heron)Rod(P(0,.34f,-.09f),P(.055f,.50f,-.17f),P(0,head,-.26f),.099f,.073f,Snow);
                Oval(0,head,-.225f,.154f,.135f,.159f,heron?Snow:Ink);
                Oval(0,head-.013f,-.324f,.14f,.093f,.083f,Cream);
                Eyes(.095f,head+.04f,-.331f,.042f);
                Blade(P(0,head-.024f,-.345f),P(0,head-.061f,heron?-.67f:-.495f),heron?.056f:.086f,heron?.041f:.081f,Ember,Honey);
                for(int s=-1;s<=1;s+=2){
                    if(heron){
                        for(int i=0;i<4;i++){
                            var end=P(s*(.65f-.076f*i),.43f+.057f*i,.06f+.112f*i);
                            Blade(P(s*.11f,.39f,-.09f),end,.101f,.055f,i%2==0?Snow:Lagoon,Ink);
                            Blade(Vector3.Lerp(P(s*.11f,.40f,-.09f),end,.69f)+Vector3.up*.019f,end+Vector3.up*.013f,.058f,.029f,Sail,Clay);
                        }
                    }else Blade(P(s*.14f,.37f,-.12f),P(s*.24f,.24f,.29f),.092f,.045f,Ink,Lagoon);
                    Rod(P(s*.08f,.20f,.04f),P(s*.09f,.13f,.025f),P(s*.09f,.055f,-.04f),.032f,.031f,Ember);
                    Oval(s*.09f,.045f,-.09f,.062f,.029f,.091f,Honey);
                }
                Blade(P(0,.27f,.17f),P(0,.38f,.40f),.093f,.043f,Lagoon,Ink);
            }
        }
    }
}
