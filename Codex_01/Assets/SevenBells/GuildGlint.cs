using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // The gleam is drawn inside the brass, beneath its caption, without another texture or mask.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GuildGlint : MaskableGraphic
    {
        bool sweep;
        float start, progress, duration;
        const float Repeat=5.4f;

        internal static void Polish(RectTransform brass,float wait=.78f)
        {
            Create(brass,true,wait);
        }

        internal static void Scatter(RectTransform icon,float wait=0)
        {
            if(!GuildSettings.Motion)return;
            Create(icon,false,wait);
        }

        static void Create(RectTransform owner,bool continuous,float wait)
        {
            var effect=UiKit.Rect(continuous?"Highlight":"Sparks",owner).gameObject.AddComponent<GuildGlint>();
            effect.raycastTarget=false;
            UiKit.Fill(effect.rectTransform);
            effect.sweep=continuous;
            effect.start=Time.unscaledTime+wait;
            effect.duration=continuous?.86f:.46f;
        }

        void Update()
        {
            float age=Time.unscaledTime-start;
            if(age<0)return;
            if(!GuildSettings.Motion || age>=duration){
                if(!sweep){Destroy(gameObject);return;}
                progress=0;
                SetVerticesDirty();
                start=Time.unscaledTime+Repeat;
                return;
            }
            progress=age/duration;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(progress<=0 || progress>=1)return;
            Rect area=rectTransform.rect;
            float t=progress;
            if(sweep){
                float lo=area.yMin+area.height*.16f,hi=area.yMax-area.height*.12f;
                float w=area.width*.18f,slant=(hi-lo)*.54f;
                float a=area.xMin+area.height*.18f,b=area.xMax-area.height*.18f;
                if(b<=a)return;
                float x=Mathf.Lerp(a-w-slant,b+w,t);
                void Edge(float u,byte alpha){
                    var c=new Color32(255,255,218,alpha);
                    mesh.AddVert(new Vector2(Mathf.Clamp(u,a,b),lo),c,Vector2.zero);
                    mesh.AddVert(new Vector2(Mathf.Clamp(u+slant,a,b),hi),c,Vector2.zero);
                    int n=mesh.currentVertCount;
                    if(n<4)return;
                    mesh.AddTriangle(n-4,n-3,n-1);mesh.AddTriangle(n-4,n-1,n-2);
                }
                Edge(x-w,0);Edge(x-w*.46f,49);Edge(x-w*.33f,9);Edge(x-w*.24f,4);
                Edge(x,97);Edge(x+w*.16f,72);Edge(x+w,0);
                Star(mesh,new Vector2(Mathf.Lerp(a,b,.85f),hi),Mathf.Clamp01(1-Mathf.Abs(t-.72f)*6)*area.height*.132f);
                return;
            }

            float r=Mathf.Min(area.width,area.height);
            for(int i=0;i<6;i++){
                float phase=Mathf.Clamp01((t-(i%3)*.078f)*1.22f);
                float a=i*2.39996f+.68f;
                float d=Mathf.Lerp(.28f,.69f,1-(1-phase)*(1-phase));
                var p=area.center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*d*r;
                Star(mesh,p,Mathf.Sin(phase*Mathf.PI)*Mathf.Min(15,r*.18f)*(i%2==0?1:.66f));
            }
        }

        static void Star(VertexHelper mesh,Vector2 center,float radius)
        {
            if(radius<=.1f)return;
            var white=new Color32(255,255,241,255);
            var light=new Color32(255,218,95,215);
            var edge=new Color32(255,186,36,0);
            for(int pass=0;pass<2;pass++){
                int root=mesh.currentVertCount;
                mesh.AddVert(center,pass==0?light:white,Vector2.zero);
                for(int i=0;i<8;i++){
                    float a=i*Mathf.PI*.25f;
                    float d=pass==0?1.48f:i%2==0?1:.28f;
                    mesh.AddVert(center+new Vector2(Mathf.Cos(a)*.78f,Mathf.Sin(a))*radius*d,
                        pass==0?edge:light,Vector2.zero);
                    mesh.AddTriangle(root,root+1+i,root+1+(i+1)%8);
                }
            }
        }
    }
}
