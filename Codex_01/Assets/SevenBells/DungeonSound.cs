namespace SevenBells
{
    // One accent per resolution, regardless of how many cells or overlapping matches hit.
    internal readonly struct DungeonSound
    {
        readonly int progress, layers, tolls;
        readonly bool needsInk;

        internal DungeonSound(BellBattle battle)
        {
            progress = battle.Dungeon == 2 ? battle.TrialMarks : battle.InBelfry ? battle.SealsBroken :
                battle.Workshop?.Done ?? 0;
            layers = CountLayers(battle.Workshop);
            needsInk = battle.NeedsInk;
            tolls = battle.Tolls;
        }

        static int CountLayers(WorkshopBoard workshop)
        {
            int total = 0;
            if (workshop == null) return 0;
            if (workshop.Route.Mode == WorkshopDungeon.Glasshouse)
                foreach (int depth in workshop.Frost) total += depth;
            if (workshop.Route.Mode == WorkshopDungeon.Garden)
                foreach (bool wet in workshop.Water) if (wet) total++;
            return total;
        }

        internal string Change(BellBattle battle)
        {
            // Coins have a separate collection animation after the pieces land.
            if (battle.Dungeon == 2)
                return battle.TrialMarks > progress || (needsInk && !battle.NeedsInk) ? "Guild/engrave" : null;
            if (battle.InBelfry)
                return battle.SealsBroken > progress && battle.Tolls == tolls ? "Guild/chain" : null;
            var workshop = battle.Workshop;
            if (workshop == null) return null;
            bool gained = workshop.Done > progress;
            switch (workshop.Route.Mode)
            {
                case WorkshopDungeon.Lockyard:
                    return workshop.Chipped.Count > 0 ? "Guild/stone" : null;
                case WorkshopDungeon.Glasshouse:
                    return gained ? "Guild/bloom" : CountLayers(workshop) < layers ? "Guild/thaw" : null;
                case WorkshopDungeon.Lampworks:
                    return gained || workshop.LargeMerge ? "Guild/lamp" : null;
                case WorkshopDungeon.Garden:
                    return gained ? "Guild/bloom" : CountLayers(workshop) > layers ? "Guild/water" : null;
                case WorkshopDungeon.Ferry:
                    return gained ? "Guild/wind" : null;
                default:
                    return null;
            }
        }

        internal void Play(BellBattle battle)
        {
            string key = Change(battle);
            if (key != null) GameSfx.Play(key, .59f, battle.Workshop?.LargeMerge == true ? 1.18f : 1, priority:105);
        }
    }
}
