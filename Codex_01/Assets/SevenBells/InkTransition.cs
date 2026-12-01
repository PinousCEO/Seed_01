using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InkTransition : MaskableGraphic
    {
        public bool breach,blocked;
        float elapsed;
        protected override void OnEnable(){elapsed=0;base.OnEnable();}
        void Update(){
            elapsed+=breach?Time.deltaTime:Time.unscaledDeltaTime;
            if(breach && elapsed>.60f){Destroy(gameObject);return;}
            SetVerticesDirty();
        }
        public static void Strike(RectTransform layer,bool absorbed){
            var rect=(RectTransform)new GameObject("BreachImpact",typeof(RectTransform)).transform;
            rect.SetParent(layer,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var fx=rect.gameObject.AddComponent<InkTransition>();fx.raycastTarget=false;fx.breach=true;fx.blocked=absorbed;
        }
        protected override void OnPopulateMesh(VertexHelper mesh){
            mesh.Clear();var r=GetPixelAdjustedRect();float t=breach?elapsed/.60f:(elapsed-.64f)/.58f;
            if(t<0 || t>=1)return;float energy=Mathf.Pow(1-t,1.7f);
            Color ink=breach?(blocked?new Color(1,.79f,.35f):new Color(.95f,.17f,.25f)):new Color(1,.84f,.54f);
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color k){int n=mesh.currentVertCount;mesh.AddVert(a,k,Vector2.zero);mesh.AddVert(b,k,Vector2.zero);mesh.AddVert(c,k,Vector2.zero);mesh.AddTriangle(n,n+1,n+2);}
            for(int i=0;i<36;i++){
                int side=i%4;float p=((i/4+.28f)/9f);Vector2 origin=Rect.NormalizedToPoint(r,side==0?new Vector2(0,p):side==1?new Vector2(1,p):side==2?new Vector2(p,0):new Vector2(p,1));
                var towards=(r.center-origin).normalized;var lateral=Vector2.Perpendicular(towards);
                float longRay=r.width*(.12f+.23f*Mathf.Abs(Mathf.Sin(i*17.71f)))*energy,wide=2+7*energy;
                ink.a=.84f*energy;Tri(origin+lateral*wide,origin-lateral*wide,origin+towards*longRay,ink);
                Tri(origin+lateral*wide*.22f,origin-lateral*wide*.22f,origin+towards*longRay*.87f,new Color(1,.96f,.86f,energy));
            }
            if(!breach){
                float y=Mathf.Lerp(r.yMin,r.yMax,t);var diagonal=new Vector2(r.width,r.height*.24f);
                var from=new Vector2(r.xMin,y-r.height*.12f);Tri(from,from+Vector2.up*29*energy,from+diagonal,new Color(1,.96f,.84f,.78f*energy));
            }
        }
    }
}
