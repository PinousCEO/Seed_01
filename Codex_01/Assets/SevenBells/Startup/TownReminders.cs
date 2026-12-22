using System;
using System.Collections.Generic;

namespace SevenBells
{
    public sealed partial class ExpeditionProfile
    {
        // Town rotates the calendar. Planning alerts while pausing must leave the save untouched.
        internal TownBook TownForReminders => town;
    }

    internal static class TownReminders
    {
        [Serializable]
        internal struct Reminder
        {
            public int id;
            public long unixMs, expiresUnixMs;
            public string title, body;
        }

        const int MillFull=20, MillFullBeforeUpgrade=21, ParcelReady=22;
        const long MinuteMs=60000;
        static readonly long EpochMs=DateTimeOffset.FromUnixTimeMilliseconds(0).Ticks/TimeSpan.TicksPerMillisecond;
        static readonly string[] EnglishPlaces={
            "Watermill","Forge","Pet Garden","Rune Lab","Delivery Dock","Trading Post","Gate","Lookout","Plaza"
        };

        // Construction uses UTC milliseconds since year 1. Harvest and delivery use whole UTC minutes.
        internal static Reminder[] Plan(ExpeditionProfile profile,long now,bool english)
        {
            var town=profile?.TownForReminders;
            if(town?.constructionDue==null)return Array.Empty<Reminder>();
            var reminders=new List<Reminder>();
            void Add(int id,long at,string title,string body,long expires=0)
            {
                if(at<=now)return;
                reminders.Add(new Reminder{id=id,unixMs=at-EpochMs,title=title,body=body,
                    expiresUnixMs=expires>0?expires-EpochMs:0});
            }

            for(int plot=0;plot<=TownBook.Plaza;plot++)
            {
                long due=town.constructionDue[plot];
                if(due<=now || town.Level(plot)>=TownBook.Limit(plot))continue;
                string name=english?EnglishPlaces[plot]:plot==TownBook.Plaza?"광장":TownBook.Places[plot];
                int rank=town.Level(plot)+1;
                string title=english
                    ? rank==1?$"{name} complete!":$"{name} reached level {rank}!"
                    : rank==1?$"{name} 완공!":$"{name} Lv.{rank} 증축 완료!";
                Add(plot+1,due,title,english?"The cats finished the work. Visit the plaza!":"고양이들이 공사를 마쳤어요. 광장에 들러 보세요!");
            }

            void Mill(int id,long at,int rank,long expires=0)
            {
                int gold=TownBook.MillStorageMinutes*rank/TownBook.MillMinutes;
                Add(id,at,english?"Watermill full":"물레방앗간 창고가 가득 찼어요",
                    english?$"Collect {gold} gold at the watermill.":$"물레방앗간에서 금화 {gold}개를 수확하세요.",expires);
            }

            int level=town.Level(0);
            long finish=town.constructionDue[0];
            bool upgrading=finish>0 && level<TownBook.Limit(0);
            long full=(town.millMinute+TownBook.MillStorageMinutes)*MinuteMs;
            if(level>0 && (!upgrading || full<finish))
                Mill(upgrading?MillFullBeforeUpgrade:MillFull,full,level,upgrading?finish:0);
            // ResolveConstruction credits the old rate and resets storage at the finish minute.
            if(upgrading)
            {
                long restart=Math.Max(town.millMinute,finish/MinuteMs);
                Mill(MillFull,(restart+TownBook.MillStorageMinutes)*MinuteMs,level+1);
            }
            if(town.dispatchDue>0 && town.facilities[4]>0)
                Add(ParcelReady,town.dispatchDue*MinuteMs,english?"Delivery complete":"배달이 도착했어요",
                    english?"Collect your engraving stones at the dock.":"배달 부두에서 각인석을 받으세요.");

            reminders.Sort((a,b)=>a.unixMs!=b.unixMs?a.unixMs.CompareTo(b.unixMs):a.id.CompareTo(b.id));
            return reminders.ToArray();
        }
    }
}
