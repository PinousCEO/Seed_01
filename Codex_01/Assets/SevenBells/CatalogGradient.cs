using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // An overlay on the printed banner so its title stays legible across illustrations.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class CatalogGradient : MaskableGraphic
    {
        internal bool postcard;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            float[] stops = postcard ? new[]{0f,.40f,.70f,1f} : new[]{0f,.34f,.72f,1f};
            byte[] alpha = postcard ? new byte[]{214,172,43,0} : new byte[]{202,145,8,0};
            for(int i=0;i<stops.Length;i++){
                float x=Mathf.Lerp(r.xMin,r.xMax,stops[i]);var tint=new Color32(12,25,39,alpha[i]);
                vh.AddVert(new Vector2(x,r.yMin),tint,Vector2.zero);
                vh.AddVert(new Vector2(x,r.yMax),tint,Vector2.zero);
                if(i==0)continue;int n=i*2;vh.AddTriangle(n-2,n-1,n);vh.AddTriangle(n,n-1,n+1);
            }
        }
    }
}
