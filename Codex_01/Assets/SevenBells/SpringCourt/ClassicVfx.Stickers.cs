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
            public Sticker art; public Vector3 pos, vel, acc, along, arm;
            public float height, length, age, life, pop, fade, rot, spin, wobble, grow, flash, hop;
            // frames: a flipbook of that many pictures from `art` on, played at fps, looping or held on the last.
            // sway: the free end waves sideways by this share of the width; above zero the top is free, below zero the bottom.
            // arm: an offset from the moving centre that turns by `whirl` degrees a second and lengthens by `fling` a second.
            // sink: seconds over which it shrinks away at the end instead of only fading.
            // veil: how far it lets the field show through, from 0 (solid) to 1 (not there).
            public float fps, sway, whirl, fling, phase, sink, veil;
            public int frames;
            // aim: the top of the art follows its path. once: drawn for a single frame. foot: pos is the bottom of the art.
            public bool floor, aim, once, loop, foot;
        }
        sealed class StickerLayer
        {
            public readonly List<Vector3> verts=new List<Vector3>(256);
            public readonly List<Vector2> uv=new List<Vector2>(256);
            public readonly List<Color32> tint=new List<Color32>(256);
            public readonly List<int> tris=new List<int>(384);
            public Mesh mesh; public Material material; public GameObject holder;
            // Width over height of the sheet: cells are kept in UV space, so a sheet that is not square needs this to draw true.
            public float aspect=1;
            public void Clear(){verts.Clear();uv.Clear();tint.Clear();tris.Clear();}
            public void Upload(Bounds bounds)
            {
                mesh.Clear();
                if(verts.Count==0)return;
                mesh.SetVertices(verts);mesh.SetColors(tint);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0,false);mesh.bounds=bounds;
            }
        }
        readonly List<Decal2> stickers=new List<Decal2>(64);
        // Companion art and spell art are two sheets, so each has its own pair of layers.
        // Spell art is drawn over companion art.
        StickerLayer airLayer, floorLayer, spellAir, spellFloor; Texture2D stickerAtlas, spellAtlas;
        // False when the spell sheet is missing; spells then keep their modelled look.
        internal bool SpellArt {get{PrepareStickers();return spellAir!=null;}}

        StickerLayer NewLayer(string name,Texture2D atlas,CompareFunction depth,int queue)
        {
            var layer=new StickerLayer();
            layer.material=new Material(Resources.Load<Shader>("Expedition/PetSticker")){name=name,mainTexture=atlas,renderQueue=queue};
            layer.material.SetFloat("_ZTest",(float)depth);
            layer.aspect=atlas.width/(float)atlas.height;
            layer.mesh=new Mesh{name=name};layer.mesh.MarkDynamic();
            layer.holder=Holder(name,iceParent,iceLayer,layer.mesh,layer.material);
            return layer;
        }
        void PrepareStickers()
        {
            if(airLayer!=null)return;
            stickerAtlas=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="Pet stickers",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            stickerAtlas.LoadImage(GameContent.Load<TextAsset>("Expedition/PetStickers").bytes,true);
            floorLayer=NewLayer("ClassicVfxFloorStickers",stickerAtlas,CompareFunction.LessEqual,3010);
            airLayer=NewLayer("ClassicVfxStickers",stickerAtlas,CompareFunction.Always,3040);
            var sheet=SpellSheet();
            if(sheet==null)return;
            spellAtlas=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="Spell stickers",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            if(!spellAtlas.LoadImage(sheet,true)){Object.Destroy(spellAtlas);spellAtlas=null;return;}
            spellFloor=NewLayer("ClassicVfxFloorSpellArt",spellAtlas,CompareFunction.LessEqual,3012);
            spellAir=NewLayer("ClassicVfxSpellArt",spellAtlas,CompareFunction.Always,3042);
        }
        static byte[] SpellSheet()
        {
            var packed=EntryContent.Get<TextAsset>("SpellStickers");
            if(packed)return packed.bytes;
#if (UNITY_STANDALONE || UNITY_STANDALONE_WIN) && !UNITY_EDITOR
            // Existing standalone installs can receive the new artwork alongside the player.
            string file=System.IO.Path.Combine(Application.streamingAssetsPath,"Stickers","SpellStickers.png");
            try{if(System.IO.File.Exists(file))return System.IO.File.ReadAllBytes(file);}
            catch(System.IO.IOException e){Debug.LogWarning(e.Message);}
#endif
            return null;
        }

        // height is the drawn height in world units; width follows the art. pop: seconds of overshoot on arrival.
        void Stick(Sticker art,Vector3 pos,float height,float at,float life,float pop=.14f,float fade=.18f,Vector3 vel=default,
            float rot=0,float spin=0,float wobble=0,float grow=0,float flash=0,bool floor=false)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=pos,vel=vel,height=height,age=-at,life=life,pop=pop,fade=fade,rot=rot,spin=spin,wobble=wobble,grow=grow,flash=flash,floor=floor});
        }
        // Art stretched from a to b, such as a jet. It thins away over its life.
        void Stretch(Sticker art,Vector3 a,Vector3 b,float width,float at,float life,bool floor=false)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=a,along=b-a,height=width,length=(b-a).magnitude,age=-at,life=life,pop=.06f,fade=life*.5f,floor=floor});
        }

        void TickStickers(float dt,Vector3 right,Vector3 up,Vector3 forward)
        {
            if(airLayer==null)return;
            airLayer.Clear();floorLayer.Clear();spellAir?.Clear();spellFloor?.Clear();
            // Live lines go in first so that pictures (a burst where a bolt lands) sit on top of them.
            if(spellAir!=null)TickLines(dt,forward);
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
                    if(s.sink>0)scale*=Mathf.SmoothStep(0,1,left/s.sink);
                    // A fade shorter than two frames is a cut: faded, the last frame of a shot would be nearly
                    // clear and leave a hole before the burst that takes over from it.
                    float alpha=s.once || s.fade<.035f?1:Mathf.Clamp01(left/s.fade);
                    if(s.veil>0)alpha*=1-s.veil;
                    int frame=0;
                    if(s.frames>1){frame=(int)(t*s.fps);frame=s.loop?frame%s.frames:Mathf.Min(frame,s.frames-1);}
                    var cell=StickerSheet.Cells[(int)s.art+frame];
                    var layer=(int)s.art<StickerSheet.SpellFirst?(s.floor?floorLayer:airLayer):s.floor?spellFloor:spellAir;
                    if(layer==null){stickers.RemoveAt(i);continue;}
                    Vector3 ax=s.floor?floorRight:right, ay=s.floor?floorUp:up;
                    var at=s.pos+s.vel*t+s.acc*(.5f*t*t);
                    if(s.arm!=Vector3.zero){
                        float swing=s.whirl*t*Mathf.Deg2Rad,sc=Mathf.Cos(swing),ss=Mathf.Sin(swing);
                        float armX=Vector3.Dot(s.arm,ax),armY=Vector3.Dot(s.arm,ay);
                        at+=(ax*(armX*sc-armY*ss)+ay*(armX*ss+armY*sc))*Mathf.Max(0,1+s.fling*t);
                    }
                    Vector3 x,y,o=s.floor?at+Vector3.up*.12f:at-forward*1.6f;
                    if(s.length>0){
                        // Anchored at its start; narrows as it fades.
                        var dir=s.along.normalized;var side=(s.floor?Vector3.Cross(Vector3.up,dir):Vector3.Cross(dir,forward)).normalized;
                        float thin=Mathf.Lerp(.25f,1,alpha)*scale;
                        y=dir*(s.length*.5f);x=side*(s.height*.5f*thin);o+=y;
                    }else{
                        float h=s.height*scale*Mathf.Max(.05f,1+s.grow*t);
                        // A thrown thing seen from above swells as it rises towards the lens.
                        if(s.hop!=0)h*=1+s.hop*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/s.life));
                        float squash=s.wobble>0?1+s.wobble*Mathf.Sin(t*19)*Mathf.Exp(-t*5):1;
                        float w=h*cell.width/cell.height*layer.aspect*(2-squash);
                        float turn=s.rot+(s.spin+s.whirl)*t;
                        if(s.aim){
                            var heading=s.vel+s.acc*t;
                            if(heading.sqrMagnitude>.000001f)turn+=Mathf.Atan2(-Vector3.Dot(heading,ax),Vector3.Dot(heading,ay))*Mathf.Rad2Deg;
                        }
                        float rad=turn*Mathf.Deg2Rad,cs=Mathf.Cos(rad),sn=Mathf.Sin(rad);
                        x=(ax*cs+ay*sn)*(w*.5f);y=(ay*cs-ax*sn)*(h*.5f*squash);
                        if(s.foot)o+=y;
                    }
                    int n=layer.verts.Count;
                    byte white=(byte)(127+128*Mathf.Clamp01(s.flash*Mathf.Exp(-t*18)));
                    var tint=new Color32(white,255,255,(byte)(255*alpha));
                    if(s.sway!=0 && s.length<=0){
                        // Cut into bands so the free end can wave: a flame licking, a tail streaming.
                        const int cuts=5;
                        var lateral=x*(2*Mathf.Abs(s.sway));
                        for(int j=0;j<=cuts;j++){
                            float v=j/(float)cuts,free=s.sway>0?v:1-v;
                            var mid=o+y*(2*v-1)+lateral*(free*free*Mathf.Sin(s.phase+t*13f-free*3.4f));
                            layer.verts.Add(mid-x);layer.verts.Add(mid+x);
                            float row=Mathf.Lerp(cell.yMin,cell.yMax,v);
                            layer.uv.Add(new Vector2(cell.xMin,row));layer.uv.Add(new Vector2(cell.xMax,row));
                            layer.tint.Add(tint);layer.tint.Add(tint);
                            if(j==0)continue;
                            int b=n+j*2-2;
                            layer.tris.Add(b);layer.tris.Add(b+2);layer.tris.Add(b+1);layer.tris.Add(b+1);layer.tris.Add(b+2);layer.tris.Add(b+3);
                        }
                    }else{
                        layer.verts.Add(o-x-y);layer.verts.Add(o-x+y);layer.verts.Add(o+x+y);layer.verts.Add(o+x-y);
                        layer.uv.Add(new Vector2(cell.xMin,cell.yMin));layer.uv.Add(new Vector2(cell.xMin,cell.yMax));
                        layer.uv.Add(new Vector2(cell.xMax,cell.yMax));layer.uv.Add(new Vector2(cell.xMax,cell.yMin));
                        for(int j=0;j<4;j++)layer.tint.Add(tint);
                        layer.tris.Add(n);layer.tris.Add(n+1);layer.tris.Add(n+2);layer.tris.Add(n);layer.tris.Add(n+2);layer.tris.Add(n+3);
                    }
                    if(s.once)s.age=s.life;
                }
                s.age+=dt;stickers[i]=s;
            }
            var bounds=new Bounds(lens.transform.position+forward*10,Vector3.one*200);
            airLayer.Upload(bounds);floorLayer.Upload(bounds);spellAir?.Upload(bounds);spellFloor?.Upload(bounds);
        }

        void ClearStickers()
        {
            stickers.Clear();ribbons.Clear();
            if(airLayer==null)return;
            airLayer.mesh.Clear();floorLayer.mesh.Clear();
            if(spellAir!=null){spellAir.mesh.Clear();spellFloor.mesh.Clear();}
        }
        void DisposeStickers()
        {
            if(airLayer==null)return;
            foreach(var layer in new[]{airLayer,floorLayer,spellAir,spellFloor}){
                if(layer==null)continue;
                Object.Destroy(layer.mesh);Object.Destroy(layer.material);
                if(layer.holder)Object.Destroy(layer.holder);
            }
            Object.Destroy(stickerAtlas);
            if(spellAtlas)Object.Destroy(spellAtlas);
        }

        // ---- motions ----
        // Art flies from a to b with its top leading (or its bottom, when flipped).
        void Fly(Sticker art,Vector3 a,Vector3 b,float T,float height,float at=0,float spin=0,bool flip=false)
        {
            var dir=(b-a).normalized;
            float rot=Mathf.Atan2(-Vector3.Dot(dir,R),Vector3.Dot(dir,U))*Mathf.Rad2Deg+(flip?180:0);
            Stick(art,a,height,at,T,.05f,.03f,(b-a)/T,rot,spin);
        }
        // The same along a bowed path: it swings out sideways by `bow` and its nose follows the curve.
        void Curve(Sticker art,Vector3 a,Vector3 b,float T,float height,float bow,float at=0,float hop=0)
        {
            PrepareStickers();needsTick=true;
            var path=b-a;var side=Vector3.Cross(lens.transform.forward,path).normalized;
            stickers.Add(new Decal2{art=art,pos=a,vel=path/T+side*(4*bow/T),acc=side*(-8*bow/(T*T)),height=height,age=-at,life=T,
                pop=.05f,fade=.03f,aim=true,hop=hop});
        }
        // Something thrown: it flies in a straight line over the floor and swells at the top of its arc.
        void Toss(Sticker art,Vector3 a,Vector3 b,float T,float height,float at=0,float spin=0,float hop=.55f)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=a,vel=(b-a)/T,height=height,age=-at,life=T,pop=.05f,fade=.03f,spin=spin,hop=hop,aim=spin==0});
        }
        // Art that sweeps over the floor with its top leading, such as a wave front.
        void Roll(Sticker art,Vector3 a,Vector3 b,float T,float height,float at=0,float grow=0,bool floor=true)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=a,vel=(b-a)/T,height=height,age=-at,life=T,pop=.07f,fade=T*.3f,grow=grow,aim=true,floor=floor});
        }
        // Art shown for this frame only, for things steered frame by frame.
        void Now(Sticker art,Vector3 pos,float height,float rot)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,pos=pos,height=height,rot=rot,life=1,once=true});
        }
        // The same for a flipbook that waves: the frame and the wave are taken from the clock.
        void Now(Sticker art,int frames,float fps,Vector3 pos,float height,float rot,float sway)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art+(int)(clock*fps)%frames,pos=pos,height=height,rot=rot,life=1,once=true,sway=sway,phase=clock*13f});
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
        bool GearArt(BattleCue cue,Vector3 from,Vector3 ground,float u,bool sustain,bool bottle)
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
                    Stick(Sticker.HealPlus,gate,1.05f*u,0,.74f,.12f,.24f,U*(.4f*u));
                    Glow(gate,.41f*u,2.42f*u,.53f,HealGreen,0);
                    Motes(gate,17,.76f*u,.12f*u,.84f,HealLight,HealGreen,0,.36f,U*1.86f*u,3);
                    Spray(gate,12,2.2f*u,.5f,HealLight,HealGreen,.1f,0,2.2f,.06f*u);
                    return true;
                case BattleCue.Buff:
                    Stick(Sticker.BuffUp,gate-U*(.3f*u),1.14f*u,0,.75f,.13f,.24f,U*(.9f*u),0,0,.15f,0,1);
                    Motes(gate,19,.8f*u,.13f*u,.72f,FireHot,FireMid,0,.23f,U*2.46f*u,5);
                    return true;
                case BattleCue.ExtraHit:
                    Pop(Sticker.HitBurst,to,1.25f*u,T,.34f,Rand(0,40));
                    return true;
                case BattleCue.Arc:
                    // Lightning jumps on from the first monster to another.
                    Arc(from+U*(.3f*u),to,.073f*u,Mathf.Max(0,T-.05f),.19f,u,1,.26f,.05f);
                    Zap(to,1.0f*u,T,3);
                    return true;
                case BattleCue.Slow:
                    if(sustain){Badge(Sticker.Snowflake,head+R*(.34f*u),.42f*u);return true;}
                    // Frost opens over its tile and cold air rolls off it.
                    FrostFern(ground,1.6f*u,0,.85f);
                    Chill(to,.8f*u,.06f,U*(.3f*u));
                    return true;
                case BattleCue.Poison:
                    if(sustain){Badge(Sticker.PoisonDrop,head-R*(.34f*u),.44f*u);return true;}
                    // Venom spatters over it and goes on bubbling.
                    Splat(to,1.25f*u,0,0,11);
                    Froth(head+R*(.2f*u),.3f*u,.25f,.35f,U*(.5f*u));
                    Froth(head-R*(.22f*u),.24f*u,.4f,.3f,U*(.5f*u));
                    return true;
                case BattleCue.Burn:
                    // A short shower on contact. Only the living actor carries a sustained flame.
                    if(!sustain)Motes(to,5,.24f*u,.04f*u,.26f,bottle?Flames[1].core:FireHot,bottle?Flames[1].mantle:FireMid,0,.035f,U*(.72f*u),1);
                    return true;
                case BattleCue.Mark:
                    if(!sustain)return false;
                    Badge(Sticker.Crosshair,head+U*(.1f*u),.5f*u);
                    return true;
                case BattleCue.Freeze:
                    // The block itself is the battlefield's, for as long as it holds (Frozen). This is the cold coming off it as it shuts.
                    if(sustain)return true;
                    Chill(to-R*(.4f*u),.8f*u,.05f,-R*(.5f*u));
                    Chill(to+R*(.4f*u),.8f*u,.08f,R*(.5f*u));
                    Scatter(Sticker.SnowBit,to,5,.2f*u,.8f*u,0,.4f,200);
                    return true;
                case BattleCue.Seed:
                    if(sustain){Badge(Sticker.WingSeed,head+U*(.42f*u),.46f*u);return true;}
                    // The shoot belongs to the surviving host, including a new host after a transfer.
                    Rise(Sticker.Sprig0,3,to-U*(.05f*u),.95f*u,.08f,.95f,9,Rand(-12,12),.07f);
                    Leaves(to,3,.26f*u,.6f*u,.05f,.45f);
                    return true;
                case BattleCue.Mirror:
                    if(sustain){Badge(Sticker.MirrorPane,ground+U*(.5f*u),1.1f*u);return true;}
                    Pop(Sticker.MirrorPane,ground+U*(.5f*u),1.3f*u,0,1.3f,0,0,0);
                    return true;
                case BattleCue.MirrorBurst:
                    Pop(Sticker.GlassBurst,to,1.7f*u,0,.42f,Rand(0,40));
                    return true;
                case BattleCue.FireFloor:
                    if(sustain)BurningTile(ground,u,0,bottle);
                    else {
                        int tone=bottle?1:3;
                        Blaze(ground-U*(.13f*u),.88f*u,0,.43f,Rand(-.24f,.24f),tone);
                        Motes(ground,8,.31f*u,.09f*u,.52f,Flames[tone].core,Flames[tone].mantle,0,.22f,U*(.76f*u),3);
                    }
                    return true;
                case BattleCue.Trap:
                    if(sustain){FloorBadge(Sticker.ThornRing,ground,.95f*u);return true;}
                    Floor(Sticker.ThornRing,ground,1.05f*u,0,1.3f,0,0,0);
                    return true;
                case BattleCue.TrapSprung:
                    // The trap's vine is thrown round it, closes and bites.
                    Snare(to+U*(.1f*u),1.5f*u,0,.45f);
                    Leaves(to,4,.3f*u,.8f*u,.2f,.5f);
                    return true;
                default:return false;
            }
        }
    }
}
