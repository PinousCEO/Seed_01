using System;
using UnityEngine;

namespace SevenBells
{
    internal static class DungeonChallenge
    {
        internal const int Count = WorkshopDungeon.Ferry, DailySweeps = 2;
        internal static int Limit(int mode) => mode == Belfry.Mode ? Belfry.MaxStage : 10;
        // The player can change campaign location freely. Dungeon strength belongs
        // to the displayed rank, including escorts, breach damage and warning turns.
        static readonly int[] troop={33,46,58,70,85,104,123,144,166,192,221,254,284,311,345,378,410,444,478,510};
        internal static int TroopHealth(int index)=>troop[index];
        static readonly int[] ranks={0,2,4,6,8,10,12,14,16,19};
        internal static int Threat(int mode,int stage)=>mode==Belfry.Mode?(stage-1)*19/29:ranks[stage-1];
        internal static int HealthBonus(int mode,int stage)
        {
            int steps=stage-1;
            if(mode!=Belfry.Mode)return steps*15;
            return 12*Math.Min(steps,9)+6*Math.Clamp(steps-9,0,10)+4*Math.Max(0,steps-19);
        }
        internal static string Name(int mode) => WorkshopDungeon.For(mode)?.Name ?? mode switch {
            1 => "금화금고", 2 => "각인의 시련", Belfry.Mode => "침묵의 종탑", _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        internal static string Task(int mode) => WorkshopDungeon.For(mode)?.Task ?? mode switch {
            1 => "금화를 바닥까지 내리기", 2 => "4·5매치로 각인 새기기", Belfry.Mode => "사슬을 깨고 종 울리기", _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        internal static string StageRule(int mode,int stage) => DungeonCourses.Describe(mode, stage);
    }

    public sealed partial class ExpeditionProfile
    {
        const int DungeonSlots = DungeonChallenge.Count + 1;
        [SerializeField] int[] dungeonClears = new int[DungeonSlots], dungeonSweepYield = new int[DungeonSlots], dungeonSweepsUsed = new int[DungeonSlots];
        [SerializeField] int dungeonSweepDate;

        void RestoreDungeonRecords()
        {
            Array.Resize(ref dungeonClears, DungeonSlots);
            Array.Resize(ref dungeonSweepYield, DungeonSlots);
            Array.Resize(ref dungeonSweepsUsed, DungeonSlots);
        }

        internal int DungeonBest(int mode) => mode == Belfry.Mode ? Belfry.Best : Mathf.Clamp(dungeonClears[mode], 0, DungeonChallenge.Limit(mode));
        // Keep past clears for the journal even when a route is unavailable.
        internal int DungeonOpen(int mode) => HasDungeon(mode) ? Mathf.Min(DungeonBest(mode) + 1, DungeonChallenge.Limit(mode)) : 0;
        internal bool DungeonStageOpen(int mode,int stage) => stage>=1 && stage<=DungeonOpen(mode);
        internal bool CanEnterDungeon(int mode,int stage) => DungeonStageOpen(mode,stage) && (mode!=Belfry.Mode || Belfry.CanEnter);
        static int SweepDate { get { var day = DateTime.Today; return day.Year * 10000 + day.Month * 100 + day.Day; } }
        internal int SweepsLeft(int mode) => !HasDungeon(mode) ? 0 : mode == Belfry.Mode ? Credit(Belfry.Passes,Belfry.FreeLeft) :
            dungeonSweepDate>SweepDate?0:DungeonChallenge.DailySweeps - (dungeonSweepDate == SweepDate ? Mathf.Clamp(dungeonSweepsUsed[mode], 0, DungeonChallenge.DailySweeps) : 0);

        internal int SweepYield(int mode) => dungeonSweepYield[mode];

        internal bool TrySweepDungeon(int mode)
        {
            if (SweepsLeft(mode) <= 0 || DungeonBest(mode) == 0) return false;
            if (mode == Belfry.Mode) return Belfry.Claim(this, Belfry.Best, 0);
            int amount = dungeonSweepYield[mode];
            if (amount <= 0) return false;
            int today = SweepDate;
            if (dungeonSweepDate != today)
            {
                Array.Clear(dungeonSweepsUsed, 0, dungeonSweepsUsed.Length);
                dungeonSweepDate = today;
            }
            dungeonSweepsUsed[mode]++;
            town.Receive(TownSupplies.Dungeon(mode,DungeonBest(mode)));
            if (PaysSilver(mode)) silver = Credit(silver,amount); else seals = Credit(seals,amount);
            Save();
            return true;
        }
    }
}
