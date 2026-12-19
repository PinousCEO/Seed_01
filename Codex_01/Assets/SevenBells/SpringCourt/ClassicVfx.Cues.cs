using UnityEngine;

namespace SevenBells
{
    // Pet skills, equipment passives and statuses. Each is toon geometry sized to one tile (u),
    // with a few sprite specks as accents.
    internal sealed partial class ClassicVfx
    {
        static readonly Color32 Water=C(70,176,255),WaterLight=C(214,244,255),Steel=C(170,182,200),MarkRed=C(255,82,70),
            HealGreen=C(120,232,138),HealLight=C(226,255,214),WindWhite=C(232,246,255,170),MirrorBlue=C(150,220,255),Hex=C(170,96,236);

        internal static float ContactTime(BattleCue cue)
        {
            switch(cue){
                case BattleCue.Shot:case BattleCue.Dart:return .24f;
                case BattleCue.Meteor:return .34f;
                case BattleCue.EmberScatter:return .38f;
                case BattleCue.Slash:case BattleCue.Sweep:case BattleCue.ExtraHit:case BattleCue.Arc:return .12f;
                case BattleCue.Toll:return .3f;
                case BattleCue.Drain:return .16f;
                default:return 0;
            }
        }

        void Speck(Sprite sprite,Vector3 p,Vector3 vel,float size,float length,float life,Color32 c,float at)
        {
            var q=New(sprite,p,size,size*.6f,life,c,Clear(c));
            q.age=-at;q.vel=vel;q.fadeIn=.03f;q.layer=2;q.add=.35f;
            if(length>0){q.face=Face.Velocity;q.length=length;}
            Add(q);
        }

        void Honeycomb(Vector3 ground,float u)
        {
            // A honeycomb wall assembles cell by cell in front of the gate, then drips away.
            var g=ground+U*.75f*u;float r=.5f*u,step=r*.9f;
            Color32 honey=C(255,176,36),comb=C(255,214,96);
            Plate(g,r,0,1.05f,comb,0,4);
            for(int i=0;i<6;i++){
                float a=(30+60*i)*Mathf.Deg2Rad;
                Plate(g+(R*Mathf.Cos(a)+U*Mathf.Sin(a))*step,r,.05f+i*.035f,1.0f-i*.035f,i%2==0?honey:comb,0,3);
            }
            for(int i=0;i<4;i++){
                float a=(i<2?0:180)*Mathf.Deg2Rad;float side=i%2==0?1:-1;
                var p=g+R*(Mathf.Cos(a)*step*2)+U*(side*step*.0f)+(i%2==0?U:-U)*(step*1.0f);
                Plate(p,r,.26f+i*.03f,.76f-i*.03f,honey,0,3);
            }
            for(int i=0;i<7;i++)
                Ball(g+R*Rand(-.9f,.9f)*u-U*Rand(.2f,.5f)*u,Rand(.1f,.17f)*u,-U*Rand(.2f,.6f)*u,.35f+i*.07f,.55f,.15f,honey,0,true,0,6);
            Spray(g,16,2.4f*u,.5f,C(255,244,190),honey,.08f,5,2.2f,.06f*u);
        }

