using System.Collections.Generic;
using UnityEngine;

namespace SevenBells
{
    // What makes drawn effects move like the thing they show, instead of a picture sliding by:
    // live lines (lightning that re-forms many times a second, the wake behind a shot), flipbooks,
    // and pieces that scatter, whirl and burn out.
    internal sealed partial class ClassicVfx
    {
        // A live line is rebuilt every frame along a path and drawn as outline, body and inner light,
        // so it sits with the stickers. Bolt: jagged, jumps to a new shape and throws forks.
        // Streak: the wake of something flying; it closes up behind. Beam: straight and steady.
        // Crack: jagged like a bolt but it keeps the shape it formed with and throws side branches as
        // its tip passes: frost creeping, ice splitting. Stem: a vine that winds as it grows.
        // Shaft: a blade of light, pointed where it comes from and full width where it lands.
        enum Line { Bolt, Streak, Beam, Crack, Stem, Shaft }
        struct Ribbon
        {
            public Line kind; public int tone, seed, forks;
            // The head runs pos+vel*t+acc*t*t/2 for `reach` seconds.
            public Vector3 pos, vel, acc, drift;         // drift carries the whole line along
            public float age, life, reach, tail, width, rim, step, jag;
            // wave: how tightly a vine winds; writhe: how fast its bends travel; hold, taut: it waits
            // `hold` seconds after it arrives and then pulls straight over `taut` seconds.
            // pulse: how much a beam's width throbs.
            public float wave, writhe, hold, taut, pulse;
            // knee, kneeAt: the head is that share of the way along after kneeAt seconds, and at the end after `reach`.
            public float knee, kneeAt;
            // sag: how far a stem hangs out sideways at its middle until it is pulled tight.
            public Vector3 sag;
            public bool floor, once;
        }
        readonly List<Ribbon> ribbons=new List<Ribbon>(32);
        readonly List<Vector3> linePoints=new List<Vector3>(256);
        readonly List<float> lineHalf=new List<float>(256);
        readonly List<int> lineEnd=new List<int>(32), lineTone=new List<int>(32);
        readonly List<float> lineRim=new List<float>(32);
        // A band cell is 32 pixels of flat colour inside a 52 pixel cell.
        const float BandSpread=52f/32f;
        static readonly Color32 Plain=new Color32(127,255,255,255);

        static float Jitter(int seed,int k)
        {
            uint h=unchecked((uint)(seed*374761393+k*668265263));
            h=(h^(h>>13))*1274126177u;h^=h>>16;
            return (h&0xFFFFFF)*(1f/16777216f);
        }

        void TickLines(float dt,Vector3 forward)
        {
            if(ribbons.Count==0)return;
            CollectLines(true,forward);DrawLines(spellFloor,true,forward,Vector3.up*.12f);
            CollectLines(false,forward);DrawLines(spellAir,false,forward,-forward*1.6f);
            for(int i=ribbons.Count-1;i>=0;i--){
                var r=ribbons[i];
                if(r.once || r.age>=r.life){ribbons.RemoveAt(i);continue;}
                r.age+=dt;ribbons[i]=r;
            }
        }

