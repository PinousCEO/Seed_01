using UnityEngine;

namespace SevenBells
{
    // Weapon spells, gem bolts, starting augments and battlefield cues as drawn art, in the same
    // hand as the companions' pictures. The board is seen from above: shots cross the floor, heavy
    // things fall out of the sky and shrink onto their target, and whatever stays on the ground
    // lies flat on its tile. u is the width of one tile.
    internal sealed partial class ClassicVfx
    {
        // Schools: 0 fire, 1 ice, 2 lightning, 3 nature, 4 light. Each draws its own spells, in its own
        // file (ClassicVfx.Fire, .Ice, .Volt, .Wild, .Holy); nothing here is shared between them but the call.

        // The burst where something lands, in the school's own hand, with a few pieces thrown out of it.
        void Blast(int e,Vector3 at,float height,float when,int bits=4)
        {
            switch(e){
                case 0:Boom(at,height*1.1f,when,bits);break;
                case 1:Shatter(at,height,when,bits);break;
                case 2:Zap(at,height,when,bits);break;
                case 3:Splat(at,height,when,bits);break;
                default:Flare(at,height,when,bits);break;
            }
        }

        // ---- the fifty weapon spells ----
        // One row away from the gate and one column to the right, in the world. Set by the battlefield.
        internal Vector3 Row=Vector3.forward,Col=Vector3.right;
        // Where a thunderstorm hangs over the field.
        internal Vector3 StormAt;
        // The pace of the spells that cover ground, shared with the battlefield so that each target is struck as the picture reaches it.
        // Speeds are in tiles a second, the rest in seconds.
        internal const float FanSpread=.1f,CurtainSpeed=16f,SeaStep=.08f,RingSpeed=13f,WallStep=.03f,SlideSpeed=11f,CurrentSpeed=22f,
            MiasmaSpeed=9f,PetalSpeed=7f,BloomTime=.3f,StormTime=.2f;

        // Shots, bolts and blades strike the body. Whatever falls, grows or covers ground keeps the footprint of its tile.
        internal static bool StrikesBody(int id) =>
            id<0 || id%10==0 || id is 5 or 21 or 25 or 26 or 27 or 28 or 32 or 35 or 38 or 43 or 44 or 46;

        // One cast at one target. start: where it leaves from (the gate, or the last target of a chain). end: the target:
        // its body for shots, bolts and blades, its feet for whatever falls, grows or covers ground.
        internal void Spell(int e,int form,Vector3 start,Vector3 end,float size,float delay,float travel,bool primary,float u)
        {
            needsTick=true;
            float k=u*Mathf.Clamp(.4f+.6f*size,.7f,1.15f);
            var body=end+U*(.3f*u);
            if(primary)floorLevel=start.y;
            if(form>=0 && form<10){
                bool bodyHit=StrikesBody(e*10+form);
                Fragments(e,bodyHit?end:body,k,delay+travel,primary?17:8,form);
            }
            switch(Mathf.Clamp(e,0,4)){
                case 0:FireSpell(form,start,end,body,k,u,delay,travel,primary);break;
                case 1:IceSpell(form,start,end,body,k,u,delay,travel,primary);break;
                case 2:VoltSpell(form,start,end,body,k,u,delay,travel,primary);break;
                case 3:WildSpell(form,start,end,body,k,u,delay,travel,primary);break;
                default:HolySpell(form,start,end,body,k,u,delay,travel,primary);break;
            }
        }

