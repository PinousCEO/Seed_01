using System;
using System.Collections.Generic;

namespace SevenBells
{
    // These are already-owned spoils, separate from the base rewards eligible for doubling.
    internal sealed class MonsterLoot
    {
        internal int Gold, Stones;
        internal readonly List<int> Items=new();
        internal bool Any=>Gold>0 || Stones>0 || Items.Count>0;
        internal void Restore(Camp camp)
        {
            Gold=Math.Max(0,camp.dropGold);
            Stones=Math.Max(0,camp.dropStones);
            if(camp.dropItems!=null)
                foreach(int id in camp.dropItems)
                    if(id>=0 && id<EquipmentCodex.Count)Items.Add(id);
        }
        internal void Record(Camp camp)
        {
            camp.dropGold=Gold;
            camp.dropStones=Stones;
            camp.dropItems=Items.ToArray();
        }
    }

    public sealed partial class ExpeditionProfile
    {
        // Rolls are independent of the puzzle generator, combat AI and summon guarantees.
        internal const int GoldPercent=35, StonePercent=3, GearPerThousand=5, BossGearPerThousand=50;
        internal const int BossGold=4,BossStones=1;
        internal static (int gold,int stones,bool gear) RollLoot(Random rng,bool boss) =>
            (boss?BossGold:rng.Next(100)<GoldPercent?1:0, boss?BossStones:rng.Next(100)<StonePercent?1:0,
             rng.Next(1000)<(boss?BossGearPerThousand:GearPerThousand));

        internal (int gold,int stones,GearItem item) CollectLoot(MonsterLoot loot,Random rng,bool boss,int index,Camp camp)
        {
            if(index<0 || index>=32)return default;
            int bit=1<<index;
            if(camp!=null){
                if((camp.looted&bit)!=0)return default;
                // A retry has the same authored enemies. Even an empty roll must stay empty.
                rng=new Random(unchecked(camp.seed*397+index*1000003));
            }
            var roll=RollLoot(rng,boss);
            int gold=Math.Min(roll.gold,int.MaxValue-silver), stones=Math.Min(roll.stones,int.MaxValue-seals);
            GearItem item=null;
            if(roll.gear && HasAccess(JourneyFeature.Gear)){
                bool accessory=HasAccess(JourneyFeature.Accessories) && rng.Next(2)==1;
                int grade=rng.Next(10)==0?1:0;
                var pool=GuildCollection.ItemPool(accessory,grade);
                if(pool.Length>0){
                    item=Add(pool[rng.Next(pool.Length)].id,grade,0);
                    loot.Items.Add(item.id);
                }
            }
            if(gold==0 && stones==0 && item==null)return default;
            loot.Gold+=gold;loot.Stones+=stones;
            silver+=gold;seals+=stones;
            if(camp!=null){
                camp.looted|=bit;
                loot.Record(camp);
                WriteTrail(camp,false);
            }
            Save();
            return (gold,stones,item);
        }
    }
}