        void CollectLines(bool floor,Vector3 forward)
        {
            linePoints.Clear();lineHalf.Clear();lineEnd.Clear();lineTone.Clear();lineRim.Clear();
            for(int i=0;i<ribbons.Count;i++){
                var r=ribbons[i];
                if(r.floor!=floor || r.age<0 || r.age>=r.life)continue;
                float t=r.age,reach=Mathf.Max(.0001f,r.reach);
                float head=Mathf.Clamp01(t/reach),rear=r.tail>0?Mathf.Clamp01((t-r.tail)/reach):0;
                if(r.kneeAt>0)head=t<r.kneeAt?r.knee*t/r.kneeAt:r.knee+(1-r.knee)*Mathf.Clamp01((t-r.kneeAt)/Mathf.Max(.0001f,reach-r.kneeAt));
                if(head-rear<.002f)continue;
                var whole=r.vel*reach+r.acc*(.5f*reach*reach);
                float length=whole.magnitude;
                if(length<.0001f)continue;
                var dir=whole/length;
                var side=(floor?Vector3.Cross(Vector3.up,dir):Vector3.Cross(dir,forward)).normalized;
                int n=Mathf.Clamp(Mathf.RoundToInt(length/Mathf.Max(.01f,r.step)),2,r.kind==Line.Stem?80:40);
                // A bolt takes a new shape 26 times a second.
                int shape=r.kind==Line.Bolt?r.seed+(int)((r.once?clock:t)*26f):r.seed;
                float thin=r.kind==Line.Streak?1:Mathf.Clamp01((r.life-t)/Mathf.Min(r.kind==Line.Stem||r.kind==Line.Crack?.2f:.12f,r.life*.4f));
                float half=r.width*.5f,f0=rear*n,f1=head*n;
                // A vine winds less once it has been pulled tight.
                float pull=r.taut>0?Mathf.Clamp01((t-reach-r.hold)/r.taut):0,slack=Mathf.Lerp(1,.12f,pull);
                float Off(int k)=>k<=0||k>=n?0:r.jag*(Jitter(shape,k)*2-1);
                float Bend(float f)
                {
                    // A vine is straight at its growing tip; the bends form behind it.
                    if(r.kind==Line.Stem)return r.jag*slack*Mathf.Sin(f*r.wave+r.seed*.37f+t*r.writhe)*Mathf.Sin(Mathf.PI*Mathf.Clamp01(f/n))*Mathf.Clamp01((f1-f)*.34f);
                    int k=Mathf.FloorToInt(f);
                    return Mathf.Lerp(Off(k),Off(k+1),f-k);
                }
                Vector3 At(float f)
                {
                    float tau=f/n*reach,s=f/n;
                    return r.pos+r.drift*t+r.vel*tau+r.acc*(.5f*tau*tau)+side*Bend(f)-r.sag*(4*s*(1-s)*pull);
                }
                float Wide(float f)
                {
                    switch(r.kind){
                        case Line.Bolt:
                            // Uneven like a drawn bolt, pointed where it starts and where it lands.
                            return half*thin*(.7f+.6f*Jitter(shape+91,Mathf.RoundToInt(f)))*Mathf.Min(1,.3f+f*.7f)*(f>=f1-.001f?.16f:1);
                        case Line.Streak:return half*Mathf.Pow((f-f0)/Mathf.Max(.0001f,f1-f0),.75f);
                        case Line.Crack:
                            // Widest where it began, a point where it is still running.
                            return half*thin*(.6f+.4f*Jitter(shape+91,Mathf.RoundToInt(f)))*Mathf.Lerp(1,.4f,f/n)*(f>=f1-.001f?.12f:1);
                        case Line.Stem:return half*thin*Mathf.Lerp(1,.62f,f/n)*(f>=f1-.001f?.3f:1);
                        case Line.Shaft:return half*thin*Mathf.Pow(Mathf.Clamp01((f-f0)/Mathf.Max(.0001f,f1-f0)),.55f);
                        default:return half*thin*(1+r.pulse*Mathf.Sin(t*38f));
                    }
                }
                linePoints.Add(At(f0));lineHalf.Add(Wide(f0));
                for(int k=Mathf.FloorToInt(f0)+1;k<f1-.001f;k++){linePoints.Add(At(k));lineHalf.Add(Wide(k));}
                linePoints.Add(At(f1));lineHalf.Add(Wide(f1));
                lineEnd.Add(linePoints.Count);lineTone.Add(r.tone);lineRim.Add(r.rim);
                if(r.kind!=Line.Bolt && r.kind!=Line.Crack)continue;
                for(int j=0;j<r.forks;j++){
                    int k=1+(int)(Jitter(shape*31+j,7)*(n-1));
                    if(k<=f0 || k>=f1)continue;
                    var root=At(k);
                    float turn=(Jitter(shape+j,3)<.5f?-1:1)*Mathf.Lerp(.5f,1.0f,Jitter(shape+j,5));
                    var away=dir*Mathf.Cos(turn)+side*Mathf.Sin(turn);
                    var across=side*Mathf.Cos(turn)-dir*Mathf.Sin(turn);
                    float span=r.step*Mathf.Lerp(1.4f,2.6f,Jitter(shape+j,9)),thick=Wide(k)*.62f;
                    // A crack's branches shoot out once its tip has gone by.
                    if(r.kind==Line.Crack)span*=Mathf.Clamp01((f1-k)*.5f);
                    for(int q=0;q<=3;q++){
                        float off=q==0||q==3?0:r.jag*.5f*(Jitter(shape+j*13,q+20)*2-1);
                        linePoints.Add(root+away*(span*q/3f)+across*off);
                        lineHalf.Add(thick*(1-.26f*q)*(q==3?.2f:1));
                    }
                    lineEnd.Add(linePoints.Count);lineTone.Add(r.tone);lineRim.Add(r.rim);
                }
            }
        }

