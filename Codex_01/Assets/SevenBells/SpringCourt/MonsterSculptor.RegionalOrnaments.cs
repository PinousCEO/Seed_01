using UnityEngine;

namespace SevenBells
{
    public static partial class MonsterSculptor
    {
        sealed partial class Creature
        {
            void Gem(Vector3 root,Vector3 tip,float radius,int color)
            {
                var axis=tip-root;
                Sweep(color,new[]{root,root+axis*.22f,root+axis*.65f,tip},new[]{radius*.62f,radius,radius*.88f,.002f},5);
            }

            void Shingles(float y,float z,int rows,int color,int edge)
            {
                for(int j=0;j<rows;j++)for(int i=-2;i<=2;i++){
                    float theta=i*.50f+(j%2==0?0:.07f);
                    var p=V(.21f*Mathf.Sin(theta),y-.19f*(1-Mathf.Cos(theta)),z+j*.107f);
                    var breadth=V(.080f*Mathf.Cos(theta),-.080f*Mathf.Sin(theta),0);
                    Leaf(p-V(0,0,.070f),p+V(.057f*Mathf.Sin(theta),-.035f,.157f),breadth,.043f,(j+i)%3==0?edge:color);}
            }

            void Crystals(float y,float z,int color)
            {
                for(int j=0;j<5;j++){
                    float a=j*2.4f;
                    var d=V(Mathf.Sin(a),0,Mathf.Cos(a));
                    float r=j==0?0:.131f;
                    var p=V(0,y,z)+d*r;
                    Gem(p,p+Vector3.up*(j==0?.32f:.21f)+d*.068f,.079f,j%2==0?color:trim);}
            }

            void Flower(Vector3 center,float radius,int petals,int color)
            {
                for(int i=0;i<petals;i++){
                    float a=i*2*Mathf.PI/petals;
                    var dir=V(Mathf.Sin(a),0,Mathf.Cos(a));var side=V(-dir.z,0,dir.x);
                    Leaf(center,center+dir*radius+Vector3.up*(radius*.28f),side*radius*.25f,radius*.16f,color);}
                Oval(center.x,center.y+.018f,center.z,radius*.25f,radius*.24f,radius*.25f,trim);
            }

            void Leaves(float y,float z,int count,int color)
            {
                for(int i=0;i<count;i++){
                    float a=i*2*Mathf.PI/count+.2f;var d=V(Mathf.Sin(a),0,Mathf.Cos(a));
                    var root=V(0,y,z);var tip=root+d*.255f+V(0,.176f+(i%2)*.074f,0);
                    Leaf(root,tip,V(-d.z,0,d.x)*.076f,.033f,color);
                    Stem(root+Vector3.up*.015f,Vector3.Lerp(root,tip,.77f)+Vector3.up*.017f,.009f,trim);}
            }

            void Flame(Vector3 p,float h)
            {
                var root=p;var mid=root+V(0,h*.40f,0);
                Horn(root,mid,root+V(.046f,h,.029f),h*.24f,0xF27037);
                Horn(root+V(0,0,-.037f),mid+V(.014f,-.019f,-.046f),root+V(.017f,h*.69f,-.034f),h*.15f,0xFFCE59);
            }

            void Crest(float y,float z,int color)
            {
                for(int i=-1;i<=1;i++){
                    var p=V(i*.043f,y,z);
                    Leaf(p,p+V(i*.083f,.20f-.039f*Mathf.Abs(i),.138f),V(.051f,0,0),.026f,color);}
            }

            void Gear(Vector3 p,float r)
            {
                Disc(p,Vector3.up,r,r*.30f,trim,accent);
                for(int i=0;i<8;i++){
                    float a=i*Mathf.PI*.25f;
                    Block(p+V(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r),V(r*.23f,r*.16f,r*.25f),trim,a*Mathf.Rad2Deg);}
                Disc(p+Vector3.up*r*.21f,Vector3.up,r*.50f,.028f,skin,belly);
                Disc(p+Vector3.up*r*.31f,Vector3.up,r*.19f,.025f,trim,trim);
            }

