using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    public sealed partial class ExpeditionProfile
    {
        internal GearItem TestItem(int id,int tier)=>Add(id,tier,tier*2);
    }

    static class EffectCheck
    {
        static void Expect(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }

        static void CheckRoom(BellBattle b)
        {
            string at=$"{b.Region}/{b.Dungeon}/{b.DungeonStage}/{b.room}";
            Expect(b.foes.Count>0 && b.board.HasMove() && b.board.Matches().Count==0,"opening "+at);
            var used=new HashSet<int>();
            Expect(b.foes.Count+b.Remaining<=32 && b.foes.Select(f=>f.dropIndex).OrderBy(n=>n)
                .SequenceEqual(Enumerable.Range(0,b.foes.Count)),"loot indices "+at);
            foreach(var f in b.foes){
                Expect(f.hp>0 && f.hp==f.maxHp && f.x>=0 && f.x+f.size<=BellBattle.Columns &&
                    f.y>=0 && f.y+f.size<=BellBattle.Rows,"spawn "+at);
                for(int y=0;y<f.size;y++)for(int x=0;x<f.size;x++)
                    Expect(used.Add(f.Cell+x+y*BellBattle.Columns),"overlap "+at);
            }
            Expect(b.FinalRound==(b.FeaturedFoe?.kind==3),"guardian "+at);
            if(b.Dungeon==0){
                var room=RegionalEncounter.Get(b.Region,b.room);
                Expect(room.LeaderKind==(b.FeaturedFoe?.kind??-1),"leader "+at);
                Expect(room.ReserveCount==0 || room.Interval>0,"arrival clock "+at);
                Expect(room.Lanes.Count(x=>x>=0)+(b.FinalRound?1:0)==b.foes.Count,"lost escort "+at);
            }
        }
        static string Lineup(BellBattle b)=>string.Join("|",b.foes.Select(f=>$"{f.species}/{f.Cell}/{f.hp}/{f.armor}/{b.BreachOf(f)}"));
        static void Stages()
        {
            int rooms=0,lessons=0,dungeons=0;
            for(int r=0;r<RaidCodex.Routes.Length;r++){
                var b=new BellBattle(0,357,startRoute:r);
                do{
                    CheckRoom(b);rooms++;
                    if(b.FinalRound)break;
                    b.NextRoom();
                }while(true);
            }
            DungeonChallengeRegression.CheckStages();
            for(int m=1;m<=DungeonChallenge.Count;m++)for(int stage=1;stage<=DungeonChallenge.Limit(m);stage++){
                var a=new BellBattle(0,411,startRoute:0,dungeon:m,dungeonStage:stage);
                var z=new BellBattle(0,411,startRoute:19,dungeon:m,dungeonStage:stage);
                dungeons++;
                do{
                    CheckRoom(a);CheckRoom(z);lessons++;
                    Expect(a.Warning==z.Warning && Lineup(a)==Lineup(z) && a.Remaining==z.Remaining,"unstable "+m+"/"+stage);
                    if(a.FinalRound)break;
                    a.NextRoom();z.NextRoom();
                }while(true);
            }
            Console.WriteLine($"PASS {rooms} story rooms, {dungeons} stages, {lessons} dungeon rooms including chapter switch, objective inputs and legal hints");
        }
        static RuneMatch Match(BellBattle b,int element,int count)
        {
            var m=new RuneMatch{origin=13,color=element,horizontal=true,natural=count};
            for(int i=12;i<12+count;i++){
                b.board.runes[i]=new Rune(element);m.cells.Add(i);
            }
            return m;
        }
        static void Cast(BellBattle b,RuneMatch m)=>b.FinishVolley(m,b.foes.ToList(),false).GetAwaiter().GetResult();
        static void Augment(int id,int size)
        {
            var b=new BellBattle(0,345);
            var a=BellCodex.Augments[id];
            string tag=$"{id}/{size} {a.Name}";
            if(a.Trigger==AugmentTrigger.Boss || a.Trigger==AugmentTrigger.Crowd){b.room=b.RoundLimit-1;b.NextRoom();}
            foreach(var f in b.foes){
                f.armor=a.Action==AugmentAction.Break?500:0;f.hp=f.maxHp=5000;
            }
            var events=new List<BattleEffect>();
            b.EffectResolved+=events.Add;
            b.AcquireAugment(id);b.AcquireAugment(id);
            Expect(b.cards.Count==1,"duplicate "+tag);
            if(id==98 || id==99){
                Expect(id==98?b.AttackPower==12:b.HealthLimit==120 && b.hp==120,"stat "+tag);
                return;
            }
            if(a.Trigger==AugmentTrigger.Wounded || id==93 || id==96)b.hp=35;
            else if(id!=97)b.hp=70;
            if(a.Trigger==AugmentTrigger.Guarded)b.shield=5;
            if(a.Trigger==AugmentTrigger.ThirdTurn || id==101 || id==102){b.StartTurn();b.StartTurn();}
            b.StartTurn();b.BeginCascade();
            if(a.Trigger==AugmentTrigger.Cascade || id==94)b.BeginCascade();
            int before=b.foes.Sum(f=>f.hp),armor=b.foes.Sum(f=>f.armor);
            Cast(b,Match(b,1,size));
            if(id==96 || id==102)b.EndTurn().GetAwaiter().GetResult();
            if(a.Trigger==AugmentTrigger.Four && size<4){
                Expect(events.Count==0,"short match fired "+tag);return;
            }
            Expect(events.Count==1 && events[0].Id==id && events[0].Kind==EffectKind.Augment,"missing or duplicate "+tag);
            var e=events[0];
            Expect(e.Damage==before-b.foes.Sum(f=>f.hp) && e.Armor==armor-b.foes.Sum(f=>f.armor),"net damage "+tag);
            if(e.Shield>0 || a.Action==AugmentAction.Heal || id==96 || id==102)
                Expect(e.Shield+e.Heal==b.ScaleHealth(a.PowerAt(size)),"restoration "+tag);
            if(e.Bonus!=0)Expect(e.Bonus==a.Percent,"bonus "+tag);
            if(a.Once){Cast(b,Match(b,1,size));Expect(events.Count==1,"once per turn "+tag);}
        }
        static void Items()
        {
            int weapons=0,accessories=0;
            var prototypes=new HashSet<int>();
            var p=ExpeditionProfile.ProgressKit(5);
            for(int id=0;id<EquipmentCodex.Count;id++){
                var g=p.TestItem(id,EquipmentCodex.MaxTier);
                var estimate=p.PreviewEquip(g);
                Expect(p.Equip(g) && estimate.attack==p.Attack(0) && estimate.health==p.StartingGateHealth &&
                    estimate.pieces==p.InSet(TownBook.Set(id)) && p.PreviewEquip(g)==estimate,"equipment preview "+id);
                if(EquipmentCodex.IsAccessory(id)){accessories++;continue;}
                int owner=EquipmentCodex.Prototype(id),element=RaidCodex.Element(owner);
                weapons++;prototypes.Add(owner);
                var b=new BellBattle(owner,513,party:new[]{owner},profile:p);
                var log=new List<BattleEffect>();
                b.EffectResolved+=log.Add;
                foreach(var f in b.foes)f.hp=f.maxHp=10000;
                b.StartTurn();b.BeginCascade();
                Expect(b.HasWeapon(owner) && b.cards.Count==0,"equipment independent of draft "+id);
                Cast(b,Match(b,(element+1)%5,3));
                Expect(log.Count==0,"wrong color "+id);
                var match=Match(b,element,3);
                Cast(b,match);
                Expect(log.Count==1 && log[0].Id==owner && log[0].Kind==EffectKind.Weapon &&
                    log[0].Damage==b.Points && b.Points>0,"weapon "+id);
                int prior=b.Points;
                b.board.runes[13]=new Rune(element){essence=true,owner=owner};
                b.Resolve(new List<RuneMatch>{match}).GetAwaiter().GetResult();
                Expect(log.Any(e=>e.Id==owner && e.Kind==EffectKind.Essence && e.Damage==b.Points-prior && e.Damage>0),"essence "+id);
            }
            Console.WriteLine($"PASS {weapons} weapons ({prototypes.Count} prototypes), equipped without a pick and wrong color, spell and essence, {accessories} accessories, swaps and set bonuses");
        }
        internal static void Run()
        {
            RewardCheck.UseMemorySave();
            Stages();
            for(int id=0;id<BellCodex.Augments.Length;id++)for(int size=3;size<=5;size++)Augment(id,size);
            Console.WriteLine($"PASS {BellCodex.Augments.Length} augments x 3 match sizes");
            Items();
        }
    }
}