        // The spells that cover ground instead of flying at one target: each is one picture over real tiles.
        // gate: where it leaves from. first: the feet of its first target. T: seconds until it reaches that target.
        // pts: the tiles it covers, as each spell needs them (see the picture's own comment).
        internal void Sweep(int id,Vector3 gate,Vector3 first,Vector3[] pts,float u,float T)
        {
            needsTick=true;
            floorLevel=gate.y;
            switch(id){
                case 3:FireFan(gate,first,pts[0],pts[1],u,T);break;
                case 7:FireCurtain(pts[0],pts[1],u);break;
                case 8:FireSea(gate,first,pts,u,T);break;
                case 13:IceLane(gate,first,pts[0],u,T);break;
                case 14:FrostRing(gate,pts[0],pts[1],pts[2],pts[3],u);break;
                case 17:IceWall(gate,pts[0],pts[1],u,T);break;
                case 18:Avalanche(gate,pts[0],u);break;
                case 23:VoltCross(gate,first,pts[0],pts[1],pts[2],pts[3],u,T);break;
                case 36:MiasmaRow(gate,first,pts[0],pts[1],u,T);break;
                case 37:Hedge(gate,first,pts[0],pts[1],u,T);break;
            }
        }

        // The footprint of an area hit: each tile it reaches bursts in the school's own way, nearest first.
        internal void Footprint(int e,Vector3 centre,Vector3[] tiles,float u,float at)
        {
            needsTick=true;
            e=Mathf.Clamp(e,0,4);
            foreach(var tile in tiles){
                float when=at+(tile-centre).magnitude/u*.035f;
                switch(e){
                    case 0:Boom(tile+U*(.25f*u),.95f*u,when,2);break;
                    case 1:Spikes(tile,.95f*u,when,.36f,Rand(-8,8));break;
                    case 2:Zap(tile+U*(.25f*u),1.05f*u,when,2);break;
                    case 3:Splat(tile+U*(.2f*u),1.0f*u,when,0,16);break;
                    default:Flare(tile+U*(.25f*u),1.0f*u,when,0,22);break;
                }
            }
        }

        // ---- gem bolts and monsters' shots ----
        // Steered frame by frame by the battlefield, so it is drawn for one frame at a time. The
        // schools that trail something are handed the place the bolt was a moment ago.
        internal void Missile(int e,Vector3 start,Vector3 end,float t,float spread,float size,float u)
        {
            var path=end-start;
            var side=Vector3.Cross(Vector3.up,path).normalized;
            Vector3 On(float f)=>Vector3.Lerp(start,end,f)+side*(Mathf.Sin(Mathf.PI*f)*spread);
            var at=On(t);
            var heading=path+side*(Mathf.PI*Mathf.Cos(Mathf.PI*t)*spread);
            float rot=Mathf.Atan2(-Vector3.Dot(heading,R),Vector3.Dot(heading,U))*Mathf.Rad2Deg;
            switch(e){
                case 0:FireMissile(at,heading,size,u);break;
                case 1:IceMissile(On(Mathf.Max(0,t-.22f)),at,rot,size,u);break;
                case 2:VoltMissile(On(Mathf.Max(0,t-.3f)),at,size,u,(int)(spread*977f)+17);break;
                case 3:WildMissile(On(Mathf.Max(0,t-.16f)),at,rot,size,u);break;
                case 4:HolyMissile(On(Mathf.Max(0,t-.3f)),at,rot,size,u);break;
                default:                           // a monster's shot: its dark tail streams out behind it
                    TailNow(VenomTone,On(Mathf.Max(0,t-.2f)),at,.15f*u*size,u);
                    Now(Sticker.FoeShot,1,1f,at,.95f*u*size,rot,-.1f);
                    break;
            }
        }
        internal void Splash(int e,Vector3 at,float u)
        {
            needsTick=true;
            Fragments(Mathf.Clamp(e,0,4),at,u*.72f,0,4);
            switch(Mathf.Clamp(e,0,4)){
                case 0:Boom(at,1.2f*u,0,3);break;
                case 1:Shatter(at,1.15f*u,0,2);break;
                case 2:Zap(at,1.15f*u,0,3);break;
                case 3:Splat(at,1.15f*u,0,2,16);break;
                default:Flare(at,1.15f*u,0,2,22);break;
            }
        }
        // A monster's blow lands on the gate.
        internal void GateStruck(Vector3 gate,float u)
        {
            needsTick=true;
            var at=gate+U*(.62f*u);                // clear of the panel under the field
            Pop(Sticker.GateHit,at,1.4f*u,0,.42f,Rand(-20,20));
            Skid(Sticker.RockBit,at,4,.3f*u,1.0f*u,0,.3f);
        }

