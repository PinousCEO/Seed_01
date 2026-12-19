using System;

namespace SevenBells
{
    // The five workshops share the expedition combat loop. Each workshop pairs its
    // board objective with one environment, a local bestiary and a three-room route.
    internal sealed class WorkshopDungeon
    {
        internal const int Lockyard = 4, Glasshouse = 5, Lampworks = 6, Garden = 7, Ferry = 8;
        internal const int Rooms = 3;
        internal readonly int Mode, Habitat;
        internal readonly string Name, Art, Task, Rules, Goal, Walker, Shooter, Guardian;
        readonly int[][] lanes;
        internal readonly bool PaysStones;

        WorkshopDungeon(int mode, int habitat, string name, string art, string task, string rules,
            string goal, string walker, string shooter, string guardian, bool stones, params int[][] lanes)
        {
            Mode=mode; Habitat=habitat; Name=name; Art=art; Task=task; Rules=rules; Goal=goal;
            Walker=walker; Shooter=shooter; Guardian=guardian; PaysStones=stones; this.lanes=lanes;
        }

        internal static readonly WorkshopDungeon[] Routes = {
            new(Lockyard,3,"강돌 석공소","sluice","바위 옆에서 매치해 길 내기",
                "바위 옆에서 보석을 맞추면 한 겹이 깨집니다. 금빛 홈이 있는 바위는 홈이 난 쪽에서 먼저 깨세요. 안쪽 한 겹은 어느 쪽에서든 깰 수 있습니다.",
                "바위","자갈 두더지","쐐기 소라게","석공장 비버",false,
                new[]{0,-1,-1,1,-1,-1},new[]{-1,1,0,-1,0,-1},new[]{0,-1,-1,-1,-1,1}),
            new(Glasshouse,4,"서리등 온실","bulbs","얼음 아래 구근 발굴",
                "얼음 속 보석을 맞추면 한 겹이 녹습니다. 얇은 얼음은 옆 3매치로, 두꺼운 얼음은 옆 4매치로도 깰 수 있습니다. 두 칸이 녹으면 구근이 피고 적이 감속합니다. 흰 모서리는 다음 결빙 자리입니다.",
                "구근","눈꽃 산토끼","고드름 박새","서리등 사슴",true,
                new[]{-1,0,-1,-1,1,-1},new[]{1,-1,-1,0,-1,1},new[]{-1,0,-1,-1,1,-1}),
            new(Lampworks,1,"반딧불 유리공방","glass","유리구슬을 합쳐 등불 빚기",
                "색 보석을 맞춰 남은 구슬을 셋씩 합치면 등불 하나와 보호막 8%를 얻습니다. 큰 등불이 필요한 방은 네 구슬로 둘을 켜거나, 세 구슬씩 합쳐 불씨를 채우세요. 큰 등불은 수호자의 전진과 다음 가마 공격을 막습니다.",
                "등불","유리꼬리 도마뱀","심지 반딧불","가마 도롱뇽",true,
                new[]{-1,1,-1,0,-1,-1},new[]{0,-1,1,-1,-1,0},new[]{1,-1,-1,-1,-1,1}),
            new(Garden,11,"물냉이 정원","cress","샘에서 꽃밭까지 물길 잇기",
                "젖은 칸을 맞추면 매치 전체로 물이 퍼집니다. 물길 옆에서 맞추면 맞닿은 칸만 젖습니다. 6단계부터 꽃밭은 젖은 칸과 함께 맞춰야 피어납니다.",
                "꽃밭","새싹 개구리","꽃우산 소금쟁이","연못등 거북",false,
                new[]{0,-1,0,-1,-1,-1},new[]{-1,0,-1,1,-1,0},new[]{-1,1,-1,-1,-1,0}),
            new(Ferry,15,"바람개비 나루","wind","네 보석을 돌려 돛 펼치기",
                "네 보석 사이의 축을 누르면 시계 방향으로 회전합니다. 회전 직후 매치가 생기면 돛이 펴지고 선두 적을 밉니다. 물빛으로 표시된 열이 있으면 그중 한 칸을 매치에 넣으세요. 돛이 펴지면 물길이 바뀝니다. 준비 회전도 한 턴입니다.",
                "돛","돛깃 퍼핀","연꼬리 가오리","풍차날개 왜가리",false,
                new[]{-1,-1,1,-1,0,-1},new[]{0,-1,-1,1,1,-1},new[]{1,-1,-1,-1,0,-1})
        };
        internal static WorkshopDungeon For(int mode) =>
            mode>=Lockyard && mode<=Ferry ? Routes[mode-Lockyard] : null;
        // Shared pigments for the court joints, surrounding ground and rune settings.
        internal (int Shade,int Face,int Rim,int Inlay) Materials => Mode switch {
            Lockyard   => (0x536460,0x77827b,0xb1a587,0x698d88),
            Glasshouse => (0x526b68,0x778f87,0xadc6ba,0x718e90),
            Lampworks  => (0x44363e,0x645361,0xac8067,0x709889),
            Garden     => (0x405f53,0x668773,0xacb693,0x78a196),
            Ferry      => (0x65533e,0x907b61,0xbda57a,0x678888),
            _=>throw new ArgumentOutOfRangeException()
        };
        internal string TexturePath(string part) => "Watermill/Workshops/"+Art+"-"+part;
        internal string Species(int kind) => kind switch {
            0=>Walker, 1=>Shooter, 3=>Guardian, _=>throw new ArgumentOutOfRangeException(nameof(kind))
        };
        internal RegionalEncounter Encounter(int region,int room)
        {
            bool last=room==Rooms;
            return new RegionalEncounter {
                Phase=last?"최종 보스":room==1?"도입":"응용", Lanes=lanes[room-1], LeaderKind=last?3:-1,
                TargetHealth=last?170+region*37:DungeonChallenge.TroopHealth(region)*(72+12*room)/100,
                ReserveCount=room==1?0:1, ReserveKind=Mode%2, Interval=3
            };
        }
        internal int Payout(int region) => PaysStones ? 5+region/3 : 75+region*9;
        internal static int FlowerHeal(int stage) => stage<=5?8:stage<=7?5:3;
        internal static int ExtraReserves(int mode,int stage,int room)
        {
            if(mode!=Lockyard && mode!=Garden && mode!=Ferry)return 0;
            int pressure=stage-3;
            if(mode==Ferry && stage>=9)pressure--;
            return pressure<=0?0:(pressure+room-1)/Rooms;
        }
    }
}
