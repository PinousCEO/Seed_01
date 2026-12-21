using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    public sealed partial class BellBattle
    {
        // Inspect only the immediate matches, without falling, drawing replacements or consuming the RNG.
        internal bool TryHint(out int first,out int second)
        {
            // Keep the opening gesture and special trips on their original path.
            if(Dungeon==0 && (TripMode!=Trip.Ordinary || Region==0 && room==1 && turn==0))
                return board.TryFindSwap(out first,out second);
            first=second=-1;
            int best=0;
            var before=(Rune[])board.runes.Clone();
            try{
                bool rotor=Dungeon==WorkshopDungeon.Ferry;
                for(int i=0;i<RuneBoard.Count;i++){
                    for(int dir=0;dir<(rotor?1:2);dir++){
                        int j=i+(dir==0?1:RuneBoard.Width);
                        if(rotor ? !RuneBoard.RotorFits(i) : !board.CanSwap(i,j))continue;
                        if(!rotor)board.Swap(i,j);
                        var matches=rotor?board.Rotate(i):board.Matches(j,i);
                        if(matches.Count>0){
                            int points=Dungeon==0?ExpeditionHintValue(matches):HintValue(matches);
                            if(points>best){
                                best=points;first=i;second=rotor?-1:j;
                            }
                        }
                        Array.Copy(before,board.runes,before.Length);
                    }
                }
                // Some ferry positions need a setup rotation. Prefer a two-move sail over a blind turn.
                if(rotor && best==0){
                    var middle=new Rune[RuneBoard.Count];
                    for(int i=0;i<RuneBoard.Count;i++){
                        if(!RuneBoard.RotorFits(i))continue;
                        board.Rotate(i);
                        Array.Copy(board.runes,middle,middle.Length);
                        for(int j=0;j<RuneBoard.Count;j++){
                            if(!RuneBoard.RotorFits(j))continue;
                            var next=board.Rotate(j);
                            if(next.Count>0){
                                if(first<0)first=i;
                                if(next.Any(Workshop.FillsSail)){first=i;return true;}
                            }
                            Array.Copy(middle,board.runes,middle.Length);
                        }
                        Array.Copy(before,board.runes,before.Length);
                    }
                }
            }
            finally {Array.Copy(before,board.runes,before.Length);}
            return first>=0;
        }

        int ExpeditionHintValue(List<RuneMatch> matches)
        {
            int value=0;
            bool createsPower=false,usesEssence=false,urgent=false;
            foreach(var m in matches){
                value+=m.cells.Count;
                // A wave can clear four cells without actually making a special gem.
                createsPower|=m.prize!=RunePower.None;
                foreach(int cell in m.cells){
                    var rune=board.runes[cell];
                    if(rune.essence && SkillReady(rune.owner<0?hero:rune.owner))usesEssence=true;
                }
                var foe=VolleyTarget(m);
                if(foe==null)continue;
                if(m.color==RaidCodex.Weakness(foe.species))value+=2;
                if(foe.frozen==0 && foe.y<=1)value+=2;
                if(foe.frozen==0 && (NextIntent(foe) is Intent.Breach or Intent.Shoot))urgent=true;
                if(foe==regionalLeader && m.color==CounterColor || UrgentEscort(foe))urgent=true;
            }
            // Demonstrate the round-three lesson when possible. Otherwise defend the gate first.
            if(createsPower)value+=Region==0 && room==3 && turn==0?150:5;
            if(urgent)value+=60;
            if(usesEssence)value+=10;
            return value;
        }

        int HintValue(List<RuneMatch> matches)
        {
            int value=matches.Sum(m=>m.cells.Count);
            if(!PuzzleObjectivePending)return value;
            switch(Dungeon){
                case 1:
                    if(VaultReleaseCell(matches)>=0)value+=120;
                    foreach(var m in matches)
                        foreach(int cell in m.cells)
                            if(cell<VaultCoinCell && cell%RuneBoard.Width==VaultCoinCell%RuneBoard.Width)value+=120;
                    break;
                case 2:
                    foreach(var m in matches){
                        if(m.wildcard)continue;
                        if(m.cells.Count>=4 || m.cells.Any(cell=>board.runes[cell].engraved))value+=100;
                        if(m.color==TrialInk && (m.cells.Count>=4 || NeedsInk && TrialMarks>0))value+=140;
                    }
                    break;
                case Belfry.Mode:
                    LocateSealHits(matches);
                    foreach(var m in matches)
                        foreach(var hit in m.sealHits)value+=hit.cell%RuneBoard.Width/2==ResonantChannel?200:100;
                    break;
                case WorkshopDungeon.Lockyard:
                    for(int i=0;i<RuneBoard.Count;i++)
                        if(Workshop.Rocks[i]>0 && matches.Any(m=>m.cells.Any(cell=>Workshop.CanChip(i,cell))))value+=100;
                    break;
                case WorkshopDungeon.Glasshouse:
                    for(int i=0;i<RuneBoard.Count;i++)
                        if(board.Frozen(i) && matches.Any(m=>Workshop.Thaws(i,m)))value+=100;
                    break;
                case WorkshopDungeon.Lampworks:
                    foreach(var m in matches)if(m.glass)value+=m.cells.Count>=4?400:100;
                    break;
                case WorkshopDungeon.Garden:
                    foreach(var m in matches){
                        bool crosses=m.cells.Any(i=>Workshop.Water[i]);
                        foreach(int i in m.cells)
                            if(!Workshop.Water[i] && Workshop.Waters(Workshop.Water,i,crosses))value+=Workshop.Beds[i]?500:60;
                    }
                    break;
                case WorkshopDungeon.Ferry:
                    if(matches.Any(Workshop.FillsSail))value+=100;
                    break;
            }
            return value;
        }
    }
}
