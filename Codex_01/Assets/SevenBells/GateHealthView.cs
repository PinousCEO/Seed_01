using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class GateHealthView : MonoBehaviour
    {
        public RectTransform fill, trail;
        public Text value, shieldValue, feedback;
        internal Image shieldRim;
        Image shieldBadge;
        RawImage shieldIcon;
        int shownShield=-1, blocked, added;
        float shieldNotice;
        public Image bar;
        static readonly Color Ruby = new Color32(243,48,78,255);
        static readonly Color Critical = new Color32(225,39,57,255);
        bool LowHealth => shownHp*4<=capacity;
        Color HealthColor => LowHealth ? Critical : Ruby;
        Color ValueColor => LowHealth ? new Color32(255,148,132,255) : normalValue;
        static readonly Color Gold = new Color32(255,213,141,255);
        static readonly Color Mint = new Color32(133,246,186,255);
        static readonly Color Rose = new Color32(255,171,164,255);
        BellBattle bound;
        int capacity=BellBattle.MaxHealth;
        int shownHp=-1;
        float damageTime, trailValue;
        const float GainDuration=.78f;
        float healthGainTime;
        Color normalValue, gainColor;
        bool capturedColors;
        Image gainedHealth;

        public void Bind(BellBattle battle)
        {
            bool changed=bound!=battle;
            bound=battle; gameObject.SetActive(battle!=null);
            damageTime=0;bar.color=Ruby;
            shownHp=-1;
            shownShield=-1;
            shieldNotice=0;
            blocked=added=0;
            if(battle==null)return;
            if(changed)
            {
                if(!capturedColors){normalValue=value.color;capturedColors=true;}
                healthGainTime=0;
                value.color=normalValue;
                if(gainedHealth)gainedHealth.enabled=false;
            }
            capacity=battle.HealthLimit;Sync(battle.hp,battle.shield);
            trailValue=fill.anchorMax.x;Width(trail,trailValue);
        }

        static void Width(RectTransform rect,float fraction)
        {
            rect.anchorMax=new Vector2(fraction,1f);
        }

        public void Sync(int hp,int shield)
        {
            if(bound!=null && capacity!=bound.HealthLimit){capacity=bound.HealthLimit;shownHp=-1;}
            hp=Mathf.Clamp(hp,0,capacity);
            if(shownHp!=hp)
            {
                if(hp<shownHp && healthGainTime>0){healthGainTime=0;DrawHealthGain();}
                if(shownHp>=0)GuildMotion.Pulse(value.rectTransform,hp>shownHp?.09f:.065f,0,.225f);
                shownHp=hp;
                value.text=BattleGaugeArt.Count(hp,capacity);
                if(bound!=null && healthGainTime<=0)value.color=ValueColor;
                float ratio=(float)hp/capacity;
                if(damageTime<=0)bar.color=HealthColor;
                Width(fill,ratio);
                if(ratio>trailValue){trailValue=ratio;Width(trail,ratio);}
            }
            ShowShield(shield);
        }

        internal void BuildShieldBadge(RectTransform rail)
        {
            shieldBadge=UiKit.Panel("ShieldBadge",rail,new Color32(10,41,66,235),10);
            shieldBadge.raycastTarget=false;
            shieldIcon=BellArt.Make(shieldBadge.transform,BellArt.Part.Shield,"ShieldIcon");
            var label=shieldValue;
            label.rectTransform.SetParent(shieldBadge.transform,false);
            label.gameObject.SetActive(true);
            label.font=UiKit.SemiBold;
            label.fontSize=19;
            label.fontStyle=FontStyle.Normal;
            label.alignment=TextAnchor.MiddleCenter;
            label.alignByGeometry=true;
            label.resizeTextForBestFit=false;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            label.raycastTarget=false;
            shieldBadge.gameObject.SetActive(false);
        }

        internal void ShowShield(int amount)
        {
            if(!shieldBadge || amount==shownShield)return;
            bool gain=shownShield>=0 && amount>shownShield;
            if(gain)
            {
                blocked=0;
                if(shownShield>0)added+=amount-shownShield;
                shieldNotice=added>0?1f:0;
            }
            else if(amount<shownShield)
            {
                added=0;
                if(blocked==0)shieldNotice=amount==0?.9f:0;
            }
            shownShield=amount;
            shieldRim.enabled=amount>0;
            DrawShield();
            if(gain)GuildMotion.Pulse(shieldBadge.rectTransform,.14f,0,.28f);
        }

        void DrawShield()
        {
            bool active=shownShield>0;
            shieldBadge.gameObject.SetActive(active || shieldNotice>0);
            shieldIcon.enabled=active;
            if(!active && shieldNotice<=0)return;
            string text=active ? $"보호막 {shownShield}" : "보호막 종료";
            if(added>0)text+=$"  (+{added})";
            if(blocked>0)text=(active?text+"  ·  ":"")+$"피해 {blocked} 흡수";
            shieldValue.text=text;
            shieldValue.color=active ? new Color32(202,249,255,255) : GuildTheme.White;
            shieldBadge.color=active ? new Color32(10,41,66,242) : new Color32(18,32,44,221);
            float w=Mathf.Ceil(shieldValue.preferredWidth);
            // Centre the icon and its current text together, independently of the HP fill.
            float badgeWidth=w+(active?44:20);
            GuildPostcard.Pin(shieldBadge.rectTransform,0,0,badgeWidth,22,.5f);
            GuildPostcard.Pin(shieldIcon.rectTransform,17,0,25,27);
            GuildPostcard.Pin(shieldValue.rectTransform,active?12:0,0,w+2,26,.5f);
        }

        internal void ShowSupportGain(int id)
        {
            if(bound==null)return;
            int previous=shownHp;
            Sync(bound.hp,bound.shield);
            if(id==1)return;
            if(previous<0 || shownHp<=previous)return;
            if(!gainedHealth)
            {
                gainedHealth=UiKit.Panel("RecoveredHealth",fill,Mint,BattleSkin.HealthHeight/2);
            }
            // The coloured section is exactly the newly gained part of the filled HP.
            float from=(float)previous/shownHp;
            UiKit.Place(gainedHealth.rectTransform,new Vector2(from,0),Vector2.one,Vector2.zero,Vector2.zero);
            gainColor=id==99?Rose:Mint;
            healthGainTime=GainDuration;
            DrawHealthGain();
        }

        void DrawHealthGain()
        {
            float strength=Mathf.SmoothStep(0,1,healthGainTime/GainDuration);
            value.color=Color.Lerp(ValueColor,gainColor,strength);
            gainedHealth.color=new Color(gainColor.r,gainColor.g,gainColor.b,strength);
            gainedHealth.enabled=healthGainTime>0;
        }

        public void Hit(int hp,int shield,int lost,int absorbed)
        {
            Sync(hp,shield);
            if(lost==0 && absorbed==0)return;
            if(absorbed>0 && shieldBadge)
            {
                blocked=absorbed;
                shieldNotice=1.2f;
                DrawShield();
            }
            damageTime=.9f;
            bar.color=lost>0?new Color32(255,220,204,255):Gold;
        }

        void Update()
        {
            if(Time.deltaTime<=0)return;
            if(shieldNotice>0)
            {
                shieldNotice=Mathf.Max(0,shieldNotice-Time.deltaTime);
                if(shieldNotice==0){blocked=added=0;DrawShield();}
            }
            if(healthGainTime>0){healthGainTime=Mathf.Max(0,healthGainTime-Time.deltaTime);DrawHealthGain();}
            bool flashing=damageTime>0;
            damageTime=Mathf.Max(0f,damageTime-Time.deltaTime);
            float goal=fill.anchorMax.x;
            if(trailValue>goal && damageTime<.68f)
            {
                trailValue=Mathf.MoveTowards(trailValue,goal,Time.deltaTime*.7f);
                Width(trail,trailValue);
            }
            if(!flashing)return;
            bar.color=Color.Lerp(bar.color,HealthColor,Mathf.Min(1f,Time.deltaTime*12f));
            if(damageTime==0)bar.color=HealthColor;
        }
    }
}
