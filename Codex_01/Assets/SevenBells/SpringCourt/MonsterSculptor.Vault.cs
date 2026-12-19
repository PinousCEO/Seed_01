using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        // Treasury creatures. All five face down the lane (-Z).
        internal static Mesh VaultGuard(int kind) => VaultGuard(kind,out _);

        internal static Mesh VaultGuard(int kind,out RangeInt tailVertices)
        {
            tailVertices=default;
            var b=new B();
            Color gold=H(0xe5ae48), bronze=H(0x784821), iron=H(0x253334), jade=H(0x147758);
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            void Shell(Vector3 at,Vector3 radii,Color top,Color bottom,float yaw=0)=>
                Ellipsoid(b,at,radii,top,bottom,Quaternion.Euler(0,yaw,0));
            var cream=H(0xffdb95);var amber=H(0xeaa03a);var moss=H(0x668958);
            var look=P(.02f,.69f,-.78f);
            void Feet(float spread,float back)
            {
                foreach(int side in new[]{-1,1})
                foreach(float z in new[]{-.20f,back})
                    Shell(P(side*spread,.098f,z),P(.11f,.09f,.15f),cream,amber,side*18);
            }
            void Face(float y,float z,float spread,float size)
            {
                foreach(int side in new[]{-1,1})
                {
                    Eye(b,P(side*spread,y,z),size,look);
                    Shell(P(side*(spread+.040f),y-.059f,z-.009f),P(.046f,.022f,.033f),H(0xe8967a),amber);
                }
            }
            void MintCoin(Vector3 at,Vector3 axis,float radius)
            {
                axis.Normalize();
                Cylinder(b,at,axis,radius,.083f,bronze,gold);
                Cylinder(b,at+axis*.045f,axis,radius*.78f,.016f,amber,gold);
                var p=at+axis*.059f;
                Shell(p,P(radius*.20f,.018f,radius*.20f),bronze,bronze,45);
            }
            Color fur=H(0xda863b), shade=H(0xa45c36), milk=H(0xffdfa2), pink=H(0xe89b8c);
            Color teal=H(0x358b86), darkTeal=H(0x235a58), cocoa=H(0x443832);
            void ButtonEyes(float y,float z,float spread,float size)
            {
                foreach(int side in new[]{-1,1}){
                    var eye=P(side*spread,y,z);
                    Shell(eye,P(size*.79f,size,size*.75f),cocoa,H(0x302a30));
                    Shell(eye+P(-size*.22f,size*.32f,-size*.59f),Vector3.one*size*.25f,Color.white,cream);
                }
            }
            void Key(Vector3 centre,float scale)
            {
                var hoop=new Vector3[13];var widths=new float[13];
                for(int j=0;j<hoop.Length;j++){
                    float angle=j*Mathf.PI/6;
                    hoop[j]=centre+scale*P(Mathf.Cos(angle)*.061f,Mathf.Sin(angle)*.061f,0);
                    widths[j]=.016f*scale;
                }
                Tube(b,hoop,widths,gold);
                var stem=centre+scale*P(0,-.19f,0);
                Tube(b,new[]{centre+scale*P(0,-.05f,0),stem,stem+scale*P(.054f,0,0)},
                    new[]{.018f*scale,.019f*scale,.016f*scale},gold);
            }
            if(kind==0)
            {
                Shell(P(0,.235f,.065f),P(.272f,.219f,.285f),fur,shade);
                Shell(P(0,.354f,-.14f),P(.246f,.209f,.206f),fur,amber);
                foreach(int side in new[]{-1,1}){
                    var ear=P(side*.178f,.497f,-.115f);
                    Shell(ear,P(.086f,.091f,.052f),fur,shade);
                    Shell(ear+P(0,.006f,-.038f),P(.055f,.058f,.016f),pink,pink);
                    Shell(P(side*.152f,.301f,-.30f),P(.104f,.094f,.09f),milk,cream);
                    Shell(P(side*.158f,.078f,-.12f),P(.094f,.068f,.111f),milk,amber);
                }
                Shell(P(0,.32f,-.343f),P(.039f,.029f,.029f),pink,shade);
                ButtonEyes(.406f,-.305f,.114f,.041f);
                MintCoin(P(0,.165f,-.26f),P(0,.36f,-1),.115f);
                foreach(int side in new[]{-1,1})Shell(P(side*.105f,.188f,-.272f),P(.056f,.055f,.06f),milk,amber);
            }
            else if(kind==1)
            {
                Shell(P(0,.236f,.056f),P(.19f,.188f,.233f),H(0xc99868),milk);
                Shell(P(0,.354f,-.13f),P(.178f,.16f,.168f),H(0xae7755),cream);
                Shell(P(0,.30f,-.22f),P(.137f,.103f,.10f),milk,cream);
                foreach(int side in new[]{-1,1}){
                    Ellipsoid(b,P(side*.15f,.26f,.083f),P(.07f,.116f,.199f),shade,fur,Quaternion.Euler(-12,side*13,side*11));
                    Shell(P(side*.074f,.047f,-.02f),P(.047f,.035f,.083f),gold,amber);
                    Shell(P(side*.05f,.244f,.293f),P(.059f,.038f,.178f),shade,fur,-side*12);
                }
                ButtonEyes(.397f,-.251f,.098f,.034f);
                Tube(b,new[]{P(0,.339f,-.269f),P(0,.326f,-.338f),P(0,.32f,-.365f)},
                    new[]{.054f,.030f,.004f},amber);
                Key(P(.013f,.28f,-.337f),.85f);
            }
            else if(kind==2 || kind==4)
            {
                bool frog=kind==2;
                Feet(frog?.255f:.30f,.23f);
                Shell(P(0,.24f,.05f),P(.30f,.22f,.35f),frog?moss:jade,iron);
                Shell(P(0,.25f,-.31f),P(frog?.27f:.17f,.15f,.17f),frog?moss:cream,amber);
                Face(.355f,-.36f,frog?.17f:.105f,.066f);
                if(frog){
                    Shell(P(0,.40f,.17f),P(.215f,.20f,.21f),H(0xba6659),bronze);
                    Cylinder(b,P(0,.55f,.17f),Vector3.up,.12f,.082f,bronze,cream);
                    MintCoin(P(0,.60f,.17f),Vector3.up,.09f);
                }else{
                    Shell(P(0,.34f,.095f),P(.36f,.245f,.355f),gold,bronze);
                    Shell(P(0,.39f,.095f),P(.316f,.229f,.32f),moss,jade);
                    MintCoin(P(0,.604f,.095f),Vector3.up,.128f);
                }
            }
            else
            {
                // Sitting tabby: broad cheeks, striped tail, guild neckerchief and its vault key.
                Shell(P(0,.325f,.10f),P(.319f,.299f,.319f),fur,shade);
                Shell(P(0,.289f,-.092f),P(.237f,.232f,.179f),milk,cream);
                foreach(int side in new[]{-1,1}){
                    Shell(P(side*.22f,.133f,.086f),P(.135f,.133f,.197f),fur,shade);
                    Shell(P(side*.157f,.134f,-.177f),P(.093f,.14f,.108f),fur,shade);
                    Shell(P(side*.159f,.067f,-.224f),P(.097f,.061f,.12f),milk,cream);
                }
                // A rounded upright tail keeps its silhouette outside the haunch in the boss camera.
                const int rings=23;
                var tail=new Vector3[rings];var widths=new float[rings];var stripes=new Color[rings];
                Vector3 a=P(.19f,.20f,.23f),bend=P(.48f,.23f,.28f),upright=P(.395f,.66f,.23f),top=P(.53f,.70f,.16f);
                for(int j=0;j<rings;j++){
                    float distance=j/(float)(rings-1);
                    if(j<=16){
                        float t=j/16f,u=1-t;
                        tail[j]=u*u*u*a+3*u*u*t*bend+3*u*t*t*upright+t*t*t*top;
                    }else{
                        float t=(j-16)/6f,u=1-t;
                        tail[j]=u*u*top+2*u*t*P(.612f,.727f,.13f)+t*t*P(.635f,.636f,.092f);
                    }
                    widths[j]=Mathf.Lerp(.084f,.060f,distance);
                    stripes[j]=j>=20?milk:j%7>=4?shade:amber;
                }
                int tailStart=b.v.Count;
                Tube(b,tail,widths,stripes,Vector3.forward);
                tailVertices=new RangeInt(tailStart,b.v.Count-tailStart);
                Shell(P(0,.471f,-.147f),P(.234f,.086f,.189f),teal,darkTeal);
                Tube(b,new[]{P(-.11f,.446f,-.245f),P(-.09f,.37f,-.268f),P(-.047f,.302f,-.271f)},
                    new[]{.074f,.057f,.005f},teal);
                Key(P(.073f,.373f,-.266f),.78f);
                Shell(P(0,.612f,-.16f),P(.296f,.239f,.234f),fur,shade);
                foreach(int side in new[]{-1,1}){
                    // The triangular ear is a soft tapered cone with an inset coral face.
                    Ellipsoid(b,P(side*.178f,.783f,-.119f),P(.118f,.065f,.096f),fur,shade,Quaternion.identity);
                    Tube(b,new[]{P(side*.17f,.768f,-.12f),P(side*.207f,.85f,-.13f),P(side*.238f,.943f,-.124f)},
                        new[]{.11f,.071f,.007f},fur);
                    Tube(b,new[]{P(side*.185f,.799f,-.198f),P(side*.216f,.85f,-.184f),P(side*.234f,.90f,-.155f)},
                        new[]{.047f,.030f,.005f},pink);
                    Shell(P(side*.062f,.561f,-.356f),P(.092f,.066f,.067f),milk,cream);
                    Shell(P(side*.198f,.574f,-.316f),P(.04f,.022f,.023f),pink,fur);
                }
                for(int j=-1;j<=1;j++)
                    Tube(b,new[]{P(j*.076f,.822f,-.256f),P(j*.074f,.789f,-.306f),P(j*.064f,.746f,-.343f)},
                        new[]{.018f,.017f,.004f},shade);
                ButtonEyes(.664f,-.356f,.128f,.051f);
                Shell(P(0,.591f,-.412f),P(.040f,.025f,.024f),pink,shade);
                foreach(int side in new[]{-1,1}){
                    Tube(b,new[]{P(0,.576f,-.419f),P(side*.019f,.554f,-.423f),P(side*.043f,.555f,-.424f)},
                        new[]{.005f,.007f,.004f},cocoa);
                }
            }
            return Finish(b,BellBattle.VaultGuardNames[kind]);
        }
    }
}
