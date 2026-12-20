using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    // Use the same projection for both sides of a prop. The egg goes behind the
    // front edge of the basket and the smith's tongs pass over the anvil.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SummonOverlap : MaskableGraphic
    {
        Texture plate;
        SummonCast cast;
        Rect crop;
        int pool;
        bool behind;
        public override Texture mainTexture=>plate;
        static readonly V[] lining={new(503,411),new(553,368),new(580,355),new(623,359),
            new(696,367),new(773,373),new(840,368),new(934,356),new(970,356),new(1002,378),new(1026,421)};
        internal void Bind(int index,Texture image,bool back)
        {
            pool=index;plate=image;behind=back;
            SetMaterialDirty();
        }
        internal void Match(Rect uv,SummonCast actors)
        {
            if((pool!=0 || behind) && cast==actors && crop==uv)return;
            crop=uv;cast=actors;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if(!plate || !cast)return;
            if(pool==0 && !behind){cast.SmithBodyMesh(mesh);return;}
            void Add(V p)
            {
                var uv=pool==0?new V(p.x/1312,1-p.y/1199):pool==1?new V(p.x/1197,1-p.y/1315):new V(p.x/1536,1-p.y/1024);
                var pos=pool==0?cast.AnvilPoint(p):pool==1?cast.TablePoint(p):cast.StandPoint(p);
                mesh.AddVert(pos,Color.white,uv);
            }
            void Join()
            {
                int n=mesh.currentVertCount;
                mesh.AddTriangle(n-4,n-3,n-2);
                mesh.AddTriangle(n-3,n-1,n-2);
            }
            void Strip(float left,float top,float right,float bottom)
            {
                Add(new V(left,top));Add(new V(left,bottom));
                Add(new V(right,top));Add(new V(right,bottom));
                Join();
            }
            if(behind)
            {
                if(pool==0){Strip(783,844,1302,1136);Strip(840,810,1302,844);}
                else if(pool==1)Strip(0,0,1197,1315);
                else Strip(0,224,1536,900);
                return;
            }
            if(pool==1){Strip(0,645,468,1315);return;}
            foreach(var p in lining)
            {
                Add(p);
                Add(new V(p.x,525));
                if(mesh.currentVertCount>2)Join();
            }
        }
    }
}
