using System;
using UnityEngine;

namespace SevenBells
{
    public sealed partial class ExpeditionProfile
    {
        // Gold-only purchases. Limits travel in the same save as the inventory and wallet.
        internal const int Apricot=5;
        internal static readonly Offer[] GuildGoods={
            new("첫 원정 보따리","ShopChest",150,2,5),
            new("주간 보급함","ShopPouch",115,1,6),
            new("살구꽃 장식","",450,0,0)
        };
        [SerializeField] bool boughtWelcome;
        [SerializeField] int supplyWeek;
        internal bool HasGoods(int id,DateTime when) => id switch {
            0=>boughtWelcome,1=>supplyWeek>=FestivalRun.WeekOf(when),2=>Village.Owned(Apricot),_=>true
        };
        static int Credit(int balance,long addition) => (int)Math.Min(int.MaxValue,balance+Math.Max(0L,addition));
        bool CanStore(Offer goods) => tickets<=int.MaxValue-goods.keys && seals<=int.MaxValue-goods.stones;
        internal bool BuyGoods(int id,int quotedWeek)
        {
            DateTime now=DateTime.Today;
            if(HasGoods(id,now) || quotedWeek!=FestivalRun.WeekOf(now))return false;
            var goods=GuildGoods[id];
            if(silver<goods.silver || !CanStore(goods))return false;
            if(id==0)boughtWelcome=true;
            else if(id==1){
                if(!Village.Current(now))return false;
                supplyWeek=quotedWeek;
            }
            else {Village.Unlock(Apricot);Village.Wear(Apricot);}
            silver-=goods.silver;
            tickets+=goods.keys;
            seals+=goods.stones;
            Save();
            return true;
        }
    }
}
