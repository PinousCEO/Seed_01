using System;
using UnityEngine;

namespace SevenBells
{
    // Monday starts the preparation period. The same layouts are used for practice and scoring.
    internal readonly struct FestivalRun
    {
        internal static readonly int[] Modes = { 1, WorkshopDungeon.Glasshouse, WorkshopDungeon.Ferry };
        internal readonly int Week, Mode, Stage, Seed;
        internal readonly bool Ranked;
        internal bool Active => Mode!=0;
        internal static int WeekOf(DateTime local) => (int)(local.Date.Ticks/TimeSpan.TicksPerDay/7);
        internal static bool Weekend(DateTime local) => local.DayOfWeek==DayOfWeek.Saturday || local.DayOfWeek==DayOfWeek.Sunday;
        internal FestivalRun(int mode, DateTime local)
        {
            int index=Array.IndexOf(Modes,mode);
            if(index<0)throw new ArgumentOutOfRangeException(nameof(mode));
            Week=WeekOf(local);
            Mode=mode;
            Stage=1+(Week+index*2)%5;
            Seed=unchecked(Week*7919+mode*313);
            Ranked=Weekend(local);
        }
    }

    [Serializable]
    internal sealed class GuildLife
    {
        internal const int CanalGoal=12;
        internal static readonly string[] Landmarks={"연꽃 수로","방앗간 등불","조합 깃발"};
        internal const int StarrySilk=6;
        internal static readonly string[] Trims={"조합 청록","산딸기","별빛 금실","물빛 은실","라벤더","살구꽃","별밤 비단"};
        [SerializeField] int week, canal, trim, unlocked, finishedWeeks;
        [SerializeField] int routeDay,routeBest,previousDay,previousBest;
        [SerializeField] int[] scores;
        internal int Water => canal;
        internal int FinishedWeeks => finishedWeeks;
        internal int Trim => trim;
        internal bool Current(DateTime day) => week==FestivalRun.WeekOf(day);
        static int Day(DateTime when)=>(int)(when.Date.Ticks/TimeSpan.TicksPerDay);
        internal int Yesterday(DateTime when)
        {
            int day=Day(when)-1;
            return day==routeDay?routeBest:day==previousDay?previousBest:0;
        }
        internal void RecordRoom(int region,int room,DateTime when)
        {
            int day=Day(when);
            if(day<routeDay)return;
            if(day>routeDay){
                previousDay=routeDay;previousBest=routeBest;
                routeDay=day;routeBest=0;
            }
            routeBest=Math.Max(routeBest,(region+1)*100+room);
        }
        internal int Score(int mode) => scores[Array.IndexOf(FestivalRun.Modes,mode)];
        internal bool WonAll => scores[0]>0 && scores[1]>0 && scores[2]>0;
        internal bool Owned(int index) => index>=0 && index<Trims.Length && (index==0 || (unlocked & (1<<index))!=0);
        internal void Unlock(int index) => unlocked|=1<<index;
        internal void SetSilk(bool owned)
        {
            if(owned)Unlock(StarrySilk);
            else {
                unlocked&=~(1<<StarrySilk);
                if(trim==StarrySilk)trim=0;
            }
        }

        internal void Sync(DateTime day)
        {
            int current=FestivalRun.WeekOf(day);
            if(week<current){
                week=current;
                canal=0;
                scores=null;
            }
            if(scores==null || scores.Length!=FestivalRun.Modes.Length)scores=new int[FestivalRun.Modes.Length];
            canal=Math.Clamp(canal,0,CanalGoal);
            if(!Owned(trim))trim=0;
        }
        internal bool Contribute(DateTime day)
        {
            Sync(day);
            if(!Current(day) || canal>=CanalGoal)return false;
            if(++canal==CanalGoal){
                Unlock(3);
                finishedWeeks++;
            }
            return true;
        }
        internal bool Record(FestivalRun run,int turns,DateTime day)
        {
            Sync(day);
            if(!run.Active || !run.Ranked || !FestivalRun.Weekend(day) || run.Week!=week || !Current(day) || turns<=0)return false;
            int i=Array.IndexOf(FestivalRun.Modes,run.Mode);
            if(scores[i]>0 && scores[i]<=turns)return false;
            scores[i]=turns;
            if(WonAll)Unlock(4);
            return true;
        }
        internal bool Wear(int index)
        {
            if(!Owned(index))return false;
            trim=index;
            return true;
        }
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] GuildLife village;
        internal GuildLife Village
        {
            get
            {
                village ??=new GuildLife();
                village.Sync(DateTime.Today);
                return village;
            }
        }
        internal int Stamps
        {
            get
            {
                int earned=0;
                for(int mode=1;mode<=DungeonChallenge.Count;mode++)if(DungeonBest(mode)>0)earned++;
                return earned;
            }
        }
        internal void RestoreCollection()
        {
            var life=Village;
            if(Stamps==DungeonChallenge.Count){life.Unlock(1);life.Unlock(2);}
        }
        internal bool WearTrim(int index)
        {
            if(!Village.Wear(index))return false;
            Save();
            return true;
        }
        internal bool RecordFestival(FestivalRun run,int turns)
        {
            if(!Village.Record(run,turns,DateTime.Today))return false;
            Save();
            return true;
        }
        internal void ContributeWater()
        {
            if(Village.Contribute(DateTime.Today))Save();
        }
    }
}
