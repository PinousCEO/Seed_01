using System;
using System.Linq;
using System.Threading.Tasks;

namespace SevenBells
{
    public sealed class BossTechnique
    {
        public readonly string Name, Tell;
        internal readonly string SoundKey;
        public readonly int Period, Tint;
        BossTechnique(string sound,string name,string tell,int period,int tint)
        { SoundKey="Bosses/"+sound;Name=name;Tell=tell;Period=period;Tint=tint; }

        static readonly BossTechnique[] techniques={
            new("forked_torrent","양갈래 급류","양끝 열의 호위를 밀어냅니다",3,0x66E1D9),
            new("kiln_door","가마 개방","성문에 돌파 공격력의 60% 피해를 줍니다",4,0xFF9857),
            new("crescent_shed","초승달 허물","독을 벗고 옆 열로 건너뜁니다",3,0xA7B5FF),
            new("sand_dive","모래 잠항","옆 열로 파고들어 한 칸 전진합니다",4,0xF2CA77),
            new("glacial_charge","빙벽 쇄도","직진해 길이 막히면 얼음 방어도를 쌓습니다",3,0x8EE6FF),
            new("barrow_bell","왕릉의 종소리","호위가 최대 체력의 3%를 회복하고 방어도 1을 얻습니다",4,0xAED28D),
            new("winding_back","태엽 되감기","한 칸 후퇴하며 최대 체력의 4%를 회복합니다",4,0xF8CB71),
            new("seal_brand","봉인의 문장","보호막을 최대 3 지우고 돌파 공격력의 30%로 성문을 공격합니다",4,0xD899C3),
            new("wax_decree","밀랍 칙령","꽃가루말벌을 두 마리까지 부릅니다",4,0xFFD162),
            new("beacon_lure","등대의 유인광","호위들이 불빛을 따라 중앙으로 모입니다",3,0x83E0D1),
            new("twin_anchors","쌍닻 낙하","돌파 공격력의 30%로 성문을 두 번 공격합니다",5,0xFFB971),
            new("glass_fan","유리깃 부채","깃을 펴고 양옆의 호위에게 방어도를 나눕니다",3,0xE6AAEE),
            new("pincer_ambush","협공 집게","양끝의 호위가 전진합니다. 빈 측면에는 척후가 옵니다",4,0xE9B77D),
            new("express_charge","특급 돌진","선로를 따라 두 칸까지 전진합니다",4,0xFFC06F),
            new("apple_graft","능금 접목","가장 다친 아군의 독을 풀고 최대 체력의 7%를 회복합니다",3,0xF49D93),
            new("windmill_gust","풍차의 돌풍","날개 바람으로 뒤쪽 호위부터 두 마리를 전진시킵니다",4,0xB5DFC5),
            new("ebb_and_flow","밀물과 썰물","아군 전체의 최대 체력 3% 회복과 돌파 공격력 75% 성문 공격을 번갈아 씁니다",4,0xEAB4DA),
            new("opal_molt","오팔 탈피","표식과 독을 벗고 세 겹의 광석 방어도를 얻습니다",4,0x91EACF),
            new("silken_formation","비단 방진","가장 가까운 호위를 앞세우고 실 갑옷을 짭니다",3,0xE6A7BF),
            new("solar_eclipse","개기일식","옆 열로 도약해 방어도 2 획득, 돌파 공격력 75% 성문 공격을 번갈아 씁니다",3,0xBAC7FF)
        };
        static readonly BossTechnique[] sentinels={
            new("drum_call","북울음","선두 호위 1마리를 한 칸 전진시킵니다",3,0),
            new("ember_feast","잔불 먹기","불붙은 칸 하나를 끄고 방어도 4를 얻습니다. 불이 없으면 방어도 1을 얻습니다",4,0),
            new("moon_lantern","달빛 등불","후열 호위 한 마리를 자신 쪽으로 한 열 당깁니다. 같은 열이면 전진합니다",3,0),
            new("spring_ration","샘물 배급","선두 호위 두 마리가 각자 최대 체력의 3%를 회복합니다",4,0),
            new("ice_shelter","유빙 피난처","가장 뒤의 호위에게 방어도 3을 씌웁니다",3,0),
            new("root_bandage","뿌리 붕대","가장 다친 호위의 중독을 풀고 방어도 2를 줍니다",4,0),
            new("tempo_bell","박자 종","사수 한 마리의 행동 시계를 당기고 보호막을 1 깎습니다",3,0),
            new("wax_stamp","봉랍 압인","가장 가까운 호위를 봉인해 다음 타격의 피해를 최대 3 흡수합니다",4,0),
            new("honey_armour","꿀갑옷 양도","자신의 방어도를 최대 3까지 선두 호위에게 넘깁니다. 방어도가 없으면 2를 만듭니다",3,0),
            new("reef_curtain","암초 커튼","뒷줄 호위 모두에게 방어도 1을 씌웁니다",4,0),
            new("buoy_winch","부표 회수","선두 호위를 한 칸 후퇴시키고 최대 체력의 4%를 회복합니다",4,0),
            new("glass_reflection","유리 반사","마지막으로 맞은 아군의 열을 방어도 2로 감쌉니다",3,0),
            new("canvas_cover","천막 엄호","척후에게 방어도 2를 주고 자신은 옆 열로 굴러갑니다",4,0),
            new("shift_wagon","교대 화차","예비 척후와 사수를 번갈아 한 마리씩 부릅니다",5,0),
            new("graft_sap","접목 수액","가장 뒤의 호위의 독을 풀고 최대 체력의 5%를 회복합니다",4,0),
            new("mill_convoy","맷돌 호송","선두 호위에게 방어도 1을 주고 한 칸 전진시킵니다",4,0),
            new("round_song","돌림노래","홀수 시전에는 호위의 시계를 당기고, 짝수에는 호위가 최대 체력의 2%를 회복합니다",3,0),
            new("seam_shell","광맥 껍데기","같은 열의 후방 호위에게 방어도 4를 줍니다. 대상이 없으면 자기 방어도 2",4,0),
            new("thread_pull","실 당기기","직전 시전 이후 적이 쓰러졌다면 척후를 부르고, 아니면 옆 열로 이동합니다",3,0),
            new("paired_scales","천칭 평형","체력이 가장 높은 호위의 체력을 최대 2 써서 가장 낮은 호위에게 방어도 3을 줍니다",4,0)
        };
        static readonly BossTechnique vault=new("coin_press","주화 압착","방어도를 최대 3 소모해 성문에 돌파 공격력 30% 피해를 줍니다. 소모한 방어도 1당 계수 +15%p",4,0xFFCA70);
        static readonly BossTechnique trial=new("sigil_split","각인 분열","홀수 시전에는 각인 호위를 부르고, 짝수에는 돌파 공격력 30%로 성문을 칩니다. 생존 호위 한 마리당 +15%p, 최대 네 마리",4,0xB69CFF);
        static readonly BossTechnique[] workshops={
            new("sand_dive","쐐기 박기","남은 바위 하나마다 방어도 2를 얻고 한 칸 전진합니다",4,0xE4AD69),
            new("glacial_charge","서리 숨결","남은 구근 하나마다 체력을 3% 회복하고 성문을 칩니다",4,0x99D1EC),
            new("kiln_door","풀무질","등불이 완성되기 전에는 가마의 성문 공격이 두 배로 강해집니다",4,0xEE9B66),
            new("apple_graft","마른 뿌리","마른 꽃밭 하나마다 모든 호위의 체력을 5% 회복합니다",3,0x9AD19B),
            new("windmill_gust","맞바람","돛이 남아 있으면 선두 호위를 전진시키고, 모두 펴면 자신이 한 칸 후퇴합니다",3,0x8CDCD8)
        };
        // The first cast introduces the boss before mature builds can burst it down.
        public static int OpeningTurn(int region,bool final,int dungeon=0)=>
            final && region>0 && dungeon==0 ? 2 : For(region,final,dungeon).Period;
        public static BossTechnique For(int region,bool final=true,int dungeon=0)=>WorkshopDungeon.For(dungeon)!=null?
            workshops[dungeon-WorkshopDungeon.Lockyard]:dungeon==1?vault:dungeon==2?trial:final?techniques[region]:sentinels[region];
    }

