using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            enum Marine { Ray, Shark, Angler, Seal, Walrus, Whale, Seahorse }
            void Sea(Marine kind)
            {
                if(kind==Marine.Seahorse){
                    Oval(0,.39f,.035f,.13f,.215f,.14f,belly,-14);
                    Sweep(skin,new[]{V(0,.43f,.07f),V(0,.59f,.055f),V(0,.72f,-.08f)},new[]{.105f,.084f,.095f});
                    Oval(0,.73f,-.12f,.125f,.12f,.14f,skin);
                    Sweep(belly,new[]{V(0,.71f,-.17f),V(0,.69f,-.31f),V(0,.70f,-.38f)},new[]{.063f,.043f,.053f});
                    Eyes(.081f,.75f,-.19f,.043f);
                    Hoop(V(0,.19f,.13f),V(0,0,.114f),V(0,.114f,0),.045f,skin,120,437);
                    for(int j=0;j<3;j++)Leaf(V(0,.62f+j*.05f,.015f),V(0,.74f+j*.055f,.13f-j*.035f),V(.058f,0,0),.022f,accent);
                    return;
                }
                bool ray=kind==Marine.Ray,seal=kind==Marine.Seal||kind==Marine.Walrus,shark=kind==Marine.Shark,whale=kind==Marine.Whale;
                float y=seal?.255f:.365f,wide=ray?.284f:whale?.32f:shark?.25f:.24f;
                Oval(0,y,.03f,wide,ray?.115f:seal?.203f:.244f,.414f,skin);
                Oval(0,y-.065f,-.10f,wide*.92f,ray?.071f:.154f,.289f,belly);
                if(seal)Oval(0,y+.12f,-.245f,.218f,.20f,.204f,skin);
                float hy=y+(seal?.115f:ray?.04f:.035f);
                Eyes(ray?.115f:wide*.72f,hy+.035f,-.278f,.052f,shark);
                if(seal){
                    foreach(int s in Sides)Oval(s*.062f,hy-.044f,-.414f,.088f,.059f,.076f,belly);
                    Oval(0,hy-.005f,-.472f,.050f,.028f,.032f,Ink);}
                foreach(int s in Sides){
                    if(ray){
                        var a=V(s*.066f,y,-.28f);var tip=V(s*.65f,y+.16f,.035f);var aft=V(s*.122f,y,.325f);
                        var ridge=V(s*.285f,y+.107f,-.022f);
                        Flat(a,ridge,tip,H(skin));Flat(ridge,a,aft,H(skin));Flat(ridge,aft,tip,H(accent));
                        Flat(a,tip,aft,H(belly));
                        Leaf(a+Vector3.up*.025f,tip+Vector3.up*.006f,V(0,.012f,.061f),.018f,trim);
                    }else{
                        Leaf(V(s*wide*.7f,y-.025f,-.085f),V(s*(seal?.45f:.49f),y-(seal?.17f:.085f),.132f),V(0,.022f,.089f),.044f,accent);
                        Leaf(V(0,y,.34f),V(s*.19f,y+(whale?.16f:.035f),.58f),V(.046f,.026f,.074f),.034f,skin);}
                    if(kind==Marine.Walrus)Horn(V(s*.102f,hy-.045f,-.415f),V(s*.116f,hy-.18f,-.466f),V(s*.108f,hy-.31f,-.45f),.05f,Ivory);
                }
                if(ray)Sweep(trim,new[]{V(0,y,.25f),V(.015f,y,.46f),V(.09f,y+.07f,.65f),V(.17f,y+.18f,.71f)},new[]{.085f,.061f,.028f,.007f});
                if(shark||kind==Marine.Angler){
                    Leaf(V(0,y+.09f,.12f),V(0,y+.42f,.18f),V(0,-.05f,.105f),.039f,accent);
                    Oval(0,y-.066f,-.337f,.17f,.083f,.076f,Ink);
                    for(int j=-2;j<=2;j++){
                        var a=V(j*.054f,y-.018f,-.401f+Mathf.Abs(j)*.008f);
                        Horn(a,a+V(0,-.035f,0),a+V(0,-.07f,-.006f),.023f,Ivory);}
                }
                if(kind==Marine.Angler)Lure(0,y+.18f,-.13f,.29f);
                if(whale)for(int j=-2;j<=2;j++)Stem(V(j*.055f,y-.04f,-.368f),V(j*.065f,y-.155f,-.29f),.012f,trim);
            }

            void Lure(float x,float y,float z,float height)
            {
                var a=V(x,y,z);var b=a+V(.018f,height,-.08f);var c=a+V(.052f,height*.75f,-.24f);
                Sweep(trim,new[]{a,b,c},new[]{.025f,.022f,.013f});
                Oval(c.x,c.y-.023f,c.z,.051f,.063f,.051f,accent);
            }

            enum Bug { Beetle, Pillbug, Grub, Spider, Scorpion, Crab, Shrimp, Mantis }
            void Insect(Bug kind)
            {
                bool many=kind==Bug.Spider||kind==Bug.Scorpion;
                float height=many?.24f:.21f;
                if(kind==Bug.Grub||kind==Bug.Pillbug||kind==Bug.Shrimp){
                    for(int j=0;j<6;j++){
                        float w=.169f-.011f*Mathf.Abs(j-2);
                        float x=kind==Bug.Grub?Mathf.Sin(j*.72f)*.082f:0;
                        Oval(x,height+(kind==Bug.Shrimp?j*j*.004f:Mathf.Sin(j*.7f)*.045f),j*.096f-.15f,w,kind==Bug.Pillbug?.199f:.14f,.116f,j%2==0?skin:accent,kind==Bug.Shrimp?-12:0);}
                }else{
                    Oval(0,height+.033f,.15f,many?.214f:.22f,many?.164f:.184f,.242f,skin);
                    Oval(0,height,-.111f,.149f,.122f,.143f,belly);
                }
                Oval(0,height+.025f,-.225f,.147f,.118f,.129f,skin);
                Eyes(.083f,height+.055f,-.31f,.047f,many||kind==Bug.Mantis);
                foreach(int s in Sides){
                    int legs=many?4:3;
                    for(int j=0;j<legs;j++){
                        float z=-.135f+j*.095f;
                        var hip=V(s*.10f,height,z);
                        var knee=V(s*(many?.281f:.223f),height+(many?.125f:.038f),z+(j-1)*.036f);
                        var foot=V(s*(many?.41f:.282f),.012f,z+(j-1)*.075f);
                        Sweep(trim,new[]{hip,knee,foot},new[]{.039f,many?.044f:.03f,.009f});}
                    if(!many)Horn(V(s*.055f,height+.105f,-.23f),V(s*.115f,height+.20f,-.28f),V(s*.17f,height+.20f,-.37f),.018f,trim);
                    if(kind==Bug.Crab||kind==Bug.Scorpion||kind==Bug.Shrimp){
                        Stem(V(s*.12f,height,-.12f),V(s*.29f,height+.04f,-.25f),.048f,trim);
                        Oval(s*.302f,height+.046f,-.31f,.088f,.072f,.114f,accent);
                        foreach(int j in Sides)
                            Horn(V(s*(.30f+j*.038f),height+.05f,-.36f),V(s*(.30f+j*.049f),height+.06f,-.425f),V(s*(.30f+j*.021f),height+.054f,-.475f),.033f,accent);}
                    if(kind==Bug.Mantis){
                        var wrist=V(s*.23f,height+.31f,-.17f);
                        Stem(V(s*.10f,height,-.12f),wrist,.029f,skin);
                        Leaf(wrist,V(s*.33f,height+.005f,-.43f),V(.047f,0,0),.024f,Ivory);}
                    if(kind==Bug.Beetle)Oval(s*.097f,height+.13f,.10f,.111f,.121f,.242f,accent,0,s*5,s*8);
                }
                if(kind==Bug.Scorpion){
                    var p=new[]{V(0,height,.26f),V(0,.28f,.42f),V(0,.48f,.52f),V(0,.66f,.45f),V(0,.71f,.30f)};
                    Sweep(trim,p,new[]{.09f,.083f,.065f,.058f,.046f});
                    foreach(var at in p)Oval(at.x,at.y,at.z,.09f,.086f,.092f,accent);
                    Horn(p[4],V(0,.67f,.21f),V(0,.54f,.16f),.058f,trim);}
            }

            void Tentacles(bool jelly)
            {
                float y=jelly?.54f:.35f;
                Oval(0,y,.015f,.245f,jelly?.16f:.224f,.228f,skin);
                Oval(0,y-.075f,0,.25f,.074f,.233f,belly);
                Eyes(.096f,y-.006f,-.192f,.055f);
                for(int j=0;j<8;j++){
                    float a=j*Mathf.PI*.25f;var u=V(Mathf.Cos(a),0,Mathf.Sin(a));var v=V(-u.z,0,u.x);
                    var p=new[]{V(0,y-.095f,0)+u*.14f,V(0,y-.19f,0)+u*(jelly?.16f:.24f),
                        V(0,jelly?.13f:.047f,0)+u*(jelly?.20f:.34f)+v*.045f,V(0,jelly?.07f:.115f,0)+u*(jelly?.16f:.39f)+v*.095f};
                    Sweep(j%2==0?skin:accent,p,new[]{.061f,.057f,.032f,.012f});
                    if(!jelly)Oval(p[2].x,.075f,p[2].z,.028f,.014f,.028f,belly);}
            }

            void Conch(bool crab=false)
            {
                if(crab)Insect(Bug.Crab);
                else{
                    Oval(0,.12f,.012f,.189f,.105f,.34f,belly);
                    Oval(0,.166f,-.226f,.157f,.105f,.148f,skin);
                    foreach(int s in Sides){
                        Stem(V(s*.07f,.20f,-.262f),V(s*.10f,.32f,-.29f),.019f,skin);}
                    Eyes(.101f,.331f,-.294f,.038f);}
                for(int j=0;j<4;j++){
                    float r=.202f-j*.039f;
                    Oval(0,.32f+j*.081f,.06f+j*.067f,r,r,r*.93f,j%2==0?accent:trim,-20);}
                var center=V(-.154f,.32f,.050f);
                Hoop(center,V(0,0,.120f),V(0,.12f,0),.018f,trim,15,310);
            }

            void Wyrm()
            {
                var p=new[]{V(.05f,.14f,.35f),V(.20f,.14f,.23f),V(.17f,.22f,.06f),V(-.025f,.32f,-.02f),V(-.12f,.46f,-.06f),V(0,.61f,-.18f)};
                Sweep(skin,p,new[]{.024f,.067f,.095f,.102f,.083f,.091f});
                Oval(0,.63f,-.23f,.123f,.119f,.162f,skin);
                Muzzle(.59f,-.362f,.096f,.057f,.122f,false);Eyes(.08f,.67f,-.326f,.041f);
                foreach(int s in Sides){
                    Horn(V(s*.065f,.70f,-.19f),V(s*.11f,.79f,-.13f),V(s*.13f,.87f,-.10f),.036f,trim);
                    Leaf(V(s*.07f,.50f,-.075f),V(s*.26f,.45f,.073f),V(0,.049f,0),.023f,accent);}
            }

            void Bulb(bool stone=false)
            {
                Oval(0,.35f,0,.216f,.236f,.21f,skin);
                Eyes(.093f,.36f,-.178f,.047f);
                for(int j=0;j<5;j++){
                    float a=j*2*Mathf.PI/5;
                    var d=V(Mathf.Sin(a),0,Mathf.Cos(a));
                    Horn(d*.112f+V(0,.23f,0),d*.205f+V(0,.14f,0),d*.19f+V(0,.045f,0),stone?.048f:.031f,trim);}
            }
        }
    }
}
