using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    [Serializable]
    public struct Rune
    {
        public int color;
        public bool coin, engraved, star, thread, essence;
        public int owner;
        public bool Plain => !coin && !engraved && !star && !thread && !essence;
        public Rune(int color) { this.color = color; owner=-1; coin = essence = engraved = star = thread = false; }
    }

    public sealed class RuneMatch
    {
        public readonly List<int> cells = new List<int>();
        internal List<(int cell, Foe caster)> sealHits;
        internal AugmentMatchState? augmentState;
        public bool horizontal, vertical, wildcard;
        public int origin, color;
        public bool Burst => horizontal && vertical && !wildcard;
    }

    public sealed class RuneBoard
    {
        public const int Width = 6, Height = 5, Count = Width * Height;
        public readonly Rune[] runes = new Rune[Count];
        public readonly int[] fallDistance = new int[Count];
        readonly System.Random random;
        // Cells the player cannot pick up this turn. They still fall and still match.
        public Func<int,bool> Sealed;
        bool Held(int cell) => runes[cell].coin || (Sealed!=null && Sealed(cell));
        public RuneBoard(System.Random random)
        {
            this.random=random;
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
        public void Swap(int a, int b) { (runes[a], runes[b]) = (runes[b], runes[a]); }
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
                    if (!runes[i].coin && !runes[j].coin) Swap(i,j);
                }
                if (!HasTriple() && HasMove()) return;
            }
            // A star guarantees a legal swap even on a board packed with stored specials.
            // Restore every original piece before granting it, preferring an ordinary socket.
            Array.Copy(original, runes, Count);
            int slot = -1;
            for (int i = 0; i < Count && slot < 0; i++) if (runes[i].Plain && !Held(i) && (i % Width < Width - 1 && !Held(i + 1) || i % Width > 0 && !Held(i - 1))) slot = i;
            if (slot < 0) slot = Array.FindIndex(runes, r => r.Plain);
            if (slot < 0) slot = Array.FindIndex(runes, r => !r.coin && !r.essence);
            runes[Math.Max(0, slot)].star = true;
        }
        public bool HasMove()
        {
            for (int a=0;a<Count;a++)
            {
                if (Held(a)) continue;
                if (a%Width<Width-1 && !Held(a+1) && MakesMatch(a,a+1)) return true;
                if (a+Width<Count && !Held(a+Width) && MakesMatch(a,a+Width)) return true;
            }
            return false;
        }
        bool MakesMatch(int a,int b)
        {
            if (runes[a].star || runes[b].star) return true;
            Swap(a,b);
            bool matched=HasTriple();
            Swap(a,b);
            return matched;
        }
        bool HasTriple()
        {
            for (int i=0;i<Count;i++)
            {
                var rune=runes[i];
                if (rune.star || rune.coin) continue;
                if (i%Width>=2 && SameColor(i-1,rune.color) && SameColor(i-2,rune.color)) return true;
                if (i>=2*Width && SameColor(i-Width,rune.color) && SameColor(i-2*Width,rune.color)) return true;
            }
            return false;
        }
        bool SameColor(int cell,int color) => !runes[cell].coin && !runes[cell].star && runes[cell].color==color;
        public List<RuneMatch> Matches(int dest = -1, int source = -1)
        {
            if (Adjacent(dest, source) && (runes[dest].star || runes[source].star))
            {
                int star = runes[dest].star ? dest : source;
                int color = runes[star == dest ? source : dest].color;
                var m = new RuneMatch { wildcard=true, horizontal=true, origin=dest, color=color };
                for (int i=0;i<Count;i++) if (!runes[i].coin && (i==star || runes[i].color==color)) m.cells.Add(i);
                return new List<RuneMatch>{m};
            }
            var groups = new List<RuneMatch>();
            for (int axis=0;axis<2;axis++)
            for (int line=0;line<(axis==0?Height:Width);line++)
            {
                int step=axis==0?1:Width, start=axis==0?Width*line:line;
                int length=axis==0?Width:Height;
                for (int p=0;p<length;)
                {
                    int first=p++, i=start+first*step;
                    while (p<length && !runes[i].coin && !runes[i].star && SameColor(start+p*step,runes[i].color)) p++;
                    if (p-first<3) continue;
                    var m=new RuneMatch{horizontal=axis==0,vertical=axis==1,color=runes[i].color};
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
            return groups;
        }
        public void Fall(HashSet<int> removed, int pin)
        {
            for(int col=0;col<Width;col++)
            {
                var keep=new Queue<int>();
                int spawnRow=Height;
                for(int i=col;i<Count;i+=Width) if(i!=pin && !removed.Contains(i)) keep.Enqueue(i);
                for(int i=col;i<Count;i+=Width)
                {
                    if(i==pin){fallDistance[i]=0;continue;}
                    if(keep.Count>0){
                        int source=keep.Dequeue();runes[i]=runes[source];fallDistance[i]=(source-i)/Width;
                    } else {
                        runes[i]=new Rune(random.Next(5));fallDistance[i]=spawnRow++-i/Width;
                    }
                }
            }
        }
    }
}