    public sealed partial class BellBattle
    {
        Foe regionalLeader;
        int patternCount;

        bool StepPattern(Foe foe,int dx,int dy)
        {
            if(!Fits(foe,foe.x+dx,foe.y+dy))return false;
            int from=foe.Cell;
            foe.x+=dx;foe.y+=dy;Enter(foe);
            enemyActions.Add(new EnemyAction{from=from,to=foe.Cell,source=foe,kind=foe.kind,action=ActionKind.Move});
            return true;
        }
        bool Sidestep(Foe boss)
        {
            int direction=patternCount%2==0?1:-1;
            return StepPattern(boss,direction,0)||StepPattern(boss,-direction,0);
        }
        void Reinforce(Foe boss,int kind)
        {
            if(foes.Count>=7 || Spawn(kind)==null)return;
            enemyActions.Add(new EnemyAction{from=boss.Cell,to=boss.Cell,source=boss,kind=boss.kind,action=ActionKind.Summon});
        }
        static void Fortify(Foe foe,int n)
        {
            if(foe.armor<8)foe.armor=Math.Min(8,foe.armor+n);
        }
        static void Mend(Foe foe,int percent)=>foe.hp=Math.Min(foe.maxHp,foe.hp+Percent(foe.maxHp,percent));

        Task BossStrike(Foe boss,int percent)=>Strike(boss,Percent(BreachOf(boss),percent));

