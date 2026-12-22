using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    // Rocks, frost and water belong to board coordinates. Glass beads belong to
    // the rune and fall with it. Frost can also reach a new bed between moves.
    internal sealed class WorkshopBoard
    {
        internal sealed class Bulb
        {
            internal readonly int A,B,IceA,IceB;
            internal Bulb(int a,int b,int iceA,int iceB){A=a;B=b;IceA=iceA;IceB=iceB;}
        }
        static readonly Bulb[][] Plantings={
            new[]{new Bulb(9,15,1,1),new Bulb(19,20,1,1),new Bulb(4,10,1,1),new Bulb(22,28,1,2)},
            new[]{new Bulb(21,22,1,2),new Bulb(7,8,1,2),new Bulb(10,16,2,1),new Bulb(12,18,2,1),new Bulb(5,11,1,2)},
            new[]{new Bulb(8,14,2,1),new Bulb(16,22,1,2),new Bulb(6,12,2,2),new Bulb(20,26,2,2),new Bulb(3,4,1,2)}
        };
        static readonly string[] ChannelNames={"왼쪽 물길","가운데 물길","오른쪽 물길"};
        int room,nextFrostTurn,lastFrostTurn;
        bool largeLamp;
        internal bool LargeMerge {get;private set;}

        internal readonly WorkshopDungeon Route;
        readonly int stageIndex;
        Bulb[] winterBeds;
        string channelRoute;
        bool requiresLargeLamp;
        internal int Embers {get;private set;}
        internal int HeatGoal => Goal+1;
        internal readonly List<int> Chipped=new();
        internal readonly int[] Rocks=new int[RuneBoard.Count];
        readonly int[] seams=new int[RuneBoard.Count];
        internal int Seam(int cell)=>Rocks[cell]>1?seams[cell]:0;
        internal bool CanChip(int rock,int matchCell)
        {
            if(Rocks[rock]==0 || !RuneBoard.Adjacent(rock,matchCell))return false;
            return Seam(rock)==0 || Math.Abs(rock-matchCell)==Seam(rock);
        }
        internal readonly List<Bulb> Bulbs=new();
        internal readonly int[] Frost=new int[RuneBoard.Count];
        internal readonly bool[] Water=new bool[RuneBoard.Count], Beds=new bool[RuneBoard.Count];
        internal int Goal {get;private set;}
        internal int Done {get;private set;}
        internal bool NeedsLargeLamp => Route.Mode==WorkshopDungeon.Lampworks && requiresLargeLamp && !largeLamp;
        internal bool Complete => Done>=Goal && !NeedsLargeLamp;
        internal int SailChannel => Route.Mode==WorkshopDungeon.Ferry && !Complete && channelRoute[Done]!='.'
            ? channelRoute[Done]-'0' : -1;
        internal bool MarkedHubs => stageIndex>=5 && SailChannel>=0;
        internal bool HubInChannel(int anchor)
        {
            if(!MarkedHubs)return true;
            if(!RuneBoard.RotorFits(anchor))return false;
            int left=anchor%RuneBoard.Width-2*SailChannel;
            return stageIndex>=8 && (stageIndex>=9 || room>1)?left==0:Math.Abs(left)<=1;
        }
        internal bool FillsSail(RuneMatch m)=>m.fromRotor && HubInChannel(m.rotorAnchor) &&
            (SailChannel<0 || m.cells.Any(i=>i%RuneBoard.Width/2==SailChannel));
        internal string Progress => Route.Goal+" "+Done+"/"+Goal+
            (NeedsLargeLamp?$" · 불씨 {Embers}/{HeatGoal}":SailChannel>=0?" · "+ChannelNames[SailChannel]:"");
        internal Bulb NextBulb => Route.Mode==WorkshopDungeon.Glasshouse && Bulbs.Count<Goal && Bulbs.Count-Done<2
            ? winterBeds[Bulbs.Count] : null;
        int FrostDelay => DungeonCourses.Greenhouse[stageIndex].Delay(room);
        internal bool FreezeDue(int next)=>NextBulb!=null && (Bulbs.Count==Done || FrostDelay>0 && next>=nextFrostTurn);
        internal string FrostForecast(int turn) => NextBulb==null?"":FrostDelay==0?"구근을 꺼내면 표시된 두 칸이 결빙":
            "결빙까지 "+Math.Max(1,nextFrostTurn-turn)+"턴 · 모두 발굴하면 즉시 결빙";

        internal WorkshopBoard(WorkshopDungeon route,int stage=1){Route=route;stageIndex=stage-1;}
        Bulb[] WinterBeds()
        {
            var course=DungeonCourses.Greenhouse[stageIndex];
            int Reflect(int cell){
                int x=cell%RuneBoard.Width,y=cell/RuneBoard.Width;
                if((course.Mirror&1)!=0)x=RuneBoard.Width-1-x;
                if((course.Mirror&2)!=0)y=RuneBoard.Height-1-y;
                return y*RuneBoard.Width+x;
            }
            return course.Order(room).Select(index=>{
                var bed=Plantings[room-1][index-'0'];
                return new Bulb(Reflect(bed.A),Reflect(bed.B),bed.IceA,course.Deep?2:bed.IceB);
            }).ToArray();
        }
        internal void BeginRoom(int room,RuneBoard board)
        {
            this.room=room;
            Done=Embers=0;largeLamp=LargeMerge=false;lastFrostTurn=0;Chipped.Clear();
            Array.Clear(Rocks,0,Rocks.Length);Array.Clear(seams,0,seams.Length);Bulbs.Clear();
            Array.Clear(Frost,0,Frost.Length);Array.Clear(Water,0,Water.Length);Array.Clear(Beds,0,Beds.Length);
            switch(Route.Mode)
            {
                case WorkshopDungeon.Lockyard:
                    foreach(string rock in DungeonCourses.Places(DungeonCourses.Room(DungeonCourses.Quarry[stageIndex],room))){
                        int cell=DungeonCourses.Cell(rock);
                        Rocks[cell]=rock.Contains("*")?2:1;
                        seams[cell]=rock.EndsWith("H")?1:rock.EndsWith("V")?RuneBoard.Width:0;
                    }
                    Goal=Rocks.Count(layers=>layers>0);
                    break;
                case WorkshopDungeon.Glasshouse:
                    winterBeds=WinterBeds();
                    Goal=winterBeds.Length;
                    Plant(winterBeds[0]);
                    nextFrostTurn=FrostDelay;
                    break;
                case WorkshopDungeon.Lampworks:
                    var glass=DungeonCourses.Glassworks[stageIndex];
                    Goal=glass.Goal(room);
                    requiresLargeLamp=room>=glass.LargeFrom;
                    foreach(string address in DungeonCourses.Places(glass.Seeds(room))){
                        int cell=DungeonCourses.Cell(address);
                        if(board.runes[cell].Plain)board.runes[cell]=Bead();
                    }
                    break;
                case WorkshopDungeon.Garden:
                    var garden=DungeonCourses.Room(DungeonCourses.Gardens[stageIndex],room).Split('|');
                    foreach(string source in DungeonCourses.Places(garden[0]))Water[DungeonCourses.Cell(source)]=true;
                    foreach(string bed in DungeonCourses.Places(garden[1]))Beds[DungeonCourses.Cell(bed)]=true;
                    Goal=Beds.Count(b=>b);
                    break;
                case WorkshopDungeon.Ferry:
                    channelRoute=DungeonCourses.Room(DungeonCourses.Ferries[stageIndex],room);
                    Goal=channelRoute.Length;
                    break;
            }
            board.EnsureMove();
        }
        void Plant(Bulb bulb)
        {
            Bulbs.Add(bulb);Frost[bulb.A]=bulb.IceA;Frost[bulb.B]=bulb.IceB;
        }
        internal void AdvanceFrost(int turn)
        {
            var bulb=NextBulb;
            if(bulb==null || turn<=lastFrostTurn || (Bulbs.Count!=Done && (FrostDelay==0 || turn<nextFrostTurn)))return;
            Plant(bulb);
            lastFrostTurn=turn;
            nextFrostTurn=turn+FrostDelay;
        }
        static Rune Bead()=>new Rune(4){glass=true};

        internal bool Thaws(int i,RuneMatch m) => m.cells.Contains(i) ||
            ((Frost[i]==1 || m.cells.Count>=4) && m.cells.Any(c=>RuneBoard.Adjacent(i,c)));
        internal bool Waters(bool[] prior,int i,bool crossesWater) => crossesWater ||
            (!(stageIndex>=5 && Beds[i]) && Enumerable.Range(0,prior.Length).Any(wet=>prior[wet] && RuneBoard.Adjacent(wet,i)));

        internal int Resolve(List<RuneMatch> matches,Dictionary<int,Rune> replacements)
        {
            int before=Done;Chipped.Clear();LargeMerge=false;
            switch(Route.Mode)
            {
                case WorkshopDungeon.Lockyard:
                    for(int i=0;i<Rocks.Length;i++)
                    {
                        if(Rocks[i]==0 || !matches.Any(m=>m.cells.Any(cell=>CanChip(i,cell))))continue;
                        Chipped.Add(i);
                        if(--Rocks[i]==0)Done++;
                    }
                    break;
                case WorkshopDungeon.Glasshouse:
                    for(int i=0;i<Frost.Length;i++)
                    {
                        if(Frost[i]>0 && matches.Any(m=>Thaws(i,m)))Frost[i]--;
                    }
                    Done=Bulbs.Count(b=>Frost[b.A]==0 && Frost[b.B]==0);
                    break;
                case WorkshopDungeon.Lampworks:
                    int lamps=0;
                    foreach(var m in matches)
                    {
                        if(m.wildcard)continue;
                        if(m.glass)
                        {
                            if(m.cells.Count>=4 || (NeedsLargeLamp && ++Embers>=HeatGoal))
                                largeLamp=LargeMerge=true;
                            lamps+=m.cells.Count>=(requiresLargeLamp?4:5)?2:1;
                            continue;
                        }
                        // Leave existing four- and five-match prizes in their sockets.
                        int count=m.cells.Count>=5?2:1;
                        foreach(int cell in m.cells.OrderBy(i=>i==m.origin?0:1))
                        {
                            if(replacements.ContainsKey(cell))continue;
                            replacements.Add(cell,Bead());
                            if(--count==0)break;
                        }
                    }
                    Done=Math.Min(Goal,Done+lamps);
                    return lamps;
                case WorkshopDungeon.Garden:
                    var prior=(bool[])Water.Clone();
                    foreach(var m in matches)
                    {
                        bool crossesWater=m.cells.Any(i=>prior[i]);
                        foreach(int i in m.cells)
                            if(Waters(prior,i,crossesWater))Water[i]=true;
                    }
                    Done=Enumerable.Range(0,Beds.Length).Count(i=>Beds[i] && Water[i]);
                    break;
                case WorkshopDungeon.Ferry:
                    if(!Complete && matches.Any(FillsSail))Done++;
                    break;
            }
            return Done-before;
        }
    }

    public sealed partial class BellBattle
    {
        internal WorkshopBoard Workshop {get;}
        async System.Threading.Tasks.Task WorkshopBenefit(int amount)
        {
            if(amount==0)return;
            var front=foes.OrderBy(f=>f.y).ThenBy(f=>f.x).FirstOrDefault();
            switch(Dungeon)
            {
                case WorkshopDungeon.Glasshouse:
                    var chilled=foes.ToArray();
                    if(chilled.Length>0)await Cue(BattleCue.Slow,Array.ConvertAll(chilled,f=>f.Cell));
                    foreach(var foe in chilled)Slow(foe);
                    break;
                case WorkshopDungeon.Lampworks:
                    var targets=foes.ToArray();
                    if(targets.Length>0)await Cue(BattleCue.Sweep,Array.ConvertAll(targets,f=>f.Cell));
                    foreach(var foe in targets)await Damage(foe,ScaleAttack(80*amount));
                    AddShield(ScaleHealth(8*amount));
                    if(Workshop.LargeMerge && FeaturedFoe!=null && FeaturedFoe.hp>0){
                        FeaturedFoe.rooted=true;
                        tideInterrupted=true;
                        await Cue(BattleCue.Slow,FeaturedFoe.Cell);
                    }
                    break;
                case WorkshopDungeon.Garden:
                    await Cue(BattleCue.Heal);
                    hp=Math.Min(HealthLimit,hp+ScaleHealth(WorkshopDungeon.FlowerHeal(DungeonStage)*amount));
                    break;
                case WorkshopDungeon.Ferry:
                    if(front==null)break;
                    await Cue(BattleCue.Push,front.Cell);await Push(front);break;
            }
        }
    }
}
