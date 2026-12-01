using System;
using System.Collections.Generic;

namespace SevenBells
{
    enum AugmentTrigger { Match, Four, Cascade, OpeningTurn, Guarded, ThirdTurn, Wounded, Crowd, Boss, Passive }
    enum AugmentAction { Missile, Guard, Heal, Rear, Pierce, Sweep, DoubleShot, Snipe, Splash, Drain, Break, Root, Scatter, Focus, Hunt, Push, Wave, Passive }
    internal enum AugmentImpact { Row, Column, Wave }

    sealed class AugmentDefinition
    {
        public readonly string Name, Family, Condition, Effect;
        public readonly AugmentTrigger Trigger;
        public readonly AugmentAction Action;
        public readonly int Percent;
        readonly int fourPercent, fivePercent;
        public readonly bool Once;
        public string Rule => Condition.Length == 0 ? Effect : Condition + ". " + Effect;

        AugmentDefinition(string name, AugmentTrigger trigger, AugmentAction action, int percent,
            bool once, int four = 0, int five = 0, string passive = null)
        {
            Name = name;
            Trigger = trigger;
            Action = action;
            Percent = percent;
            Once = once;
            fourPercent = four;
            fivePercent = five;
            Family = families[(int)trigger];
            Condition = conditions[(int)trigger] + (once ? " · 턴당 1회" : "");
            if (passive != null) Effect = passive;
            else if (action == AugmentAction.Wave)
                Effect = $"착탄 주변 피해 (반경·공격력). 3개 1칸·{percent}%, 4개 2칸·{four}%, 5개 이상 3칸·{five}%";
            else
                Effect = Describe(action, five > 0 ? $"{percent}% (5개 이상 {five}%)" : $"{percent}%");
        }

        static readonly string[] conditions = {
            "모든 속성 매치", "보석 4개 이상 매치", "낙하 연쇄 매치", "라운드 첫 턴에 매치",
            "성문에 보호막이 있을 때 매치", "매 3번째 턴에 매치", "성문 체력 절반 이하에서 매치",
            "적 3마리 이상일 때 매치", "보스가 살아 있을 때 매치", ""
        };
        static readonly string[] families = {
            "기본 매치", "4개 이상", "낙하 연쇄", "선제 공격", "보호막 연계", "주기 발동", "위기 대응", "다수 공격", "보스전", "능력 강화"
        };

        public int PowerAt(int gems) => gems >= 5 && fivePercent > 0 ? fivePercent
            : gems >= 4 && fourPercent > 0 ? fourPercent : Percent;
        public static int WaveRadius(int gems) => Math.Clamp(gems - 2, 1, 3);

        public string AtSize(int gems)
        {
            if (Trigger == AugmentTrigger.Passive) return "매치 수 무관";
            if (Trigger == AugmentTrigger.Four && gems < 4) return "미발동";
            int power = PowerAt(gems);
            if (Action == AugmentAction.Wave) return $"반경 {WaveRadius(gems)}칸 · 공격력 {power}%";
            if (Action == AugmentAction.Heal || Action == AugmentAction.Guard) return $"최대 체력 {power}%";
            return $"공격력 {power}%";
        }

