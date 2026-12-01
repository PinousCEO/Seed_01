namespace SevenBells
{
    public sealed partial class ExpeditionProgressView
    {
        static string DraftCondition(int id)
        {
            var card=BellCodex.Augments[id];
            if(id==0)return $"매치마다 1발  ·  공격력 {card.Percent}%";
            if(id==BellCodex.Sharpen)return $"이번 원정 동안 공격력 +{card.Percent}%";
            if(id==BellCodex.Bulwark)return $"이번 원정 동안 최대 체력 +{card.Percent}%";
            return card.Condition.Length>0?card.Condition:"지속 효과";
        }

        string DraftEffect(int id)
        {
            var card = BellCodex.Augments[id];
            if (id == 0)
                return "맞춘 보석과 같은 속성의 미사일이\n무작위 적 하나를 공격합니다.";
            if (id == BellCodex.Sharpen || id == BellCodex.Bulwark)
            {
                int bonus = battle.cards.Contains(id) ? 0 : card.Percent;
                if (id == BellCodex.Sharpen)
                    return $"현재 공격력  {battle.AttackPower} → {battle.AttackWithBonus(bonus)}";

                int after = battle.HealthWithBonus(bonus);
                return $"최대 체력  {battle.HealthLimit} → {after}\n획득 즉시 체력 {after - battle.HealthLimit} 회복";
            }
            return card.Effect;
        }
    }
}
