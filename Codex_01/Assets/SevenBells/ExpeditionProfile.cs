using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    public sealed class GearItem
    {
        public int uid, id, tier, level;
        public GearItem Clone() => new GearItem { uid = uid, id = id, tier = tier, level = level };
    }

    // Equipment profile. Five elemental weapons and one accessory per jewelry type.
    [Serializable]
    public sealed partial class ExpeditionProfile
    {
        const string SaveKey = "SevenBells.Expedition.v1";
        [SerializeField] List<int> roster = new List<int>();          // v2 heroes, read only for migration
        [SerializeField] List<int> party;
        [SerializeField] int[] training;
        [SerializeField] int equipped, region, tickets = 12;
        [SerializeField] int[] bestGates;
        [SerializeField] int silver, seals, revision;
        [SerializeField] List<GearItem> gear = new List<GearItem>();
        [SerializeField] int[] slots;
        [SerializeField] int nextUid = 1, unlocked;
        [SerializeField] int accessoryMilestones;
        // One ordinary piece in each jewelry slot across the first five chapter clears.
        public static int FirstClearAccessory(int region) =>
            region >= 0 && region < EquipmentCodex.AccessorySlots ? EquipmentCodex.AccessoryForSlot(EquipmentCodex.WeaponSlots+region) : -1;

        public const int PartyLimit = 5, MaxRank = 10;
        public IReadOnlyList<GearItem> Gear => gear;
        public int Gold => silver;
        public int Stones => seals;
        public int Keys => tickets;
        public int Silver => silver;
        public int Seals => seals;
        public int Tickets => tickets;
        public int Region => region;
        public int Unlocked => unlocked;

        public GearItem InSlot(int slot) { int uid = slots[slot]; return uid == 0 ? null : gear.Find(g => g.uid == uid); }
        public bool IsEquipped(GearItem g) => g != null && slots.Contains(g.uid);
        GearItem EquippedOf(int id) => Enumerable.Range(0, EquipmentCodex.Slots).Select(InSlot).FirstOrDefault(g => g != null && g.id == id);
        GearItem Best(IEnumerable<GearItem> items) => items.OrderByDescending(g => g.tier).ThenByDescending(g => g.level).FirstOrDefault();

        // Battle loadout: weapons in slot order. The first one leads the run.
        public int[] Party => Enumerable.Range(0, EquipmentCodex.WeaponSlots).Select(InSlot).Where(g => g != null).Select(g => EquipmentCodex.Prototype(g.id)).ToArray();
        public int Equipped => Party.Length > 0 ? Party[0] : 0;
        public IEnumerable<GearItem> EquippedAccessories => Enumerable.Range(EquipmentCodex.WeaponSlots, EquipmentCodex.AccessorySlots)
            .Select(InSlot).Where(g => g != null);
        public int Tier(int id) => EquippedOf(id)?.tier ?? Best(gear.Where(g => g.id == id))?.tier ?? 0;
        public int Rank(int id) { var g = EquippedOf(id) ?? Best(gear.Where(x => x.id == id)); return g == null ? 0 : EquipmentCodex.Power(g.tier, g.level); }
        public GearItem BattleWeapon(int hero)
        {
            var g=InSlot(RaidCodex.Element(hero));
            return g!=null && EquipmentCodex.Prototype(g.id)==hero ? g : null;
        }
        public int Attack(int id) => BellBattle.BaseAttack + EquippedAccessories.Sum(EquipmentCodex.AttackStat);
        public int Vitality(int id) => EquippedOf(id) is GearItem g ? EquipmentCodex.HealthStat(g) : 0;
        public int GearVitality => EquippedAccessories.Sum(EquipmentCodex.HealthStat);

        public static ExpeditionProfile Load()
        {
            string raw = PlayerPrefs.GetString(SaveKey, "");
            ExpeditionProfile profile;
            try { profile = FromJson(raw); }
            catch (ArgumentException)
            {
                // Keep the original for recovery if a platform write ended mid-JSON.
                PlayerPrefs.SetString(SaveKey+".unreadable", raw);
                profile=FromJson("");
                Debug.LogWarning("원정 저장 데이터를 읽을 수 없어 원본을 보관하고 새 원정을 시작합니다.");
            }
            string normalized=JsonUtility.ToJson(profile);
            if (!string.Equals(raw,normalized,StringComparison.Ordinal))
            {
                PlayerPrefs.SetString(SaveKey,normalized);
                PlayerPrefs.Save();
            }
            return profile;
        }

        public static ExpeditionProfile FromJson(string json)
        {
            var p = string.IsNullOrEmpty(json) ? new ExpeditionProfile() : JsonUtility.FromJson<ExpeditionProfile>(json);
            if (p==null) throw new ArgumentException("Empty expedition profile", nameof(json));
            p.gear ??= new List<GearItem>();
            p.gear.RemoveAll(g => g == null || g.id < 0 || g.id >= EquipmentCodex.Count);
            var reserved=new HashSet<int>(p.gear.Where(g=>g.uid>0).Select(g=>g.uid));
            var seen=new HashSet<int>();
            int largest=reserved.Count>0?reserved.Max():0;
            if (p.nextUid<=largest || p.nextUid<=0) p.nextUid=largest==int.MaxValue?1:largest+1;
            foreach(var item in p.gear)
            {
                if(item.uid>0 && seen.Add(item.uid))continue;
                while(reserved.Contains(p.nextUid))p.nextUid=p.nextUid==int.MaxValue?1:p.nextUid+1;
                item.uid=p.nextUid; reserved.Add(item.uid);
                seen.Add(item.uid); p.nextUid=p.nextUid==int.MaxValue?1:p.nextUid+1;
            }
            p.roster ??= new List<int>();
            if (p.bestGates == null || p.bestGates.Length != RaidCodex.Routes.Length) Array.Resize(ref p.bestGates, RaidCodex.Routes.Length);
            // Version 3 stored any equipped accessory UID in the sixth slot.
            int legacyAccessory = p.slots?.Length == EquipmentCodex.WeaponSlots + 1 ? p.slots[EquipmentCodex.WeaponSlots] : 0;
            if (p.slots == null || p.slots.Length != EquipmentCodex.Slots) Array.Resize(ref p.slots, EquipmentCodex.Slots);
            // The roster-only Windows build also wrote revision 3, before gear was serialized.
            if (p.revision < 3 || (p.gear.Count == 0 && p.roster.Count > 0))
            {
                p.nextUid = Math.Max(1, p.nextUid);
                p.Migrate();
            }
            foreach (var g in p.gear) { g.tier = Mathf.Clamp(g.tier, 0, EquipmentCodex.MaxTier); g.level = Mathf.Clamp(g.level, 0, EquipmentCodex.LevelCap(g.tier)); }
            if (legacyAccessory != 0)
            {
                var item = p.gear.Find(g => g.uid == legacyAccessory && EquipmentCodex.IsAccessory(g.id));
                p.slots[EquipmentCodex.WeaponSlots] = 0;
                if (item != null) p.slots[EquipmentCodex.Slot(item.id)] = item.uid;
            }
            p.RestorePets();
            p.revision = Math.Max(5, p.revision);
            for (int s = 0; s < EquipmentCodex.Slots; s++) { var g = p.InSlot(s); if (g == null || EquipmentCodex.Slot(g.id) != s) p.slots[s] = 0; }
            if (p.Party.Length == 0)
            {
                if (!p.gear.Exists(g => !EquipmentCodex.IsAccessory(g.id))) p.Add(0, 2, 0);
                p.FillEmptySlots(null);
            }
            p.region = Mathf.Clamp(p.region, 0, RaidCodex.Routes.Length - 1);
            p.unlocked = Mathf.Clamp(Mathf.Max(p.unlocked, p.CompletedRegions), 0, RaidCodex.Routes.Length - 1);
            p.GrantMilestones(p.AugmentProgress);
            p.tickets = Mathf.Max(0, p.tickets);
            p.silver = Mathf.Max(0, p.silver);
            p.seals = Mathf.Max(0, p.seals);
            return p;
        }

        void Migrate()
        {
            bool fresh = revision == 0 && roster.Count == 0;
            if (fresh)
            {
                // A new expedition starts with one rare weapon for each gem colour.
                foreach (int id in new[] { 0, 1, 2, 3, 4 }) Add(id, 2, 0);
                silver = 120; seals = 6; tickets = 5;
            }
            else
            {
                // Former heroes become weapons. Heroes in the party arrive as rare, the rest as uncommon.
                var members = party ?? new List<int>();
                foreach (int id in roster.Where(i => i >= 0 && i < EquipmentCodex.ArchetypeCount).Distinct())
                {
                    int rank = training != null && id < training.Length ? training[id] : 0;
                    Add(id, members.Contains(id) ? 2 : 1, Mathf.Min(rank, EquipmentCodex.LevelCap(2)));
                }
                if (gear.Count == 0) foreach (int id in new[] { 0, 1, 2, 3, 4 }) Add(id, 2, 0);
                foreach (int id in members)
                {
                    var g = gear.Find(x => x.id == id);
                    if (g != null && slots[EquipmentCodex.Slot(id)] == 0) slots[EquipmentCodex.Slot(id)] = g.uid;
                }
            }
            FillEmptySlots(null);
            roster.Clear(); party = null; training = null;
            revision = 3;
        }

        GearItem Add(int id, int tier, int level)
        {
            if (nextUid <= 0) nextUid=1;
            while (gear.Exists(item=>item.uid==nextUid)) nextUid=nextUid==int.MaxValue?1:nextUid+1;
            int uid=nextUid;
            nextUid=uid==int.MaxValue?1:uid+1;
            var g = new GearItem { uid = uid, id = id, tier = tier, level = level };
            gear.Add(g); return g;
        }
        void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }

        public void AutoEquip(Func<GearItem,bool> include = null)
        {
            FillEmptySlots(include);
            Save();
        }

        void FillEmptySlots(Func<GearItem,bool> include)
        {
            var candidates = include == null ? gear.AsEnumerable() : gear.Where(include);
            for (int s = 0; s < EquipmentCodex.Slots; s++)
                if (InSlot(s) == null) { var g = Best(candidates.Where(x => EquipmentCodex.Slot(x.id) == s)); if (g != null) slots[s] = g.uid; }
        }
        public bool Equip(GearItem g)
        {
            if (g == null || !gear.Contains(g)) return false;
            slots[EquipmentCodex.Slot(g.id)] = g.uid; Save(); return true;
        }
        public bool Unequip(int slot)
        {
            if (slot < 0 || slot >= EquipmentCodex.Slots || slots[slot] == 0) return false;
            if (slot < EquipmentCodex.WeaponSlots && Party.Length <= 1) return false;
            slots[slot] = 0; Save(); return true;
        }
        public bool CanUpgrade(GearItem g) => g != null && g.level < EquipmentCodex.LevelCap(g.tier) && seals >= EquipmentCodex.StoneCost(g.level) && silver >= EquipmentCodex.GoldCost(g.level);
        public bool Upgrade(GearItem g)
        {
            if (!CanUpgrade(g) || !gear.Contains(g)) return false;
            seals -= EquipmentCodex.StoneCost(g.level); silver -= EquipmentCodex.GoldCost(g.level); g.level++; Save(); return true;
        }

        // Three identical pieces of the same rarity fuse into one piece of the next rarity.
        public List<GearItem> MergeAll(Func<GearItem,bool> include = null)
        {
            var made = new List<GearItem>();
            var candidates = include == null ? gear.AsEnumerable() : gear.Where(include);
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var group in candidates.Where(g => g.tier < EquipmentCodex.MaxTier).GroupBy(g => (g.id, g.tier)).Where(x => x.Count() >= 3).ToList())
                {
                    var parts = group.OrderByDescending(IsEquipped).ThenByDescending(g => g.level).Take(3).ToList();
                    bool wasEquipped = parts.Any(IsEquipped);
                    int level = Mathf.Min(parts.Max(g => g.level), EquipmentCodex.LevelCap(group.Key.tier + 1));
                    foreach (var g in parts) { gear.Remove(g); for (int s = 0; s < slots.Length; s++) if (slots[s] == g.uid) slots[s] = 0; }
                    var result = Add(group.Key.id, group.Key.tier + 1, level);
                    if (wasEquipped || InSlot(EquipmentCodex.Slot(result.id)) == null) slots[EquipmentCodex.Slot(result.id)] = result.uid;
                    made.Add(result); changed = true;
                }
            }
            if (made.Count > 0) { FillEmptySlots(include); Save(); }
            return made;
        }
        public int Mergeable => CountMerges(gear);
        public static int CountMerges(IEnumerable<GearItem> items) => items.Where(g => g.tier < EquipmentCodex.MaxTier).GroupBy(g => (g.id, g.tier)).Sum(x => x.Count() / 3);

        public const int BundleKeys=10, BundleDraws=BundleKeys+1;
        public static int SummonCost(int amount) => amount==BundleDraws ? BundleKeys : amount;
        public bool CanOpen(int amount) => (amount==1 || amount==BundleKeys || amount==BundleDraws) && tickets>=SummonCost(amount);
        static bool GuaranteedDraw(int index,bool alreadyRare) => index==BundleKeys-1 && !alreadyRare;
        // A missing pool preserves the mixed chest used by the legacy recruitment entry point.
        public List<GearItem> OpenChest(int amount, bool? accessories=null)
        {
            var result = new List<GearItem>();
            if (!CanOpen(amount)) return result;
            bool rare=false;
            for (int i = 0; i < amount; i++)
            {
                bool guarantee=GuaranteedDraw(i,rare);
                int tier;
                if(accessories.HasValue)tier=EquipmentCodex.RollSummonTier(guarantee);
                else
                {
                    float roll=UnityEngine.Random.value;
                    tier=guarantee ? 2 : roll<.01f ? 3 : roll<.07f ? 2 : roll<.32f ? 1 : 0;
                }
                bool accessory=accessories ?? UnityEngine.Random.value<.1f;
                rare|=tier>=EquipmentCodex.RareTier;
                int id=GuildCollection.DrawItem(accessory,tier);
                result.Add(Add(id, tier, 0));
            }
            tickets -= SummonCost(amount);
            FillEmptySlots(accessories.HasValue ? g=>EquipmentCodex.IsAccessory(g.id)==accessories.Value : null);
            Save();
            return result.Select(g => g.Clone()).ToList();
        }
        public bool Buy(bool key)
        {
            return BuyOffer(key ? 0 : 1);
        }

        public int Best(int route) => bestGates[route];
        public int CompletedGates => bestGates.Sum();
        public int CompletedRegions => Enumerable.Range(0, bestGates.Length).Count(i => bestGates[i] >= RaidCodex.Rounds(i));
        // Older saves can retain a next-region unlock even when historical round counts changed.
        public int AugmentProgress => Mathf.Max(unlocked,Enumerable.Range(0,bestGates.Length)
            .Where(i=>bestGates[i]>=RaidCodex.Rounds(i)).Select(i=>i+1).DefaultIfEmpty(0).Max());
        public void SelectRegion(int index) { region = Mathf.Clamp(index, 0, Mathf.Max(unlocked, region)); Save(); }
        public bool CompleteGate(int room, bool victory)
        {
            int rounds=RaidCodex.Rounds(region);
            victory= victory && room==rounds;
            bool firstClear=victory && AugmentProgress<region+1;
            bestGates[region] = Mathf.Max(bestGates[region], Mathf.Clamp(room, 0, victory ? rounds : rounds-1));
            var reward=RegionalEncounter.Get(region,Mathf.Clamp(room,1,rounds));
            silver+=reward.silver;seals+=reward.stones;tickets+=reward.keys;
            if(victory)
            {
                unlocked=Mathf.Min(RaidCodex.Routes.Length-1,Mathf.Max(unlocked,region+1));
                GrantMilestones(region+1);
            }
            Save();
            return firstClear;
        }
        void GrantMilestones(int chaptersCleared)
        {
            for(int i=0;i<Math.Min(chaptersCleared,EquipmentCodex.AccessorySlots);i++)
            {
                int bit=1<<i;
                if((accessoryMilestones & bit)!=0)continue;
                int id=FirstClearAccessory(i), slot=EquipmentCodex.Slot(id);
                var item=Add(id,0,0);
                if(slots[slot]==0)slots[slot]=item.uid;
                accessoryMilestones|=bit;
            }
        }
        public static int DungeonPayout(int mode,int region)
        {
            region=Mathf.Clamp(region,0,RaidCodex.Routes.Length-1);
            return mode switch { 1=>90+10*region, 2=>6+region/3, _=>0 };
        }
        public static string DungeonLoot(int mode,int region) =>
            mode==Belfry.Mode ? Belfry.Loot(BelfryEntry.Stage,BelfryEntry.Oaths) : (mode==1?"은화 ":"각인석 ")+DungeonPayout(mode,region);
        public void DungeonReward(int mode, int vaultBonus = 0)
        {
            int amount=DungeonPayout(mode,region);
            if(amount==0)return;
            if(mode==1)silver+=amount+vaultBonus; else seals+=amount;
            Save();
        }
        public void Award(int amount) { if (amount <= 0) return; tickets += amount; Save(); }
        // Supplies from a rewarded ad: shop hand-outs and the doubled expedition haul.
        internal void GrantAdBonus(int silverAmount, int sealAmount, int keyAmount)
        {
            silver += Math.Max(0, silverAmount); seals += Math.Max(0, sealAmount); tickets += Math.Max(0, keyAmount);
            Save();
        }

        // ---- Compatibility with the old hero lobby until it is replaced ----
        public int Count => gear.Select(g => g.id).Distinct().Count();
        public bool Owns(int id) => gear.Any(g => g.id == id);
        public int Cost(int id) => EquipmentCodex.StoneCost((EquippedOf(id) ?? Best(gear.Where(g => g.id == id)))?.level ?? 0);
        public bool Train(int id) => Upgrade(EquippedOf(id) ?? Best(gear.Where(g => g.id == id)));
        public bool CanRecruit(int amount) => CanOpen(amount);
        public int[] Recruit(int amount) => OpenChest(amount).Select(g => g.id).ToArray();
        public bool Assign(int id, int slot) => Equip(Best(gear.Where(g => g.id == id)));
        public bool Remove(int id) { var g = EquippedOf(id); return g != null && Unequip(EquipmentCodex.Slot(g.id)); }
    }
}
