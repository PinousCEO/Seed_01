using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    public sealed partial class BellBattle
    {
        readonly GuildPet[] companions;
        int expeditionTurn, lastPetTurn;
        public readonly List<GuildPet> PetActivations=new();
        public int ExpeditionTurn => expeditionTurn;
        async Task ResolvePets()
        {
            PetActivations.Clear();
            if(expeditionTurn==lastPetTurn || hp<=0)return;
            lastPetTurn=expeditionTurn;
            for(int slot=0;slot<companions.Length;slot++)
            {
                var pet=companions[slot];
                if(expeditionTurn<=slot || (expeditionTurn-slot)%pet.period!=0)continue;
                var living=foes.OrderBy(f=>f.y).ThenBy(f=>f.x).ToArray();
                var lead=living.FirstOrDefault();
                int power=pet.power;
                if(lead==null && pet.effect!="Heal" && pet.effect!="Ward" && pet.effect!="Rally" && pet.effect!="StoredWard")continue;
                cueLook=pet.id+1;
                switch(pet.effect)
                {
                    case "Heal": await Cue(BattleCue.Heal);hp=Math.Min(HealthLimit,hp+ScaleHealth(power));break;
                    case "Ward": await Cue(BattleCue.Ward);AddShield(ScaleHealth(power));break;
                    case "Rally": _=Cue(BattleCue.Heal);await Cue(BattleCue.Ward);hp=Math.Min(HealthLimit,hp+ScaleHealth(power));AddShield(ScaleHealth(power));break;
                    case "Lead": await Cue(BattleCue.Shot,lead.Cell);await Damage(lead,ScaleAttack(power));break;
                    case "Rear":
                        var rear=living.OrderByDescending(f=>f.y).First();
                        await Cue(BattleCue.Dart,rear.Cell);await Damage(rear,ScaleAttack(power));break;
                    case "Strong":
                        var strongest=living.OrderByDescending(f=>f.hp).First();
                        await Cue(BattleCue.Slash,strongest.Cell);await Damage(strongest,ScaleAttack(power));break;
                    case "Row":
                        var row=living.Where(f=>f.y==lead.y).ToArray();
                        await Cue(BattleCue.Sweep,Array.ConvertAll(row,f=>f.Cell));
                        foreach(var f in row)await Damage(f,ScaleAttack(power));
                        break;
                    case "Pair":
                        var pair=living.Take(2).ToArray();
                        await Cue(BattleCue.Shot,Array.ConvertAll(pair,f=>f.Cell));
                        foreach(var f in pair)await Damage(f,ScaleAttack(power));
                        break;
                    case "Slow":
                        var slowed=living.Take(power).ToArray();
                        await Cue(BattleCue.Slow,Array.ConvertAll(slowed,f=>f.Cell));
                        foreach(var f in slowed)Slow(f);
                        break;
                    case "Push":
                        var pushed=living.Take(power).ToArray();
                        await Cue(BattleCue.Push,Array.ConvertAll(pushed,f=>f.Cell));
                        foreach(var f in pushed)await Push(f);
                        break;
                    case "Peel":
                        var armored=living.OrderByDescending(f=>f.armor).First();
                        if(armored.armor<=0){cueLook=0;continue;}
                        await Cue(BattleCue.Peel,armored.Cell);armored.armor=Math.Max(0,armored.armor-ScaleAttack(power));break;
                    case "Mark":
                        var marked=living.OrderByDescending(f=>f.hp).First();
                        await Cue(BattleCue.Mark,marked.Cell);marked.petMark=Math.Max(marked.petMark,power+1);break;
                    case "Venom": await Cue(BattleCue.Poison,lead.Cell);lead.poison=Math.Max(lead.poison,power);break;
                    case "Finish":
                        var wounded=living.OrderBy(f=>f.hp).First();
                        await Cue(BattleCue.Dart,wounded.Cell);
                        await Damage(wounded,ScaleAttack(power));
                        if(wounded.hp==0)
                        {
                            var next=living.Where(f=>f.hp>0).OrderBy(f=>f.hp).FirstOrDefault();
                            if(next!=null){await Cue(BattleCue.Dart,next.Cell);await Damage(next,ScaleAttack(power));}
                        }
                        break;
                    case "Drain":
                        await Cue(BattleCue.Drain,lead.Cell);
                        await Damage(lead,ScaleAttack(power));
                        hp=Math.Min(HealthLimit,hp+lead.lastHpLoss);
                        break;
                    case "Silence":
                        var shooter=living.Where(f=>f.kind==1 || f.kind==2).OrderBy(f=>f.clock).FirstOrDefault();
                        if(shooter==null){cueLook=0;continue;}
                        await Cue(BattleCue.Silence,shooter.Cell);
                        shooter.clock+=power;
                        break;
                    case "SeedTrap":
                        var walker=living.FirstOrDefault(f=>f.y>0 && At(f.x,f.y-1)==null && traps[f.Cell-Columns]==0);
                        if(walker==null){cueLook=0;continue;}
                        traps[walker.Cell-Columns]=2;
                        await Cue(BattleCue.Trap,walker.Cell-Columns);
                        break;
                    case "StarFire":
                        LightFloor(lead.Cell,power);
                        await Cue(BattleCue.FireFloor,lead.Cell);
                        break;
                    case "MeteorDive":
                        var center=living.OrderByDescending(f=>f.hp).First();
                        await Cue(BattleCue.Meteor,center.Cell);
                        await Damage(center,ScaleAttack(power));
                        foreach(var f in living.Where(f=>TouchesSide(center,f)))
                            await Damage(f,ScaleAttack(power/2));
                        break;
                    case "StoredWard":
                        await Cue(BattleCue.Ward);
                        AddShield(ScaleHealth(power));
                        keepWard=true;
                        break;
                    default: throw new InvalidOperationException(pet.effect);
                }
                PetActivations.Add(pet);
            }
            cueLook=0;
        }
        static bool TouchesSide(Foe a,Foe b)
        {
            bool overlapsX=a.x<b.x+b.size && b.x<a.x+a.size;
            bool overlapsY=a.y<b.y+b.size && b.y<a.y+a.size;
            return overlapsX && (a.y+a.size==b.y || b.y+b.size==a.y)
                || overlapsY && (a.x+a.size==b.x || b.x+b.size==a.x);
        }
    }
}
