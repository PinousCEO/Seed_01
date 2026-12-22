namespace SevenBells
{
    public sealed partial class ExpeditionProgressView
    {
        const string WardHint="\n이번 턴, HP보다 먼저 소모됩니다";
        internal static string DraftCondition(int id)
        {
            var card=BellCodex.Augments[id];
            if(id==0)return $"매치마다 1발  ·  공격력 {card.Percent}%";
            if(id==BellCodex.Sharpen)return $"원정 공격력 +{card.Percent}%";
            if(id==BellCodex.Bulwark)return $"원정 최대 체력 +{card.Percent}%";
            return card.Condition.Length>0?card.Condition:"지속 효과";
        }

        internal static string BriefEffect(int id,string original)
        {
            var card=BellCodex.Augments[id];
            if(card.Action==AugmentAction.Passive || id==0)return original;
            int low=card.Percent,high=card.PowerAt(5);
            string value=high==low?$"{low}%":$"{low}%  ·  5개↑ {high}%";
            return card.Action switch {
                AugmentAction.Missile=>"무작위 적  "+value+" 피해",
                AugmentAction.Guard=>"최대 체력 "+value+" 보호막"+WardHint,
                AugmentAction.Heal=>"최대 체력 "+value+" 회복",
                AugmentAction.Rear=>"맨 뒤 적  "+value+" 피해",
                AugmentAction.Pierce=>"세로 한 열  "+value+" 피해",
                AugmentAction.Sweep=>"가로 한 줄  "+value+" 피해",
                AugmentAction.DoubleShot=>"무작위 2발  ·  발당 "+value,
                AugmentAction.Snipe=>"최고 체력 적  "+value+" 피해",
                AugmentAction.Splash=>"선두와 인접 적  "+value+" 피해",
                AugmentAction.Drain=>"선두  "+value+" 피해  ·  25% 흡혈",
                AugmentAction.Break=>"최고 방어 적  ·  공격력 "+value+"만큼 방어도 제거",
                AugmentAction.Root=>"선두  "+value+" 피해  ·  이동 1회 차단",
                AugmentAction.Scatter=>"최대 3마리  ·  각각 "+value+" 피해",
                AugmentAction.Focus=>"선두  "+value+" 피해",
                AugmentAction.Hunt=>"최저 체력 적  "+value+" 피해",
                AugmentAction.Push=>"선두  "+value+" 피해  ·  일반 적 밀침",
                AugmentAction.Wave=>$"반경 1~3칸  ·  {low}~{high}% 피해",
                _=>original
            };
        }

        string DraftEffect(int id)
        {
            var card = BellCodex.Augments[id];
            if (id == 0)
                return "같은 속성 미사일로 무작위 적 공격";
            if (id == BellCodex.Sharpen || id == BellCodex.Bulwark)
            {
                int bonus = battle.cards.Contains(id) ? 0 : card.Percent;
                if (id == BellCodex.Sharpen)
                    return $"현재 공격력  {battle.AttackPower} → {battle.AttackWithBonus(bonus)}";

                int after = battle.HealthWithBonus(bonus);
                return $"최대 체력  {battle.HealthLimit} → {after}\n획득 즉시 체력 {after - battle.HealthLimit} 회복";
            }
            if(card.Action==AugmentAction.Guard || id is 95 or 97 or 100)
                return card.Effect+WardHint;
            return card.Effect;
        }
    }
}
