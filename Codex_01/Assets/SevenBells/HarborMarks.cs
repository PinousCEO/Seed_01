using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Fold each painted silhouette at its wing joint; the flock climbs through
    // the same view angle as the harbor until the last bird leaves the frame.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HarborMarks : MaskableGraphic
    {
        static readonly Color32 Feather=new Color32(255,245,216,255), Mantle=new Color32(187,205,213,255),
            Primary=new Color32(56,77,92,255), Beak=new Color32(219,155,69,255);
        float clock, departure, pitch;
        Rect crop;
        VertexHelper mesh;

        internal void Fly(float time,float seconds,float lift,Rect aperture)
        {
            clock=time;departure=seconds;pitch=lift;crop=aperture;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            mesh=vertices; mesh.Clear();
            if(crop.width<=0 || crop.height<=0)return;
            var size=rectTransform.rect.size;
            const float gate=.3443276f;
            for(int i=0;i<8;i++){
                float phase=i*2.39996f;
                float t=Mathf.Max(0,departure-.14f*i);
                float x=.22f+(i%4)*.152f+.021f*Mathf.Sin(clock*.62f+phase);
                float y=.55f+(i%3)*.064f+.021f*Mathf.Cos(clock*.52f+phase);
                x+=t*(i%2==0?.062f:-.051f);
                float elevation=Mathf.Atan(((y-crop.y)/crop.height-.5f)*2*gate)
                    + Mathf.Min(1.29f,.165f*t*t/(1+.36f*t));
                float bearing=(x-crop.x)/crop.width-.5f;
                float py=Mathf.Tan(elevation-pitch)/(2*gate);
                float px=bearing*Mathf.Cos(elevation)/Mathf.Max(.30f,Mathf.Cos(elevation-pitch));
                var pos=Vector2.Scale(new Vector2(px,py),size);
                float span=size.x*(.030f+.005f*(i%4))/crop.width;
                float beat=.3f+.7f*Mathf.SmoothStep(0,1,.5f+.5f*Mathf.Sin(clock*1.35f+phase));
                Gull(pos,span,clock*(6.8f+.32f*i)+phase,beat,.12f*Mathf.Sin(clock+phase));
            }
        }
        void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int id=mesh.currentVertCount;
            mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);mesh.AddVert(c,color,Vector2.zero);
            mesh.AddTriangle(id,id+1,id+2);
        }
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        { Tri(a,b,c,color);Tri(a,c,d,color); }
        void Gull(Vector2 pos,float s,float phase,float beat,float bank)
        {
            float lift=Mathf.Sin(phase)*beat+.18f*(1-beat),tip=Mathf.Sin(phase-.58f)*beat;
            Vector2 P(float x,float y)=>pos+s*new Vector2(x-y*bank,y+x*bank);
            for(int wing=-1;wing<=1;wing+=2)
            {
                float reach=wing<0?.72f:.50f;
                float bankRise=wing<0?.02f:.12f;
                Vector2 root=P(-.035f,.016f);
                Vector2 elbow=P(wing*reach*.55f,.132f+bankRise+lift*.20f);
                Vector2 wrist=P(wing*reach*.77f,.115f+bankRise+lift*.25f+tip*.07f);
                Vector2 end=P(wing*reach-.085f,.016f+bankRise+tip*.38f);
                Vector2 trailing=P(wing*reach*.57f-.10f,.066f+bankRise+lift*.19f);
                Color face=wing<0?Mantle:Feather;
                Quad(root,elbow,wrist,trailing,face);Tri(wrist,end,trailing,Primary);
                Tri(root,trailing,P(-.13f,-.016f),face);
            }
            Quad(P(-.28f,-.052f),P(-.18f,.013f),P(.052f,.055f),P(.08f,-.028f),Mantle);
            Quad(P(-.16f,-.037f),P(.026f,.036f),P(.139f,.051f),P(.09f,-.023f),Feather);
            Tri(P(.135f,.038f),P(.21f,.011f),P(.123f,.004f),Beak);
        }
    }
}