        void SignalTechnique(Foe foe)
        {
            enemyActions.Add(new EnemyAction{source=foe,from=foe.Cell,to=foe.Cell,kind=foe.kind,action=ActionKind.Technique});
        }

        int lastSentinelKills, lastStruckLane;
        void SentinelPattern(Foe boss,Foe[] escorts)
        {
            var front=escorts.FirstOrDefault();
            var rear=escorts.OrderByDescending(f=>f.y).FirstOrDefault();
            var injured=escorts.OrderByDescending(f=>f.maxHp-f.hp).FirstOrDefault();
            switch(Region)
            {
                case 1:
                    int ember=Array.FindIndex(fire,t=>t>0);
                    if(ember>=0){fire[ember]=0;bottleFire[ember]=false;}
                    Fortify(boss,ember>=0?4:1);break;
                case 2:
                    if(rear!=null){int dx=Math.Sign(boss.x-rear.x);StepPattern(rear,dx,dx==0?-1:0);}break;
                case 3: foreach(var f in escorts.Take(2))Mend(f,3);break;
                case 4: if(rear!=null)Fortify(rear,3);break;
                case 5: if(injured!=null){injured.poison=0;Fortify(injured,2);}break;
                case 6:
                    var archer=escorts.FirstOrDefault(f=>f.kind==1);
                    if(archer!=null)archer.clock=1;
                    shield=Math.Max(0,shield-1);break;
                case 7:
                    var near=escorts.OrderBy(f=>Math.Abs(f.x-boss.x)+Math.Abs(f.y-boss.y)).FirstOrDefault();
                    if(near!=null)near.waxSeal=true;break;
                case 8:
                    if(front!=null && boss.armor>0){int transfer=Math.Min(3,boss.armor);boss.armor-=transfer;Fortify(front,transfer);}
                    else Fortify(boss,2);break;
                case 9: if(rear!=null)foreach(var f in escorts.Where(f=>f.y==rear.y))Fortify(f,1);break;
                case 10: if(front!=null){StepPattern(front,0,1);Mend(front,4);}break;
                case 11: foreach(var f in foes.Where(f=>f.x==lastStruckLane))Fortify(f,2);break;
                case 12: var scout=escorts.FirstOrDefault(f=>f.kind==0);if(scout!=null)Fortify(scout,2);Sidestep(boss);break;
                case 13: Reinforce(boss,patternCount%2);break;
                case 14: if(rear!=null){rear.poison=0;Mend(rear,5);}break;
                case 15: if(front!=null){Fortify(front,1);StepPattern(front,0,-1);}break;
                case 16: foreach(var f in escorts){if(patternCount%2==0)f.clock=Math.Max(1,f.clock-1);else Mend(f,2);}break;
                case 17: var cart=escorts.FirstOrDefault(f=>f.x==boss.x && f.y>boss.y);if(cart!=null)Fortify(cart,4);else Fortify(boss,2);break;
                case 18: if(kills>lastSentinelKills)Reinforce(boss,0);else Sidestep(boss);break;
                case 19:
                    if(escorts.Length<2)break;
                    var donor=escorts.OrderByDescending(f=>f.hp).First();
                    var receiver=escorts.Where(f=>f!=donor).OrderBy(f=>f.hp).First();
                    donor.hp=Math.Max(1,donor.hp-2);Fortify(receiver,3);break;
            }
        }

