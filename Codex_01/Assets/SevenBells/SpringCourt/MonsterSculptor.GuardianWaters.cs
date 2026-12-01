using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            void DuneSawfish()
            {
                Paint(0xB06A38,0xFFE0A0,0x286C71,0x68412D);
                Mantle(skin,belly,Section(-.57f,.29f,.008f,.025f),Section(-.46f,.308f,.177f,.109f),
                    Section(-.27f,.311f,.235f,.153f),Section(.046f,.327f,.190f,.159f),
                    Section(.32f,.34f,.110f,.112f),Section(.59f,.417f,.031f,.045f));
                Eyes(.157f,.368f,-.356f,.041f,true);
                Plate(V(0,.359f,-.64f),Vector3.up*.039f,0xC79A5F,0xF5D690,trim,
                    V(-.121f,.325f,-.39f),V(-.095f,.335f,-.70f),V(-.040f,.321f,-1.06f),V(0,.324f,-1.14f),
                    V(.040f,.321f,-1.06f),V(.095f,.335f,-.70f),V(.121f,.325f,-.39f));
                foreach(int s in Sides){
                    for(int j=0;j<5;j++){
                        float z=-.526f-j*.107f,x=.101f-j*.012f;
                        Horn(V(s*x,.328f,z),V(s*(x+.050f),.333f,z-.025f),V(s*(x+.093f),.34f,z-.079f),.031f,Ivory);}
                    Sail(new[]{V(s*.14f,.31f,-.24f),V(s*.36f,.325f,-.12f),V(s*.51f,.276f,.185f)},
                         new[]{V(s*.14f,.32f,.11f),V(s*.34f,.337f,.116f),V(s*.50f,.276f,.195f)},.026f,skin,belly,accent);
                    for(int k=0;k<3;k++){var p=V(s*(.222f-.004f*k),.335f,-.195f+.061f*k);
                        Stem(p,p+V(-s*.013f,-.052f,.024f),.009f,trim);}}
                Blade(V(0,.428f,-.14f),V(0,.81f,-.089f),V(0,.695f,.12f),V(0,.050f,.109f),.041f,accent,0xE6C47C);
                Blade(V(0,.40f,.53f),V(0,.60f,.66f),V(0,.77f,.69f),V(0,.018f,.077f),.035f,accent,skin);
                Blade(V(0,.40f,.53f),V(0,.32f,.663f),V(0,.259f,.70f),V(.005f,.02f,.055f),.030f,accent,skin);
                for(int i=0;i<3;i++){
                    float z=-.27f+i*.13f;
                    foreach(int s in Sides)
                        Blade(V(s*.04f,.44f,z),V(s*.12f,.467f,z+.045f),V(s*.18f,.39f,z+.083f),V(0,.009f,.031f),.012f,0x337C79,0xEFBB75);
                }

            }

            void LighthouseManta()
            {
                Paint(0x214955,0xA8DACA,0x398D90,0xDFB565);
                Mantle(skin,belly,Section(-.58f,.30f,.04f,.025f),Section(-.48f,.32f,.19f,.08f),
                    Section(-.21f,.355f,.285f,.13f),Section(.09f,.349f,.25f,.10f),Section(.32f,.344f,.135f,.071f),
                    Section(.48f,.36f,.021f,.019f));
                foreach(int s in Sides){
                    float bank=s==1?.20f:-.038f;
                    var fore=new[]{V(s*.15f,.337f,-.443f),V(s*.46f,.40f+bank*.25f,-.261f),
                        V(s*.77f,.425f+bank*.7f,-.048f),V(s*1.02f,.54f+bank,.116f)};
                    var aft=new[]{V(s*.09f,.337f,.387f),V(s*.40f,.354f+bank*.35f,.222f),
                        V(s*.71f,.367f+bank*.7f,.15f),V(s*1.008f,.54f+bank,.125f)};
                    Sail(fore,aft,.030f,accent,belly,0x73B8AE);
                    var insetA=Vector3.Lerp(fore[1],aft[1],.30f);var insetB=Vector3.Lerp(fore[2],aft[2],.36f);
                    Blade(insetA+V(0,.036f,0),insetB+V(0,.054f,0),fore[3],V(0,.01f,.033f),.008f,0xD9CA83,0xA9D9BB);
                    Curl(belly,Knot(s*.138f,.315f,-.423f,.062f),Knot(s*.159f,.33f,-.56f,.051f),
                        Knot(s*.218f,.386f,-.626f,.035f),Knot(s*.249f,.402f,-.572f,.008f));}
                Eyes(.16f,.383f,-.368f,.039f);
                Curl(skin,Knot(0,.35f,.29f,.067f),Knot(-.045f,.381f,.59f,.041f),Knot(-.205f,.54f,.80f,.024f),Knot(-.255f,.697f,.683f,.009f));
                Curl(trim,Knot(0,.449f,-.16f,.029f),Knot(0,.621f,-.236f,.026f),Knot(.031f,.751f,-.397f,.021f),Knot(.05f,.699f,-.505f,.014f));
                Lantern(V(.05f,.595f,-.50f),.076f,0xFFE3A2);
                foreach(int s in Sides){
                    var p=V(s*.176f,.398f,-.30f);
                    Blade(p,p+V(s*.13f,.125f,.057f),p+V(s*.18f,.147f,.157f),V(.039f,0,.046f),.022f,0xDAB36B,0xFFF0B4);
                }

            }

            void BreachingWhale()
            {
                Paint(0x264568,0xEFE0C5,0x44748D,0x8EA8B1);
                Mantle(skin,belly,Section(-.82f,.42f,.06f,.06f),Section(-.72f,.43f,.266f,.20f),
                    Section(-.49f,.46f,.377f,.302f),Section(-.11f,.439f,.379f,.306f),
                    Section(.24f,.387f,.295f,.246f),Section(.49f,.287f,.159f,.124f),
                    Section(.72f,.231f,.048f,.053f));
                // Long pleated throat stretches back below the lips on either flank.
                Oval(0,.311f,-.446f,.345f,.210f,.381f,belly);
                foreach(int s in Sides){
                    Curl(0x34465A,Knot(0,.421f,-.822f,.014f),Knot(s*.193f,.399f,-.760f,.020f),
                        Knot(s*.313f,.365f,-.649f,.022f),Knot(s*.376f,.377f,-.448f,.018f),
                        Knot(s*.387f,.406f,-.329f,.007f));
                    for(int j=0;j<3;j++){float x=.083f+j*.074f;
                        Curl(0xB4AD9E,Knot(s*x,.275f,-.779f+j*.024f,.008f),Knot(s*(x+.036f),.151f+j*.019f,-.57f,.010f),
                            Knot(s*(x+.052f),.123f+j*.034f,-.37f,.007f));}
                    Blade(V(s*.242f,.388f,-.09f),V(s*.471f,.251f,.047f),V(s*.72f,.129f,.299f),
                        V(0,.041f,.14f),.055f,accent,0xA3B6B7);
                    Sail(new[]{V(0,.249f,.66f),V(s*.285f,.354f,.695f),V(s*.544f,.451f,.620f)},
                         new[]{V(0,.239f,.732f),V(s*.237f,.315f,.923f),V(s*.539f,.447f,.639f)},.029f,accent,belly,trim);
                    // High on the cheek, looking out past the lip in the three-quarter battle view.
                    var eye=V(s*.354f,.541f,-.498f);
                    Eye(mesh,eye,.078f,V(s*.82f,.30f,-.49f));
                    Curl(0x394E63,Knot(s*.330f,.586f,-.549f,.014f),Knot(s*.355f,.611f,-.505f,.017f),
                         Knot(s*.376f,.603f,-.460f,.008f));
                }
                Blade(V(0,.609f,.08f),V(0,.713f,.19f),V(0,.647f,.31f),V(0,0,.092f),.045f,accent,trim);

                for(int i=-2;i<=2;i++){
                    float z=.085f+.046f*Mathf.Abs(i);float h=.26f-.046f*Mathf.Abs(i);
                    var foot=V(i*.087f,.684f,z);
                    Disc(foot+Vector3.up*h*.5f,Vector3.up,.040f,h,0xB18A51,0xF2CE83);
                    Hoop(foot+Vector3.up*h,V(.042f,0,0),V(0,0,.042f),.009f,0xFFE1A2);
                }
                TurnSculpt(0,0,V(0,.37f,0),Quaternion.Euler(18,32,-8));
            }

            void HarbourKraken()
            {
                Paint(0xAD4F52,0xF5C69C,0x264F56,0xD8AA62);
                Oval(0,.542f,.035f,.243f,.32f,.19f,skin,-12);
                Oval(0,.331f,-.019f,.224f,.153f,.191f,skin);
                for(int i=0;i<8;i++){
                    float a=2*Mathf.PI*i/8+.12f;var r=V(Mathf.Cos(a),0,Mathf.Sin(a));var tangent=V(-r.z,0,r.x);
                    bool raised=i==0 || i==4;
                    var p=r*.14f+V(0,.362f,0);var elbow=r*(raised?.46f:.33f)+V(0,raised?.35f:.113f,0);
                    var tip=r*(raised?.39f:.48f)+tangent*(raised?.02f:.13f)+V(0,raised?.74f:.135f,0);
                    var hook=tip-r*.082f-tangent*.036f-V(0,.072f,0);
                    Curl(skin,Knot(p.x,p.y,p.z,.091f),Knot(elbow.x,elbow.y,elbow.z,.079f),
                        Knot(tip.x,tip.y,tip.z,.043f),Knot(hook.x,hook.y,hook.z,.010f));
                    for(int k=1;k<=3;k++){var bead=Vector3.Lerp(elbow,tip,k*.23f)-r*.037f+V(0,.011f,-.024f);
                        Oval(bead.x,bead.y,bead.z,.027f,.020f,.024f,belly);}}
                foreach(int s in Sides)Oval(s*.124f,.459f,-.156f,.065f,.024f,.036f,0x352B39,4,-s*28,s*13);
                var shaft=V(.10f,.799f,.094f);var rot=Quaternion.Euler(0,0,-24);
                int begin=mesh.v.Count,m=occluders.Count;
                Stem(shaft-V(0,.24f,0),shaft+V(0,.28f,0),.041f,accent);
                Hoop(shaft+V(0,.322f,0),V(.067f,0,0),V(0,.069f,0),.023f,trim);
                Stem(shaft+V(-.152f,.152f,0),shaft+V(.152f,.152f,0),.031f,accent);
                foreach(int s in Sides)Curl(accent,Knot(shaft.x,.559f,shaft.z,.050f),Knot(shaft.x+s*.163f,.598f,shaft.z,.049f),
                    Knot(shaft.x+s*.268f,.752f,shaft.z,.048f),Knot(shaft.x+s*.256f,.825f,shaft.z,.005f));
                TurnSculpt(begin,m,shaft,rot);
                Eyes(.114f,.465f,-.171f,.052f,true);
                for(int j=0;j<3;j++){
                    var p=V(0,.65f+j*.052f,-.126f+j*.023f);
                    Oval(p.x,p.y,p.z,.041f-j*.006f,.018f,.018f,0xF8BF85);
                }

            }
        }
    }
}
