using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    public sealed partial class BellBattle
    {
        internal Func<int,int[],Task> PresentSpell;
        bool enhancedThisTurn, keepWard;
        public string LastSpell {get; private set;}

        async Task InvokeSpells(RuneMatch m,Foe contact)
        {
            foreach(int owner in Party)
            {
                int id=RaidCodex.Starter(owner), form=id%10, element=id/10;
                if(element!=m.color)continue;
                int power=AttackBonus(owner);
                bool support=owner>=18 && owner<30 && SupportReady(owner);
                if(support && owner==18)power+=20;
                var first=contact!=null && contact.hp>0 ? contact :
                    foes.OrderBy(f=>f.LaneGap(LaneForRune(m.origin))).ThenBy(f=>f.y).FirstOrDefault();
                if(form==0 && first!=null)first=await FireGemBolts(id,m,power);
                else{
                    var targets=FormTargets(form,first).ToArray();
                    await ShowSpell(id,targets);
                    await ApplyForm(form,element,targets,power,baseSpellId:id);
                    first=targets.FirstOrDefault();
                }
                LastSpell=RaidCodex.SpellNames[id];
                if(support)await EnhanceSpell(owner,first);
            }
        }

        Task ShowSpell(int id,Foe[] targets) => PresentSpell==null ? Task.CompletedTask :
            PresentSpell(id,targets.Select(f=>f.Cell).ToArray());

        async Task<Foe> FireGemBolts(int id,RuneMatch match,int power)
        {
            int element=id/10;
            int remaining=match.cells.Count(i=>!board.runes[i].star && board.runes[i].color==element);
            int damage=ScaleAttack(RaidCodex.HitPercent(0,power));
            Foe first=null;
            while(remaining>0 && foes.Count>0)
            {
                // Reserve only hits a target can receive. Armor/resists may leave survivors for a later wave.
                var slots=new List<(Foe foe,int hits)>(foes.Count);
                foreach(var foe in foes)
                {
                    int ceiling=foe.petMark>0?Percent(damage,120):damage;
                    if(element==RaidCodex.Weakness(foe.species))ceiling=Percent(ceiling,100+WeaknessPercent);
                    slots.Add((foe,1+(foe.hp-1)/ceiling));
                }
                var wave=new List<Foe>(remaining);
                while(remaining>0 && slots.Count>0)
                {
                    int index=random.Next(slots.Count);
                    var slot=slots[index];
                    wave.Add(slot.foe);
                    if(slot.hits==1)slots.RemoveAt(index);
                    else slots[index]=(slot.foe,slot.hits-1);
                    remaining--;
                }
                var targets=wave.ToArray();
                await ShowSpell(id,targets);
                await ApplyForm(0,element,targets,power,first==null,baseSpellId:id);
                first??=targets[0];
            }
            return first;
        }

        async Task EnhanceSpell(int hero,Foe lead)
        {
            if(hero==18)_=Cue(BattleCue.Buff);
            if(hero==22){shield+=ScaleHealth(5);_=Cue(BattleCue.Ward);}
            if(hero==28){shield+=ScaleHealth(5);keepWard=true;_=Cue(BattleCue.Ward);}
            if(hero==21 && !enhancedThisTurn){hp=Math.Min(HealthLimit,hp+ScaleHealth(2));enhancedThisTurn=true;_=Cue(BattleCue.Heal);}
            if(lead==null)return;
            switch(hero){
                case 19:
                    if(lead.y<BackRow && At(lead.x,lead.y+1)!=null)await Cue(BattleCue.ExtraHit,lead.Cell+Columns);
                    await HitCell(lead.x,lead.y+1,ScaleAttack(60));break;
                case 20:
                    var near=foes.Where(f=>f!=lead).OrderBy(f=>Math.Abs(f.x-lead.x)+Math.Abs(f.y-lead.y)).FirstOrDefault();
                    if(near!=null)await Cue(BattleCue.ExtraHit,near.Cell);
                    await Damage(near,ScaleAttack(45));break;
                case 21: if(lead.hp>0){lead.poison=Math.Max(lead.poison,3);_=Cue(BattleCue.Poison,lead.Cell);}break;
                case 23: mirrors[lead.Cell]=1;freshMirrors.Add(lead);_=Cue(BattleCue.Mirror,lead.Cell);break;
                case 24:
                    fire[lead.Cell]=Math.Max(2,fire[lead.Cell]);
                    if(lead.y<BackRow)fire[lead.Cell+Columns]=Math.Max(2,fire[lead.Cell+Columns]);
                    _=lead.y<BackRow?Cue(BattleCue.FireFloor,lead.Cell,lead.Cell+Columns):Cue(BattleCue.FireFloor,lead.Cell);
                    break;
                case 25:
                    var chilled=foes.Where(f=>f.y<=lead.y && lead.y<f.y+f.size).ToArray();
                    _=Cue(BattleCue.Slow,Array.ConvertAll(chilled,f=>f.Cell));
                    foreach(var f in chilled)Slow(f);
                    break;
                case 26:
                    await Cue(BattleCue.ExtraHit,foes.Where(f=>f.LaneGap(lead.x)==0).Select(f=>f.Cell).ToArray());
                    await Column(lead.x,ScaleAttack(45));break;
                case 27:
                    int snare=lead.y<BackRow?lead.Cell+Columns:lead.Cell;
                    traps[snare]=2;_=Cue(BattleCue.Trap,snare);break;
                case 29:
                    await Cue(BattleCue.ExtraHit,foes.Where(f=>f.LaneGap(0)==0 || f.LaneGap(Columns-1)==0).Select(f=>f.Cell).ToArray());
                    await Column(0,ScaleAttack(45));await Column(Columns-1,ScaleAttack(45));break;
            }
        }

        IEnumerable<Foe> FormTargets(int form,Foe first)
        {
            if(first==null || first.hp<=0)first=foes.OrderBy(f=>f.y).ThenBy(f=>f.x).FirstOrDefault();
            if(first==null)return Array.Empty<Foe>();
            var nearest=foes.OrderBy(f=>Math.Abs(f.x-first.x)+Math.Abs(f.y-first.y)).ThenBy(f=>f.y);
            switch(form){
                case 1:return nearest.Take(2);
                case 2:return foes.OrderByDescending(f=>f.hp).Take(1);
                case 3:return nearest.Where(f=>f.LaneGap(first.x)==0);
                case 4:return nearest.Where(f=>f==first || TouchesSide(first,f));
                case 5:return nearest.Take(3);
                case 6:return foes.OrderBy(f=>f.y).ThenBy(f=>f.hp).Take(1);
                case 7:return foes.OrderBy(f=>f.y).Take(1);
                case 8:return nearest.Where(f=>f.y<=first.y && first.y<f.y+f.size);
                case 9:return foes;
                default:return new[]{first};
            }
        }

        async Task ApplyForm(int form,int element,Foe[] targets,int power,bool firstWave=true,int baseSpellId=-1)
        {
            if(form==7)shield+=ScaleHealth(5);
            if(element==4 && firstWave){shield+=ScaleHealth(2);if(form!=7)_=Cue(BattleCue.Ward);}
            if(targets.Length==0)return;
            var lead=targets[0];
            if(element==1 && firstWave){Slow(lead);_=Cue(BattleCue.Slow,lead.Cell);}
            if(element==3 && firstWave){lead.poison=Math.Max(2,lead.poison);_=Cue(BattleCue.Poison,lead.Cell);}
            int damage=ScaleAttack(RaidCodex.HitPercent(form,power));
            foreach(var target in targets)
            {
                if(target.hp<=0)continue;
                if(element==0){Burn(target,2);_=Cue(BattleCue.Burn,target.Cell);}
                await DealDamage(target,damage,element,poisonKill:false,baseSpellId:baseSpellId);
            }
            if(element==2 && firstWave)
            {
                var arc=foes.Where(f=>f!=lead).OrderBy(f=>Math.Abs(f.x-lead.x)+Math.Abs(f.y-lead.y)).ThenBy(f=>f.y).FirstOrDefault();
                if(arc!=null)await Cue(BattleCue.Arc,lead.Cell,arc.Cell);
                await DealDamage(arc,ScaleAttack(40),element,poisonKill:false,baseSpellId:baseSpellId);
            }
        }
    }
}
