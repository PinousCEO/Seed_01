using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    internal static class StatusCheck
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException(reason);
        }

        static void FrozenIntent()
        {
            var b=new BellBattle(0,125);
            b.foes.Clear();
            var f=new Foe{x=2,y=0,hp=100,maxHp=100,kind=1,clock=1,frozen=1};
            b.foes.Add(f);
            Check(b.NextIntent(f)==Intent.Halt,"frozen breach");
            f.y=2;
            Check(b.NextIntent(f)==Intent.Halt,"frozen shot");
            b.StartTurn();
            b.EndTurn().GetAwaiter().GetResult();
            Check(f.y==2 && f.clock==1 && f.frozen==0 && b.NextIntent(f)==Intent.Shoot,"thaw and resume");

            // The first guardian's tide runs on its own schedule, even while frozen.
            b.room=b.RoundLimit-1;
            b.NextRoom();
            b.turn=2;
            b.FeaturedFoe.frozen=1;
            Check(b.TideDue && b.NextIntent(b.FeaturedFoe)==Intent.Cast,"hidden guardian cast");
        }

        static void Peel()
        {
            var p=ExpeditionProfile.ProgressKit(2);
            var pet=GuildCollection.Data.pets.First(x=>x.effect=="Peel" && !x.reserve);
            ((List<int>)p.Pets)[0]=pet.id;
            p.Town.formation[0]=pet.id+1;
            var b=new BellBattle(p.Equipped,126,profile:p);
            var front=new Foe{x=1,y=2,hp=100,maxHp=100,frozen=2*pet.period};
            var rear=new Foe{x=1,y=3,hp=100,maxHp=100,frozen=2*pet.period};
            int peels=0;
            b.PresentCue=(cue,look,cells)=>{
                if(cue==BattleCue.Peel){
                    Check(look==pet.id+1 && cells.Single()==rear.Cell,"incorrect armor target");
                    peels++;
                }
                return Task.CompletedTask;
            };
            for(int i=1;i<=2*pet.period;i++){
                b.foes.Clear();
                b.foes.Add(front);
                b.foes.Add(rear);
                b.StartTurn();
                b.EndTurn().GetAwaiter().GetResult();
                if(i==pet.period){
                    Check(peels==0 && b.PetActivations.Count==0,"armorless pet activation");
                    front.armor=1;
                    rear.armor=20;
                }
            }
            Check(peels==1 && b.PetActivations.Single().id==pet.id && front.armor==1 && rear.armor<20,
                "pet missed its next armor target");
        }

        static RuneMatch Match(int color)=>new RuneMatch{color=color,origin=1,horizontal=true,natural=3,cells={0,1,2}};

        static void EmptyCores()
        {
            foreach(int owner in new[]{1,4}){
                var b=new BellBattle(owner,168,party:new[]{owner});
                b.StartTurn();
                b.foes.Clear();
                Array.Fill(b.board.runes,new Rune(0));
                for(int i=0;i<5;i++)b.board.runes[i]=new Rune(owner);
                b.board.runes[0].essence=true;b.board.runes[0].owner=owner;
                b.board.runes[3].engraved=true;b.board.runes[3].power=RunePower.Row;
                int casts=0,alerts=0;
                b.HeroSkillActivated+=id=>casts++;
                b.PresentHeroSkill=async(cell,cells,extra,land)=>{alerts++;await land(-1);};
                b.Resolve(new List<RuneMatch>{Match(owner)}).GetAwaiter().GetResult();
                Check(b.board.runes[3].power==RunePower.Row,"overwrote a powered gem");
                if(owner==4)Check(casts==1 && alerts==1 && b.shield>0,"light lost its ward");
                else Check(casts==0 && alerts==0 && b.board.runes[4].essence && b.board.runes[4].owner==owner,
                    "empty attack did not return to a plain gem");
            }
        }

        static void DraftAtFinish()
        {
            foreach(bool poison in new[]{false,true}){
                var b=new BellBattle(0,219);
                b.room=b.RoundLimit-1;b.NextRoom();b.StartTurn();
                var boss=b.FeaturedFoe;
                boss.hp=1;boss.armor=0;
                if(poison)boss.poison=1;
                else b.SpellContact(boss,Match(0)).GetAwaiter().GetResult();
                if(!poison)Check(b.rewards==0 && b.OfferRewards().Count==0,"pre-end draft");
                b.EndTurn().GetAwaiter().GetResult();
                Check(b.victory && b.Level>1 && b.rewards==0 && b.OfferRewards().Count==0,"post-end draft");
            }
            var p=ExpeditionProfile.ProgressKit(12);
            var last=new BellBattle(p.Equipped,225,party:p.Party,profile:p);
            last.room=last.RoundLimit-1;last.NextRoom();last.StartTurn();
            for(int i=0;i<20;i++){
                var offers=last.OfferRewards();
                Check(offers.Count>0,"blocked a live boss draft");
                if(i==0)Check(last.Redraw(offers,-1,-1),"blocked a live boss redraw");
                Check(offers.All(id=>BellCodex.Augments[id].Trigger!=AugmentTrigger.OpeningTurn && id!=92 && id!=95),
                    "offered a first-turn card in the last room");
                last.AcquireAugment(offers[0]);
            }
        }

        static void AcrossRooms()
        {
            var b=new BellBattle(0,381);
            b.AcquireAugment(101);b.AcquireAugment(102);b.AcquireAugment(54);
            for(int i=0;i<2;i++){b.StartTurn();b.NextRoom();}
            b.hp=40;
            foreach(var f in b.foes){f.hp=f.maxHp=500;f.frozen=1;}
            var effects=new List<BattleEffect>();
            b.EffectResolved+=effects.Add;
            b.StartTurn();b.BeginCascade();
            Check(b.turn==1 && b.ExpeditionTurn==3 && b.AugmentAttackPercent>0,"lost third-turn bonus");
            b.FinishVolley(Match(3),new List<Foe>(),false).GetAwaiter().GetResult();
            b.EndTurn().GetAwaiter().GetResult();
            foreach(int id in new[]{54,101,102})Check(effects.Count(e=>e.Kind==EffectKind.Augment && e.Id==id)==1,"third turn "+id);
            b.StartTurn();
            Check(b.AugmentAttackPercent==0,"attack bonus lasted beyond turn three");
            var breaker=new BellBattle(0,612);
            breaker.AcquireAugment(25);breaker.StartTurn();breaker.BeginCascade();
            int shots=0;
            breaker.AugmentActivated+=id=>shots++;
            foreach(var f in breaker.foes)f.armor=0;
            void Fire()=>breaker.FinishVolley(Match(3),new List<Foe>(),false).GetAwaiter().GetResult();
            Fire();Check(shots==0,"wasted armor shot");
            breaker.foes[0].armor=10;
            Fire();Check(shots==1 && breaker.foes[0].armor<10,"valid armor shot already spent");
        }

        internal static void Run()
        {
            FrozenIntent();
            Peel();
            EmptyCores();
            DraftAtFinish();
            AcrossRooms();
            Console.WriteLine("PASS frozen intent, guardian cast priority and pet armor targeting");
            Console.WriteLine("PASS empty cores, light ward, direct and delayed victory, final offers, three-turn cycle and armor shots");
        }
    }
}
