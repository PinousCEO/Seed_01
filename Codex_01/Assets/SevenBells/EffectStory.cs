using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;
using Print=SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    // A non-interactive example. No swaps, random numbers or combat callbacks.
    internal sealed class EffectStory
    {
        internal readonly RectTransform panel;
        readonly RectTransform[] gems=new RectTransform[5], targets=new RectTransform[9];
        readonly bool[] struck=new bool[9];
        readonly Image effect,receiver;
        readonly Text trigger,answer,amount;
        readonly RectTransform ring,streak;
        Image directHit;
        int floorExample;
        readonly CanvasGroup ink;
        static readonly string[] targetsByAction={"무작위","보호막","회복","맨 뒤","세로 관통","가로 관통","무작위 두 발","최고 체력","십자 범위","흡혈","방어 파괴","이동 봉쇄","세 갈래","선두","최저 체력","밀어내기","주변 폭발"};
        static readonly string[] triggers={"모든 매치","4개 이상 매치","낙하 연쇄","첫 턴","보호막 보유","3턴마다","체력 절반 이하","적 3마리 이상","보스 생존","지속"};
        internal static string Condition(AugmentDefinition a)=>triggers[(int)a.Trigger]+(a.Once?" · 턴당 1회":"");
        static readonly string[] passive={"첫 턴","체력 절반 이하","낙하 연쇄","첫 턴","체력 절반 이하","체력 가득","즉시 적용","즉시 적용","매 턴","3턴마다","3턴마다"};
        static readonly Color32 ice=new(132,229,225,255);
        static readonly Color32 ember=new(255,165,117,255);
        int count;
        bool buff,passiveMode;
        Color32 accent;
        internal EffectStory(Transform parent)
        {
            panel=Plate(parent,"EffectExample",0,0,624,158,Night,.5f);
            ink=panel.gameObject.AddComponent<CanvasGroup>();
            ink.blocksRaycasts=false;
            Text Caption(string name,float x,float y,float width,int size,Color color)
            {
                var t=UiKit.Label(name,panel,UiKit.SemiBold,size,color,TextAnchor.MiddleCenter,FontStyle.Bold);
                t.raycastTarget=false;Pin(t.rectTransform,x,y,width,size*1.6f,.5f);
                t.resizeTextForBestFit=true;t.resizeTextMinSize=17;t.resizeTextMaxSize=size;
                return t;
            }
            trigger=Caption("Trigger",-187,-42,222,23,Color.white);
            answer=Caption("Target",201,27,199,23,Color.white);
            amount=Caption("Amount",201,-14,205,29,Warm);
            for(int i=0;i<gems.Length;i++)
                gems[i]=Badge(panel,WatermillArt.Rune(0),0,0,54,.5f,"Match"+i).rectTransform;
            for(int i=0;i<9;i++){
                var tile=UiKit.Panel("Cell"+i,panel,Ink,4);
                tile.raycastTarget=false;targets[i]=tile.rectTransform;
                Pin(targets[i],58+(i%3-1)*29,13+(i/3-1)*29,24,24,.5f);
            }
            receiver=Badge(panel,null,58,18,90,.5f,"Support");
            streak=Plate(panel,"Flight",-40,18,60,5,Warm,.5f);
            ring=GuildPostcardGraphic.Make("Impact",panel,Print.Display,Warm).rectTransform;
            Pin(ring,58,13,124,124,.5f);
            ring.SetAsFirstSibling();
            effect=Badge(panel,null,-48,18,68,.5f,"Source");
            Off();
        }
        internal void Off()=>panel.gameObject.SetActive(false);
        static int FormMask(int form)=>form switch {
            1=>0x012,3=>0x092,4=>0x0ba,5=>0x01a,6 or 7=>0x002,8=>0x038,9=>0x1ff,_=>0x010
        };
        static int Mask(AugmentAction a)=>a switch {
            AugmentAction.Pierce=>FormMask(3),AugmentAction.Sweep=>FormMask(8),
            AugmentAction.Splash or AugmentAction.Wave=>FormMask(4),
            AugmentAction.Scatter=>0x10a,AugmentAction.DoubleShot=>0x081,
            AugmentAction.Rear=>0x080, AugmentAction.Drain or AugmentAction.Focus or
            AugmentAction.Root or AugmentAction.Push=>0x002,_=>0x010
        };
        void Set(Sprite icon,Sprite origin,int number,string condition,string outcome,string value,int mask,Sprite support,int ground=0)
        {
            panel.gameObject.SetActive(true);
            effect.sprite=icon;effect.enabled=icon;
            buff=support!=null;
            accent=buff?ice:ground!=0?Warm:ember;
            passiveMode=number==0;
            receiver.sprite=support;receiver.enabled=buff && !passiveMode;
            Pin(trigger.rectTransform,-187,passiveMode?0:-42,222,45,.5f);
            floorExample=ground;
            if(ground!=0){
                // The bullseye and its label are distinct from the three blue floor tiles.
                if(!directHit){
                    directHit=UiKit.Panel("DirectHit",targets[4],Night,7,3);
                    Pin(directHit.rectTransform,0,0,18,18,.5f);
                }
                Pin(amount.rectTransform,201,35,198,44,.5f);
                Pin(answer.rectTransform,201,-20,200,72,.5f);
            }else{
                Pin(answer.rectTransform,passiveMode?164:201,27,199,40,.5f);
                Pin(amount.rectTransform,passiveMode?164:201,-16,passiveMode?252:208,51,.5f);
            }
            if(directHit)directHit.enabled=ground!=0;
            ring.anchoredPosition=passiveMode?Vector2.zero:new Vector2(58,13);
            streak.gameObject.SetActive(!passiveMode);
            trigger.text=condition;answer.text=outcome;amount.text=value;
            answer.color=ground!=0?(Color)ice:Color.white;
            amount.color=buff?ice:Warm;
            count=number;
            float size=number==1?78:number==4?43:53;
            for(int i=0;i<gems.Length;i++){
                gems[i].gameObject.SetActive(i<count);
                if(i>=count)continue;
                Pin(gems[i],-187+(i-(count-1)*.5f)*size,18,size,size,.5f);
                gems[i].GetComponent<Image>().sprite=origin;
            }
            for(int i=0;i<9;i++){
                struck[i]=(mask&(1<<i))!=0;
                targets[i].gameObject.SetActive(!buff);
                bool floor=(ground&(1<<i))!=0;
                targets[i].GetComponent<Image>().color=floor?new Color32(46,151,255,255):struck[i]?accent:new Color32(80,111,132,255);
                targets[i].localScale=Vector3.one;
            }
            Pose(.8f);
        }
        internal void Choice(BellBattle battle,int id,Sprite icon)
        {
            var a=BellCodex.Augments[id];
            bool stat=a.Trigger==AugmentTrigger.Passive, ward=a.Action==AugmentAction.Guard || id==95 || id==97 || id==100;
            bool life=a.Action==AugmentAction.Heal || id==96 || id==102;
            int n=a.Trigger==AugmentTrigger.Four?4:3;
            int power=battle.AugmentPower(id,n,true);
            string result=stat?ward?"보호막":life?"회복":id==99?"최대 체력":"공격력":targetsByAction[(int)a.Action];
            string value=ward || life?"+"+battle.ScaleHealth(power):stat?"+"+a.Percent+"%":
                (a.Action==AugmentAction.Break?"방어도 −":"기본 피해 ")+battle.ScaleAttack(power)+(a.Action==AugmentAction.DoubleShot?" ×2":"");
            if(id==98)value=battle.AttackPower+" → "+battle.AttackWithBonus(a.Percent);
            if(id==99)value=battle.HealthLimit+" → "+battle.HealthWithBonus(a.Percent);
            Sprite support=ward?WatermillArt.Augment(1):life || id==99?WatermillArt.Augment(99):stat?WatermillArt.Augment(98):null;
            Set(icon,stat?null:WatermillArt.Rune(BellBattle.BuildGroup(id) is >=0 and <5?BellBattle.BuildGroup(id):2),stat?0:n,
                stat?passive[id-92]:triggers[(int)a.Trigger],result,value,
                a.Action==AugmentAction.Wave && AugmentDefinition.WaveRadius(n)>=2?FormMask(9):Mask(a.Action),support);
        }
        // `id` is the spell cast: the weapon's own, or the one its essence casts.
        internal void Spell(Sprite icon,int id,int hit,bool essence)
        {
            int element=id/10;
            bool volley=id%10==0;
            Set(icon,WatermillArt.Rune(element),essence?1:3,BellCodex.Colors[element]+(essence?" 정수":" 매치"),
                RaidCodex.SpellAim(id),(volley?"발당 ":id==1?"중심 직격 ":"기본 피해 ")+hit+(volley?" ×"+(essence?RaidCodex.EssenceShots:3):""),
                RaidCodex.SpellMask(id),null,id==1?RaidCodex.BottleFloorExample:0);
        }
        internal void Pose(float t)
        {
            bool motion=GuildSettings.Motion;
            ink.alpha=motion?Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.16f)):1;
            if(!motion)t=.77f;
            float fly=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.51f,t));
            float flash=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.45f,.77f,t));
            for(int i=0;i<count;i++){
                float pulse=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.03f+i*.038f,.26f+i*.038f,t));
                gems[i].localScale=Vector3.one*(1+.19f*pulse);
            }
            float x=Mathf.Lerp(-90,-31,fly);
            effect.rectTransform.anchoredPosition=passiveMode?Vector2.zero:new Vector2(x,18+13*Mathf.Sin(fly*Mathf.PI));
            effect.rectTransform.localScale=Vector3.one*((passiveMode?1.16f:.83f)+.16f*fly+.12f*flash);
            streak.localScale=new Vector3(.35f+.75f*fly,1,1);
            streak.anchoredPosition=new Vector2(x-18,18);
            ring.localScale=Vector3.one*(.5f+flash*.8f);
            ring.GetComponent<CanvasRenderer>().SetAlpha(flash*.68f);
            if(buff)receiver.rectTransform.localScale=Vector3.one*(1+.13f*flash);
            else for(int i=0;i<9;i++){
                if(struck[i])targets[i].localScale=Vector3.one*(1+.20f*flash);
                else if((floorExample&(1<<i))!=0){
                    float spread=motion?Mathf.InverseLerp(.53f,.85f,t):1;
                    targets[i].localScale=Vector3.one*(1+.17f*Mathf.Sin(Mathf.PI*spread));
                }
            }
            amount.rectTransform.localScale=Vector3.one*(1+.07f*flash);
        }
    }
}
