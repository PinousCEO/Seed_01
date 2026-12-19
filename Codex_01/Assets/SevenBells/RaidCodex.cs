using System;

namespace SevenBells
{
    public static class RaidCodex
    {
        public const int CommonCount = 50, Rooms = 7;
        public static readonly string[] StoriesByRoom={
            "첫 종이 침묵하자, 정찰대 앞에 마물이 나타났다.",
            "두 갈래에서 발소리가 들린다. 성문을 지켜야 한다.",
            "멀리서 봉화가 올랐다. 적이 지원군을 부르고 있다.",
            "쇳소리가 가까워진다. 장갑 부대가 문 앞에 섰다.",
            "성벽에 틈이 벌어졌다. 적이 빈 곳을 파고든다.",
            "남은 길은 다리 하나. 후위대가 마지막 방어선을 편다.",
            "일곱 번째 종 아래, 원정대를 기다리던 주인이 깨어났다."};
        public static readonly string[] Routes = {"물수제비 여울","재바람 분화구","초승달 수로","사금빛 모래굴","서리송곳 능선","이끼종 왕릉","태엽 종루","먹빛 서고","꿀등 정원","산호 등대",
            "종이등 포구","유리꽃 온실","은모래 역참","별기차 승강장","능금빛 과수원",
            "구름위 풍차","조수의 극장","오팔빛 광갱","비단바늘 숲","종언의 천문대"};
        static readonly string[] RouteKeys = {"brook","kiln","moon","dune","frost","root","clock","ink","hive","reef",
            "lantern","glass","caravan","rail","apple",
            "mill","opera","opal","silk","eclipse"};
        // Each chapter panel dramatizes this local creature's existing journal entry.
        static readonly int[] ChapterStoryKinds={4,1,0,3,3,3,0,1,3,3,0,3,2,3,3,2,3,3,3,3};
        static readonly string[] ChapterMissions={
            "범람하기 전에 물레방앗간의 수문을 잠가라","마지막 불씨를 폐광의 도공에게 돌려줘라","지워진 수로를 따라 밤나루의 등대를 찾아라","모래 아래 묻힌 대상단의 은화를 회수하라",
            "무너진 설벽을 지나 산장의 피난길을 지켜라","저녁 종이 멎기 전에 왕릉의 묘목을 옮겨라","황동 열쇠를 찾아 멈춘 대종을 울려라","흩어진 책갈피를 모아 금서를 봉인하라",
            "겨울 꿀을 지키며 여왕벌의 행렬을 호위하라","암초를 넘어 등대의 마지막 불을 밝혀라","심지가 꺼지기 전에 밤배를 포구로 이끌어라","유리 온실의 금 간 봉인을 복원하라",
            "사라진 대상단의 흔적을 샘까지 추적하라","마지막 별기차가 출발할 선로를 열어라","오래된 과수원을 지키며 첫 수확을 되찾아라","멎은 풍차를 돌려 공중 제분소를 깨워라",
            "조수에 잠긴 무대에서 잃어버린 악보를 찾아라","무너진 광도에 길을 내어 광부들을 구하라","끊어진 비단길을 이어 숲의 베틀을 되찾아라","일식이 끝나기 전에 천문대의 종을 울려라"};
        public static string Mission(int region)=>ChapterMissions[region];
        public static int StoryKind(int region) => ChapterStoryKinds[region];
        public static int Rounds(int region) => RegionalEncounter.Count(region);
        public static int TotalRounds => System.Linq.Enumerable.Sum(System.Linq.Enumerable.Range(0, Routes.Length), Rounds);
        public static string ChapterStory(int region)=>Stories[region*5+ChapterStoryKinds[region]];
        public static readonly string[] Species = {
            "꿀떡달팽이","방울날치","연꽃씨 해파리","맷돌가재","북울음메기",
            "숯밤벌레","부싯깃새","풀무나방","가마등도마뱀","재먹보산양",
            "먹물문어","낫달가오리","등불누에","탈껍질거미","그믐아귀",
            "항아리쥐며느리","돛날개도마뱀","바람구멍돌","톱등땅상어","혹주머니낙타",
            "눈뭉치담비","얼음부리제비","고드름소라","설벽멧돼지","빙하바다표범",
            "씨앗뿔풍뎅이","깃잎박각시","매듭뿌리구근","종등거북","고목뿔사슴",
            "열쇠생쥐","진자벌새","태엽거미","청동코뿔소","종갑거북",
            "자줏빛먹달팽이","접지학","붓꼬리너구리","걷는 금서","봉랍두꺼비",
            "꿀방울굼벵이","꽃가루말벌","등꽃구근","밀랍여왕곰","꿀단지딱정벌레",
            "산호고슴도치","진주해마","노래소라게","등불쥐가오리","암초바다코끼리",
            "등불게","심지반딧불","뱃고동소라","닻등문어","부표물개",
            "창잎카멜레온","수정벌새","꽃병도롱뇽","온실공작","유리뿔양",
            "나침반도마뱀","모래연매","물통선인장","은갑전갈","천막아르마딜로",
            "석탄두더지","차표까치","기적부엉이","기관차들소","짐칸거북",
            "능금고슴도치","씨총다람쥐","꽃술박쥐","뿌리갈기멧돼지","접목오소리",
            "밀가루토끼","바람개비참새","풍낭두꺼비","풍차날개와이번","맷돌숫양",
            "조개가면새우","리본해룡","진주소프라노","파도막고래","악보가오리",
            "오팔족제비","등잔귀박쥐","광차쥐","수정턱천산갑","광맥소라",
            "바늘코땃쥐","비단꼬리나방","골무딱정벌레","베틀팔사마귀","실타래고양이",
            "별가루담비","유성제비","궤도해파리","일식뿔용","천칭거미"};
        public static readonly string[] Stories = {
            "징검다리 밑의 꿀을 핥아 껍데기가 호박색이 됐다.","여울을 뛰어넘을 때마다 빈 방울 하나를 남긴다.","가라앉은 연밥에서 작은 해파리들이 함께 깨어난다.","물레방앗간 맷돌을 굴리며 집게를 길렀다.","홍수 전날이면 배를 두드려 강둑에 소식을 전했다.",
            "꺼진 화로 깊은 곳에서 밤송이처럼 웅크린다.","날개를 털면 광부의 불쏘시개에 불이 붙는다.","폐광의 풀무에 모여 뜨거운 바람을 나눈다.","등판의 가마에 아직 마지막 도공의 불이 남았다.","잿더미에서 건져 낸 작은 불씨를 뿔에 매단다.",
            "수문지기의 해도에서 길 하나를 지워 버렸다.","갈고리 같은 지느러미로 수면에 초승달을 그린다.","밤나루의 꺼진 등불 안에서 알을 품는다.","백 년 동안 벗은 허물을 다리 밑에 쌓았다.","달이 숨는 밤마다 입속의 등을 밝혀 길손을 모은다.",
            "깨진 물항아리 속 소금을 먹으며 몸을 말았다.","바람장수의 천막을 닮은 돛이 등에 솟았다.","옛 우물 가장자리에서 휘파람으로 동료를 불렀다.","대상단이 묻어 둔 은화를 좇아 사막 밑을 가른다.","혹 속의 찬물은 모래폭풍 속에서도 얼지 않는다.",
            "산장 아이들이 굴린 눈덩이를 굴 삼아 살았다.","처마의 첫 얼음으로 부리를 갈아 둔다.","능선의 눈사태 소리를 등껍질에 담아 두었다.","빙벽을 들이받아 새끼들이 건널 길을 냈다.","등의 얼음판에 조난당한 새들을 태워 나르곤 했다.",
            "왕릉의 마지막 묘목을 뿔에 심고 걸어간다.","낙엽 사이에 숨으면 잎맥만 나방의 눈을 닮았다.","묘지기가 묶어 둔 뿌리를 풀자 처음 울었다.","왕이 잠든 뒤에도 등껍질의 종은 저녁마다 울린다.","이마의 가지에는 왕릉의 첫 봄이 남아 있다.",
            "종지기가 잃어버린 황동 열쇠를 꼬리에 달았다.","시계추의 박자를 듣고 날갯짓을 익혔다.","끊어진 태엽을 이으면 작은 발들이 더 생겨났다.","멈춘 대종을 울리려고 종루의 계단을 오르내린다.","깨진 종의 반쪽을 주워 제 등껍질로 삼았다.",
            "금지된 시집 위를 기어 시 한 줄을 등에 옮겼다.","사서가 접어 둔 책갈피가 밤새 날개를 폈다.","꼬리 끝에서 떨어진 글자들이 작은 짐승이 된다.","반납되지 않은 마법서들이 한 등가죽으로 묶였다.","서가의 봉인을 삼켜 배에 붉은 인장이 찍혔다.",
            "여왕의 겨울 꿀 한 방울을 등에 지고 자랐다.","마른 꽃밭의 마지막 꽃가루를 침 끝에 모은다.","해 질 무렵 꽃받침을 열어 일벌을 불러 모은다.","겨울마다 벌집을 품에 안고 숲을 건넜다.","꿀 저장고의 금 간 벽을 밀랍 갑옷으로 막았다.",
            "부서진 산호 조각들이 가시 끝에서 다시 자란다.","조개가 흘린 진주를 주둥이에 숨기고 다닌다.","썰물 때마다 소라껍질로 돌아올 길을 연주한다.","꺼진 등대의 렌즈를 달고 심해를 순찰한다.","난파선에 붙은 암초를 송곳니로 밀어냈다.",
            "뱃사공이 놓친 등을 집 삼아 물결을 건넌다.","꼬리의 불씨로 안개 낀 수로를 밝힌다.","썰물이 시작되면 빈 나루에 출항을 알린다.","가라앉은 배의 닻을 등에 지고 항구를 지킨다.","빨간 부표 사이에서 길 잃은 새를 건져 올린다.",
            "몸빛을 온실 창마다 다른 색으로 바꾼다.","날갯짓 한 번에 유리꽃의 이슬이 튄다.","갈라진 화병 안에 밤마다 물을 채운다.","꼬리를 펼치면 온실의 모든 창이 빛난다.","깨진 창 조각을 뿔에 녹여 붙인다.",
            "등의 바늘은 묻힌 샘을 향해 돌아간다.","상단의 연줄을 따라 새 길을 찾는다.","배 속 물을 한 방울씩 조난자에게 나눈다.","무너진 역참의 금고를 두 집게로 지켰다.","천막천으로 등딱지 틈새를 꿰맸다.",
            "막차가 떠난 선로 밑에서 석탄을 모은다.","반짝이는 검표 구멍을 눈처럼 모은다.","승객이 늦으면 짧게 세 번 운다.","별기차의 첫 기관을 이마에 이고 달린다.","주인 없는 가방을 등칸에 쌓아 둔다.",
            "가시 끝의 능금을 겨울 식량으로 남긴다.","잘 익은 씨만 골라 멀리 쏜다.","저녁마다 꽃술에 묻은 가루를 턴다.","묵은 뿌리를 갈아 어린 나무를 일으킨다.","부러진 가지를 등에 묶고 과수원을 돈다.",
            "밀가루 속에서 깨어나 구름빛 털이 됐다.","바람 방향이 바뀔 때마다 꼬리가 돈다.","볼에 바람을 모아 멎은 날개를 밀어 준다.","거대한 날개로 섬 한 바퀴의 바람을 부른다.","돌가루가 쌓일수록 둥근 뿔이 자란다.",
            "첫 공연에서 잃어버린 가면을 주웠다.","막이 오르면 붉은 지느러미를 편다.","물거품 한 알에 한 음씩 담아 띄운다.","긴 꼬리를 내려 조수의 종막을 알린다.","등에 남은 물결무늬가 오래된 악보다.",
            "광부의 모자에서 떨어진 돌을 굴린다.","귓속에서 새어 나오는 빛으로 길을 더듬는다.","버려진 광차에서 돌멩이 승객을 태운다.","막힌 갱도를 오팔빛 비늘로 열었다.","껍데기의 무늬는 사라진 갱도의 지도다.",
            "바늘 같은 코로 찢어진 잎을 기운다.","달빛을 받으면 꼬리실이 은빛으로 바뀐다.","재봉사가 잃어버린 골무 안에서 겨울을 났다.","두 앞발 사이에 밤새 비단을 짠다.","잠들면 꼬리가 작은 실타래처럼 말린다.",
            "잠든 관측자의 소매에서 별가루를 모은다.","유성보다 먼저 하늘의 균열을 지난다.","촉수 끝의 작은 위성이 서로를 돈다.","해와 달이 겹칠 때 두 뿔 사이에 불이 켜진다.","거미줄 양끝에 두 별의 무게를 단다."};
        public static string RouteKey(int region) => RouteKeys[region];
        public static string Key(int id) => RouteKey(id/5)+"-"+id%5;
        static readonly int[] RegionTraits={0,1,2,3,4,5,6,7,8,9,2,3,9,6,1,4,8,0,7,5};
        public static int TraitFor(int id) => RegionTraits[id/5];
        public static int Weakness(int id) => (id/5+id%5*2)%5;
        static readonly int[] BreachPower={2,2,3,7,4}, BaseHealth={3,2,4,40,6};
        static readonly int[] ExperienceByRole={2,3,4,12,5};
        public static int ExperienceFor(int species) => ExperienceByRole[species%5];
        public static int Breach(int id) => (BreachPower[id%5]*(36+id/5)+6)/12;
        // After chapter five the first-clear accessories cover every slot.
        // Ease back when the second sentinel and shorter approaches take over.
        static readonly int[] breachPercent={100,105,110,115,128,145,158,186,196,202,186,199,203,188,201,205,207,192,194,195};
        internal static int CampaignBreach(int id,bool leader)=>
            BellBattle.Percent(Breach(id),breachPercent[id/5]+(leader?id/5*2:0));
        public static int Armor(int id) => id%5==4?2:TraitFor(id)==6||TraitFor(id)==3?1:0;
        public static int Health(int id,int room) => (id%5==3?3:5)*(BaseHealth[id%5]+room+Math.Max(0,room-4)+(id/5%3)+(id%5==3?room*2:0));
        public static int Period(int id) => 3+(id/5+id%5)%2;
        static readonly string[] Traits={
            "3번째 줄에 들어오면 한 번 방어도 +1.","체력이 절반 이하일 때 한 번 해독하고 방어도 +1.",
            "첫 감속이 걸리는 턴에는 감속을 무시합니다.","방어도가 남아 있으면 약점 이외의 속성 타격을 1 줄입니다 (최소 1).",
            "2번째 줄에 들어오면 한 번 방어도 +2.","중독으로 쓰러질 때 한 번 체력 1로 버팁니다.",
            "행동 주기가 끝나면 최대 체력의 1%를 회복합니다.","같은 행 아군이 쓰러지면 한 번 방어도 +1.",
            "전진 중 같은 행에 아군이 있으면 한 번 그 아군에게 방어도 +1.","3번째 줄에 들어오면 한 번 최대 체력의 2%를 회복합니다."};
        static readonly string[] Roles={"앞칸이 비면 한 칸 전진합니다.","주기마다 돌파 공격력의 50%로 성문을 쏩니다.","주기마다 남은 지원병 한 마리를 앞당겨 부릅니다.","첫 줄을 돌파하면 후열로 돌아가 다시 진군합니다.","주기마다 다른 아군 하나에 방어도 2를 줍니다."};
        public static string Behavior(int id) => Roles[id%5]+" "+Traits[TraitFor(id)];
        public static string CombatStats(int id) => "약점 "+BellCodex.Colors[Weakness(id)]+" · 원정 돌파 "+CampaignBreach(id,id%5==3)+" 피해"+(Armor(id)>0?" · 방어도 "+Armor(id):"");
        public static string Ability(int id) => Behavior(id)+"\n"+CombatStats(id);
        public static readonly string[] StageNames={"물안개 초소","두 갈래 길","신호 봉화","갑주의 문","갈라진 성벽","마지막 교량","종루의 주인"};
        public static readonly int[] Reserves={2,3,4,6,7,8,0};
        public static readonly int[][] Formation={
            new[]{0,-1,-1,0,-1,-1},new[]{0,-1,1,-1,0,-1},new[]{0,-1,2,0,-1,1},
            new[]{4,0,-1,2,1,-1},new[]{0,1,2,-1,4,0},new[]{4,1,2,0,2,1},new[]{0,4,-1,3,-1,4}};
        public static string Brief(int room) => new[]{"첫 줄에 선 적은 다음 전진 때 돌파합니다.","성문을 노리는 사수를 먼저 처치하세요.","소환수를 끊어 후열 지원을 늦추세요.","방어도를 벗긴 뒤 약점 속성으로 공격하세요.","빈 열을 확인하고 전방에 주문을 모으세요.","지원병이 매 턴 보충됩니다. 앞줄을 확보하세요.","우두머리를 처치하세요. 돌파를 허용하면 후열에서 다시 옵니다."}[room-1];