        // ---- small battlefield cues ----
        // Armour takes the whole hit.
        internal void Blocked(Vector3 body,float u)
        {
            needsTick=true;
            Pop(Sticker.ArmorGuard,body,1.15f*u,0,.42f);
        }
        internal void Defeated(Vector3 feet,bool guardian,float u)
        {
            needsTick=true;
            var body=feet+U*((guardian?.6f:.3f)*u);
            float scale=(guardian?1.72f:1f)*u;
            Smoke(body,guardian?8:4,.24f*scale,.3f*scale,1.08f*scale,.54f,C(255,239,206,166),C(163,137,116,0),0,.85f*scale);
            Motes(body,guardian?25:12,.42f*scale,.082f*scale,.76f,FireHot,FireMid,.04f,.16f,U*scale*1.43f,4);
            Spray(body,guardian?16:7,4.15f*scale,.53f,HolyWhite,FireHot,0,scale,2,.049f*scale,.3f,3);
        }
        // A guardian readies its technique.
        internal void Alarm(Vector3 feet,float radius,float u)
        {
            needsTick=true;
            Pop(Sticker.Alert,feet+U*(radius*1.5f+.45f*u),1.15f*u,0,.75f);
            Floor(Sticker.Ripple,feet,Mathf.Max(radius*1.5f,.9f*u),0,.5f,0,0,1.6f);
        }
        // A guardian takes the field.
        internal void Herald(Vector3 feet,float radius,float u)
        {
            needsTick=true;
            float reach=Mathf.Max(radius*1.6f,1.1f*u);
            Skid(Sticker.StarBit,feet+U*(.3f*u),8,.42f*u,reach+.9f*u,.05f,.5f);
            Skid(Sticker.RockBit,feet+U*(.2f*u),6,.3f*u,reach+.4f*u,0,.36f);
            for(int i=0;i<2;i++)Floor(Sticker.Ripple,feet,reach,i*.18f,.7f,0,0,2.2f);
            Shake(.05f,.05f);
        }

