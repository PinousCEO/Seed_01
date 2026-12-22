using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    public readonly struct PetReward
    {
        public readonly GuildPet pet;
        public readonly int stones;
        public PetReward(GuildPet pet,int stones){this.pet=pet;this.stones=stones;}
    }

    public sealed partial class ExpeditionProfile
    {
        [SerializeField] List<int> pets;
        public IReadOnlyList<int> Pets => pets;
        void RestorePets()
        {
            pets=(pets ?? new List<int>()).Where(i=>i>=0 && i<GuildCollection.Data.pets.Length).Distinct().ToList();
            if(revision<5 && !pets.Contains(0))pets.Add(0);
        }

        public List<PetReward> OpenPets(int amount)
        {
            var results=new List<PetReward>();
            if(!HasAccess(JourneyFeature.Pets) || !CanOpen(amount))return results;
            bool rare=false;
            for(int i=0;i<amount;i++)
            {
                int tier=EquipmentCodex.RollSummonTier(GuaranteedDraw(i,rare));
                var pet=GuildCollection.DrawPet(tier);
                rare|=tier>=EquipmentCodex.RareTier;
                int refund=0;
                if(pets.Contains(pet.id)){refund=1+tier;seals=Credit(seals,refund);}else pets.Add(pet.id);
                results.Add(new PetReward(pet,refund));
            }
            tickets-=SummonCost(amount);GrowthOrder(true);Save();return results;
        }
        public readonly struct Offer
        {
            public readonly string name, icon;
            public readonly int silver, keys, stones;
            public Offer(string name,string icon,int silver,int keys,int stones)
            { this.name=name;this.icon=icon;this.silver=silver;this.keys=keys;this.stones=stones; }
            public string Contents => keys>0 && stones>0 ? $"열쇠 {keys}개 · 각인석 {stones}개" : keys>0 ? $"소환 열쇠 {keys}개" : $"강화 각인석 {stones}개";
        }
        public static readonly Offer[] Offers={
            new("황동 열쇠","key",75,1,0),new("각인석 주머니","stone",30,0,3),
            new("원정 보급 상자","Plaza/supplies",180,2,5)
        };
        public bool BuyOffer(int index)
        {
            if(index<0 || index>=Offers.Length)return false;
            var offer=Offers[index];
            if(silver<offer.silver || !CanStore(offer) || ExchangeLeft(index)==0)return false;
            town.purchases[index]++;
            silver-=offer.silver;tickets+=offer.keys;seals+=offer.stones;Save();return true;
        }
    }
}
