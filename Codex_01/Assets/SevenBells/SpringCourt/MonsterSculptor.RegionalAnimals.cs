using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            void Feet(float spread,float front,float rear,float height,float heft,bool hooves=false)
            {
                foreach(int s in Sides)
                foreach(float z in new[]{front,rear})
                {
                    var hip=V(s*spread,height,z);
                    var knee=V(s*(spread+.045f),height*.52f,z+(z==rear?.075f:-.035f));
                    var paw=V(s*(spread+.04f),.08f,z-.035f);
                    Sweep(skin,new[]{hip,knee,paw},new[]{heft,heft*.8f,heft*.59f});
                    Oval(paw.x,.07f,paw.z-.025f,heft*.88f,.07f,heft*1.21f,hooves?trim:belly);
                }
            }

            void Ear(int s,float x,float y,float z,float length,float spread,bool round=false)
            {
                float width=round?.11f:.081f, a=-s*spread;
                Oval(s*x,y+length*.46f,z,width,length*.62f,.066f,skin,8,0,a);
                Oval(s*x,y+length*.48f,z-.047f,width*.60f,length*.44f,.024f,belly,8,0,a);
            }

            void Muzzle(float y,float z,float w,float h,float length,bool nose=true)
            {
                Oval(0,y,z,w,h,length,belly);
                if(nose)Oval(0,y+h*.26f,z-length*.90f,w*.39f,h*.40f,length*.26f,Ink);
            }

            enum Mammal { Weasel, Mouse, Mole, Boar, Bison, Ram, Camel, Deer, Bear, Badger, Rabbit, Hedgehog, Squirrel, Rhino, Armadillo, Cat, Pangolin }
            void Beast(Mammal kind)
            {
                bool stocky=kind==Mammal.Bear||kind==Mammal.Boar||kind==Mammal.Bison||kind==Mammal.Rhino||kind==Mammal.Ram;
                bool hoof=stocky && kind!=Mammal.Bear || kind==Mammal.Camel || kind==Mammal.Deer;
                bool tall=kind==Mammal.Deer||kind==Mammal.Camel;
                bool small=kind==Mammal.Mouse||kind==Mammal.Rabbit||kind==Mammal.Squirrel||kind==Mammal.Cat;
                float h=tall?.55f:stocky?.38f:.28f, w=stocky?.34f:small?.21f:.235f;
                float head=tall?.83f:h+(stocky?.13f:.075f);
                Oval(0,h,.07f,w,stocky?.31f:.225f,.405f,skin);
                Feet(w*.74f,-.18f,.31f,h,stocky?.125f:.067f,hoof);
                if(tall)Oval(0,.63f,-.23f,.14f,.31f,.15f,skin,-18);
                float hw=stocky?.27f:small?.20f:.186f;
                Oval(0,head,-.32f,hw,hw*.94f,hw,skin);
                bool longSnout=kind==Mammal.Hedgehog||kind==Mammal.Mole||kind==Mammal.Pangolin||kind==Mammal.Weasel||kind==Mammal.Badger;
                Muzzle(head-.042f,-.32f-hw*.70f,hw*.68f,hw*.55f,longSnout?.19f:.12f);
                Eyes(hw*.72f,head+hw*.15f,-.32f-hw*.70f,stocky?.068f:.055f,stocky);
                foreach(int s in Sides)
                {
                    if(kind==Mammal.Mole||kind==Mammal.Pangolin)continue;
                    Ear(s,hw*.70f,head+hw*.54f,-.28f,kind==Mammal.Rabbit?.39f:kind==Mammal.Deer?.22f:small?.175f:.12f,kind==Mammal.Rabbit?16:24,kind==Mammal.Mouse||kind==Mammal.Bear);
                }
                if(kind==Mammal.Boar){
                    Oval(0,head-.038f,-.571f,.144f,.087f,.061f,0xE59290);
                    foreach(int s in Sides){
                        Oval(s*.055f,head-.035f,-.629f,.018f,.023f,.011f,Ink);
                        Horn(V(s*.14f,head-.10f,-.45f),V(s*.20f,head-.065f,-.52f),V(s*.22f,head+.07f,-.53f),.044f,Ivory);}
                }
                if(kind==Mammal.Rhino){
                    Horn(V(0,head+.025f,-.54f),V(0,head+.13f,-.61f),V(0,head+.32f,-.65f),.095f,trim);
                    Horn(V(0,head+.14f,-.43f),V(0,head+.22f,-.45f),V(0,head+.29f,-.46f),.055f,accent);}
                if(kind==Mammal.Ram || kind==Mammal.Bison)
                    foreach(int s in Sides)
                    {
                        if(kind==Mammal.Ram)
                            Hoop(V(s*.246f,head+.12f,-.28f),V(s*.05f,0,.124f),V(0,.145f,0),.055f,trim,-40,272);
                        else Horn(V(s*.18f,head+.14f,-.28f),V(s*.34f,head+.19f,-.30f),V(s*.42f,head+.35f,-.29f),.077f,Ivory);
                    }
                if(kind==Mammal.Deer)foreach(int s in Sides)Antler(s,head+.13f);
                if(kind==Mammal.Mole)foreach(int s in Sides)for(int i=0;i<3;i++)
                    Horn(V(s*(.14f+i*.043f),.12f,-.26f),V(s*(.16f+i*.049f),.08f,-.34f),V(s*(.18f+i*.05f),.025f,-.43f),.032f,Ivory);
                if(kind==Mammal.Mouse||kind==Mammal.Cat)
                    Sweep(trim,new[]{V(0,h,.37f),V(.12f,h+.07f,.56f),V(.22f,h+.28f,.57f),V(.21f,h+.40f,.47f)},new[]{.044f,.038f,.026f,.009f});
                if(kind==Mammal.Squirrel||kind==Mammal.Weasel||kind==Mammal.Badger){
                    Sweep(skin,new[]{V(0,h,.32f),V(.025f,h+.06f,.53f),V(.04f,h+.28f,.64f),V(.11f,h+.44f,.53f),V(.13f,h+.43f,.41f)},new[]{.07f,.119f,.145f,.091f,.035f});
                    Oval(.13f,h+.43f,.42f,.074f,.069f,.092f,belly);}
                if(kind==Mammal.Rabbit)Oval(0,h+.10f,.455f,.102f,.12f,.10f,belly);
                if(kind==Mammal.Camel)Oval(0,h+.20f,.19f,.20f,.24f,.215f,accent);
                if(kind==Mammal.Hedgehog)Spines(.46f,.065f,trim);
            }

            void Antler(int s,float y)
            {
                var a=V(s*.105f,y,-.29f);var b=V(s*.21f,y+.16f,-.25f);var c=V(s*.29f,y+.29f,-.16f);
                Horn(a,b,c,.04f,trim);Horn(b,V(s*.29f,y+.21f,-.33f),V(s*.32f,y+.27f,-.36f),.029f,trim);
                Horn(b,V(s*.19f,y+.27f,-.20f),V(s*.21f,y+.38f,-.18f),.025f,trim);
            }

            void Spines(float y,float z,int color)
            {
                for(int j=0;j<4;j++)for(int i=-2;i<=2;i++){
                    var a=V(i*.092f,y-Mathf.Abs(i)*.043f,z+(j-1.4f)*.118f);
                    Horn(a,a+V(i*.017f,.085f,.045f),a+V(i*.05f,.18f,.12f),.057f,color);}
            }

            enum Bird { Crow, Swallow, Hummer, Crane, Hawk, Owl, Peacock, Sparrow }
            void Avian(Bird kind)
            {
                bool perched=kind==Bird.Peacock||kind==Bird.Owl||kind==Bird.Crane;
                float bodyY=perched?.34f:.41f, neck=kind==Bird.Crane?.24f:kind==Bird.Peacock?.14f:0;
                float y=bodyY+.12f+neck;
                Oval(0,bodyY,.04f,kind==Bird.Owl?.245f:.175f,.19f,.28f,skin,-13);
                Oval(0,bodyY-.015f,-.055f,.15f,.158f,.195f,belly);
                if(neck>0)Sweep(skin,new[]{V(0,bodyY,-.10f),V(0,y-.06f,-.12f),V(0,y,-.20f)},new[]{.105f,.08f,.087f});
                Oval(0,y,-.20f,kind==Bird.Owl?.216f:.146f,.15f,.156f,skin);
                if(kind==Bird.Owl)foreach(int s in Sides)Oval(s*.081f,y,-.30f,.098f,.10f,.055f,belly);
                Eyes(kind==Bird.Owl?.091f:.088f,y+.02f,-.315f,kind==Bird.Owl?.066f:.045f,kind==Bird.Hawk||kind==Bird.Owl);
                float beak=kind==Bird.Hummer?.32f:kind==Bird.Crane?.23f:kind==Bird.Hawk?.14f:.115f;
                Horn(V(0,y-.033f,-.305f),V(0,y-.032f,-.338f-beak*.5f),V(0,y-(kind==Bird.Hawk?.095f:.044f),-.34f-beak),kind==Bird.Hummer?.027f:.053f,trim);
                foreach(int s in Sides){
                    if(perched){
                        Leaf(V(s*.12f,bodyY+.09f,-.08f),V(s*.25f,bodyY-.02f,.34f),V(0,.108f,.005f),.049f,accent);
                    }else{
                        Oval(s*.25f,bodyY+.09f,.035f,.225f,.061f,.15f,skin,0,-s*15,s*21);
                        for(int j=0;j<5;j++){
                            var start=V(s*(.17f+j*.025f),bodyY+.08f,.12f-j*.043f);
                            var tip=V(s*(.37f+.055f*j),bodyY+.14f+j*.047f,.38f-.074f*j);
                            Leaf(start,tip,V(0,.014f,.071f),.028f,j%2==0?accent:skin);}
                    }
                    var ankle=V(s*.088f,bodyY-.23f,.018f);var toe=V(s*.09f,perched?.035f:.17f,perched?-.03f:.17f);
                    Stem(ankle,toe,.024f,trim);
                    for(int j=-1;j<=1;j++)Stem(toe,toe+V(j*.039f,-.012f,-.07f),.012f,trim);
                    if(kind!=Bird.Peacock)Leaf(V(s*.045f,bodyY,.19f),V(s*.12f,bodyY+.025f,.56f+(kind==Bird.Swallow?.15f:0)),V(.06f,0,0),.02f,accent);
                }
            }

            void Butterfly(bool wasp=false)
            {
                Oval(0,.40f,.07f,.104f,.11f,.245f,skin);
                Oval(0,.43f,-.15f,.13f,.13f,.11f,belly);
                Eyes(.075f,.45f,-.222f,.044f);
                foreach(int s in Sides){
                    var origin=V(s*.072f,.43f,-.03f);
                    for(int j=0;j<2;j++){
                        var tip=V(s*(j==0?.54f:.36f),j==0?.71f:.53f,j==0?-.12f:.36f);
                        var wide=V(0,.015f,wasp?.078f:j==0?.176f:.14f);
                        Leaf(origin,tip,wide,.04f,j==0?accent:trim);
                        Leaf(Vector3.Lerp(origin,tip,.28f)+Vector3.up*.032f,Vector3.Lerp(origin,tip,.87f)+Vector3.up*.018f,wide*.33f,.014f,belly);}
                    Horn(V(s*.059f,.53f,-.16f),V(s*.12f,.65f,-.18f),V(s*.18f,.65f,-.24f),.02f,trim);
                    for(int j=0;j<3;j++)Horn(V(s*.075f,.35f,-.09f+j*.09f),V(s*.125f,.28f,-.10f+j*.09f),V(s*.17f,.24f,-.13f+j*.09f),.015f,skin);
                }
                if(wasp)Horn(V(0,.42f,.22f),V(0,.43f,.35f),V(0,.44f,.45f),.055f,trim);
            }

            void Membrane(int s,float y,float span,int membrane,int spar)
            {
                var basePt=V(s*.13f,y,.01f);var wrist=V(s*span*.55f,y+.32f,-.10f);
                var tips=new[]{V(s*span,y+.23f,-.02f),V(s*span*.87f,y+.06f,.22f),V(s*span*.64f,y+.02f,.35f),V(s*span*.35f,y-.015f,.30f),basePt};
                Stem(basePt,wrist,.034f,spar);
                for(int i=0;i<tips.Length-1;i++){
                    var scallop=(tips[i]+tips[i+1])*.5f+V(0,.06f,-.01f);
                    Flat(wrist,tips[i],scallop,H(membrane));Flat(wrist,scallop,tips[i+1],H(membrane));
                    Flat(wrist,scallop,tips[i],H(membrane));Flat(wrist,tips[i+1],scallop,H(membrane));
                    Horn(wrist,Vector3.Lerp(wrist,tips[i],.55f),tips[i],.022f,spar);}
            }

            void Bat()
            {
                Oval(0,.40f,0,.145f,.16f,.18f,skin);
                Oval(0,.49f,-.14f,.153f,.13f,.125f,skin);
                Eyes(.084f,.497f,-.229f,.045f);
                foreach(int s in Sides){Ear(s,.098f,.54f,-.12f,.19f,22);Membrane(s,.40f,.64f,accent,trim);}
            }

            enum Reptile { Lizard, Chameleon, Salamander, Dragon, Turtle, Frog }
            void Reptilian(Reptile kind)
            {
                bool frog=kind==Reptile.Frog,turtle=kind==Reptile.Turtle,dragon=kind==Reptile.Dragon;
                float y=dragon?.35f:.23f,w=frog||turtle?.32f:.215f;
                Oval(0,y,.06f,w,frog?.236f:.18f,turtle?.35f:.31f,skin);
                Feet(w*.77f,-.12f,.23f,y,.068f);
                if(frog)foreach(int s in Sides)Oval(s*.23f,.16f,.21f,.15f,.12f,.18f,skin);
                float hy=y+(dragon?.24f:.085f);
                if(dragon)Sweep(skin,new[]{V(0,y,-.14f),V(0,hy-.07f,-.25f),V(0,hy,-.31f)},new[]{.15f,.11f,.11f});
                float hw=frog?.269f:turtle?.16f:.194f;
                Oval(0,hy,-.29f,hw,hw*.74f,hw*.99f,skin);
                Muzzle(hy-.052f,-.40f,hw*.83f,.069f,dragon?.148f:.094f,false);
                Eyes(hw*.77f,hy+.062f,-.357f,kind==Reptile.Chameleon||frog?.079f:.050f,dragon);
                if(turtle)Oval(0,.355f,.09f,.337f,.207f,.375f,accent);
                if(kind==Reptile.Chameleon)Hoop(V(.07f,.30f,.42f),V(0,0,.137f),V(0,.15f,0),.059f,trim,-160,175);
                else if(!frog&&!turtle)Sweep(skin,new[]{V(0,y,.25f),V(.10f,y-.05f,.44f),V(.17f,y+.025f,.61f),V(.13f,y+.14f,.72f)},new[]{.10f,.084f,.044f,.008f});
                if(dragon)foreach(int s in Sides){Horn(V(s*.11f,hy+.10f,-.24f),V(s*.162f,hy+.19f,-.18f),V(s*.19f,hy+.25f,-.10f),.055f,trim);Membrane(s,y+.085f,.67f,accent,trim);}
            }
        }
    }
}
