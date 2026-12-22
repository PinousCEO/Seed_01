using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    static class ExpansionCheck
    {
        static void Expect(bool ok,string what)
        {
            if(!ok)throw new InvalidOperationException(what);
        }
        static void Shapes()
        {
            var board=new RuneBoard(new System.Random(84));
            void Paint(params int[] cells){
                for(int i=0;i<30;i++)board.runes[i]=new Rune(1+(i%6+2*(i/6))%4);
                foreach(int i in cells)board.runes[i]=new Rune(0);
            }
            void Prize(RunePower kind,params int[] cells){
                Paint(cells);
                var group=board.Matches().Single();
                Expect(group.prize==kind && group.natural==cells.Length,"shape "+kind);
            }
            Prize(RunePower.Row,0,1,2,3);
            Prize(RunePower.Column,0,6,12,18);
            Prize(RunePower.Blast,0,1,2,6,12);
            Prize(RunePower.Cross,0,1,2,7,13);
            Prize(RunePower.Star,0,1,2,3,4);
            Prize(RunePower.Resonance,0,1,2,3,4,5);
            Paint(0,1,6,7);
            Expect(board.Matches().Count==0 && board.Matches(7,8).Single().prize==RunePower.Seek,"new square only");
            Paint();
            board.runes[14].power=RunePower.Blast;board.runes[15].power=RunePower.Column;
            var wave=board.Matches(14,15).Single();
            Expect(wave.detonated && wave.cells.Distinct().Count()==15 && wave.cells.Count==15,"triple wave");
            board.runes[14]=new Rune(2){star=true};
            board.runes[15]=new Rune(4){star=true};
            board.runes[0].coin=true;board.runes[1].glass=true;
            var all=board.Matches(14,15).Single();
            Expect(all.cells.Count==28 && all.cells.All(i=>i>1),"star combination preserves objectives");
            Console.WriteLine("PASS 7 power shapes, resting board, combined waves and protected cells");
        }
        static void CampAndDraft()
        {
            var p=ExpeditionProfile.FromJson("");
            var b=new BellBattle(p.Equipped,32,party:p.Party,profile:p);
            var first=b.OfferRewards(false);
            Expect(!b.CanReplace(first) && !b.Redraw(first,-1,-1) && first.SequenceEqual(AugmentUnlocks.FirstDraft),"first draft");
            b.AcquireAugment(first[0]);
            var offers=b.OfferRewards(false);
            Expect(b.CanReplace(offers) && offers.Distinct().Count()==3 && offers.All(id=>
                AugmentUnlocks.RequiredChapter(id)==0 && !b.cards.Contains(id)),"only available augments");
            var held=offers[0];
            Expect(b.Redraw(offers,0,-1) && offers[0].Equals(held) && !b.Redraw(offers,0,-1),"hold");
            Expect(b.Redraw(offers,-1,1) && b.Banned.Count==1 && !b.Redraw(offers,-1,1),"exile");
            Expect(!b.CanReplace(offers) && !offers.Intersect(b.Banned).Any(),"draft tools spent");
            b.NextRoom();b.NextRoom();
            b.board.runes[12]=new Rune(2){power=RunePower.Row,engraved=true};
            b.fraction[2]=63;b.Sources[1]=472;
            b.damageBySpecies[4]=new BellBattle.DamageTotal{hp=472,armor=13,hits=32};
            var camp=b.Pack(p.TrailKit(),default,true);
            camp.choice=2;
            p.WriteTrail(camp);
            var saved=ExpeditionProfile.Load().Trail;
            Expect(saved!=null && saved.Valid && saved.Fork && saved.revived,"checkpoint");
            void RejectDamaged(Action<Camp> damage,string label)
            {
                var damaged=ExpeditionProfile.Load();
                damage(damaged.Trail);
                damaged.WriteTrail(damaged.Trail,false);
                damaged.ReadTrail();
                Expect(damaged.Trail==null && damaged.Equipped==p.Equipped,"damaged checkpoint "+label);
            }
            RejectDamaged(c=>c.board[0]=7,"color");
            RejectDamaged(c=>c.board[0]=8<<7,"power");
            RejectDamaged(c=>c.cards[0]=BellCodex.Names.Length,"augment");
            RejectDamaged(c=>c.kit="null","kit");
            RejectDamaged(c=>c.kit="{","truncated kit");
            // A malformed run must not crash the next move or make the rest of the profile unreadable.
            var damaged=JsonUtility.FromJson<Camp>(JsonUtility.ToJson(saved));
            damaged.board[0]=7;
            var profile=ExpeditionProfile.FromJson(saved.kit);
            profile.WriteTrail(damaged,false);
            var recovered=ExpeditionProfile.FromJson(JsonUtility.ToJson(profile));
            Expect(recovered.Trail==null && recovered.Equipped==p.Equipped,"invalid checkpoint colour");
            damaged.board[0]=((int)RunePower.Resonance+1)<<7;
            Expect(!damaged.Valid,"invalid checkpoint power");
            damaged.board[0]=32;
            damaged.owners[0]=-1;
            Expect(damaged.Valid,"legacy unassigned essence");
            damaged.owners[0]=HeroWeave.All.Length;
            Expect(!damaged.Valid,"invalid checkpoint essence");
            damaged.board[0]=0;
            damaged.cards=new[]{-1};
            Expect(!damaged.Valid,"negative checkpoint augment");
            damaged.cards=new[]{BellCodex.Augments.Length};
            Expect(!damaged.Valid,"unknown checkpoint augment");
            var copy=ExpeditionProfile.FromJson(saved.kit);
            Expect(copy.Trail==null,"recursive checkpoint");
            Expect(typeof(BellBattle.DamageTotal).IsDefined(typeof(SerializableAttribute),false),"Unity species ledger serialization");
            var legacy=System.Text.Json.Nodes.JsonNode.Parse(JsonUtility.ToJson(saved)).AsObject();
            Expect(legacy.Remove("damageByKind"),"missing species ledger");
            var oldCamp=JsonUtility.FromJson<Camp>(legacy.ToJsonString());
            var oldBattle=new BellBattle(copy.Equipped,99,party:copy.Party,profile:copy);
            oldBattle.Unpack(oldCamp);oldBattle.LeaveCamp(oldCamp);
            Expect(oldBattle.room==4 && oldBattle.Points==472 && oldBattle.damageBySpecies.All(d=>d.hits==0),"pre-ledger camp");
            var other=new BellBattle(copy.Equipped,99,party:copy.Party,profile:copy);
            saved.excluded=saved.excluded.Concat(new[]{-1,-7}).ToArray();
            other.Unpack(saved);
            b.LeaveCamp(camp);other.LeaveCamp(saved);
            Expect(other.Elite && other.room==4 && b.board.runes.SequenceEqual(other.board.runes) &&
                b.foes.Select(f=>f.hp).SequenceEqual(other.foes.Select(f=>f.hp)) &&
                b.Sources.SequenceEqual(other.Sources) && b.damageBySpecies.SequenceEqual(other.damageBySpecies) && b.fraction.SequenceEqual(other.fraction) &&
                other.Banned.SetEquals(b.Banned) && other.Rerolls==0 && other.Exiles==0 &&
                b.OfferRewards(false).SequenceEqual(other.OfferRewards(false)),"checkpoint continuity");
            var last=new BellBattle(p.Equipped,93,party:p.Party,profile:p);
            last.AcquireAugment(first[0]);
            for(int step=0;step<BellCodex.Names.Length;step++){
                var left=last.OfferRewards();
                if(left.Count==0)break;
                if(!last.CanReplace(left)){
                    Expect(!last.Redraw(left,-1,-1) && !last.Redraw(left,-1,0) && last.Rerolls==1 && last.Exiles==1,"empty replacement pool");
                }
                last.AcquireAugment(left[0]);
            }
            Expect(last.OfferRewards().Count==0 && !last.CanReplace(last.OfferRewards()),"all available augments claimed");
            Console.WriteLine("PASS protected first draft, held card, exile, spent tools, empty pool, checkpoint with and without species ledger");
        }
        static void RetryFromCamp()
        {
            var profile=ExpeditionProfile.FromJson("");
            var run=new BellBattle(profile.Equipped,18,party:profile.Party,profile:profile);
            run.AcquireAugment(AugmentUnlocks.FirstDraft[0]);
            run.hp=43;
            for(int room=1;room<run.RoundLimit;room++)
            {
                var camp=run.Pack(profile.TrailKit(),default,false);
                camp.choice=camp.Crossroads?2:1;
                profile.WriteTrail(camp,false);
                profile.CompleteGate(room,false);
                var wallet=profile.Wallet;
                run.LeaveCamp(camp);
                Expect(!camp.CanRetry(run),"live battle is not a loss");
                var board=run.board.runes.ToArray();
                var entryHp=run.hp;
                run.hp=0;
                run.board.runes[0]=new Rune(4);
                var loaded=ExpeditionProfile.Load();
                var saved=loaded.Trail;
                Expect(saved!=null && saved.CanRetry(run),"lost round "+(room+1));
                var kit=ExpeditionProfile.FromJson(saved.kit);
                var retry=new BellBattle(kit.Equipped,179,party:kit.Party,profile:kit);
                retry.Unpack(saved);
                retry.LeaveCamp(saved);
                Expect(retry.room==room+1 && retry.hp==entryHp && retry.Elite==run.Elite &&
                    retry.board.runes.SequenceEqual(board) && retry.cards.SetEquals(run.cards) &&
                    retry.foes.Select(f=>f.hp).SequenceEqual(run.foes.Select(f=>f.hp)) &&
                    loaded.Wallet.Equals(wallet),"retry state and wallet "+(room+1));
                run=retry;
            }
            Expect(run.FinalRound,"retry guardian");
            var other=new BellBattle(profile.Equipped,34,party:profile.Party,profile:profile);
            other.hp=0;
            Expect(!profile.Trail.CanRetry(other),"unrelated first round");
            other.StartTrip(Trip.Tower,1);
            other.room=run.room;other.hp=0;
            Expect(!profile.Trail.CanRetry(other),"tower loss");
            profile.WriteTrail(null,false);
            profile.CompleteGate(run.room,true);
            Expect(ExpeditionProfile.Load().Trail==null,"victory retires camp");
            Console.WriteLine("PASS all 19 chapter one retries, elite choices, guardian, wallet and retirement");
        }
        static void Settlement()
        {
            var p=ExpeditionProfile.FromJson("{}");
            p.GrantAdBonus(10000,1000,0);
            var t=p.Town;
            Expect(t.facilities.Length==8 && p.PartyPets(0).Length==0 && t.NextFloor==1,"old-save migration");
            p.CompleteGate(5,false);
            Expect(p.Improve(TownBook.Plaza) && p.FinishConstruction(t.constructionDue[TownBook.Plaza]),"first plaza");
            for(int i=0;i<8;i++){
                Expect(p.Improve(i) && !p.Improve(i),"duplicate start "+i);
                Expect(p.FinishConstruction(t.constructionDue[i]) && !p.Improve(i),"chapter lock "+i);
            }
            t.millMinute=TownBook.Now-850;
            int prior=p.Gold;
            Expect(p.Mill() && p.Gold==prior+72 && !p.Mill(),"12h limit");
            Expect(p.Research(2) && !p.Research(2),"lab limit");
            Expect(p.Dispatch(6) && !p.Dispatch(2),"one dispatch");
            t.dispatchDue=TownBook.Now-1;
            prior=p.Stones;
            Expect(p.Dispatch(0) && p.Stones==prior+4 && !p.Dispatch(0),"one collection");
            Expect(p.Trade(t.day) && !p.Trade(t.day),"visit");
            p.CompleteGate(20,true);p.SelectRegion(1);p.CompleteGate(RaidCodex.Rounds(1),true);p.SelectRegion(2);p.CompleteGate(10,false);
            for(int i=1;i<=5;i++)Expect(p.TrainPet(0),"training");
            Expect(!p.TrainPet(0) && p.AssignPet(4,-1,0) && p.PartyPets(4).Length==0 && p.PartyPets(5).Length==1,"pet profiles");
            p.UseDefaultPets(4);
            Expect(p.PartyPets(4).Length==1 && p.Preset(0,true) && !p.Preset(1,false),"default and empty presets");
            var item=p.Gear.First();
            p.Wish(item.id);
            t.draws=49;Expect(p.ClaimWish()==null,"wish before threshold");
            t.draws=50;var prize=p.ClaimWish();
            Expect(prize?.id==item.id && p.ClaimWish()==null && p.Upgrade(item),"wish once");
            p.ToggleLock(item);
            Expect(!p.PassLevel(item,prize),"locked transfer");
            p.ToggleLock(item);
            Expect(p.PassLevel(item,prize) && prize.level==1 && item.level==0 && p.Equip(prize) && p.Preset(0,false) && p.IsEquipped(item),"transfer and preset");
            for(int i=0;i<24;i++)p.TravelProgress(true,3,i==23,1,1,21);
            Expect(p.Earn(0,0,t.week) && !p.Earn(0,0,t.week) && p.Earn(1,0,t.season) && !p.Earn(1,0,t.season),"weekly and season");
            p.DungeonReward(1);
            int gold=p.DungeonYield(1,1);
            for(int i=0;i<3;i++)p.DungeonReward(1);
            Expect(p.DungeonYield(1,1)==gold/4 && p.DungeonYield(1,2)>gold/4,"repeat income");
            p=ExpeditionProfile.Load();
            Expect(p.Town.bestTurns[32]==21 && p.Town.Rank(0)==5 && !p.Earn(0,0,t.week),"progress persists");
            p.Town.Rotate(DateTime.Today.AddDays(1));
            Expect(!p.Trade(t.day) && !p.Town.Current && p.ExchangeLeft(0)==0,"rollback");
            Console.WriteLine("PASS facilities, income, dispatch, training, loadouts, wishes, weekly and seasonal progress");
        }
        static void TownGrowth()
        {
            var p=ExpeditionProfile.FromJson("{}");
            p.CompleteGate(5,false);
            p.GrantAdBonus(300000,3000,0);
            p.Town.Receive(new TownSupplies(10000,8000,600));
            int[] gates={0,1,2,3,4,5,6,7,8,9,10,12,14,16,18};
            Expect(TownBook.MaxRank==gates.Length && TownBook.MaxPlaza==20,"village level count");
            var now=TownBook.ClockMs;
            void Build(int id){
                var t=p.Town;
                int funds=p.Gold, cost=t.Plan(id).Gold;
                Expect(p.BuildAt(id,now) && !p.BuildAt(id,now) && p.Gold==funds-cost,"start "+id);
                now=t.constructionDue[id];
                Expect(p.FinishConstruction(now),"finish "+id);
            }
            for(int n=0;n<gates.Length;n++)
            {
                var plan=p.Town.Plan(0);
                Expect(plan.Chapter==gates[n] && TownBook.PercentBonus(n+1)==Math.Min((n+1)*4,8+n*2),"milestone "+n);
                int target=Math.Max(gates[n],plan.RequiredLevel==20?20:0);
                while(p.AugmentProgress<target)
                {
                    int region=p.AugmentProgress;
                    p.SelectRegion(region);
                    p.CompleteGate(RaidCodex.Rounds(region),true);
                    Expect(p.AugmentProgress>region,"unlock "+region);
                }
                while(p.Town.plazaLevel<plan.RequiredLevel)Build(TownBook.Plaza);
                for(int i=0;i<8;i++)Build(i);
                for(int i=0;i<5;i++)
                {
                    int initial=p.Stones;
                    Expect(p.Research(i) && !p.Research(i) && p.Stones==initial-TownBook.StudyPrice(n),"study "+i+"/"+n);
                }
                p=ExpeditionProfile.Load();
                Expect(p.Town.facilities.All(rank=>rank==n+1) && p.Town.research.All(rank=>rank==n+1),"reload "+n);
            }
            Expect(!p.Improve(-1) && !p.Improve(8) && !p.Research(5),"invalid upgrades");
            Console.WriteLine("PASS 20 plaza, 120 facility and 75 study upgrades with locked chapters, debits and saved progress");
        }
        static void TripRewards()
        {
            var p=ExpeditionProfile.ProgressKit(6);
            var t=p.Town;
            BellBattle Clear(Trip trip,int stage,int region=0) {
                var b=new BellBattle(p.Equipped,53,startRoute:region,party:p.Party,profile:p);
                b.StartTrip(trip,stage);
                b.victory=true;
                return b;
            }
            int keys=p.Keys,gold=p.Gold,xp=t.seasonXP,stones=p.Stones;
            var summit=Clear(Trip.Tower,100,19);
            p.FinishTrip(summit,t.week);
            Expect(t.tower==0 && p.Gold==gold,"no jumping floors");
            t.tower=99;summit.victory=false;
            p.FinishTrip(summit,t.week);
            Expect(t.tower==99 && p.Keys==keys,"no tower pay on defeat");
            summit.victory=true;
            p.FinishTrip(summit,t.week);p.FinishTrip(summit,t.week);
            p=ExpeditionProfile.Load();t=p.Town;
            Expect(t.tower==100 && t.NextFloor==100 && p.Gold==gold+100 && p.Keys==keys+1 && t.seasonXP==xp+3,"summit first clear and practice");
            var treasure=Clear(Trip.Cache,1);
            p.FinishTrip(treasure,t.day-1);
            Expect(t.treasure==0 && p.Keys==keys+1,"no late daily credit");
            p.FinishTrip(treasure,t.day);p.FinishTrip(treasure,t.day);
            Expect(t.treasure==1 && p.Keys==keys+2 && t.seasonXP==xp+6,"daily reward once");
            var raid=Clear(Trip.Guardian,1);
            raid.Sources[0]=430;
            p.FinishTrip(raid,t.week-1);
            Expect(t.raidBest==0 && p.Stones==stones,"ignore stale raid");
            p.FinishTrip(raid,t.week);
            Expect(t.raidBest==430 && p.Stones==stones+4,"two raid steps");
            raid.Sources[0]=1207;p.FinishTrip(raid,t.week);
            raid.Sources[0]=912;p.FinishTrip(raid,t.week);
            Expect(t.raidBest==1207 && p.Stones==stones+10 && t.seasonXP==xp+16,"weekly best and payout cap");
            Console.WriteLine("PASS summit, practice, daily expiration, guardian best and reward caps");
        }
        static void Receipts()
        {
            var p=ExpeditionProfile.FromJson("");
            int before=p.Gold;
            var single=new StoreProof(StoreBridge.Starter,"once");
            Expect(!p.Apply(new StoreProof("unknown","attempt")) && !p.Apply(new StoreProof(StoreBridge.Pass,"")),"invalid");
            Expect(p.Apply(single) && p.Apply(single) && p.Gold==before+120,"repeat starter");
            p=ExpeditionProfile.Load();
            Expect(p.Apply(new StoreProof(StoreBridge.Starter,"different")) && p.Gold==before+120,"starter restored");
            var forge=new StoreProof(StoreBridge.Forge,"stack");
            Expect(p.Apply(forge) && p.Apply(forge) && p.Gold==before+870,"repeated supplies");
            var pass=new StoreProof(StoreBridge.Pass,"pass");
            Expect(p.Apply(pass) && RewardedAds.AdFree && p.Apply(new StoreProof(StoreBridge.Pass,"pass",true))
                && p.Apply(pass) && !p.HasPass && !RewardedAds.AdFree,"revoked pass");
            int stones=p.Stones,keys=p.Keys;
            var post=new LeagueReply{week=p.Town.week,progress=12,received=2};
            p.ReceivePost(post);p=ExpeditionProfile.Load();p.ReceivePost(post);
            Expect(p.Keys==keys+1 && p.Stones==stones+2,"gift receipts after reload");
            Console.WriteLine("PASS duplicate receipts, revoked pass and once-only league rewards");
        }
        // In-memory only. This provider is never part of a Unity player.
        sealed class TestShop : IVerifiedShop
        {
            public string LocalPrice="₩3,300";
            public bool FailAck,Offline;
            public int Orders,Acks;
            public Action<StoreProof[]> Finish;
            public string Price(string id)=>Offline?throw new InvalidOperationException():LocalPrice;
            public void Purchase(string id,Action<StoreProof[]> done){Orders++;Finish=done;}
            public void Restore(Action<StoreProof[]> done){
                if(Offline)throw new InvalidOperationException();
                Finish=done;
            }
            public void Acknowledge(string transaction){
                if(FailAck)throw new InvalidOperationException();
                Acks++;
            }
        }
        static void StoreTransactions()
        {
            PlayerPrefs.StartTest();
            PlayerPrefs.SetInt("SevenBells.Ads.Pass",1);
            var p=ExpeditionProfile.Load();
            Expect(StoreBridge.Find(StoreBridge.Silk).Quote(new TestShop(),p)==null,"early checkout");
            p.CompleteGate(12,false);
            var start=p.Wallet;
            var shop=new TestShop();
            var request=new StoreRequest();
            bool active=true;
            int completions=0;
            StoreOutcome? result=null;
            var silk=StoreBridge.Find(StoreBridge.Silk);
            var pass=StoreBridge.Find(StoreBridge.Pass);
            var silkProof=new StoreProof(silk.Id,"sky");
            var passProof=new StoreProof(pass.Id,"movie");
            void Begin(StoreProduct item=null,string quote=null){
                result=null;
                request.Begin(shop,p,item,quote,()=>active,status=>{result=status;completions++;});
            }
            void Restore(params StoreProof[] proofs){Begin();shop.Finish(proofs);}
            Expect(!StoreBridge.Ready && !p.HasPass && !RewardedAds.AdFree && !p.HasSilk,"local flags cannot grant");
            var legacy=ExpeditionProfile.FromJson("{\"ownsPass\":true,\"receipts\":[null,\"sevenbells.reward_pass/\"]}");
            Expect(!legacy.HasPass,"stale profile flags and malformed receipts");
            legacy=ExpeditionProfile.FromJson("{\"receipts\":[\"sevenbells.reward_pass/old\",\"sevenbells.expedition_starter/old2\"]}");
            Expect(legacy.HasPass && legacy.HasStarter && !RewardedAds.AdFree,"legacy receipt recovery without switching active profile");
            Expect(StoreBridge.Catalog.Select(i=>i.Id).Distinct().Count()==4 &&
                StoreBridge.Catalog.Count(i=>i.Candidate)==2,"catalog identifiers and sale gates");
            foreach(var item in StoreBridge.Catalog.Where(i=>!i.Candidate)){
                Begin(item,shop.LocalPrice);
                Expect(result==StoreOutcome.PriceChanged && shop.Orders==0 && item.Quote(shop,p)==null,"held bundle");
            }
            var ads=RewardedAds.Provider;
            Expect(ads!=null && !StoreBridge.PassSalesEnabled && pass.Quote(shop,p)==null,"pass sales require release approval");
            StoreBridge.PassSalesEnabled=true;
            RewardedAds.Provider=null;
            Expect(pass.Quote(shop,p)==null && silk.Quote(null,p)==null,"missing providers");
            RewardedAds.Provider=ads;
            Expect(pass.Quote(shop,p)==shop.LocalPrice,"pass requires both launch gate and ads");
            shop.Offline=true;
            Expect(silk.Quote(shop,p)==null,"price lookup failed");
            Begin();
            Expect(!request.Busy && result==StoreOutcome.Pending && silk.Quote(shop,p)==null,"offline");
            shop.Offline=false;
            Restore();
            shop.LocalPrice="   ";
            Begin(silk,shop.LocalPrice);
            Expect(result==StoreOutcome.PriceChanged && shop.Orders==0,"missing localized price");
            shop.LocalPrice="₩3,300";
            Begin(silk,"stale");
            Expect(result==StoreOutcome.PriceChanged && shop.Orders==0,"stale price");
            PlayerPrefs.RejectWrite=true;
            Begin(silk,shop.LocalPrice);
            PlayerPrefs.RejectWrite=false;
            Expect(result==StoreOutcome.Retry && shop.Orders==0 && !p.StorePending,"no checkout if intent cannot be saved");
            Begin(silk,shop.LocalPrice);
            Begin(silk,shop.LocalPrice);
            Expect(request.Busy && shop.Orders==1,"double tap");
            shop.Finish(Array.Empty<StoreProof>());
            Expect(result==StoreOutcome.Empty && !p.HasSilk,"cancel");
            Begin(silk,shop.LocalPrice);
            var late=shop.Finish;
            request.Timeout();
            late(new[]{silkProof});
            Expect(result==StoreOutcome.Pending && !p.HasSilk && shop.Acks==0,"timeout and late order");
            p=ExpeditionProfile.Load();
            int orders=shop.Orders;
            Begin(silk,shop.LocalPrice);
            Expect(p.StorePending && result==StoreOutcome.Pending && shop.Orders==orders && silk.Quote(shop,p)==null,
                "restart blocks new purchase before restore");
            Restore();
            Expect(result==StoreOutcome.Empty && !ExpeditionProfile.Load().StorePending,"empty restore clears pending state");
            Begin(silk,shop.LocalPrice);
            Expect(request.Busy && shop.Orders==orders+1,"can purchase normally after restore");
            shop.Finish(new[]{passProof});
            Expect(result==StoreOutcome.Retry && !p.HasPass && shop.Acks==0,"wrong product");
            Begin();
            active=false;shop.Finish(new[]{silkProof});active=true;
            Expect(!request.Busy && !p.HasSilk && shop.Acks==0,"stale session");
            Restore();
            int count=completions;
            Begin(silk,shop.LocalPrice);
            shop.Finish(new[]{silkProof,silkProof});
            shop.Finish(new[]{silkProof});
            Expect(result==StoreOutcome.Updated && completions==count+1 && shop.Acks==1,"duplicate callbacks");
            p=ExpeditionProfile.Load();
            Expect(p.HasSilk && silk.Quote(shop,p)==null && p.Village.Trim==0 && p.WearTrim(GuildLife.StarrySilk),"wear by choice");
            p=ExpeditionProfile.Load();
            Restore(silkProof);
            Expect(result==StoreOutcome.Unchanged && p.Village.Trim==GuildLife.StarrySilk,"restore preserves choice");
            PlayerPrefs.RejectWrite=true;
            Restore(new StoreProof(silk.Id,"sky",true));
            PlayerPrefs.RejectWrite=false;
            Expect(result==StoreOutcome.Retry && p.HasSilk && p.Village.Trim==GuildLife.StarrySilk,"failed refund write preserves equipped trim");
            Restore(new StoreProof(silk.Id,"sky",true));
            p=ExpeditionProfile.Load();
            Expect(result==StoreOutcome.Refunded && !p.HasSilk && p.Village.Trim==0 && !p.WearTrim(GuildLife.StarrySilk),"refund fallback");
            Restore(silkProof);
            Expect(!p.HasSilk && p.Wallet.Equals(start),"cosmetic refund replay and wallet");
            p.Village.Unlock(3);
            Expect(p.WearTrim(3),"free trim");
            Restore(new StoreProof(silk.Id,"new-silk"));
            Restore(new StoreProof(silk.Id,"new-silk",true));
            Expect(p.Village.Trim==3 && p.Village.Owned(3) && !p.HasSilk,"preserve unrelated free trim");
            Console.WriteLine("PASS store gates, quotes, offline, timeout, cancellation, double tap, callbacks, cosmetic equip and refund");

            Begin(pass,pass.Quote(shop,p));
            shop.Finish(null);
            p=ExpeditionProfile.Load();
            Expect(p.StorePending && !RewardedAds.AdFree,"unverified order never grants");
            StoreBridge.PassSalesEnabled=false;
            RewardedAds.Provider=null;
            Restore(passProof);
            p=ExpeditionProfile.Load();
            Expect(!p.StorePending && p.HasPass && RewardedAds.AdFree,"restore after restart while new sales are disabled");
            RewardedAds.Provider=ads;
            Expect(p.HasPass && RewardedAds.AdFree && pass.Quote(shop,p)==null,"pass survives reload");
            Restore(new StoreProof(pass.Id,"replacement"),new StoreProof(pass.Id,"movie",true));
            Expect(p.HasPass && RewardedAds.AdFree,"second pass survives refund");
            Restore(new StoreProof(pass.Id,"replacement",true),passProof);
            p=ExpeditionProfile.Load();
            Expect(!p.HasPass && !RewardedAds.AdFree,"last refund persists");
            string[] invalid={null," ","",new string('x',257)};
            foreach(string id in invalid)Expect(!p.Apply(new StoreProof(silk.Id,id)),"invalid transaction id");
            int acks=shop.Acks;
            Restore(new StoreProof(StoreBridge.Forge,"sky"),new StoreProof(silk.Id,"conflict"),new StoreProof(pass.Id,"conflict"));
            Expect(result==StoreOutcome.Retry && shop.Acks==acks && !p.HasSilk && !p.HasPass && p.Wallet.Equals(start),"cross-product replay");
            var forge=new StoreProof(StoreBridge.Forge,"deferred");
            Restore(forge,new StoreProof(forge.Product,forge.Transaction,true));
            Restore(new StoreProof(StoreBridge.Forge,"early",true));
            Restore(forge,new StoreProof(StoreBridge.Forge,"early"));
            Expect(p.Wallet.Equals(start),"refund before delivery");
            forge=new StoreProof(StoreBridge.Forge,"paid");
            acks=shop.Acks;
            PlayerPrefs.RejectWrite=true;
            Restore(forge);
            PlayerPrefs.RejectWrite=false;
            Expect(result==StoreOutcome.Retry && shop.Acks==acks && p.Wallet.Equals(start),"failed save is not acknowledged");
            shop.FailAck=true;
            Restore(forge);
            p=ExpeditionProfile.Load();
            Expect(result==StoreOutcome.Retry && p.Gold==start.Gold+750 && shop.Acks==acks,"durable before acknowledgement");
            shop.FailAck=false;
            Restore(forge,forge);
            Expect(result==StoreOutcome.Unchanged && shop.Acks==acks+1 && p.Gold==start.Gold+750,"redelivery after acknowledgement failure");
            Restore(new StoreProof(forge.Product,forge.Transaction,true),new StoreProof(forge.Product,"new"));
            Expect(p.Gold==start.Gold+1500 && p.Stones==start.Stones+54 && p.Keys==start.Keys,"no debt, new transaction");
            p.GrantAdBonus(int.MaxValue,0,0);
            acks=shop.Acks;
            Restore(new StoreProof(StoreBridge.Forge,"no-space"));
            Expect(result==StoreOutcome.Retry && shop.Acks==acks && p.Gold==int.MaxValue,"overflow leaves order pending");
            Console.WriteLine("PASS pass launch gates, restart, restore, stale flags, conflicts, early refunds, failed save, lost acknowledgement and replay");
        }
        internal static void Run()
        {
            PlayerPrefs.StartTest();
            Shapes();CampAndDraft();RetryFromCamp();Settlement();Receipts();TripRewards();TownGrowth();StoreTransactions();
        }
    }
}
