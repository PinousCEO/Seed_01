using System;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    public sealed partial class RegionalEncounter
    {
        public string Phase;
        public int[] Lanes;
        public int LeaderKind, TargetHealth, ReserveCount, ReserveKind, Interval;
        public int silver, stones, keys;
        int[] rows;
        [Serializable] sealed class Region { public RegionalEncounter[] rounds; }
        [Serializable] sealed class Expedition { public Region[] regions; }
        static Expedition expedition;
        static Region[] Regions
        {
            get {
                if(expedition!=null)return expedition.regions;
                var ledger=JsonUtility.FromJson<Expedition>(Resources.Load<TextAsset>("RegionalEncounters").text);
                Compose(ledger.regions);
                expedition=ledger;
                return ledger.regions;
            }
        }
        public static int Count(int region)=>Regions[region].rounds.Length;
        public static RegionalEncounter Get(int region,int room)=>Regions[region].rounds[room-1];

        // -1 is an empty lane. Boss footprints are reserved by the battle on the center lanes.
        static readonly int[][] VaultLanes = {
            new[]{0,-1,-1,0,-1,-1}, new[]{-1,1,0,-1,4,-1}, new[]{4,-1,-1,-1,-1,0}
        };
        static readonly int[][] TrialLanes = {
            new[]{-1,0,-1,1,-1,-1}, new[]{0,-1,2,-1,0,-1}, new[]{-1,1,0,-1,-1,1},
            new[]{0,2,-1,-1,1,0}, new[]{1,-1,-1,-1,-1,2}
        };
        // The Belfry sends its monsters up close, so their shadows fall on the board at once.
        static readonly int[][] BelfryLanes = {
            new[]{-1,0,-1,-1,0,-1}, new[]{0,-1,1,-1,-1,0}, new[]{-1,0,-1,4,-1,1},
            new[]{0,-1,0,2,-1,0}, new[]{0,-1,-1,-1,-1,1}
        };
        public static RegionalEncounter DungeonRound(int dungeon,int region,int room)
        {
            var workshop=WorkshopDungeon.For(dungeon);
            if(workshop!=null)return workshop.Encounter(region,room);
            if(dungeon==Belfry.Mode)
            {
                bool final=room==BelfryLanes.Length;
                return new RegionalEncounter {
                    Phase=final?"최종 보스":"종합", Lanes=BelfryLanes[room-1], LeaderKind=final?3:-1,
                    TargetHealth=final ? 210+region*42 : DungeonChallenge.TroopHealth(region)*(85+10*room)/100,
                    ReserveCount=room==1?0:final?1:2, ReserveKind=final?0:(room%2), Interval=2
                };
            }
            bool vault=dungeon==1;
            var lanes=vault?VaultLanes:TrialLanes;
            bool last=room==lanes.Length;
            int baseHp=DungeonChallenge.TroopHealth(region);
            return new RegionalEncounter {
                Phase=last?"최종 보스":room==1?"도입":room==lanes.Length-1?"종합":"응용",
                Lanes=lanes[room-1], LeaderKind=last?3:-1,
                TargetHealth=last ? (vault?180:230)+region*(vault?38:46) : baseHp*(80+10*room)/100,
                ReserveCount=room==1?0:last?1:vault?1:2, ReserveKind=last?0:(room%3), Interval=2
            };
        }

        // Put the lead defender over the puzzle's working lane. Late lessons pair it
        // with a shooter on the opposite bank; the centre remains free for the boss.
        internal void ArrangeDungeon(int mode,int stage,int room,int lastRoom,int focus)
        {
            bool tower=mode==Belfry.Mode, final=room==lastRoom;
            int band=tower ? (stage<=5?0:stage<=12?1:stage<=21?2:3) : (stage<=2?0:stage<=5?1:stage<=8?2:3);
            int[] lanes=final?new[]{0,1,4,5}:new[]{0,1,2,3,4,5};
            int target=0;
            for(int i=1;i<lanes.Length;i++)
                if(Math.Abs(lanes[i]-focus)<Math.Abs(lanes[target]-focus))target=i;
            int front=Array.FindIndex(lanes,x=>Lanes[x]==0);
            if(front<0)front=Array.FindIndex(lanes,x=>Lanes[x]>=0);
            int[] placed={-1,-1,-1,-1,-1,-1};
            int direction=(room+stage)%2==0?-1:1;
            for(int i=0;i<lanes.Length;i++)
            {
                int index=(target+direction*(i-front)+2*lanes.Length)%lanes.Length;
                placed[lanes[index]]=Lanes[lanes[i]];
            }
            Lanes=placed;
            int lead=lanes[target];
            int rearRow=band==0?5:band==1?4:3;
            rows=new int[Lanes.Length];
            for(int x=0;x<Lanes.Length;x++)rows[x]=Math.Min(BellBattle.BackRow,rearRow+(x+room)%2);
            rows[lead]=tower?2:room==1 && band<2?4:band==3?2:3;
            if(band>=2 && room==lastRoom-1)
            {
                int flank=lead<3?5:0;
                if(Lanes[flank]<0)Lanes[flank]=1;
                rows[flank]=4;
            }
            if(ReserveCount>0)Interval=band<2?3:2;
            int wave=WorkshopDungeon.ExtraReserves(mode,stage,room);
            if(wave>0){
                ReserveCount+=wave;
                ReserveKind=1;
                Interval=stage>=9?2:3;
            }
        }

        public int EntryRow(int region,int room,int lane,int kind)
        {
            return rows[lane];
        }
    }
}
