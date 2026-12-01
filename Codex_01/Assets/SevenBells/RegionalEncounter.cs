using System;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    public sealed class RegionalEncounter
    {
        public string Phase;
        public int[] Lanes;
        public int LeaderKind, TargetHealth, ReserveCount, ReserveKind, Interval;
        public int silver, stones, keys;
        [Serializable] sealed class Region { public RegionalEncounter[] rounds; }
        [Serializable] sealed class Expedition { public Region[] regions; }
        static Expedition expedition;
        static Region[] Regions => (expedition ??= JsonUtility.FromJson<Expedition>(
            Resources.Load<TextAsset>("RegionalEncounters").text)).regions;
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
            if(dungeon==Belfry.Mode)
            {
                bool final=room==BelfryLanes.Length;
                return new RegionalEncounter {
                    Phase=final?"최종 보스":"종합", Lanes=BelfryLanes[room-1], LeaderKind=final?3:-1,
                    TargetHealth=final ? 210+region*42 : Get(region,1).TargetHealth*(85+10*room)/100,
                    ReserveCount=room==1?0:final?1:2, ReserveKind=final?0:(room%2), Interval=2
                };
            }
            bool vault=dungeon==1;
            var lanes=vault?VaultLanes:TrialLanes;
            bool last=room==lanes.Length;
            int baseHp=Get(region,1).TargetHealth;
            return new RegionalEncounter {
                Phase=last?"최종 보스":room==1?"도입":room==lanes.Length-1?"종합":"응용",
                Lanes=lanes[room-1], LeaderKind=last?3:-1,
                TargetHealth=last ? (vault?180:230)+region*(vault?38:46) : baseHp*(80+10*room)/100,
                ReserveCount=room==1?0:last?1:vault?1:2, ReserveKind=last?0:(room%3), Interval=2
            };
        }

        public int EntryRow(int region,int room,int lane,int kind)
        {
            if(kind==LeaderKind)return region<4?4:3;
            if(Phase=="정비")return BellBattle.BackRow;
            int rank=Phase=="도입" ? 5 : Phase=="학습" ? 4 : 2;
            if(region>=5)rank--;
            if(region>=12 && (Phase=="종합" || LeaderKind>=0))rank--;
            // Alternate the vanguard between lanes. The second line gets another turn to approach.
            return Math.Clamp(rank+(lane+room)%2,1,BellBattle.BackRow);
        }
    }
}
