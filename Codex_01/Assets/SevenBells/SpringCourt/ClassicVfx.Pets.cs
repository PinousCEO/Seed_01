using UnityEngine;

namespace SevenBells
{
    // One drawn picture per companion skill. They are on screen for under a second, so each is
    // illustrated art that pops, flies or sweeps, with a few specks. Sizes are in tiles (u).
    internal sealed partial class ClassicVfx
    {
        // Art flies from a to b with its top leading (or its bottom, when flipped).
        void Fly(Sticker art,Vector3 a,Vector3 b,float T,float height,float at=0,float spin=0,bool flip=false)
        {
            var dir=(b-a).normalized;
            float rot=Mathf.Atan2(-Vector3.Dot(dir,R),Vector3.Dot(dir,U))*Mathf.Rad2Deg+(flip?180:0);
            Stick(art,a,height,at,T,.05f,.03f,(b-a)/T,rot,spin);
        }
        // Art bursts into place with an overshoot and a white flash, holds, then fades.
        void Pop(Sticker art,Vector3 pos,float height,float at,float life=.6f,float rot=0,float spin=0,float grow=.1f) =>
            Stick(art,pos,height,at,life,.13f,.18f,default,rot,spin,0,.18f,grow,1);

        // Returns false when this companion has no picture for the cue, so the plain one is drawn.
        bool PetCue(int pet,BattleCue cue,Vector3 from,Vector3 ground,float u)
        {
            float T=ContactTime(cue);
            var to=ground+U*(.3f*u);
            var gate=ground+U*(.85f*u);
            var above=to+U*(2.6f*u);
            switch(pet){
                case 0:                            // honey shield
                    if(cue!=BattleCue.Ward)return false;
                    HoneyShieldArt(ground,u);return true;
                case 1:{                           // water cannon
                    if(cue!=BattleCue.Shot)return false;
                    Fly(Sticker.WaterHead,from,to,T,.8f*u,0,300);
                    Stretch(Sticker.WaterStream,from,to,.6f*u,T*.45f,.36f);
                    Pop(Sticker.WaterSplash,ground+U*(.5f*u),2.0f*u,T,.6f);
                    for(int i=0;i<6;i++){
                        var dir=Fan(.5f);
                        Stick(Sticker.WaterDrop,to+dir*(.2f*u),Rand(.2f,.32f)*u,T+Rand(0,.05f),.5f,.06f,.15f,dir*Rand(2.4f,3.6f)*u,Rand(-30,30),0,8f*u);
                    }
                    Shake(T,.03f);
                    return true;}
                case 2:                            // first aid
                    if(cue!=BattleCue.Heal)return false;
                    Pop(Sticker.MedCross,gate,1.9f*u,0,1.0f);
                    Spray(gate,12,2.2f*u,.5f,HealLight,HealGreen,.1f,-2,2.2f,.06f*u,.7f);
                    return true;
                case 3:                            // winged seeds crack the armour
                    if(cue!=BattleCue.Peel)return false;
                    for(int i=0;i<3;i++)Fly(Sticker.WingSeed,above+R*((i-1)*1.2f*u),to,.2f,.8f*u,i*.04f,500,true);
                    Pop(Sticker.CrackedArmor,to,1.6f*u,.22f,.65f);
                    return true;
                case 4:                            // a lantern shows the weak point
                    if(cue!=BattleCue.Mark)return false;
                    Pop(Sticker.Lantern,to+U*(1.1f*u),1.2f*u,0,.95f);
                    Pop(Sticker.Crosshair,to,1.5f*u,.2f,.75f,0,90);
                    return true;
                case 5:                            // charcoal smoke
                    if(cue!=BattleCue.Poison)return false;
                    Pop(Sticker.SmokeCloud,to+U*(.2f*u),1.7f*u,0,.95f,0,0,.25f);
                    return true;
                case 6:                            // a straw arrow
                    if(cue!=BattleCue.Dart)return false;
                    Fly(Sticker.StrawArrow,from,to,T,1.3f*u);
                    Pop(Sticker.HitBurst,to,1.3f*u,T,.4f);
                    return true;
                case 7:                            // bandaged sprouts
                    if(cue!=BattleCue.Heal)return false;
                    for(int i=0;i<3;i++)Pop(Sticker.Sprout,gate+R*((i-1)*.8f*u)+U*(i==1?.15f*u:0),(i==1?1.7f:1.3f)*u,i*.09f,1.0f-i*.09f);
                    Spray(gate,10,2.0f*u,.5f,HealLight,HealGreen,.15f,-2,2.2f,.06f*u,.7f);
                    return true;
                case 8:                            // a brass wedge
                    if(cue!=BattleCue.Peel)return false;
                    Fly(Sticker.Wedge,above,to+U*(.3f*u),.2f,1.4f*u,0,0,true);
                    Pop(Sticker.CrackedArmor,to,1.6f*u,.2f,.65f);
                    Shake(.2f,.03f);
                    return true;
                case 9:                            // twin squirts
                    if(cue!=BattleCue.Shot)return false;
                    for(int i=0;i<3;i++)Fly(Sticker.WaterDrop,from,to,T,(.55f-.1f*i)*u,i*.04f);
                    Pop(Sticker.WaterSplash,ground+U*(.3f*u),1.2f*u,T,.5f);
                    return true;
                case 10:                           // ink
                    if(cue!=BattleCue.Mark)return false;
                    Fly(Sticker.InkSplat,from,to,.24f,.5f*u,0,500);
                    Pop(Sticker.InkSplat,to,1.7f*u,.24f,.85f,Rand(0,360));
                    return true;
                case 11:                           // frozen breath
                    if(cue!=BattleCue.Slow)return false;
                    for(int i=0;i<4;i++)Fly(Sticker.FrostPuff,from+R*Rand(-.2f,.2f)*u,to,.3f,(.5f+.15f*i)*u,i*.05f,120);
                    Pop(Sticker.Snowflake,to,1.6f*u,.3f,.85f,0,50);
                    Stain(ground,1.2f*u,.3f,1.4f,.25f,C(92,178,255));
                    return true;
                case 12:                           // flint and spark
                    if(cue!=BattleCue.Shot)return false;
                    Fly(Sticker.Flint,from,to,T,.5f*u,0,700);
                    Pop(Sticker.FireBurst,ground+U*(.55f*u),1.5f*u,T,.5f);
                    return true;
                case 13:                           // pollen pouch
                    if(cue!=BattleCue.Poison)return false;
                    Fly(Sticker.PollenPouch,from,to,.24f,.6f*u,0,400);
                    Pop(Sticker.PollenCloud,to+U*(.15f*u),1.8f*u,.24f,.9f,0,0,.25f);
                    return true;
                case 14:                           // jade leaves
                    if(cue!=BattleCue.Ward)return false;
                    ShieldArt(Sticker.JadeLeaves,ground,u,2.2f,C(226,255,236),C(52,186,132));
                    return true;
                case 15:                           // paper blade
                    if(cue!=BattleCue.Dart)return false;
                    Fly(Sticker.PaperBlade,from,to,T,1.0f*u);
                    Pop(Sticker.SlashMark,to,1.6f*u,T,.4f);
                    return true;
                case 16:                           // three pecks
                    if(cue!=BattleCue.Dart)return false;
                    for(int i=0;i<3;i++)Pop(Sticker.HitBurst,to+R*((i-1)*.3f*u)+U*((i%2)*.25f*u),(.8f+.2f*i)*u,T-.14f+i*.08f,.26f,i*40);
                    return true;
                case 17:                           // needle and thread
                    if(cue!=BattleCue.Peel)return false;
                    Fly(Sticker.Needle,from,to,.2f,1.4f*u);
                    Pop(Sticker.CrackedArmor,to,1.6f*u,.2f,.65f);
                    return true;
                case 18:                           // seal stamp
                    if(cue!=BattleCue.Mark)return false;
                    Pop(Sticker.SealStamp,to,1.6f*u,0,.95f,-12);
                    Ring(to,.6f*u,2.4f*u,.4f,MarkRed,.1f);
                    Shake(.1f,.03f);
                    return true;
                case 19:                           // gust
                    if(cue!=BattleCue.Push)return false;
                    Stick(Sticker.Gust,ground-U*(1.0f*u),1.9f*u,0,.36f,.08f,.12f,U*(5f*u));
                    return true;
                case 20:                           // coral
                    if(cue!=BattleCue.Sweep)return false;
                    Pop(Sticker.Coral,ground+U*(.6f*u),1.6f*u,T+Rand(0,.06f),.6f);
                    return true;
                case 21:                           // pearls of life
                    if(cue!=BattleCue.Drain)return false;
                    for(int i=0;i<5;i++)Fly(Sticker.Pearl,to+Disc(.3f*u),from,.42f,(.4f+.06f*(i%2))*u,T+i*.06f);
                    Pop(Sticker.HitBurst,to,.9f*u,T,.3f);
                    return true;
                case 22:                           // crescent slash
                    if(cue!=BattleCue.Slash)return false;
                    Stick(Sticker.Crescent,to-R*(1.3f*u),2.0f*u,T-.12f,.3f,.06f,.1f,R*(8f*u));
                    Pop(Sticker.HitBurst,to,1.0f*u,T,.3f);
                    return true;
                case 23:                           // compass wall
                    if(cue!=BattleCue.Ward)return false;
                    ShieldArt(Sticker.CompassWall,ground,u,2.0f,C(244,248,255),C(70,130,236));
                    return true;
                case 24:                           // whistle steam and silence
                    if(cue!=BattleCue.Silence)return false;
                    for(int i=0;i<3;i++)Fly(Sticker.SteamPuff,from,to,.26f,(.5f+.15f*i)*u,i*.05f,150);
                    Pop(Sticker.MuteMark,to+U*(.7f*u),1.5f*u,.26f,.85f);
                    return true;
                case 25:                           // scattered embers
                    if(cue!=BattleCue.Sweep)return false;
                    for(int i=0;i<3;i++)Fly(Sticker.Ember,above+R*Rand(-1f,1f)*u,ground+R*((i-1)*.3f*u),.2f,.6f*u,Mathf.Max(0,T-.14f+i*.04f),0,true);
                    Pop(Sticker.FireBurst,ground+U*(.45f*u),1.2f*u,T+.08f,.5f);
                    return true;
                case 26:                           // thorn trap
                    if(cue!=BattleCue.Trap)return false;
                    Pop(Sticker.ThornTrap,ground+U*(.2f*u),1.5f*u,0,1.5f);
                    return true;
                case 27:                           // wave
                    if(cue!=BattleCue.Push)return false;
                    Stick(Sticker.Wave,ground-U*(1.1f*u),1.4f*u,0,.42f,.1f,.14f,U*(4.5f*u));
                    return true;
                case 28:                           // star fire
                    if(cue!=BattleCue.FireFloor)return false;
                    for(int i=0;i<3;i++)Stick(Sticker.StarFlame,ground+R*((i-1)*.3f*u)+U*(2.4f*u)+R*(.8f*u),.8f*u,i*.08f,.22f,.05f,.03f,(-U*2.2f-R*.8f)*u/.22f);
                    Pop(Sticker.FireBurst,ground+U*(.5f*u),1.4f*u,.24f,.8f);
                    Stain(ground,1.15f*u,.2f,1.6f,.3f,C(255,150,60));
                    return true;
                case 29:                           // ore crush
                    if(cue!=BattleCue.Peel)return false;
                    Fly(Sticker.OreChunk,above,to,.2f,1.1f*u,0,400);
                    Pop(Sticker.CrackedArmor,to,1.6f*u,.2f,.65f);
                    Shake(.2f,.04f);
                    return true;
                case 30:                           // silver web
                    if(cue!=BattleCue.Poison)return false;
                    Pop(Sticker.SilkWeb,to,1.7f*u,0,.95f,0,40);
                    return true;
                case 31:{                          // meteor dive
                    if(cue!=BattleCue.Meteor)return false;
                    Fly(Sticker.Meteor,to+U*(3.6f*u)-R*(1.4f*u),to,T,1.6f*u,0,0,true);
                    Pop(Sticker.FireBurst,ground+U*(.7f*u),2.0f*u,T,.6f);
                    Stain(ground,1.2f*u,T,1.2f,.2f,C(255,120,44));
                    Shake(T,.05f);
                    return true;}
                case 32:                           // jelly dome
                    if(cue!=BattleCue.Ward)return false;
                    ShieldArt(Sticker.JellyDome,ground,u,2.3f,C(206,250,250),C(120,226,232));
                    return true;
                case 33:{                          // prism volley
                    if(cue!=BattleCue.Sweep)return false;
                    Sticker[] shards={Sticker.ShardRed,Sticker.ShardGold,Sticker.ShardGreen,Sticker.ShardBlue,Sticker.ShardViolet};
                    for(int i=0;i<5;i++)Fly(shards[i],to-R*(2.4f*u)+U*((i-2)*.5f*u),to+Disc(.2f*u),.14f,.8f*u,i*.03f);
                    Pop(Sticker.HitBurst,to,.9f*u,T+.06f,.3f);
                    return true;}
                case 34:                           // horn call covers both the heal and the ward
                    if(cue==BattleCue.Ward)return true;
                    if(cue!=BattleCue.Heal)return false;
                    Pop(Sticker.Horn,gate,1.3f*u,0,1.0f);
                    Spray(gate,12,2.2f*u,.5f,HealLight,HealGreen,.2f,-2,2.2f,.06f*u,.7f);
                    return true;
                default: return false;
            }
        }
    }
}