        // ground: the tile (or the monster's feet). from: the gate in that lane.
        internal void Cue(BattleCue cue,Vector3 from,Vector3 ground,float u,bool sustain=false,int look=0)
        {
            needsTick=true;
            PrepareIce();
            if(cue==BattleCue.EmberScatter){
                ScatterEmber(from,ground,u,ContactTime(cue));
                return;
            }
            if(look>0 && !sustain && PetCue(look-1,cue,from,ground,u))return;
            if(spellAir!=null && PlainArt(cue,from,ground,u,sustain))return;
            if(GearArt(cue,from,ground,u,sustain,look==BellBattle.BottleLook))return;
            float T=ContactTime(cue);
            var to=ground+U*(.28f*u);
            switch(cue){
                case BattleCue.Heal:
                    for(int i=0;i<6;i++){
                        var p=ground+R*((i-2.5f)*.42f*u)+U*Rand(0,.2f*u);
                        Ball(p,Rand(.22f,.32f)*u,U*Rand(1.0f,1.7f)*u,i*.04f,.7f,.2f,i%2==0?HealGreen:HealLight,0,true,1.1f,0,3);
                    }
                    Motes(ground+U*.3f*u,14,1.2f*u,.09f*u,.9f,HealLight,HealGreen,0,.25f,U*.9f*u,2);
                    break;
                case BattleCue.Ward:
                    var ward=ground+U*(.82f*u);
                    Stick(Sticker.Shield,ward,1.21f*u,0,.76f,.15f,.28f,U*(.24f*u));
                    Glow(ward,.6f*u,2.4f*u,.56f,MirrorBlue,0);
                    Motes(ward,21,.92f*u,.146f*u,.74f,HolyWhite,MirrorBlue,.02f,.28f,U*(1.8f*u),3);
                    Ring(ground,.57f*u,2.3f*u,.49f,MirrorBlue,0);
                    break;
                case BattleCue.Buff:
                    for(int i=0;i<5;i++){
                        var p=ground+R*((i-2)*.34f*u);
                        Spike(p,U,.13f*u,Rand(.45f,.7f)*u,i*.045f,.5f,true,i%2==0?FireMid:Gold,1);
                    }
                    Spray(ground+U*.2f*u,12,2.2f*u,.4f,FireHot,FireMid,.05f,-1,2.2f,.05f*u,.8f);
                    break;

                case BattleCue.Shot:{
                    // A water cannon: a head of water leads a solid jet, which bursts into a crown on the target.
                    var path=to-from;var d=path.normalized;var v=path/T;
                    Ball(from,.5f*u,v,0,T,.03f,WaterLight,0,true,0,0,0,300);
                    Beam(from,d,.42f*u,path.magnitude,T*.55f,.42f,Water,0);
                    Beam(from,d,.2f*u,path.magnitude,T*.55f,.5f,WaterLight,0);
                    for(int i=0;i<9;i++){
                        float at=T*.6f+i*.035f;
                        Ball(from+Vector3.Cross(d,lens.transform.forward)*Rand(-.12f,.12f)*u,Rand(.2f,.32f)*u,v*1.15f,at,T/1.15f,.03f,i%2==0?WaterLight:Water,0,true);
                    }
                    // Round gouts of water fan out and fall back: a splash, not a crystal.
                    for(int i=0;i<13;i++){
                        float a=(i-6)*.24f;var dir=(U*Mathf.Cos(a)+R*Mathf.Sin(a)).normalized;
                        float reach=1-.07f*Mathf.Abs(i-6);
                        Ball(to+dir*(.15f*u),Rand(.24f,.4f)*reach*u,dir*Rand(2.6f,3.8f)*reach*u,T+Rand(0,.04f),.6f,.12f,i%2==0?Water:WaterLight,0,i%3!=0,.5f,9);
                    }
                    Ball(to,.75f*u,Vector3.zero,T,.22f,.12f,WaterLight,0,true,0,0,6);
                    Spray(to,22,3.0f*u,.5f,WaterLight,Water,T,8,2.2f,.07f*u);
                    Stain(ground,1.25f*u,T,1.2f,.2f,Water);
                    Shake(T,.03f);
                    break;}
                case BattleCue.Dart:{
                    var v=(to-from)/T;var d=v.normalized;
                    solidVel=v;
                    Spike(from-d*(.7f*u),d,.26f*u,.95f*u,0,T+.02f,true,C(250,240,214),0);
                    solidVel=Vector3.zero;
                    Speck(Sprite.Streak,from,v,.1f*u,.9f*u,T,C(255,250,230,190),0);
                    Expose(Drawing.Star,to,to,U,.36f*u,.34f*u,T,.22f);
                    Spray(to,12,2.4f*u,.36f,HolyWhite,Gold,T,7,2.2f,.05f*u);
                    break;}
                case BattleCue.Slash:{
                    // Two crossing blades sweep through the target.
                    for(int i=0;i<2;i++){
                        var dir=(R*(i==0?1:-1)+U*.55f).normalized;
                        solidVel=dir*(9f*u);
                        Spike(to-dir*(1.0f*u),dir,.2f*u,.95f*u,T-.1f+i*.05f,.2f,true,C(238,236,255),1);
                        solidVel=Vector3.zero;
                    }
                    Expose(Drawing.Star,to,to,U,.4f*u,.38f*u,T+.03f,.24f);
                    Spray(to,14,2.6f*u,.38f,C(255,255,255),Hex,T,7,2.2f,.05f*u);
                    break;}
                case BattleCue.Sweep:{
                    solidVel=R*(11f*u);
                    Spike(to-R*(1.25f*u),R,.26f*u,1.0f*u,0,.22f,true,Water,0);
                    solidVel=Vector3.zero;
                    for(int i=0;i<4;i++)Speck(Sprite.Streak,to-R*(.9f*u)+U*Rand(-.25f,.25f)*u,R*(9f*u),.09f*u,.8f*u,.2f,WindWhite,i*.02f);
                    Spray(to,10,2.2f*u,.36f,WaterLight,Water,T,7,2.2f,.05f*u);
                    break;}
                case BattleCue.Meteor:{
                    var start=to+U*(3.6f*u)-R*(1.4f*u);var v=(to-start)/T;
                    Ball(start,.5f*u,v,0,T,.03f,FireMid,1,true,0,0,7,300);
                    for(int i=0;i<5;i++)Ball(start-v*(.025f*(i+1)),(.34f-.05f*i)*u,v,.025f*(i+1),T-.025f*(i+1),.03f,i<2?FireHot:FireDeep,1,true);
                    Spray(to,26,3.2f*u,.5f,FireHot,FireDeep,T,9,2.2f,.07f*u);
                    for(int i=0;i<5;i++)Spike(ground+R*((i-2)*.2f*u),(U+R*((i-2)*.42f)).normalized,.2f*u,Rand(.45f,.8f)*u,T,.34f,true,i%2==0?FireMid:FireHot,1);
                    Stain(ground,1.1f*u,T,1.2f,.2f,C(255,120,44));
                    Shake(T,.05f);
                    break;}
                case BattleCue.ExtraHit:
                    Expose(Drawing.Star,to,to,U,.46f*u,.44f*u,T,.26f);
                    for(int i=0;i<3;i++)Spike(to,(U*Mathf.Cos(i*2.1f+.5f)+R*Mathf.Sin(i*2.1f+.5f)).normalized,.11f*u,.5f*u,T,.24f,true,Gold,1);
                    Spray(to,12,2.5f*u,.36f,HolyWhite,GoldDeep,T,7,2.2f,.05f*u);
                    break;
                case BattleCue.Arc:{
                    var a=from+U*(.28f*u);var mid=(a+to)*.5f;
                    Expose(Drawing.Chain,mid,mid,to-a,.26f*u,Vector3.ProjectOnPlane(to-a,lens.transform.forward).magnitude*.5f,0,T+.22f);
                    Expose(Drawing.Star,to,to,U,.4f*u,.38f*u,T,.24f);
                    Spray(to,12,2.6f*u,.36f,BoltWhite,BoltDeep,T,7,2.2f,.05f*u);
                    break;}
                case BattleCue.Drain:
                    for(int i=0;i<6;i++){
                        var p=to+Disc(.3f*u);
                        Ball(p,Rand(.2f,.3f)*u,(from-p)/.42f,T+i*.045f,.42f,.05f,i%2==0?C(255,86,120):C(255,170,186),1,true);
                    }
                    Spray(to,10,2.0f*u,.34f,C(255,190,200),C(196,40,84),T,6,2.2f,.05f*u);
                    break;

                case BattleCue.Slow:
                    Stain(ground,(sustain?.8f:1.05f)*u,0,sustain?1.3f:1.5f,.25f,C(92,178,255));
                    for(int i=0;i<(sustain?2:5);i++){
                        float x=sustain?(i==0?-.36f:.36f):(i-2)*.2f;
                        Erupt(ground+R*(x*u)-U*(.05f*u),(U+R*(x*1.5f)).normalized,.15f*u,Rand(.28f,.46f)*u,i*.03f,sustain?1.3f:.9f,i%2==0);
                    }
                    if(!sustain)Motes(to,8,.4f*u,.07f*u,.7f,IceWhite,IceMid,.05f,.2f,-U*.3f*u,2);
                    break;
                case BattleCue.Poison:
                    if(!sustain)Stain(ground,.95f*u,0,1.3f,.3f,C(118,204,72));
                    for(int i=0;i<(sustain?2:5);i++){
                        var p=ground+R*Rand(-.3f,.3f)*u+U*Rand(.05f,.3f)*u;
                        Ball(p,Rand(.1f,.19f)*u,U*Rand(.5f,1.0f)*u,i*.07f,Rand(.5f,.75f),.12f,i%2==0?Toxic:Violet,0,true,.8f,0,2);
                    }
                    break;
                case BattleCue.Burn:
                    for(int i=0;i<(sustain?2:4);i++){
                        var p=ground+R*Rand(-.26f,.26f)*u+U*Rand(.1f,.4f)*u;
                        Spike(p,(U+R*Rand(-.3f,.3f)).normalized,Rand(.14f,.2f)*u,Rand(.3f,.5f)*u,i*.05f,Rand(.3f,.42f),true,i%2==0?FireMid:FireHot,1);
                    }
                    Spray(to,sustain?4:9,1.6f*u,.45f,FireHot,FireDeep,.03f,-2,2.2f,.045f*u,.6f);
                    break;
                case BattleCue.Mark:
                    // Four red tips close on the target like a crosshair.
                    for(int i=0;i<4;i++){
                        var dir=(i==0?U:i==1?R:i==2?-U:-R);
                        var tip=to+dir*((sustain?.62f:.95f)*u);
                        solidVel=sustain?Vector3.zero:-dir*(1.6f*u);
                        Spike(tip,-dir,.13f*u,.3f*u,0,sustain?1.3f:.55f,true,MarkRed,1);
                        solidVel=Vector3.zero;
                    }
                    if(!sustain)Ring(to,1.5f*u,.6f*u,.3f,MarkRed,0);
                    break;
                case BattleCue.Peel:
                    Ball(to,.62f*u,Vector3.zero,0,.16f,.1f,Steel,0,true,0,0,10);
                    for(int i=0;i<4;i++){
                        var dir=(R*(i<2?-1:1)+U*(i%2==0?.9f:-.2f)).normalized;
                        solidVel=dir*(3.4f*u);
                        Spike(to,dir,.2f*u,.42f*u,.1f,.3f,true,i%2==0?Steel:C(226,232,244),0);
                        solidVel=Vector3.zero;
                    }
                    Spray(to,12,2.6f*u,.4f,C(244,248,255),Steel,.06f,9,2.2f,.05f*u);
                    break;
                case BattleCue.Push:
                    for(int i=0;i<3;i++){
                        solidVel=U*(7f*u);
                        Spike(ground+R*((i-1)*.3f*u)-U*(.9f*u),U,.16f*u,.6f*u,i*.03f,.2f,true,C(226,244,255),0);
                        solidVel=Vector3.zero;
                    }
                    for(int i=0;i<6;i++)Speck(Sprite.Streak,ground+R*Rand(-.45f,.45f)*u-U*Rand(.3f,.9f)*u,U*(7f*u),.08f*u,.8f*u,.24f,WindWhite,i*.02f);
                    break;
                case BattleCue.Silence:
                    Ring(to,1.5f*u,.35f*u,.32f,Hex,0);
                    for(int i=0;i<3;i++){
                        float a=i*2.094f+.4f;var dir=R*Mathf.Cos(a)+U*Mathf.Sin(a);
                        solidVel=-dir*(3.2f*u);
                        Spike(to+dir*(.9f*u),-dir,.13f*u,.36f*u,0,.3f,true,Hex,1);
                        solidVel=Vector3.zero;
                    }
                    Ball(to,.26f*u,Vector3.zero,.24f,.3f,.12f,Hex,0,true,0,0,4);
                    break;

                case BattleCue.Trap:{
                    float life=sustain?1.35f:1.6f;
                    Color32 thorn=C(176,70,116);
                    Grow(ground-R*(.42f*u),ground+U*(.38f*u),ground+R*(.42f*u),.13f*u,0,life,false,LeafMid,thorn);
                    Grow(ground+R*(.3f*u)-U*(.12f*u),ground-U*(.3f*u),ground-R*(.34f*u)-U*(.1f*u),.1f*u,.05f,life,true,LeafDeep,thorn);
                    if(!sustain)Stain(ground,.9f*u,0,1.4f,.3f,C(96,170,70));
                    break;}
                case BattleCue.TrapSprung:{
                    Color32 thorn=C(176,70,116);
                    for(int i=0;i<3;i++){
                        float x=(i-1)*.36f;
                        Grow(ground+R*(x*u),ground+R*(-x*1.4f*u)+U*(.45f*u),ground+R*(x*.4f*u)+U*(.85f*u),.14f*u,i*.04f,.85f,i!=1,LeafMid,thorn);
                    }
                    Spray(to,14,2.2f*u,.45f,LeafLight,LeafDeep,.1f,6,2.2f,.06f*u);
                    break;}
                case BattleCue.FireFloor:
                    Stain(ground,1.05f*u,0,sustain?1.3f:1.7f,.3f,C(255,124,40));
                    for(int i=0;i<(sustain?3:6);i++){
                        var p=ground+R*Rand(-.38f,.38f)*u+U*Rand(-.2f,.2f)*u;
                        Spike(p,(U+R*Rand(-.25f,.25f)).normalized,Rand(.15f,.22f)*u,Rand(.26f,.5f)*u,i*(sustain?.3f:.05f),Rand(.32f,.46f),true,i%2==0?FireMid:FireHot,1);
                    }
                    Spray(ground+U*.15f*u,sustain?4:10,1.5f*u,.5f,FireHot,FireDeep,.05f,-2,2.2f,.045f*u,.6f);
                    break;
                case BattleCue.Mirror:{
                    float life=sustain?1.35f:1.2f;
                    // A standing pane: two thin crystals with a glint.
                    Spike(ground-R*(.14f*u),(U-R*.08f).normalized,.34f*u,.9f*u,0,life,true,MirrorBlue,0);
                    Spike(ground+R*(.16f*u),(U+R*.1f).normalized,.26f*u,.66f*u,.04f,life,false,C(206,240,255),0);
                    if(!sustain)Expose(Drawing.Star,to+U*.3f*u,to+U*.3f*u,U,.3f*u,.28f*u,.1f,.3f);
                    break;}
                case BattleCue.MirrorBurst:
                    Ball(to,.4f*u,Vector3.zero,0,.1f,.08f,MirrorBlue,0,true,0,0,9);
                    for(int i=0;i<2;i++){
                        var dir=i==0?R:-R;
                        solidVel=dir*(8f*u);
                        Spike(to,dir,.18f*u,.7f*u,.04f,.16f,true,C(206,240,255),1);
                        solidVel=Vector3.zero;
                    }
                    Expose(Drawing.Star,to,to,U,.42f*u,.4f*u,0,.24f);
                    break;
            }
        }
    }
}