        static string Describe(AugmentAction action, string percent)
        {
            string hit = $"공격력 {percent}";
            return action switch {
                AugmentAction.Missile => $"맞춘 속성의 미사일 1발 발사. 무작위 적 하나에게 {hit} 피해",
                AugmentAction.Guard => $"성문에 최대 체력 {percent}만큼 보호막 부여",
                AugmentAction.Heal => $"성문 최대 체력 {percent} 회복",
                AugmentAction.Rear => $"가장 뒤에 있는 적 하나에게 {hit} 피해",
                AugmentAction.Pierce => $"관통탄이 명중한 적의 세로줄 전체에 {hit} 피해",
                AugmentAction.Sweep => $"탄환이 명중한 적의 가로줄 전체에 {hit} 피해",
                AugmentAction.DoubleShot => $"미사일 2발 발사. 각각 무작위 적에게 {hit} 피해",
                AugmentAction.Snipe => $"남은 체력이 가장 높은 적에게 {hit} 피해",
                AugmentAction.Splash => $"가장 앞선 적과 상하좌우로 붙은 적에게 각각 {hit} 피해",
                AugmentAction.Drain => $"가장 앞선 적에게 {hit} 피해. 실제로 깎은 체력의 25% 회복",
                AugmentAction.Break => $"방어도가 가장 높은 적의 방어도를 {hit}만큼 제거",
                AugmentAction.Root => $"가장 앞선 적에게 {hit} 피해를 주고 다음 이동 1회 차단",
                AugmentAction.Scatter => $"서로 다른 무작위 적 최대 3마리에게 각각 {hit} 피해",
                AugmentAction.Focus => $"가장 앞선 적에게 {hit} 피해",
                AugmentAction.Hunt => $"남은 체력이 가장 낮은 적에게 {hit} 피해",
                AugmentAction.Push => $"가장 앞선 적에게 {hit} 피해. 뒤가 비면 일반 적을 1칸 밀침",
                _ => throw new ArgumentOutOfRangeException(nameof(action))
            };
        }

