namespace SevenBells
{
    public static class ExpeditionEntry
    {
        public static int Mode;
        internal static Trip Special;
        internal static bool Continue,ReplaceCamp,ReturnTrips;
        static int stage = 1;
        internal static int ReturnDungeon;
        internal static bool ReturnFestival;
        internal static bool ReturnGear;
        internal static int UpgradeItem;
        internal static FestivalRun Festival { get; private set; }

        internal static void PrepareFestival(FestivalRun run)
        {
            Prepare(run.Mode,run.Stage);
            Festival=run;
        }

        internal static void Prepare(int mode,int selectedStage,int oaths=0)
        {
            Mode=mode;stage=selectedStage;Festival=default;Special=Trip.Ordinary;Continue=ReplaceCamp=false;
            if(mode==Belfry.Mode){BelfryEntry.Stage=selectedStage;BelfryEntry.Oaths=oaths;}
        }
        internal static ExpeditionProfile Snapshot(ExpeditionProfile profile)
        {
            if(Festival.Active || Special==Trip.Guardian)return ExpeditionProfile.FromJson("");
            return Continue && profile.Trail!=null?ExpeditionProfile.FromJson(profile.Trail.kit):null;
        }

        internal static int RegionFor(ExpeditionProfile profile,ExpeditionProfile kit,Trip trip) =>
            trip==Trip.Guardian?profile.Town.week%RaidCodex.Routes.Length:
            trip==Trip.Tower?(profile.Town.NextFloor-1)/5:kit.Region;

        // Check the live save after loading. Festival runs use their own fixed stage
        // and cannot earn a normal dungeon clear or payout.
        internal static bool CanStart(ExpeditionProfile profile,int mode,int selectedStage,Trip trip,FestivalRun festival)
        {
            if(festival.Active)return trip==Trip.Ordinary && mode==festival.Mode && selectedStage==festival.Stage;
            if(trip!=Trip.Ordinary)return mode==0 && profile.CanEnterTrip(trip);
            return mode==0 || profile.CanEnterDungeon(mode,selectedStage);
        }

        internal static int Consume(out int selectedStage)
        {
            int mode=Mode;
            selectedStage=mode==Belfry.Mode?BelfryEntry.Stage:stage;
            Mode=0;stage=1;Festival=default;Special=Trip.Ordinary;Continue=ReplaceCamp=false;
            return mode;
        }
        public static int Consume()=>Consume(out _);
    }
}
