#if UNITY_EDITOR || GUILD_NAVIGATION_QA
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace SevenBells
{
    internal static class WeaponSkillRegression
    {
#if UNITY_EDITOR
        [MenuItem("Seven Bells/검증/장착 스킬과 증강 분리")]
#endif
        public static void Run()
        {
            var starter=ExpeditionProfile.FromJson("");
            for(int mode=0;mode<=DungeonChallenge.Count;mode++)CheckOpening(starter,mode);
            for(int owner=0;owner<EquipmentCodex.ArchetypeCount;owner++)
                CheckWeapon(owner,owner%2==0?EquipmentCodex.SkillTier:EquipmentCodex.MaxTier);
            CheckWeapon(0,0);
            CheckWeapon(1,EquipmentCodex.SkillTier-1);
            CheckSpellPaths();
            CheckBottle();
            CheckSeedTransfer();
            CheckParty(starter);
            Debug.Log("PASS equipped casts: 9 modes, 5 colours, 50 equipped prototypes, rarity, augment-only picks, cascades, rounds and fresh runs");
        }

        static BellBattle Battle(ExpeditionProfile profile,int mode=0)
            =>new(profile.Equipped,3112,party:profile.Party,profile:profile,dungeon:mode,dungeonStage:1);

        static Foe Target(BellBattle b)
        {
            var foe=b.foes[0];b.foes.Clear();b.foes.Add(foe);
            foe.hp=foe.maxHp=10000;foe.armor=0;
            return foe;
        }

        static RuneMatch Match(BellBattle b,int colour,int count=3)
        {
            var m=new RuneMatch{origin=1,color=colour,horizontal=true};
            for(int i=0;i<count;i++){m.cells.Add(i);b.board.runes[i]=new Rune(colour);}
            return m;
        }

        static void ResolveVolley(BellBattle b,Foe foe,RuneMatch m)
        {
            b.BeginCascade();
            foreach(int cell in m.cells)b.SpellContact(foe,m).GetAwaiter().GetResult();
            b.FinishVolley(m,new List<Foe>{foe},false).GetAwaiter().GetResult();
            b.Resolve(new List<RuneMatch>{m}).GetAwaiter().GetResult();
        }

        static async Task Contacts(int[] cells,Func<int,Task> hit)
        {
            if(cells.Length==0)await hit(-1);
            for(int i=0;i<cells.Length;i++)await hit(i);
        }

        static void CheckSpellPaths()
        {
            Foe[] Cast(int spell,int gems,int[] health,int[] path,bool wax=false)
            {
                int owner=Enumerable.Range(0,EquipmentCodex.ArchetypeCount).Single(i=>RaidCodex.Starter(i)==spell);
                var b=new BellBattle(owner,3112,party:new[]{owner});
                // Species 0 is neutral to both lightning and light. Start after the gem hits.
                var line=health.Select((hp,i)=>new Foe{x=1,y=i+1,species=0,hp=hp,maxHp=hp}).ToArray();
                line[0].waxSeal=wax;
                b.foes.Clear();b.foes.AddRange(line);
                var targets=new List<int>();
                b.PresentSpell=(id,cells,hit)=>{targets.AddRange(cells);return Contacts(cells,hit);};
                b.StartTurn();b.BeginCascade();
                b.FinishVolley(Match(b,spell/10,gems),new List<Foe>{line[0]},false).GetAwaiter().GetResult();
                Check(targets.SequenceEqual(path.Select(i=>line[i].Cell)),"unexpected target order for spell "+spell);
                return line;
            }

            // The lightning school's extra arc is separate from the four gem bolts.
            Cast(20,4,new[]{100,100},new[]{0,1,0,1});
            // At 10 attack the sword deals 16 damage. Three kills leave exactly one point.
            var cut=Cast(46,3,new[]{5,5,5,100},new[]{0,1,2,3});
            Check(cut.Take(3).All(f=>f.hp==0) && cut[3].hp==99,"sword lost damage between targets");
            var stopped=Cast(46,3,new[]{14,100},new[]{0},wax:true);
            Check(stopped[0].hp==1 && !stopped[0].waxSeal && stopped[1].hp==100,"sword passed a surviving sealed foe");
        }

        static void CheckBottle()
        {
            const int spell=1;
            int owner=Enumerable.Range(0,EquipmentCodex.ArchetypeCount).Single(i=>RaidCodex.Starter(i)==spell);
            foreach(int size in new[]{1,2})
            foreach(int x in new[]{0,2}){
                var b=new BellBattle(owner,3112,party:new[]{owner});
                var foe=new Foe{x=x,y=x==0?BellBattle.Rows-size:4,size=size,hp=1000,maxHp=1000,clock=9,traitUsed=true};
                int tile=foe.Cell;
                b.foes.Clear();b.foes.Add(foe);
                int[] path=Array.Empty<int>(),lit=Array.Empty<int>();
                b.PresentCue=(cue,look,cells)=>{
                    if(cue==BattleCue.EmberScatter){
                        Check(b.fire.All(n=>n==0) && foe.burn==2 && foe.bottleBurn,"bottle flight before ignition");
                        path=cells;
                    }
                    if(cue==BattleCue.FireFloor){
                        Check(look==BellBattle.BottleLook,"bottle landing colour");
                        lit=cells;
                    }
                    return Task.CompletedTask;
                };
                b.StartTurn();b.BeginCascade();
                b.FinishVolley(Match(b,0),new List<Foe>{foe},false).GetAwaiter().GetResult();
                Check(RaidCodex.SpellMask(spell)==0x010 && path.Length==4 && path[0]==tile,"bottle direct hit");
                Check(lit.SequenceEqual(path.Skip(1)) && lit.Distinct().Count()==3,"bottle ember destinations");
                Check(lit.All(c=>c>=0 && c<BellBattle.Cells &&
                    Math.Max(Math.Abs(c%BellBattle.Columns-foe.x),Math.Abs(c/BellBattle.Columns-foe.y))==1),"bottle range");
                int tick=b.ScaleAttack(BellBattle.StatusPercent);
                for(int step=0;step<=3;step++){
                    Check(lit.All(c=>b.fire[c]==3-step) && b.fire.Sum()==3*(3-step),"bottle fire moved or spread");
                    Check(foe.burn==Math.Max(0,2-step),"bottle burn duration");
                    Check(foe.bottleBurn==(step<2) && lit.All(c=>b.bottleFire[c]==(step<3)),"bottle flame lifetime");
                    if(step==3)break;
                    if(step>0)b.StartTurn();
                    int hp=foe.hp;
                    bool onFire=lit.Any(c=>foe.Covers(c%BellBattle.Columns,c/BellBattle.Columns));
                    int expected=(onFire?tick:0)+(step<2?tick:0);
                    b.EndTurn().GetAwaiter().GetResult();
                    Check(hp-foe.hp==expected && foe.Cell==tile-(step+1)*BellBattle.Columns,"bottle floor vs carried burn");
                }
            }
        }

        static void CheckSeedTransfer()
        {
            var battle=new BellBattle(0,3112);
            Foe Add(int row,int hp,int turns=0,int hit=0)
            {
                var foe=new Foe{x=2,y=row,hp=hp,maxHp=hp,frozen=3,traitUsed=true,seed=turns,seedHit=hit};
                battle.foes.Add(foe);
                return foe;
            }
            void Advance()
            {
                battle.StartTurn();
                battle.EndTurn().GetAwaiter().GetResult();
            }
            battle.foes.Clear();
            var heir=Add(2,100);
            Add(3,1,2,7).poison=1;
            Advance();
            Check(heir.seed==1 && heir.seedHit==7,"transfer to a foe that already acted delayed the seed");
            Advance();
            Check(heir.seed==0 && heir.seedHit==0 && heir.hp==93,"transferred seed missed its bloom");

            battle.foes.Clear();
            var host=Add(2,100,1,7);
            Add(3,1,2,19);
            var bystander=Add(4,100);
            Advance();
            Check(host.seed==1 && host.seedHit==19 && bystander.hp==93,"inherited seed changed the current bloom");

            battle.foes.Clear();
            Add(2,1,2,19).x=3;
            Add(3,100,1,7);
            var next=Add(3,100);
            next.x=3;
            Advance();
            Check(next.seed==1 && next.seedHit==19 && next.hp==93,"seed counted twice after a transfer");
        }

        static void CheckOpening(ExpeditionProfile profile,int mode)
        {
            var b=Battle(profile,mode);var foe=Target(b);
            var spells=new List<int>();
            b.PresentSpell=(id,cells,hit)=>{spells.Add(id);return Contacts(cells,hit);};
            b.AugmentActivated+=id=>Check(false,"unpicked augment "+id);
            b.StartTurn();
            Check(b.OfferRewards().SequenceEqual(AugmentUnlocks.FirstDraft),"opening draft");
            for(int colour=0;colour<5;colour++)
            {
                spells.Clear();
                var expected=b.Party.Where(b.HasWeapon).Select(RaidCodex.Starter).Where(id=>id/10==colour);
                int hp=foe.hp;
                ResolveVolley(b,foe,Match(b,colour));
                Check(foe.hp<hp,"basic volley deals damage");
                Check(spells.SequenceEqual(expected),"first cast in mode "+mode+" colour "+colour);
            }
            Check(b.cards.Count==0,"equipment filled draft");
        }

        static void CheckWeapon(int owner,int tier)
        {
            var profile=ExpeditionProfile.FromJson("{\"revision\":5,\"gear\":[{\"uid\":1,\"id\":"+owner+",\"tier\":"+tier+"}]}");
            var b=Battle(profile);var foe=Target(b);int spell=RaidCodex.Starter(owner),colour=spell/10;
            var casts=new List<int>();int cores=0,changes=0,hits=0;
            b.PresentSpell=(id,cells,hit)=>{casts.Add(id);return Contacts(cells,hit);};
            b.PresentHeroSkill=async(source,cells,extra,hit)=>{
                Check(!extra && source==0 && cores==0 && cells.Length>0 && cells.All(c=>c==foe.Cell),"essence launch "+owner);
                int hp=foe.hp;
                await Contacts(cells,hit);
                Check(cores==1 && foe.hp<hp,"essence contact "+owner);
            };
            b.HeroSkillActivated+=id=>{Check(id==owner,"wrong essence owner");cores++;};
            b.PresentTransmutation=(cells,removed)=>{changes++;return Task.CompletedTask;};
            b.FoeStruck+=(f,element)=>{if(f.lastBaseSpellId==spell)hits++;};
            b.StartTurn();
            Check(b.HasWeapon(owner) && b.cards.Count==0,"equipped "+owner);
            Check(b.SkillReady(owner)==(tier>=EquipmentCodex.SkillTier),"rarity "+owner);
            ResolveVolley(b,foe,Match(b,(colour+1)%5));
            Check(casts.Count+cores+changes+hits==0,"different colour cast a weapon");
            var m=Match(b,colour);b.board.runes[0]=new Rune(colour){essence=true,owner=owner};
            ResolveVolley(b,foe,m);
            Check(casts.Count>0 && casts.All(id=>id==spell) && hits>0,"equipped weapon failed to hit: "+owner);
            Check(cores==(tier>=EquipmentCodex.SkillTier?1:0),"essence rarity: "+owner);
            if(owner==5)
            {
                Check(b.TryPinRune(1).GetAwaiter().GetResult() && b.pinUses==0,"equipped thread did not pin once");
                b.AcquireAugment(BellCodex.Sharpen);
                Check(b.pinUses==0,"stat card refilled a spent pin");
                b.NextRoom();
                Check(b.pinUses==1 && Battle(profile).pinUses==1,"pin did not follow room and expedition boundaries");
            }
        }

        static void CheckParty(ExpeditionProfile profile)
        {
            var b=Battle(profile);var foe=Target(b);b.StartTurn();
            b.AcquireAugment(b.OfferRewards().Single(c=>c==0));
            int missiles=0,landed=0,casts=0;
            b.AugmentActivated+=id=>{Check(id==0,"unpicked augment");missiles++;};
            b.AugmentLanded+=_=>landed++;
            b.PresentStarterAttack=(id,element,cells,detail)=>Task.CompletedTask;
            b.PresentSpell=(id,cells,hit)=>{casts++;return Contacts(cells,hit);};
            ResolveVolley(b,foe,Match(b,0));
            Check(missiles==1 && landed==1 && casts==b.Party.Count(id=>RaidCodex.Element(id)==0),"missile pick");
            var choices=b.OfferRewards();
            int keep=choices[0],drop=choices[2];
            Check(b.Redraw(choices,0,2) && choices[0]==keep && !choices.Contains(drop),"ban");
            Check(b.Redraw(choices,0,-1) && choices[0]==keep && !choices.Contains(drop),"pin");
            Check(!choices.Contains(0) && choices.All(id=>AugmentUnlocks.RequiredChapter(id)==0),"eligibility");
            int picked=b.Party.First(b.HasWeapon);
            b.NextRoom();foe=Target(b);b.StartTurn();casts=0;
            ResolveVolley(b,foe,Match(b,RaidCodex.Element(picked)));
            Check(casts>0,"equipment lost on next room");
            int previous=casts;var glass=Match(b,RaidCodex.Element(picked));glass.glass=true;
            foreach(int cell in glass.cells)b.board.runes[cell]=new Rune(glass.color){glass=true};
            ResolveVolley(b,foe,glass);Check(casts==previous && b.LastSpell==null,"glass counted as a weapon's colour");
            var fresh=Battle(profile);
            Check(fresh.Party.All(fresh.HasWeapon) && fresh.cards.Count==0,"loadout or augments on fresh run");
        }

#if UNITY_EDITOR
        [MenuItem("Seven Bells/검증/열린 증강 선택 화면")]
        static void InspectOpenDraft()=>VerifyDraft(UnityEngine.Object.FindFirstObjectByType<SevenBellsGame>());
#endif
        // Inspect the live UI without picking a card or using a reroll.
        internal static void VerifyDraft(SevenBellsGame game)
        {
            Check(game && game.progression.modal.activeInHierarchy && !game.progression.ShowingPick,"open the draft first");
            Canvas.ForceUpdateCanvases();
            var battle=game.Battle;
            var entries=game.progression.cards.Where(c=>c.button.gameObject.activeInHierarchy).ToList();
            var ids=entries.Select(c=>Array.IndexOf(BellCodex.Names,c.title.text)).ToList();
            Check(ids.Count>0 && ids.Distinct().Count()==ids.Count && ids.All(id=>id>=0 &&
                AugmentUnlocks.RequiredChapter(id)<=battle.AugmentProgress && !battle.cards.Contains(id) &&
                !battle.Banned.Contains(id)),"ineligible or duplicate draft");
            bool tools=!game.RankedRun && battle.CanReplace(ids);
            bool rolling=tools && battle.Rerolls>0 && !game.Removing;
            var safe=(RectTransform)game.progression.modal.transform;
            var corners=new Vector3[4];
            var bounds=safe.rect;
            void Inside(RectTransform box){
                box.GetWorldCorners(corners);
                foreach(var corner in corners){
                    Vector3 p=safe.InverseTransformPoint(corner);
                    Check(p.x>=bounds.xMin-1 && p.x<=bounds.xMax+1 && p.y>=bounds.yMin-1 && p.y<=bounds.yMax+1,box.name+" out of bounds");
                }
            }
            void Visible(string name,bool expected){
                var node=GameObject.Find(name);
                Check((node!=null)==expected,"unexpected button state "+name);
                if(node)Inside((RectTransform)node.transform);
            }
            Visible("DraftTool0",rolling);
            Visible("DraftTool2",tools && battle.Exiles>0);
            for(int i=0;i<entries.Count;i++){
                Inside(entries[i].frame.rectTransform);
                Check(entries[i].button.interactable && entries[i].relic.sprite==game.progression.IconFor(ids[i]),"art or input "+ids[i]);
                Visible("DraftLock"+i,rolling && entries.Count>1);
            }
        }

        static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    }
}
#endif
