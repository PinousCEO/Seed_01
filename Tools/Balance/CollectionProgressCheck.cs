using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    static class CollectionProgressCheck
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException(reason);
        }

        internal static void Run()
        {
            RewardCheck.UseMemorySave();
            var previous=UnityEngine.Random.Seeded;
            UnityEngine.Random.Seeded=new System.Random(731);
            try { CheckGearAndWishes();CheckPets();CheckChainMerge();CheckAccessorySlots(); }
            finally { UnityEngine.Random.Seeded=previous; }
            Console.WriteLine("PASS equipment, preserved outfit slots, summon pools, wish selection, pets and route access");
        }

        static void CheckAccessorySlots()
        {
            var p=ExpeditionProfile.ProgressKit(5);
            var items=p.Gear.Where(g=>EquipmentCodex.IsAccessory(g.id)).ToArray();
            Check(items.Length==5 && p.EquippedAccessories.SequenceEqual(items.Take(3)),"five milestones, three places");
            items[4].locked=true;
            var old=p.Gear.Take(10).Select(g=>g.uid).ToArray();
            var sparse=(int[])old.Clone();
            sparse[5]=sparse[7]=0;
            p.Town.outfit=old.Concat(sparse).Concat(old).ToArray();
            // Serialize a five-accessory loadout and three legacy presets.
            string raw=JsonUtility.ToJson(p);
            string firstEight=string.Join(",",old.Take(8));
            raw=raw.Replace("\"slots\":["+firstEight+"]","\"slots\":["+string.Join(",",old)+"]");
            Check(raw.Contains("\"slots\":["+string.Join(",",old)+"]"),"legacy slots fixture");
            var restored=ExpeditionProfile.FromJson(raw);
            Check(restored.Gear.Count==p.Gear.Count && restored.Gear.Last().locked &&
                  restored.Gear.Last().level==items[4].level,"legacy ownership and upgrade state");
            Check(restored.EquippedAccessories.Select(g=>g.uid).SequenceEqual(old.Skip(5).Take(3)),"legacy equipped order");
            Check(restored.Preset(1,false) && restored.InSlot(5).uid==old[6] && restored.InSlot(6).uid==old[8] &&
                  restored.InSlot(7).uid==old[9] && restored.Preset(2,false) && restored.InSlot(5).uid==old[5],"preset boundaries");
            var expected=p.PreviewEquip(items[3],6);
            Check(p.Equip(items[3],6) && p.InSlot(6)==items[3] && !p.IsEquipped(items[1]) &&
                  p.Attack(0)==expected.attack && p.StartingGateHealth==expected.health,"chosen swap and stats");
            var duplicate=p.TestItem(items[3].id,2);
            Check(p.Equip(duplicate,7) && p.InSlot(6)==duplicate && p.InSlot(7)==items[2],"one per type");
            p.AutoEquip();
            Check(p.EquippedAccessories.Count()==3 && p.InSlot(6)==duplicate,"auto equip must preserve full loadout");
            var after=ExpeditionProfile.FromJson(JsonUtility.ToJson(p));
            Check(after.InSlot(6).uid==duplicate.uid && after.EquippedAccessories.Count()==3,"reloaded slot order");
            p.TestItem(duplicate.id,2);p.TestItem(duplicate.id,2);
            var result=p.MergeAll(g=>g.id==duplicate.id && g.tier==2);
            Check(result.Count==1 && p.InSlot(6)==result[0] && p.EquippedAccessories.Count()==3,"merge retained physical slot");
        }

        static void CheckChainMerge()
        {
            var p=ExpeditionProfile.FromJson("");
            p.CompleteGate(3,false);
            var gear=(System.Collections.Generic.List<GearItem>)p.Gear;
            var original=p.InSlot(0);
            original.tier=0;
            for(int i=0;i<8;i++)gear.Add(new GearItem { uid=10001+i, id=original.id });
            var locked=new GearItem { uid=10010, id=original.id, locked=true };
            gear.Add(locked);
            Check(ExpeditionProfile.CountMerges(new[]{original,original,locked})==0,"locked item counted in preview");
            int expected=p.Mergeable;
            Check(expected==4,"nine matching items should merge three times, then once more");
            int before=gear.Count;
            var made=p.MergeAll();
            Check(made.Count==expected && gear.Count==before-2*expected,"chain merge count differs from preview");
            Check(gear.Contains(locked) && made.Count(gear.Contains)==1,"locked or intermediate gear after chain merge");
            Check(p.InSlot(0)==made.Last() && p.Mergeable==0,"chain merge lost equipped item");
            var high=new GearItem { id=original.id, tier=EquipmentCodex.MaxTier-1 };
            var max=new GearItem { id=original.id, tier=EquipmentCodex.MaxTier };
            Check(ExpeditionProfile.CountMerges(new[]{max,max,high,high,high})==1,"merge beyond max tier");
            var low=new GearItem { id=original.id, tier=EquipmentCodex.MaxTier-2 };
            Check(ExpeditionProfile.CountMerges(new[]{high,low,low,high,low})==2,"mixed tiers skipped carry");
        }

        static void CheckGearAndWishes()
        {
            var p=ExpeditionProfile.FromJson("");
            var weapon=p.InSlot(0);
            p.CompleteGate(2,false);
            string before=JsonUtility.ToJson(p);
            p.ToggleLock(weapon);
            Check(!p.Preset(0,true) && !p.Upgrade(weapon) && !p.Unequip(0),"gear before 1-3");
            Check(JsonUtility.ToJson(p)==before,"locked gear changed inventory or wallet");
            p.CompleteGate(3,false);
            Check(p.Upgrade(weapon),"weapon at 1-3");
            int slot=EquipmentCodex.WeaponSlots;
            // A partial outfit edit must neither overwrite nor equip a hidden slot.
            p.Town.outfit[slot]=int.MaxValue;
            Check(p.Preset(0,true) && p.Town.outfit[slot]==int.MaxValue,"hidden preset overwritten");
            Check(p.Unequip(0) && p.Preset(0,false) && p.InSlot(0)==weapon && p.InSlot(slot)==null,"weapon-only preset");
            p.CompleteGate(4,false);
            Check(!p.Trade(p.Town.day) && !p.Improve(TownBook.Plaza),"town before 1-5");
            p.CompleteGate(5,false);
            Check(p.Trade(p.Town.day) && p.Improve(TownBook.Plaza),"town at 1-5");

            int jewelry=ExpeditionProfile.FirstClearAccessory(0);
            p.CompleteGate(11,false);
            p.Town.draws=50;
            p.Town.chosen=weapon.id+1;
            before=JsonUtility.ToJson(p);
            p.Wish(1);
            Check(p.ClaimWish()==null && p.OpenChest(1,false).Count==0,"summons before 1-12");
            Check(JsonUtility.ToJson(p)==before,"early summon spent keys or pity progress");
            p.CompleteGate(12,false);
            Check(p.ClaimWish()?.id==weapon.id && p.ClaimWish()==null,"weapon wish at 1-12");
            p.Award(ExpeditionProfile.BundleKeys);
            int keys=p.Keys;
            var mixed=p.OpenChest(ExpeditionProfile.BundleDraws);
            Check(mixed.Count==ExpeditionProfile.BundleDraws && mixed.All(g=>!EquipmentCodex.IsAccessory(g.id))
                && p.Keys==keys-ExpeditionProfile.BundleKeys,"legacy chest bypassed accessory gate");
            p.CompleteGate(19,false);
            p.Town.draws=100;
            p.Wish(jewelry);
            Check(p.Town.chosen==weapon.id+1,"premature accessory selection");
            p.Town.chosen=jewelry+1;
            before=JsonUtility.ToJson(p);
            Check(p.ClaimWish()==null && p.OpenChest(1,true).Count==0,"accessories before 1-20");
            Check(JsonUtility.ToJson(p)==before,"early accessory claim changed state");
            Check(p.CompleteGate(20,true),"first chapter clear");
            var first=p.InSlot(slot);
            Check(first?.id==jewelry && p.Preset(0,true) && p.Town.outfit[slot]==first.uid,"accessory preset at 1-20");
            Check(p.Unequip(slot) && p.Preset(0,false) && p.InSlot(slot)==first,"restore accessory");
            Check(p.ClaimWish()?.id==jewelry && p.ClaimWish()==null,"accessory wish at 1-20");
            Check(EquipmentCodex.IsAccessory(p.OpenChest(1,true).Single().id),"accessory draw at 1-20");
        }

        static void CheckPets()
        {
            var p=ExpeditionProfile.FromJson("");
            p.CompleteGate(20,true);
            p.SelectRegion(1);
            p.CompleteGate(4,false);
            p.Town.guest=2;
            p.Town.guestDay=p.Town.day;
            string before=JsonUtility.ToJson(p);
            Check(p.Pets.Contains(0) && p.PartyPets(0).Length==0 && p.TravelTeam(0).Length==0,"starter or guest active before 2-5");
            Check(!p.AssignPet(0,-1,0) && !p.TrainPet(0) && p.OpenPets(1).Count==0,"pet actions before 2-5");
            Check(JsonUtility.ToJson(p)==before,"locked pet action changed keys, stones or formation");
            p.CompleteGate(5,false);
            int stones=p.Stones,cost=p.TrainingCost(0),keys=p.Keys;
            Check(p.PartyPets(0).Single()==0 && p.TrainPet(0) && p.Stones==stones-cost,"pet training at 2-5");
            Check(p.OpenPets(1).Count==1 && p.Keys==keys-1,"pet draw at 2-5");
            Check(p.AssignPet(1,-1,0) && !p.AssignPet(WorkshopDungeon.Lockyard,-1,0),"pet route gate");
            p.UseDefaultPets(1);
            p=ExpeditionProfile.Load();
            Check(p.PartyPets(1).Single()==0 && p.Town.Rank(0)==1,"saved pet team and training");
            p.CompleteGate(10,false);
            Check(p.AssignPet(WorkshopDungeon.Lockyard,-1,0),"quarry formation at 2-10");
        }
    }
}
