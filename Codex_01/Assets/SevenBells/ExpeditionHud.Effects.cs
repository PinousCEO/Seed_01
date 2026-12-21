using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class ExpeditionHud
    {
        // This strip shares the existing message area. A pinned rune automatically
        // reduces the space available to it. Never intercept taps on the board.
        sealed class Receipt
        {
            internal RectTransform root;
            internal Image icon;
            internal Text amount,extra;
            internal BattleEffect source;
        }
        readonly Receipt[] receipts=new Receipt[3];
        CanvasGroup effectStrip;
        int shown, lastTurn=-1;
        float leftToShow;
        internal void BindEffects(BellBattle b)
        {
            var host=UiKit.Rect("RecentEffects",game.message.transform);
            UiKit.Fill(host);
            effectStrip=host.gameObject.AddComponent<CanvasGroup>();
            effectStrip.blocksRaycasts=false;effectStrip.alpha=0;
            for(int i=0;i<receipts.Length;i++){
                var face=Plate(host,"Result"+i,0,0,106,44,new Color32(55,79,98,255),.5f);
                var icon=Badge(face,null,22,0,40);
                var text=UiKit.Label("Amount",face,UiKit.SemiBold,23,Warm,TextAnchor.MiddleCenter,FontStyle.Bold);
                text.raycastTarget=false;
                Pin(text.rectTransform,72,0,61,39);
                text.resizeTextForBestFit=true;text.resizeTextMinSize=14;text.resizeTextMaxSize=23;
                text.horizontalOverflow=HorizontalWrapMode.Wrap;
                var extra=UiKit.Label("Support",face,UiKit.SemiBold,16,Warm,TextAnchor.MiddleCenter,FontStyle.Bold);
                extra.raycastTarget=false;
                Pin(extra.rectTransform,72,-10,61,22);
                extra.resizeTextForBestFit=true;extra.resizeTextMinSize=12;extra.resizeTextMaxSize=16;
                receipts[i]=new Receipt{root=face,icon=icon,amount=text,extra=extra};
                face.gameObject.SetActive(false);
            }
            b.EffectResolved+=ShowReceipt;
        }
        Sprite WeaponArt(int owner)=>SpellIllustration.Get(RaidCodex.Starter(owner));
        void ShowReceipt(BattleEffect e)
        {
            var b=game.Battle;
            if(lastTurn!=b.ExpeditionTurn || leftToShow<=0)shown=0;
            lastTurn=b.ExpeditionTurn;
            int i=0;
            while(i<shown && (receipts[i].source.Id!=e.Id || receipts[i].source.Kind!=e.Kind))i++;
            if(i<shown){
                var old=receipts[i].source;
                e=new BattleEffect(e.Kind,e.Id,e.Damage+old.Damage,e.Armor+old.Armor,e.Heal+old.Heal,
                    e.Shield+old.Shield,e.Kind==EffectKind.Charge?old.Bonus+e.Bonus:e.Bonus,e.Cell);
            }
            else if(shown<receipts.Length)shown++;
            else i=0;
            var row=receipts[i];
            for(int j=i;j<shown-1;j++)receipts[j]=receipts[j+1];
            receipts[shown-1]=row;row.source=e;
            row.icon.sprite=e.Kind==EffectKind.Augment?game.progression.IconFor(e.Id):
                e.Kind==EffectKind.Weapon?WeaponArt(e.Id):
                e.Kind==EffectKind.Essence?SpellIllustration.Get(HeroWeave.Spell(e.Id)):
                WatermillArt.ItemIcon(game.Profile.BattleWeapon(e.Id)?.id ?? e.Id);
            row.icon.enabled=row.icon.sprite;
            row.amount.color=e.Damage>0?Warm:e.Heal>0?new Color32(128,244,170,255):new Color32(155,224,255,255);
            row.amount.text=e.Damage>0?e.Damage.ToString():e.Heal>0?"+"+e.Heal:e.Shield>0?"+"+e.Shield:
                e.Armor>0?"−"+e.Armor:e.Kind==EffectKind.Charge?"×"+e.Bonus:e.Bonus>0?"+"+e.Bonus+"%":"";
            bool pair=e.Damage>0 && (e.Heal>0 || e.Shield>0 || e.Armor>0);
            row.extra.enabled=pair;
            Pin(row.amount.rectTransform,72,pair?10:0,61,pair?24:39);
            row.amount.resizeTextMaxSize=pair?18:23;
            if(pair){
                row.extra.color=e.Heal>0?new Color32(128,244,170,255):new Color32(155,224,255,255);
                row.extra.text=e.Heal>0?"+"+e.Heal:e.Shield>0?"+"+e.Shield:"−"+e.Armor;
            }
            leftToShow=1.85f;
            LayoutReceipts();
            GuildMotion.Pulse(row.icon.rectTransform,.25f);
        }
        bool compactReceipts;
        void LayoutReceipts()
        {
            compactReceipts=game.threadButton.gameObject.activeSelf;
            int count=compactReceipts?Mathf.Min(2,shown):shown;
            for(int i=0;i<receipts.Length;i++){
                bool visible=i<shown && i>=shown-count;
                var r=receipts[i].root;
                if(visible!=r.gameObject.activeSelf)r.gameObject.SetActive(visible);
                if(visible)r.anchoredPosition=new Vector2((i-shown+(count+1)*.5f)*112,0);
            }
        }
        void UpdateEffects()
        {
            if(!effectStrip || leftToShow<=0)return;
            if(compactReceipts!=game.threadButton.gameObject.activeSelf)LayoutReceipts();
            bool hide=paused || combatHeld || game.Finished || game.archive.IsOpen || game.progression.modal.activeSelf
                || attackGainTime>0 || !game.message.enabled;
            if(!hide)leftToShow=Mathf.Max(0,leftToShow-Time.deltaTime);
            hide|=!string.IsNullOrEmpty(game.message.text) || (weakLane && weakLane.gameObject.activeSelf);
            effectStrip.alpha=hide?0:Mathf.Clamp01(leftToShow/.22f);
        }

        void ShowEffects(Button from)
        {
            var b=game.Battle;
            var c=Page(from,"RunEffects","전투 효과");
            var profile=game.Profile;
            c.Space(15);
            var window=c.Row("Effects",486);
            var surface=UiKit.Panel("Viewport",window,Color.clear,0);
            UiKit.Fill(surface.rectTransform);surface.raycastTarget=true;
            surface.gameObject.AddComponent<RectMask2D>();
            var list=UiKit.Rect("Inventory",surface.transform);
            list.anchorMin=new Vector2(0,1);list.anchorMax=Vector2.one;list.pivot=new Vector2(.5f,1);
            list.anchoredPosition=Vector2.zero;
            var scroll=surface.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;scroll.scrollSensitivity=40;scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.viewport=surface.rectTransform;scroll.content=list;
            int n=0;
            void Entry(Sprite art,string title,string condition,string effect,Color tint)
            {
                var row=UiKit.Rect("Entry"+n,list);
                Pin(row,0,-60-122*n++,560,116,.5f,1);
                var chip=Plate(row,"Seal",48,0,88,88,tint);
                Badge(chip,art,0,0,80,.5f);
                c.Line(row,"Name",title,209,32,208,39,23,Night);
                c.Line(row,"When",condition,438,32,232,39,20,Jade,TextAnchor.MiddleRight);
                var label=c.Line(row,"Effect",effect,330,-18,448,64,21,Ink);
                label.horizontalOverflow=HorizontalWrapMode.Wrap;label.verticalOverflow=VerticalWrapMode.Truncate;
                label.resizeTextMinSize=16;
                Plate(row,"Line",0,-59,550,2,new Color32(216,205,181,255),.5f);
            }
            foreach(int owner in b.Party.Where(b.HasWeapon)){
                int spell=RaidCodex.Starter(owner);
                string condition=BellCodex.Colors[spell/10]+" 매치";
                if(b.SkillReady(owner))condition+=$" · 충전 {b.WeaponCharge(owner)}/{HeroWeave.All[owner].Period}";
                string rider=RaidCodex.SpellRider(spell,owner==21 && profile.BattleWeapon(owner)?.tier>=EquipmentCodex.SupportTier);
                Entry(WeaponArt(owner),RaidCodex.SpellNames[spell],condition,
                    RaidCodex.SpellLine(spell,b.WeaponPower(owner))+(rider.Length>0?"\n"+rider:""),Warm);
            }
            foreach(int id in b.cards.OrderBy(id=>id)){
                var a=BellCodex.Augments[id];
                string condition=EffectStory.Condition(a);
                if(b.CountsAcrossRooms(id))
                    condition=game.AwaitingMove?$"누적 3턴마다 · {3-b.ExpeditionTurn%3}턴 후":"원정 누적 3턴마다";
                Entry(game.progression.IconFor(id),a.Name,condition,
                    ExpeditionProgressView.BriefEffect(id,a.Effect),new Color32(193,224,218,255));
            }
            foreach(var item in profile.EquippedAccessories){
                int family=TownBook.Set(item.id),pieces=profile.InSet(family);
                Entry(WatermillArt.ItemIcon(item.id),EquipmentCodex.Name(item.id),TownBook.Sets[family]+" 세트 · "+pieces+"개",
                    $"공격력 +{EquipmentCodex.AttackStat(item)}    성문 체력 +{EquipmentCodex.HealthStat(item)}",new Color32(221,210,239,255));
            }
            for(int family=0;family<TownBook.Sets.Length;family++){
                int pieces=profile.InSet(family);
                if(pieces<2)continue;
                Entry(WatermillArt.Rune(family),TownBook.Sets[family]+" 세트",pieces+"개 착용",
                    "성문 체력 +2"+(pieces>=4?"    "+BellCodex.Colors[family]+" 기본탄 +15%":""),Warm);
            }
            if(n==0){
                c.Line(window,"Empty","장비를 장착하거나 증강을 선택해 보세요",0,0,548,55,24,Jade,TextAnchor.MiddleCenter,.5f);
            }
            list.sizeDelta=new Vector2(0,122*n);
            c.Space(8);
            if(n>4){
                var range=c.Line(c.Row("Count",38),"Count","",0,0,550,34,20,Jade,TextAnchor.MiddleCenter,.5f);
                int first=-1;
                void UpdateRange(Vector2 pos){
                    int row=Mathf.Clamp(Mathf.RoundToInt((1-pos.y)*(n-4)),0,n-4);
                    if(row==first)return;
                    first=row;range.text=$"{row+1} – {row+4}   /   {n}";
                }
                UpdateRange(Vector2.up);scroll.onValueChanged.AddListener(UpdateRange);
            }
            c.Space(13);
            var back=c.Button(c.Row("Return",79),"EffectsBack","돌아가기",true);
            back.onClick.AddListener(BackToPause);
            c.Finish(back);
        }
    }
}
