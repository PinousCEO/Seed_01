using System.Linq;
using UnityEngine;

namespace SevenBells
{
    public static class EquipmentCodex
    {
        public const int WeaponCount = 150, ArchetypeCount = 50, AccessoryStart = 50, Count = 300, MaxTier = 4;
        public const int WeaponSlots = 5, AccessoryTypes = 5, AccessorySlots = 3, Slots = WeaponSlots + AccessorySlots;
        public const int RareTier = 2, SkillTier = RareTier, SupportTier = 3;

        public static readonly string[] SlotNames = {"화염","얼음","번개","자연","빛","귀걸이","목걸이","팔찌","반지","벨트"};
        // These are item categories, independent of the three places on the jewelry stand.
        static readonly int[] AccessoryIdsBySlot = { 53, 51, 52, 50, 54 };
        public static int AccessoryForSlot(int slot) => AccessoryIdsBySlot[slot - WeaponSlots];
        public static readonly string[] TierNames = {"일반","고급","희귀","영웅","전설"};
        // Weights per thousand, in tier order. Used by both the draw and the published rates.
        static readonly int[] SummonWeights={550,300,120,26,4}, GuaranteedWeights={0,0,900,85,15};
        public static string RatePercent(int tier,bool guaranteed,int outcomes=1) =>
            ((guaranteed?GuaranteedWeights:SummonWeights)[tier]/(10m*outcomes)).ToString("0.####",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static string SummonRates(bool guaranteed)
        {
            var weights=guaranteed ? GuaranteedWeights : SummonWeights;
            return string.Join("   ",Enumerable.Range(0,weights.Length).Where(t=>weights[t]>0)
                .Select(t=>TierNames[t]+" "+RatePercent(t,guaranteed)));
        }
        public static int RollSummonTier(bool guaranteed)
        {
            var weights=guaranteed ? GuaranteedWeights : SummonWeights;
            int roll=Random.Range(0,1000);
            for(int tier=0;tier<weights.Length;tier++)
            {
                roll-=weights[tier];
                if(roll<0)return tier;
            }
            throw new System.InvalidOperationException("Summon weights must total 1000.");
        }
        public static readonly Color32[] TierColors = {
            new Color32(158,166,176,255), new Color32(84,196,104,255), new Color32(64,140,255,255),
            new Color32(168,96,255,255), new Color32(255,178,36,255)};
        public static readonly Color32[] SlotColors = {
            new Color32(255,106,58,255), new Color32(86,196,255,255), new Color32(185,130,248,255),
            new Color32(70,200,110,255), new Color32(255,202,76,255),
            new Color32(237,215,189,255), new Color32(102,165,224,255), new Color32(76,171,159,255),
            new Color32(98,179,126,255), new Color32(200,156,96,255)};

        public static GuildItem Definition(int id) => GuildCollection.Data.items[id];
        public static int Prototype(int id) => Definition(id).prototype;
        public static bool IsAccessory(int id) => id >= 0 && id < Count && Slot(id)>=WeaponSlots;
        public static int Slot(int id) => Definition(id).slot;
        public static string Name(int id) => Definition(id).name;
        public static int Card(int id) => IsAccessory(id) ? BellCodex.Sharpen + Prototype(id) - AccessoryStart : -1;
        public static string SkillName(int id) => IsAccessory(id) ? "장착 능력치" : HeroWeave.All[Prototype(id)].Name;
        public static string SkillRule(int id) => IsAccessory(id) ? "장착하면 기본 공격과 최대 체력이 증가합니다." : HeroWeave.Description(Prototype(id));
        public static string SpellName(int id) => IsAccessory(id) ? "" : RaidCodex.SpellNames[RaidCodex.Starter(Prototype(id))];
        public static string SpellRule(int id) => IsAccessory(id) ? "" : RaidCodex.SpellRule(RaidCodex.Starter(Prototype(id)));
        public static string SupportRule(int id) => IsAccessory(id) ? "" : RaidCodex.SpellPassive(Prototype(id));
        public static int AttackStat(GearItem g) => IsAccessory(g.id) ? Definition(g.id).attack + g.tier/2 + g.level/5 : 0;
        public static int HealthStat(GearItem g) => IsAccessory(g.id) ? Definition(g.id).health + 2*g.tier + g.level : 0;
        public static int SpellPower(GearItem g,bool essence) => IsAccessory(g.id) ? 0 : g.level + (g.level>0?4:0) + 2*System.Math.Max(0,g.tier-RareTier) +
            (Definition(g.id).variant == (essence ? 2 : 1) ? (essence ? 3 : 2) : 0);

        public static int Power(int tier, int level) => tier * 2 + level;

        public static int LevelCap(int tier) => 5 + tier * 5;
        public static int StoneCost(int level) => 1 + level / 2;
        public static int GoldCost(int level) => 20 + level * 15;

        static readonly int[] AccessoryRelicIcons = { 1, 24, 25, 32, 22 };

        internal static Sprite FallbackIcon(int item, Sprite[] spells, Sprite[] relics)
        {
            int icon = Icon(item);
            if (IsAccessory(item))
                return relics[AccessoryRelicIcons[icon - BellCodex.Sharpen]];
            return spells[icon - BellCodex.AttackStart];
        }

        // Equipment art indices retain their original offsets. Each colour owns ten distinct spell icons.
        static int[] icons;
        public static int Icon(int id)
        {
            if (icons == null)
            {
                icons = new int[Count];
                for (int e = 0; e < 5; e++)
                {
                    var taken = new bool[10];
                    var members = Enumerable.Range(0, ArchetypeCount).Where(h => RaidCodex.Element(h) == e).ToArray();
                    var pending = new System.Collections.Generic.List<int>();
                    foreach (int h in members)
                    {
                        int form = RaidCodex.Starter(h) % 10;
                        if (!taken[form]) { taken[form] = true; icons[h] = BellCodex.AttackStart + e * 10 + form; }
                        else pending.Add(h);
                    }
                    foreach (int h in pending)
                    {
                        int form = System.Array.IndexOf(taken, false);
                        taken[form] = true; icons[h] = BellCodex.AttackStart + e * 10 + form;
                    }
                }
                for (int i = 0; i < 5; i++) icons[AccessoryStart + i] = BellCodex.Sharpen + i;
            }
            return icons[Prototype(id)];
        }
    }
}