        // ---- starting augments ----
        // from: the gate. to: the target. tiles: the footprint of area shots. T: seconds until contact.
        internal void Augment(int id,int e,Vector3 from,Vector3 to,Vector3[] tiles,int detail,float T,float u)
        {
            needsTick=true;
            e=Mathf.Clamp(e,0,4);
            switch(id){
                case 0:case 36:{                   // a rocket on its smoke; the second of a pair swings the other way
                    float bow=(detail%2==0?.4f:-.4f)*u;
                    Curve(Sticker.Rocket,from,to,T,1.05f*u,bow);
                    Exhaust(from,to,T,bow,.36f*u);
                    Blast(e,to,1.45f*u,T,4);
                    Pop(Sticker.Poof,from,.6f*u,0,.24f,0,0,.8f);
                    Shake(T,.025f);
                    break;}
                case 22:{                          // a piercing round runs the whole lane
                    var far=to;float reach=0;
                    foreach(var tile in tiles){float d=Vector3.Dot(tile-to,(to-from).normalized);if(d>reach){reach=d;far=tile;}}
                    float rest=Mathf.Clamp(reach/(16f*u),.04f,.3f);
                    far+=to-Nearest(tiles,to);
                    Fly(Sticker.Bullet,from,to,T,1.15f*u);
                    Tracer(from,to,T,u);
                    if(reach>.4f*u){Fly(Sticker.Bullet,to,far,rest,1.15f*u,T);Tracer(to,far,rest,u,T);}
                    float whole=Mathf.Max(.01f,(to-from).magnitude);
                    foreach(var tile in tiles){
                        float along=Vector3.Dot(tile-from,(to-from)/whole);
                        float when=along<=whole?T*Mathf.Clamp01(along/whole):T+(along-whole)/(16f*u);
                        Pop(Sticker.HitBurst,tile+U*(.25f*u),.8f*u,when,.26f,Rand(0,360));
                    }
                    Pop(Sticker.Poof,from,.6f*u,0,.24f,0,0,.8f);
                    break;}
                case 17:{                          // a round lands, then its shock runs along the row
                    Fly(Sticker.Bullet,from,to,T,1.1f*u);
                    Tracer(from,to,T,u);
                    Pop(Sticker.HitBurst,to,1.2f*u,T,.3f);
                    var centre=Nearest(tiles,to);
                    Vector3 left=centre,right=centre;
                    foreach(var tile in tiles){
                        float d=Vector3.Dot(tile-centre,R);
                        if(d<Vector3.Dot(left-centre,R))left=tile;
                        if(d>Vector3.Dot(right-centre,R))right=tile;
                    }
                    var lift=U*(.3f*u);
                    for(int side=0;side<2;side++){
                        var end=side==0?left:right;
                        float length=(end-centre).magnitude;
                        if(length<=.4f*u)continue;
                        var past=end+(end-centre)/length*(.5f*u);
                        Roll(Sticker.WindWave,centre+lift,past+lift,length/(13f*u)+.05f,.95f*u,T,.25f,false);
                    }
                    foreach(var tile in tiles)
                        Pop(Sticker.HitBurst,tile+U*(.25f*u),.75f*u,T+(tile-centre).magnitude/(13f*u),.26f,Rand(0,360));
                    Pop(Sticker.Poof,from,.6f*u,0,.24f,0,0,.8f);
                    break;}
                case 24:{                          // a shell lands and its shock spreads tile by tile
                    Toss(Sticker.CannonBall,from,to,T,.62f*u,0,0,.5f);
                    var centre=Nearest(tiles,to);
                    foreach(var tile in tiles)
                        Floor(Sticker.ShockCell,tile,.95f*u,T+(tile-centre).magnitude/u*.05f,.36f,Rand(0,360),0,.3f);
                    Floor(Sticker.Ripple,centre,.9f*u,T,.42f,0,0,Mathf.Max(1,detail)*4.6f);
                    Shake(T,.04f);
                    break;}
                case 25:                           // an armour-breaking round
                    Fly(Sticker.Bullet,from,to,T,1.15f*u);
                    Tracer(from,to,T,u);
                    if(detail>0){
                        Pop(Sticker.CrackedArmor,to,1.55f*u,T,.7f);
                        Skid(Sticker.RockBit,to,5,.3f*u,1.1f*u,T,.3f);
                    }else Pop(Sticker.HitBurst,to,1.3f*u,T,.34f);
                    Shake(T,.03f);
                    break;
                case 40:                           // a binding shot: chains lock around the monster
                    Fly(Sticker.Bullet,from,to,T,1.0f*u);
                    Tracer(from,to,T,u);
                    Stick(Sticker.Chain,to,(detail>=5?1.85f:1.5f)*u,T,.85f,.14f,.22f,default,0,0,.2f,0,1);
                    Pop(Sticker.HitBurst,to,1.0f*u,T,.28f);
                    if(detail>=5)Shake(T,.04f);
                    break;
                case 43:                           // a siege gun: one heavy ball
                    Toss(Sticker.CannonBall,from,to,T,.85f*u,0,0,.6f);
                    Blast(e,to,1.95f*u,T,0);
                    Skid(Sticker.RockBit,to,6,.32f*u,1.3f*u,T,.32f);
                    Pop(Sticker.Poof,from,.85f*u,0,.3f,0,0,.8f);
                    Floor(Sticker.Crater,to-U*(.25f*u),1.6f*u,T,1.0f,Rand(0,360),0,0);
                    Shake(T,.06f);
                    break;
                case 54:{                          // a grenade: the tiles beside it catch the blast
                    Toss(Sticker.Bomb,from,to,T,.8f*u,0,420,.6f);
                    Blast(e,to+U*(.2f*u),1.8f*u,T,0);
                    Skid(Sticker.RockBit,to,5,.3f*u,1.2f*u,T,.3f);
                    var centre=to;
                    foreach(var tile in tiles)
                        if((tile-centre).magnitude>.5f*u)Blast(e,tile+U*(.25f*u),1.05f*u,T+.07f,0);
                    Shake(T,.05f);
                    break;}
                case 65:                           // a draining round; Hearts follows if it healed
                    Fly(Sticker.Bullet,from,to,T,1.0f*u);
                    Tracer(from,to,T,u);
                    Pop(Sticker.HitBurst,to,1.1f*u,T,.3f);
                    break;
                case 73:                           // a marksman: the sight closes on the target, then one fast round
                    Pop(Sticker.HitBurst,to,1.5f*u,T,.36f);
                    Fly(Sticker.Bullet,from,to,.1f,1.2f*u,Mathf.Max(0,T-.1f));
                    Tracer(from,to,.1f,u,Mathf.Max(0,T-.1f));
                    Stick(Sticker.Crosshair,to,2.0f*u,0,T+.16f,.1f,.12f,default,0,0,0,-.9f);
                    Shake(T,.035f);
                    break;
                case 88:                           // a spread of shot
                    foreach(var tile in tiles){
                        Fly(Sticker.Bullet,from,tile,T,.8f*u);
                        Tracer(from,tile,T,u);
                        Pop(Sticker.HitBurst,tile,.95f*u,T,.3f,Rand(0,360));
                    }
                    Pop(Sticker.Poof,from,.75f*u,0,.26f,0,0,.8f);
                    break;
            }
        }
        // The smoke a rocket leaves: puffs dropped along its path that swell, drift back and thin away.
        void Exhaust(Vector3 a,Vector3 b,float T,float bow,float size)
        {
            PrepareStickers();needsTick=true;
            var path=b-a;var side=Vector3.Cross(lens.transform.forward,path).normalized;
            Vector3 vel=path/T+side*(4*bow/T),acc=side*(-8*bow/(T*T));
            for(float tau=.035f;tau<T-.02f;tau+=.026f){
                var p=a+vel*tau+acc*(.5f*tau*tau)+Disc(size*.1f);
                stickers.Add(new Decal2{art=Sticker.Poof,pos=p,vel=(vel+acc*tau)*-.05f,height=size*Rand(.7f,1f),age=-tau,life=.36f,
                    pop=.06f,fade=.22f,grow=1.1f,rot=Rand(0,360),spin=Rand(-80,80)});
            }
        }
        // The line a round draws through the air behind it.
        void Tracer(Vector3 a,Vector3 b,float T,float u,float at=0)=>Streak(4,a,b,T,.075f*u,at,.08f,u);
        static Vector3 Nearest(Vector3[] tiles,Vector3 to)
        {
            var best=to;float gap=float.MaxValue;
            foreach(var tile in tiles){float d=(tile-to).sqrMagnitude;if(d<gap){gap=d;best=tile;}}
            return best;
        }
        // Life drawn out of a monster flows back to the gate.
        internal void Hearts(Vector3 from,Vector3 to,float u)
        {
            needsTick=true;
            for(int i=0;i<5;i++){
                var p=from+Disc(.3f*u);
                Stick(Sticker.HeartBit,p,(.42f+.06f*(i%2))*u,i*.06f,.42f,.08f,.04f,(to-p)/.42f);
            }
            Pop(Sticker.HealPlus,to,.9f*u,.42f,.5f);
        }

