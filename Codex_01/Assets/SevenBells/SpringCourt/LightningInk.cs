using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LightningInk : MaskableGraphic
    {
        internal enum Layer { Silhouette, Discharge }
        internal Layer layer;
        // Screen-space strips form a concave lightning silhouette; the end points pinch into a nib.
        static readonly float[] X={0,.045f,.095f,.18f,.245f,.29f,.64f,.69f,.74f,.89f,.93f,.97f,1};
        static readonly float[] Top={.32f,.58f,.86f,.91f,1f,.91f,.93f,1f,.92f,.93f,.76f,.78f,.82f};
        static readonly float[] Bottom={.32f,.32f,.025f,.082f,.047f,.09f,.10f,.035f,.095f,.08f,.385f,.53f,.82f};
        static readonly Color32 Paper=new Color32(255,239,189,255);
        static void Quad(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 color)
        {
            int i=m.currentVertCount;m.AddVert(a,color,Vector2.zero);m.AddVert(b,color,Vector2.zero);
            m.AddVert(c,color,Vector2.zero);m.AddVert(d,color,Vector2.zero);m.AddTriangle(i,i+1,i+2);m.AddTriangle(i,i+2,i+3);
        }
        static void Wedge(VertexHelper m,Vector2 a,Vector2 b,Vector2 tip,Color32 c) => Quad(m,a,b,tip,tip,c);
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            Rect r=rectTransform.rect;
            Vector2 At(float x,float y)=>new Vector2(r.xMin+x*r.width,r.yMin+y*r.height);
            if(layer==Layer.Silhouette){
                for(int i=1;i<X.Length;i++)
                    Quad(m,At(X[i-1],Bottom[i-1]),At(X[i],Bottom[i]),At(X[i],Top[i]),At(X[i-1],Top[i-1]),color);
                return;
            }
            Quad(m,At(.04f,.91f),At(.29f,.68f),At(.26f,.61f),At(0,.90f),color);
            Quad(m,At(.29f,.68f),At(.235f,.50f),At(.20f,.50f),At(.26f,.61f),Paper);
            Wedge(m,At(.20f,.50f),At(.235f,.50f),At(.445f,.11f),color);
            Wedge(m,At(.218f,.54f),At(.231f,.56f),At(.094f,.31f),Paper);
        }
    }
}
