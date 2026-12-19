using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Keep the waterline and all foundations at the same scale on every screen.
    // The distant forest and the near canopy fill the extra space on taller phones.
    internal sealed class VillageMeadow : BaseMeshEffect
    {
        // Keep the full terrace and the bottom steps on the same scale as the buildings.
        // Only the distant treetops and the approach below the stairs may stretch.
        const float North=278,South=1200,UnitsPerPixel=1058f/811;
        float top,worldHeight;
        float ScreenY(float y)
        {
            if(y<North)return (top+68)/worldHeight*y/North;
            float bottom=top+68+(South-North)*UnitsPerPixel;
            if(y>South)return Mathf.Lerp(bottom/worldHeight,1,(y-South)/(1536-South));
            return (top+68+(y-North)*UnitsPerPixel)/worldHeight;
        }
        bool ruins;
        int stage=-1,sites;

        // Use the same crop and waterline as the completed painting, including on the
        // construction card. Only the near bank changes as the cats lay the paving.
        internal static VillageMeadow Cover(RawImage finished)
        {
            var dirt=PlazaVillage.Part(finished.transform.parent,"RuinedBank",PlazaVillage.Ruins,finished.uvRect);
            UiKit.Fill(dirt.rectTransform);
            dirt.transform.SetSiblingIndex(finished.transform.GetSiblingIndex()+1);
            var overlay=dirt.gameObject.AddComponent<VillageMeadow>();
            overlay.ruins=true;
            return overlay;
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
                float height=Mathf.Lerp(tl.position.y,br.position.y,worldHeight>0?ScreenY(y):Mathf.InverseLerp(first,last,y));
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
            for(float y=start+10;y<Mathf.Min(last,South);y+=10)Row(y);
            if(start<South && last>South)Row(South);
            Row(last);
        }

        internal void Layout(float offset,float height)
        {
            top=offset;worldHeight=height;graphic.SetVerticesDirty();
        }
        public override void ModifyMesh(VertexHelper mesh)
        {
            if(!IsActive() || mesh.currentVertCount!=4 || (!ruins && worldHeight<=0))return;
            var a=UIVertex.simpleVert;var b=a;var c=a;var d=a;
            mesh.PopulateUIVertex(ref a,0);mesh.PopulateUIVertex(ref b,1);
            mesh.PopulateUIVertex(ref c,2);mesh.PopulateUIVertex(ref d,3);
            mesh.Clear();
            if(ruins){NearBank(mesh,b,d);return;}
            void Strip(float y,float v)
            {
                var left=a;var right=d;
                left.position=Vector3.Lerp(b.position,a.position,y);
                right.position=Vector3.Lerp(c.position,d.position,y);
                left.uv0=Vector4.Lerp(b.uv0,a.uv0,v);
                right.uv0=Vector4.Lerp(c.uv0,d.uv0,v);
                int n=mesh.currentVertCount;
                mesh.AddVert(left);mesh.AddVert(right);
                if(n==0)return;
                mesh.AddTriangle(n-2,n-1,n);mesh.AddTriangle(n,n-1,n+1);
            }
            Strip(0,0);
            Strip(ScreenY(North),North/1536f);
            Strip(ScreenY(South),South/1536f);
            Strip(1,1);
        }
    }
}
