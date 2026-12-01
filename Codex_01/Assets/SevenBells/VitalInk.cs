using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VitalInk : MaskableGraphic
    {
        public bool frame;
        void Quad(VertexHelper v,float x,float y,float w,float h,float slope,Color tint){
            if(w<=0||h<=0)return;
            slope=Mathf.Min(w*.24f,slope);int i=v.currentVertCount;
            v.AddVert(new Vector2(x,y),tint,Vector2.zero);v.AddVert(new Vector2(x+slope,y+h),tint,Vector2.zero);
            v.AddVert(new Vector2(x+w,y+h),tint,Vector2.zero);v.AddVert(new Vector2(x+w-slope,y),tint,Vector2.zero);
            v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);
        }
        protected override void OnPopulateMesh(VertexHelper v){
            v.Clear();var r=GetPixelAdjustedRect();if(frame){
                Quad(v,r.xMin-4,r.yMin-4,r.width+8,r.height+8,8,new Color32(41,29,45,255));
                Quad(v,r.xMin-2,r.yMin-2,r.width+4,r.height+4,7,new Color32(213,166,119,255));
                Quad(v,r.xMin,r.yMin,r.width,r.height,5,new Color32(54,35,53,255));
                for(int side=0;side<2;side++){float x=side==0?r.xMin-5:r.xMax-4;Quad(v,x,r.yMin-3,9,r.height+6,5,new Color32(250,200,130,255));}
                return;
            }
            Quad(v,r.xMin,r.yMin,r.width,r.height,4,new Color32(143,30,65,255));
            Quad(v,r.xMin+1,r.yMin+r.height*.20f,r.width-2,r.height*.68f,4,new Color32(244,74,93,255));
            Quad(v,r.xMin+4,r.yMin+r.height*.71f,r.width-8,r.height*.15f,2,new Color32(255,184,152,255));
            for(float x=32;x<r.width-7;x+=32)Quad(v,r.xMin+x,r.yMin,3,r.height,2,new Color32(83,28,52,195));
        }
    }
}
