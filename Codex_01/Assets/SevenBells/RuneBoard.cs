using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    [Serializable]
    public struct Rune
    {
        public int color;
        internal RunePower power;
        internal bool Powered => star || power!=RunePower.None;
        public bool coin, engraved, star, thread, essence, glass;
        public int owner;
        public bool Plain => !glass && !coin && !engraved && !star && !thread && !essence;
        internal int MatchKey => coin || star ? -1 : glass ? 5 : color;
        public Rune(int color) { this.color = color; owner=-1; power=RunePower.None; coin = essence = engraved = star = thread = glass = false; }
    }

    public sealed class RuneMatch
    {
        public readonly List<int> cells = new List<int>();
        internal List<(int cell, Foe caster)> sealHits;
        internal AugmentMatchState? augmentState;
        public bool horizontal, vertical, wildcard;
        internal bool glass, fromRotor;
        internal RunePower prize;
        internal int natural;
        internal bool seeking, detonated;
        internal int rotorAnchor=-1;
        public int origin, color;
        public bool Burst => horizontal && vertical && !wildcard;
    }

    public sealed partial class RuneBoard
    {
        public const int Width = 6, Height = 5, Count = Width * Height;
        public readonly Rune[] runes = new Rune[Count];
        public readonly int[] fallDistance = new int[Count];
        internal System.Random random;
        // Shadow seals restrict swaps. Frost also fixes the rune in its socket during gravity.
        public Func<int,bool> Sealed;
        internal WorkshopBoard Workshop;
        internal int IceLayers(int cell) => Workshop?.Frost[cell]??0;
        internal bool Frozen(int cell) => IceLayers(cell)>0;
        internal bool Rock(int cell) => Workshop!=null && Workshop.Rocks[cell]>0;
        internal bool Fixed(int cell) => Frozen(cell) || Rock(cell);
        int MatchKey(int cell) => Rock(cell)?-1:runes[cell].MatchKey;
        bool Held(int cell) => Fixed(cell) || runes[cell].coin || (Sealed!=null && Sealed(cell));
        internal bool CanSwap(int a,int b) => Adjacent(a,b) && !Held(a) && !Held(b);
        internal bool ShiftsBead(int a,int b) => runes[a].glass != runes[b].glass;
        public RuneBoard(System.Random random,bool expeditionOpening=true)
        {
            this.random=random;
            if(!expeditionOpening){Fill();return;}
            // Leave a fire match and an ice match available on the opening board.
            do
            {
                Fill();
                foreach(int i in new[]{3,Width+3,2*Width+2})runes[i]=new Rune(0);
                runes[2*Width+3]=new Rune(3);
                foreach(int i in new[]{3*Width+3,4*Width+2,4*Width+4})runes[i]=new Rune(1);
                runes[4*Width+3]=new Rune(2);
            } while(HasTriple());
        }
        public static bool Adjacent(int a, int b) => a >= 0 && b >= 0 && a < Count && b < Count &&
            Math.Abs(a % Width - b % Width) + Math.Abs(a / Width - b / Width) == 1;
        public void Swap(int a, int b)
        {
            if(CanSwap(a,b)) Exchange(a,b);
        }
        void Exchange(int a,int b) => (runes[a],runes[b])=(runes[b],runes[a]);
        internal static bool RotorFits(int anchor) => anchor>=0 && anchor<Count-Width && anchor%Width<Width-1;
        internal static int[] RotorCells(int anchor) => new[]{anchor,anchor+Width,anchor+Width+1,anchor+1};
        internal List<RuneMatch> Rotate(int anchor)
        {
            if(!RotorFits(anchor))throw new ArgumentOutOfRangeException(nameof(anchor));
            var ring=RotorCells(anchor);
            var last=runes[ring[3]];
            for(int i=3;i>0;i--)runes[ring[i]]=runes[ring[i-1]];
            runes[anchor]=last;
            int star=Array.FindIndex(ring,i=>runes[i].star);
            var matches=star<0?Matches():Matches(ring[star],ring[(star+1)%4]);
            foreach(var m in matches){m.fromRotor=true;m.rotorAnchor=anchor;}
            return matches;
        }
        void Fill()
        {
            do
            {
                for (int i = 0; i < Count; i++)
                {
                    int c;
                    do { c = random.Next(5); }
                    while ((i % Width > 1 && runes[i-1].color == c && runes[i-2].color == c) ||
                           (i >= 2*Width && runes[i-Width].color == c && runes[i-2*Width].color == c));
                    runes[i] = new Rune(c);
                }
            } while (!HasMove());
        }
        public void EnsureMove()
        {
            if (HasMove() && !HasTriple()) return;
            var original = (Rune[])runes.Clone();
            for (int n = 0; n < 128; n++)
            {
                for (int i = Count - 1; i > 0; i--)
                {
                    int j = random.Next(i+1);
                    if (!runes[i].coin && !runes[j].coin && !Fixed(i) && !Fixed(j)) Exchange(i,j);
                }
                if (!HasTriple() && HasMove()) return;
            }
            Array.Copy(original, runes, Count);
            // Random permutations can run out on a board divided by shelves.
            // Refill ordinary colours around the original fixed pieces first.
            if(HasTriple())
            {
                for(int i=0;i<Count;i++)if(runes[i].Plain && !Held(i))runes[i].color=-1;
                for(int i=0;i<Count;i++)
                {
                    if(runes[i].color!=-1)continue;
                    int first=random.Next(5);
                    for(int n=0;n<5;n++)
                    {
                        runes[i].color=(first+n)%5;
                        if(!TripleAt(i))break;
                    }
                }
                if(!HasTriple() && HasMove())return;
            }
            // A star guarantees a legal swap even on a board packed with stored specials.
            int slot=-1;
            for(int i=0;i<Count;i++)
            {
                if(!(CanSwap(i,i+1)||CanSwap(i,i-1)||CanSwap(i,i+Width)||CanSwap(i,i-Width)))continue;
                if(runes[i].Plain){slot=i;break;}
                if(slot<0 || (runes[slot].essence && !runes[i].essence))slot=i;
            }
            if(slot>=0)runes[slot].star=true;
        }
        public bool HasMove()
        {
            // Every hub is legal at the ferry, including a setup turn without a match.
            if(Workshop?.Route.Mode==WorkshopDungeon.Ferry)return true;
            return TryFindSwap(out _,out _);
        }
        internal bool TryFindSwap(out int first,out int second)
        {
            first=second=-1;
            if(Workshop?.Route.Mode==WorkshopDungeon.Ferry)return false;
            for (int a=0;a<Count;a++)
            {
                if (Held(a)) continue;
                if (a%Width<Width-1 && CanSwap(a,a+1) && MakesMatch(a,a+1)) second=a+1;
                else if (a+Width<Count && CanSwap(a,a+Width) && MakesMatch(a,a+Width)) second=a+Width;
                else continue;
                first=a;
                return true;
            }
            return false;
        }
        bool MakesMatch(int a,int b)
        {
            // A setup slide is legal at the lampworks, but it cannot by itself
            // keep a board with no possible match out of the shuffle.
            if (runes[a].star || runes[b].star || runes[a].Powered && runes[b].Powered) return true;
            Exchange(a,b);
            bool matched=HasTriple() || NewSquare(a,b)>=0 || NewSquare(b,a)>=0;
            Exchange(a,b);
            return matched;
        }
        bool HasTriple()
        {
            for (int i=0;i<Count;i++)
            {
                int key=MatchKey(i);
                if (key<0) continue;
                if (i%Width>=2 && MatchKey(i-1)==key && MatchKey(i-2)==key) return true;
                if (i>=2*Width && MatchKey(i-Width)==key && MatchKey(i-2*Width)==key) return true;
            }
            return false;
        }
        bool TripleAt(int cell)
        {
            int key=MatchKey(cell);
            for(int axis=0;axis<2;axis++)
            {
                int stride=axis==0?1:Width;
                int offset=axis==0?cell%Width:cell/Width;
                int length=axis==0?Width:Height;
                for(int start=Math.Max(0,offset-2);start<=Math.Min(offset,length-3);start++)
                {
                    int a=cell+(start-offset)*stride;
                    if(MatchKey(a)==key && MatchKey(a+stride)==key && MatchKey(a+2*stride)==key)return true;
                }
            }
            return false;
        }
        public List<RuneMatch> Matches(int dest = -1, int source = -1)
        {
            bool swap=Adjacent(dest,source) && !Fixed(dest) && !Fixed(source);
            if(swap && (runes[dest].star || runes[source].star || runes[dest].Powered && runes[source].Powered))
                return Combine(dest,source);
            var groups = new List<RuneMatch>();
            for (int axis=0;axis<2;axis++)
            for (int line=0;line<(axis==0?Height:Width);line++)
            {
                int step=axis==0?1:Width, start=axis==0?Width*line:line;
                int length=axis==0?Width:Height;
                for (int p=0;p<length;)
                {
                    int first=p++, i=start+first*step;
                    int key=MatchKey(i);
                    while (p<length && key>=0 && MatchKey(start+p*step)==key) p++;
                    if (p-first<3) continue;
                    var m=new RuneMatch{horizontal=axis==0,vertical=axis==1,color=runes[i].color,glass=runes[i].glass};
                    for(int q=first;q<p;q++) m.cells.Add(start+q*step);
                    foreach(var other in groups.Where(g=>g.cells.Any(m.cells.Contains)).ToArray())
                    {
                        m.horizontal |= other.horizontal; m.vertical |= other.vertical;
                        m.cells.AddRange(other.cells.Where(c=>!m.cells.Contains(c))); groups.Remove(other);
                    }
                    groups.Add(m);
                }
            }
            foreach(var m in groups)
            {
                m.cells.Sort();
                m.origin=m.cells.Contains(dest)?dest:m.cells.Contains(source)?source:m.cells[m.cells.Count/2];
                if(m.Burst) m.origin=m.cells.First(c=>(c%Width>0 && m.cells.Contains(c-1) || c%Width<Width-1 && m.cells.Contains(c+1)) &&
                    (m.cells.Contains(c-Width)||m.cells.Contains(c+Width)));
            }
            if(swap){AddSquare(groups,dest,source);AddSquare(groups,source,dest);}
            if(groups.Count>0)Expand(groups);
            return groups;
        }
        public void Fall(HashSet<int> removed, int pin)
        {
            for(int col=0;col<Width;col++)
            {
                int first=col;
                for(int roof=col;roof<=Count+col;roof+=Width)
                {
                    if(roof<Count && !Fixed(roof))continue;
                    FillSegment(first,roof,removed,pin);
                    if(roof<Count)fallDistance[roof]=0;
                    first=roof+Width;
                }
            }
        }
        void FillSegment(int first,int roof,HashSet<int> removed,int pin)
        {
            int source=first,spawnRow=Height;
            for(int target=first;target<roof;target+=Width)
            {
                if(target==pin){fallDistance[target]=0;continue;}
                while(source<roof && (source==pin || removed.Contains(source)))source+=Width;
                if(source<roof)
                {
                    runes[target]=runes[source];fallDistance[target]=(source-target)/Width;
                    source+=Width;
                }
                else
                {
                    runes[target]=new Rune(random.Next(5));
                    // Below an ice shelf new runes appear in the empty sockets, never through the ice.
                    fallDistance[target]=roof<Count?0:spawnRow++-target/Width;
                }
            }
        }
    }
}
