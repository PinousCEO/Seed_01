using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace SevenBells
{
    // The Silent Belfry: the dungeon whose monsters cast shadows onto the puzzle board.
    //
    // Shadow seals: each lane of the battlefield stands over one board column. The nearer a
    // monster is to the gate, the further its shadow reaches down that column, and sealed
    // runes cannot be picked up. Killing or pushing back the monster lifts the shadow.
    // A seal breaks when a neighbouring swap drags the sealed rune into a match, and breaking
    // it strikes the monster that cast it.
    //
    // Oaths: before entering, the player may swear up to four handicaps. Each raises the reward.
    // Stages: clearing a stage opens the next, with sturdier monsters and a better reward.
    public static class BelfryEntry
    {
        public static int Stage = 1, Oaths;
    }

    internal static class Belfry
    {
        internal const int Mode = 3, Rounds = 5, MaxStage = 30;
        // Entries that pay a reward each day, before any earned from rewarded ads.
        internal const int FreeEntries = 2;
        internal const int StageHealthPercent = 15, HeavyBellPercent = 35, CrackedGatePercent = 70;
        internal const int OathBonusPercent = 25, BreakPercent = 35;
        // Each broken seal lights a bell. When all seven are lit they toll: every monster is struck and thrown back a row.
        internal const int BellCount = 7, TollPercent = 80;
        // The Belfry is fought in the observatory tower, whose field and puzzle bed share one cold night palette,
        // whatever region the expedition is in. The golden clockwork tower belongs to the Silver Vault.
        internal static int SceneryRegion = 19;
        internal const int VaultScenery = 6;
        internal static bool Moonlit = false;
        internal static readonly string[] OathNames = { "무거운 종", "서두르는 발", "긴 그림자", "금 간 성문" };
        internal static readonly string[] OathRules = {
            "몬스터 체력 +" + HeavyBellPercent + "%", "몬스터가 한 칸 앞에서 등장",
            "봉인이 한 칸 더 깊어짐", "성문 체력 " + CrackedGatePercent + "%로 시작" };

        const string BestKey = "SevenBells.Belfry.Best", DayKey = "SevenBells.Belfry.Day",
            UsedKey = "SevenBells.Belfry.Used", PassKey = "SevenBells.Belfry.Passes";

        internal static int OathCount(int oaths) { int n = 0; for (int i = 0; i < OathNames.Length; i++) n += oaths >> i & 1; return n; }
        // Highest stage cleared. The next one is open.
        internal static int Best => Mathf.Clamp(PlayerPrefs.GetInt(BestKey, 0), 0, MaxStage);
        internal static int Open => Mathf.Min(MaxStage, Best + 1);

        static int Today => DateTime.Now.Year * 10000 + DateTime.Now.Month * 100 + DateTime.Now.Day;
        internal static int FreeLeft =>
            PlayerPrefs.GetInt(DayKey, 0) == Today ? Mathf.Max(0, FreeEntries - PlayerPrefs.GetInt(UsedKey, 0)) : FreeEntries;
        // Entries earned from rewarded ads. They are kept until a run is won.
        internal static int Passes => Mathf.Max(0, PlayerPrefs.GetInt(PassKey, 0));
        internal static bool CanEnter => FreeLeft > 0 || Passes > 0;
        internal static void AddPass() { PlayerPrefs.SetInt(PassKey, Passes + 1); PlayerPrefs.Save(); }

        internal static int Keys(int stage) => stage >= 6 ? 3 : stage >= 3 ? 2 : 1;
        internal static int Silver(int stage, int oaths) => (60 + 15 * stage) * (100 + OathBonusPercent * OathCount(oaths)) / 100;
        internal static string Loot(int stage, int oaths) => "열쇠 " + Keys(stage) + "  ·  은화 " + Silver(stage, oaths);

        // Pays the reward for a cleared stage. An entry is only spent by a victory.
        internal static bool Claim(ExpeditionProfile profile, int stage, int oaths)
        {
            if (FreeLeft > 0)
            {
                int used = PlayerPrefs.GetInt(DayKey, 0) == Today ? PlayerPrefs.GetInt(UsedKey, 0) : 0;
                PlayerPrefs.SetInt(DayKey, Today); PlayerPrefs.SetInt(UsedKey, used + 1);
            }
            else if (Passes > 0) PlayerPrefs.SetInt(PassKey, Passes - 1);
            else return false;
            PlayerPrefs.SetInt(BestKey, Mathf.Max(Best, stage));
            PlayerPrefs.Save();
            profile.GrantAdBonus(Silver(stage, oaths), 0, Keys(stage));
            return true;
        }
    }

    public sealed partial class BellBattle
    {
        // Read once from the entry choice. Only the Belfry looks at them.
        readonly int belfryStage = Mathf.Clamp(BelfryEntry.Stage, 1, Belfry.MaxStage), belfryOaths = BelfryEntry.Oaths;
        public bool InBelfry => Dungeon == Belfry.Mode;
        public int BelfryStage => belfryStage;
        public int BelfryOaths => belfryOaths;
        public int SealsBroken { get; private set; }
        public int Bells { get; private set; }
        public int Tolls { get; private set; }
        // Which region's scenery the battlefield wears.
        public int Scenery => InBelfry ? Belfry.SceneryRegion : Dungeon == 1 ? Belfry.VaultScenery : Region;
        public bool Night => InBelfry && Belfry.Moonlit;
        // The Belfry's boss uses the technique of the monsters that live there.
        public int BossRegion => InBelfry ? Scenery : Region;
        // Gate damage follows the expedition's region, not the borrowed monsters' home.
        int BreachOf(Foe foe) => RaidCodex.Breach(Region * 5 + foe.kind);
        bool Oath(int index) => InBelfry && (belfryOaths >> index & 1) != 0;
        int BelfryHealthPercent => (100 + Belfry.StageHealthPercent * (belfryStage - 1)) * (Oath(0) ? 100 + Belfry.HeavyBellPercent : 100) / 100;

        // How many runes, counted from the top of the column, lie in a monster's shadow.
        public int SealDepth(int column)
        {
            if (!InBelfry) return 0;
            int lane = LaneForRune(column), nearest = int.MaxValue;
            foreach (var foe in foes)
                if (foe.hp > 0 && foe.LaneGap(lane) == 0 && foe.y < nearest) nearest = foe.y;
            int depth = nearest > 2 ? 0 : 3 - nearest;
            if (depth > 0 && Oath(2)) depth++;
            return Math.Min(depth, RuneBoard.Height - 1);
        }
        async Task TollBells()
        {
            Bells -= Belfry.BellCount; Tolls++;
            message = "일곱 종이 울립니다";
            await Cue(BattleCue.Toll);
            foreach (var foe in foes.OrderByDescending(f => f.y).ToArray())
            {
                if (foe.hp <= 0) continue;
                await Damage(foe, ScaleAttack(Belfry.TollPercent), -1);
                if (foe.hp > 0 && foe.kind < 3) await Push(foe);
            }
        }
        readonly HashSet<int> openedSeals = new();
        public bool RuneSealed(int cell) =>
            InBelfry && !openedSeals.Contains(cell) && cell / RuneBoard.Width >= RuneBoard.Height - SealDepth(cell % RuneBoard.Width);

        // Capture the shadow before the volley can kill or displace its caster.
        internal void LocateSealHits(List<RuneMatch> matches)
        {
            if (!InBelfry) return;
            var hit = new HashSet<int>();
            foreach (var match in matches)
            {
                match.sealHits = new();
                for (int cell = 0; cell < RuneBoard.Count; cell++)
                {
                    if (!RuneSealed(cell) || hit.Contains(cell) ||
                        !match.cells.Any(other => RuneBoard.Adjacent(cell, other))) continue;
                    var caster = foes.Where(f => f.hp > 0 && f.LaneGap(LaneForRune(cell)) == 0)
                        .OrderBy(f => f.y).First();
                    match.sealHits.Add((cell, caster));
                    hit.Add(cell);
                }
            }
        }

        async Task BreakSeals(List<RuneMatch> matches)
        {
            if (matches.Any(m => m.sealHits == null)) LocateSealHits(matches);
            foreach (var match in matches)
            foreach (var group in match.sealHits.GroupBy(hit => hit.caster))
            {
                int broken = group.Count(hit => openedSeals.Add(hit.cell));
                if (broken == 0) continue;
                SealsBroken += broken;
                if (group.Key.hp > 0 && foes.Contains(group.Key))
                {
                    await Cue(BattleCue.ExtraHit, group.Key.Cell);
                    await Damage(group.Key, ScaleAttack(Belfry.BreakPercent * broken), match.color);
                }
                Bells += broken;
                while (Bells >= Belfry.BellCount) await TollBells();
            }
        }
    }
}
