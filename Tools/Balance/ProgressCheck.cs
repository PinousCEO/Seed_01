using System;
using System.Linq;
using UnityEngine;

namespace SevenBells
{
    static class ProgressCheck
    {
        static void Expect(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        internal static void Run()
        {
            CheckPrologue();
            RewardCheck.UseMemorySave();
            var p=ExpeditionProfile.FromJson("");
            int[] gates={103,105,108,112,115,120,205,210,220,310,320,410,510,610};
            int[] dungeons={0,108,115,220,210,310,410,510,610};
            Expect(JourneyGuide.Route.Length==gates.Length && p.NextLesson(true)==null,"initial guide");
            Expect(p.NextLesson(false)?.Feature==JourneyFeature.Gear && !p.CanEnterTrip(Trip.Tower),"initial access");
            Expect(!p.HasDungeon(-1) && !p.HasDungeon(0) && !p.HasDungeon(9) && !p.CanEnterDungeon(9,1),"unknown dungeon");
            int reached=0;
            for(int chapter=1;chapter<=6;chapter++){
                p.SelectRegion(chapter-1);
                int rooms=RaidCodex.Rounds(chapter-1);
                for(int room=1;room<=rooms;room++){
                    int at=100*chapter+room;
                    if(room==rooms){
                        p.CompleteGate(room,false);
                        Expect(p.Best(chapter-1)==room-1,"defeat unlocked boss "+at);
                    }
                    p.CompleteGate(room,room==rooms);
                    for(int i=0;i<gates.Length;i++)
                        Expect(p.HasAccess((JourneyFeature)i)==(at>=gates[i]),"bad feature "+i+" at "+at);
                    Expect(p.CanEnterTrip(Trip.Tower)==(at>=320),"tower "+at);
                    Expect(p.CanEnterTrip(Trip.Cache)==p.HasDungeon(BellBattle.TreasureRoute(p.Town.day).mode),"cache "+at);
                    for(int m=1;m<dungeons.Length;m++){
                        bool open=at>=dungeons[m];
                        Expect(p.CanEnterDungeon(m,1)==open && !p.CanEnterDungeon(m,2),"stage access "+m+" at "+at);
                        if(at==dungeons[m]-1){
                            string before=JsonUtility.ToJson(p);
                            p.DungeonReward(m);
                            Expect(!p.TrySweepDungeon(m) && p.SweepsLeft(m)==0,"early sweep "+m);
                            if(m==Belfry.Mode)Expect(!Belfry.Claim(p,1,0),"early bell reward");
                            Expect(JsonUtility.ToJson(p)==before,"early loot "+m);
                        }
                    }
                    if(!gates.Contains(at))continue;
                    p=ExpeditionProfile.Load();
                    var f=(JourneyFeature)reached++;
                    Expect(p.NextLesson(true)?.Feature==f,"lesson order "+at);
                    p.ReadLesson(f);
                    p=ExpeditionProfile.Load();
                    Expect(p.NextLesson(true)==null && !p.NeedsLesson(f),"lesson replay "+at);
                    if(at==103){
                        var g=p.InSlot(0);
                        int prior=EquipmentCodex.SpellPower(g,false);
                        Expect(p.Upgrade(g) && EquipmentCodex.SpellPower(g,false)-prior==5,"first upgrade");
                    }
                    if(at==120)Expect(p.EquippedAccessories.Count()==1,"first charm");
                }
            }
            Expect(reached==gates.Length && p.NextLesson(false)==null,"missing lesson");
            p.SelectRegion(0);
            Expect(p.HasAccess(JourneyFeature.Ferry),"backtracking lost access");
            for(int m=1;m<=8;m++){
                for(int stage=1;stage<=DungeonChallenge.Limit(m);stage++){
                    if(m==Belfry.Mode){
                        if(!Belfry.CanEnter)Belfry.AddPass(p);
                        int entries=Belfry.FreeLeft+Belfry.Passes;
                        Expect(!Belfry.Claim(p,stage+1,0) && Belfry.Best==stage-1 &&
                            Belfry.FreeLeft+Belfry.Passes==entries,"bell stage skip "+stage);
                        Expect(Belfry.Claim(p,stage,0) && Belfry.Best==stage &&
                            Belfry.FreeLeft+Belfry.Passes==entries-1,"bell stage "+stage);
                        continue;
                    }
                    p.DungeonReward(m,0,stage+1);
                    Expect(p.DungeonBest(m)==stage-1,"stage skip "+m);
                    p.DungeonReward(m,0,stage);
                    Expect(p.DungeonBest(m)==stage,"stage "+stage);
                }
                Expect(!p.CanEnterDungeon(m,DungeonChallenge.Limit(m)+1),"past final stage");
            }
            Console.WriteLine("PASS 14 unlocks on exact rooms, lessons, switch chapters, 8 dungeon gates and sequential rewards");
            RewardCheck.UseMemorySave();
            var old=ExpeditionProfile.FromJson("");
            old.InSlot(0).level=1;
            old.Town.plazaLevel=1;
            old.Town.draws=1;
            string legacy=JsonUtility.ToJson(old).Replace("\"revision\":6","\"revision\":5");
            var restored=ExpeditionProfile.FromJson(legacy);
            restored.SelectRegion(0);
            restored=ExpeditionProfile.Load();
            Expect(restored.HasAccess(JourneyFeature.Gear) && restored.HasAccess(JourneyFeature.Summon) &&
                restored.HasAccess(JourneyFeature.Construction) && !restored.HasAccess(JourneyFeature.Pets) &&
                !restored.HasDungeon(1) && restored.NextLesson(true)==null,"legacy migration");
            Console.WriteLine("PASS retained prior upgrades, construction and summons across reload");
            BellBattle.CheckBoundBell();
        }

        static void CheckPrologue()
        {
            RewardCheck.UseMemorySave();
            var fresh=ExpeditionProfile.Load(fromEntry:true);
            Expect(fresh.ProloguePending,"first login missed prologue");
            var resumed=ExpeditionProfile.Load(fromEntry:true);
            Expect(resumed.ProloguePending,"lost interrupted prologue");
            resumed.CompletePrologue();
            var returning=ExpeditionProfile.Load(fromEntry:true);
            Expect(!returning.ProloguePending && fresh.Gold==returning.Gold && fresh.Keys==returning.Keys &&
                fresh.Stones==returning.Stones && fresh.Party.SequenceEqual(returning.Party),"prologue persisted incorrectly");
            PlayerPrefs.RejectWrite=true;
            returning.CompletePrologue();

            RewardCheck.UseMemorySave();
            PlayerPrefs.SetString("SevenBells.Expedition.v1","{\"revision\":5}");
            Expect(!ExpeditionProfile.Load(fromEntry:true).ProloguePending,"existing player forced into prologue");
            RewardCheck.UseMemorySave();
            Expect(!ExpeditionProfile.Load().ProloguePending,"direct scene started prologue");
            Console.WriteLine("PASS prologue first login, interruption, completion, repeat, legacy, direct scene");
        }
    }

