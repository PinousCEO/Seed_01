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
            CheckDrops();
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

        static void CheckDrops()
        {
            UseMemorySave();
            var rng=new System.Random(20261222);
            int gold=0,stones=0,gear=0,bossGear=0;
            for(int i=0;i<100000;i++){
                var normal=ExpeditionProfile.RollLoot(rng,false);
                gold+=normal.gold;stones+=normal.stones;
                if(normal.gear)gear++;
                var boss=ExpeditionProfile.RollLoot(rng,true);
                Check(boss.gold==4 && boss.stones==1,"boss guaranteed drop");
                if(boss.gear)bossGear++;
            }
            Check(gold>34000 && gold<36000 && stones>2700 && stones<3300 &&
                gear>400 && gear<600 && bossGear>4600 && bossGear<5400,"drop rates");
            var p=ExpeditionProfile.ProgressKit(1);
            var battle=new BellBattle(p.Equipped,88,startRoute:p.Region,profile:p);
            var camp=battle.Pack(p.TrailKit(),default,false);
            for(camp.seed=1;camp.seed<10000;camp.seed++)
                if(ExpeditionProfile.RollLoot(new System.Random(camp.seed*397),true).gear)break;
            p.WriteTrail(camp);
            var loot=new MonsterLoot();
            int held=p.Gear.Count;
            var prior=p.Wallet;
            var drop=p.CollectLoot(loot,rng,true,0,camp);
            Check(drop.item!=null && !p.IsEquipped(drop.item) && p.Gear.Count==held+1 &&
                !EquipmentCodex.Definition(drop.item.id).reserve && p.Town.history[drop.item.id]!=0 &&
                p.Town.draws==0 && loot.Items.Count==1,"gear drop must only change inventory and collection");
            var saved=ExpeditionProfile.Load();
            var again=new MonsterLoot();
            again.Restore(saved.Trail);
            Check(saved.CollectLoot(again,rng,true,0,saved.Trail)==default &&
                again.Items.Count==1 && again.Gold==4 && again.Stones==1 &&
                saved.Gold==prior.Gold+4 && saved.Stones==prior.Stones+1 && saved.Gear.Count==held+1,"checkpoint double drop");
            Check(saved.CollectLoot(again,rng,true,-1,null)==default,"forced reinforcements");
            var fresh=ExpeditionProfile.FromJson("");
            Check(fresh.CollectLoot(new MonsterLoot(),new System.Random(camp.seed*397),true,0,null).item==null,"early gear");
            var full=ExpeditionProfile.FromJson("{\"revision\":6,\"silver\":2147483646,\"seals\":2147483647}");
            var capped=full.CollectLoot(new MonsterLoot(),rng,true,0,null);
            Check(capped.gold==1 && capped.stones==0 && full.Gold==int.MaxValue,"capped drops");
            Console.WriteLine($"PASS 100000 normal rolls ({gold} gold, {stones} stones, {gear} gear), 100000 bosses ({bossGear} gear), gates, inventory, checkpoint, caps");
        }
    }
}
