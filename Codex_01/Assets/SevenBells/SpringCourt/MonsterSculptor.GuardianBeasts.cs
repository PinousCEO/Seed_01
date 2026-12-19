using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            void GlacierBoar()
            {
                Paint(0x234566,0xCADBDB,0x72CEE1,0x24475C);
                // Crest descends from the high shoulders into a charging wedge.
                Mantle(skin,belly,Section(-.80f,.29f,.025f,.028f),Section(-.70f,.31f,.16f,.12f),
                    Section(-.48f,.42f,.23f,.22f),Section(-.25f,.51f,.31f,.31f),Section(-.04f,.54f,.35f,.35f),
                    Section(.22f,.45f,.25f,.23f),Section(.57f,.41f,.14f,.17f),Section(.64f,.44f,.035f,.06f));
                Eyes(.17f,.458f,-.543f,.062f,true);
                Block(V(0,.315f,-.702f),V(.127f,.061f,.073f),0x355574);
                foreach(int s in Sides){
                    Ear(s,.22f,.63f,-.29f,.20f,52);
                    Curl(0xC4EFF2,Knot(s*.14f,.276f,-.63f,.084f),Knot(s*.27f,.25f,-.69f,.078f),
                        Knot(s*.35f,.37f,-.73f,.06f),Knot(s*.32f,.51f,-.73f,.029f),Knot(s*.26f,.55f,-.72f,.003f));
                    Hoof(V(s*.24f,.54f,-.19f),V(s*.35f,.26f,-.34f),V(s*.34f,.095f,-.47f),.092f,skin,trim);
                    Hoof(V(s*.19f,.42f,.35f),V(s*.24f,.22f,.53f),V(s*.25f,.09f,.49f),.076f,skin,trim);
                    for(int j=0;j<3;j++){
                        var p=V(s*.15f,.63f-j*.048f,-.23f+j*.21f);
                        Gem(p,p+V(s*.15f,.38f-j*.065f,.30f),.116f-j*.014f,j==0?0xA2EFF3:0x52A0C2);}
                }
                Gem(V(0,.73f,-.15f),V(0,1.13f,.17f),.139f,0xC3F2EE);
                foreach(int s in Sides)
                    Blade(V(s*.155f,.628f,-.252f),V(s*.303f,.619f,-.20f),V(s*.365f,.536f,-.080f),
                        V(0,.077f,.059f),.044f,0x42889D,0xBDFAFC);

            }

            void AbbeyTortoise()
            {
                Paint(0x3F7165,0xC8B981,0x257A73,0xD6A657);
                Mantle(skin,belly,Section(-.81f,.26f,.025f,.03f),Section(-.74f,.29f,.124f,.095f),
                    Section(-.61f,.31f,.155f,.13f),Section(-.48f,.27f,.085f,.084f),
                    Section(-.18f,.22f,.24f,.13f),Section(.12f,.21f,.36f,.147f),Section(.45f,.18f,.25f,.12f),Section(.57f,.21f,.04f,.035f));
                Eyes(.107f,.34f,-.68f,.041f);
                foreach(int s in Sides)for(int j=0;j<2;j++){
                    var p=V(s*(j==0?.37f:.32f),.111f,j==0?-.22f:.31f);
                    Oval(p.x,p.y,p.z,.128f,.11f,.145f,skin,0,s*23);
                    for(int k=-1;k<=1;k++)Oval(p.x+.046f*k,p.y-.046f,p.z-.098f,.025f,.032f,.048f,belly);}
                var hub=V(0,.32f,.09f);
                Sweep(accent,new[]{hub,hub+V(0,.09f,0),hub+V(0,.29f,0),hub+V(0,.43f,0),hub+V(0,.47f,0)},
                    new[]{.50f,.41f,.33f,.285f,.16f},12);
                Hoop(hub,V(.488f,0,0),V(0,0,.488f),.033f,trim);
                Hoop(hub+V(0,.22f,0),V(.352f,0,0),V(0,0,.352f),.016f,trim);
                Hoop(hub+V(0,.56f,0),V(.074f,0,0),V(0,.098f,0),.029f,trim);
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3;
                    var r=V(Mathf.Sin(a),0,Mathf.Cos(a));var side=V(r.z,0,-r.x);
                    var p=hub+r*.448f;
                    Plate(p+r*.023f,r*.022f,0x355752,trim,skin,p+Vector3.up*.082f,p+side*.061f,p-Vector3.up*.095f,p-side*.061f);}
                var clapper=V(0,.444f,-.361f);
                Hoop(clapper,V(.095f,0,0),V(0,.116f,0),.020f,0xE7C477);
                Oval(0,.387f,-.382f,.046f,.073f,.039f,0xE5A448);
                foreach(int s in Sides)Blade(V(s*.10f,.66f,.015f),V(s*.23f,.64f,-.015f),V(s*.29f,.57f,-.09f),V(0,.029f,.051f),.018f,0x70A45B,0xCAD889);

            }

            void ClockRhino()
            {
                Paint(0x315F60,0x91AD92,0x468681,0xBD8342);
                Mantle(skin,belly,Section(-.72f,.29f,.035f,.048f),Section(-.62f,.30f,.18f,.125f),
                    Section(-.44f,.38f,.224f,.20f),Section(-.23f,.455f,.26f,.235f),Section(.02f,.48f,.324f,.27f),
                    Section(.34f,.425f,.29f,.22f),Section(.54f,.39f,.16f,.15f),Section(.59f,.40f,.02f,.03f));
                foreach(int s in Sides){
                    Hoof(V(s*.22f,.48f,-.14f),V(s*.27f,.225f,-.21f),V(s*.28f,.078f,-.28f),.103f,skin,0x46504D);
                    Hoof(V(s*.20f,.43f,.31f),V(s*.24f,.19f,.42f),V(s*.26f,.077f,.34f),.094f,skin,0x46504D);
                    Ear(s,.16f,.55f,-.26f,.15f,22);
                    for(int i=0;i<2;i++){
                        float z=-.17f+i*.39f,x=i==0?.33f:.30f;
                        Plate(V(s*(x+.018f),.505f,z),V(s*.040f,.01f,0),accent,0xBF9A60,0x204A47,
                          V(s*.102f,.757f,z-.105f),V(s*.237f,.703f,z-.191f),V(s*.310f,.473f,z-.212f),
                          V(s*.295f,.309f,z+.061f),V(s*.29f,.432f,z+.186f),V(s*.146f,.716f,z+.135f));
                        var hub=V(s*(x+.041f),.509f,z);
                        if(i==0){
                            Disc(hub,Vector3.right,.099f,.035f,trim,0xDFCA93);
                            var dial=hub+V(s*.020f,0,0);
                            Stem(dial,dial+V(s*.006f,.058f,.018f),.009f,0x4A5048);
                            Stem(dial,dial+V(s*.005f,-.019f,-.044f),.011f,0x4A5048);
                        }else Disc(hub,Vector3.right,.045f,.036f,trim,0xEDC376);}
                    Blade(V(s*.10f,.493f,-.63f),V(s*.20f,.52f,-.47f),V(s*.24f,.51f,-.34f),V(0,.046f,0),.030f,trim,0xF5C875);}
                Eyes(.164f,.425f,-.54f,.049f,true);
                Curl(0xE3B965,Knot(0,.37f,-.63f,.107f),Knot(0,.46f,-.74f,.094f),
                    Knot(0,.61f,-.88f,.059f),Knot(0,.78f,-.91f,.009f));
                foreach(int s in Sides){
                    var dial=V(s*.35f,.482f,-.10f);
                    Disc(dial,Vector3.right,.122f,.032f,0xC3974F,0x376765);
                    var face=dial+V(s*.023f,0,0);
                    Stem(face,face+V(0,.072f,-.036f),.013f,0xFEE6A4);
                    Stem(face,face+V(0,-.008f,.054f),.011f,0xFEE6A4);
                }

            }

            void WaxQueen()
            {
                Paint(0x9D4F30,0xFFD487,0xEDA331,0xD69B39);
                Oval(0,.53f,.055f,.37f,.45f,.264f,skin,-8);
                Oval(0,.49f,-.15f,.251f,.298f,.10f,belly,-8);
                foreach(int s in Sides){
                    Oval(s*.199f,.17f,.057f,.166f,.171f,.161f,skin);
                    Oval(s*.21f,.09f,-.047f,.149f,.084f,.175f,0x6B4435);}
                Oval(0,.967f,-.072f,.277f,.235f,.206f,skin,-5);
                foreach(int s in Sides){
                    Oval(s*.225f,1.127f,-.052f,.091f,.097f,.067f,skin);
                    Oval(s*.228f,1.137f,-.098f,.056f,.059f,.031f,0x613D34);}
                Eyes(.132f,1.004f,-.238f,.050f);
                Oval(0,.927f,-.267f,.137f,.084f,.078f,belly);
                Oval(0,.960f,-.325f,.066f,.035f,.037f,0x513533);
                Curl(skin,Knot(-.23f,.726f,-.019f,.122f),Knot(-.36f,.63f,-.085f,.117f),Knot(-.424f,.525f,-.111f,.081f));
                Curl(skin,Knot(.224f,.735f,-.03f,.123f),Knot(.376f,.757f,-.10f,.11f),Knot(.481f,.962f,-.135f,.098f));
                Oval(-.424f,.523f,-.124f,.094f,.105f,.084f,skin,0,0,-12);
                Oval(-.423f,.517f,-.199f,.053f,.058f,.023f,0xDC9960);
                Oval(.482f,1.001f,-.15f,.107f,.146f,.074f,skin,0,0,-15);
                Oval(.483f,1.00f,-.218f,.055f,.068f,.019f,0xDC9960);
                var neck=V(0,.774f,-.03f);
                for(int j=0;j<8;j++){
                    float a=j*Mathf.PI/4;var r=V(Mathf.Cos(a),0,Mathf.Sin(a));
                    var p=neck+r*.196f;
                    Blade(p+V(0,.076f,0),p+r*.134f,p+r*.138f-V(0,.09f+(j%2)*.034f,0),
                        V(-r.z,0,r.x)*.11f,.033f,0xD98C2B,0xF9D466);}
                Crown(V(-.041f,1.168f,-.051f),.151f);
                // The wax mantle takes the weight off the small crown, even at puzzle scale.
                foreach(int s in Sides){
                    for(int i=0;i<3;i++){
                        var p=V(s*(.27f+.055f*i),.755f-.03f*i,-.018f);
                        Disc(p,Vector3.up,.095f-i*.008f,.065f,0xC87E2B,0xF5BE55);
                        Oval(p.x,.712f-i*.04f,p.z-.049f,.036f,.075f,.033f,0xEDAF43);}
                    var paw=s>0?V(.485f,.966f,-.190f):V(-.426f,.496f,-.138f);
                    for(int i=-1;i<=1;i++)Horn(paw+V(i*.041f,0,0),paw+V(i*.044f,-.047f,-.065f),paw+V(i*.047f,-.095f,-.066f),.019f,Ivory);
                }

            }

            void RailBull()
            {
                Paint(0x573D34,0xC4A279,0x235B60,0xAE7444);
                Mantle(skin,belly,Section(-.80f,.41f,.04f,.042f),Section(-.69f,.43f,.18f,.132f),
                    Section(-.51f,.59f,.265f,.232f),Section(-.27f,.648f,.33f,.342f),Section(-.02f,.58f,.28f,.26f),
                    Section(.32f,.465f,.24f,.191f),Section(.60f,.44f,.19f,.16f),Section(.70f,.43f,.043f,.061f));
                Eyes(.177f,.61f,-.633f,.056f,true);
                foreach(int s in Sides){
                    Hoof(V(s*.22f,.60f,-.22f),V(s*.244f,.287f,-.287f),V(s*.25f,.09f,-.30f),.121f,skin,0x373640);
                    Hoof(V(s*.159f,.47f,.44f),V(s*.215f,.237f,.54f),V(s*.25f,.077f,.49f),.078f,skin,0x373640);
                    Curl(0xFFE1A6,Knot(s*.18f,.73f,-.49f,.083f),Knot(s*.36f,.718f,-.49f,.080f),
                        Knot(s*.51f,.79f,-.505f,.050f),Knot(s*.565f,.905f,-.465f,.008f));
                    for(int j=0;j<3;j++){
                        var p=V(s*.251f,.367f,.06f+j*.203f);Disc(p,Vector3.right,.103f,.049f,trim,accent);
                        Disc(p+Vector3.right*s*.034f,Vector3.right,.043f,.023f,trim,trim);}
                    Stem(V(s*.294f,.35f,.04f),V(s*.294f,.40f,.49f),.022f,0xEAC681);
                    for(int j=0;j<3;j++){
                        var p=V(s*(.11f+.069f*j),.704f,-.392f);
                        Blade(p,p+V(s*.025f,-.09f,-.076f),p+V(s*.025f,-.19f,-.07f),V(.053f,0,0),.043f,0x6D4836,0x8E5F3B);}}
                Disc(V(0,.599f,.267f),Vector3.forward,.209f,.60f,accent,trim);
                foreach(float z in new[]{.047f,.447f})Hoop(V(0,.599f,z),V(.211f,0,0),V(0,.211f,0),.016f,trim);
                Disc(V(0,.849f,.021f),Vector3.up,.078f,.138f,0x383C3A,trim);
                Disc(V(0,.927f,.021f),Vector3.up,.102f,.034f,trim,0x382F2F);
                Oval(0,.411f,-.724f,.128f,.077f,.066f,0x43322E);
                var plateCentre=V(0,.693f,-.639f);
                Plate(plateCentre,V(0,.025f,-.039f),0x2E6D71,0xD8AB69,0x544033,
                    plateCentre+V(-.116f,.030f,.028f),plateCentre+V(.116f,.030f,.028f),
                    plateCentre+V(.071f,-.077f,-.027f),plateCentre+V(0,-.12f,-.037f),plateCentre+V(-.071f,-.077f,-.027f));
                Oval(0,.696f,-.684f,.027f,.027f,.012f,0xF4CB77);

            }

            void Rootrunner()
            {
                Paint(0x80513D,0xE4B479,0x758D48,0x5C4033);
                Mantle(skin,belly,Section(-.77f,.51f,.02f,.03f),Section(-.68f,.52f,.095f,.072f),
                    Section(-.49f,.55f,.143f,.129f),Section(-.31f,.574f,.185f,.195f),Section(-.12f,.581f,.211f,.195f),
                    Section(.075f,.548f,.167f,.148f),Section(.30f,.556f,.204f,.176f),Section(.48f,.544f,.124f,.12f),Section(.55f,.59f,.018f,.026f));
                Eyes(.118f,.585f,-.522f,.048f,true);
                Oval(0,.521f,-.699f,.089f,.048f,.059f,trim);
                foreach(int s in Sides){
                    float stagger=s*.09f;
                    Hoof(V(s*.135f,.53f,-.19f),V(s*.188f,.318f,-.22f+stagger),V(s*.229f,.147f,-.59f+stagger),.067f,skin,trim);
                    Hoof(V(s*.135f,.50f,.27f),V(s*.166f,.21f,.35f-stagger),V(s*.175f,.107f,.65f-stagger),.064f,skin,trim);
                    Ear(s,.135f,.675f,-.34f,.216f,47);
                    Curl(Ivory,Knot(s*.096f,.48f,-.61f,.039f),Knot(s*.158f,.468f,-.66f,.032f),Knot(s*.167f,.547f,-.70f,.006f));
                    var baseP=V(s*.12f,.69f,-.23f);
                    Curl(trim,Knot(baseP.x,baseP.y,baseP.z,.059f),Knot(s*.201f,.855f,-.056f,.050f),
                        Knot(s*.303f,.943f,.145f,.033f),Knot(s*.335f,1.032f,.295f,.007f));
                    Horn(V(s*.21f,.861f,-.04f),V(s*.267f,.951f,-.049f),V(s*.24f,1.035f,-.074f),.032f,trim);
                    Blade(V(s*.24f,.898f,.088f),V(s*.36f,.974f,.139f),V(s*.434f,.96f,.210f),V(.017f,.066f,0),.027f,accent,0xB9B957);
                    Oval(s*.30f,.876f,.152f,.066f,.068f,.065f,0xC34238);}
                Curl(trim,Knot(0,.57f,.441f,.04f),Knot(.037f,.65f,.58f,.031f),Knot(.118f,.70f,.608f,.014f));
                foreach(int s in Sides)for(int i=0;i<3;i++){
                    var p=V(s*(.09f+i*.032f),.734f-i*.018f,-.26f+i*.09f);
                    Blade(p,p+V(s*.073f,.09f,.047f),p+V(s*.106f,.132f,.144f),V(.045f,0,.028f),.022f,i==1?0xB75331:0x9B6D38,0xE7A954);
                }

            }

            void OpalWheel()
            {
                Paint(0x665977,0xE3BDB0,0x5CB4AB,0x4B586E);
                // The body curls around a visible opening. The plated tail reaches over the snout.
                const int n=30;var points=new Vector3[n];var radii=new float[n];
                for(int i=0;i<n;i++){
                    float u=i/(float)(n-1),a=Mathf.Lerp(-142,152,u)*Mathf.Deg2Rad;
                    points[i]=V(Mathf.Sin(a)*.383f,.477f+Mathf.Cos(a)*.393f,.084f*Mathf.Sin(a*1.3f));
                    radii[i]=Mathf.Lerp(.193f,.048f,u);}
                Sweep(skin,points,radii,22);
                for(int j=1;j<n-1;j+=2){
                    float a=Mathf.Lerp(-142,152,j/(float)(n-1))*Mathf.Deg2Rad;
                    var outer=V(Mathf.Sin(a),Mathf.Cos(a),0);var tangent=V(Mathf.Cos(a),-Mathf.Sin(a),0);
                    float r=radii[j];var p=points[j]+outer*r*.76f;
                    foreach(int s in Sides){
                        var root=p-V(0,0,s*r*.61f);
                        Plate(root+outer*.069f,outer*.03f,j%4==1?0x71BABB:0x8997BA,0xD6E8CD,trim,
                            root-tangent*r*.78f,root+V(0,0,s*r*.74f),root+tangent*(r*1.33f)+outer*.018f,
                            root+tangent*.033f-V(0,0,s*r*.72f));}}
                var head=points[0];Oval(head.x,head.y,head.z-.094f,.149f,.133f,.222f,skin,-15,-26);
                var chin=head+V(.061f,-.023f,-.265f);
                Plate(chin+V(0,.038f,0),Vector3.up*.041f,0x79ACA9,0xBDE0CD,0x78798D,
                    chin+V(-.082f,.002f,.096f),chin+V(.079f,.010f,.084f),chin+V(.078f,-.008f,-.045f),
                    chin+V(.029f,-.022f,-.135f),chin+V(-.047f,-.006f,-.034f));
                foreach(int s in Sides)InsetEye(s,head+V(s*.077f+.028f,.030f,-.228f),.035f,false);
                foreach(int s in Sides){var p=head+V(s*.109f,-.102f,.08f);
                    Oval(p.x,p.y,p.z,.072f,.061f,.10f,trim);}
                foreach(int s in Sides){
                    var p=head+V(s*.086f,-.047f,-.193f);
                    Gem(p,p+V(s*.040f,-.043f,-.126f),.045f,0xA8DFD5);
                }

            }
        }
    }
}