        async Task ResolveRegionalPattern()
        {
            var boss=regionalLeader;
            var technique=BossTechnique.For(BossRegion,FinalRound,Dungeon);
            nextPatternTurn=turn+technique.Period;
            if(tideInterrupted){Deflections++;tideInterrupted=false;message=technique.Name+" 차단 성공";return;}
            SignalTechnique(boss);
            var escorts=foes.Where(f=>f!=boss).OrderBy(f=>f.y).ThenBy(f=>f.x).ToArray();
            if(Workshop!=null)
            {
                int remaining=Math.Max(Workshop.NeedsLargeLamp?1:0,Workshop.Goal-Workshop.Done);
                switch(Dungeon)
                {
                    case WorkshopDungeon.Lockyard:
                        Fortify(boss,2*remaining);StepPattern(boss,0,-1);break;
                    case WorkshopDungeon.Glasshouse:
                        Mend(boss,3*remaining);await BossStrike(boss,40);break;
                    case WorkshopDungeon.Lampworks:
                        await BossStrike(boss,remaining>0?80:40);break;
                    case WorkshopDungeon.Garden:
                        foreach(var escort in escorts)Mend(escort,5*remaining);
                        break;
                    case WorkshopDungeon.Ferry:
                        if(remaining==0)StepPattern(boss,0,1);
                        else if(escorts.Length>0)StepPattern(escorts[0],0,-1);
                        break;
                }
                patternCount++;message=technique.Name;return;
            }
            if(Dungeon==1 || Dungeon==2)
            {
                if(Dungeon==1)
                {
                    int spent=Math.Min(3,boss.armor);
                    boss.armor-=spent;
                    await BossStrike(boss,30+15*spent);
                }
                else if(patternCount%2==0)Reinforce(boss,4);
                else await BossStrike(boss,30+15*Math.Min(4,escorts.Length));
                patternCount++;
                message=technique.Name+" · "+technique.Tell;
                return;
            }
            if(!FinalRound)
            {
                SentinelPattern(boss,escorts);
                patternCount++;lastSentinelKills=kills;
                message=technique.Name+" · "+technique.Tell;
                return;
            }
            switch(BossRegion){
                case 1: await BossStrike(boss,60);break;
                case 2: boss.poison=0;Sidestep(boss);break;
                case 3: Sidestep(boss);StepPattern(boss,0,-1);break;
                case 4: if(!StepPattern(boss,0,-1))Fortify(boss,3);break;
                case 5: foreach(var f in escorts){Mend(f,3);Fortify(f,1);}break;
                case 6: StepPattern(boss,0,1);Mend(boss,4);break;
                case 7: shield=Math.Max(0,shield-3);await BossStrike(boss,30);break;
                case 8: Reinforce(boss,1);Reinforce(boss,1);break;
                case 9: foreach(var f in escorts){int dx=Math.Sign(Columns-1-2*f.x);if(dx!=0)StepPattern(f,dx,0);}break;
                case 10: await BossStrike(boss,30);if(boss.hp>0 && hp>0)await BossStrike(boss,30);break;
                case 11: foreach(var f in escorts.Where(f=>f.x<boss.x || f.x>=boss.x+boss.size))Fortify(f,2);Fortify(boss,1);break;
                case 12:
                    var sides=escorts.Where(f=>f.x==0||f.x==Columns-1).ToArray();
                    foreach(var f in sides)StepPattern(f,0,-1);
                    if(sides.Length<2)Reinforce(boss,0);
                    break;
                case 13: if(StepPattern(boss,0,-1))StepPattern(boss,0,-1);break;
                case 14: var graft=foes.OrderByDescending(f=>f.maxHp-f.hp).First();graft.poison=0;Mend(graft,7);break;
                case 15: foreach(var f in escorts.OrderByDescending(f=>f.y).Take(2))StepPattern(f,0,-1);break;
                case 16: if(patternCount%2==0){foreach(var f in foes)Mend(f,3);}else await BossStrike(boss,75);break;
                case 17: boss.marked=0;boss.petMark=0;boss.poison=0;Fortify(boss,3);break;
                case 18:
                    var guard=escorts.OrderBy(f=>Math.Abs(f.x-boss.x)+Math.Abs(f.y-boss.y)).FirstOrDefault();
                    if(guard!=null){StepPattern(guard,0,-1);Fortify(guard,3);}else Fortify(boss,1);
                    break;
                case 19: if(patternCount%2==0){Sidestep(boss);Fortify(boss,2);}else await BossStrike(boss,75);break;
            }
            patternCount++;
            message=technique.Name+" · "+technique.Tell;
        }
    }
}
