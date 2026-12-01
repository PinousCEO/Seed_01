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
        Toll
    }

    public sealed partial class BellBattle
    {
        static readonly int[] NoCells = Array.Empty<int>();
        // look: 0 for the plain picture, or companion id + 1 for that companion's own.
        internal Func<BattleCue,int,int[],Task> PresentCue;
        int cueLook;

        // Awaited by strikes so the hit lands with the drawing. Status cues are simply started.
        Task Cue(BattleCue cue, params int[] cells) =>
            PresentCue == null ? Task.CompletedTask : PresentCue(cue, cueLook, cells ?? NoCells);
    }
}
