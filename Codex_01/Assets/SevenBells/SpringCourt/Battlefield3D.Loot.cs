using UnityEngine;

namespace SevenBells
{
    public sealed partial class Battlefield3D
    {
        // Models use a local Y-up axis. The faces, milled edge and raised star are geometry.
        internal static Mesh TreasureModel(int slot)
        {
            var m=new MB();
            Color Ink(int hex){
                var c=H(hex);
                return QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c;
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int hex)
                =>Quad(m,a,b,c,d,Vector3.Cross(b-a,c-a),Ink(hex));
            void Band(int sides,float r,float y,float top,float height,int tint,int accent=0)
            {
                Vector3 Edge(int n,float rad,float h){
                    float angle=n*(2*Mathf.PI/sides);
                    return new Vector3(rad*Mathf.Cos(angle),h,rad*Mathf.Sin(angle));
                }
                for(int i=0;i<sides;i++){
                    var a=Edge(i,r,y);var b=Edge(i+1,r,y);
                    var c=Edge(i+1,top,height);var d=Edge(i,top,height);
                    int color=accent!=0 && i%2==0?accent:tint;
                    if(r==0)Face(d,c,a,a,color);
                    else Face(b,a,d,c,color);
                }
            }
            if(slot==0){
                Band(24,0,-.106f,.44f,-.106f,0xe09220);
                Band(24,.44f,-.106f,.5f,-.063f,0xffc43d);
                Band(24,.5f,-.063f,.5f,.062f,0xb75b0f,0xfba920);
                Band(24,.5f,.062f,.445f,.112f,0xffea6b);
                Band(24,.445f,.112f,.374f,.112f,0xffcf29);
                Band(24,.374f,.112f,.338f,.07f,0xbe580d);
                Band(24,.338f,.07f,0,.07f,0xef900b);
                Vector3 Tip(int i){
                    float a=(i-2.5f)*Mathf.PI/5;
                    return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(i%2==0?.315f:.174f)+Vector3.up*.095f;
                }
                for(int i=0;i<10;i++){
                    var a=Tip(i);var b=Tip(i+1);
                    Face(b,a,Vector3.up*.15f,Vector3.up*.15f,i%2==0?0xfff8b5:0xffdb43);
                }
            }else if(slot==1){
                Band(6,0,-.33f,.50f,-.05f,0x78229d,0xa53cd2);
                Band(6,.50f,-.05f,.48f,.10f,0x912db8,0xcf72fc);
                Band(6,.48f,.10f,.32f,.29f,0xd687fe,0xf4bfff);
                Band(6,.32f,.29f,0,.30f,0xb050de);
                var tip=Vector3.up*.314f;
                Vector3 At(float x,float z)=>tip+new Vector3(x,0,z);
                Face(At(-.21f,0),At(0,.08f),At(.21f,0),At(0,-.08f),0xffecff);
                Face(At(-.075f,0),At(0,.24f),At(.075f,0),At(0,-.24f),0xffecff);
            }else{
                // A brass-bound chest marks the equipment. Its actual sprite is revealed on pickup.
                void Box(float x,float y,float z,float w,float h,float depth,int hex){
                    Vector3 p=new Vector3(x,y,z);
                    var a=Vector3.right*(w*.5f);var b=Vector3.up*(h*.5f);var c=Vector3.forward*(depth*.5f);
                    Face(p-a+b-c,p-a+b+c,p+a+b+c,p+a+b-c,hex);
                    Face(p-a-b-c,p-a+b-c,p+a+b-c,p+a-b-c,hex);
                    Face(p+a-b+c,p+a+b+c,p-a+b+c,p-a-b+c,hex);
                    Face(p-a-b+c,p-a+b+c,p-a+b-c,p-a-b-c,hex);
                    Face(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c,hex);
                    Face(p+a-b-c,p+a-b+c,p-a-b+c,p-a-b-c,hex);
                }
                Box(0,-.097f,0,.91f,.43f,.64f,0x12686a);
                Box(0,.218f,0,.94f,.25f,.67f,0x27b4a7);
                Box(0,.09f,0,.98f,.082f,.71f,0xffb833);
                Box(0,-.286f,0,.94f,.07f,.67f,0xed9121);
                for(int i=-1;i<=1;i+=2)Box(.323f*i,.04f,0,.098f,.666f,.71f,0xffce51);
                Box(0,.191f,-.35f,.25f,.32f,.12f,0xffeb88);
                Box(0,.21f,-.416f,.092f,.133f,.023f,0x623314);
                Box(0,.365f,0,.22f,.044f,.25f,0xffe27a);
            }
            var mesh=new Mesh{name=slot==0?"Gold medallion":slot==1?"Rune crystal":"Treasure chest"};
            mesh.SetVertices(m.v);mesh.SetColors(m.c);mesh.SetNormals(m.n);mesh.SetUVs(0,m.uv);
            mesh.SetTriangles(m.t,0);mesh.RecalculateBounds();
            return mesh;
        }
    }
}
