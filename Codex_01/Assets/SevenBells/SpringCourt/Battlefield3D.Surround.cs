using UnityEngine;

namespace SevenBells
{
    public sealed partial class Battlefield3D
    {
        // Set dressing lines the two shoulders and the horizon behind the last rank.
        void RegionalSurround(MB mesh,int region)
        {
            var trim=H(LightTones[region]);var deep=P.stoneDark;var face=P.stone;
            // A foreground accent and a distant group flank the authored scenery.
            // Stagger their depth so the rails and arches do not line up like fences.
            foreach(int i in new[]{1,4,7,12}){
                bool back=i<5;
                float side=i%2==0?1:-1;
                float x=back?midX+(i-2)*2.40f:side>0?maxX+1.34f:minX-1.45f;
                float z=back?maxZ+1.64f:Mathf.Lerp(minZ,maxZ,((i-5)/2+.4f)/4f);
                var o=new Vector3(x,Height(new Vector2(x,z)),z);
                float k=back?(i==1?.96f:1.20f):(i==7?.56f:.70f);
                Vector3 At(float a,float b,float c)=>o+k*new Vector3(a,b,c);
                void Block(float a,float b,float c,float w,float h,float d,Color col)
                    =>Bevel(mesh,At(a,b,c),k*new Vector3(w,h,d),col,trim,0,.055f*k);
                void Rod(Vector3 a,Vector3 b,float r,float end,Color col,int sides=8)=>Taper(mesh,a,b,k*r,k*end,col,sides);
                void Spire(float a,float c,float h,float r,Color col){
                    var foot=At(a,0,c);var mid=At(a+.06f*side,h*.69f,c);var tip=At(a+.19f*side,h,c+.07f);
                    Rod(foot,mid,r*.75f,r,col,6);Rod(mid,tip,r,0,Color.Lerp(col,trim,.46f),6);}
                void Ring(Vector3 center,float radius,int n,Color col,float thick,int teeth=0){
                    Vector3 Rim(float angle)=>center+k*radius*new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    for(int j=0;j<n;j++){float a=j*Mathf.PI*2/n;Rod(Rim(a),Rim(a+Mathf.PI*2/n),thick,thick,col,7);
                        if(teeth>0 && j%(n/teeth)==0)Rod(center,Rim(a),thick*.62f,thick*.56f,col,6);}}
                void Lamp(float a,float c,float h,Color bulb){
                    Rod(At(a,0,c),At(a,h,c),.12f,.085f,deep);Block(a,h,c,.48f,.09f,.43f,trim);
                    Rod(At(a,h+.04f,c),At(a,h+.45f,c),.18f,.22f,bulb,6);
                    Rod(At(a,h+.45f,c),At(a,h+.65f,c),.31f,.035f,deep,6);}
                switch(region){
                    case 1: // Ceramic kiln mouths and flues
                        float ht=.96f+.36f*(i%3);
                        Rod(At(0,0,0),At(0,ht,0),.56f,.46f,deep,8);
                        Rod(At(0,ht,0),At(0,ht+.11f,0),.52f,.52f,face,8);
                        Block(0,.46f,-.44f,.51f,.54f,.12f,H(0x502E2A));
                        for(int j=-1;j<=1;j++)Block(j*.13f,.39f,-.515f,.075f,.30f+j*.07f,.033f,H(0xFF843B));
                        Rod(At(.28f,ht,.05f),At(.28f,ht+.46f,.05f),.14f,.11f,face);break;
                    case 2: case 3: // Moon aqueduct and wind-eroded desert lintels
                        for(int s=-1;s<=1;s+=2){Block(s*.61f,.57f,0,.35f,1.16f,.57f,face);Block(s*.61f,1.19f,0,.49f,.14f,.68f,trim);}
                        Block(0,1.38f,0,1.78f,.29f,.67f,face);
                        if(region==2)Ring(At(0,1.87f,0),.31f,12,trim,.055f);
                        else{Block(-.28f,1.62f,.02f,.78f,.19f,.58f,trim);Spire(.91f,.26f,.57f,.20f,deep);}
                        break;
                    case 4:case 17:
                        for(int j=-1;j<=1;j++)Spire(j*.35f,j*.17f,(region==4?1.96f:1.35f)-Mathf.Abs(j)*.60f,.27f, j==0?trim:face);
                        if(region==17){Block(0,.16f,-.13f,1.22f,.19f,.47f,deep);Lamp(.59f,0,.65f,H(0xE6B269));}break;
                    case 5:
                        Block(0,.32f,0,1.48f,.62f,.83f,deep);Block(0,.70f,0,1.59f,.16f,.93f,face);
                        for(int j=-1;j<=1;j++)Rod(At(j*.39f-.11f,.03f,-.45f),At(j*.39f+.15f,.77f,-.48f),.069f,.044f,trim);break;
                    case 6:
                        Block(0,.76f,.18f,.22f,1.54f,.3f,deep);Ring(At(-.11f,1.13f,-.06f),.56f,16,trim,.084f,8);
                        Ring(At(.44f,.55f,-.10f),.28f,12,face,.074f,4);
                        Rod(At(-.12f,1.16f,-.21f),At(-.26f,.22f,-.21f),.034f,.04f,trim);break;
                    case 7:
                        Block(0,.86f,.20f,1.66f,1.73f,.24f,deep);
                        for(int j=0;j<3;j++)Block(0,j*.73f+.10f,0,1.79f,.12f,.66f,face);
                        for(int row=0;row<2;row++)for(int j=0;j<6;j++){
                            float h=.32f+.062f*((i+j*3+row)%5),a=-.64f+j*.25f,y=.17f+row*.73f;
                            Block(a,y+h*.5f,-.055f,.19f,h,.36f,j%3==0?H(0x774E53):j%3==1?H(0x42625E):H(0x8C684E));
                            Block(a,y+h*.28f,-.245f,.17f,.035f,.025f,trim);}break;
                    case 8:
                        for(int j=0;j<3;j++){Ring(At(j<2?(j-.5f)*.65f:0,j<2?.45f:1f,0),.38f,6,trim,.086f);}
                        break;
                    case 9:
                        for(int j=-2;j<=2;j++){
                            var fork=At(j*.24f,.50f+(.2f*Mathf.Abs(j)),0);var tip=At(j*.33f,1.3f-.14f*Mathf.Abs(j),.1f);
                            Rod(At(j*.15f,0,0),fork,.13f,.095f,face);Rod(fork,tip,.11f,.045f,trim);
                            Rod(fork,tip+new Vector3(.20f*k,-.14f*k,.06f*k),.084f,.030f,trim);}
                        break;
                    case 10: Lamp(0,0,.94f+.23f*(i%2),H(0xFFB455));Block(0,.13f,0,.76f,.24f,.71f,deep);break;
                    case 11:
                        for(int j=-1;j<=1;j+=2){
                            Rod(At(j*.68f,0,0),At(j*.68f,1.34f,0),.065f,.065f,trim);
                            Rod(At(j*.68f,1.34f,0),At(0,1.89f,0),.072f,.058f,trim);}
                        Block(0,.29f,0,1.36f,.50f,.56f,face);Spire(.06f,0,1.04f,.26f,H(0xB98BAE));break;
                    case 12:
                        for(int j=-1;j<=1;j+=2)Rod(At(j*.59f,0,0),At(j*.59f,1.17f,0),.07f,.065f,face);
                        Rod(At(0,1.16f,0),At(0,1.72f,0),.91f,.055f,i%2==0?H(0xB75C53):H(0x478888),4);
                        Block(.28f,.18f,.05f,.51f,.35f,.46f,deep);break;
                    case 13:
                        for(int j=-2;j<=2;j++)Block(j*.39f,.10f,0,.16f,.12f,.76f,face);
                        for(int j=-1;j<=1;j+=2)Block(0,.19f,j*.24f,2.38f,.10f,.085f,trim);
                        Block(.55f,.96f,0,.13f,1.63f,.14f,deep);Block(.31f,1.65f,0,.68f,.17f,.16f,H(0xC68553));
                        Lamp(-.49f,.07f,.63f,H(0xC9644C));break;
                    case 14:
                        Block(0,.22f,0,1.28f,.44f,.65f,face);
                        for(int j=-2;j<=2;j++)Rock(mesh,At(j*.20f,.52f+(j%2==0?.12f:0),0),k*Vector3.one*.24f,H(0xC45347));
                        break;
                    case 15:
                        Rod(At(0,0,.06f),At(0,1.26f,.06f),.42f,.23f,face);
                        for(int j=0;j<4;j++){float a=j*Mathf.PI*.5f+.45f;var end=At(Mathf.Cos(a)*.65f,1.17f+Mathf.Sin(a)*.65f,-.20f);Rod(At(0,1.17f,-.20f),end,.047f,.145f,trim,4);}break;
                    case 16:
                        Block(0,.16f,0,1.52f,.30f,.54f,deep);
                        for(int j=-3;j<=3;j++){float a=j*.35f;var tip=At(Mathf.Sin(a)*.84f,.34f+Mathf.Cos(a)*1.03f,0);
                            Rod(At(0,.26f,0),tip,.069f,.11f,j%2==0?trim:face,6);}break;
                    case 18:
                        for(int j=-1;j<=1;j+=2)Block(j*.64f,.79f,0,.14f,1.6f,.27f,deep);
                        Block(0,1.52f,0,1.49f,.18f,.31f,face);Block(0,.27f,0,1.4f,.19f,.36f,face);
                        for(int j=-3;j<=3;j++)Rod(At(j*.15f,.33f,-.015f),At(j*.15f,1.45f,-.015f),.021f,.021f,trim);
                        Rod(At(-.53f,.69f,-.09f),At(.58f,.96f,-.09f),.065f,.065f,H(0xBD829C));break;
                    case 19:
                        Rod(At(0,0,.05f),At(0,.68f,.05f),.32f,.14f,deep);
                        Ring(At(0,1.16f,0),.56f,24,trim,.046f);
                        Rod(At(-.45f,.76f,-.03f),At(.45f,1.58f,.03f),.045f,.045f,face);
                        Spire(0,0,1.20f,.17f,face);break;
                }
            }
        }
    }
}
