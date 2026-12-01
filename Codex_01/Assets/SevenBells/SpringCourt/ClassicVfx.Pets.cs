using UnityEngine;

namespace SevenBells
{
    // One drawn picture per companion skill. The board is seen from above: shots travel over the
    // floor, things from the sky shrink onto their target, and splashes, fires and marks lie flat
    // on the tile. Sizes are in tiles (u).
    internal sealed partial class ClassicVfx
    {
        // Returns false when this companion has no picture for the cue, so the plain one is drawn.
        bool PetCue(int pet,BattleCue cue,Vector3 from,Vector3 ground,float u)
        {
            float T=ContactTime(cue);
            var to=ground+U*(.3f*u);
            var gate=ground+U*(.85f*u);
            switch(pet){
                case 0:                            // honey shield
                    if(cue!=BattleCue.Ward)return false;
                    HoneyShieldArt(ground,u);return true;
                case 1:                            // water cannon: a jet over the floor, a ring of water where it lands
                    if(cue!=BattleCue.Shot)return false;
                    Fly(Sticker.WaterHead,from,to,T,.8f*u,0,300);
                    Stretch(Sticker.WaterStream,from,to,.6f*u,T*.45f,.3f);
                    Floor(Sticker.WaterSplash,ground,1.5f*u,T,.55f,Rand(0,360),0,1.1f);
                    Skid(Sticker.WaterDrop,to,8,.26f*u,1.25f*u,T);
                    Shake(T,.03f);
                    return true;
                case 2:                            // first aid
                    if(cue!=BattleCue.Heal)return false;
                    Pop(Sticker.MedCross,gate,1.9f*u,0,1.0f);
                    Spray(gate,12,2.2f*u,.5f,HealLight,HealGreen,.1f,0,2.2f,.06f*u);
                    return true;
                case 3:                            // winged seeds spin down and crack the armour
                    if(cue!=BattleCue.Peel)return false;
                    for(int i=0;i<3;i++)Plunge(Sticker.WingSeed,to+R*((i-1)*.25f*u),.7f*u,.2f,i*.05f,700);
                    Pop(Sticker.CrackedArmor,to,1.6f*u,.24f,.65f);
                    return true;
                case 4:                            // a lantern shows the weak point
                    if(cue!=BattleCue.Mark)return false;
                    Pop(Sticker.Lantern,to+U*(1.1f*u),1.2f*u,0,.95f);
                    Floor(Sticker.Crosshair,ground,1.6f*u,.2f,.75f,0,90,0);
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
                    Spray(gate,10,2.0f*u,.5f,HealLight,HealGreen,.15f,0,2.2f,.06f*u);
                    return true;
                case 8:                            // a brass wedge driven in from above
                    if(cue!=BattleCue.Peel)return false;
                    Plunge(Sticker.Wedge,to,1.2f*u,.2f);
                    Pop(Sticker.ArmorBronze,to,1.6f*u,.2f,.65f);
                    Shake(.2f,.03f);
                    return true;
                case 9:                            // twin squirts
                    if(cue!=BattleCue.Shot)return false;
                    for(int i=0;i<3;i++)Fly(Sticker.WaterDrop,from,to,T,(.55f-.1f*i)*u,i*.04f);
                    Floor(Sticker.WaterSplash,ground,.9f*u,T,.45f,Rand(0,360),0,1.0f);
                    Skid(Sticker.WaterDrop,to,5,.18f*u,.8f*u,T,.24f);
                    return true;
                case 10:                           // ink
                    if(cue!=BattleCue.Mark)return false;
                    Fly(Sticker.InkSplat,from,to,.24f,.5f*u,0,500);
                    Floor(Sticker.InkSplat,ground,1.8f*u,.24f,.9f,Rand(0,360),0,.1f);
                    return true;
                case 11:                           // frozen breath rolls up the lane and frosts the floor
                    if(cue!=BattleCue.Slow)return false;
                    for(int i=0;i<4;i++)Fly(Sticker.FrostPuff,from+R*Rand(-.2f,.2f)*u,to,.3f,(.5f+.15f*i)*u,i*.05f,120);
                    Floor(Sticker.Snowflake,ground,1.8f*u,.3f,.9f,0,50,.1f);
                    return true;
                case 12:                           // flint and spark
                    if(cue!=BattleCue.Shot)return false;
                    Fly(Sticker.Flint,from,to,T,.5f*u,0,700);
                    Floor(Sticker.FireBurst,ground,1.6f*u,T,.5f,Rand(0,360),60,.3f);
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
                case 16:                           // three pecks from three sides
                    if(cue!=BattleCue.Dart)return false;
                    for(int i=0;i<3;i++){
                        var dir=(U*(i==1?1:.35f)+R*(i-1)).normalized;float at=Mathf.Max(0,T-.16f+i*.09f);
                        Fly(Sticker.Beak,to+dir*(1.5f*u),to+dir*(.2f*u),.07f,.95f*u,at);
                        Pop(Sticker.HitBurst,to+dir*(.1f*u),(.8f+.15f*i)*u,at+.07f,.24f,i*40);
                    }
                    return true;
                case 17:                           // needle and thread
                    if(cue!=BattleCue.Peel)return false;
                    Fly(Sticker.Needle,from,to,.2f,1.4f*u);
                    Pop(Sticker.ArmorStitched,to,1.6f*u,.2f,.65f);
                    return true;
                case 18:                           // a seal stamped down from above
                    if(cue!=BattleCue.Mark)return false;
                    Plunge(Sticker.SealStamp,to,1.7f*u,.14f,0,0,-12);
                    Floor(Sticker.SealStamp,ground,1.7f*u,.14f,.85f,-12,0,0);
                    Shake(.14f,.03f);
                    return true;
                case 19:                           // a gust sweeps up the lane over the floor
                    if(cue!=BattleCue.Push)return false;
                    Stick(Sticker.Gust,ground-U*(1.0f*u),1.9f*u,0,.36f,.08f,.12f,U*(5f*u),0,0,0,0,0,true);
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
                    Stick(Sticker.Crescent,to-R*(1.3f*u),2.0f*u,Mathf.Max(0,T-.12f),.3f,.06f,.1f,R*(8f*u));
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
                case 25:                           // embers rain down and catch
                    if(cue!=BattleCue.Sweep)return false;
                    for(int i=0;i<3;i++)Plunge(Sticker.Ember,ground+R*((i-1)*.3f*u),.5f*u,.18f,Mathf.Max(0,T-.14f+i*.04f));
                    Floor(Sticker.FireBurst,ground,1.25f*u,T+.08f,.5f,Rand(0,360),60,.3f);
                    return true;
                case 26:                           // thorn trap laid on the tile
                    if(cue!=BattleCue.Trap)return false;
                    Floor(Sticker.ThornTrap,ground,1.15f*u,0,1.5f,0,0,0);
                    return true;
                case 27:                           // a wave front rolls up the lane over the floor
                    if(cue!=BattleCue.Push)return false;
                    Stick(Sticker.Wave,ground-U*(1.1f*u),1.2f*u,0,.42f,.1f,.14f,U*(4.5f*u),0,0,0,0,0,true);
                    return true;
                case 28:                           // falling stars set the tile alight
                    if(cue!=BattleCue.FireFloor)return false;
                    for(int i=0;i<3;i++)Plunge(Sticker.StarFlame,ground+R*((i-1)*.3f*u),.6f*u,.2f,i*.08f);
                    Floor(Sticker.FireBurst,ground,1.4f*u,.24f,.9f,Rand(0,360),40,.15f);
                    return true;
                case 29:                           // a load of ore dropped on the armour
                    if(cue!=BattleCue.Peel)return false;
                    Plunge(Sticker.OreChunk,to,1.0f*u,.2f,0,400);
                    Pop(Sticker.ArmorRock,to,1.6f*u,.2f,.65f);
                    Shake(.2f,.04f);
                    return true;
                case 30:                           // a silver web spun over the tile
                    if(cue!=BattleCue.Poison)return false;
                    Floor(Sticker.SilkWeb,ground,1.9f*u,0,.95f,0,40,.05f);
                    return true;
                case 31:                           // meteor dive: it grows out of the sky, then fire rolls out over the floor
                    if(cue!=BattleCue.Meteor)return false;
                    Plunge(Sticker.Meteor,to,1.3f*u,T,0,0,160);
                    Floor(Sticker.FireBurst,ground,2.0f*u,T,.6f,Rand(0,360),50,.5f);
                    Pop(Sticker.HitBurst,to,1.4f*u,T,.3f);
                    Shake(T,.05f);
                    return true;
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
                    Spray(gate,12,2.2f*u,.5f,HealLight,HealGreen,.2f,0,2.2f,.06f*u);
                    return true;
                default: return false;
            }
        }
    }
}