        public static AugmentDefinition[] Build()
        {
            var list = new List<AugmentDefinition>(103);
            void Add(string name, AugmentTrigger trigger, AugmentAction action, int percent, bool once = false, int five = 0)
                => list.Add(new AugmentDefinition(name, trigger, action, percent, once, five: five));
            void Stat(string name, string rule, int percent) => list.Add(new AugmentDefinition(
                name, AugmentTrigger.Passive, AugmentAction.Passive, percent, false, passive: rule));

            // Keep discovery IDs and the six pairs of evolution ingredients in their original slots.
            string[] basic = {"미사일", "방패", "치유", "후방 저격", "관통탄", "수평탄"};
            int[] basicPower = {130, 3, 2, 105, 55, 55};
            string[] charged = {"차지 미사일", "강철 방패", "치유의 빛", "중저격탄", "레일건", "와이드 샷"};
            int[] fourPower = {160, 5, 3, 155, 85, 85};
            int[] fivePower = {220, 8, 5, 215, 125, 125};
            int[] cascadePower = {150, 4, 3, 145, 85, 85};
            for (int i = 0; i < basic.Length; i++) Add(basic[i], AugmentTrigger.Match, (AugmentAction)i, basicPower[i]);
            for (int i = 0; i < basic.Length; i++) Add(charged[i], AugmentTrigger.Four, (AugmentAction)i, fourPower[i], five: fivePower[i]);
            for (int i = 0; i < basic.Length; i++) Add("연쇄 "+basic[i], AugmentTrigger.Cascade, (AugmentAction)i, cascadePower[i]);

            Add("선제 저격", AugmentTrigger.OpeningTurn, AugmentAction.Snipe, 210, true);
            Add("선제 산탄", AugmentTrigger.OpeningTurn, AugmentAction.Scatter, 115, true);
            Add("출정 치료", AugmentTrigger.OpeningTurn, AugmentAction.Heal, 8, true);
            Add("선제 폭격", AugmentTrigger.OpeningTurn, AugmentAction.Splash, 135, true);
            Add("선제 관통탄", AugmentTrigger.OpeningTurn, AugmentAction.Pierce, 140, true);
            Add("선제 소탕탄", AugmentTrigger.OpeningTurn, AugmentAction.Sweep, 140, true);

            list.Add(new AugmentDefinition("충격파", AugmentTrigger.Match, AugmentAction.Wave, 65, false, four: 90, five: 120));
            Add("방어 파괴탄", AugmentTrigger.Match, AugmentAction.Break, 80, true);
            Add("추격탄", AugmentTrigger.Match, AugmentAction.Hunt, 125);
            Add("생명 흡수탄", AugmentTrigger.Match, AugmentAction.Drain, 95, true);
            Add("수류탄", AugmentTrigger.Match, AugmentAction.Splash, 70);
            Add("정밀 조준", AugmentTrigger.Match, AugmentAction.Snipe, 135, true);

            Add("쌍발포", AugmentTrigger.Four, AugmentAction.DoubleShot, 95, five: 135);
            Add("속박 사격", AugmentTrigger.Four, AugmentAction.Root, 120, true, five: 180);
            Add("흡혈 작살", AugmentTrigger.Four, AugmentAction.Drain, 155, five: 220);
            Add("마무리 일격", AugmentTrigger.Four, AugmentAction.Hunt, 175, five: 260);
            Add("삼연발 산탄", AugmentTrigger.Four, AugmentAction.Scatter, 85, five: 125);
            Add("넉백 포탄", AugmentTrigger.Four, AugmentAction.Push, 150, true, five: 225);

            Add("쌍발 미사일", AugmentTrigger.Match, AugmentAction.DoubleShot, 105, true);
            Add("집속 폭탄", AugmentTrigger.Four, AugmentAction.Splash, 150, true, five: 215);
            Add("흡혈탄", AugmentTrigger.Cascade, AugmentAction.Drain, 190, true);
            Add("융단 폭격", AugmentTrigger.OpeningTurn, AugmentAction.Scatter, 235, true);
            Add("지진 속박탄", AugmentTrigger.Four, AugmentAction.Root, 185, true, five: 270);
            Add("공성포", AugmentTrigger.Four, AugmentAction.Focus, 260, true, five: 380);

            string[][] tactics = {
                new[]{"방패 쌍발탄","방패 중포","방패 폭탄","생명력 회수","파쇄 사격","구속 탄환","방패 산탄","수호 일격","빈틈 포착","방패 밀치기"},
                new[]{"쌍발 포탑","공성 포탑","박격포","회복 포탑","철갑 포탑","속박 포탑","산탄 포탑","전방 포탑","추적 포탑","넉백 포탑"},
                new[]{"긴급 연사","긴급 저격","긴급 폭발탄","응급 흡혈","긴급 철갑탄","긴급 속박","긴급 산탄","긴급 사격","긴급 추격탄","긴급 밀치기"},
                new[]{"포위 연사","대장 저격","군중 폭격","포위 흡혈","전열 파쇄","포위 속박","포위 산탄","전열 돌파","각개 격파","포위 돌파"},
                new[]{"결전 쌍발탄","결전 저격","결전 폭발탄","결전 흡혈","결전 철갑탄","결전 속박","결전 산탄","결전 일격","결전 추격탄","결전 밀치기"}
            };
            AugmentTrigger[] tacticalTriggers = {AugmentTrigger.Guarded, AugmentTrigger.ThirdTurn, AugmentTrigger.Wounded, AugmentTrigger.Crowd, AugmentTrigger.Boss};
            int[] tacticPower = {80,180,85,110,75,90,70,155,165,120};
            int[] bonus = {5,55,0,0,15};
            for (int row = 0; row < tactics.Length; row++)
                for (int i = 0; i < tactics[row].Length; i++)
                    Add(tactics[row][i], tacticalTriggers[row], AugmentAction.DoubleShot+i, tacticPower[i]+bonus[row], true);

            Stat("선봉대","매 라운드 첫 턴에 공격력 +30%",30);
            Stat("비상 화력","성문 체력이 절반 이하일 때 공격력 +25%",25);
            Stat("연쇄 가속","낙하 연쇄 동안 공격력 +20%",20);
            Stat("성문 보강","매 라운드 첫 턴에 최대 체력의 15%만큼 보호막 획득",15);
            Stat("응급 수리","성문 체력이 절반 이하라면 턴 종료 시 최대 체력의 5% 회복",5);
            Stat("방어 태세","턴 시작 시 체력이 가득 차 있으면 최대 체력의 8%만큼 보호막 획득",8);
            Stat("공격력 증가","원정 동안 공격력 +20%",20);
            Stat("최대 체력 증가","원정 동안 최대 체력 +20%. 늘어난 만큼 즉시 회복",20);
            Stat("보호막","턴 시작 시 최대 체력의 4%만큼 보호막 획득",4);
            Stat("전투 집중","3턴마다 그 턴 동안 공격력 +35%",35);
            Stat("재생","3턴마다 턴 종료 시 최대 체력의 6% 회복",6);
            return list.ToArray();
        }
    }
}
