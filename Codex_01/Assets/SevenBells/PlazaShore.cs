using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    // Only retain the registered mill channel. Its reflection and water shader depend
    // on these original paper UVs. The town, meadow and bridge are separate objects.
    internal sealed class PlazaShore : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive() || vh.currentVertCount!=4)return;
            UIVertex a=UIVertex.simpleVert,b=a;
            vh.PopulateUIVertex(ref a,0);vh.PopulateUIVertex(ref b,2);
            vh.Clear();
            const int nx=66,ny=47;
            for(int j=0;j<=ny;j++)
            for(int i=0;i<=nx;i++)
            {
                float x=i*12f,y=j*12f;
                float u=x/1086,v=1-y/1448;
                float start=x<390?Mathf.Lerp(348,137,x/390):Mathf.Lerp(135,-42,(x-390)/362);
                float end=x<566?534-.207f*x:417-1.20f*(x-566);
                float cover=Mathf.Min(Mathf.Min(y-start,end-y),Mathf.Min(780-x,Mathf.Min(x,2*y)));
                float blend=Mathf.SmoothStep(0,1,cover/68);
                // Leave the building plot and the new riverside footpath clear.
                if(x<190 && y<220)blend=0;
                if(x>645 && y>134)blend*=1-Mathf.SmoothStep(0,1,(x-645)/37);
                var vert=a;
                vert.position=new Vector3(Mathf.Lerp(a.position.x,b.position.x,u),Mathf.Lerp(a.position.y,b.position.y,v),0);
                vert.uv0=new Vector2(Mathf.Lerp(a.uv0.x,b.uv0.x,u),Mathf.Lerp(a.uv0.y,b.uv0.y,v));
                vert.color.a=(byte)(a.color.a*blend);
                int n=vh.currentVertCount;
                vh.AddVert(vert);
                if(i==0 || j==0)continue;
                vh.AddTriangle(n-nx-2,n-nx-1,n);vh.AddTriangle(n,n-1,n-nx-2);
            }
        }
    }
}