        // A spell is element*10 + slot. No slot means the same thing in two schools: fire blasts and
        // leaves burning ground, ice delays and pushes, lightning chains, nature poisons, traps and
        // drains, light shields, heals and judges.
        public static readonly string[] SpellNames={
            "파이어볼","화염병","메테오","화염 방사","화염 폭발","번지는 불","불기둥","불의 장막","불바다","인페르노",
            "아이스 볼트","얼음 족쇄","얼음 감옥","얼음 창","서리 고리","고드름 낙하","빙하 강타","빙벽","눈사태","블리자드",
            "라이트닝 볼트","갈래 번개","과부하","전도","낙뢰","체인 라이트닝","축전","감전","연쇄 폭풍","썬더스톰",
            "독침","가시 덫","생명 흡수","기생 씨앗","포자 폭발","맹독","독 구름","가시 울타리","꽃잎 폭풍","자연의 분노",
            "빛의 화살","치유의 빛","심판의 빛","낙인","응징의 빛","단죄","빛의 검","신성 보호막","축복","홀리 노바"};
        static readonly int[] HitPercents={
            70,140,150,105,110,140,155, 75,100, 85,
            70, 95,165,115, 70, 85,155, 75,115, 65,
            70, 80,185, 80, 40, 90,130, 90, 45, 38,
            62,125,150, 60,110,155,110, 90, 65, 70,
            70,100,185,105,110,145,155, 90,100, 75};
        public const int EssenceBoost=50, EssenceShots=2;
        public const int GlacierBonus=50, FreezeTurns=2;
        public const int BoltCount=3, ChainLength=5, ChainStep=10, ChargeStep=45, ChargeLimit=4, StunTurns=2, StormBounces=4, StormBolts=2, StormTurns=2;
        public const int VenomBonus=45, VenomTurns=3, PetalCount=5, WrathStep=30, WrathLimit=4, LeechPercent=25;
        public const int MendPercent=3, BrandTurns=3, RetributionStep=12, BlessPercent=15;
        public static int HitPercent(int id,int power=0) => HitPercents[id]+power;
        // The second number of a spell that has two: a splash, a spreading burn, a seed's bloom.
        public static int SidePercent(int id,int power=0) =>
            BellBattle.Percent(HitPercent(id,power),id switch {2=>40,21=>55,33=>120,_=>100});
        public static readonly string[] Riders={"명중한 적에게 2턴 화상 (턴당 공격력 "+BellBattle.StatusPercent+"%, 재명중 시 지속 시간 갱신)","첫 적의 다음 이동 1회 지연","다른 적 하나에게 공격력 40% 추가 타격","첫 적에게 2턴 중독 (턴당 공격력 "+BellBattle.StatusPercent+"%)","최대 체력 2%만큼 보호막"};
        static readonly string Floor=" 불바닥 (턴당 공격력 "+BellBattle.StatusPercent+"%)", Snare=" (밟으면 이동 1회 지연 및 2턴 중독)";
        // {m} the spell's percent, {s} its second percent, {b} the percent with its bonus.
        static readonly string[] Bodies={
            "각 탄은 무작위 적에게 공격력 {m}% 피해",
            "첫 적에게 공격력 {m}% 직격 피해와 2턴 화상(재명중 시 갱신) · 직격 칸을 제외한 주변 1칸(대각선 포함)에서 서로 다른 3칸을 무작위로 골라 3턴 불바닥 생성 · 화상과 불바닥은 각각 턴당 공격력 "+BellBattle.StatusPercent+"% 피해",
            "적이 가장 많이 모인 곳에 떨어져 중심의 적에게 공격력 {m}%, 주변 8칸의 적에게 {s}% 피해",
            "첫 적과 바로 뒷줄 부채꼴 범위의 적에게 공격력 {m}% 피해",
            "첫 적과 상하좌우 적에게 공격력 {m}% 피해",
            "첫 적에게 공격력 {m}% 피해 · 불이 번져 모든 적에게 2턴 화상 (턴당 공격력 "+BellBattle.StatusPercent+"%)",
            "첫 적에게 공격력 {m}% 피해 · 그 칸에 3턴"+Floor,
            "맨 앞줄의 모든 적에게 공격력 {m}% 피해 · 그 줄 전체에 3턴"+Floor,
            "첫 적과 주변 8칸의 적에게 공격력 {m}% 피해 · 그 9칸에 2턴"+Floor,
            "모든 적에게 공격력 {m}% 피해",

            "각 탄은 성문에 가장 가까운 적에게 공격력 {m}% 피해",
            "가장 앞선 두 적에게 공격력 {m}% 피해 · 두 적 모두 다음 이동 1회 지연",
            "첫 적에게 공격력 {m}% 피해 · "+FreezeTurns+"턴 빙결 (이동과 행동 정지, 우두머리와 지원병은 1턴)",
            "첫 적과 같은 세로줄의 모든 적에게 공격력 {m}% 피해",
            "앞쪽 두 줄의 모든 적에게 공격력 {m}% 피해",
            "세로줄마다 맨 앞의 적에게 공격력 {m}% 피해",
            "가장 앞선 적에게 공격력 {m}% 피해 · 이미 발이 묶인 적이면 {b}%",
            "맨 앞줄의 모든 적에게 공격력 {m}% 피해 · 뒤가 비면 한 칸 밀어냄 (우두머리·지원병 제외)",
            "첫 적과 같은 세로줄의 모든 적에게 공격력 {m}% 피해 · 뒤가 비면 한 칸 밀어냄 (우두머리·지원병 제외)",
            "모든 적에게 공격력 {m}% 피해 · 앞선 세 적의 다음 이동 1회 지연",

            "첫 탄은 명중한 적, 다음 탄부터는 가장 가까운 다른 적으로 튀며 공격력 {m}% 피해",
            "첫 적에게 공격력 {m}%, 두 갈래는 가까운 다른 적에게 {s}%씩 (대상이 부족하면 살아남은 첫 적에게)",
            "첫 적의 방어도를 모두 벗기고 공격력 {m}% 피해",
            "첫 적과 같은 가로줄·세로줄의 모든 적에게 공격력 {m}% 피해",
            "무작위 적에게 벼락 "+BoltCount+"회. 회당 공격력 {m}% 피해",
            "첫 적부터 가까운 적으로 "+ChainLength+"마리까지 연쇄. 공격력 {m}%에서 튈 때마다 "+ChainStep+"%p 감소",
            "첫 적에게 공격력 {m}% 피해 · 이번 턴 낙하 연쇄 1회마다 +"+ChargeStep+"%p (최대 +"+ChargeStep*ChargeLimit+"%p)",
            "행동이 가장 임박한 사수·소환수·지원병에게 (없으면 선두에게) 공격력 {m}% 피해 · 행동을 "+StunTurns+"턴 늦춤",
            "번개가 적들 사이를 최대 "+StormBounces+"번 튐. 회당 공격력 {m}% 피해 (한 마리만 남으면 1회 더 타격)",
            "무작위 벼락 "+StormBolts+"회 (같은 적도 가능) · 회당 공격력 {m}% 피해 · 이번 턴과 다음 턴 끝에도 "+StormBolts+"회씩",

            "모든 탄이 명중한 적에게 몰려 공격력 {m}% 피해 · 탄마다 중독 +1턴",
            "첫 적에게 공격력 {m}% 피해 · 그 앞 빈칸에 덫 설치"+Snare,
            "첫 적에게 공격력 {m}% 피해 · 준 피해의 "+LeechPercent+"%만큼 성문 회복",
            "첫 적에게 공격력 {m}% 피해와 씨앗. 다음 턴 끝에 발아해 숙주와 가까운 두 적에게 {s}% 피해 · 숙주가 먼저 쓰러지면 가장 가까운 적에게 옮겨감",
            "첫 적에게 공격력 {m}% 피해 · 첫 적과 주변 8칸의 적에게 2턴 중독",
            "첫 적에게 공격력 {m}% 피해 (이미 중독된 적이면 {b}%) · 중독 +"+VenomTurns+"턴",
            "맨 뒷줄의 모든 적에게 공격력 {m}% 피해 · 2턴 중독",
            "가장 앞선 적에게 공격력 {m}% 피해 · 성문 앞줄의 빈칸마다 덫 설치"+Snare,
            "중독되지 않은 적부터 "+PetalCount+"마리에게 공격력 {m}% 피해 · 2턴 중독",
            "모든 적에게 공격력 {m}% 피해 · 남은 중독 1턴당 +"+WrathStep+"%p (최대 +"+WrathStep*WrathLimit+"%p) · 2턴 중독",

            "각 탄은 체력이 가장 낮은 적에게 공격력 {m}% 피해",
            "첫 적에게 공격력 {m}% 피해 · 성문 최대 체력의 "+MendPercent+"% 회복",
            "체력이 가장 높은 적에게 공격력 {m}% 피해",
            "첫 적에게 공격력 {m}% 피해 · "+BrandTurns+"턴 표식 (표식이 있는 적은 속성 공격으로 받는 피해 +20%)",
            "가장 앞선 적에게 공격력 {m}% 피해 · 성문이 잃은 체력 10%마다 +"+RetributionStep+"%p",
            "체력이 절반 이하인 모든 적에게 공격력 {m}% 피해. 그런 적이 없으면 가장 약해진 적 하나에게",
            "가장 앞선 적에게 공격력 {m}% 피해 · 쓰러뜨리고 남은 피해는 다음 적에게 이어짐",
            "가장 앞선 적에게 공격력 {m}% 피해 · 최대 체력 7%만큼 보호막",
            "첫 적에게 공격력 {m}% 피해 · 다음 턴까지 공격력 +"+BlessPercent+"%",
            "모든 적에게 공격력 {m}% 피해 · 최대 체력 2%에 맞힌 적 하나당 1%를 더한 보호막"};
        // Compact battle list and equipment card copy. A second line can replace the school rider.
        static readonly string[] Lines={
            "무작위 적 · 발당 {m}%","첫 적 직격 {m}% · 화상 2턴 (턴당 "+BellBattle.StatusPercent+"%)\n주변 1칸 내 무작위 3칸에 3턴 불바닥","밀집 지점 {m}% · 주변 8칸 {s}%","첫 적과 바로 뒷줄 부채꼴 · {m}% 피해","첫 적과 상하좌우 · {m}% 피해",
            "첫 적 {m}% · 모든 적에게 화상 2턴","첫 적 {m}% · 그 칸에 3턴 불바닥","맨 앞줄 {m}% · 줄 전체 3턴 불바닥","주변 9칸 {m}% · 2턴 불바닥","모든 적 · {m}% 피해",

            "성문에 가장 가까운 적 · 발당 {m}%","선두 두 적 {m}% · 둘 다 이동 지연","첫 적 {m}% · "+FreezeTurns+"턴 빙결","첫 적의 세로줄 전체 · {m}% 피해","앞쪽 두 줄 · {m}% 피해",
            "세로줄마다 맨 앞 적 · {m}% 피해","선두 {m}% · 발 묶인 적이면 {b}%","맨 앞줄 {m}% · 한 칸 밀어냄","첫 적의 세로줄 {m}% · 한 칸 밀어냄","모든 적 {m}% · 앞선 세 적 이동 지연",

            "가까운 적으로 튀는 연쇄 · 발당 {m}%","첫 적 {m}% · 두 갈래 {s}%씩 (없으면 첫 적에게)","첫 적 방어도 제거 · {m}% 피해","첫 적의 가로줄·세로줄 전체 · {m}% 피해","무작위 벼락 "+BoltCount+"회 · 회당 {m}%",
            ChainLength+"연쇄 · {m}%에서 "+ChainStep+"%p씩 감소","첫 적 {m}% · 낙하 연쇄마다 +"+ChargeStep+"%p","행동 임박한 적 {m}% · 행동 "+StunTurns+"턴 지연","적 사이를 "+StormBounces+"번 튐 · 회당 {m}%","벼락 2회 {m}% · 이번·다음 턴 끝에도 2회씩",

            "한 적에게 집중 · 발당 {m}% · 중독 +1턴","첫 적 {m}% · 그 앞에 덫 설치","첫 적 {m}% · 준 피해의 "+LeechPercent+"% 회복","첫 적 {m}% · 다음 턴 끝 발아, 가까운 둘까지 {s}%","첫 적 {m}% · 주변 8칸까지 2턴 중독",
            "첫 적 {m}% (중독 시 {b}%) · 중독 +"+VenomTurns+"턴","맨 뒷줄 {m}% · 2턴 중독","선두 {m}% · 성문 앞줄 빈칸에 덫","적 "+PetalCount+"마리 {m}% · 2턴 중독","모든 적 {m}% · 중독 1턴당 +"+WrathStep+"%p",

            "체력이 가장 낮은 적 · 발당 {m}%","첫 적 {m}% · 최대 체력 "+MendPercent+"% 회복","최고 체력 적 · {m}% 피해","첫 적 {m}% · "+BrandTurns+"턴 표식 (속성 피해 +20%)","선두 {m}% · 잃은 체력 10%마다 +"+RetributionStep+"%p",
            "체력 절반 이하 전부 (없으면 잔여 비율 최저 1명) · {m}%","선두 {m}% · 남는 피해 이월","선두 {m}% · 최대 체력 7% 보호막","첫 적 {m}% · 다음 턴까지 공격력 +"+BlessPercent+"%","모든 적 {m}% · 보호막 2% + 적 하나당 1%"};
        // Whom the example on the equipment card shows being hit, and where on its 3x3 field.
        // Bit i is tile (i%3, i/3); the bottom row is the one nearest the gate.
        static readonly string[] Aims={
            "무작위","불바닥 예시\n중심 외 무작위 3칸","밀집 지점","부채꼴","십자 범위","화상 전염","불기둥","맨 앞줄","주변 9칸","전체 공격",
            "선두 집중","선두 두 적","빙결","세로 관통","앞쪽 두 줄","줄마다 선두","선두 강타","앞줄 밀어내기","세로줄 밀어내기","전체와 지연",
            "연쇄 도약","세 갈래","방어 파괴","가로·세로 관통","무작위 벼락","연쇄","연쇄 충전","행동 지연","튕기는 번개","머무는 먹구름",
            "집중과 중독","덫 설치","흡수","씨앗","주변 중독","중독 누적","맨 뒷줄","성문 앞 덫","여러 적 중독","중독 비례",
            "최저 체력","회복","최고 체력","표식","역경 강화","약해진 적 전부","선두와 이월","선두와 보호막","공격력 강화","전체와 보호막"};
        // Only the centre takes the bottle's direct hit. Show three example fires separately.
        internal const int BottleFloorExample=(1<<0)|(1<<5)|(1<<7);
        static readonly int[] Masks={
            0x10a,0x010,0x1ff,0x03a,0x0ba,0x1ff,0x010,0x007,0x1ff,0x1ff,
            0x002,0x003,0x010,0x092,0x03f,0x10a,0x002,0x007,0x092,0x1ff,
            0x01a,0x02a,0x010,0x0ba,0x10a,0x155,0x010,0x080,0x145,0x10a,
            0x010,0x012,0x010,0x0ba,0x1ff,0x010,0x1c0,0x007,0x155,0x1ff,
            0x002,0x010,0x010,0x010,0x002,0x111,0x012,0x002,0x010,0x1ff};
        static string Fill(string text,int id,int power)
        {
            int hit=HitPercent(id,power);
            return text.Replace("{m}",hit.ToString()).Replace("{s}",SidePercent(id,power).ToString())
                .Replace("{b}",(hit+(id==16?GlacierBonus:id==35?VenomBonus:0)).ToString());
        }
        // Spells whose own text already says what their school adds to every cast.
        static bool RiderInBody(int id) => id is 1 or 5 or 11 or 12 or 19 or 34 or 36 or 38 or 39 or 47 or 49;
        public static string ShortRider(int element,bool strongerPoison=false)=>element switch {
            0=>"화상 2턴 · 턴당 "+BellBattle.StatusPercent+"%", 1=>"첫 적 이동 1회 지연", 2=>"다른 적 1마리 추가 40%",
            3=>(strongerPoison?"중독 3턴 · 턴당 ":"중독 2턴 · 턴당 ")+BellBattle.StatusPercent+"%", _=>"최대 체력의 2% 보호막"
        };
        // The school's extra in one line, or nothing when the spell's own line covers it.
        public static string SpellRider(int id,bool strongerPoison=false) =>
            RiderInBody(id) && !strongerPoison ? "" : ShortRider(id/10,strongerPoison);
        // What one cast does. An essence casts the same spell; a starting spell cast that way is a short volley.
        public static string SpellBody(int id,int power=0,bool essence=false) =>
            (essence && id%10==0?EssenceShots+"발. ":"")+Fill(Bodies[id],id,power)+(RiderInBody(id)?"":" · "+Riders[id/10]);
        public static string SpellLine(int id,int power=0,bool essence=false) =>
            (id%10!=0?"":essence?EssenceShots+"발 · ":"보석당 1발 · ")+Fill(Lines[id],id,power);
        public static string SpellAim(int id) => Aims[id];
        public static int SpellMask(int id) => Masks[id];
        public static string SpellRule(int id) => SpellRule(id,0);
        public static string SpellRule(int id,int power) =>
            BellCodex.Colors[id/10]+(id%10==0?" 보석을 깨면 보석당 1발. ":" 보석을 맞출 때마다 ")+SpellBody(id,power);
        public static readonly string[] NewHeroes={"유성장인 마라","빙해제독 오르반","뇌종사 키라","녹음약사 유안","향로사 아델","은침검사 렌","적사무 라심","빙각사 이사","폭풍전령 테오","녹각지기 로완","등불기사 아몬","천구사 베가","탄광장 헤다","빙해잠수부 네리","뇌금연주자 소율","장미독사 자라","성문지기 에단","환경사 미라","가마지기 단","설응사 프레야","뇌항사 사일","균사현자 오도","성시계사 유라","성도사 로엔",
            "화약사 보라","유리직공 엘리","뇌봉지기 타룬","우산검객 린","서기관 노아",
            "등대수 리브","설종사 카야","천둥무희 유리","과수원장 토마","해무녀 소라",
            "화륜수 레나","빙서가 이안","낙뢰판관 메브","수련사 루타","유리왕자 하온",
            "화산도예가 라바","서리재봉 피오","전보사 니콜","양치기 디아","별길지기 시온"};
        public static int Element(int hero) => hero>=30?(hero-30)%5:hero%6==5?(hero/6+1)%5:hero%6;
        // Indexed by permanent weapon prototype: the slot of its spell within its school.
        // Each school has one weapon for every one of its ten spells.
        static readonly int[] StarterForms={0,0,0,0,0,5,2,1,1,4,4,3,1,2,2,3,3,2,6,4,5,6,7,1,4,8,8,5,2,3,5,7,4,7,5,9,6,7,1,6,8,9,6,8,9,7,3,9,9,8};
        static readonly string[] PassiveRules={
            "기본 주문 피해 계수 +20%p","첫 적 뒤 한 칸에 공격력 60% 피해","첫 적과 가까운 다른 적에게 공격력 45% 피해",
            "첫 적에게 3턴 중독, 턴당 한 번 최대 체력 2% 회복","최대 체력 5%만큼 보호막","첫 적 위치에 거울 설치. 다음 턴부터 그 칸에 기본 타격 시 좌우 적에게 공격력 75% 피해",
            "첫 적과 뒤 칸에 2턴 불바닥 (턴당 공격력 30%)","첫 적과 같은 가로줄의 적 이동 1회 지연","첫 적의 세로줄에 공격력 45% 추가 피해",
            "첫 적 뒤 한 칸에 덫 설치 (맨 뒤는 현재 칸). 밟으면 이동 1회 지연 및 2턴 중독","최대 체력 5% 보호막. 같은 라운드의 다음 턴까지 최대 체력 2%만큼 유지","양 끝 세로줄의 적에게 공격력 45% 피해"};
        public static int Starter(int hero) => Element(hero)*10+StarterForms[hero];
        public static string SpellPassive(int hero) => hero>=18 && hero<30 ? PassiveRules[hero-18] : "";
        public static string HeroRule(int hero) => HeroWeave.Description(hero);
    }
}
