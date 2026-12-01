using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Coordinates are local to the actual target. Mesh layers share a single canvas draw material.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MangaImpact : MaskableGraphic
    {
        public static readonly Color[] Inks={new Color32(255,114,52,255),new Color32(117,233,255,255),new Color32(196,146,255,255),new Color32(119,226,137,255),new Color32(255,216,112,255)};
        static readonly Color Dark=new Color32(27,22,39,255);
        int element,form;float age,duration;bool sweep,echo;
        ImpactPool pool;
        bool unscaled;

        public static MangaImpact Play(Transform parent, Vector2 point, float size, int element, int form, float duration=.52f, bool sweep=false, bool echo=false, bool unscaled=false)
        {
            if (!parent.TryGetComponent<ImpactPool>(out var pool)) pool = parent.gameObject.AddComponent<ImpactPool>();
            var v = pool.Take();
            v.pool = pool;
            v.rectTransform.anchoredPosition = point;
            v.rectTransform.sizeDelta = Vector2.one * size;
            v.rectTransform.SetAsLastSibling();
            v.element = Mathf.Clamp(element, 0, Inks.Length-1);
            v.form = form; v.duration = duration; v.sweep = sweep; v.echo = echo; v.unscaled = unscaled; v.age = 0;
            v.gameObject.SetActive(true);
            v.SetVerticesDirty();
            return v;
        }

        void Update()
        {
            float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            if (dt <= 0) return;
            age += dt;
            if (age >= duration) pool.Return(this);
            else SetVerticesDirty();
        }
        static Vector2 Dir(float angle)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        void Tri(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Color ink){
            ink.a*=Mathf.Clamp01((1-age/duration)*3.3f);int n=m.currentVertCount;
            m.AddVert(a,ink,Vector2.zero);m.AddVert(b,ink,Vector2.zero);m.AddVert(c,ink,Vector2.zero);m.AddTriangle(n,n+1,n+2);
        }
        void Spear(VertexHelper m,Vector2 a,Vector2 b,float w,Color ink){
            var side=Vector2.Perpendicular(b-a).normalized*w;var mid=Vector2.Lerp(a,b,.32f);
            Tri(m,a,mid+side,b,ink);Tri(m,b,mid-side,a,ink);
        }
        void ContactRing(VertexHelper mesh,float size,float time,Color ink)
        {
            int sides=element==1?6:element==2?8:24;
            float radius=size*Mathf.Lerp(.19f,.78f,1-(1-time)*(1-time));
            float inner=Mathf.Max(0,radius-size*.055f*(1-time));
            ink.a=(1-time)*.74f;
            for(int i=0;i<sides;i++){
                var a=Dir((i/(float)sides+.125f)*2*Mathf.PI);
                var b=Dir(((i+1f)/sides+.125f)*2*Mathf.PI);
                Tri(mesh,a*inner,a*radius,b*radius,ink);
                Tri(mesh,a*inner,b*radius,b*inner,ink);
            }
        }
        // A tapered travelling stroke leaves the centre clear for the enemy or newly forged rune.
        void Brush(VertexHelper mesh,float radius,float start,float angle,float width,Color tint)
        {
            const int segments=12;
            var a=Dir(start)*radius; var edge=a;
            for(int i=1;i<=segments;i++)
            {
                float t=i/(float)segments;
                var direction=Dir(start+t*angle);
                var b=direction*(radius*(1+.09f*t));
                var inner=b-direction*(Mathf.Sin(Mathf.PI*t)*width);
                Tri(mesh,a,b,edge,tint);Tri(mesh,edge,b,inner,tint);
                a=b;edge=inner;
            }
        }

        void Afterglow(VertexHelper mesh,float size,float t,Color tint)
        {
            float open=1-(1-t)*(1-t);
            float radius=size*(.25f+.72f*open);
            int strokes=element==4?4:element==1?6:3;
            var glaze=Color.Lerp(tint,Color.white,.4f);
            for(int k=0;k<strokes;k++)
            {
                float a=k*2*Mathf.PI/strokes+form*.17f;
                float span=element==0?1.54f:element==3?1.19f:.65f;
                float turn=(element==0 || element==3)?open*.85f:0;
                Brush(mesh,radius,a+turn,span,size*.077f*(1-t),tint);
                if(t<.60f)Brush(mesh,radius*.92f,a+turn+.08f,span*.68f,size*.035f*(1-t),glaze);
                if(t<.12f)continue;
                var dir=Dir(a+span+turn);
                var glint=dir*size*(.61f+.49f*t);
                float length=size*.21f*Mathf.Sin(Mathf.PI*t);
                Spear(mesh,glint-dir*length,glint+dir*length*.55f,length*.18f,glaze);
            }
        }
        protected override void OnPopulateMesh(VertexHelper m){
            m.Clear();if(duration<=0)return;var tint=Inks[element];float t=Mathf.Clamp01(age/duration);
            float size=rectTransform.rect.width*.48f;float burst=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*1.48f));
            if(!sweep)ContactRing(m,size,t,tint);
            Afterglow(m,size,t,tint);
            if(echo)return;
            float radius=size*(.24f+.76f*(1-(1-t)*(1-t)));int rays=sweep?18:5+form/3;
            for(int i=0;i<rays;i++){
                float a=i*6.283185f/rays+form*.32f;
                var d=Dir(a);float len=radius*(.60f+.4f*Mathf.Abs(Mathf.Cos(i*31.8f)));
                var start=d*(len*(.09f+.48f*t));var tip=d*len;
                switch(element){
                    case 0: start+=Vector2.down*size*.17f;tip+=Vector2.up*size*.24f;break;
                    case 1: tip+=new Vector2(.12f,.24f)*size;break;
                    case 2: var bend=Vector2.Lerp(start,tip,.56f)+Vector2.Perpendicular(d)*size*.09f;
                        Spear(m,start,bend,size*.035f,tint);start=bend;break;
                    case 3: var leaf=Vector2.Lerp(start,tip,.57f);
                        Spear(m,leaf,leaf+Dir(a+.68f)*len*.32f,size*.043f,tint);break;
                    case 4: tip*=i%2==0?1.15f:.64f;break;
                }
                float wide=size*(element==1?.069f:.041f)*(1-.55f*t);
                Spear(m,start,tip,wide*1.51f,Dark);Spear(m,start,tip-d*1.7f,wide,tint);Spear(m,start,Vector2.Lerp(start,tip,.86f),wide*.32f,Color.white);
            }
            if(form==3 || form==8 || sweep){
                var axis=form==3?Vector2.up:form==8?Vector2.right:new Vector2(.92f,.38f);
                Spear(m,-axis*radius*1.32f,axis*radius*1.32f,size*.078f*(1-t),Color.white);
            }
            float f=size*(.3f+.67f*(1-(1-t)*(1-t)));
            void Stroke(Vector2 from,Vector2 to,float w){
                Spear(m,from,to,w*1.45f,Dark);Spear(m,from,to,w,tint);Spear(m,from,to,w*.35f,Color.white);
            }
            switch(form){
                case 0: Stroke(new Vector2(-f,-f*.65f),new Vector2(f,f*.65f),size*.065f);break;
                case 1: for(int j=-1;j<=1;j+=2){var y=Vector2.up*j*f*.21f;Stroke(y-new Vector2(f,.52f*f),y+new Vector2(f,.52f*f),size*.049f);}break;
                case 2: Stroke(new Vector2(.46f*f,1.4f*f),new Vector2(-.26f*f,-.58f*f),size*.12f);break;
                case 3: for(int j=-1;j<=1;j++){var x=Vector2.right*j*f*.21f;Stroke(x-Vector2.up*f,x+Vector2.up*f,size*.035f);}break;
                case 4: case 9:
                    int n=form==4?8:12;for(int j=0;j<n;j++){float a=(j+.5f)*6.283185f/n+t*.36f;
                        Stroke(Dir(a)*f,Dir(a+4.9f/n)*f,size*.036f);
                        if(form==9)Stroke(Dir(-a)*f*.64f,Dir(-a-4.9f/n)*f*.64f,size*.029f);}
                    break;
                case 5: for(int j=-1;j<2;j++)Stroke(new Vector2(j*.62f*f,Mathf.Abs(j)*f*.42f),new Vector2((j+.6f)*f,(.38f-Mathf.Abs(j)*.6f)*f),size*.046f);break;
                case 6: for(int j=0;j<3;j++){var d=Dir(j*2.094f+.3f);Stroke(d*f,-d*f*.14f,size*.08f);}break;
                case 7: var apex=Vector2.down*f;for(int side=-1;side<=1;side+=2){
                        var corner=new Vector2(side*f*.68f,.36f*f);Stroke(Vector2.up*f*.68f,corner,size*.049f);Stroke(corner,apex,size*.06f);}break;
                case 8: for(int j=-1;j<=1;j++){var y=Vector2.up*j*f*.17f;Stroke(y-Vector2.right*f,y+Vector2.right*f,size*.033f);}break;
            }
            for(int i=0;i<4;i++){var a=Dir(i*Mathf.PI*.5f+.2f);Spear(m,Vector2.zero,a*size*burst*.45f,size*burst*.052f,Color.white);}
        }
    }
}
