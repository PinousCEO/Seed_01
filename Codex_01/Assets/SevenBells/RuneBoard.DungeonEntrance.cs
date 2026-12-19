using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    public sealed partial class RuneBoard
    {
        // Only a fresh dungeon entrance is composed. Later rooms carry the player's
        // board, including stored stars, engravings and weapon cores.
        internal void PrepareDungeonEntrance(BellBattle battle)
        {
            bool beads=battle.Dungeon==WorkshopDungeon.Lampworks;
            int length=battle.Dungeon==2 || (beads && battle.Workshop.NeedsLargeLamp)?4:3;
            var choices=new List<(int[] line,int gap,int donor)>();
            for(int start=0;start<Count;start++)
            foreach(int stride in new[]{1,Width})
            {
                if(start+(length-1)*stride>=Count || (stride==1 && start%Width+length>Width))continue;
                var line=new int[length];
                for(int j=0;j<length;j++)line[j]=start+j*stride;
                if(line.Any(i=>Rock(i) || runes[i].coin) || !WorksOnGoal(battle,line))continue;
                foreach(int gap in line)
                {
                    // Before a four-match the gap must separate the three aligned pieces.
                    if(length==4 && (gap==line[0] || gap==line[length-1]))continue;
                    if(beads && (runes[gap].glass || line.Any(i=>i!=gap && !runes[i].glass)))continue;
                    if(battle.Dungeon==WorkshopDungeon.Ferry)
                    {
                        for(int hub=0;hub<Count;hub++)
                        {
                            if(!RotorFits(hub) || !battle.Workshop.HubInChannel(hub))continue;
                            var ring=RotorCells(hub);
                            int at=Array.IndexOf(ring,gap);
                            if(at<0 || ring.Count(i=>Array.IndexOf(line,i)>=0)!=1)continue;
                            choices.Add((line,gap,ring[(at+3)%4]));
                        }
                    }
                    else foreach(int donor in new[]{gap-Width,gap+Width,gap-1,gap+1})
                    {
                        if(CanSwap(gap,donor) && !runes[donor].glass && Array.IndexOf(line,donor)<0)
                            choices.Add((line,gap,donor));
                    }
                }
            }
            if(choices.Count==0){EnsureMove();return;}
            var chosen=choices[random.Next(choices.Count)];
            int colour=battle.TrialInk>=0?battle.TrialInk:random.Next(5);
            for(int i=0;i<Count;i++)if(runes[i].Plain)runes[i]=new Rune(-1);
            if(beads)runes[chosen.donor]=new Rune(4){glass=true};
            else
            {
                foreach(int i in chosen.line)runes[i]=new Rune(colour);
                runes[chosen.donor]=new Rune(colour);
            }
            runes[chosen.gap]=new Rune((colour+1+random.Next(4))%5);
            for(int cell=0;cell<Count;cell++)
            {
                if(runes[cell].color>=0)continue;
                int first=random.Next(5);
                for(int offset=0;offset<5;offset++)
                {
                    runes[cell].color=(first+offset)%5;
                    if(Rock(cell) || !TripleAt(cell))break;
                }
            }
        }

        bool WorksOnGoal(BellBattle battle,int[] line)
        {
            var workshop=battle.Workshop;
            switch(battle.Dungeon)
            {
                case 1:return Array.IndexOf(line,battle.VaultCoinCell-Width)>=0;
                case Belfry.Mode:return line.Any(m=>Enumerable.Range(0,Count).Any(i=>battle.RuneSealed(i) && Adjacent(i,m)));
                case WorkshopDungeon.Lockyard:
                    bool marked=Enumerable.Range(0,Count).Any(i=>workshop.Seam(i)>0);
                    return line.Any(m=>Enumerable.Range(0,Count).Any(i=>(!marked || workshop.Seam(i)>0) && workshop.CanChip(i,m)));
                case WorkshopDungeon.Glasshouse:return line.Any(Frozen);
                case WorkshopDungeon.Garden:return line.Any(i=>workshop.Water[i]) && line.Any(i=>!workshop.Water[i]);
                case WorkshopDungeon.Ferry:return workshop.SailChannel<0 || line.Any(i=>i%Width/2==workshop.SailChannel);
                default:return true;
            }
        }
    }
}

