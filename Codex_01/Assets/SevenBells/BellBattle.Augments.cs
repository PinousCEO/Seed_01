using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    internal readonly struct AugmentMatchState
    {
        public readonly bool wounded, crowd, boss, guarded;
        public AugmentMatchState(bool wounded,bool crowd,bool boss,bool guarded)
        {
            this.wounded=wounded;this.crowd=crowd;this.boss=boss;this.guarded=guarded;
        }
    }

    public sealed partial class BellBattle
    {
        internal bool FirstDraft=>AugmentProgress==0 && cards.Count==0;
        readonly HashSet<int> spentAugments=new();
        internal Func<int,int[],Task> PresentAugmentMissiles;
        internal Func<int,int,AugmentImpact,int,Task> PresentAugmentImpact;
        internal Func<int,int,AugmentImpact,int,Action,Task> PresentAugmentWithContact;
        internal Func<int,int,int[],int,Task> PresentStarterAttack;
        internal Action<int> PresentStarterSupport;
        internal Action<int> ConfirmStarterDrain;
        internal event Action<int> AugmentActivated;
        internal event Action<int> AugmentLanded;
        int Bonus(int id)=>cards.Contains(id)?BellCodex.Augments[id].Percent:0;
        public int AugmentHealthPercent=>Bonus(99);
        public int AugmentAttackPercent=>Bonus(98)+(turn==1?Bonus(92):0)
            +(hp*2<=HealthLimit?Bonus(93):0)+(combo>=2?Bonus(94):0)
            +(turn>0 && turn%3==0?Bonus(101):0);

        public void AcquireAugment(int id)
        {
            int oldMax=HealthLimit;
            if(!cards.Add(id))return;
            hp=Math.Min(HealthLimit,hp+HealthLimit-oldMax);
            if(id==98 || id==99)PresentStarterSupport?.Invoke(id);
        }
        internal List<int> OfferRewards(bool introduceUnlock=false)
        {
            if(FirstDraft)return new List<int>(AugmentUnlocks.FirstDraft);
            var pool=Enumerable.Range(0,BellCodex.Names.Length)
                .Where(Eligible)
                .OrderBy(id=>random.Next()).ToList();
            IEnumerable<int> priority=pool.Where(BellCodex.IsEvolution).Take(1);
            if(introduceUnlock && AugmentProgress>0)
                priority=priority.Concat(pool.Where(id=>AugmentUnlocks.RequiredChapter(id)==AugmentProgress).Take(1));
            return priority.Concat(pool).Distinct().Take(3).ToList();
        }
        void StartAugmentTurn()
        {
            spentAugments.Clear();
            if(turn==1)ShowBonus(92);
            if(hp*2<=HealthLimit)ShowBonus(93);
            if(turn>0 && turn%3==0)ShowBonus(101);
            if((turn==1 && Has(92)) || (hp*2<=HealthLimit && Has(93)) || (turn>0 && turn%3==0 && Has(101)))_=Cue(BattleCue.Buff);
            if(turn==1 && Has(95))GrantAugmentShield(95,Bonus(95));
            if(hp==HealthLimit && Has(97))GrantAugmentShield(97,Bonus(97));
            if(Has(100))GrantAugmentShield(100,Bonus(100));
        }
        void GrantAugmentShield(int id,int percent)
        {
            int ward=ScaleHealth(percent);
            AddShield(ward);
            EffectResolved?.Invoke(new BattleEffect(EffectKind.Augment,id,shield:ward));
            AugmentActivated?.Invoke(id);
            _=Cue(BattleCue.Ward);
        }
        void HealFromAugment(int id,int percent)
        {
            int before=hp;
            hp=Math.Min(HealthLimit,hp+ScaleHealth(percent));
            if(hp>before){
                EffectResolved?.Invoke(new BattleEffect(EffectKind.Augment,id,heal:hp-before));
                AugmentActivated?.Invoke(id);_=Cue(BattleCue.Heal);
            }
        }
        void EndAugmentTurn()
        {
            if(hp<=0)return;
            if(hp*2<=HealthLimit && Has(96))HealFromAugment(96,Bonus(96));
            if(turn%3==0 && Has(102) && hp<HealthLimit)
            {
                HealFromAugment(102,Bonus(102));
                PresentStarterSupport?.Invoke(102);
            }
        }
        internal void CaptureAugmentConditions(RuneMatch m)
        {
            m.augmentState??=new AugmentMatchState(hp*2<=HealthLimit,foes.Count>=3,FeaturedFoe!=null && foes.Contains(FeaturedFoe),shield>0);
        }
        bool AugmentMatches(AugmentTrigger t,RuneMatch m,AugmentMatchState state)=>t switch {
            AugmentTrigger.Match=>true,
            AugmentTrigger.Four=>m.cells.Count>=4,
            AugmentTrigger.Cascade=>combo>1,
            AugmentTrigger.OpeningTurn=>turn==1,
            AugmentTrigger.Guarded=>state.guarded,
            AugmentTrigger.ThirdTurn=>turn>0 && turn%3==0,
            AugmentTrigger.Wounded=>state.wounded,
            AugmentTrigger.Crowd=>state.crowd,
            AugmentTrigger.Boss=>state.boss,
            _=>false
        };
        async Task ResolveMatchAugments(RuneMatch m)
        {
            CaptureAugmentConditions(m);
            var state=m.augmentState.Value;
            m.augmentState=null;
            foreach(int id in cards.OrderBy(value=>value))
            {
                var a=BellCodex.Augments[id];
                if(!AugmentMatches(a.Trigger,m,state) || (a.Once && spentAugments.Contains(id)))continue;
                bool support=a.Action==AugmentAction.Guard || a.Action==AugmentAction.Heal;
                if(!support && foes.Count==0)continue;
                if(a.Once)spentAugments.Add(id);
                int power=AugmentPower(id,m.cells.Count);
                if(a.Action==AugmentAction.Guard)
                {
                    GrantAugmentShield(id,power);
                    if(id==1)PresentStarterSupport?.Invoke(id);
                }
                else if(a.Action==AugmentAction.Heal)HealFromAugment(id,power);
                else {
                    var snap=new Snapshot(this);
                    await FireAugment(id,a,m,ScaleAttack(power));
                    snap.Report(this,EffectKind.Augment,id);
                }
            }
        }
        async Task FireAugment(int id,AugmentDefinition a,RuneMatch m,int hit)
        {
            var front=foes.OrderBy(f=>f.y).ThenBy(f=>f.x).First();
            // Every augment borrows the drawing of the starting augment that performs the same action.
            bool starter=PresentStarterAttack!=null;
            int look=BellCodex.AugmentLook(id);
            Task PresentTarget(Foe target,int detail=0) => starter
                ? AwaitAugmentContact(id,PresentStarterAttack(look,m.color,new[]{target.Cell},detail)) : Task.CompletedTask;
            bool individualShots=a.Action==AugmentAction.Missile || a.Action==AugmentAction.DoubleShot;
            if (!individualShots)AugmentActivated?.Invoke(id);
            switch(a.Action)
            {
                case AugmentAction.Missile:
                case AugmentAction.DoubleShot:
                    for(int i=0;i<(a.Action==AugmentAction.Missile?1:2) && foes.Count>0;i++){
                        var target=foes[random.Next(foes.Count)];
                        AugmentActivated?.Invoke(id);
                        if(starter)await PresentTarget(target,i);
                        else if(PresentAugmentMissiles!=null)await AwaitAugmentContact(id,PresentAugmentMissiles(m.color,new[]{target.Cell}));
                        await Damage(target,hit,m.color);
                    }
                    break;
                case AugmentAction.Rear:
                    var rear=foes.OrderByDescending(f=>f.y).First();
                    await PresentTarget(rear);
                    await Damage(rear,hit,m.color);break;
                case AugmentAction.Pierce:
                case AugmentAction.Sweep:
                case AugmentAction.Wave:
                    await FireAreaAugment(id,a.Action,m,hit,starter);break;
                case AugmentAction.Snipe:
                    var strongest=foes.OrderByDescending(f=>f.hp).First();
                    await PresentTarget(strongest);
                    await Damage(strongest,hit,m.color);break;
                case AugmentAction.Splash:
                    await PresentTarget(front,front.size);
                    await HitAugmentTargets(foes.Where(f=>f==front || TouchesSide(front,f)),hit,m.color);break;
                case AugmentAction.Drain:
                    await PresentTarget(front);
                    await Damage(front,hit,m.color);
                    if(front.lastHpLoss>0 && hp<HealthLimit)
                    {
                        hp=Math.Min(HealthLimit,hp+Math.Max(1,front.lastHpLoss/4));
                        if(look==65)ConfirmStarterDrain?.Invoke(front.Cell);
                    }
                    break;
                case AugmentAction.Break:
                    var armored=foes.OrderByDescending(f=>f.armor).First();
                    await PresentTarget(armored,armored.armor>0?1:0);
                    totalWorn+=Math.Min(armored.armor,hit);
                    armored.armor=Math.Max(0,armored.armor-hit);break;
                case AugmentAction.Root:
                    await PresentTarget(front,m.cells.Count);
                    await Damage(front,hit,m.color);if(front.hp>0)front.rooted=true;break;
                case AugmentAction.Scatter:
                    var scattered=foes.OrderBy(f=>random.Next()).Take(3).ToArray();
                    if(starter)await AwaitAugmentContact(id,PresentStarterAttack(look,m.color,Array.ConvertAll(scattered,f=>f.Cell),0));
                    foreach(var enemy in scattered)await Damage(enemy,hit,m.color);
                    break;
                case AugmentAction.Focus:
                    await PresentTarget(front);
                    await Damage(front,hit,m.color);break;
                case AugmentAction.Hunt:
                    var weakest=foes.OrderBy(f=>f.hp).First();
                    await PresentTarget(weakest);
                    await Damage(weakest,hit,m.color);break;
                case AugmentAction.Push:
                    await PresentTarget(front);
                    await Damage(front,hit,m.color);
                    if(front.hp>0 && front.kind<3 && Fits(front,front.x,front.y+1)){front.y++;Enter(front);}
                    break;
            }
        }
        async Task FireAreaAugment(int id,AugmentAction action,RuneMatch match,int damage,bool starter)
        {
            var target=GemTarget(match.origin);
            if(target==null)return;
            int x=Math.Clamp(LaneForRune(match.origin),target.x,target.x+target.size-1);
            int y=target.y;
            var pattern=action==AugmentAction.Pierce?AugmentImpact.Column:action==AugmentAction.Sweep?AugmentImpact.Row:AugmentImpact.Wave;
            int radius=pattern==AugmentImpact.Wave?AugmentDefinition.WaveRadius(match.cells.Count):0;
            if(starter)await AwaitAugmentContact(id,PresentStarterAttack(BellCodex.AugmentLook(id),match.color,new[]{y*Columns+x},radius));
            else if(PresentAugmentWithContact!=null)
                await PresentAugmentWithContact(match.color,y*Columns+x,pattern,radius,()=>AugmentLanded?.Invoke(id));
            else if(PresentAugmentImpact!=null)
                await AwaitAugmentContact(id,PresentAugmentImpact(match.color,y*Columns+x,pattern,radius));
            bool Reached(Foe foe)
            {
                int dx=foe.LaneGap(x);
                int dy=Math.Abs(y-Math.Clamp(y,foe.y,foe.y+foe.size-1));
                return pattern switch {AugmentImpact.Row=>dy==0,AugmentImpact.Column=>dx==0,_=>dx+dy<=radius};
            }
            await HitAugmentTargets(foes.Where(Reached),damage,match.color);
        }
        async Task AwaitAugmentContact(int id,Task flight)
        {
            await flight;
            AugmentLanded?.Invoke(id);
        }
        async Task HitAugmentTargets(IEnumerable<Foe> targets,int hit,int color)
        {
            foreach(var f in targets.ToArray())await Damage(f,hit,color);
        }
    }
}
