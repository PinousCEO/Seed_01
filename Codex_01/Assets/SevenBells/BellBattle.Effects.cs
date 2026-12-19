using System;

namespace SevenBells
{
    // The same owner can wear different variants. Keep the prototype for rules and
    // resolve the item in the expedition's frozen loadout when drawing its badge.
    internal enum EffectKind { Augment, Weapon, Essence, Charge }
    internal readonly struct BattleEffect
    {
        internal readonly EffectKind Kind;
        internal readonly int Id, Damage, Armor, Heal, Shield, Bonus, Cell;
        internal BattleEffect(EffectKind kind,int id,int damage=0,int armor=0,int heal=0,int shield=0,int bonus=0,int cell=-1)
        {
            Kind=kind;Id=id;Damage=damage;Armor=armor;Heal=heal;Shield=shield;Bonus=bonus;Cell=cell;
        }
    }

    public sealed partial class BellBattle
    {
        internal event Action<BattleEffect> EffectResolved;
        int totalWorn,contactCell=-1;
        readonly struct Snapshot
        {
            internal readonly int damage,armor,hp,shield;
            internal Snapshot(BellBattle b)
            {
                damage=b.Points;armor=b.totalWorn;hp=b.hp;shield=b.shield;b.contactCell=-1;
            }
            internal void Report(BellBattle b,EffectKind kind,int id)
            {
                if(b.EffectResolved==null)return;
                var result=new BattleEffect(kind,id,b.Points-damage,b.totalWorn-armor,
                    Math.Max(0,b.hp-hp),Math.Max(0,b.shield-shield),cell:b.contactCell);
                if(result.Damage+result.Heal+result.Shield+result.Armor>0 || b.contactCell>=0)
                    b.EffectResolved.Invoke(result);
            }
        }
        void ShowBonus(int id)
        {
            if(Has(id))EffectResolved?.Invoke(new BattleEffect(EffectKind.Augment,id,bonus:Bonus(id)));
        }
        internal int AugmentPower(int id,int size,bool preview=false)
        {
            int power=BellCodex.Augments[id].PowerAt(size);
            if(BuildGroup(id)!=5)return power;
            int count=Stack(5)+(preview && !Has(id)?1:0);
            return Percent(power,count>=3?120:count==2?110:100);
        }
        internal int WeaponCharge(int owner)=>weaveCounts[owner];
    }
}