            void Bell(Vector3 p,float r)
            {
                Sweep(accent,new[]{p+Vector3.down*r*.33f,p,p+Vector3.up*r*.54f,p+Vector3.up*r*.82f},new[]{r,r*.79f,r*.69f,r*.30f},16);
                Disc(p-Vector3.up*r*.25f,Vector3.up,r*1.05f,r*.19f,trim,trim);
                Oval(p.x,p.y-r*.48f,p.z,r*.26f,r*.29f,r*.26f,trim);
                Hoop(p+Vector3.up*r*.96f,V(r*.25f,0,0),V(0,r*.26f,0),r*.08f,trim);
            }

            void Lantern(Vector3 p,float r,int glow)
            {
                Oval(p.x,p.y,p.z,r*.90f,r*1.05f,r*.90f,glow);
                foreach(int s in Sides){
                    Disc(p+Vector3.up*s*r*.82f,Vector3.up,r,r*.22f,trim,accent);
                    foreach(int k in Sides)Stem(p+V(s*r*.62f,-r*.76f,k*r*.62f),p+V(s*r*.62f,r*.76f,k*r*.62f),r*.10f,trim);}
                Hoop(p+Vector3.up*r,V(r*.47f,0,0),V(0,r*.53f,0),r*.09f,trim);
            }

            void Crown(Vector3 p,float r)
            {
                Disc(p,Vector3.up,r,.054f,trim,Brass);
                for(int j=0;j<6;j++){
                    float a=j*Mathf.PI/3;var at=p+V(r*.84f*Mathf.Sin(a),.017f,r*.84f*Mathf.Cos(a));
                    Gem(at,at+Vector3.up*(j%2==0?.13f:.088f),r*.26f,trim);}
                Oval(p.x,p.y+.023f,p.z-r,.038f,.033f,.015f,accent);
            }

            void Pearl(Vector3 p,float r)
            {
                Oval(p.x,p.y,p.z,r,r,r,0xF5DCD1);
                Oval(p.x-r*.26f,p.y+r*.42f,p.z-r*.80f,r*.23f,r*.13f,r*.080f,0xFFF9F0);
            }

            void Saddle(float y,float z)
            {
                Block(V(0,y,z),V(.192f,.035f,.197f),accent);
                foreach(int s in Sides)
                {
                    Oval(s*.206f,y-.067f,z,.033f,.108f,.149f,accent,0,0,s*10);
                    Block(V(s*.235f,y-.04f,z-.015f),V(.016f,.028f,.045f),trim);
                }
            }

            void Book(Vector3 p,float scale,bool massive=false)
            {
                var half=V(.195f,.058f,.245f)*scale;
                Block(p,half,Ivory);
                foreach(int s in Sides){
                    Block(p+Vector3.up*s*(half.y+.012f),V(half.x+.017f,.017f,half.z+.01f),accent);
                    for(int j=0;j<2;j++)Stem(p+V(s*(half.x-.022f),half.y+.037f,j==0?-half.z+.021f:half.z-.021f),
                        p+V(s*(half.x-.09f),half.y+.037f,j==0?-half.z+.021f:half.z-.021f),.011f,trim);}
                Block(p+Vector3.left*half.x,V(.025f,half.y+.02f,half.z),skin);
                if(massive)Hoop(p+Vector3.up*(half.y+.04f),V(.10f,0,0),V(0,0,.13f),.014f,trim);
            }

            void Spiral(Vector3 p,float radius,int color)
            {
                var path=new Vector3[38];var widths=new float[path.Length];
                for(int i=0;i<path.Length;i++){
                    float t=i/(float)(path.Length-1),a=t*Mathf.PI*3.8f;
                    path[i]=p+V(.014f*t,radius*t*Mathf.Sin(a),radius*t*Mathf.Cos(a));
                    widths[i]=.011f+.018f*t;}
                Sweep(color,path,widths);
            }

