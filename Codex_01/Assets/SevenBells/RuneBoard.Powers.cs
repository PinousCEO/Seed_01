using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    internal enum RunePower { None, Row, Column, Blast, Cross, Seek, Star, Resonance }

    public sealed partial class RuneBoard
    {
        internal Func<int> PriorityLane;
        internal static readonly string[] PowerShapes={"1111","1/1/1/1","100/100/111","111/010/010","11/11","11111","111111"};
        internal static readonly string[] PowerEffects={"한 줄","한 열","주변 3 × 3칸","가로 + 세로","위험한 적 추적","교환한 색","같은 색 + 십자"};
        internal static readonly string[] PowerNames={"","가로 파동","세로 파동","폭발","십자 파동","추적","별빛","공명"};
        // Only a newly closed square counts. Incidental squares are valid resting positions.
        int NewSquare(int dest,int from)
        {
            int key=MatchKey(dest);
            if(key<0 || key>=5 || key==MatchKey(from))return -1;
            for(int y=Math.Max(0,dest/Width-1);y<=Math.Min(dest/Width,Height-2);y++)
            for(int x=Math.Max(0,dest%Width-1);x<=Math.Min(dest%Width,Width-2);x++)
            {
                int i=y*Width+x;
                if(MatchKey(i)==key && MatchKey(i+1)==key && MatchKey(i+Width)==key && MatchKey(i+Width+1)==key)return i;
            }
            return -1;
        }
        void AddSquare(List<RuneMatch> groups,int dest,int from)
        {
            int a=NewSquare(dest,from);
            if(a<0)return;
            var ring=RotorCells(a);
            if(groups.Any(g=>ring.Any(g.cells.Contains)))return;
            var m=new RuneMatch{origin=dest,color=runes[dest].color,prize=RunePower.Seek};
            m.cells.AddRange(ring);groups.Add(m);
        }

        internal RunePower Classify(RuneMatch m)
        {
            if(m.wildcard || m.glass || m.cells.Count<4)return RunePower.None;
            if(m.cells.Count>=6)return RunePower.Resonance;
            if(m.Burst)
            {
                int o=m.origin;
                bool through=o%Width>0 && o%Width<Width-1 && m.cells.Contains(o-1) && m.cells.Contains(o+1)
                    || m.cells.Contains(o-Width) && m.cells.Contains(o+Width);
                return through?RunePower.Cross:RunePower.Blast;
            }
            if(m.cells.Count==5)return RunePower.Star;
            return m.vertical?RunePower.Column:RunePower.Row;
        }
        void Expand(List<RuneMatch> groups)
        {
            bool any=false;
            foreach(var m in groups)
            {
                m.natural=m.cells.Count;
                if(m.prize==RunePower.None)m.prize=Classify(m);
                if(m.cells.Exists(i=>runes[i].Powered))any=true;
            }
            if(!any)return;
            var taken=new HashSet<int>(groups.SelectMany(g=>g.cells));
            foreach(var m in groups)Chain(m,taken,0);
        }

        // Keep native groups intact for glass, essence and multi-match effects. Each extra socket
        // belongs to exactly one volley even when two waves traverse the same square.
        void Chain(RuneMatch m,HashSet<int> taken,int start)
        {
            for(int p=start;p<m.cells.Count;p++)
            {
                int i=m.cells[p];
                if(!runes[i].Powered || Fixed(i))continue;
                Spread(m,taken,i,runes[i].star?RunePower.Star:runes[i].power);
            }
        }
        void Spread(RuneMatch m,HashSet<int> taken,int origin,RunePower power,int wide=0,bool all=false)
        {
            m.detonated=true;
            if(power==RunePower.Seek){m.seeking=true;origin=origin/Width*Width+(PriorityLane?.Invoke()??origin%Width);}
            for(int i=0;i<Count;i++)
            {
                if(Rock(i) || runes[i].coin || runes[i].glass)continue;
                int dx=Math.Abs(i%Width-origin%Width),dy=Math.Abs(i/Width-origin/Width);
                bool hit=all || (power switch {
                    RunePower.Row=>dy<=wide,RunePower.Column=>dx<=wide,
                    RunePower.Blast=>Math.Max(dx,dy)<=1+wide,
                    RunePower.Cross=>Math.Min(dx,dy)<=wide,
                    RunePower.Resonance=>Math.Min(dx,dy)<=wide || runes[i].color==m.color,
                    RunePower.Star=>runes[i].color==m.color,
                    RunePower.Seek=>dx+dy<=1+wide,_=>false
                });
                if(hit && taken.Add(i))m.cells.Add(i);
            }
        }

        List<RuneMatch> Combine(int dest,int source)
        {
            int a=runes[source].star?source:dest,b=a==dest?source:dest;
            var m=new RuneMatch{origin=dest,color=runes[b].color,wildcard=true,horizontal=true};
            var taken=new HashSet<int>{a,b};
            m.cells.Add(a);m.cells.Add(b);
            var left=runes[a].power;var right=runes[b].power;
            if(runes[a].star)
            {
                Spread(m,taken,a,RunePower.Star,0,runes[b].star);
                if(!runes[b].star && right!=RunePower.None)
                {
                    int count=m.cells.Count;
                    for(int p=1;p<count;p++)if(!Fixed(m.cells[p]))Spread(m,taken,m.cells[p],right);
                }
            }
            else
            {
                if(right==RunePower.Seek || right==RunePower.Blast && left!=RunePower.Seek)(left,right)=(right,left);
                int center=dest;
                if(left==RunePower.Seek)
                {
                    center=dest/Width*Width+(PriorityLane?.Invoke()??dest%Width);
                    Spread(m,taken,center,left);
                    Spread(m,taken,center,right,right==left?1:0);
                }
                else if(left==RunePower.Blast)Spread(m,taken,center,right,1);
                else Spread(m,taken,center,left==RunePower.Resonance || right==RunePower.Resonance?RunePower.Resonance:RunePower.Cross);
            }
            Chain(m,taken,2);
            return new List<RuneMatch>{m};
        }
    }

    public sealed partial class BellBattle
    {
        internal Foe UrgentEnemy()=>foes.Where(f=>f.hp>0)
            .OrderBy(f=>f.y==0?0:f==FeaturedFoe && nextPatternTurn<=turn+1?1:f.kind==1 && f.clock<=1?2:3)
            .ThenBy(f=>f.y).ThenByDescending(BreachOf).ThenBy(f=>f.x).FirstOrDefault();
        internal Foe VolleyTarget(RuneMatch m)=>m.seeking?UrgentEnemy():GemTarget(m.origin);
    }
}