        void DrawLines(StickerLayer layer,bool floor,Vector3 forward,Vector3 lift)
        {
            if(lineEnd.Count==0 || layer==null)return;
            // Every outline, then every body, then every core: lines that cross or fork merge into one drawing.
            for(int pass=0;pass<3;pass++){
                int from=0;
                for(int line=0;line<lineEnd.Count;line++){
                    int to=lineEnd[line];
                    var cell=StickerSheet.Cells[(int)Sticker.Band0Ink+lineTone[line]*3+pass];
                    float row=cell.center.y,rim=lineRim[line];
                    for(int i=from;i<to;i++){
                        var p=linePoints[i];
                        var before=i>from?(p-linePoints[i-1]).normalized:(linePoints[i+1]-p).normalized;
                        var after=i<to-1?(linePoints[i+1]-p).normalized:before;
                        var n0=(floor?Vector3.Cross(Vector3.up,before):Vector3.Cross(before,forward)).normalized;
                        var n1=(floor?Vector3.Cross(Vector3.up,after):Vector3.Cross(after,forward)).normalized;
                        var mitre=n0+n1;
                        mitre=mitre.sqrMagnitude<.0001f?n0:mitre.normalized;
                        float sharp=1/Mathf.Max(.5f,Vector3.Dot(mitre,n0));
                        float half=lineHalf[i];
                        float w=pass==0?half+rim*Mathf.Clamp01(half/(rim*.8f)):pass==1?half:half*.4f;
                        var x=mitre*(w*sharp*BandSpread);
                        int b=layer.verts.Count;
                        layer.verts.Add(p+lift-x);layer.verts.Add(p+lift+x);
                        layer.uv.Add(new Vector2(cell.xMin,row));layer.uv.Add(new Vector2(cell.xMax,row));
                        layer.tint.Add(Plain);layer.tint.Add(Plain);
                        if(i==from)continue;
                        layer.tris.Add(b-2);layer.tris.Add(b);layer.tris.Add(b-1);layer.tris.Add(b-1);layer.tris.Add(b);layer.tris.Add(b+1);
                    }
                    from=to;
                }
            }
        }

