using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    // A checkpoint is written in the same profile update as its cleared-room reward.
    // A suspended run uses the original equipment snapshot even after a town merge.
    [Serializable]
    internal sealed class Camp
    {
        public int region,room,hp,kills,level,xp,elapsed,peak,powers,rerolls,exiles,forge,elites,blocks,seed;
        public int gold,stones,keys,choice,boosts;
        public int dropGold,dropStones,looted;
        public int[] dropItems;
        public bool revived;
        public int[] board,owners,cards,counts,sources,excluded,fractions;
        public int[] previousDraft;
        public BellBattle.DamageTotal[] damageByKind;
        public string kit;
        internal bool Fork=>room>=3 && room%4==3;
        // The elite road pays in attack for later rooms, so the stop right before the guardian offers the waystation alone.
        internal bool Crossroads=>Fork && room+1<RaidCodex.Rounds(region);
        internal int Market=>(room/4)%4;
        internal bool CanRetry(BellBattle battle) =>
            battle.Dungeon==0 && battle.TripMode==Trip.Ordinary && !battle.victory && battle.hp<=0
            && region==battle.Region && room+1==battle.room;
        internal string Site=>new[]{"행상인","제단","보물 상자","야전 대장간"}[Market];
        internal string Offer=>new[]{"보급 교환 · 다시 뽑기 +1","성문 수리 · 최대 체력 25% 회복","두꺼운 문장 · 다음 방 보호막 30%","담금질 · 이번 원정 공격력 +6%"}[Market];
        internal bool Valid=>region>=0 && region<RaidCodex.Routes.Length && room>=1 && room<RaidCodex.Rounds(region)
            && hp>0 && !string.IsNullOrEmpty(kit) && board?.Length==RuneBoard.Count && owners?.Length==board.Length
            && counts?.Length==50 && sources?.Length==6 && excluded!=null && cards!=null
            && cards.All(id=>id>=0 && id<BellCodex.Augments.Length) && ValidRunes();

        bool ValidRunes()
        {
            // Unpack indexes the colour and power tables. Older essences can use -1 for the party leader.
            for(int i=0;i<board.Length;i++){
                int bits=board[i];
                if(bits<0 || (bits&7)>=BellCodex.Colors.Length || (bits>>7)>(int)RunePower.Resonance)return false;
                if((bits&32)!=0 && (owners[i]<-1 || owners[i]>=HeroWeave.All.Length))return false;
            }
            return true;
        }
    }

    public sealed partial class BellBattle
    {
        internal Camp Pack(string kit,SupplyAmounts haul,bool revived)
        {
            return new Camp{kit=kit,region=Region,room=room,hp=hp,kills=kills,level=Level,xp=Experience,elapsed=ExpeditionTurn,
                peak=PeakChain,powers=PowerCount,rerolls=Rerolls,exiles=Exiles,forge=Forge,elites=EliteWins,blocks=Deflections,
                board=board.runes.Select(r=>r.color+(r.star?8:0)+(r.engraved?16:0)+(r.essence?32:0)+(r.thread?64:0)+128*(int)r.power).ToArray(),
                owners=board.runes.Select(r=>r.owner).ToArray(),cards=cards.OrderBy(i=>i).ToArray(),
                damageByKind=damageBySpecies.Skip(Region*5).Take(5).ToArray(),
                previousDraft=previousDraft.ToArray(),
                fractions=fraction.ToArray(),counts=weaveCounts.ToArray(),sources=Sources.ToArray(),excluded=Banned.ToArray(),seed=random.Next(),revived=revived,
                gold=haul.Gold,stones=haul.Stones,keys=haul.Keys};
        }
        internal void Unpack(Camp c)
        {
            if(!c.Valid || c.region!=Region || Dungeon!=0)throw new InvalidOperationException("Incompatible expedition");
            room=c.room;hp=c.hp;kills=c.kills;Level=c.level;Experience=c.xp;
            expeditionTurn=lastPetTurn=c.elapsed;
            PeakChain=c.peak;PowerCount=c.powers;Rerolls=c.rerolls;Exiles=c.exiles;Forge=c.forge;EliteWins=c.elites;Deflections=c.blocks;
            for(int i=0;i<c.board.Length;i++){
                int bits=c.board[i];
                board.runes[i]=new Rune(bits&7){star=(bits&8)!=0,engraved=(bits&16)!=0,essence=(bits&32)!=0,
                    thread=(bits&64)!=0,power=(RunePower)(bits>>7),owner=c.owners[i]};
            }
            cards.Clear();cards.UnionWith(c.cards);
            previousDraft=c.previousDraft?.Take(3).ToArray() ?? Array.Empty<int>();
            Banned.Clear();Banned.UnionWith(c.excluded.Where(id=>id>=0));Array.Copy(c.counts,weaveCounts,c.counts.Length);
            if(c.fractions?.Length==5)Array.Copy(c.fractions,fraction,5);
            // Older camps only kept totals by damage source. New camps also keep the five local species.
            if(c.damageByKind?.Length==5)Array.Copy(c.damageByKind,0,damageBySpecies,Region*5,5);
            Array.Copy(c.sources,Sources,c.sources.Length);sightings.Clear();
        }
        internal void LeaveCamp(Camp c)
        {
            random=board.random=new System.Random(c.seed);
            Elite=c.Crossroads && c.choice==2;
            NextRoom();
            if(!c.Fork)return;
            if(Elite){
                foreach(var f in foes){f.maxHp=f.hp=Percent(f.hp,135);f.armor+=2;}
                message="정예 전투 · 이기면 공격력 +10%";
                return;
            }
            switch(c.Market){
                case 0:Rerolls++;break;
                case 1:hp=Math.Min(HealthLimit,hp+ScaleHealth(25));break;
                case 2:shield=ScaleHealth(30);break;
                case 3:Forge+=6;break;
            }
            message=c.Offer;
        }
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] string savedTrail;
        [NonSerialized] internal Camp Trail;
        internal void ReadTrail()
        {
            Trail=null;
            if(string.IsNullOrEmpty(savedTrail))return;
            try{
                var saved=JsonUtility.FromJson<Camp>(savedTrail);
                if(saved==null || !saved.Valid || saved.region>unlocked)return;
                // Check the embedded loadout without recursively restoring another checkpoint.
                var snapshot=JsonUtility.FromJson<ExpeditionProfile>(saved.kit);
                if(snapshot!=null && snapshot.region==saved.region && string.IsNullOrEmpty(snapshot.savedTrail))
                    Trail=saved;
            }catch(ArgumentException){Trail=null;}
        }
        internal bool CampGearChanged()
        {
            if(Trail==null)return false;
            var old=FromJson(Trail.kit);
            for(int i=0;i<EquipmentCodex.Slots;i++){
                var a=InSlot(i);var b=old.InSlot(i);
                if(a?.uid!=b?.uid || a?.id!=b?.id || a?.tier!=b?.tier || a?.level!=b?.level)return true;
            }
            return false;
        }
        internal string TrailKit()
        {
            var save=savedTrail;
            try{savedTrail="";return JsonUtility.ToJson(this);}
            finally{savedTrail=save;}
        }
        internal void WriteTrail(Camp camp,bool save=true)
        {
            Trail=camp;savedTrail=camp==null?"":JsonUtility.ToJson(camp);
            if(save)Save();
        }
        // The daily route borrows an unlocked puzzle, but sets its own stage and rewards.
        internal JourneyFeature? TripGate(Trip trip) => trip switch {
            Trip.Tower=>JourneyFeature.Tower,
            Trip.Cache=>JourneyGuide.Dungeon(BellBattle.TreasureRoute(Town.day).mode),
            _=>null
        };
        internal bool CanEnterTrip(Trip trip) => TripGate(trip) is not JourneyFeature gate || HasAccess(gate);
        internal void FinishTrip(BellBattle battle,int period)
        {
            if(!CanEnterTrip(battle.TripMode))return;
            var t=Town;
            if(!t.Current)return;
            if(battle.TripMode==Trip.Guardian && period==t.week){
                t.raidBest=Math.Max(t.raidBest,battle.Points);
                if(battle.victory)t.weeklyRaid++;
                int bracket=Math.Min(5,t.raidBest/200);
                if(bracket>t.raidPaid){
                    seals=Credit(seals,2*(bracket-t.raidPaid));
                    t.seasonXP+=2*(bracket-t.raidPaid);t.raidPaid=bracket;
                }
            }
            else if(battle.victory && battle.TripMode==Trip.Tower && t.tower<BellBattle.Summit && battle.Floor==t.tower+1){
                t.tower++;silver=Credit(silver,25+Math.Min(75,t.tower));t.seasonXP+=3;
                if(t.tower%5==0)tickets=Credit(tickets,1);
            }
            else if(battle.victory && battle.TripMode==Trip.Cache && period==t.day && t.treasure==0){
                t.treasure=1;tickets=Credit(tickets,1);t.seasonXP+=3;
            }
            Save();
        }
    }
}
