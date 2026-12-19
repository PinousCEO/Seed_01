using System;
using System.Threading.Tasks;

namespace SevenBells
{
    // What a pet, an equipment passive or a status did, for the battlefield to draw.
    // Gate cues take no cells. Arc takes two cells: source and destination.
    public enum BattleCue
    {
        Heal, Ward, Buff,
        Shot, Dart, Slash, Sweep, Meteor, ExtraHit, Arc, Drain,
        Slow, Poison, Burn, Mark, Peel, Push, Silence,
        Trap, TrapSprung, FireFloor, Mirror, MirrorBurst,
        Toll,
        // Weapon spells. Spread takes the tile the fire leaves, then the tiles it reaches. Storm takes the tiles struck.
        Freeze, Seed, Bloom, Spread, Storm,
        // The broken bottle, then the three tiles where its embers land.
        EmberScatter
    }

    public sealed partial class BellBattle
    {
        static readonly int[] NoCells = Array.Empty<int>();
        // Positive looks are companion id + 1. Zero is the ordinary effect.
        internal const int BottleLook=-1;
        Task FireCue(BattleCue cue,bool bottle,params int[] cells) =>
            PresentCue==null ? Task.CompletedTask : PresentCue(cue,bottle?BottleLook:cueLook,cells);

        internal Func<BattleCue,int,int[],Task> PresentCue;
        int cueLook;

        // Awaited by strikes so the hit lands with the drawing. Status cues are simply started.
        Task Cue(BattleCue cue, params int[] cells) =>
            PresentCue == null ? Task.CompletedTask : PresentCue(cue, cueLook, cells ?? NoCells);
    }
}
