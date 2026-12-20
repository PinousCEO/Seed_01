using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Draw in the field camera's projection. The viewport can be narrower than
    // the puzzle grid, especially during a guardian entrance and on tablets.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class LaneSignals : MaskableGraphic
    {
        const int Count=BellBattle.Columns;
        readonly int[] risk=new int[Count];
        readonly int[] rows=new int[Count];
        GladeBattlefield field;
        float beat;
        public void Bind(GladeBattlefield stage,BellBattle battle,bool show)
        {
            field=stage;
            for(int i=0;i<Count;i++){risk[i]=0;rows[i]=0;}
            bool any=false;
            if(show && !battle.cleared && battle.hp>0){
                foreach(var f in battle.foes){
                    if(f.hp<=0)continue;
                    var step=battle.NextIntent(f);
                    int kind=battle.UrgentEscort(f)?2:0;
                    if(step==Intent.Breach || step==Intent.Shoot)kind=3;
                    if(kind==0)continue;
                    for(int col=f.x;col<Mathf.Min(Count,f.x+f.size);col++){
                        if(kind<risk[col])continue;
                        any=true;risk[col]=kind;rows[col]=f.y;
                    }
                }
                if(battle.MovingHeart && battle.HeartLane>=0){
                    int i=battle.HeartLane;
                    if(risk[i]<3){risk[i]=1;rows[i]=battle.FeaturedFoe.y;any=true;}
                }
            }
            enabled=any;SetVerticesDirty();
        }
        void LateUpdate()
        {
            if(Time.deltaTime==0)return;
            beat=Time.time*1.35f;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!field || !field.lens)return;
            var rect=rectTransform.rect;
            Vector2 At(int i){
                var v=field.lens.WorldToViewportPoint(field.groundCells[i].transform.position);
                return rect.min+new Vector2(v.x*rect.width,v.y*rect.height);
            }
            float step=At(1).x-At(0).x,dy=At(Count).y-At(0).y;
            if(step<1 || dy<1)return;
            float gate=Mathf.Max(rect.yMin+3,At(0).y-dy*.5f);
            float pulse=.5f+.5f*Mathf.Sin(beat*4.2f);
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color bottom,Color top){
                int n=vh.currentVertCount;
                vh.AddVert(a,bottom,Vector2.zero);vh.AddVert(b,bottom,Vector2.zero);
                vh.AddVert(c,top,Vector2.zero);vh.AddVert(d,top,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            for(int i=0;i<Count;i++){
                int k=risk[i];if(k==0)continue;
                float x=At(i).x,half=step*.45f;
                bool up=k==1;
                Color tone=up?new Color32(255,219,80,255):k==2?new Color32(255,146,22,255):new Color32(255,63,54,255);
                Color ink=up?new Color32(101,64,24,255):new Color32(109,31,35,255);
                Color Fade(float a){var c=tone;c.a=a;return c;}
                float top=gate+Mathf.Max(dy*.6f,rows[i]*dy+.19f*dy);
                void Stroke(float l,float h,float a,float b,Color one,Color two)=>
                    Quad(new Vector2(l,a),new Vector2(h,a),new Vector2(h,b),new Vector2(l,b),one,two);
                Stroke(x-half,x+half,gate,top,Fade(.42f+.13f*pulse),Fade(.04f));
                for(int sign=-1;sign<=1;sign+=2){
                    float edge=x+sign*half;
                    Stroke(edge-1.8f,edge+1.8f,gate,top,Fade(1),Fade(.15f));
                }
                Stroke(x-half,x+half,gate,gate+5,ink,tone);
                float dir=up?1:-1;
                void V(float y,float w,float h,Color col){
                    for(int sign=-1;sign<=1;sign+=2){
                        var a=new Vector2(x,y+dir*step*.08f);
                        var b=new Vector2(x+w*sign,y-dir*step*.04f);
                        Quad(a-Vector2.up*h,b-Vector2.up*h,b+Vector2.up*h,a+Vector2.up*h,col,col);
                    }
                }
                float y=gate+step*.155f+dir*pulse*3;
                if(rows[i]>0){V(y,step*.21f,5,ink);V(y,step*.188f,2.7f,Color.Lerp(tone,Color.white,.44f));}
                if(top-gate<dy*1.2f)continue;
                float phi=Mathf.Repeat(beat*.65f,1);
                float trail=Mathf.Lerp(gate+step*.40f,top-4,up?phi:1-phi);
                V(trail,step*.16f,2.7f,Fade(Mathf.Sin(Mathf.PI*phi)*.94f));
            }
        }
    }
}
