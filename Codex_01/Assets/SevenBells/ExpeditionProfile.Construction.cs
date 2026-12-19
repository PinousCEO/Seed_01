using System;

namespace SevenBells
{
    internal sealed partial class TownBook
    {
        // Keep the original eight save slots and their effects in their existing order.
        // The central plaza is a separate plot. A deadline always points to the next rank.
        internal static int Plaza=>Places.Length;
        public int plazaLevel;
        public long[] constructionDue;
        // Store the quoted duration too. Balance changes must not move a running job's
        // deadline or make the art and progress bar jump forward on the next load.
        public int[] constructionSeconds;
        // One bit per finished rank (up to 20). Old saves start with no announcements.
        public int[] pendingCompletions;
        const int Minute=60,Hour=60*Minute,Day=24*Hour;
        static readonly int[] LegacySeconds={15,30,60,180,600,1800,3600,7200};
        internal static long ClockMs=>DateTime.UtcNow.Ticks/TimeSpan.TicksPerMillisecond;

        void NormalizeWorks()
        {
            int quoted=constructionSeconds?.Length??0;
            Array.Resize(ref constructionDue,Plaza+1);
            Array.Resize(ref constructionSeconds,Plaza+1);
            Array.Resize(ref pendingCompletions,Plaza+1);
            plazaLevel=Math.Clamp(plazaLevel,0,MaxPlaza);
            timber=Math.Max(0,timber);masonry=Math.Max(0,masonry);
            starCrystals=Math.Max(0,starCrystals);boosts=Math.Max(0,boosts);
            boostRooms=Math.Clamp(boostRooms,0,RoomsPerBoost-1);
            if(plazaLevel==0 && Warehouse>0)plazaLevel=1;
            for(int i=0;i<constructionDue.Length;i++)
            {
                int rank=Level(i);
                pendingCompletions[i]&=(1<<rank)-1;
                if(constructionDue[i]<=0 || rank>=Limit(i) || (plazaLevel==0 && i!=Plaza))
                {
                    constructionDue[i]=0;
                    constructionSeconds[i]=0;
                }
                else if(i>=quoted && rank<LegacySeconds.Length)
                    constructionSeconds[i]=i==Plaza && rank==0?10:LegacySeconds[rank];
                else if(constructionSeconds[i]<=0)
                    constructionSeconds[i]=Seconds(i);
            }
        }
        internal int TakeCompletion(int id)
        {
            int pending=pendingCompletions[id];
            if(pending==0)return 0;
            pendingCompletions[id]=pending & (pending-1);
            int rank=1;
            while((pending&1)==0){pending>>=1;rank++;}
            return rank;
        }

        internal int Level(int id)=>id==Plaza?plazaLevel:facilities[id];
        internal bool Working(int id)=>constructionDue[id]>0;
        internal int Seconds(int id)
        {
            int level=Level(id);
            if(level>=Limit(id))return 0;
            if(Working(id) && constructionSeconds[id]>0)return constructionSeconds[id];
            return Plan(id).Seconds;
        }
        internal int TimeLeft(int id,long now)
        {
            long remaining=Math.Clamp(constructionDue[id]-now,0L,Seconds(id)*1000L);
            return (int)((remaining+999)/1000);
        }
        internal float Fraction(int id,long now)
        {
            long duration=1000L*Seconds(id);
            return duration<=0 || !Working(id)?1f:1f-Math.Clamp(constructionDue[id]-now,0L,duration)/(float)duration;
        }
        // The price button and the active site use the same clock at the moment work starts.
        internal static string Timer(int seconds)
        {
            if(seconds<=0)return "00:00";
            if(seconds>=Day)return $"{seconds/Day}일 {seconds/Hour%24:00}:{seconds/Minute%60:00}";
            if(seconds>=Hour)return $"{seconds/Hour:00}:{seconds/Minute%60:00}:{seconds%60:00}";
            return $"{seconds/Minute:00}:{seconds%60:00}";
        }
    }

    public sealed partial class ExpeditionProfile
    {
        internal bool Improve(int id)
        {
            if(!HasAccess(JourneyFeature.Construction) || !town.Schedule(id,AugmentProgress,TownBook.ClockMs,ref silver))return false;
            Save();
            return true;
        }

        internal bool Accelerate(int id,long expected,int count)
        {
            long now=TownBook.ClockMs;
            if(!HasAccess(JourneyFeature.Construction) || !town.Shorten(id,expected,now,count))return false;
            ResolveConstruction(now);
            Save();
            return true;
        }

        // Resume from wall time, including an offline finish. Resolve only once per deadline.
        // Mill production switches rate at the actual finish minute, never at login time.
        internal bool ResolveConstruction(long now)
        {
            bool changed=false;
            for(int id=0;id<town.constructionDue.Length;id++)
            {
                long due=town.constructionDue[id];
                if(due<=0 || due>now)continue;
                town.constructionDue[id]=0;
                town.constructionSeconds[id]=0;
                changed=true;
                if(town.Level(id)>=TownBook.Limit(id))continue;
                if(id==0)
                {
                    long minute=due/60000;
                    int oldIncome=town.MillIncome(minute-town.millMinute);
                    silver=Credit(silver,oldIncome);
                    town.millMinute=Math.Max(minute,town.millMinute);
                }
                if(id==TownBook.Plaza)town.plazaLevel++;
                else town.facilities[id]++;
                town.pendingCompletions[id]|=1<<(town.Level(id)-1);
            }
            return changed;
        }
        internal int AnnounceCompletion(int id)
        {
            int rank=town.TakeCompletion(id);
            if(rank!=0)Save();
            return rank;
        }
        internal bool FinishConstruction(long now)
        {
            if(!ResolveConstruction(now))return false;
            Save();
            return true;
        }
    }
}
