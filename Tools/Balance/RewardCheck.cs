using System;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using UnityEngine;

namespace SevenBells
{
    static class RewardCheck
    {
        sealed class Delayed : IRewardedAdProvider
        {
            public Action<bool> Finish;
            public bool IsReady(AdPlacement p)=>true;
            public void Show(AdPlacement p,Action<bool> done)=>Finish=done;
        }
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException(reason);
        }
        static void Fields(JsonTypeInfo info)
        {
            if(info.Kind!=JsonTypeInfoKind.Object || info.Type.Namespace!="SevenBells")return;
            info.Properties.Clear();
            foreach(var field in info.Type.GetFields(BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public)){
                if(field.IsDefined(typeof(NonSerializedAttribute)) || !field.IsPublic && !field.IsDefined(typeof(SerializeField)))continue;
                var member=info.CreateJsonPropertyInfo(field.FieldType,field.Name);
                member.Get=field.GetValue;
                member.Set=field.SetValue;
                info.Properties.Add(member);
            }
        }
        internal static void UseMemorySave()
        {
            PlayerPrefs.StartTest();
            var resolver=new DefaultJsonTypeInfoResolver();
            resolver.Modifiers.Add(Fields);
            JsonUtility.TestFields=new JsonSerializerOptions{TypeInfoResolver=resolver,IncludeFields=true};
        }
        internal static void Run()
        {
            ProgressCheck.Run();
            CollectionProgressCheck.Run();
            UseMemorySave();
            var provider=new Delayed();
            Check(!RewardedAds.Ready(AdPlacement.FreeSummon),"missing provider should disable ads");
            RewardedAds.Provider=provider;
            foreach(AdPlacement p in Enum.GetValues(typeof(AdPlacement))){
                int granted=0,denied=0,cap=RewardedAds.Cap(p);
                void Show()=>RewardedAds.Show(p,()=>granted++,()=>denied++);
                Check(cap==(p==AdPlacement.DoubleReward || p==AdPlacement.FreeSummon?1:0),"launch limits "+p);
                if(cap==0){
                    Show();RewardedAds.AdFree=true;Show();RewardedAds.AdFree=false;
                    Check(denied==2 && granted==0,"disabled placement "+p);continue;
                }
                Show();
                Show();
                provider.Finish(false);
                provider.Finish(true);
                Check(denied==2 && granted==0 && RewardedAds.Remaining(p)==cap,"cancellation or overlap "+p);
                for(int i=0;i<cap;i++){
                    Show();
                    provider.Finish(true);
                    provider.Finish(true);
                    Check(granted==i+1 && RewardedAds.Remaining(p)==cap-i-1,"duplicate grant "+p);
                }
                Show();
                RewardedAds.AdFree=true;
                Show();
                RewardedAds.AdFree=false;
                Check(granted==cap && denied==4,"daily cap "+p);
            }
            const string adDay="SevenBells.Ads.Day";
            PlayerPrefs.SetInt(adDay,99991231);
            Check(RewardedAds.Remaining(AdPlacement.FreeSummon)==0 && PlayerPrefs.GetInt(adDay)==99991231,"ad rollback");
            PlayerPrefs.SetInt(adDay,20000101);
            RewardedAds.AdFree=true;
            int immediate=0;
            RewardedAds.Show(AdPlacement.FreeSummon,()=>immediate++);
            Check(immediate==1 && RewardedAds.Remaining(AdPlacement.FreeSummon)==RewardedAds.Cap(AdPlacement.FreeSummon)-1,"new day");
            Console.WriteLine("PASS 6 ad placements, overlap, cancellation, duplicate callbacks, caps, pass and clock");
            var p1=ExpeditionProfile.ProgressKit(6);
            Check(!p1.TrySweepDungeon(1) && !Belfry.Claim(p1,3,0),"skip stage");
            for(int m=1;m<=8;m++)if(m!=3)p1.DungeonReward(m);
            Check(p1.Stamps==7 && Belfry.Claim(p1,1,0),"first tower");
            var p2=ExpeditionProfile.Load();
            Check(p2.Stamps==8 && p2.Village.Owned(1) && p2.Village.Owned(2),"saved stamp collection");
            Check(p2.TrySweepDungeon(3) && !p2.TrySweepDungeon(3) && !Belfry.Claim(p2,2,0),"ticket sharing");
            Belfry.AddPass(p2);
            Check(p2.TrySweepDungeon(3) && Belfry.Passes==0 && !p2.TrySweepDungeon(3),"ticket reuse");
            PlayerPrefs.SetInt("SevenBells.Belfry.Day",99991231);
            Check(!Belfry.CanEnter,"tower rollback");
            for(int m=1;m<=8;m++)if(m!=3){
                Check(p2.TrySweepDungeon(m) && p2.TrySweepDungeon(m),"sweep "+m);
                p2=ExpeditionProfile.Load();
                Check(!p2.TrySweepDungeon(m),"extra sweep "+m);
            }
            Console.WriteLine("PASS album, 8 sweep limits, shared tickets and locked stages");
            int week=FestivalRun.WeekOf(DateTime.Today);
            p2.GrantAdBonus(1200,0,0);
            for(int i=0;i<3;i++){
                var goods=ExpeditionProfile.GuildGoods[i];
                int g=p2.Gold,k=p2.Keys,s=p2.Stones;
                Check(!p2.BuyGoods(i,week-1) && p2.BuyGoods(i,week),"first purchase "+i);
                p2=ExpeditionProfile.Load();
                Check(!p2.BuyGoods(i,week) && p2.Gold==g-goods.silver && p2.Stones==s+goods.stones && p2.Keys==k+goods.keys,"duplicate "+i);
            }
            Check(p2.Village.Trim==5,"cosmetic wear");
            var capWallet=ExpeditionProfile.ProgressKit(6);
            capWallet.GrantAdBonus(int.MaxValue,int.MaxValue,int.MaxValue);
            capWallet.DungeonReward(1,int.MaxValue,1);
            Check(capWallet.Gold==int.MaxValue && capWallet.Keys==int.MaxValue && !capWallet.BuyGoods(0,week),"wallet overflow");
            Console.WriteLine("PASS gold shop, saved limits, stale quotes, trim, maximum wallet");
            ExpansionCheck.Run();
        }
    }
}
