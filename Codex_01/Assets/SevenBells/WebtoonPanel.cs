using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Two parallel diagonal gutters keep the artwork and its caption in the same panel.
    public sealed class WebtoonPanel : Image
    {
        public float slant=12, rise=0, border=2;
        public Color edge=new Color32(114,132,157,255);

        protected override void OnPopulateMesh(VertexHelper mesh){
            if(sprite && type==Type.Sliced){base.OnPopulateMesh(mesh);return;}
            mesh.Clear();
            var bounds=rectTransform.rect;
            Draw(mesh,bounds,border>0?edge:color);
            if(border<=0 || bounds.width<=2*border || bounds.height<=2*border)return;
            Draw(mesh,Rect.MinMaxRect(bounds.xMin+border,bounds.yMin+border,bounds.xMax-border,bounds.yMax-border),color);
        }
        void Draw(VertexHelper mesh,Rect r,Color32 fill){
            float s=Mathf.Clamp(slant,0,r.width*.24f),h=Mathf.Clamp(rise,0,r.height*.32f);
            int n=mesh.currentVertCount;
            mesh.AddVert(new Vector2(r.xMin,r.yMin),fill,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin+s,r.yMax-h),fill,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax,r.yMax),fill,Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax-s,r.yMin+h),fill,Vector2.zero);
            mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
        }
    }
}
