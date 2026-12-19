using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Landmarks use the original illustrator's 1086 x 1448 coordinates, under
    // the same crop as the mill. No extra render textures or particle objects.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class VillageAccents : MaskableGraphic
    {
        int chapters,water;
        Color thread;
        internal static readonly Color32 SilkBlue=new(46,53,131,255);
        float nextFrame;
        bool river,shade,spring,afloat,wheelWake;
        Vector2 wheelContact;
        internal float Horizon {get;set;}
        float lamplight=-1;
        internal void SetLamp(float light)
        {
            if(Mathf.Abs(lamplight-light)<.005f)return;
            lamplight=light;SetVerticesDirty();
        }
        float ferryX,ferryY;
        internal void SetSpring(){spring=true;SetVerticesDirty();}
        internal void SetShade(){shade=true;SetVerticesDirty();}
        internal void Ferry(bool show,float x,float y)
        {
            if(afloat!=show || (!GuildSettings.Motion && x!=ferryX))SetVerticesDirty();
            afloat=show;ferryX=x;ferryY=y;
        }
        internal void SetWheel(Vector2 center,bool shadow)
        {
            wheelContact=center;wheelWake=!shadow;raycastTarget=false;
            SetVerticesDirty();
        }
        internal void SetRiver(){river=true;SetVerticesDirty();}
        VertexHelper mesh;
        Rect area;
        static readonly Color Gold=new Color32(255,207,104,255), Walnut=new Color32(93,52,32,255);
        bool detail;
        internal void Set(int progress,int level,Color trim)
        {
            detail=name=="Detail";chapters=progress;water=level;thread=trim;
            SetVerticesDirty();
        }
        void Update()
        {
            if(!GuildSettings.Motion || (!river && !spring && !wheelWake && chapters==0 && water==0) || Time.unscaledTime<nextFrame)return;
            nextFrame=Time.unscaledTime+.05f;
            SetVerticesDirty();
        }
        int Point(float x,float y,Color tint)
        {
            int index=mesh.currentVertCount;
            mesh.AddVert(new Vector3(area.xMin+x*area.width/1086,area.yMax-y*area.height/1448,0),tint,Vector2.zero);
            return index;
        }
        void Ellipse(float x,float y,float w,float h,Color center,Color edge,int steps=14)
        {
            int p=Point(x,y,center);
            for(int i=0;i<=steps;i++){
                float a=i*2*Mathf.PI/steps;
                Point(x+Mathf.Cos(a)*w,y+Mathf.Sin(a)*h,edge);
                if(i>0)mesh.AddTriangle(p,p+i,p+i+1);
            }
        }
        void Line(Vector2 a,Vector2 b,float half,Color tint)
        {
            var n=Vector2.Perpendicular((b-a).normalized)*half;
            int k=Point(a.x+n.x,a.y+n.y,tint);
            Point(b.x+n.x,b.y+n.y,tint);Point(b.x-n.x,b.y-n.y,tint);Point(a.x-n.x,a.y-n.y,tint);
            mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
        }
        static Color Clear(Color tint){tint.a=0;return tint;}
        void Light(float x,float y,float size,float a)
        {
            var tint=new Color(1,.8f,.28f,a);
            Ellipse(x,y,size,size,tint,Clear(tint),24);
        }
        void Lily(float x,float y,float scale,float time)
        {
            x+=Mathf.Sin(time*.72f)*2;y+=Mathf.Sin(time)*1.8f;
            var dark=new Color32(32,97,88,250);
            Ellipse(x,y+6,34*scale,14*scale,dark,Clear(dark));
            Ellipse(x,y,26*scale,11*scale,new Color32(162,213,71,255),new Color32(51,119,55,255));
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                Ellipse(x+Mathf.Cos(a)*10*scale,y+(Mathf.Sin(a)*6-6)*scale,6*scale,7*scale,Color.white,new Color32(248,154,148,255),8);
            }
            Ellipse(x,y-7*scale,6*scale,4*scale,Color.white,Gold,9);
        }
        void Post(float x,float y)
        {
            var a=new Vector2(x,y);var b=a+Vector2.up*104;
            Ellipse(x+10,y+104,27,9,new Color(0,.13f,0,.44f),Color.clear);
            Line(a,b,6,Walnut);Line(a,b,4,new Color32(179,100,45,255));Line(a+Vector2.left*2,b+Vector2.left*2,1,new Color32(245,175,80,255));
            Ellipse(x,y,10,10,Gold,Walnut);Ellipse(x-2,y-3,6,6,Color.white,Gold);
        }
        static Vector2 Rope(float p)=>new(340+377*p,453-61*p+Mathf.Sin(p*Mathf.PI)*61);
        void Bunting(float time)
        {
            Post(340,453);Post(717,392);
            for(int i=0;i<28;i++)Line(Rope(i/28f),Rope((i+1)/28f),2,Walnut);
            for(int i=0;i<9;i++){
                float t=(i+1)*.1f;
                var a=Rope(t-.04f);var b=Rope(t+.04f);
                var tip=Rope(t)+new Vector2(5+Mathf.Sin(time*1.9f-i*.56f)*5,42);
                var cloth=i%3==1?Gold:thread;
                int v=Point(a.x,a.y,Walnut);Point(b.x,b.y,Walnut);Point(tip.x,tip.y,Walnut);
                mesh.AddTriangle(v,v+1,v+2);
                v=Point(a.x+2,a.y+1,Color.Lerp(cloth,Color.white,.23f));Point(b.x-2,b.y+2,cloth);Point(tip.x,tip.y-5,cloth);
                mesh.AddTriangle(v,v+1,v+2);
                Line(a,b,1.8f,Gold);
                if(thread==(Color)SilkBlue && i%3!=1){
                    var center=Vector2.Lerp((a+b)*.5f,tip,.36f);
                    Line(center-Vector2.right*6,center+Vector2.right*6,1.5f,Gold);
                    Line(center-Vector2.up*8,center+Vector2.up*8,1.5f,Gold);
                    Ellipse(center.x,center.y,3.5f,3.5f,Color.white,Gold,8);
                }
            }
        }
        void Spring(float time)
        {
            // Distant chimneys are in the stretchable top strip of the painting.
            for(int flue=0;flue<3;flue++)
            {
                float baseX=flue==0?-19:flue==1?332:598;
                float baseY=-Horizon+(Horizon+68)*(flue==0?.59f:flue==1?.44f:.33f);
                for(int n=0;n<7;n++)
                {
                    float u=Mathf.Repeat(.37f*time+n/7f+.32f*flue,1);
                    float s=11+22*u;
                    float x=baseX+u*(36+18*Mathf.Sin(2.5f*time-5*u+flue));
                    var mist=new Color(1,.98f,.90f,.56f*Mathf.Sin(Mathf.PI*u));
                    Ellipse(x,baseY-u*114,s,s*1.22f,mist,Clear(mist));
                }
            }
            // A crosswind carries blossoms off both banks. The near petals turn
            // faster and travel further than the small ones beyond the square.
            for(int i=0;i<16;i++)
            {
                float phase=i*2.4f;
                float p=Mathf.Repeat(time*(.048f+.005f*(i%6))+i*.618f,1);
                float a=time*1.7f+phase;
                float x=1460*Mathf.Repeat(i*.731f,1)-220+218*p+67*Mathf.Sin(a*.53f);
                float y=-106+1450*p+24*Mathf.Cos(a);
                float size=(5+i%6)*Mathf.Min(1,5*Mathf.Min(p,1-p));
                var axis=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*size;
                var side=Vector2.Perpendicular(axis)*(.12f+.50f*Mathf.Abs(Mathf.Cos(2.12f*a)));
                var rose=new Color32(255,132,165,230);
                var peach=new Color32(255,235,224,248);
                int k=Point(x-axis.x,y-axis.y,rose);
                Point(x+side.x,y+side.y,rose);
                Point(x+axis.x,y+axis.y,peach);
                Point(x-side.x,y-side.y,Color.white);
                mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
            }
            for(int i=0;i<2;i++)
            {
                float a=time*1.17f+i*2.35f;
                float x=(i%2==0?177:873)+62*Mathf.Cos(a*.69f)+15*Mathf.Sin(a*2.2f);
                float y=517+i*145+39*Mathf.Sin(a)+9*Mathf.Cos(a*3.7f);
                float span=3+7*Mathf.Abs(Mathf.Sin(time*10+i));
                Light(x,y,23,.26f);
                for(int side=-1;side<=1;side+=2)
                {
                    Ellipse(x+side*span,y-5,span,8,Color.white,Gold,8);
                    Ellipse(x+side*span*.6f,y+4,span*.65f,5,Gold,new Color32(255,148,65,255),8);
                }
                Ellipse(x,y,2,5,Walnut,Walnut,6);
            }
        }
        // The two feet of the near trestle break the surface just ahead of the paddles.
        void WheelWake(float t)
        {
            var mid=wheelContact;
            if(!wheelWake){
                var deep=new Color(.005f,.15f,.22f,.83f);
                Ellipse(mid.x-5,mid.y+4,93,30,deep,Clear(deep),24);
                Ellipse(mid.x+36,mid.y+26,57,16,deep,Clear(deep),22);
                return;
            }
            for(int i=0;i<14;i++){
                float u=Mathf.Repeat(t*.74f+i*.618f,1);
                var origin=(i%3) switch {
                    0=>new Vector2(-5,33),1=>new Vector2(79,5),_=>new Vector2(-34,8)
                };
                var p=mid+origin+new Vector2(-51*u,13*u+5*Mathf.Sin(i*1.51f));
                var half=new Vector2(1,-.26f)*(6+9*u);
                Line(p-half,p+half,1.85f,new Color(.78f,1,1,.83f*Mathf.Sin(u*Mathf.PI)));
            }
        }
        void Wake(float time)
        {
            Ellipse(ferryX+5,ferryY+9,85,17,new Color(0,.25f,.32f,.78f),Color.clear);
            for(int i=0;i<9;i++)
            {
                float p=Mathf.Repeat(time*.95f+i*.618f,1);
                float x=ferryX-41+154*p;
                float y=ferryY+14-36*p*p+Mathf.Sin(i*3.1f+p*4)*8+(i%2==0?0:14);
                var step=new Vector2(1,-.3f)*(5+i%4*4);
                var at=new Vector2(x,y);
                Line(at-step,at+step,1.75f,new Color(.86f,1,1,.87f*Mathf.Sin(p*Mathf.PI)));
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();mesh=vh;area=rectTransform.rect;
            float t=Time.unscaledTime;
            if(wheelContact!=Vector2.zero){WheelWake(GuildSettings.Motion?t:0);return;}
            if(lamplight>=0)
            {
                Ellipse(543,724,540,720,new Color(1,.72f,.2f,lamplight),new Color(1,.58f,.08f,0),20);
                Ellipse(543,724,152,225,new Color(1,.99f,.82f,lamplight),new Color(1,.92f,.47f,0));
                return;
            }
            if(shade)
            {
                Ellipse(543,724,543,724,new Color(.19f,.105f,.08f,.73f),Color.clear,26);
                return;
            }
            if(spring){Spring(t);return;}
            if(river)
            {
                if(afloat)Wake(t);
                for(int i=0;i<48;i++){
                    float age=Mathf.Repeat(t*(.26f+.027f*(i%6))+i*.618f,1);
                    float x=1324*Mathf.Repeat(i*.735f+.18f,1)-70-142*age;
                    float y=434-.298f*x+48*Mathf.Sin(i*1.97f);
                    float f=Mathf.Sin(age*Mathf.PI);
                    var p=new Vector2(x,y);
                    var delta=new Vector2(1,-.30f)*(8+i%5*4)*f;
                    Line(p-delta,p+delta,1.35f*f,new Color(.85f,1,1,.58f*f));
                    if(i%4!=0)continue;
                    float rr=f*f*f*8;
                    Ellipse(x,y,rr*2,rr*2,new Color(.67f,1,1,f*.52f),Color.clear,10);
                    Line(p-Vector2.up*rr,p+Vector2.up*rr,1.4f*f,Color.white);
                    Line(p-Vector2.right*rr,p+Vector2.right*rr,1.4f*f,Color.white);
                }
                return;
            }
            if(chapters>=1){
                Lily(113,466,1,t);Lily(158,451,.72f,t+2);Lily(506,325,.68f,t+4);
            }
            if(chapters>=2){
                if(detail){
                    Light(449,654,88,.56f+.08f*Mathf.Sin(t*2.3f));Light(182,690,106,.57f+.07f*Mathf.Cos(t*3));
                }
                for(int i=0;i<12;i++){
                    float a=t*.68f+i*2.4f;
                    float x=183+i*47+Mathf.Cos(a)*15, y=642-72*Mathf.Sin(i*7.2f)+Mathf.Sin(a*2)*17;
                    float v=.55f+.45f*Mathf.Sin(a*3);
                    Light(x,y,14,v);Ellipse(x,y,2,2,Color.white,new Color(1,1,.4f,v),7);
                }
            }
            // The flags on the restoration card run across the wharf on the live map.
            if((detail || thread==(Color)SilkBlue) && chapters>=3)Bunting(t);
            for(int i=0;i<water;i++){
                float age=Mathf.Repeat(t*.12f+i*.38197f,1);
                float x=627-583*age,y=215+age*184+Mathf.Sin(i*2.8f)*35;
                float r=(3+3*Mathf.Sin(i+t*3))*Mathf.Sin(age*Mathf.PI);
                var p=new Vector2(x,y);
                Line(p+Vector2.left*r*1.6f,p+Vector2.right*r*1.6f,r*.17f,Color.white);
                Line(p+Vector2.down*r,p+Vector2.up*r,r*.17f,Color.white);
            }
            if(water==GuildLife.CanalGoal)Lily(591,290,.88f,t+5);
            mesh=null;
        }
    }
}