        // ---- live lines ----
        Ribbon Path(Line kind,int tone,Vector3 a,Vector3 b,float reach,float bow,bool floor)
        {
            PrepareStickers();needsTick=true;
            var path=b-a;
            var side=(floor?Vector3.Cross(Vector3.up,path):Vector3.Cross(lens.transform.forward,path)).normalized;
            return new Ribbon{kind=kind,tone=tone,seed=(int)(Rand()*90000),pos=a,vel=path/reach+side*(4*bow/reach),acc=side*(-8*bow/(reach*reach)),
                reach=reach,floor=floor};
        }
        // Lightning from a to b: it is there in `reach` seconds, jumps between shapes while it lasts and thins away.
        void Arc(Vector3 a,Vector3 b,float width,float at,float life,float u,int forks=2,float jag=.26f,float reach=.05f,float bow=0,bool floor=false,int tone=2)
        {
            var r=Path(Line.Bolt,tone,a,b,reach,bow,floor);
            r.width=width;r.age=-at;r.life=life;r.forks=forks;r.jag=jag*u;r.rim=.05f*u;r.step=.4f*u;
            ribbons.Add(r);
        }
        // Lightning for this frame only, for a bolt that is steered frame by frame.
        void ArcNow(Vector3 a,Vector3 b,float width,float u,int seed,int forks=0,float jag=.2f,int tone=2)
        {
            var r=Path(Line.Bolt,tone,a,b,.01f,0,false);
            r.width=width;r.age=.01f;r.life=1;r.once=true;r.seed=seed;r.forks=forks;r.jag=jag*u;r.rim=.05f*u;r.step=.36f*u;
            ribbons.Add(r);
        }
        // The wake of something that flies from a to b in T seconds (bowed like Curve when asked):
        // a pointed stroke that follows the head and closes up `tail` seconds behind it.
        void Streak(int tone,Vector3 a,Vector3 b,float T,float width,float at,float tail,float u,float bow=0,bool floor=false)
        {
            var r=Path(Line.Streak,tone,a,b,T,bow,floor);
            r.width=width;r.age=-at;r.life=T+tail;r.tail=tail;r.rim=.045f*u;r.step=.3f*u;
            ribbons.Add(r);
        }
        // A straight steady line that is there at once and thins away. pulse makes its width throb.
        void Ray(int tone,Vector3 a,Vector3 b,float width,float at,float life,float u,float reach=.04f,bool floor=false,float pulse=0)
        {
            var r=Path(Line.Beam,tone,a,b,reach,0,floor);
            r.width=width;r.age=-at;r.life=life;r.rim=.05f*u;r.step=2f*u;r.pulse=pulse;
            ribbons.Add(r);
        }
        // A crack that runs from a to b in `reach` seconds, keeps the shape it formed with, throws
        // side branches behind its tip and thins away: frost creeping over the floor, ice splitting.
        void Crack(int tone,Vector3 a,Vector3 b,float width,float at,float life,float u,float reach,int forks=2,float jag=.16f,bool floor=true,float bow=0)
        {
            var r=Path(Line.Crack,tone,a,b,Mathf.Max(.01f,reach),bow,floor);
            r.width=width;r.age=-at;r.life=life;r.forks=forks;r.jag=jag*u;r.rim=.04f*u;r.step=.3f*u;
            ribbons.Add(r);
        }
        // A stem that grows from a to b in `reach` seconds, winding as it goes. writhe keeps its
        // bends moving; `hold` seconds after it arrives it pulls straight over `taut` seconds.
        // Two stems given seeds eight apart wind opposite ways, like a braid.
        void Stem(int tone,Vector3 a,Vector3 b,float width,float at,float life,float u,float reach,float wind=.16f,float bow=0,bool floor=true,float writhe=0,float hold=0,float taut=0,int seed=-1)
        {
            var r=Path(Line.Stem,tone,a,b,Mathf.Max(.01f,reach),bow,floor);
            r.width=width;r.age=-at;r.life=life;r.jag=wind*u;r.rim=.045f*u;r.step=.11f*u;r.wave=.55f;r.writhe=writhe;r.hold=hold;r.taut=taut;
            if(seed>=0)r.seed=seed;
            if(bow!=0 && taut>0)r.sag=(floor?Vector3.Cross(Vector3.up,b-a):Vector3.Cross(lens.transform.forward,b-a)).normalized*bow;
            ribbons.Add(r);
        }
        // A blade of light from `from` to `to`: a point where it comes from, full width where it lands.
        void Shaft(int tone,Vector3 from,Vector3 to,float width,float at,float life,float u,float reach=.03f)
        {
            var r=Path(Line.Shaft,tone,from,to,reach,0,false);
            r.width=width;r.age=-at;r.life=life;r.rim=.05f*u;r.step=.5f*u;
            ribbons.Add(r);
        }
        // The wake of something steered frame by frame: a pointed stroke from where it was to where it is.
        void TailNow(int tone,Vector3 from,Vector3 head,float width,float u)
        {
            if((head-from).sqrMagnitude<.0001f)return;
            var r=Path(Line.Streak,tone,from,head,.01f,0,false);
            r.width=width;r.age=.01f;r.life=1;r.once=true;r.rim=.04f*u;r.step=.3f*u;
            ribbons.Add(r);
        }

