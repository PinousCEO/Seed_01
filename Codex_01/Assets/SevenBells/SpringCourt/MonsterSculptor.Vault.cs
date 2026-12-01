using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        // Treasury creatures. All five face down the lane (-Z).
        internal static Mesh VaultGuard(int kind)
        {
            var b=new B();
            Color gold=H(0xe5ae48), bronze=H(0x784821), iron=H(0x253334), jade=H(0x147758);
            Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
            void Shell(Vector3 at,Vector3 radii,Color top,Color bottom,float yaw=0)=>
                Ellipsoid(b,at,radii,top,bottom,Quaternion.Euler(0,yaw,0));
            void Joint(Vector3 a,Vector3 knee,Vector3 tip,float width)=>
                Tube(b,new[]{a,knee,tip},new[]{width,width*.72f,width*.21f},new[]{bronze,gold,iron});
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
            if(kind==0)
            {
                // A honey snail carries its hoard like a spiral shell.
                Shell(P(0,.16f,.015f),P(.26f,.16f,.46f),cream,amber);
                Shell(P(0,.27f,-.30f),P(.235f,.185f,.175f),cream,amber);
                Shell(P(0,.37f,.12f),P(.30f,.325f,.315f),gold,bronze);
                var spiral=new Vector3[35];var radii=new float[35];
                for(int i=0;i<35;i++){
                    float a=i*.29f,r=.255f*(1-i/39f);
                    spiral[i]=P(Mathf.Cos(a)*r,.59f+.052f*(1-r/.255f),.10f+Mathf.Sin(a)*r);
                    radii[i]=.037f-i*.0005f;
                }
                Tube(b,spiral,radii,amber);
                for(int side=-1;side<=1;side+=2)
                    Joint(P(side*.12f,.35f,-.34f),P(side*.14f,.43f,-.37f),P(side*.16f,.49f,-.40f),.033f);
                Face(.49f,-.405f,.16f,.068f);
            }
            else if(kind==1)
            {
                Shell(P(0,.36f,.01f),P(.13f,.135f,.32f),amber,bronze);
                for(int side=-1;side<=1;side+=2){
                    Shell(P(side*.27f,.44f,-.02f),P(.19f,.047f,.305f),H(0x9bd6d0),jade,-side*43);
                    Shell(P(side*.21f,.397f,.21f),P(.14f,.039f,.18f),cream,gold,side*18);
                    Shell(P(side*.32f,.478f,-.035f),P(.071f,.019f,.11f),gold,amber,-side*43);
                    Joint(P(side*.06f,.43f,-.25f),P(side*.14f,.54f,-.34f),P(side*.18f,.55f,-.40f),.026f);
                }
                Face(.40f,-.25f,.083f,.074f);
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
                Shell(P(0,.29f,.10f),P(.34f,.23f,.43f),amber,bronze);
                for(int side=-1;side<=1;side+=2){
                    for(int i=0;i<3;i++){
                        float z=(i-1)*.205f;
                        Joint(P(side*.25f,.25f,z),P(side*.405f,.18f,z+.04f),P(side*.48f,.038f,z-.08f),.066f);
                    }
                    Shell(P(side*.145f,.40f,.15f),P(.176f,.181f,.34f),jade,bronze,-side*5);
                    Shell(P(side*.16f,.56f,.14f),P(.05f,.018f,.095f),gold,amber,-side*18);
                    Joint(P(side*.095f,.28f,-.40f),P(side*.38f,.33f,-.54f),P(side*.32f,.63f,-.82f),.089f);
                }
                Shell(P(0,.32f,-.27f),P(.265f,.179f,.198f),cream,amber);
                Face(.416f,-.367f,.145f,.071f);
                for(int i=-1;i<=1;i++)
                    Joint(P(i*.11f,.47f,-.12f),P(i*.14f,.59f,-.13f),P(i*.16f,.72f-.06f*Mathf.Abs(i),-.10f),.062f);
            }
            return Finish(b,BellBattle.VaultGuardNames[kind]);
        }
    }
}
