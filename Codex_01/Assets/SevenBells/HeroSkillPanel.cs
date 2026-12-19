using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SevenBells
{
    // 장비 스킬 발동 연출: 퍼즐 위에 장비 아이콘·스킬명·효과를 띄운 뒤 전장 타격을 재생합니다.
    public sealed class HeroSkillPanel : MonoBehaviour
    {
        [SerializeField] SevenBellsGame game;
        BellBattle battle;
        CancellationTokenSource lifetime;
        SkillCallout callout;
        float bannerAge,bannerDuration;
        bool holdingForCast;
        public bool IsPlaying => callout && callout.gameObject.activeSelf;
        internal bool Busy { get; private set; }

        public void Bind(BellBattle next)
        {
            if (battle != null) battle.PresentHeroSkill = null;
            if (lifetime != null)
            {
                lifetime.Cancel();
                lifetime.Dispose();
                lifetime = null;
            }
            ReleaseHold();
            if (callout) callout.Hide();
            Busy = false;
            battle = next;
            if (battle != null)
            {
                lifetime = new CancellationTokenSource();
                battle.PresentHeroSkill = Play;
            }
        }

        void OnDestroy() => Bind(null);

        SkillCallout Callout()
        {
            if (!callout) callout = SkillCallout.Create((RectTransform)game.tiles[0].rectTransform.parent, game.roomTitle.font);
            return callout;
        }

        void ReleaseHold()
        {
            if(holdingForCast && game && game.hud)game.hud.HoldCombat(false);
            holdingForCast=false;
        }

        void Update()
        {
            if(!IsPlaying || game.hud.IsPaused)return;
            bannerAge+=Time.unscaledDeltaTime;
            callout.Pose(bannerAge/bannerDuration);
            if(bannerAge>=bannerDuration)callout.Hide();
        }

        async Task Play(int source,int[] cells,bool extra,System.Func<int,Task> land)
        {
            var token = lifetime.Token;
            int item = battle.ActiveHero;
            Busy = true;
            var c = Callout();
            int element = RaidCodex.Element(item);
            var weapon=game.Profile.BattleWeapon(item);
            int gearId=weapon?.id ?? item;
            int spell=HeroWeave.Spell(item);
            var icon=SpellIllustration.Get(spell);
            bannerAge=0;bannerDuration=extra?.32f:.85f;
            int power=weapon==null?0:EquipmentCodex.SpellPower(weapon,true);
            int coefficient=RaidCodex.HitPercent(spell,RaidCodex.EssenceBoost+power);
            c.Show(game.tiles[source].rectTransform,icon, EquipmentCodex.Name(gearId), EquipmentCodex.SkillName(item),
                "정수 타격 · 공격력 "+coefficient+"%", EquipmentCodex.SlotColors[element], EquipmentCodex.TierColors[Mathf.Clamp(weapon?.tier ?? 0, 0, 4)]);
            if(game.watermill)game.watermill.Collecting(source,true);
            try
            {
                if(!extra)
                {
                    holdingForCast=true;game.hud.HoldCombat(true);
                    while(bannerAge<.30f || game.hud.IsPaused)await Awaitable.NextFrameAsync(token);
                    ReleaseHold();
                }
                // The caption finishes its own fade while the hit is resolved at contact.
                await game.court.ReleaseHeroSpell(item,cells,BellBattle.LaneForRune(source),token,land);
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    if(game.watermill)game.watermill.Collecting(source,false);
                    ReleaseHold();
                    Busy = false;
                }
            }
        }
    }
}