        // ---- moving pictures ----
        // A flipbook that plays through once and is gone.
        void Flip(Sticker art,int frames,Vector3 pos,float height,float at,float fps=20,float rot=0,bool floor=false,float grow=0,Vector3 vel=default)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,frames=frames,fps=fps,pos=pos,vel=vel,height=height,age=-at,life=frames/fps,pop=.03f,fade=.02f,rot=rot,grow=grow,floor=floor});
        }
        // A looping flipbook that stands on `foot` for `life` seconds: it springs up, waves, and sinks away.
        // rot leans it; whirl and arm carry it round a centre.
        void Flame(Sticker art,int frames,Vector3 foot,float height,float at,float life,float sway=.1f,float rot=0,float fps=12,Vector3 vel=default)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,frames=frames,fps=fps,loop=true,pos=foot,vel=vel,height=height,age=-at,life=life,pop=.12f,fade=.04f,sink=Mathf.Min(.2f,life*.4f),
                rot=rot,sway=sway,phase=Rand(0,6.28f),foot=true});
        }
        // A flipbook that flies from a to b with its top leading and its tail waving.
        void Soar(Sticker art,int frames,Vector3 a,Vector3 b,float T,float height,float at=0,float bow=0,float sway=-.14f,float fps=14)
        {
            PrepareStickers();needsTick=true;
            var path=b-a;var side=Vector3.Cross(lens.transform.forward,path).normalized;
            stickers.Add(new Decal2{art=art,frames=frames,fps=fps,loop=true,pos=a,vel=path/T+side*(4*bow/T),acc=side*(-8*bow/(T*T)),height=height,age=-at,life=T,
                pop=.05f,fade=.02f,aim=true,sway=sway,phase=Rand(0,6.28f)});
        }
        // What a flying thing leaves along its path: a flipbook every `gap` seconds that drifts back and burns out.
        void Wake(Sticker art,int frames,Vector3 a,Vector3 b,float T,float at,float gap,float size,float bow=0,float fps=18,float loose=.12f)
        {
            var path=b-a;var side=Vector3.Cross(lens.transform.forward,path).normalized;
            Vector3 vel=path/T+side*(4*bow/T),acc=side*(-8*bow/(T*T));
            for(float tau=gap*Rand(.4f,1f);tau<T;tau+=gap*Rand(.8f,1.2f)){
                var p=a+vel*tau+acc*(.5f*tau*tau)+Disc(size*loose);
                Flip(art,frames,p,size*Rand(.8f,1.15f),at+tau,fps,Rand(0,360),false,0,(vel+acc*tau)*-.06f);
            }
        }
        // Small pieces thrown out from a point: they slow to a stop, spin and shrink away.
        void Scatter(Sticker art,Vector3 centre,int n,float size,float reach,float at,float life=.4f,float spin=420,bool floor=false,float from=0)
        {
            PrepareStickers();needsTick=true;
            for(int i=0;i<n;i++){
                float a=(i+Rand(-.35f,.35f))*6.2832f/n;
                var dir=floor?FloorAcross*Mathf.Cos(a)+FloorAway*Mathf.Sin(a):R*Mathf.Cos(a)+U*Mathf.Sin(a);
                float far=reach*Rand(.65f,1.15f),time=life*Rand(.8f,1.1f);
                var vel=dir*(2*far/time);
                stickers.Add(new Decal2{art=art,pos=centre+dir*from,vel=vel,acc=-vel/time,height=size*Rand(.75f,1.2f),age=-at,life=time,pop=.04f,fade=.05f,
                    rot=Rand(0,360),spin=Rand(-spin,spin),grow=-.75f/time,floor=floor});
            }
        }
        // A flipbook that grows into place on `foot`, holds its last picture and sinks away:
        // a spike of ice, a root, a mushroom. On the floor it lies flat and `foot` is its middle.
        void Rise(Sticker art,int frames,Vector3 foot,float height,float at,float life,float fps=18,float rot=0,float sway=0,bool floor=false,float wobble=0)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,frames=frames,fps=fps,pos=foot,height=height,age=-at,life=life,pop=.05f,fade=.05f,sink=Mathf.Min(.18f,life*.3f),
                rot=rot,sway=sway,phase=Rand(0,6.28f),wobble=wobble,foot=!floor,floor=floor});
        }
        // A looping flipbook that hangs in the air and may drift: a cloud, a bubble, an orb.
        void Hover(Sticker art,int frames,Vector3 pos,float height,float at,float life,float fps=10,Vector3 vel=default,float wobble=0,float grow=0,float spin=0,float pop=.12f,float fade=.12f)
        {
            PrepareStickers();needsTick=true;
            stickers.Add(new Decal2{art=art,frames=frames,fps=fps,loop=true,pos=pos,vel=vel,height=height,age=-at,life=life,pop=pop,fade=fade,wobble=wobble,grow=grow,spin=spin});
        }
        // Small pieces drawn in to a point from all round.
        void Converge(Sticker art,Vector3 centre,int n,float size,float reach,float at,float life=.3f,float spin=300,bool floor=false)
        {
            PrepareStickers();needsTick=true;
            for(int i=0;i<n;i++){
                float a=(i+Rand(-.35f,.35f))*6.2832f/n;
                var dir=floor?FloorAcross*Mathf.Cos(a)+FloorAway*Mathf.Sin(a):R*Mathf.Cos(a)+U*Mathf.Sin(a);
                float far=reach*Rand(.7f,1.1f),time=life*Rand(.8f,1f);
                // They start slowly and rush the last of the way.
                stickers.Add(new Decal2{art=art,pos=centre+dir*far,acc=-dir*(2*far/(time*time)),height=size*Rand(.75f,1.2f),age=-(at+life-time),life=time,pop=.08f,fade=.04f,
                    rot=Rand(0,360),spin=Rand(-spin,spin),floor=floor});
            }
        }
        // Light things thrown out that tumble as they go: leaves, petals, flakes. Each is a looping
        // flipbook; `wind` carries them all one way after they have been thrown.
        void Flutter(Sticker art,int frames,Vector3 centre,int n,float size,float reach,float at,float life=.6f,Vector3 wind=default,float fps=10,float from=0,bool floor=false)
        {
            PrepareStickers();needsTick=true;
            for(int i=0;i<n;i++){
                float a=(i+Rand(-.4f,.4f))*6.2832f/n;
                var dir=floor?FloorAcross*Mathf.Cos(a)+FloorAway*Mathf.Sin(a):R*Mathf.Cos(a)+U*Mathf.Sin(a);
                float far=reach*Rand(.55f,1.15f),time=life*Rand(.75f,1.1f);
                var vel=dir*(2*far/time);
                stickers.Add(new Decal2{art=art,frames=frames,fps=fps*Rand(.7f,1.4f),loop=true,pos=centre+dir*from,vel=vel+wind,acc=-vel/time,height=size*Rand(.75f,1.2f),
                    age=-(at+Rand(0,.05f)),life=time,pop=.05f,fade=.1f,rot=Rand(0,360),spin=Rand(-200,200),sink=time*.35f,floor=floor});
            }
        }
        // The floor's own axes as they appear on screen.
        Vector3 FloorAway
        {
            get{var v=Vector3.ProjectOnPlane(U,Vector3.up);return v.sqrMagnitude<.0001f?Vector3.forward:v.normalized;}
        }
        Vector3 FloorAcross=>Vector3.Cross(Vector3.up,FloorAway);
    }
}
