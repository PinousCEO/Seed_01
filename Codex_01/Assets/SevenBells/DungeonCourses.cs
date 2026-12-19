using System;
using System.Collections.Generic;
using System.Linq;

namespace SevenBells
{
    // One row per rank, one field per room. Board addresses run A1 (bottom left) to F5.
    internal static class DungeonCourses
    {
        internal readonly struct Vault
        {
            readonly string[] drops;
            readonly string[] heights;
            internal Vault(string heights, string rooms) { this.heights=heights.Split('/'); drops=rooms.Split('/'); }
            internal int Goal(int room) => drops[room-1].Length;
            internal int Cell(int room, int recovered) => (heights[room-1][recovered]-'0')*RuneBoard.Width+drops[room-1][recovered]-'A';
        }
        internal static readonly Vault[] Vaults={
            // Straight drops, crossing columns, then a three-drop relay.
            new("1/2/3","B/D/E"), new("2/2/3","E/D/B"), new("2/3/4","C/E/A"), new("2/3/23","D/B/BE"), new("3/3/32","B/F/DA"),
            new("3/3/43","E/A/FC"), new("3/23/33","C/EC/BF"), new("3/33/43","D/FB/AE"), new("32/43/43","CB/AE/FD"), new("33/43/432","ED/BF/ACF")
        };
        internal readonly struct Trial
        {
            readonly string marks,inks;
            internal Trial(string marks,string inks){this.marks=marks;this.inks=inks;}
            internal int Goal(int room)=>marks[room-1]-'0';
            internal int Ink(int room)=>inks[room-1]=='.'?-1:inks[room-1]-'0';
        }
        internal static readonly Trial[] Trials={
            // One uncoloured lesson, then a new ink at each change of room.
            new("11223","....."),new("11233","...10"),new("12234","..023"),new("12344",".3102"),new("13344","04132"),
            new("23445","13240"),new("23455","20413"),new("24556","34021"),new("34566","41203"),new("35667","12034")
        };
        // A star gives a rock two layers. H/V specifies the open faces of its outer layer.
        internal static readonly string[] Quarry={
            // Offset pairs leave a free approach, then seams alternate by flank.
            "C2 D4/B2 D3* E4/B2 C3* D4 E2* E3",
            "C3 E2/C2* B4 E3/A3 C2* C4 E3* F2",
            "B2 D3 E4/A3 B2* D4 E3/B2*H B4 D2 D3* E4 F3",
            "C2*V D4 E3/B2 D2*H C4 E3*/A2 B4*V C3 D2 E4*H F3",
            "B3 C2*V D4 F3/A3 B4*H C2 D3* E2/B2*V B4 C3* D2 E4*H F3",
            "A3 B2*V D4* E2/B2*H B4 C3 D2*V E3/A2 B4* C3*H D2*V D4 E3 F4",
            "B2*H C4 D2 E3*V/A3 B2*H D3 E4*V F2/A3 B2*H C4*V D3 E2*H E4 F3",
            "A2 B4*H C3 D2*V E4/B2*V C4 D2*H D3 E4 F3/B2*H B4 C3*V D2 D4*V E3*H F4",
            "A3 B2*H D4*V E2 F3/B2*V C4*H D2*V D3 E4 F2/A2 B3*V C2*H C4 D3*V E2 E4*H F3",
            "B2*V C4*H D3 E2*V F4/A3 B4*H C2*V D4*H E2 F3/B2*H B4*V C3 D2*H D4*V E3*H F2 F4"
        };
        internal readonly struct Winter
        {
            readonly string[] order;
            readonly string delays;
            internal readonly int Mirror;
            internal readonly bool Deep;
            internal Winter(string rooms,string delays,int mirror,bool deep=false){order=rooms.Split('/');this.delays=delays;Mirror=mirror;Deep=deep;}
            internal string Order(int room)=>order[room-1];
            internal int Delay(int room)=>delays[room-1]-'0';
        }
        internal static readonly Winter[] Greenhouse={
            // The opening teaches the two starting beds. Later waves cross the
            // board before the previous pair would normally have been harvested.
            new("01/012/0123","032",0),new("10/120/1302","042",1),new("20/213/4021","032",2,true),
            new("012/230/2140","432",0,true),new("102/1340/3014","432",1,true),new("210/4201/0243","332",2,true),
            new("321/0432/4031","322",3,true),new("130/3140/12043","322",0,true),
            new("0231/2314/30124","321",3,true),new("3120/40231/43021","321",1,true)
        };
        internal readonly struct Glass
        {
            readonly string goals;
            readonly string[] seeds;
            internal readonly int LargeFrom;
            internal Glass(string goals,int largeFrom,string rooms){this.goals=goals;LargeFrom=largeFrom;seeds=rooms.Split('/');}
            internal int Goal(int room)=>goals[room-1]-'0';
            internal string Seeds(int room)=>seeds[room-1];
        }
        internal static readonly Glass[] Glassworks={
            new("123",3,"B2 D2/C3/B4 D4"),new("123",3,"D3 F3/B3 D3/E2"),
            new("234",3,"C2 C4/C3 E3/B4 D4"),new("234",3,"C3 E3/B2 B4/A2 C2"),
            new("244",3,"D2 D4/A3 C3/C4 E4"),new("344",2,"B3 D3/E2 E4/A4 C4"),
            new("345",2,"C3 E3/B2 B4/A2 C2"),new("345",2,"B2 B4/D3 F3/B4 D4"),
            new("446",2,"D3 F3/B2 D2/C2 C4"),new("456",1,"C3 E3 F3/C2 C4/A4 C4")
        };
        // Water sources and unwatered flowerbeds are separated by a vertical bar.
        internal static readonly string[] Gardens={
            "D1 D2|D3/B2 C2|B4 E2/C3 D3|A3 D5 F1",
            "B5 B4|C3/F3 E3|E1 C4/C2 D2|A2 E4 F2",
            "C3 D3|B3 E3/B3 B4|B1 D5 E2/E3 E4|B2 C5 E1 F3",
            "D2 D3|B2 D5/E3 D3|C2 C4 F3/B3 C3|A4 D1 E5 F2",
            "C2 D2|A2 D5/D3 D4|B4 E1 F3/C3 D3|A1 C5 E4 F2",
            "D3 D4|B4 F3/B2 C2|A5 C4 E2/C3 D3|A3 B1 C5 E2 F4",
            "B3 C3|A3 C1 F4/D3 D4|B1 B4 D2 F5/C3 C4|A2 B5 C1 E3 F4",
            "D2 E2|A2 D5 F3/B4 C4|A2 C1 E4 F2/D3 D4|A1 B4 D1 F2 F5",
            "C3 C4|A1 B4 C1 E3/D2 D3|A2 B4 D5 F1/C2 D2|A1 A5 C4 D1 F2 F5",
            "C3 D3|A1 A5 F1 F5/B3 B4|A2 B5 D3 E1 F4/D2 D3|A2 B4 C1 D5 F1 F4"
        };
        // 0/1/2 = left, middle, right; a dot accepts a rotor match anywhere.
        internal static readonly string[] Ferries={
            "../012/2101","../210/1020","012/1201/21012","210/0210/01201","102/2012/12021",
            "2101/01210/201021","0121/21012/102120","1202/02120/210102",
            "1021/20102/12021","0212/12021/201210"
        };
        internal readonly struct Tower
        {
            internal readonly int Tolls, ShiftEvery;
            readonly string channels;
            internal Tower(int tolls,string channels,int shift=0){Tolls=tolls;this.channels=channels;ShiftEvery=shift;}
            internal int SealGoal(int room) => room==5?0:1+(room==2 || room==4?1:0)+(Tolls>=3?1:0)+(Tolls>=4 && room==4?1:0);
            internal int Channel(int room,int tolls){
                char c=channels[room-1];
                return c=='.'?-1:(c-'0'+(ShiftEvery==0?0:tolls/ShiftEvery))%3;
            }
        }
        internal static readonly Tower[] Belfries={
            new(1,"....."),new(1,"...1."),new(1,"..0.2"),new(1,".12.0"),new(1,".2012"),
            new(2,"01210"),new(2,"21012"),new(2,"12021"),new(2,"20102",2),new(2,"10201",2),
            new(2,"01201",1),new(2,"21021",1),new(3,"12102",2),new(3,"10120",2),new(3,"02012",1),
            new(3,"21020",1),new(3,"12021",1),new(3,"02101",1),new(3,"20212",1),new(3,"10210",1),
            new(4,"01201",2),new(4,"21012",2),new(4,"02120",2),new(4,"12010",1),new(4,"20102",1),
            new(4,"21010",1),new(4,"10102",1),new(5,"12012",2),new(5,"20120",1),new(5,"01210",1)
        };
        internal static string Room(string course,int room)=>course.Split('/')[room-1];
        internal static int Cell(string address)=>(address[1]-'1')*RuneBoard.Width+address[0]-'A';
        internal static IEnumerable<string> Places(string field)=>field.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        static readonly string[] Sides={"왼쪽","가운데","오른쪽"};
        internal static string Side(int channel)=>Sides[channel];
        static string Counts(int rooms,Func<int,int> value)=>string.Join("·",Enumerable.Range(1,rooms).Select(value));
        internal static string VaultCounts(int stage)=>Counts(3,Vaults[stage-1].Goal);
        internal const string VaultInstruction="금화 밑의 보석을 지워 바닥까지 내리세요.";
        internal static string Describe(int mode,int stage)
        {
            int i=stage-1;
            switch(mode){
                case 1: return "방별 금화 "+VaultCounts(stage)+"개. "+VaultInstruction;
                case 2: return "방별 각인 "+Counts(5,r=>Trials[i].Goal(r))+"개. "+(stage>=5?"잉크가 필요한 방은 각인을 새긴 뒤 지정색을 맞추세요.":stage==1?"4매치로 새기고 각인 보석을 다시 맞추면 하나 더 얻습니다.":"지정색 4매치는 추가 각인, 각인 보석 재매치는 1개입니다.");
                case Belfry.Mode:
                    var tower=Belfries[i];
                    return "방별 사슬 "+Counts(4,tower.SealGoal)+$"개. 타종 {tower.Tolls}회 중 마지막 한 번은 보스 방에서 울리세요.";
                case WorkshopDungeon.Lockyard: return "방별 바위 "+Counts(3,r=>Places(Room(Quarry[i],r)).Count())+"개. "+(stage<3?"두 겹 바위는 옆에서 두 번 맞추세요.":"금빛 홈이 난 면 옆에서 먼저 바위를 깨세요.");
                case WorkshopDungeon.Glasshouse:
                    var winter=Greenhouse[i];
                    return "방별 구근 "+Counts(3,r=>winter.Order(r).Length)+"개. 마지막 방은 최대 두 구근이 "+winter.Delay(3)+"턴 간격으로 얼어붙습니다.";
                case WorkshopDungeon.Lampworks:
                    var glass=Glassworks[i];
                    return "방별 등불 "+Counts(3,glass.Goal)+"개. "+glass.LargeFrom+"번째 방부터 구슬 4개를 합치거나 불씨를 모두 모으세요.";
                case WorkshopDungeon.Garden: return "꽃밭 "+Counts(3,r=>Places(Room(Gardens[i],r).Split('|')[1]).Count())+"곳 · 꽃마다 체력 "+WorkshopDungeon.FlowerHeal(stage)+"% 회복. "+(stage<6?"꽃밭까지 물을 이으세요.":"젖은 칸과 꽃밭을 함께 맞추세요.");
                case WorkshopDungeon.Ferry: return "방별 돛 "+Counts(3,r=>Room(Ferries[i],r).Length)+"개. "+(stage<6?"물빛이 닿은 열에서 회전 매치를 만드세요.":stage<9?"물길에 걸친 청동 축을 돌려 매치하세요.":stage==9?"둘째 방부터 물길 중앙의 축에서 매치하세요.":"물길 중앙의 축에서 매치하세요.");
                default:throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }
    }
}
