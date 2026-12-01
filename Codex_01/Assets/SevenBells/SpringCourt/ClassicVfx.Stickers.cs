using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // Illustrated stickers: drawn art that pops, flies, stretches and fades. Light to render:
    // one quad each, one atlas, one draw call.
    internal sealed partial class ClassicVfx
    {
        struct Decal2
        {
            public Sticker art; public Vector3 pos, vel, along;
            public float height, length, age, life, pop, fade, rot, spin, gravity, wobble, grow, flash;
        }
        readonly List<Decal2> stickers=new List<Decal2>(64);
        readonly List<Vector3> stickerVerts=new List<Vector3>(256);
        readonly List<Vector2> stickerUv=new List<Vector2>(256);
        readonly List<Color32> stickerTint=new List<Color32>(256);
        readonly List<int> stickerTris=new List<int>(384);
        Mesh stickerMesh; Material stickerMaterial; Texture2D stickerAtlas; GameObject stickerHolder;

        void PrepareStickers()
        {
            if(stickerMesh)return;
            stickerAtlas=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="Pet stickers",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            stickerAtlas.LoadImage(Resources.Load<TextAsset>("Expedition/PetStickers").bytes,true);
            stickerMaterial=new Material(Resources.Load<Shader>("Expedition/PetSticker")){name="Pet stickers",mainTexture=stickerAtlas};
            stickerMesh=new Mesh{name="Pet stickers"};stickerMesh.MarkDynamic();
            stickerHolder=Holder("ClassicVfxStickers",iceParent,iceLayer,stickerMesh,stickerMaterial);
        }

        // height is the drawn height in world units; width follows the art. pop: seconds of overshoot on arrival.
        void Stick(Sticker art,Vector3 pos,float height,float at,float life,float pop=.14f,float fade=.18f,Vector3 vel=default,
            float rot=0,float spin=0,float gravity=0,float wobble=0,float grow=0,float flash=0)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=pos,vel=vel,height=height,age=-at,life=life,pop=pop,fade=fade,rot=rot,spin=spin,gravity=gravity,wobble=wobble,grow=grow,flash=flash});
        }
        // Art stretched from a to b, such as a jet. It thins away over its life.
        void Stretch(Sticker art,Vector3 a,Vector3 b,float width,float at,float life)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=a,along=b-a,height=width,length=(b-a).magnitude,age=-at,life=life,pop=.06f,fade=life*.5f});
        }

        void TickStickers(float dt,Vector3 right,Vector3 up,Vector3 forward)
        {
            if(!stickerMesh)return;
            stickerVerts.Clear();stickerUv.Clear();stickerTint.Clear();stickerTris.Clear();
            for(int i=stickers.Count-1;i>=0;i--){
                var s=stickers[i];
                if(s.age>=s.life){stickers.RemoveAt(i);continue;}
                if(s.age>=0){
                    float t=s.age,left=s.life-t;
                    float k=s.pop>0?Mathf.Clamp01(t/s.pop):1;
                    float scale=1-Mathf.Pow(1-k,3)+(k<1?.26f*Mathf.Sin(k*Mathf.PI):0);
                    float alpha=Mathf.Clamp01(left/Mathf.Max(.001f,s.fade));
                    var cell=StickerSheet.Cells[(int)s.art];
                    Vector3 x,y,o=s.pos-forward*1.6f;
                    if(s.length>0){
                        // Anchored at its start; narrows as it fades.
                        var dir=s.along.normalized;var side=Vector3.Cross(dir,forward).normalized;
                        float thin=Mathf.Lerp(.25f,1,alpha)*scale;
                        y=dir*(s.length*.5f);x=side*(s.height*.5f*thin);o+=y;
                    }else{
                        float h=s.height*scale*(1+s.grow*t);
                        float squash=s.wobble>0?1+s.wobble*Mathf.Sin(t*19)*Mathf.Exp(-t*5):1;
                        float w=h*cell.width/cell.height*(2-squash);
                        float rad=(s.rot+s.spin*t)*Mathf.Deg2Rad,cs=Mathf.Cos(rad),sn=Mathf.Sin(rad);
                        x=(right*cs+up*sn)*(w*.5f);y=(up*cs-right*sn)*(h*.5f*squash);
                    }
                    int n=stickerVerts.Count;
                    stickerVerts.Add(o-x-y);stickerVerts.Add(o-x+y);stickerVerts.Add(o+x+y);stickerVerts.Add(o+x-y);
                    stickerUv.Add(new Vector2(cell.xMin,cell.yMin));stickerUv.Add(new Vector2(cell.xMin,cell.yMax));
                    stickerUv.Add(new Vector2(cell.xMax,cell.yMax));stickerUv.Add(new Vector2(cell.xMax,cell.yMin));
                    byte white=(byte)(127+128*Mathf.Clamp01(s.flash*Mathf.Exp(-t*18)));
                    var tint=new Color32(white,255,255,(byte)(255*alpha));
                    for(int j=0;j<4;j++)stickerTint.Add(tint);
                    stickerTris.Add(n);stickerTris.Add(n+1);stickerTris.Add(n+2);stickerTris.Add(n);stickerTris.Add(n+2);stickerTris.Add(n+3);
                    s.vel-=up*(s.gravity*dt);s.pos+=s.vel*dt;
                }
                s.age+=dt;stickers[i]=s;
            }
            stickerMesh.Clear();
            if(stickerVerts.Count>0){
                stickerMesh.SetVertices(stickerVerts);stickerMesh.SetColors(stickerTint);stickerMesh.SetUVs(0,stickerUv);stickerMesh.SetTriangles(stickerTris,0,false);
                stickerMesh.bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            }
        }

        void ClearStickers(){stickers.Clear();if(stickerMesh)stickerMesh.Clear();}
        void DisposeStickers()
        {
            if(!stickerMesh)return;
            Object.Destroy(stickerMesh);Object.Destroy(stickerMaterial);Object.Destroy(stickerAtlas);
            if(stickerHolder)Object.Destroy(stickerHolder);
        }

        // ---- the two approved samples, as illustrations ----
        void HoneyShieldArt(Vector3 ground,float u)
        {
            var g=ground+U*(.85f*u);
            Stick(Sticker.HoneyShield,g,2.3f*u,0,1.15f,.2f,.2f,default,0,0,0,.12f,.02f,1);
            for(int i=0;i<3;i++){
                float side=i==1?1:-1;
                var start=g+R*(side*(1.5f+.2f*i)*u)+U*((i-1)*.5f*u);
                Stick(Sticker.Bee,start,.5f*u,.12f+i*.1f,.95f-i*.1f,.12f,.15f,-R*(side*1.1f*u)+U*(.35f*u),side>0?0:0,0,0,.25f);
            }
            for(int i=0;i<5;i++)
                Stick(Sticker.HoneyDrop,g+R*Rand(-.7f,.7f)*u-U*(.6f*u),Rand(.22f,.34f)*u,.3f+i*.09f,.6f,.08f,.15f,-U*(.3f*u),0,0,6f*u);
            Spray(g,14,2.4f*u,.5f,C(255,244,190),C(255,176,36),.1f,5,2.2f,.06f*u);
        }
        // A drawn shield pops up in front of the gate, holds, and fades.
        void ShieldArt(Sticker art,Vector3 ground,float u,float height,Color32 light,Color32 deep)
        {
            var g=ground+U*(.85f*u);
            Stick(art,g,height*u,0,1.1f,.2f,.2f,default,0,0,0,.12f,.02f,1);
            Spray(g,14,2.4f*u,.5f,light,deep,.1f,5,2.2f,.06f*u);
        }
    }
}
