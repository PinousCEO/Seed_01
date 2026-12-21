using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    [Serializable]
    internal sealed partial class TownBook
    {
        public int[] facilities, petRanks, formation, research, outfit, history, bestTurns, purchases;
        public int day, week, season, weeklyClears, weeklyChain, weeklyMask, seasonXP, seasonMask, medals;
        public int wishes, draws, chosen, dispatch, tower, raidBest, raidPaid, treasure, vault;
        public long millMinute, dispatchDue;
        public int guest, visitorDay;
        public string[] records;
        public int weeklyRaid, giftSerial, giftWeek, guestDay;
        internal static readonly string[] Places={"물레방앗간","대장간","펫 정원","룬 연구소","배달 부두","교역소","성문","전망대"};
        internal static int PercentBonus(int level)=>Math.Min(3,level)*4+Math.Max(0,level-3)*2;
        internal static int StudyPrice(int rank)=>(rank+1)*4;
        internal static readonly string[] Sets={"해오름","물결","별자리","숲길","등대"};
        internal static long Now=>DateTime.UtcNow.Ticks/TimeSpan.TicksPerMinute;
        internal const int MillMinutes=10, MillStorageMinutes=12*60;
        internal int MillIncome(long elapsedMinutes)=>(int)(Math.Clamp(elapsedMinutes,0,MillStorageMinutes)*facilities[0]/MillMinutes);
        internal int MillGold=>MillIncome(Now-millMinute);
        internal int Warehouse=>facilities.Sum();
        internal int NextFloor=>Math.Clamp(tower+1,1,BellBattle.Summit);
        internal bool Ready=>dispatchDue>0 && dispatchDue<=Now;
        internal int Remaining=>(int)Math.Clamp(dispatchDue-Now,0,1440);
        internal int TradeCost=>(90+day%3*20)*(100-5*facilities[5])/100;
        internal int TradeSeals=>4+day%3;
        internal bool Current=>day==(int)(DateTime.Today.Ticks/TimeSpan.TicksPerDay);
        internal int Rank(int pet)=>petRanks[pet];
        internal int WeekProgress(int i)=>i==0?weeklyClears:i==1?weeklyChain:weeklyRaid;
        internal static readonly int[] WeekTargets={24,12,1};
        internal static readonly int[] MedalTargets={3,5,10,20,35,50,75};
        internal static int Set(int id)=>(EquipmentCodex.Slot(id)+id/5)%5;
        internal void Normalize(ExpeditionProfile p)
        {
            Array.Resize(ref facilities,Places.Length);
            Array.Resize(ref petRanks,GuildCollection.Data.pets.Length);
            int old=formation?.Length??0;
            Array.Resize(ref formation,27);
            for(int i=old;i<formation.Length;i++)formation[i]=i<3?p.Pets.Skip(i).Select(id=>id+1).FirstOrDefault():-1;
            Array.Resize(ref research,5);
            for(int i=0;i<facilities.Length;i++)facilities[i]=Math.Clamp(facilities[i],0,MaxRank);
            for(int i=0;i<research.Length;i++)research[i]=Math.Clamp(research[i],0,facilities[3]);
            NormalizeWorks();
            Array.Resize(ref outfit,3*EquipmentCodex.Slots);
            Array.Resize(ref history,EquipmentCodex.Count);
            Array.Resize(ref records,9);
            Array.Resize(ref bestTurns,9*31);
            Array.Resize(ref purchases,ExpeditionProfile.Offers.Length);
            foreach(var g in p.Gear)history[g.id]=1;
            if(millMinute<=0)millMinute=Now;
            Rotate(DateTime.Today);
        }
        internal void Rotate(DateTime now)
        {
            int today=(int)(now.Date.Ticks/TimeSpan.TicksPerDay);
            if(today<day)return;
            if(today>day){day=today;Array.Clear(purchases,0,purchases.Length);vault=treasure=0;}
            int monday=FestivalRun.WeekOf(now);
            if(monday>week){if(records!=null)Array.Clear(records,0,records.Length);week=monday;weeklyClears=weeklyChain=weeklyMask=raidBest=raidPaid=weeklyRaid=0;}
            if(monday/4>season){season=monday/4;seasonXP=seasonMask=0;}
        }
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] TownBook town;
        internal TownBook Town {get{town.Rotate(DateTime.Today);return town;}}
        internal int AvailableSlots=>HasAccess(JourneyFeature.Accessories)?EquipmentCodex.Slots:EquipmentCodex.WeaponSlots;
        internal int InSet(int family)=>Enumerable.Range(0,AvailableSlots).Select(InSlot).Count(g=>g!=null && TownBook.Set(g.id)==family);
        internal int SetPairs=>Enumerable.Range(0,5).Count(i=>InSet(i)>=2);
        internal int UpgradePrice(int level)=>Math.Max(1,EquipmentCodex.GoldCost(level)*(100-TownBook.PercentBonus(town.facilities[1]))/100);
        internal void SaveReplay(int mode,System.Collections.Generic.List<int> record)
        {
            if(record.Count==0 || record.Count>600)return;
            Town.records[mode]=string.Join(",",record);
            Save();
        }
        bool CanFormTeam(int mode)=>HasAccess(JourneyFeature.Pets) && (mode==0 || HasDungeon(mode));
        internal int[] PartyPets(int mode)
        {
            if(!CanFormTeam(mode))return Array.Empty<int>();
            int offset=mode>0 && town.formation[mode*3]>=0?mode*3:0;
            return town.formation.Skip(offset).Take(3).Select(x=>x-1).Where(pets.Contains).Distinct().ToArray();
        }
        internal bool AssignPet(int mode,int pet,int slot)
        {
            if(!CanFormTeam(mode) || slot<0 || slot>=3 || pet< -1 || pet>=0 && !pets.Contains(pet))return false;
            int k=mode*3;var ids=town.formation;
            if(mode>0 && ids[k]<0)Array.Copy(ids,0,ids,k,3);
            int before=pet<0?-1:Array.IndexOf(ids,pet+1,k,3);
            if(before>=0)ids[before]=ids[k+slot];
            ids[k+slot]=pet+1;
            // Combat resolves the occupied positions from the leader onward.
            int write=k;
            for(int j=k;j<k+3;j++)if(ids[j]>0)ids[write++]=ids[j];
            while(write<k+3)ids[write++]=0;
            Save();return true;
        }
        internal void UseDefaultPets(int mode)
        {
            if(mode==0 || !CanFormTeam(mode))return;
            for(int j=0;j<3;j++)town.formation[mode*3+j]=-1;
            Save();
        }
        internal GuildPet Companion(int id,bool leader)
        {
            var entry=GuildCollection.Data.pets[id];
            int rank=town.Rank(id);
            var pet=entry.Copy();
            bool status=pet.effect=="Slow" || pet.effect=="Push" || pet.effect=="Mark" || pet.effect=="Silence" || pet.effect=="Venom" || pet.effect=="StarFire";
            if(!status)pet.power+=(entry.power*(rank*6+(leader?10:0)+Math.Max(0,town.facilities[2]-8)*2)+50)/100;
            else if(rank>=5)pet.power++;
            if(rank>=5)pet.period=Math.Max(2,pet.period-1);
            return pet;
        }
        internal int TrainingCost(int id)=>Math.Max(1,3+2*town.Rank(id)-Math.Min(8,town.facilities[2]));
        internal bool TrainPet(int id)
        {
            if(!HasAccess(JourneyFeature.Pets) || !pets.Contains(id) || town.Rank(id)>=5 || seals<TrainingCost(id))return false;
            seals-=TrainingCost(id);town.petRanks[id]++;Save();return true;
        }
        internal bool Preset(int n,bool write)
        {
            if(!HasAccess(JourneyFeature.Gear) || n<0 || n>=3)return false;
            // Keep the accessory half of older outfits intact until its slots open.
            int start=n*slots.Length,count=AvailableSlots;
            if(write)Array.Copy(slots,0,town.outfit,start,count);
            else
            {
                var copy=town.outfit.Skip(start).Take(count).ToArray();
                if(copy.Take(EquipmentCodex.WeaponSlots).All(x=>x==0))return false;
                for(int i=0;i<copy.Length;i++)
                    if(copy[i]!=0 && !gear.Exists(g=>g.uid==copy[i] && EquipmentCodex.Slot(g.id)==i))return false;
                Array.Copy(copy,slots,count);
            }
            Save();return true;
        }
        internal void ToggleLock(GearItem g){if(gear.Contains(g) && CanUseGear(g.id)){g.locked=!g.locked;Save();}}
        internal bool CanPass(GearItem from,GearItem to)=>from!=null && to!=null && gear.Contains(from) && gear.Contains(to) && CanUseGear(from.id) &&
            !from.locked && !to.locked && EquipmentCodex.Slot(from.id)==EquipmentCodex.Slot(to.id)
            && from.level>to.level && EquipmentCodex.LevelCap(to.tier)>=from.level;
        internal bool PassLevel(GearItem from,GearItem to)
        {
            if(!CanPass(from,to))return false;
            (from.level,to.level)=(to.level,from.level);Save();return true;
        }
        internal bool CanWish(int id)=>id>=0 && id<EquipmentCodex.Count && HasAccess(JourneyFeature.Summon)
            && (!EquipmentCodex.IsAccessory(id) || HasAccess(JourneyFeature.Accessories)) && !EquipmentCodex.Definition(id).reserve;
        internal void Wish(int id)
        {
            if(!CanWish(id))return;
            town.chosen=id+1;Save();
        }
        internal GearItem ClaimWish()
        {
            int id=town.chosen-1;
            if(town.draws-town.wishes*50<50 || !CanWish(id))return null;
            town.wishes++;var g=Add(id,Math.Max(EquipmentCodex.RareTier,EquipmentCodex.Definition(id).grade),0);
            Save();return g;
        }
        internal int ExchangeLeft(int i)=>Town.Current?Math.Max(0,(i==1?10:i==0?5:2)-town.purchases[i]):0;
        internal int DungeonYield(int mode,int stage,int bonus=0)
        {
            int amount=Credit(DungeonPayout(mode,region,stage),mode==1?bonus:0);
            return mode==1 && stage<=DungeonBest(1) && (Town.vault>=3 || !town.Current)?Math.Max(1,amount/4):amount;
        }
        internal bool Research(int i)
        {
            if(!HasAccess(JourneyFeature.Construction) || i<0 || i>=5 || town.research[i]>=town.facilities[3])return false;
            int cost=TownBook.StudyPrice(town.research[i]);
            if(seals<cost)return false;
            seals-=cost;town.research[i]++;Save();return true;
        }
        internal bool Mill()
        {
            if(!HasAccess(JourneyFeature.Construction))return false;
            int income=town.MillGold;
            if(income==0 || silver>int.MaxValue-income)return false;
            silver+=income;town.millMinute=TownBook.Now;Save();return true;
        }
        internal bool Dispatch(int hours)
        {
            if(!HasAccess(JourneyFeature.Construction))return false;
            if(town.Ready){
                int gain=town.dispatch+town.facilities[4];
                if(seals>int.MaxValue-gain)return false;
                seals+=gain;town.dispatch=0;town.dispatchDue=0;
            }
            else if(town.dispatchDue!=0 || town.facilities[4]==0 || hours!=2 && hours!=6)return false;
            else{town.dispatch=hours/2;town.dispatchDue=TownBook.Now+60*hours;}
            Save();return true;
        }
        internal bool Trade(int day)
        {
            if(!HasAccess(JourneyFeature.Construction))return false;
            var t=Town;
            if(!t.Current || t.day!=day || t.visitorDay>=day || silver<t.TradeCost || seals>int.MaxValue-t.TradeSeals)return false;
            silver-=t.TradeCost;seals+=t.TradeSeals;t.visitorDay=day;Save();return true;
        }
        internal void TravelProgress(bool roomWon,int cascade,bool won,int mode,int stage,int turns)
        {
            if(mode!=0 && !CanEnterDungeon(mode,stage))return;
            var t=Town;
            if(!t.Current)return;
            if(cascade>=3)t.weeklyChain++;
            if(roomWon){t.weeklyClears++;t.seasonXP+=won?4:1;}
            if(won && mode>0){
                int i=mode*31+stage;
                if(t.bestTurns[i]==0 || t.bestTurns[i]>turns)t.bestTurns[i]=turns;
            }
            // A campaign checkpoint or a dungeon victory saves these counters with its rewards.
            // Intermediate dungeon rooms have no payout and a full canal no longer saves water.
            bool noRoomSave=roomWon && mode>0 && !won && Village.Water>=GuildLife.CanalGoal;
            if(noRoomSave || (!roomWon && cascade>=3))Save();
        }
        internal bool Earn(int type,int index,int period)
        {
            var t=Town;
            if(index<0 || index>6 || !t.Current)return false;
            int bit=1<<index;
            if(type==0 && index<3 && t.week==period && (t.weeklyMask&bit)==0 && t.WeekProgress(index)>=TownBook.WeekTargets[index])
            {t.weeklyMask|=bit;t.seasonXP+=6;seals=Credit(seals,3);}
            else if(type==1 && t.season==period && t.seasonXP>=10*(index+1) && (t.seasonMask&bit)==0)
            {t.seasonMask|=bit;if(index%2==0)tickets=Credit(tickets,1);else silver=Credit(silver,80);}
            else if(type==2 && t.history.Sum()>=TownBook.MedalTargets[index] && (t.medals&bit)==0)
            {t.medals|=bit;tickets=Credit(tickets,1);}
            else return false;
            Save();return true;
        }
    }
}