    public sealed partial class BellBattle
    {
        internal static void CheckBoundBell()
        {
            var b=new BellBattle(0,47110,dungeon:Belfry.Mode,dungeonStage:2);
            while(!b.FinalRound)b.NextRoom();
            b.AcquireAugment(87);
            var boss=b.FeaturedFoe;
            b.foes.RemoveAll(f=>f!=boss);
            boss.y=3;
            boss.rooted=true;
            b.Damage(boss,1000000).GetAwaiter().GetResult();
            if(boss.hp!=1 || !b.PuzzleObjectivePending)throw new Exception("missing ward");
            for(int turn=0;turn<20 && b.PuzzleObjectivePending;turn++){
                b.RefreshBellWard();
                int seal=Enumerable.Range(0,RuneBoard.Count).FirstOrDefault(b.RuneSealed,-1);
                if(seal<0)throw new Exception("no chains while rooted");
                var match=new RuneMatch{color=0};
                match.cells.Add(seal-RuneBoard.Width);
                b.BreakSeals(new System.Collections.Generic.List<RuneMatch>{match}).GetAwaiter().GetResult();
            }
            if(b.PuzzleObjectivePending || b.WardTolls<b.TollGoal)throw new Exception("stalled bell");
            Console.WriteLine("PASS bound Belfry guardian casts fresh seals until the final toll");
        }
    }
}
