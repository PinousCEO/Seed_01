using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            void EmberNewt()
            {
                Paint(0xAC4F30,0xFFD58C,0xE68530,0x4B3940);
                Mantle(skin,belly,Section(-.73f,.173f,.05f,.031f),Section(-.645f,.193f,.235f,.085f),
                    Section(-.47f,.235f,.303f,.146f),Section(-.29f,.20f,.22f,.106f),Section(-.13f,.183f,.154f,.099f),
                    Section(.075f,.198f,.256f,.144f),Section(.30f,.177f,.181f,.104f),Section(.45f,.131f,.069f,.044f));
                Curl(skin,Knot(0,.14f,.365f,.106f),Knot(.118f,.143f,.539f,.095f),Knot(.355f,.178f,.604f,.073f),
                    Knot(.482f,.223f,.453f,.054f),Knot(.464f,.258f,.277f,.034f),Knot(.405f,.284f,.187f,.007f));
                foreach(int s in Sides){
                    InsetEye(s,V(s*.230f,.302f,-.561f),.060f,true);
                    Curl(0x613E35,Knot(0,.169f,-.734f,.009f),Knot(s*.108f,.166f,-.700f,.011f),
                        Knot(s*.211f,.168f,-.652f,.012f),Knot(s*.275f,.190f,-.575f,.008f));
                    Oval(s*.070f,.271f,-.646f,.021f,.011f,.018f,trim);
                    for(int j=0;j<2;j++){
                        float z=j==0?-.225f:.211f;var p=V(s*(j==0?.408f:.37f),.058f,z-.081f);
                        Curl(skin,Knot(s*.14f,.188f,z,.066f),Knot(s*.323f,.107f,z+.06f,.068f),Knot(p.x,p.y,p.z,.042f));
                        for(int k=-1;k<=1;k++){
                            var tip=p+V(s*(.061f+.028f*k),-.01f,-.063f+.046f*k);
                            Stem(p,tip,.018f,accent);Oval(tip.x,tip.y,tip.z,.031f,.016f,.029f,belly);}}
                    for(int k=0;k<2;k++){
                        var p=V(s*.232f,.247f,-.45f+k*.104f);
                        Blade(p,p+V(s*.104f,.082f,.013f),p+V(s*(.201f-k*.027f),.085f,.092f),
                            V(0,.043f,.017f),.023f,0xEE8D36,0xFAD371);}
                }
                // The glow shows in the joints between three overlapping basalt kiln tiles.
                Oval(0,.292f,.115f,.221f,.151f,.257f,0xF2A046,-8);
                for(int i=0;i<3;i++){
                    float z=-.067f+i*.128f,w=i==1?.236f:.201f,y=i==1?.473f:.442f;
                    Plate(V(0,y,z+.03f),V(0,.033f,0),i==1?0x67484A:0x76534E,0xAA6B4D,trim,
                        V(-w*.73f,y-.060f,z-.056f),V(0,y-.032f,z-.080f),V(w*.73f,y-.06f,z-.056f),
                        V(w,y-.134f,z+.033f),V(w*.60f,y-.09f,z+.082f),V(0,y-.06f,z+.115f),
                        V(-w*.60f,y-.09f,z+.082f),V(-w,y-.134f,z+.033f));}
                // A ceramic kiln collar and a visible firebox lip give the back a working mouth.
                var vent=V(0,.465f,.14f);
                Disc(vent,Vector3.up,.135f,.072f,0x8F4731,0x543838);
                Hoop(vent+V(0,.039f,0),V(.125f,0,0),V(0,0,.125f),.023f,0xF5B764);
                Disc(vent+V(0,.043f,0),Vector3.up,.096f,.009f,0x764633,0x5F3431);
                Hoop(vent+V(0,.050f,0),V(.077f,0,0),V(0,0,.077f),.012f,0xFF992E);
                for(int k=-1;k<=1;k++)Stem(vent+V(k*.042f,.055f,-.061f),vent+V(k*.042f,.055f,.061f),.009f,0x845240);
                foreach(int s in Sides)Horn(V(s*.202f,.269f,-.471f),V(s*.286f,.343f,-.437f),V(s*.323f,.369f,-.356f),.049f,0xFAD18B);

            }

            void MoonStiltSpider()
            {
                Paint(0x423A62,0xCCB7C8,0xB29FCA,0x6F597C);
                Oval(0,.424f,-.178f,.153f,.107f,.158f,skin,-7);
                Oval(0,.518f,.123f,.18f,.18f,.217f,skin,-30);
                var front=V(0,.631f,.142f);
                foreach(int s in Sides){
                    Blade(front+V(s*.014f,-.11f,-.132f),front+V(s*.155f,.043f,.023f),front+V(s*.125f,.292f,.265f),
                        V(s*.084f,.041f,0),.038f,accent,0xEED4BB);
                    for(int k=0;k<4;k++){
                        float spread=(k-1.50f)*.17f,x=.414f+(k%2)*.098f;
                        var baseP=V(s*.09f,.454f,-.112f+.061f*k);
                        var knee=V(s*x,.611f+((k+1)%2)*.072f,spread+.034f);
                        var foot=V(s*(x+.174f),.031f,spread*1.85f+.009f);
                        Curl(skin,Knot(baseP.x,baseP.y,baseP.z,.034f),Knot(knee.x,knee.y,knee.z,.034f),
                            Knot((foot.x+knee.x)*.5f,.319f,(foot.z+knee.z)*.5f,.019f),Knot(foot.x,foot.y,foot.z,.004f));
                        Oval(knee.x,knee.y,knee.z,.036f,.038f,.040f,0xB9A7C2);}
                    for(int k=0;k<3;k++)JewelEye(V(s*(.037f+k*.037f),.453f+.023f*k,-.329f+.022f*k),.030f-.005f*k,0x47394F);
                    Horn(V(s*.072f,.372f,-.258f),V(s*.093f,.341f,-.338f),V(s*.04f,.294f,-.353f),.032f,0xD4BFAB);}
                Crescent(front+V(0,.206f,.15f),.124f,0xE8C78A);
                foreach(int s in Sides){
                    Eye(mesh,V(s*.082f,.471f,-.312f),.045f,V(s*.28f,.12f,-1));
                    Blade(V(s*.10f,.38f,-.246f),V(s*.18f,.315f,-.36f),V(s*.08f,.301f,-.422f),V(.037f,.018f,0),.024f,0xE4C995,Ivory);
                }

            }

            void GlassFan()
            {
                Paint(0x1D626A,0xB9D8B2,0x49998F,0xD4A45A);
                var fan=V(0,.285f,.16f);
                for(int i=-5;i<=5;i++){
                    float a=i*.251f,rank=Mathf.Abs(i)/5f;
                    var d=V(Mathf.Sin(a),Mathf.Cos(a),.13f);var side=V(Mathf.Cos(a),-Mathf.Sin(a),0);
                    var tip=fan+d*(1.12f-.105f*rank);
                    var spine=fan+d*.59f;
                    Blade(fan,spine+V(0,.074f,.11f),tip,side*.112f,.043f,i%2==0?0x367D87:0x378D78,0xA6C180);
                    var p=Vector3.Lerp(fan,tip,.865f)+V(0,.021f,-.01f);
                    Plate(p+V(0,0,-.024f),Vector3.back*.012f,0x23707B,trim,trim,
                        p+d*.083f,p+side*.061f,p-d*.085f,p-side*.061f);
                    Oval(p.x,p.y,p.z-.032f,.028f,.037f,.011f,0x303F72,0,0,-a*Mathf.Rad2Deg);}
                Oval(0,.312f,-.072f,.161f,.15f,.245f,skin,-15);
                Curl(skin,Knot(0,.343f,-.185f,.133f),Knot(.005f,.49f,-.256f,.086f),
                    Knot(.061f,.644f,-.254f,.056f),Knot(.082f,.742f,-.311f,.066f));
                Oval(.079f,.766f,-.338f,.084f,.078f,.10f,skin);
                Horn(V(.076f,.746f,-.387f),V(.081f,.737f,-.446f),V(.090f,.711f,-.492f),.040f,trim);
                foreach(int s in Sides){
                    JewelEye(V(.077f+s*.063f,.783f,-.38f),.024f,0x2A3441);
                    var foot=V(s*.092f,.042f,-.078f);
                    Curl(trim,Knot(s*.068f,.225f,-.080f,.026f),Knot(s*.080f,.127f,-.007f,.017f),Knot(foot.x,foot.y,foot.z,.015f));
                    for(int j=-1;j<=1;j++){
                        var tip=foot+V(j*.037f,-.009f,-.075f+.017f*Mathf.Abs(j));
                        Horn(foot,(foot+tip)*.5f,tip,.012f,trim);}}
                for(int k=-1;k<=1;k++){
                    var p=V(.077f+k*.053f,.922f+(k==0?.022f:0),-.275f);
                    Stem(V(.076f,.808f,-.303f),p,.008f,trim);Oval(p.x,p.y,p.z,.024f,.027f,.017f,accent);}
                for(int i=-2;i<=2;i++){
                    float a=i*.49f;var p=fan+V(Mathf.Sin(a)*.84f,Mathf.Cos(a)*.84f,.057f);
                    Gem(p-V(0,.065f,0),p+V(0,.070f,-.016f),.046f,0x7CD9D2);
                }

            }

            void SabreScorpion()
            {
                Paint(0x56536C,0xB5BBC1,0xABBEC2,0x536078);
                Mantle(skin,belly,Section(-.419f,.217f,.027f,.028f),Section(-.337f,.249f,.170f,.090f),
                    Section(-.157f,.267f,.212f,.139f),Section(.081f,.250f,.20f,.132f),Section(.302f,.235f,.106f,.086f),Section(.404f,.255f,.035f,.042f));
                foreach(int s in Sides){
                    for(int k=0;k<4;k++){
                        float z=-.19f+.118f*k;
                        Horn(V(s*.127f,.225f,z),V(s*.292f,.274f,z+.051f),V(s*(.373f+k*.009f),.042f,z+.086f),.033f,skin);}
                    JewelEye(V(s*.100f,.321f,-.327f),.036f,0x452E48);
                    JewelEye(V(s*.064f,.325f,-.355f),.024f,0x452E48);
                    float scale=s==1?1.30f:.80f;
                    var wrist=V(s*.37f,.277f+(s==1?.058f:0),-.32f);
                    Curl(skin,Knot(s*.136f,.247f,-.172f,.050f),Knot(s*.302f,.238f,-.235f,.060f),Knot(wrist.x,wrist.y,wrist.z,.053f));
                    Vector3 Claw(float x,float y,float z)=>wrist+V(s*x,y,z)*scale;
                    Plate(Claw(.051f,.059f,-.09f),Vector3.up*.048f,accent,0xE0D8C1,trim,
                        Claw(-.06f,0,.045f),Claw(.067f,.008f,.051f),Claw(.139f,.02f,-.035f),Claw(.112f,.035f,-.205f),
                        Claw(.044f,.062f,-.311f),Claw(.042f,.003f,-.134f),Claw(-.032f,0,-.083f));
                    Horn(Claw(-.02f,.006f,-.07f),Claw(-.069f,.042f,-.168f),Claw(-.001f,.081f,-.257f),.041f,accent);}
                for(int i=0;i<3;i++){
                    float z=-.09f+i*.116f,w=.200f-i*.012f,h=.409f-i*.011f;
                    Plate(V(0,h+.013f,z),Vector3.up*.023f,i==0?0x9DA8BB:0x8894A8,0xD6CCBB,trim,
                        V(-w,h-.085f,z-.034f),V(-.071f,h-.009f,z-.068f),V(.071f,h-.009f,z-.068f),
                        V(w,h-.085f,z-.034f),V(w*.92f,h-.090f,z+.033f),V(0,h-.008f,z+.076f),V(-w*.92f,h-.09f,z+.033f));}
                var tail=new[]{V(0,.241f,.29f),V(-.059f,.33f,.457f),V(-.128f,.524f,.48f),
                    V(-.172f,.736f,.391f),V(-.186f,.865f,.213f),V(-.175f,.861f,.031f)};
                for(int j=1;j<tail.Length;j++){
                    var a=tail[j-1];var b=tail[j];var d=b-a;float r=.086f-j*.005f;
                    Sweep(j%2==1?trim:accent,new[]{a,a+d*.24f,a+d*.78f,b},new[]{r*.66f,r,r*.94f,r*.68f},10);}
                Curl(0xDBC9A5,Knot(-.175f,.861f,.031f,.070f),Knot(-.185f,.804f,-.061f,.059f),
                    Knot(-.205f,.69f,-.089f,.030f),Knot(-.20f,.635f,-.051f,.005f));
                foreach(int s in Sides){
                    var p=V(s*.41f,.34f,-.391f);
                    Gem(p,p+V(s*.028f,.042f,-.080f),.045f,0x82CBD3);
                }

            }
        }
    }
}
