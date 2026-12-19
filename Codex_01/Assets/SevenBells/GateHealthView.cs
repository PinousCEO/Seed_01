using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class GateHealthView : MonoBehaviour
    {
        public RectTransform fill, trail;
        public Text value, shieldValue, feedback;
        public Image bar;
        static readonly Color Ruby = new Color32(230,68,84,255);
        static readonly Color Gold = new Color32(255,213,141,255);
        static readonly Color Mint = new Color32(133,246,186,255);
        static readonly Color Rose = new Color32(255,171,164,255);
        static readonly Color Ice = new Color32(157,229,246,255);
        BellBattle bound;
        int capacity=BellBattle.MaxHealth;
        int shownHp=-1, shownShield=-1;
        float damageTime, trailValue;
        const float GainDuration=.78f;
        float healthGainTime, shieldGainTime;
        Color normalValue, normalShield, gainColor;
        bool capturedColors;
        Image gainedHealth, shieldUnderline;

        public void Bind(BellBattle battle)
        {
            bool changed=bound!=battle;
            bound=battle; gameObject.SetActive(battle!=null);
            damageTime=0;feedback.enabled=false;shieldValue.enabled=true;bar.color=Ruby;
            shownHp=shownShield=-1;
            if(battle==null)return;
            if(changed)
            {
                if(!capturedColors){normalValue=value.color;normalShield=shieldValue.color;capturedColors=true;}
                healthGainTime=shieldGainTime=0;
                value.color=normalValue;shieldValue.color=normalShield;
                if(gainedHealth)gainedHealth.enabled=false;
                if(shieldUnderline)shieldUnderline.enabled=false;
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
                value.text=hp+" / "+capacity;
                float ratio=(float)hp/capacity;
                Width(fill,ratio);
                if(ratio>trailValue){trailValue=ratio;Width(trail,ratio);}
            }
            if(shownShield!=shield){
                bool raised=shownShield>=0 && shield>shownShield;
                shownShield=shield;shieldValue.text="보호막 "+shield;Layout();
                if(raised)GuildMotion.Pulse(shieldValue.rectTransform,.11f);
            }
        }

        void Layout()
        {
            bool detail=shownShield>0 || feedback.enabled;
            shieldValue.enabled=shownShield>0 && !feedback.enabled;
            value.rectTransform.anchoredPosition=new Vector2(0,detail?7:0);
            value.fontSize=detail?20:23;
        }
        internal void ShowSupportGain(int id)
        {
            if(bound==null)return;
            int previous=shownHp;
            Sync(bound.hp,bound.shield);
            if(id==1)
            {
                if(!shieldUnderline)
                {
                    shieldUnderline=UiKit.Rect("ShieldGainUnderline",shieldValue.transform).gameObject.AddComponent<Image>();
                    shieldUnderline.raycastTarget=false;
                    var rect=shieldUnderline.rectTransform;
                    rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);
                    rect.pivot=new Vector2(.5f,0);
                }
                shieldGainTime=GainDuration;
                DrawShieldGain();return;
            }
            if(previous<0 || shownHp<=previous)return;
            if(!gainedHealth)
            {
                gainedHealth=UiKit.Rect("RecoveredHealth",fill).gameObject.AddComponent<Image>();
                gainedHealth.raycastTarget=false;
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
            value.color=Color.Lerp(normalValue,gainColor,strength);
            gainedHealth.color=new Color(gainColor.r,gainColor.g,gainColor.b,strength);
            gainedHealth.enabled=healthGainTime>0;
        }

        void DrawShieldGain()
        {
            float t=1-shieldGainTime/GainDuration;
            float strength=1-Mathf.SmoothStep(0,1,t);
            shieldValue.color=Color.Lerp(normalShield,Ice,strength);
            var rect=shieldUnderline.rectTransform;
            float width=Mathf.Min(shieldValue.rectTransform.rect.width,shieldValue.preferredWidth);
            rect.sizeDelta=new Vector2(width*Mathf.Lerp(.22f,.95f,Mathf.SmoothStep(0,1,t*4)),2);
            shieldUnderline.color=new Color(Ice.r,Ice.g,Ice.b,strength);
            shieldUnderline.enabled=shieldGainTime>0 && shieldValue.enabled;
        }
        public void Hit(int hp,int shield,int lost,int absorbed)
        {
            Sync(hp,shield);
            if(lost==0 && absorbed==0)return;
            feedback.text=lost>0?"−"+lost+" HP":"방어 "+absorbed;
            feedback.color=lost>0?new Color32(255,151,142,255):Gold;
            feedback.enabled=true;Layout();damageTime=.9f;
            bar.color=lost>0?new Color32(255,220,204,255):Gold;
        }

        void Update()
        {
            if(Time.deltaTime<=0)return;
            if(healthGainTime>0){healthGainTime=Mathf.Max(0,healthGainTime-Time.deltaTime);DrawHealthGain();}
            if(shieldGainTime>0){shieldGainTime=Mathf.Max(0,shieldGainTime-Time.deltaTime);DrawShieldGain();}
            damageTime=Mathf.Max(0f,damageTime-Time.deltaTime);
            float goal=fill.anchorMax.x;
            if(trailValue>goal && damageTime<.68f)
            {
                trailValue=Mathf.MoveTowards(trailValue,goal,Time.deltaTime*.7f);
                Width(trail,trailValue);
            }
            if(!feedback.enabled)return;
            bar.color=Color.Lerp(bar.color,Ruby,Mathf.Min(1f,Time.deltaTime*12f));
            if(damageTime==0){feedback.enabled=false;Layout();bar.color=Ruby;}
        }
    }
}