        // ---- pet skills, passives and statuses that have no picture of their own ----
        bool PlainArt(BattleCue cue,Vector3 from,Vector3 ground,float u,bool sustain)
        {
            if(sustain)return false;
            float T=ContactTime(cue);
            var to=ground+U*(.3f*u);
            switch(cue){
                case BattleCue.Toll:
                    // The great bell swings over the middle of the field and its rings sweep every lane.
                    Stick(Sticker.GreatBell,ground+U*(.4f*u),2.4f*u,0,1.15f,.16f,.25f,default,0,0,.3f,0,1);
                    for(int i=0;i<3;i++)Floor(Sticker.Ripple,ground,1.6f*u,T+i*.16f,.72f,0,0,5.2f);
                    Shake(T,.05f);
                    return true;
                case BattleCue.Shot:
                    Fly(Sticker.WaterHead,from,to,T,.8f*u,0,300);
                    Stretch(Sticker.WaterStream,from,to,.6f*u,T*.45f,.3f);
                    Floor(Sticker.WaterSplash,ground,1.5f*u,T,.55f,Rand(0,360),0,1.1f);
                    Skid(Sticker.WaterDrop,to,8,.26f*u,1.25f*u,T);
                    Shake(T,.03f);
                    return true;
                case BattleCue.Dart:
                    Fly(Sticker.StrawArrow,from,to,T,1.6f*u);
                    Pop(Sticker.HitBurst,to,1.3f*u,T,.4f);
                    return true;
                case BattleCue.Slash:
                    Pop(Sticker.SlashCut,to,1.6f*u,T,.4f);
                    Stick(Sticker.Crescent,to-R*(1.3f*u),2.0f*u,Mathf.Max(0,T-.12f),.3f,.06f,.1f,R*(8f*u));
                    return true;
                case BattleCue.Sweep:
                    Pop(Sticker.HitBurst,to,1.0f*u,T,.3f);
                    Roll(Sticker.WindWave,to-R*(1.3f*u),to+R*(1.2f*u),.24f,1.15f*u,Mathf.Max(0,T-.12f),.3f,false);
                    return true;
                case BattleCue.Meteor:
                    Plunge(Sticker.Meteor,to,1.3f*u,T,0,0,160);
                    Ring(ground,.24f*u,2.42f*u,.41f,FireMid,T);
                    Boom(to,1.47f*u,T,7);
                    Shake(T,.05f);
                    return true;
                case BattleCue.Drain:
                    for(int i=0;i<5;i++){
                        var p=to+Disc(.3f*u);
                        Stick(Sticker.HeartBit,p,(.42f+.06f*(i%2))*u,T+i*.06f,.42f,.08f,.04f,(from-p)/.42f);
                    }
                    Pop(Sticker.HitBurst,to,.9f*u,T,.3f);
                    return true;
                case BattleCue.Mark:
                    Stick(Sticker.Crosshair,to,1.21f*u,0,.6f,.1f,.14f,default,0,0,0,-.75f);
                    return true;
                case BattleCue.Peel:
                    Pop(Sticker.CrackedArmor,to,.91f*u,0,.42f);
                    Debris(to,10,3.7f*u,Steel,.03f,.23f*u);
                    return true;
                case BattleCue.Push:
                    // Streaks and snow cross the tile in the direction of the shove.
                    for(int i=0;i<14;i++){
                        var p=ground+R*Rand(-.46f,.46f)*u-U*Rand(.18f,.67f)*u;
                        var v=U*Rand(4,7)*u+R*Rand(-.55f,.55f)*u;
                        Speck(i%4==0?Sprite.Snow:Sprite.Streak,p,v,Rand(.12f,.25f)*u,
                            i%4==0?0:Rand(.55f,1.46f)*u,Rand(.22f,.37f),i%2==0?WindWhite:MirrorBlue,Rand(0,.13f));
                    }
                    Smoke(ground,2,.35f*u,.3f*u,1.15f*u,.47f,C(137,215,248,132),Clear(WindWhite),0,2.9f*u,.27f);
                    return true;
                case BattleCue.Silence:
                    Stick(Sticker.MuteMark,to+U*(.67f*u),.78f*u,0,.74f,.1f,.24f,U*(.45f*u));
                    Motes(to,12,.5f*u,.058f*u,.51f,Hex,MirrorBlue,.02f,.19f,U*1.8f*u,4);
                    return true;
                default:return false;
            }
        }
    }
}
