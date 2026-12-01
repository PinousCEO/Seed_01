using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            void LivingFolio()
            {
                Paint(0x463946,0xECD6A1,0x84374C,0xD6AA5A);
                // Two open covers carry actual leaves. The moving ink forms the legs and a single eye at the hinge.
                foreach(int s in Sides){
                    var spine=V(s*.027f,.575f,-.006f);
                    Vector3 Page(float u,float v,float lift) => spine+V(s*u*.423f,.34f*u+.055f*Mathf.Sin(u*Mathf.PI)+lift,(v-.5f)*.58f+.063f*u);
                    var normal=V(-s*.57f,.82f,0);
                    var c=Page(.5f,.5f,0);
                    Plate(c,normal*.041f,accent,trim,0x4F263D,Page(0,0,0),Page(1,-.03f,0),Page(1,1.03f,0),Page(0,1,0));
                    for(int i=0;i<3;i++){
                        float lift=.025f+i*.018f;var edge=Page(.95f-i*.04f,.49f,lift+.017f*i);
                        Plate(Page(.50f,.50f,lift+.018f),normal*.013f,i==2?0xF0D99F:0xC6A573,0xBD9964,belly,
                            Page(.02f,.024f,lift),Page(.91f,.034f,lift+.018f*i),edge+V(s*.004f,0,.276f),Page(.02f,.97f,lift));}
                    // The script and sigil are laid along the page, following its fold.
                    Vector3 InkAt(float u,float v)=>Page(u,v,.117f)+normal*.010f;
                    if(s<0){
                        var seal=InkAt(.42f,.30f);
                        var along=InkAt(.60f,.30f)-seal;var down=InkAt(.42f,.48f)-seal;
                        var red=0x9F4E44;
                        Stem(seal-along*.62f,seal+down*.69f,.009f,red);
                        Stem(seal+down*.69f,seal+along*.79f-down*.50f,.009f,red);
                        Stem(seal+along*.79f-down*.50f,seal-along*.62f,.009f,red);}
                    for(int k=0;k<(s>0?4:2);k++){
                        float v=(s>0?.22f:.60f)+.12f*k;
                        var begin=InkAt(.24f,v);
                        var mid=InkAt(.365f+.031f*(k%2),v-.02f);
                        var end=InkAt(.69f-.072f*((k+1)%3),v+.013f);
                        Stem(begin,mid,.0055f,0x936B52);Stem(mid+V(s*.015f,0,0),end,.005f,0x936B52);}
                    for(int j=0;j<2;j++){
                        float z=j==0?-.195f:.19f;
                        Curl(0x413544,Knot(s*.094f,.59f,z,.052f),Knot(s*.20f,.448f,z*.91f,.043f),
                            Knot(s*(j==0?.31f:.37f),.27f,z*1.28f,.032f),Knot(s*(j==0?.278f:.46f),.08f,z*1.57f,.012f));
                        Blade(V(s*.106f,.63f,z),V(s*.205f,.48f,z),V(s*.263f,.416f,z*1.08f),V(.052f,.025f,0),.022f,accent,trim);}}
                var eye=V(0,.557f,-.267f);
                Disc(eye,Vector3.forward,.099f,.039f,trim,0x3C414D);
                JewelEye(eye+V(0,0,-.026f),.054f,0x46B3AF);
                Curl(accent,Knot(0,.567f,-.256f,.029f),Knot(.009f,.395f,-.34f,.028f),
                    Knot(.127f,.278f,-.296f,.024f),Knot(.18f,.295f,-.24f,.007f));
                foreach(int s in Sides){
                    var corner=V(s*.378f,.893f,-.204f);
                    Blade(corner,corner+V(-s*.07f,-.036f,-.024f),corner+V(-s*.13f,-.10f,-.027f),
                        V(0,.01f,.056f),.017f,0xC99747,0xFFE2A4);
                }
                Eye(mesh,V(0,.568f,-.303f),.071f,V(0,.16f,-1));

            }

            void SiderealWyrm()
            {
                Paint(0x363954,0xCDB990,0x52688C,0xD5A954);
                var knots=new[]{Knot(-.49f,.122f,.015f,.007f),Knot(-.327f,.051f,-.07f,.041f),
                    Knot(-.117f,.11f,-.07f,.085f),Knot(.17f,.169f,-.08f,.121f),Knot(.358f,.30f,-.023f,.152f),
                    Knot(.271f,.465f,.049f,.143f),Knot(.002f,.557f,.12f,.124f),Knot(-.221f,.668f,.111f,.093f),
                    Knot(-.270f,.826f,.05f,.077f),Knot(-.180f,.925f,-.065f,.088f),Knot(-.02f,.944f,-.136f,.104f)};
                Curl(skin,knots);
                for(int k=2;k<knots.Length-1;k++){
                    var p=knots[k];var b=V(p.x,p.y+p.w*.68f,p.z);
                    Blade(b,b+V(-.027f,.097f,.054f),b+V(-.047f,.111f,.136f),V(.048f,0,0),.020f,accent,trim);
                    var a=V(p.x,p.y-.008f,p.z-p.w*.95f);
                    Blade(a+V(-p.w*.53f,.021f,.011f),a-V(0,.043f,.014f),a+V(p.w*.51f,.003f,.012f),
                        V(0,.017f,0),.008f,0xB99A65,0xD9BB73);}
                Oval(.013f,.968f,-.201f,.159f,.105f,.175f,skin,-11,-24);
                Mantle(skin,belly,Section(-.459f,.927f,.016f,.012f),Section(-.406f,.944f,.075f,.039f),
                    Section(-.305f,.954f,.121f,.055f),Section(-.242f,.965f,.119f,.084f),Section(-.15f,.975f,.047f,.04f));
                foreach(int side in Sides){
                    var temple=V(.011f+side*.106f,1.024f,-.165f);
                    Curl(trim,Knot(temple.x,temple.y,temple.z,.044f),Knot(temple.x+side*.108f,1.133f,-.106f,.044f),
                        Knot(temple.x+side*.12f,1.264f,-.07f,.023f),Knot(temple.x+side*.052f,1.34f,-.032f,.004f));
                    InsetEye(side,V(side*.111f,.993f,-.281f),.039f,true);
                    Blade(V(side*.075f,1.015f,-.318f),V(side*.142f,1.045f,-.245f),V(side*.195f,1.01f,-.156f),
                        V(0,.026f,.012f),.019f,accent,trim);
                    Curl(0xE7C78A,Knot(side*.070f,.936f,-.391f,.013f),Knot(side*.193f,.884f,-.377f,.012f),
                        Knot(side*.270f,.948f,-.297f,.008f),Knot(side*.293f,.996f,-.202f,.003f));}
                var sun=V(-.054f,1.074f,.136f);
                Hoop(sun,V(.267f,.039f,0),V(-.038f,.262f,-.038f),.019f,trim);
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI*.5f+.14f;var dir=V(Mathf.Cos(a),Mathf.Sin(a),0);
                    var p=sun+dir*.272f;Gem(p,p+dir*.063f,.023f,0xF8DEA0);}
                foreach(int s in Sides)for(int i=0;i<3;i++){
                    var root=V(s*(.078f+.018f*i),1.007f-i*.027f,-.199f+i*.023f);
                    Blade(root,root+V(s*.086f,.085f,.034f),root+V(s*(.139f-.014f*i),.117f-i*.031f,.132f),
                        V(.018f,.042f,.021f),.022f,i==1?0x719AA9:0xB4874A,0xEBD5A0);
                }

            }

            void WindSailWyvern()
            {
                Paint(0x345D79,0xF6DBA1,0xDDD09C,0x86613A);
                Mantle(skin,belly,Section(-.743f,.565f,.017f,.021f),Section(-.651f,.563f,.094f,.067f),
                    Section(-.536f,.592f,.132f,.115f),Section(-.388f,.517f,.067f,.085f),Section(-.25f,.429f,.089f,.114f),
                    Section(-.08f,.381f,.157f,.149f),Section(.146f,.372f,.117f,.112f),Section(.314f,.383f,.036f,.044f));
                Eyes(.093f,.614f,-.611f,.038f,true);
                Curl(skin,Knot(0,.38f,.187f,.082f),Knot(.061f,.42f,.433f,.061f),Knot(.092f,.532f,.624f,.032f),Knot(-.008f,.61f,.80f,.005f));
                foreach(int s in Sides){
                    var shoulder=V(s*.101f,.453f,-.09f);var joint=V(s*.461f,.71f,-.242f);
                    var tip=V(s*.938f,.859f,.002f);
                    var outer=V(s*.67f,.60f,.219f);var inner=V(s*.342f,.478f,.336f);
                    Sail(new[]{shoulder,joint,Vector3.Lerp(joint,tip,.50f),tip},
                        new[]{V(s*.097f,.404f,.164f),inner,outer,tip+V(-s*.01f,-.029f,.013f)},.047f,accent,belly,0xAF915F);
                    Curl(trim,Knot(shoulder.x,shoulder.y,shoulder.z,.046f),Knot(joint.x,joint.y+.022f,joint.z,.036f),
                        Knot(tip.x,tip.y,tip.z,.012f));
                    foreach(var end in new[]{outer,inner})Stem(joint+V(0,.032f,0),end,.018f,trim);
                    Horn(V(s*.091f,.665f,-.49f),V(s*.128f,.74f,-.436f),V(s*.131f,.782f,-.33f),.042f,trim);
                    Curl(skin,Knot(s*.071f,.313f,.12f,.051f),Knot(s*.111f,.244f,.237f,.044f),
                        Knot(s*.119f,.232f,.323f,.014f));}

                foreach(int s in Sides){
                    var hub=V(s*.463f,.746f,-.239f);
                    Disc(hub,Vector3.up,.074f,.039f,0xA66C35,0xD9B36E);
                    Gem(hub+V(0,.018f,0),hub+V(0,.064f,0),.037f,0x9EDAD0);
                }
                TurnSculpt(0,0,V(0,.45f,0),Quaternion.Euler(-8,13,-21));
            }

            void SilkenReaper()
            {
                Paint(0x386553,0xB8D390,0xD98A98,0x37493D);
                Curl(skin,Knot(0,.245f,.41f,.067f),Knot(0,.31f,.26f,.123f),Knot(0,.43f,.041f,.083f),
                    Knot(0,.685f,-.045f,.043f),Knot(0,.948f,-.09f,.055f));
                var face=V(0,1.012f,-.126f);
                Plate(face+V(0,0,-.078f),Vector3.back*.070f,0x66A177,0xAAC989,trim,
                    face+V(-.18f,.081f,.014f),face+V(-.15f,.108f,0),face+V(.17f,.094f,0),
                    face+V(.189f,.05f,.015f),face+V(.027f,-.111f,-.026f),face+V(-.024f,-.101f,-.026f));
                foreach(int s in Sides){
                    JewelEye(face+V(s*.151f,.061f,-.025f),.053f,0xC5C67E);
                    Curl(trim,Knot(s*.081f,1.073f,-.088f,.012f),Knot(s*.115f,1.205f,-.13f,.010f),Knot(s*.207f,1.266f,-.21f,.003f));
                    for(int j=0;j<2;j++){
                        float z=.051f+j*.235f;
                        Curl(skin,Knot(s*.063f,.37f,z,.032f),Knot(s*.308f,.45f,z+.043f,.029f),
                            Knot(s*(j==0?.38f:.49f),.197f,z+.111f,.017f),Knot(s*(j==0?.47f:.55f),.05f,z+.143f,.006f));}
                    var arm=V(s*.06f,.692f,-.033f);var elbow=V(s*.247f,.595f,-.128f);
                    var wrist=V(s*(s>0?.36f:.31f),s>0?.952f:.833f,-.234f);
                    Stem(arm,elbow,.043f,skin);Curl(skin,Knot(elbow.x,elbow.y,elbow.z,.047f),
                        Knot(wrist.x,wrist.y-.10f,wrist.z+.025f,.058f),Knot(wrist.x,wrist.y,wrist.z,.026f));
                    var end=wrist+V(-s*.114f,-.248f,-.272f);
                    Plate((wrist+end)*.5f+V(0,-.015f,-.025f),V(s*.023f,0,-.009f),accent,0xFFE1BE,0x8A495B,
                        wrist,wrist+V(-s*.043f,-.012f,-.16f),end,wrist+V(-s*.049f,-.061f,-.089f));}
                Spool(V(0,.40f,.225f),.105f);
                foreach(int s in Sides){
                    var p=V(s*.092f,.625f,.023f);
                    Blade(p,p+V(s*.15f,.12f,.047f),p+V(s*.211f,.161f,.155f),V(.048f,.020f,0),.027f,0xBD7283,0xF0C49A);
                }

            }
        }
    }
}