            void Crescent(Vector3 p,float r,int color)
            {
                const int count=16;var pts=new Vector3[count];var radii=new float[count];
                for(int i=0;i<count;i++){
                    float t=i/(float)(count-1),a=Mathf.Lerp(56,304,t)*Mathf.Deg2Rad;
                    pts[i]=p+V(r*Mathf.Cos(a),r*Mathf.Sin(a),0);
                    radii[i]=.006f+r*.29f*Mathf.Sin(t*Mathf.PI);}
                Sweep(color,pts,radii);
            }

            void Apples(float y,float z)
            {
                for(int j=0;j<4;j++){
                    float a=j*2.5f;var p=V(.152f*Mathf.Sin(a),y+(j%2)*.07f,z+.13f*Mathf.Cos(a));float r=.084f;
                    Oval(p.x,p.y,p.z,r,r*.92f,r,0xCE443B);
                    Stem(p+Vector3.up*.067f,p+V(.022f,.12f,.018f),.011f,0x63442B);
                    Leaf(p+V(.01f,.089f,0),p+V(.105f,.13f,.025f),V(0,0,.035f),.011f,0x88A440);}
            }

            void Coral(float y,float z)
            {
                foreach(int s in Sides){
                    var a=V(s*.126f,y,z);var b=a+V(s*.04f,.119f,0);
                    Horn(a,b,a+V(s*.10f,.247f,.036f),.044f,accent);
                    Horn(b,b+V(-s*.073f,.037f,.029f),b+V(-s*.085f,.116f,.046f),.033f,accent);
                    Horn(b,b+V(s*.081f,.021f,-.064f),b+V(s*.109f,.089f,-.09f),.028f,accent);}
            }

            void TentRoof(float y,float z)
            {
                Vector3 top=V(0,y+.27f,z),pole=V(0,y+.37f,z);
                Stem(V(0,y-.02f,z),pole,.018f,trim);
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI*.25f,b=(j+1)*Mathf.PI*.25f;
                    var left=V(.285f*Mathf.Sin(a),y,z+.29f*Mathf.Cos(a));
                    var right=V(.285f*Mathf.Sin(b),y,z+.29f*Mathf.Cos(b));
                    Flat(top,left,right,H(j%2==0?accent:belly));
                    Horn(left,Vector3.Lerp(left,right,.5f)-Vector3.up*.04f,right,.018f,trim);
                }
                Leaf(pole,pole+V(.13f,-.016f,0),V(0,.037f,0),.012f,accent);
            }

            void Pinwheel(Vector3 p,float r)
            {
                Stem(p-Vector3.up*r*1.4f,p,.023f,trim);
                for(int j=0;j<4;j++){
                    float a=j*Mathf.PI*.5f+.36f;
                    var d=V(Mathf.Cos(a),Mathf.Sin(a),0);var lateral=V(-d.y,d.x,0);
                    var corner=p+d*r+lateral*r*.37f;
                    Flat(p,corner,p+lateral*r*.44f+Vector3.back*.045f,H(j%2==0?accent:belly));
                    Flat(p,p+lateral*r*.44f+Vector3.back*.045f,corner,H(j%2==0?accent:belly));}
                Disc(p+Vector3.back*.022f,Vector3.forward,r*.16f,.044f,trim,trim);
            }

            void Spool(Vector3 p,float r)
            {
                Disc(p,Vector3.right,r,r*1.75f,accent,trim);
                foreach(int s in Sides)Disc(p+Vector3.right*s*r*.87f,Vector3.right,r*1.18f,.030f,trim,belly);
                for(int j=-2;j<=2;j++)Hoop(p+Vector3.right*j*r*.29f,V(0,r,0),V(0,0,r),.010f,belly);
            }

            void Star(Vector3 p,float r,int color)
            {
                for(int i=0;i<5;i++){
                    float a=i*2*Mathf.PI/5;
                    var u=V(Mathf.Sin(a),Mathf.Cos(a),0);
                    Leaf(p-u*r*.16f,p+u*r,V(u.y,-u.x,0)*r*.25f,.017f,color);}
            }
        }
    }
}
