using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    // Weapon spells. A spell is element*10 + slot, in RaidCodex.SpellNames order, and every one of the
    // fifty has its own rule: no slot means the same thing in two schools.
    //   fire      blasts, burns and leaves burning ground
    //   ice       delays, freezes and pushes back whatever is nearest the gate
    //   lightning jumps from foe to foe or falls at random
    //   nature    piles up poison, lays traps and drains
    //   light     shields, heals and judges
    public sealed partial class BellBattle
    {
        internal Func<int,int[],Func<int,Task>,Task> PresentSpell;
        bool enhancedThisTurn, keepWard;
        int blessUntil=-1, storm, stormHit;
        // Turn ends a thunderstorm will still strike at.
        public int Storm => storm;
        public string LastSpell {get; private set;}

        async Task InvokeSpells(RuneMatch m,Foe contact)
        {
            if(m.glass)return;
            foreach(int owner in Party)
            {
                if(!HasWeapon(owner))continue;
                int id=RaidCodex.Starter(owner), element=id/10;
                if(element!=m.color)continue;
                int power=WeaponPower(owner);
                bool support=owner>=18 && owner<30 && SupportReady(owner);
                var first=contact!=null && contact.hp>0 ? contact :
                    foes.OrderBy(f=>f.LaneGap(LaneForRune(m.origin))).ThenBy(f=>f.y).FirstOrDefault();
                if(first==null && element!=4)continue;
                var snap=new Snapshot(this);
                if(id%10==0 && first!=null)first=await Volley(id,m,first,power);
                else first=await CastSpell(id,first,power,baseSpellId:id);
                LastSpell=RaidCodex.SpellNames[id];
                if(support)await EnhanceSpell(owner,first);
                snap.Report(this,EffectKind.Weapon,owner);
            }
        }

        internal int WeaponPower(int owner)=>AttackBonus(owner)+(owner==18 && SupportReady(owner)?20:0);

        static int Gap(Foe a,Foe b)=>Math.Abs(a.x-b.x)+Math.Abs(a.y-b.y);
        // Inside the block of tiles around `c`, diagonals included.
        static bool Around(Foe c,Foe f)=>f.x<=c.x+c.size && c.x<=f.x+f.size && f.y<=c.y+c.size && c.y<=f.y+f.size;
        bool Delayed(Foe f)=>f.slowTurn==turn || f.rooted || f.frozen>0;
        bool Leads(Foe f)=>f.kind>=3 || f==FeaturedFoe;
        // The most one hit of `amount` can take from a foe, so that shots are not spent on the fallen.
        int Ceiling(Foe foe,int amount,int element)
        {
            int ceiling=foe.petMark>0?Percent(amount,120):amount;
            if(TripMode==Trip.Tower && Rule==2)ceiling=Percent(ceiling,element==RaidCodex.Weakness(foe.species)?150:80);
            if(element==RaidCodex.Weakness(foe.species))ceiling=Percent(ceiling,100+WeaknessPercent);
            return Math.Max(1,ceiling);
        }

        // The starting spell of each school: one shot per gem of its colour. Fire scatters them, ice
        // spends them on whoever is nearest the gate, lightning hops from foe to foe, nature piles
        // them onto one foe and light finishes the weakest first.
        async Task<Foe> Volley(int id,RuneMatch match,Foe contact,int power)
        {
            int element=id/10;
            int remaining=match.cells.Count(i=>!board.runes[i].star && board.runes[i].color==element);
            int damage=ScaleAttack(RaidCodex.HitPercent(id,power));
            Foe first=null,last=null;
            var touched=new HashSet<Foe>();
            while(remaining>0 && foes.Count>0)
            {
                var wave=VolleyWave(element,ref remaining,damage,contact,ref last,touched);
                await LandSpell(id,wave,first==null,baseSpellId:id);
                if(first!=null)continue;
                first=wave[0].foe;
                if(element==2)await Arc(first,id);
            }
            return first;
        }

        // Reserves only hits a target can receive. Armor or resists may leave survivors for a later wave.
        (Foe foe,int amount)[] VolleyWave(int element,ref int remaining,int damage,Foe contact,ref Foe last,HashSet<Foe> touched)
        {
            var slots=new List<(Foe foe,int hits)>(foes.Count);
            foreach(var foe in foes)slots.Add((foe,1+(foe.hp+foe.armor-1)/Ceiling(foe,damage,element)));
            var wave=new List<(Foe foe,int amount)>(remaining);
            while(remaining>0 && slots.Count>0)
            {
                int index=VolleyPick(element,slots,contact,last,touched);
                var slot=slots[index];
                wave.Add((slot.foe,damage));
                last=slot.foe;touched.Add(last);
                if(slot.hits==1)slots.RemoveAt(index);
                else slots[index]=(slot.foe,slot.hits-1);
                remaining--;
            }
            return wave.ToArray();
        }

        int VolleyPick(int element,List<(Foe foe,int hits)> slots,Foe contact,Foe last,HashSet<Foe> touched)
        {
            int Lowest(Func<Foe,long> key)
            {
                int best=0;long low=long.MaxValue;
                for(int i=0;i<slots.Count;i++){long k=key(slots[i].foe);if(k<low){low=k;best=i;}}
                return best;
            }
            long Near(Foe from,Foe f)=>from==null?f.y*10+f.x:f==from?-1:Gap(from,f)*100L+f.y*10+f.x;
            switch(element){
                case 1:return Lowest(f=>f.y*10+f.x);
                case 2:
                    if(last==null)return Lowest(f=>Near(contact,f));
                    if(slots.All(s=>touched.Contains(s.foe))){
                        touched.Clear();
                        if(slots.Count>1)touched.Add(last);
                    }
                    return Lowest(f=>(touched.Contains(f)?100000:0)+Gap(last,f)*100L+f.y*10+f.x);
                case 3:return Lowest(f=>Near(contact,f));
                case 4:return Lowest(f=>f.hp*100L+f.y*10+f.x);
                default:return random.Next(slots.Count);
            }
        }

        // Every lightning spell arcs once more, from its first target to the foe nearest it.
        async Task Arc(Foe lead,int baseSpellId)
        {
            var arc=foes.Where(f=>f!=lead).OrderBy(f=>Gap(lead,f)).ThenBy(f=>f.y).FirstOrDefault();
            if(arc!=null)await Cue(BattleCue.Arc,lead.Cell,arc.Cell);
            await DealDamage(arc,ScaleAttack(40),2,poisonKill:false,baseSpellId:baseSpellId);
        }

        // Casts a spell at `first`, the foe the match reached. Many spells choose other foes from there.
        async Task<Foe> CastSpell(int id,Foe first,int power,int baseSpellId=-1,int sourceRune=-1,bool extraEssence=false)
        {
            if(first==null || first.hp<=0 || !foes.Contains(first))first=foes.OrderBy(f=>f.y).ThenBy(f=>f.x).FirstOrDefault();
            var hits=Array.Empty<(Foe foe,int amount)>();
            if(first!=null && id%10==0)
            {
                // A starting spell cast from an essence is a short volley of its own.
                int shots=RaidCodex.EssenceShots;Foe last=null;
                hits=VolleyWave(id/10,ref shots,ScaleAttack(RaidCodex.HitPercent(id,power)),first,ref last,new HashSet<Foe>());
            }
            else if(first!=null)hits=SpellHits(id,first,power);
            int dealt=await LandSpell(id,hits,true,baseSpellId,sourceRune,extraEssence);
            await Aftermath(id,first,hits,power,dealt);
            if(hits.Length>0 && id/10==2)await Arc(hits[0].foe,baseSpellId);
            return hits.Length>0?hits[0].foe:null;
        }

        // The order lightning travels in: always to the nearest foe it has not touched yet.
        List<Foe> ChainFrom(Foe first,int limit)
        {
            var path=new List<Foe>{first};
            while(path.Count<limit)
            {
                var at=path[path.Count-1];
                var next=foes.Where(f=>!path.Contains(f)).OrderBy(f=>Gap(at,f)).ThenBy(f=>f.y).ThenBy(f=>f.x).FirstOrDefault();
                if(next==null)break;
                path.Add(next);
            }
            return path;
        }

        // Strikes that fall at random. One foe can be struck twice, but not after it would have fallen.
        List<Foe> Strikes(int count,int amount,int element)
        {
            var slots=new List<(Foe foe,int hits)>(foes.Count);
            foreach(var foe in foes)slots.Add((foe,1+(foe.hp+foe.armor-1)/Ceiling(foe,amount,element)));
            var picks=new List<Foe>(count);
            while(picks.Count<count && slots.Count>0)
            {
                int index=random.Next(slots.Count);
                var slot=slots[index];
                picks.Add(slot.foe);
                if(slot.hits==1)slots.RemoveAt(index);
                else slots[index]=(slot.foe,slot.hits-1);
            }
            return picks;
        }

        // Whom a spell hits, in the order it reaches them, and for how much.
        (Foe foe,int amount)[] SpellHits(int id,Foe first,int power)
        {
            int hit=ScaleAttack(RaidCodex.HitPercent(id,power));
            int side=ScaleAttack(RaidCodex.SidePercent(id,power));
            int Plus(int points)=>ScaleAttack(Math.Max(10,RaidCodex.HitPercent(id,power)+points));
            (Foe foe,int amount)[] Each(IEnumerable<Foe> targets)=>targets.Select(f=>(f,hit)).ToArray();
            (Foe foe,int amount)[] One(Foe f,int amount)=>new[]{(f,amount)};
            IEnumerable<Foe> FrontFirst()=>foes.OrderBy(f=>f.y).ThenBy(f=>f.x);
            IEnumerable<Foe> Nearest()=>foes.OrderBy(f=>Gap(first,f)).ThenBy(f=>f.y).ThenBy(f=>f.x);
            bool InRow(Foe f,int row)=>f.y<=row && row<f.y+f.size;
            int frontRow=foes.Min(f=>f.y);
            switch(id)
            {
                // ---- fire ----
                case 2:{    // meteor: lands where the most foes stand together
                    var centre=foes.OrderByDescending(f=>foes.Count(n=>Around(f,n))).ThenByDescending(f=>f.hp).ThenBy(f=>f.y).ThenBy(f=>f.x).First();
                    return One(centre,hit).Concat(foes.Where(n=>n!=centre && Around(centre,n))
                        .OrderBy(n=>Gap(centre,n)).ThenBy(n=>n.y).ThenBy(n=>n.x).Select(n=>(n,side))).ToArray();
                }
                case 3:{    // flamethrower: the lead and the fan of three tiles behind it
                    int row=first.y+first.size;
                    return Each(Nearest().Where(f=>f==first || InRow(f,row) && f.x<=first.x+first.size && first.x-1<f.x+f.size));
                }
                case 4:return Each(Nearest().Where(f=>f==first || TouchesSide(first,f)));
                case 7:return Each(FrontFirst().Where(f=>InRow(f,frontRow)));
                case 8:return Each(Nearest().Where(f=>Around(first,f)));
                case 9:return Each(Nearest());
                // ---- ice ----
                case 11:return Each(FrontFirst().Take(2));
                case 13:case 18:return Each(Nearest().Where(f=>f.LaneGap(first.x)==0));
                case 14:return Each(FrontFirst().Where(f=>f.y<=frontRow+1));
                case 15:return Each(Enumerable.Range(0,Columns)
                    .Select(x=>foes.Where(f=>f.LaneGap(x)==0).OrderBy(f=>f.y).FirstOrDefault()).Where(f=>f!=null).Distinct());
                case 16:{
                    var target=foes.OrderBy(f=>f.y).ThenBy(f=>f.hp).ThenBy(f=>f.x).First();
                    return One(target,Delayed(target)?Plus(RaidCodex.GlacierBonus):hit);
                }
                case 17:return Each(FrontFirst().Where(f=>InRow(f,frontRow)));
                case 19:return Each(FrontFirst());
                // ---- lightning ----
                case 21:{   // A fork with no other foe to seek falls back on the first if it survives.
                    var forks=Nearest().Where(f=>f!=first).Take(2).ToList();
                    // Empty forks return only while the first foe can still take the hit.
                    if(forks.Count<2){
                        int left=first.hp+first.armor-IncomingDamage(first,hit,2);
                        bool guarded=FinalRound && first.kind==3 && PuzzleObjectivePending;
                        while(forks.Count<2 && (guarded || left>0)){
                            forks.Add(first);
                            left-=Ceiling(first,side,2);
                        }
                    }
                    return One(first,hit).Concat(forks.Select(f=>(f,side))).ToArray();
                }
                // conduction: the current runs along the whole row and the whole column through the lead
                case 23:return Each(Nearest().Where(f=>f==first || f.LaneGap(first.x)==0 || InRow(f,first.y)));
                case 24:return Each(Strikes(RaidCodex.BoltCount,hit,2));
                case 25:return ChainFrom(first,RaidCodex.ChainLength).Select((f,i)=>(f,Plus(-RaidCodex.ChainStep*i))).ToArray();
                case 26:return One(first,Plus(RaidCodex.ChargeStep*Math.Min(RaidCodex.ChargeLimit,Math.Max(0,combo-1))));
                case 27:{   // whoever is closest to shooting, summoning or armouring an ally
                    var target=foes.Where(f=>f.kind==1 || f.kind==2 || f.kind==4).OrderBy(f=>f.clock).ThenBy(f=>f.y).ThenBy(f=>f.x).FirstOrDefault()
                        ?? FrontFirst().First();
                    return One(target,hit);
                }
                case 28:{   // chain storm: the bolt keeps bouncing, to whoever it has struck least and then nearest
                    var path=new List<Foe>{first};
                    int bounces=foes.Count>1?RaidCodex.StormBounces:2;
                    bool Alive(Foe f)
                    {
                        int n=path.Count(p=>p==f);
                        return n==0 || (FinalRound && f.kind==3 && PuzzleObjectivePending) ||
                            f.hp+f.armor>IncomingDamage(f,hit,2)+(n-1)*Ceiling(f,hit,2);
                    }
                    while(path.Count<bounces)
                    {
                        var at=path[path.Count-1];
                        var next=foes.Where(f=>f!=at && Alive(f)).OrderBy(f=>path.Count(p=>p==f)).ThenBy(f=>Gap(at,f)).ThenBy(f=>f.y).ThenBy(f=>f.x).FirstOrDefault();
                        if(next==null){
                            if(!Alive(at) || (path.Count>1 && path[path.Count-2]==at))break;
                            next=at;
                        }
                        path.Add(next);
                    }
                    return Each(path);
                }
                case 29:return Each(Strikes(RaidCodex.StormBolts,hit,2));
                // ---- nature ----
                case 35:return One(first,first.poison>0?Plus(RaidCodex.VenomBonus):hit);
                case 36:{
                    int back=foes.Max(f=>f.y+f.size-1);
                    var row=Nearest().Where(f=>InRow(f,back)).ToArray();
                    // The cloud expands from the first target in the back row.
                    var centre=row[0];
                    return Each(row.OrderBy(f=>Math.Abs((2*f.x+f.size)-(2*centre.x+centre.size))));
                }
                case 37:return One(FrontFirst().First(),hit);
                case 38:return Each(foes.OrderBy(f=>f.poison>0?1:0).ThenBy(f=>Gap(first,f)).ThenBy(f=>f.y).ThenBy(f=>f.x).Take(RaidCodex.PetalCount));
                case 39:return Nearest().Select(f=>(f,Plus(RaidCodex.WrathStep*Math.Min(RaidCodex.WrathLimit,f.poison)))).ToArray();
                // ---- light ----
                case 42:return One(foes.OrderByDescending(f=>f.hp).ThenBy(f=>f.y).ThenBy(f=>f.x).First(),hit);
                case 44:{
                    int lost=Math.Max(0,(HealthLimit-hp)*10/Math.Max(1,HealthLimit));
                    return One(FrontFirst().First(),Plus(RaidCodex.RetributionStep*lost));
                }
                case 45:{
                    var wounded=FrontFirst().Where(f=>f.hp*2<=f.maxHp).ToArray();
                    return wounded.Length>0?Each(wounded):
                        One(foes.OrderBy(f=>f.hp*1000L/Math.Max(1,f.maxHp)).ThenBy(f=>f.y).ThenBy(f=>f.x).First(),hit);
                }
                case 46:{   // sword of light: what is left of the blow carries on to the next foe
                    var cut=new List<(Foe foe,int amount)>();
                    int left=hit;
                    foreach(var f in FrontFirst())
                    {
                        cut.Add((f,left));
                        if(FinalRound && f.kind==3 && PuzzleObjectivePending)break;
                        // A previous kill in this row grants this trait one armor before the blade arrives.
                        int cost=f.hp+f.armor;
                        if(!f.traitUsed && RaidCodex.TraitFor(f.species)==7 && cut.Count>1 && cut[cut.Count-2].foe.y==f.y)cost++;
                        if(IncomingDamage(f,left,4)<=cost)break;
                        // Carry only the unused base attack. A weakness or mark applies locally to each target.
                        int low=1,high=left;
                        while(low<high){
                            int mid=low+(high-low)/2;
                            if(IncomingDamage(f,mid,4)>=cost)high=mid;
                            else low=mid+1;
                        }
                        left-=low;
                        if(left==0)break;
                    }
                    return cut.ToArray();
                }
                case 47:return One(FrontFirst().First(),hit);
                case 49:return Each(Nearest());
                default:return One(first,hit);
            }
        }

        // A seeker can mark a foe behind the front rank. Keep its index (and the slow)
        // on the marked foe, but resolve a spear or avalanche as it travels from the gate.
        internal static int[] LaneOrder(int id,int[] cells)
        {
            if((id!=13 && id!=18) || cells.Length<2)return null;
            for(int i=1;i<cells.Length;i++)
                if(cells[i]/Columns<cells[i-1]/Columns)
                    return Enumerable.Range(0,cells.Length).OrderBy(j=>cells[j]/Columns).ToArray();
            return null;
        }

        // Lands a planned spell hit by hit. The school's rider falls with the primary target.
        // Returns the health the hits took.
        async Task<int> LandSpell(int id,(Foe foe,int amount)[] hits,bool firstWave=true,int baseSpellId=-1,
            int sourceRune=-1,bool extraEssence=false)
        {
            int element=id/10,dealt=0;
            var lead=hits.Length>0?hits[0].foe:null;
            bool activated=false;
            async Task Land(int index)
            {
                if(!activated && sourceRune>=0 && !extraEssence)HeroSkillActivated?.Invoke(ActiveHero);
                activated=true;
                if(index<=0)
                {
                    if(id==47)AddShield(ScaleHealth(7));
                    else if(element==4 && firstWave){AddShield(ScaleHealth(2));_=Cue(BattleCue.Ward);}
                    if(lead==null)return;
                    if(element==1 && firstWave && Slow(lead))_=Cue(BattleCue.Slow,lead.Cell);
                    if(element==3 && firstWave){lead.poison=Math.Max(2,lead.poison);_=Cue(BattleCue.Poison,lead.Cell);}
                }
                var (target,amount)=hits[index];
                if(target.hp<=0)return;
                if(element==0){Burn(target,2,id==1);_=FireCue(BattleCue.Burn,target.bottleBurn,target.Cell);}
                if(id==22 && target.armor>0){totalWorn+=target.armor;target.armor=0;_=Cue(BattleCue.Peel,target.Cell);}
                await DealDamage(target,amount,element,poisonKill:false,baseSpellId:baseSpellId);
                dealt+=target.lastHpLoss;
                if(id==49)AddShield(ScaleHealth(3+index)-ScaleHealth(2+index));
                if(target.hp<=0)return;
                switch(id)
                {
                    case 11:if(index>0 && Slow(target))_=Cue(BattleCue.Slow,target.Cell);break;
                    case 12:target.frozen=Math.Max(target.frozen,Leads(target)?1:RaidCodex.FreezeTurns);_=Cue(BattleCue.Freeze,target.Cell);break;
                    case 19:if(index>0 && index<3 && Slow(target))_=Cue(BattleCue.Slow,target.Cell);break;
                    case 27:target.clock+=RaidCodex.StunTurns;_=Cue(BattleCue.Silence,target.Cell);break;
                    case 30:target.poison++;break;
                    case 35:target.poison+=RaidCodex.VenomTurns;break;
                    case 36:case 38:case 39:
                        if(target.poison<2){target.poison=2;_=Cue(BattleCue.Poison,target.Cell);}
                        break;
                    case 43:target.petMark=Math.Max(target.petMark,RaidCodex.BrandTurns);_=Cue(BattleCue.Mark,target.Cell);break;
                }
            }
            var cells=Array.ConvertAll(hits,h=>h.foe.Cell);
            if(baseSpellId>=0 && PresentSpell!=null)await PresentSpell(baseSpellId,cells,Land);
            else if(sourceRune>=0 && PresentHeroSkill!=null)await PresentHeroSkill(sourceRune,cells,extraEssence,Land);
            else if(hits.Length==0)await Land(-1);
            else{
                var order=LaneOrder(id,cells);
                for(int i=0;i<hits.Length;i++)await Land(order==null?i:order[i]);
            }
            return dealt;
        }

        // What a spell leaves behind once its hits have landed: burning ground, traps, a push, a seed.
        async Task Aftermath(int id,Foe first,(Foe foe,int amount)[] hits,int power,int dealt)
        {
            void Ignite(IEnumerable<int> tiles,int turns)
            {
                var lit=tiles.Where(c=>c>=0 && c<Cells).Distinct().ToArray();
                foreach(int c in lit)LightFloor(c,turns,id==1);
                if(lit.Length>0)_=FireCue(BattleCue.FireFloor,id==1,lit);
            }
            // The tiles a foe stands on, widened by `grow` on every side.
            IEnumerable<int> Block(Foe f,int grow)
            {
                for(int y=Math.Max(0,f.y-grow);y<=Math.Min(BackRow,f.y+f.size-1+grow);y++)
                for(int x=Math.Max(0,f.x-grow);x<=Math.Min(Columns-1,f.x+f.size-1+grow);x++)yield return y*Columns+x;
            }
            void Mend(int amount)
            {
                if(amount<=0 || hp>=HealthLimit)return;
                hp=Math.Min(HealthLimit,hp+amount);
                _=Cue(BattleCue.Heal);
            }
            if(id==41)Mend(ScaleHealth(RaidCodex.MendPercent));
            if(id==48){blessUntil=turn+1;_=Cue(BattleCue.Buff);}
            if(first==null)return;
            switch(id)
            {
                case 1:{
                    // The direct hit and burn belong to the target. Three distinct neighbours
                    // catch the hot fragments, even when the original target died on impact.
                    var neighbours=new List<int>(8);
                    for(int y=Math.Max(0,first.y-1);y<=Math.Min(BackRow,first.y+1);y++)
                    for(int x=Math.Max(0,first.x-1);x<=Math.Min(Columns-1,first.x+1);x++)
                        if(x!=first.x || y!=first.y)neighbours.Add(y*Columns+x);
                    // Even a corner has three neighbours. Select once with the battle RNG.
                    var embers=new int[3];
                    for(int i=0;i<embers.Length;i++){
                        int index=random.Next(neighbours.Count);
                        embers[i]=neighbours[index];
                        neighbours.RemoveAt(index);
                    }
                    await Cue(BattleCue.EmberScatter,first.Cell,embers[0],embers[1],embers[2]);
                    Ignite(embers,3);
                    break;}
                case 5:{    // spreading fire: the blaze leaps from the first foe to every other foe
                    var caught=foes.Where(n=>n!=first).OrderBy(n=>Gap(first,n)).ThenBy(n=>n.y).ThenBy(n=>n.x).ToArray();
                    if(caught.Length==0)break;
                    await Cue(BattleCue.Spread,new[]{first.Cell}.Concat(caught.Select(n=>n.Cell)).ToArray());
                    foreach(var n in caught)Burn(n,2);
                    _=Cue(BattleCue.Burn,Array.ConvertAll(caught,n=>n.Cell));
                    break;
                }
                case 6:Ignite(Block(first,0),3);break;
                case 7:if(hits.Length>0){int row=hits[0].foe.y;Ignite(Enumerable.Range(row*Columns,Columns),3);}break;
                case 8:Ignite(Block(first,1),2);break;
                case 17:case 18:await PushBack(hits.Select(h=>h.foe));break;
                case 31:{   // a snare on the first free tile between the foe and the gate
                    int y=first.y-1;
                    while(y>0 && At(first.x,y)!=null)y--;
                    if(y<0 || At(first.x,y)!=null)break;
                    int snare=y*Columns+first.x;
                    traps[snare]=Math.Max(traps[snare],2);_=Cue(BattleCue.Trap,snare);
                    break;
                }
                case 32:Mend(Math.Max(dealt>0?1:0,Percent(dealt,RaidCodex.LeechPercent)));break;
                case 33:
                    if(first.hp>0 && foes.Contains(first))
                    {
                        if(first.seed==0){first.seed=2;first.seedTick=-1;}
                        first.seedHit=Math.Max(first.seedHit,ScaleAttack(RaidCodex.SidePercent(id,power)));
                        _=Cue(BattleCue.Seed,first.Cell);
                    }
                    break;
                case 34:{
                    var dusted=foes.Where(f=>f.poison<2 && Around(first,f)).ToArray();
                    foreach(var f in dusted)f.poison=2;
                    if(dusted.Length>0)_=Cue(BattleCue.Poison,Array.ConvertAll(dusted,f=>f.Cell));
                    break;
                }
                case 37:{   // a hedge of snares along the row in front of the gate
                    var hedge=Enumerable.Range(0,Columns).Where(x=>traps[x]==0 && At(x,0)==null).ToArray();
                    foreach(int x in hedge)traps[x]=2;
                    if(hedge.Length>0)_=Cue(BattleCue.Trap,hedge);
                    break;
                }
                case 29:storm=RaidCodex.StormTurns;stormHit=ScaleAttack(RaidCodex.HitPercent(id,power));break;
            }
        }

        // A thunderstorm left over the field strikes again as the turn ends.
        async Task StormTurn()
        {
            if(storm<=0)return;
            storm--;
            if(foes.Count==0)return;
            var prior=source;
            source=DamageFrom.Weapon;
            try{
                var struck=Strikes(RaidCodex.StormBolts,stormHit,2);
                await Cue(BattleCue.Storm,struck.ConvertAll(f=>f.Cell).ToArray());
                foreach(var f in struck)await Damage(f,stormHit,2);
            }finally{source=prior;}
        }

        // Shoves foes one row away from the gate. A leader, the back row or a tile that stays taken holds.
        async Task PushBack(IEnumerable<Foe> pushed)
        {
            var moving=new List<Foe>();
            foreach(var f in pushed.Where(f=>f.hp>0 && foes.Contains(f)).OrderByDescending(f=>f.y).ToArray())
            {
                if(Leads(f) || f.y>=BackRow)continue;
                var behind=At(f.x,f.y+1);
                if(behind==null || moving.Contains(behind))moving.Add(f);
            }
            if(moving.Count==0)return;
            await Cue(BattleCue.Push,moving.ConvertAll(f=>f.Cell).ToArray());
            foreach(var f in moving){f.y++;Enter(f);}
        }

        // A parasitic seed leaves a fallen host for the nearest foe that carries none.
        void PassSeed(Foe fallen)
        {
            if(fallen.seed<=0)return;
            var heir=foes.Where(n=>n.seed==0).OrderBy(n=>Gap(fallen,n)).ThenBy(n=>n.y).ThenBy(n=>n.x).FirstOrDefault();
            if(heir!=null){
                heir.seed=fallen.seed;
                heir.seedHit=fallen.seedHit;
                heir.seedTick=fallen.seedTick;
                _=Cue(BattleCue.Seed,heir.Cell);
            }
            fallen.seed=fallen.seedHit=0;
        }

        // The clock moves with the seed, regardless of the order in which its hosts act.
        async Task TickSeed(Foe host)
        {
            if(host.seedTick==turn)return;
            host.seedTick=turn;
            if(--host.seed==0)await Bloom(host);
        }

        // A parasitic seed opens: thorns tear its host and the two foes nearest it.
        async Task Bloom(Foe host)
        {
            var prior=source;
            source=DamageFrom.Weapon;
            try{
                // A nearby death can move a different seed onto this host during this same bloom.
                int damage=host.seedHit;
                host.seedHit=0;
                var reach=foes.Where(n=>n!=host).OrderBy(n=>Gap(host,n)).ThenBy(n=>n.y).ThenBy(n=>n.x).Take(2).Prepend(host).ToArray();
                await Cue(BattleCue.Bloom,Array.ConvertAll(reach,n=>n.Cell));
                foreach(var n in reach)await Damage(n,damage,3);
            }finally{source=prior;}
        }

        async Task EnhanceSpell(int hero,Foe lead)
        {
            if(hero==18)_=Cue(BattleCue.Buff);
            if(hero==22){AddShield(ScaleHealth(5));_=Cue(BattleCue.Ward);}
            if(hero==28){AddShield(ScaleHealth(5));keepWard=true;_=Cue(BattleCue.Ward);}
            if(hero==21 && !enhancedThisTurn){hp=Math.Min(HealthLimit,hp+ScaleHealth(2));enhancedThisTurn=true;_=Cue(BattleCue.Heal);}
            if(lead==null)return;
            int behind=lead.y+lead.size;
            int rearCell=behind<=BackRow?behind*Columns+lead.x:lead.Cell;
            switch(hero){
                case 19:
                    if(behind<=BackRow && At(lead.x,behind)!=null){
                        await Cue(BattleCue.ExtraHit,rearCell);
                        await HitCell(lead.x,behind,ScaleAttack(60));
                    }
                    break;
                case 20:
                    var near=foes.Where(f=>f!=lead).OrderBy(f=>Math.Abs(f.x-lead.x)+Math.Abs(f.y-lead.y)).FirstOrDefault();
                    if(near!=null)await Cue(BattleCue.ExtraHit,near.Cell);
                    await Damage(near,ScaleAttack(45));break;
                case 21: if(lead.hp>0){lead.poison=Math.Max(lead.poison,3);_=Cue(BattleCue.Poison,lead.Cell);}break;
                case 23: mirrors[lead.Cell]=1;freshMirrors.Add(lead);_=Cue(BattleCue.Mirror,lead.Cell);break;
                case 24:
                    LightFloor(lead.Cell,2);
                    if(behind<=BackRow)LightFloor(rearCell,2);
                    _=behind<=BackRow?Cue(BattleCue.FireFloor,lead.Cell,rearCell):Cue(BattleCue.FireFloor,lead.Cell);
                    break;
                case 25:
                    var chilled=foes.Where(f=>f.y<=lead.y && lead.y<f.y+f.size).Where(Slow).ToArray();
                    if(chilled.Length>0)_=Cue(BattleCue.Slow,Array.ConvertAll(chilled,f=>f.Cell));
                    break;
                case 26:
                    await Cue(BattleCue.ExtraHit,foes.Where(f=>f.LaneGap(lead.x)==0).Select(f=>f.Cell).ToArray());
                    await Column(lead.x,ScaleAttack(45));break;
                case 27:
                    traps[rearCell]=Math.Max(2,traps[rearCell]);_=Cue(BattleCue.Trap,rearCell);break;
                case 29:
                    await Cue(BattleCue.ExtraHit,foes.Where(f=>f.LaneGap(0)==0 || f.LaneGap(Columns-1)==0).Select(f=>f.Cell).ToArray());
                    await Column(0,ScaleAttack(45));await Column(Columns-1,ScaleAttack(45));break;
            }
        }
    }
}
