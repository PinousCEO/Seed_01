using UnityEngine;
using UnityEngine.UI;
using static SevenBells.PlazaVillage;
using static UnityEngine.Mathf;

namespace SevenBells
{
    // A shared batch for the chips kicked up by the mallets. Positions are in plot widths.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class VillageBuilders : MaskableGraphic
    {
        static readonly Rect[] Poses={Frame(6,515,472,487),Frame(493,515,515,487),Frame(1032,515,476,487)};
        static readonly float[] Paws={.626f,.477f,.446f};
        sealed class Cat
        {
            internal RawImage sprite;
            internal RectTransform shadow;
            internal float x,y,height,side,period,delay,chip;
            internal int pose=-1;
            internal Vector2 offset;
        }
        Cat[] crew;
        float w,lastTime;
        bool sparks,still;

        internal static VillageBuilders Make(Transform parent,float width,int site)
        {
            bool plaza=site==TownBook.Plaza;
            var team=UiKit.Rect("WoodChips",parent).gameObject.AddComponent<VillageBuilders>();
            team.raycastTarget=false;
            team.w=width;
            Spot(team.rectTransform,0,0,width,width*1.1f,0,1);
            team.crew=new Cat[plaza?4:2];
            void Hire(int i,float x,float y,float height,float side,float period,float delay,Color32 tint)
            {
                var shadow=UiKit.Rect("Paws",parent).gameObject.AddComponent<VillageAccents>();
                shadow.raycastTarget=false;
                shadow.SetShade();
                var sprite=Part(parent,"Carpenter"+i,Crew,Poses[0]);
                sprite.color=tint;
                var cat=new Cat{sprite=sprite,shadow=shadow.rectTransform,x=x,y=y,height=height,side=side,
                    period=period,delay=delay};
                team.crew[i]=cat;
                team.Pose(cat,2);
                Spot(cat.shadow,x*width,y*width,height*width*.98f,height*width*.19f);
            }
            if(plaza){
                Hire(2,.069f,.785f,.292f,1,2.41f,1.27f,new Color32(230,242,255,255));
                Hire(3,.974f,.753f,.297f,-1,2.86f,.88f,new Color32(255,233,212,255));
            }
            if(site==4){
                // Stand on the two ends of the pier, above the guild hall's dome.
                Hire(0,.29f,.846f,.43f,1,2.16f,0,Color.white);
                Hire(1,.78f,.966f,.404f,-1,2.62f,.51f,new Color32(240,242,255,255));
            }else{
                Hire(0,plaza?.185f:.173f,1.103f,plaza?.342f:Max(.43f,97/width),1,2.16f,0,Color.white);
                Hire(1,site==0?1.027f:plaza?.829f:.842f,site==0?.81f:1.065f,plaza?.312f:Max(.404f,93/width),-1,2.62f,.51f,new Color32(240,242,255,255));
            }
            team.transform.SetAsLastSibling();
            return team;
        }

        void Pose(Cat cat,int pose)
        {
            cat.pose=pose;
            var uv=Poses[pose];
            cat.sprite.uvRect=uv;
            float height=w*cat.height;
            Spot(cat.sprite.rectTransform,w*cat.x,w*cat.y,height*uv.width*Crew.width/(uv.height*Crew.height),height,Paws[pose],.029f);
        }

        internal void Tick(float time,float arrival,bool reduced,float progress)
        {
            if(reduced && still)return;
            still=reduced;
            float dt=Clamp(time-lastTime,0,.08f);
            lastTime=time;
            bool flying=false;
            for(int i=0;i<crew.Length;i++){
                var cat=crew[i];
                float walk=Clamp01((arrival-.072f*i)/.44f);
                float stride=(1-SmoothStep(0,1,walk))*cat.height;
                // When the trestles leave, move the two finishers to the staircase.
                Vector2 target=crew.Length==4 && !reduced?i switch {
                    0 when progress>=.9f=>new Vector2(.082f,-.03f),
                    1 when progress>=.95f=>new Vector2(-.077f,.013f),
                    2 when progress<.14f=>new Vector2(.073f,.015f),
                    3 when progress>=.82f=>new Vector2(-.045f,.022f),
                    _=>Vector2.zero
                }:Vector2.zero;
                cat.offset=reduced || arrival==0?target:Vector2.MoveTowards(cat.offset,target,dt*.28f);
                float x=(cat.x+cat.offset.x-stride*.46f*cat.side)*w;
                float y=cat.y+cat.offset.y;
                float jump=Abs(Sin(walk*PI*2))*stride*.16f;
                if(cat.offset!=target)jump+=Abs(Sin(time*21))*.016f;
                cat.shadow.anchoredPosition=new Vector2(x,-y*w);
                // Two or three blows, then a rest. The middle pose belongs to the swing, never the rest.
                float beat=Repeat(time-cat.delay,cat.period);
                float spacing=i%2==0?.565f:.651f;
                float swing=beat<spacing*(i==1 || i==2?3:2)?Repeat(beat,spacing):1;
                bool working=!reduced && walk>=1 && cat.offset==target;
                int pose=!working?(i%2==1?0:2):swing<.076f?1:swing<.258f?0:swing<.344f?1:2;
                if(cat.pose!=pose)Pose(cat,pose);
                float hit=working?swing-.344f:-1;
                float dip=hit>=0 && hit<.17f?.049f*Sin(hit*PI/.17f):0;
                var r=cat.sprite.rectTransform;
                r.anchoredPosition=new Vector2(x,(jump-y)*w);
                r.localScale=new Vector3(cat.side*(1+dip*.46f),1-dip,1);
                cat.chip=hit/.21f;
                flying|=cat.chip>=0 && cat.chip<1;
            }
            if(flying || sparks)SetVerticesDirty();
            sparks=flying;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(!sparks)return;
            foreach(var cat in crew){
                float t=cat.chip;
                if(t<0 || t>=1)continue;
                float h=w*cat.height;
                var foot=new Vector2(w*(cat.x+cat.offset.x+cat.height*cat.side*.397f),-w*(cat.y+cat.offset.y));
                for(int j=0;j<5;j++){
                    float lift=(.28f+.115f*(j%3))*4*t*(1-t);
                    var at=foot+new Vector2((j-2)*.187f*cat.side*t,lift+.035f)*h;
                    float a=j*2.1f+5*t;
                    var d=new Vector2(Cos(a),Sin(a))*(h*.051f*(1-t));
                    var s=new Vector2(d.y,-d.x)*.47f;
                    var c=j%2==0?new Color32(255,244,183,255):new Color32(225,144,53,255);
                    int n=mesh.currentVertCount;
                    mesh.AddVert(at-d,c,Vector2.zero);mesh.AddVert(at-s,c,Vector2.zero);
                    mesh.AddVert(at+d,c,Vector2.zero);mesh.AddVert(at+s,c,Vector2.zero);
                    mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
                }
            }
        }
    }
}
