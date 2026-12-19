using System;

namespace SevenBells
{
    public sealed partial class RegionalEncounter
    {
        // One character per room. Lowercase mirrors a formation, . is a respite,
        // S is a sentinel and G a guardian. The original ledger supplies payouts only.
        // Each group of four ends at the encounter following a crossroads.
        readonly struct Route
        {
            internal readonly int Troop,Sentinel,Guardian,Advance;
            internal readonly string Rooms,Escort;
            internal Route(int troop,int sentinel,int guardian,int advance,string escort,string rooms)
            {
                Troop=troop;Sentinel=sentinel;Guardian=guardian;Advance=advance;
                Rooms=rooms.Replace(" ","");Escort=escort;
            }
        }
        static readonly Route[] routes={
            new( 28, 160,  620,0,"0....4","ABcD aBE. S.bF cDaH eF.G"),
            new( 45, 235,  920,0,"1....0","BAfb cFh. S.Be fBHd bJf. G"),
            new( 57, 308, 1190,0,".0..1.","ACbc DdH. S.cD iCeD cHIb .G"),
            new( 69, 396, 1540,0,"4....1","BDae DhiB .S.d HeId JhDk L.G"),
            new( 84, 490, 1840,1,"01...0","AEfH eKbd .S.d DiFe KbjH KF.G"),
            new(108, 615, 2190,1,"0...21","BCei cDI. h.S. EdLi CiHc Kei. G"),
            new(116, 725, 2540,1,".4..10","AHeb JhE. F.S. kbHj KfJi HKeB .G"),
            new(125, 830, 2810,1,"12...0","BFci FeB. jk.S .DfJ clhF ciFL F.G"),
            new(145, 950, 3150,1,"0...04","ADil CdKi lH.S .eLi DhM. SkdL kM.G"),
            new(153,1070, 3430,1,".1..24","BeHf iFmE Jh.S .kFj ImH. SflE mJi. G"),
            new(178,1160, 3820,1,"11...0","BfJh CeMf jEi. S.Kb FkHm J.S. iMjF f.G"),
            new(186,1290, 4130,1,".4..11","AEkH eIjK fNeH .S.i KeMk Hj.S .NiK lh.G"),
            new(199,1410, 4490,1,"01..2.","CdLc ElHi mIeL .S.k dMcN iH.S .lNk dLk. G"),
            new(216,1580, 4760,2,"4...01","BHjF kMeJ iHnF j.S. KeJm FkJ. S.iN lHjI .G"),
            new(232,1690, 5100,2,"10..41","BFkm eJhF iMnK e.S. HfNi JhKm .S.e MjFi J.G"),
            new(255,1810, 5450,2,".2..14","ACli hDmL iKeN c.S. HlDi MkNc h.S. NlMj kK.G"),
            new(267,1940, 5700,2,"14..0.","BFjI dFeM iHjL mK.S .ihN mLiJ k.S. eMnI jNh. G"),
            new(298,2200, 6230,2,"02..41","AEkD hIlM kNeM iL.S .hdK lMiN jn.S .LeM kNiK .G"),
            new(317,2390, 6650,2,"41..10","CEil fKmN iDlJ nEc. S.Mk MlNi hEd. S.Jn LmKi k.G"),
            new(338,2600, 7150,2,"14..21","BHiJ dKeM lFnH kJm. S.Ni LmKn jHiM .S.f NjKl mJ.G")
        };

        // Lane digit = role (0 walker, 1 shooter, 2 caller, 4 armored).
        // Depth is counted from the gate. Pairing close and distant enemies makes
        // the foremost lane actionable even when a reinforcement is on the way.
        static (string ranks,string depth,int power,int count,int reserve,int delay) Formation(char code) => code switch {
            'A'=>(".0..0.","555555", 85,0,0,0),
            'B'=>("1...0.","555545", 94,0,0,0),
            'C'=>(".2.0..","565455", 90,1,0,3),
            'D'=>("0.4..1","454555",100,0,0,0),
            'E'=>(".10.0.","553535",105,1,0,3),
            'F'=>("1..0.1","555355",114,1,1,3),
            'H'=>("0.10.0","355453",117,1,0,2),
            'I'=>(".02.14","535554",123,2,0,3),
            'J'=>("1.4.01","453534",128,1,1,2),
            'K'=>(".0401.","533345",136,2,4,3),
            'L'=>("02.1.0","354443",140,2,1,2),
            'M'=>("10.041","435334",148,2,0,2),
            'N'=>("021.40","354433",158,2,1,2),
            '.'=>(".0..1.","666666", 76,0,0,0),
            'S'=>("0.4.1.","454555",100,1,0,3),
            'G'=>("......","555555",100,1,0,3),
            _=>throw new InvalidOperationException("Unknown formation "+code)
        };

        internal int EscortHealth {get;private set;}
        static void Compose(Region[] ledger)
        {
            if(ledger.Length!=routes.Length)throw new InvalidOperationException("Chapter count");
            for(int region=0;region<ledger.Length;region++){
                var route=routes[region];
                var rooms=ledger[region].rounds;
                if(route.Rooms.Length!=rooms.Length)throw new InvalidOperationException("Route "+(region+1));
                int sentinels=0;
                for(int i=0;i<rooms.Length;i++){
                    char mark=route.Rooms[i], code=char.ToUpperInvariant(mark);
                    bool boss=code=='G', mid=code=='S', rest=code=='.';
                    var (ranks,depth,power,count,reserve,delay)=Formation(code);
                    if(boss)ranks=route.Escort;
                    if(mid && ++sentinels>1){ranks="1.24.0";depth="454355";count=2;reserve=1;}
                    bool mirror=char.IsLower(mark) || (mid && (region+sentinels)%2==0);
                    // The first rooms teach aiming. A peaceful room before each
                    // guardian leaves space to prepare a special rune for the opening.
                    int step=rest?0:Math.Min(route.Advance+(i*3>=rooms.Length*2?1:0),i<3?1:3);
                    // Foreshadow the shorter approach in the late chapters. Introduce
                    // one close flank at a time before advancing the entire formation.
                    bool flank=region>=5 && i>=4 && (code=='K' || code=='H' || code=='M' || code=='I');
                    if(region>=13 && i<19-region+6)step=Math.Min(step,1);
                    var room=rooms[i];
                    room.Phase=boss?"최종 보스":mid?"중간 보스":rest?"정비":i<3?"도입":i<rooms.Length/2?"학습":i*4<rooms.Length*3?"응용":"종합";
                    room.LeaderKind=boss?3:mid?4:-1;
                    room.ReserveCount=count;room.ReserveKind=reserve;room.Interval=delay;
                    room.Lanes=new int[BellBattle.Columns];room.rows=new int[BellBattle.Columns];
                    room.EscortHealth=route.Troop;
                    room.TargetHealth=boss?route.Guardian*(108+region*3)/100:mid?route.Sentinel*(sentinels>1?125:100)/100:
                        (route.Troop*power+50)/100;
                    for(int x=0;x<BellBattle.Columns;x++){
                        int j=mirror?5-x:x;
                        int kind=ranks[j]=='.'?-1:ranks[j]-'0';
                        room.Lanes[x]=kind;
                        int advance=kind==1?Math.Min(1,step):step;
                        if(flank && (kind==0 || kind==4) && j<3)advance=Math.Min(3,step+1);
                        if(region>=5 && (mid || boss) && kind==0)advance=3;
                        room.rows[x]=Math.Max(region<3 || mid?2:1,depth[j]-'0'-advance);
                    }
                }
            }
        }
    }
}
