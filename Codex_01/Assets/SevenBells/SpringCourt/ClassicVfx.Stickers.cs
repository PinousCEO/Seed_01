using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SevenBells
{
    // Illustrated stickers: drawn art that pops, flies, stretches and fades. Light to render:
    // one quad each, one atlas. The board is seen from above, so anything that happens on the
    // floor (a splash, a fire, a trap) lies flat on the tiles and is hidden by whatever stands on it;
    // things in the air and emblems face the lens.
    internal sealed partial class ClassicVfx
    {
        struct Decal2
        {
            public Sticker art; public Vector3 pos, vel, along;
            public float height, length, age, life, pop, fade, rot, spin, wobble, grow, flash;
            public bool floor;
        }
        sealed class StickerLayer
        {
            public readonly List<Vector3> verts=new List<Vector3>(256);
            public readonly List<Vector2> uv=new List<Vector2>(256);
            public readonly List<Color32> tint=new List<Color32>(256);
            public readonly List<int> tris=new List<int>(384);
            public Mesh mesh; public Material material; public GameObject holder;
            public void Clear(){verts.Clear();uv.Clear();tint.Clear();tris.Clear();}
            public void Upload(Bounds bounds)
            {
                mesh.Clear();
                if(verts.Count==0)return;
                mesh.SetVertices(verts);mesh.SetColors(tint);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0,false);mesh.bounds=bounds;
            }
        }
        readonly List<Decal2> stickers=new List<Decal2>(64);
        StickerLayer airLayer, floorLayer; Texture2D stickerAtlas;

        StickerLayer NewLayer(string name,CompareFunction depth,int queue)
        {
            var layer=new StickerLayer();
            layer.material=new Material(Resources.Load<Shader>("Expedition/PetSticker")){name=name,mainTexture=stickerAtlas,renderQueue=queue};
            layer.material.SetFloat("_ZTest",(float)depth);
            layer.mesh=new Mesh{name=name};layer.mesh.MarkDynamic();
            layer.holder=Holder(name,iceParent,iceLayer,layer.mesh,layer.material);
            return layer;
        }
        void PrepareStickers()
        {
            if(airLayer!=null)return;
            stickerAtlas=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="Pet stickers",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            stickerAtlas.LoadImage(Resources.Load<TextAsset>("Expedition/PetStickers").bytes,true);
            floorLayer=NewLayer("ClassicVfxFloorStickers",CompareFunction.LessEqual,3010);
            airLayer=NewLayer("ClassicVfxStickers",CompareFunction.Always,3040);
        }

        // height is the drawn height in world units; width follows the art. pop: seconds of overshoot on arrival.
        void Stick(Sticker art,Vector3 pos,float height,float at,float life,float pop=.14f,float fade=.18f,Vector3 vel=default,
            float rot=0,float spin=0,float wobble=0,float grow=0,float flash=0,bool floor=false)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=pos,vel=vel,height=height,age=-at,life=life,pop=pop,fade=fade,rot=rot,spin=spin,wobble=wobble,grow=grow,flash=flash,floor=floor});
        }
        // Art stretched from a to b, such as a jet. It thins away over its life.
        void Stretch(Sticker art,Vector3 a,Vector3 b,float width,float at,float life)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=a,along=b-a,height=width,length=(b-a).magnitude,age=-at,life=life,pop=.06f,fade=life*.5f});
        }

        void TickStickers(float dt,Vector3 right,Vector3 up,Vector3 forward)
        {
            if(airLayer==null)return;
            airLayer.Clear();floorLayer.Clear();
            // The floor's own axes, as they appear on screen.
            var floorUp=Vector3.ProjectOnPlane(up,Vector3.up);
            floorUp=floorUp.sqrMagnitude<.0001f?Vector3.forward:floorUp.normalized;
            var floorRight=Vector3.Cross(Vector3.up,floorUp);
            for(int i=stickers.Count-1;i>=0;i--){
                var s=stickers[i];
                if(s.age>=s.life){stickers.RemoveAt(i);continue;}
                if(s.age>=0){
                    float t=s.age,left=s.life-t;
                    float k=s.pop>0?Mathf.Clamp01(t/s.pop):1;
                    float scale=1-Mathf.Pow(1-k,3)+(k<1?.26f*Mathf.Sin(k*Mathf.PI):0);
                    float alpha=Mathf.Clamp01(left/Mathf.Max(.001f,s.fade));
                    var cell=StickerSheet.Cells[(int)s.art];
                    var layer=s.floor?floorLayer:airLayer;
                    Vector3 ax=s.floor?floorRight:right, ay=s.floor?floorUp:up;
                    Vector3 x,y,o=s.floor?s.pos+Vector3.up*.12f:s.pos-forward*1.6f;
                    if(s.length>0){
                        // Anchored at its start; narrows as it fades.
                        var dir=s.along.normalized;var side=Vector3.Cross(dir,forward).normalized;
                        float thin=Mathf.Lerp(.25f,1,alpha)*scale;
                        y=dir*(s.length*.5f);x=side*(s.height*.5f*thin);o+=y;
                    }else{
                        float h=s.height*scale*Mathf.Max(.05f,1+s.grow*t);
                        float squash=s.wobble>0?1+s.wobble*Mathf.Sin(t*19)*Mathf.Exp(-t*5):1;
                        float w=h*cell.width/cell.height*(2-squash);
                        float rad=(s.rot+s.spin*t)*Mathf.Deg2Rad,cs=Mathf.Cos(rad),sn=Mathf.Sin(rad);
                        x=(ax*cs+ay*sn)*(w*.5f);y=(ay*cs-ax*sn)*(h*.5f*squash);
                    }
                    int n=layer.verts.Count;
                    layer.verts.Add(o-x-y);layer.verts.Add(o-x+y);layer.verts.Add(o+x+y);layer.verts.Add(o+x-y);
                    layer.uv.Add(new Vector2(cell.xMin,cell.yMin));layer.uv.Add(new Vector2(cell.xMin,cell.yMax));
                    layer.uv.Add(new Vector2(cell.xMax,cell.yMax));layer.uv.Add(new Vector2(cell.xMax,cell.yMin));
                    byte white=(byte)(127+128*Mathf.Clamp01(s.flash*Mathf.Exp(-t*18)));
                    var tint=new Color32(white,255,255,(byte)(255*alpha));
                    for(int j=0;j<4;j++)layer.tint.Add(tint);
                    layer.tris.Add(n);layer.tris.Add(n+1);layer.tris.Add(n+2);layer.tris.Add(n);layer.tris.Add(n+2);layer.tris.Add(n+3);
                    s.pos+=s.vel*dt;
                }
                s.age+=dt;stickers[i]=s;
            }
            var bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            airLayer.Upload(bounds);floorLayer.Upload(bounds);
        }

        void ClearStickers(){stickers.Clear();if(airLayer!=null){airLayer.mesh.Clear();floorLayer.mesh.Clear();}}
        void DisposeStickers()
        {
            if(airLayer==null)return;
            foreach(var layer in new[]{airLayer,floorLayer}){
                Object.Destroy(layer.mesh);Object.Destroy(layer.material);
                if(layer.holder)Object.Destroy(layer.holder);
            }
            Object.Destroy(stickerAtlas);
        }

        // ---- motions ----
        // Art flies from a to b with its top leading (or its bottom, when flipped).
        void Fly(Sticker art,Vector3 a,Vector3 b,float T,float height,float at=0,float spin=0,bool flip=false)
        {
            var dir=(b-a).normalized;
            float rot=Mathf.Atan2(-Vector3.Dot(dir,R),Vector3.Dot(dir,U))*Mathf.Rad2Deg+(flip?180:0);
            Stick(art,a,height,at,T,.05f,.03f,(b-a)/T,rot,spin);
        }
        // Something dropping out of the sky onto a spot, seen from above: it starts large and
        // close to the lens and shrinks onto its target.
        void Plunge(Sticker art,Vector3 target,float height,float T,float at=0,float spin=0,float rot=0)
        {
            var start=target+U*(height*.5f)+R*(height*.25f);
            Stick(art,start,height*2.6f,at,T,0,.02f,(target-start)/T,rot,spin,0,-(1-1/2.6f)/T);
        }
        // Art bursts into place facing the lens: overshoot, white flash, hold, fade.
        void Pop(Sticker art,Vector3 pos,float height,float at,float life=.6f,float rot=0,float spin=0,float grow=.1f) =>
            Stick(art,pos,height,at,life,.13f,.18f,default,rot,spin,.18f,grow,1);
        // The same, lying on the floor.
        void Floor(Sticker art,Vector3 ground,float size,float at,float life=.6f,float rot=0,float spin=0,float grow=.2f) =>
            Stick(art,ground,size,at,life,.13f,.2f,default,rot,spin,0,grow,1,true);
        // Small pieces skid outwards over the floor from a point.
        void Skid(Sticker art,Vector3 centre,int n,float size,float reach,float at,float life=.3f)
        {
            for(int i=0;i<n;i++){
                float a=(i+Rand(-.3f,.3f))*6.2832f/n;var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                Fly(art,centre+dir*(reach*.25f),centre+dir*(reach*Rand(.8f,1.1f)),life,size*Rand(.8f,1.15f),at);
            }
        }
        // A small steady badge for a state that lasts between turns.
        void Badge(Sticker art,Vector3 pos,float height) => Stick(art,pos,height,0,1.32f,0,.08f);
        void FloorBadge(Sticker art,Vector3 ground,float size) => Stick(art,ground,size,0,1.32f,0,.08f,default,0,0,0,0,0,true);

        // ---- emblems in front of the gate ----
        void HoneyShieldArt(Vector3 ground,float u)
        {
            var g=ground+U*(.85f*u);
            Stick(Sticker.HoneyShield,g,2.3f*u,0,1.15f,.2f,.2f,default,0,0,.12f,.02f,1);
            for(int i=0;i<3;i++){
                float side=i==1?1:-1;
                var start=g+R*(side*(1.5f+.2f*i)*u)+U*((i-1)*.5f*u);
                Stick(Sticker.Bee,start,.5f*u,.12f+i*.1f,.95f-i*.1f,.12f,.15f,-R*(side*1.1f*u)+U*(.35f*u),0,0,.25f);
            }
            Spray(g,14,2.4f*u,.5f,C(255,244,190),C(255,176,36),.1f,0,2.2f,.06f*u);
        }
        void ShieldArt(Sticker art,Vector3 ground,float u,float height,Color32 light,Color32 deep)
        {
            var g=ground+U*(.85f*u);
            Stick(art,g,height*u,0,1.1f,.2f,.2f,default,0,0,.12f,.02f,1);
            Spray(g,14,2.4f*u,.5f,light,deep,.1f,0,2.2f,.06f*u);
        }

        // Equipment passives, spell riders and lasting states, as drawn art.
        bool GearArt(BattleCue cue,Vector3 from,Vector3 ground,float u,bool sustain)
        {
            float T=ContactTime(cue);
            var to=ground+U*(.3f*u);
            var head=ground+U*(.66f*u);
            var gate=ground+U*(.85f*u);
            switch(cue){
                case BattleCue.Toll:
                    // The great bell swings over the middle of the field and its rings sweep every lane.
                    for(int i=0;i<3;i++){
                        Ring(ground,.6f*u,(6f+2.5f*i)*u,.7f,C(226,236,255),i*.16f);
                        Warp(ground,.8f*u,(7f+2.5f*i)*u,.6f,.5f,C(200,216,255),i*.16f);
                    }
                    Shake(.05f,.05f);
                    return true;
                case BattleCue.Heal:
                    Pop(Sticker.HealPlus,gate,1.5f*u,0,.9f);
                    Spray(gate,12,2.2f*u,.5f,HealLight,HealGreen,.1f,0,2.2f,.06f*u);
                    return true;
                case BattleCue.Buff:
                    Stick(Sticker.BuffUp,gate-U*(.3f*u),1.6f*u,0,.85f,.13f,.2f,U*(.9f*u),0,0,.15f,0,1);
                    return true;
                case BattleCue.ExtraHit:
                    Pop(Sticker.HitBurst,to,1.25f*u,T,.34f,Rand(0,40));
                    return true;
                case BattleCue.Arc:
                    Stretch(Sticker.Bolt,from+U*(.3f*u),to,.55f*u,0,.3f);
                    Pop(Sticker.HitBurst,to,1.0f*u,T,.3f);
                    return true;
                case BattleCue.Slow:
                    if(sustain){Badge(Sticker.Snowflake,head+R*(.34f*u),.42f*u);return true;}
                    Floor(Sticker.Snowflake,ground,1.6f*u,0,.8f,0,50);
                    return true;
                case BattleCue.Poison:
                    if(sustain){Badge(Sticker.PoisonDrop,head-R*(.34f*u),.44f*u);return true;}
                    Pop(Sticker.PoisonDrop,head+U*(.2f*u),1.0f*u,0,.7f);
                    return true;
                case BattleCue.Burn:
                    if(sustain){Badge(Sticker.Ember,head+U*(.05f*u),.44f*u);return true;}
                    Floor(Sticker.FireBurst,ground,1.5f*u,0,.5f,Rand(0,360));
                    return true;
                case BattleCue.Mark:
                    if(!sustain)return false;
                    Badge(Sticker.Crosshair,head+U*(.1f*u),.5f*u);
                    return true;
                case BattleCue.Mirror:
                    if(sustain){Badge(Sticker.MirrorPane,ground+U*(.5f*u),1.1f*u);return true;}
                    Pop(Sticker.MirrorPane,ground+U*(.5f*u),1.3f*u,0,1.3f,0,0,0);
                    return true;
                case BattleCue.MirrorBurst:
                    Pop(Sticker.GlassBurst,to,1.7f*u,0,.42f,Rand(0,40));
                    return true;
                case BattleCue.FireFloor:
                    if(sustain){FloorBadge(Sticker.FireBurst,ground,.95f*u);return true;}
                    Floor(Sticker.FireBurst,ground,1.3f*u,0,1.3f,Rand(0,360),20,0);
                    return true;
                case BattleCue.Trap:
                    if(sustain){FloorBadge(Sticker.ThornRing,ground,.95f*u);return true;}
                    Floor(Sticker.ThornRing,ground,1.05f*u,0,1.3f,0,0,0);
                    return true;
                case BattleCue.TrapSprung:
                    Pop(Sticker.VineWrap,to+U*(.2f*u),1.6f*u,0,.8f);
                    return true;
                default:return false;
            }
        }
    }
}
