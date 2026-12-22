using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // A close view of the path below the last stones fills the space behind the
    // navigation. Crop the sides of the path and keep its cobbles at native aspect.
    internal sealed class VillageApproach : RawImage
    {
        const float PathTop=1176;

        internal void Fit(float worldHeight)
        {
            float y=PathTop*PlazaVillage.UnitsPerPixel;
            float depth=worldHeight-y;
            enabled=depth>PlazaVillage.WorldHeight-y;
            if(!enabled)return;
            float height=1-y/PlazaVillage.WorldHeight;
            float width=(PlazaVillage.WorldHeight-y)/depth;
            uvRect=new Rect((1-width)*.5f,0,width,height);
            PlazaVillage.Spot(rectTransform,0,y,PlazaVillage.WorldWidth,depth,0,1);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            var uv=uvRect;
            // Blend only through the grass beyond the stone posts.
            void Row(float t,Color32 tint)
            {
                float y=Mathf.Lerp(r.yMax,r.yMin,t),v=Mathf.Lerp(uv.yMax,uv.yMin,t);
                int n=mesh.currentVertCount;
                mesh.AddVert(new Vector3(r.xMin,y),tint,new Vector2(uv.xMin,v));
                mesh.AddVert(new Vector3(r.xMax,y),tint,new Vector2(uv.xMax,v));
                if(n==0)return;
                mesh.AddTriangle(n-2,n-1,n);
                mesh.AddTriangle(n,n-1,n+1);
            }
            Row(0,new Color32(255,255,255,0));
            Row(Mathf.Min(1,68/r.height),Color.white);
            Row(1,Color.white);
        }
    }

    // The ruins mask only changes opacity. Both banks use the exact same projection,
    // including the distant roofs and the approach below the compass.
    internal sealed class VillageMeadow : BaseMeshEffect
    {
        int stage=-1,sites;

        // Use the same crop and waterline as the completed painting, including on the
        // construction card. Only the near bank changes as the cats lay the paving.
        internal static VillageMeadow Cover(RawImage finished)
        {
            var dirt=PlazaVillage.Part(finished.transform.parent,"RuinedBank",PlazaVillage.Ruins,finished.uvRect);
            UiKit.Fill(dirt.rectTransform);
            dirt.transform.SetSiblingIndex(finished.transform.GetSiblingIndex()+1);
            return dirt.gameObject.AddComponent<VillageMeadow>();
        }

        internal void Restore(TownBook town,long now,bool before=false)
        {
            int plaza=before?0:town.plazaLevel;
            int next=plaza>0?VillageAssembly.StageAt(1):
                !before && town.Working(TownBook.Plaza)?VillageAssembly.StageAt(town.Fraction(TownBook.Plaza,now)):0;
            int open=0;
            if(!before){
                for(int i=1;i<=5;i++){
                    if(i==4)continue;
                    if(town.Level(i)>0 || (town.Working(i) && town.Fraction(i,now)>=.27f))open|=1<<i;
                }
                if(plaza>=2)open|=Rim;
                if(plaza>=3)open|=Walk;
            }
            if(next==stage && open==sites)return;
            stage=next;sites=open;
            graphic.SetVerticesDirty();
        }

        const int Rim=1<<6,Walk=1<<7;
        static float Fade(float a,float b,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));
        static float Patch(float x,float y,float left,float top,float right,float bottom)=>
            Fade(left,left+24,x)*Fade(right,right-24,x)*Fade(top,top+24,y)*Fade(bottom,bottom-24,y);

        // Both banks share a waterline. Only cut holes for finished stonework and
        // the ground directly beneath each plot. The stalls in the old painting
        // aren't a reward for paving the compass, so never uncover their roofs.
        float Debris(float x,float y)
        {
            float bank=Fade(664,742,y+.30f*x);
            if(stage<=0 || bank==0)return bank;
            float dx=(x-512)/346,dy=(y-826)/(y<826?202:243);
            float radius=stage switch {
                1=>.28f,2=>.40f,3=>.52f,4=>.64f,5=>.75f,6=>.84f,7=>.90f,8=>.96f,9=>1.01f,
                _=>(sites&Rim)!=0?1.10f:1.04f
            };
            float clear=Fade(radius+.034f,radius-.034f,Mathf.Sqrt(dx*dx+dy*dy));
            if(stage>=7)clear=Mathf.Max(clear,Patch(x,y,364,587,506,770));
            if(stage>=8)clear=Mathf.Max(clear,Patch(x,y,289,949,735,1100+44*(stage-8)));
            // Clear complete objects at the edge of a course, never half a column
            // or a lamp without its post. The north path connects only with the bridge.
            if((sites&Rim)!=0)clear=Mathf.Max(clear,Patch(x,y,605,516,875,709));
            if((sites&Walk)!=0)clear=Mathf.Max(clear,Patch(x,y,485,450,765,692));
            clear*=Fade(147,175,x)*Fade(884,860,x);
            if(stage>=8){
                float fallen=Patch(x,y,725,657,922,831)*Fade(670,695,y-.48f*(x-792));
                clear=Mathf.Max(clear,fallen);
            }
            if((sites&(1<<1))!=0)clear=Mathf.Max(clear,Patch(x,y,150,591,323,932));
            if((sites&(1<<3))!=0)clear=Mathf.Max(clear,Patch(x,y,705,590,896,939));
            if((sites&(1<<5))!=0)clear=Mathf.Max(clear,Patch(x,y,-30,918,358,1180));
            if((sites&(1<<2))!=0)clear=Mathf.Max(clear,Patch(x,y,666,913,1054,1165));
            return bank*(1-clear);
        }

        void NearBank(VertexHelper mesh,UIVertex tl,UIVertex br)
        {
            var uv=((RawImage)graphic).uvRect;
            float left=uv.xMin*1024,span=uv.width*1024;
            float first=(1-uv.yMax)*1536,last=(1-uv.yMin)*1536;
            int columns=Mathf.CeilToInt(span/10);
            void Row(float y)
            {
                float height=Mathf.Lerp(tl.position.y,br.position.y,Mathf.InverseLerp(first,last,y));
                int start=mesh.currentVertCount;
                for(int i=0;i<=columns;i++){
                    float u=i/(float)columns,x=left+span*u;
                    var v=tl;
                    v.position=new Vector3(Mathf.Lerp(tl.position.x,br.position.x,u),height);
                    v.uv0=new Vector2(x/1024,1-y/1536);
                    v.color.a=(byte)Mathf.RoundToInt(tl.color.a*Debris(x,y));
                    mesh.AddVert(v);
                    if(start==0 || i==0)continue;
                    int n=start+i,above=n-columns-1;
                    mesh.AddTriangle(above-1,above,n-1);
                    mesh.AddTriangle(n-1,above,n);
                }
            }
            // The distant bank and sky stay on the original map.
            if(last<=330)return;
            float start=Mathf.Max(first,330);
            Row(start);
            // Nothing below the southernmost plot needs a detailed mask.
            const float lastPlot=1200;
            for(float y=start+10;y<Mathf.Min(last,lastPlot);y+=10)Row(y);
            if(start<lastPlot && last>lastPlot)Row(lastPlot);
            Row(last);
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if(!IsActive() || mesh.currentVertCount!=4)return;
            var b=UIVertex.simpleVert;var d=b;
            mesh.PopulateUIVertex(ref b,1);mesh.PopulateUIVertex(ref d,3);
            mesh.Clear();
            NearBank(mesh,b,d);
        }
    }
}
