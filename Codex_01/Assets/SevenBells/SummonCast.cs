using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

namespace SevenBells
{
    // Articulated foreground cut from the matching illustration. All pivots are in the
    // artist's pixel coordinates (+y down). One shared projection keeps the FX registered
    // to the moving prop even as the viewport grows to the safe area.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed partial class SummonCast : MaskableGraphic
    {
        Texture2D atlas;
        public override Texture mainTexture=>atlas;
        int pool;
        float t,clock,pull,scale;
        V origin,frame;
        Rect crop;
        internal V PlatePoint(float x,float y)
        {
            var r=rectTransform.rect;
            return r.min+V.Scale(r.size,new V((x-crop.x)/crop.width,(1-y-crop.y)/crop.height));
        }
        internal V Focus,Source,Secondary,Tip;
        internal float HitTime,Raise,Jump;
        VertexHelper mesh;

        internal void Bind(int index,Texture2D image)
        {
            pool=index;atlas=image;
            raycastTarget=false;
            frame=index==0?new V(536,679):new V(1114,1412);
            SetMaterialDirty();
        }
        internal void Pose(Rect uv,float phase,float seconds,V drag,bool showcase=false)
        {
            crop=uv;
            t=seconds;
            clock=phase+Max(0,t);
            // For the smith the gesture is the starting height of the swing.
            // A committed swipe starts the lift at the height the player reached.
            pull=Clamp01(drag.y/120f)*(pool==0?1:1-Step(0,.22f));
            var rect=rectTransform.rect;
            V reference=pool==0?bar:pool==1?jewel:egg;
            var anchor=PlatePoint(reference.x/frame.x,reference.y/frame.y);
            scale=rect.height/(uv.height*frame.y);
            // On narrow phones keep the topknot and both sets of wings in frame.
            scale=Min(scale,rect.width/(pool==0?412:pool==1?850:902));
            float center=pool==0?268:pool==1?600:557;
            anchor.x=rect.center.x+(reference.x-center)*scale;
            if(showcase && pool!=2)
            {
                // The inventory has three fixed shortcuts along the lower left.
                // Fit the entire pose (including the upswing), either beside or above them.
                float left=pool==0?278:475,right=pool==0?69:282;
                float top=pool==0?212:395,bottom=pool==0?111:357;
                float height=Max(1,rect.height-24);
                float beside=Min(rect.width*.398f/(left+right),height/(top+bottom));
                float above=Min(rect.width*.574f/(left+right),(height-122)/(top+bottom));
                scale=Max(beside,above);
                float reserved=Clamp(height-beside*(top+bottom),0,122);
                anchor=new V(rect.xMax-rect.width*.03f-right*scale,
                    rect.center.y+.5f*(reserved-(top-bottom)*scale));
            }
            if(showcase && pool==2)
            {
                scale=Min(scale,rect.height/608);
                anchor=rect.center+V.up*(-75*scale);
            }
            origin=anchor-new V(reference.x,-reference.y)*scale;
            switch(pool)
            {
                case 0: SmithPose(showcase);break;
                case 1: JewelerPose();break;
                case 2: GardenPose();break;
            }
            SetVerticesDirty();
        }

        internal V CanvasPoint(float x,float y)=>origin+new V(x,-y)*scale;
        internal float Units(float pixels)=>scale*pixels;
        internal V Project(V p)=>CanvasPoint(p.x,p.y);
        float Step(float a,float b)=>SummonStageArt.Ease(t,a,b);
        static V Rotate(V p,float degrees)
        {
            float s=Sin(degrees*Deg2Rad),c=Cos(degrees*Deg2Rad);
            return new V(p.x*c-p.y*s,p.x*s+p.y*c);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(!atlas || scale<=0)return;
            mesh=vh;
            switch(pool)
            {
                case 0: Smith();break;
                case 1: Jeweler();break;
                case 2: Garden();break;
            }
            mesh=null;
        }
        void Vertex(V p,V src,Color32 color)
        {
            mesh.AddVert(Project(p),color,new V(src.x/1536f,1-src.y/1024f));
        }

        // A single rigid piece. Turn is its rotation out of the plane of the painting.
        void Draw(float x0,float y0,float x1,float y1,V pivot,V target,float angle,float size,float turn=0)
        {
            V across=Rotate(V.right,angle)*size,down=new V(-across.y,across.x);
            across*=Cos(turn*Deg2Rad);
            void Corner(float x,float y)=>Vertex(target+across*(x-pivot.x)+down*(y-pivot.y),new V(x,y),Color.white);
            int start=mesh.currentVertCount;
            Corner(x0,y0);Corner(x1,y0);Corner(x1,y1);Corner(x0,y1);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start,start+2,start+3);
        }

        // Articulated turn above the jeweler's belt, both feet remain planted.
        V BodyPoint(V src,V belt,V anchor,float angle,float size)
        {
            float weight=1-SummonStageArt.Ease(src.y,belt.y-111,belt.y+54);
            return anchor+Rotate(src-belt,angle*weight)*size;
        }
        void Body(V belt,V anchor,float angle,float size)
        {
            const int cols=18,rows=23;
            for(int j=0;j<=rows;j++)
            {
                float y=1024*j/(float)rows;
                const float end=916;
                for(int i=0;i<=cols;i++)
                {
                    V p=new V(i*end/cols,y);
                    int n=mesh.currentVertCount;
                    Vertex(BodyPoint(p,belt,anchor,angle,size),p,Color.white);
                    if(i==0 || j==0)continue;
                    mesh.AddTriangle(n-cols-2,n-cols-1,n);
                    mesh.AddTriangle(n-cols-2,n,n-1);
                }
            }
        }
    }
}
