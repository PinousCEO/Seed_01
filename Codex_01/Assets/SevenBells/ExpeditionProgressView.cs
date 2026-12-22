using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class ExpeditionProgressView : MonoBehaviour
    {
        [Serializable]
        public sealed class Card
        {
            public AugmentChoiceButton button;
            public AugmentCardFace frame;
            public Image relic;
            public Text school, title, rule, limit;
            public CanvasGroup opacity;

            internal ComicAugmentArt comic;
        }

        public RectTransform meter, fill, sheet, pickupLayer;
        public RectTransform pickupTemplate;
        public Button inspectAugments;
        public Text level, experience, reached;
        Text selectionHint;
        Text draftTitle;
        RectTransform masthead, receipt;
        CanvasGroup mastheadInk;
        ComicAcquisitionBurst burst;
        Image backdrop;
        Vector2 pickedOrigin;
        static readonly Color32 BackdropColor = new Color32(24,32,42,170);
        const float CardHeight = 184f, NoteHeight = 46f, ExtraHeight = 36f, Gutter = 11f;
        public const float AcquisitionDuration = 1.74f;
        EffectStory example;
        internal bool ShowingPick=>modal.activeSelf && acquiredIndex>=0 && transitionAge<AcquisitionDuration;
        float transitionAge;
        public GameObject modal;
        public Card[] cards;
        public Sprite[] relics, weaveRelics;
        public Text description, confirmLabel;
        public Button confirm;
        public RectTransform selectionMark;
        int acquiredIndex = -1;
        int attackBeforePick=-1;
        List<int> showing;
        SevenBellsGame game;
        BellBattle battle;
        bool accepting, firstDraft, expandedRules;
        Text detailsCaption;
        string[] originalEffects,shortEffects;
        int incoming, deliveredXP, shownXP, shownLevel;
        bool filling;
        readonly Stack<RectTransform> spareShards = new Stack<RectTransform>();
        public bool Collecting => incoming>0 || filling;

        public void Initialize(SevenBellsGame owner)
        {
            game=owner;
            GuildPress.Bind(inspectAugments);
            inspectAugments.onClick.AddListener(OpenAugments);
            for(int i=0;i<cards.Length;i++)
            {
                int index=i;
                GuildPress.Bind(cards[i].button,cards[i].relic.rectTransform);
                cards[i].button.onClick.AddListener(()=>game.Choose(index));
            }
        }
        internal void Style()
        {
            sheet.sizeDelta=new Vector2(688,876);
            backdrop=modal.GetComponent<Image>();
            backdrop.color=BackdropColor;
            masthead=(RectTransform)sheet.Find("AugmentBackdrop");
            if(!masthead.TryGetComponent(out mastheadInk))mastheadInk=masthead.gameObject.AddComponent<CanvasGroup>();
            masthead.GetComponent<AugmentCardFace>().enabled=false;
            ComicAugmentArt.Add(masthead,"CaptionInk",ComicAugmentArt.Shape.Title);
            masthead.localRotation=Quaternion.identity;
            foreach(Transform child in sheet)
                if(child.name=="ReliquaryLining" || child.name=="Trim" || child.name=="EndCap" || child.name=="GateCrest")
                    child.gameObject.SetActive(false);
            selectionMark.gameObject.SetActive(false);

            var ink=GuildTheme.Ink;
            draftTitle=sheet.Find("Title").GetComponent<Text>();
            draftTitle.transform.SetParent(masthead,false);
            reached.transform.SetParent(masthead,false);
            Format(draftTitle,-82,-15,380,54,40,GuildTheme.White,TextAnchor.MiddleLeft);
            Format(reached,-82,30,376,30,21,GuildPostcard.Warm,TextAnchor.MiddleLeft);
            originalEffects=new string[cards.Length];shortEffects=new string[cards.Length];
            var toggle=UiKit.Rect("Details",masthead);
            Place(toggle,227,0,134,76);
            detailsCaption=UiKit.Label("More",toggle,UiKit.SemiBold,26,GuildPostcard.Warm,TextAnchor.MiddleCenter);
            UiKit.Fill(detailsCaption.rectTransform);
            GuildPostcard.Press(toggle,"ToggleDraftInfo",()=>{
                if(!accepting || showing==null || game.hud.IsPaused || game.archive.IsOpen)return;
                EndDeal();
                expandedRules=!expandedRules;
                ArrangeOffers();
                for(int i=0;i<showing.Count;i++)GuildMotion.Row(cards[i].limit.rectTransform,i);
            });

            selectionHint=sheet.Find("SelectionHint").GetComponent<Text>();
            Format(selectionHint,0,0,630,46,22,WatermillArt.Cream,TextAnchor.MiddleCenter);
            WatermillArt.Lettering(selectionHint);
            description.gameObject.SetActive(false);
            confirm.interactable=false;
            confirm.gameObject.SetActive(false);

            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                card.frame.transform.Find("ContrastShade").gameObject.SetActive(false);
                card.frame.enabled=false;
                card.comic=ComicAugmentArt.Add(card.frame.transform,"PanelInk",ComicAugmentArt.Shape.Strip);
                card.comic.raycastTarget=true;
                card.button.targetGraphic=card.comic;
                card.button.transition=Selectable.Transition.None;
                card.relic.preserveAspect=true;
                card.relic.raycastTarget=false;
                Format(card.title,0,0,368,53,35,ink,TextAnchor.MiddleLeft);
                Format(card.rule,0,0,368,36,22,GuildPostcard.Jade,TextAnchor.MiddleLeft);
                Format(card.limit,0,0,368,85,23,ink,TextAnchor.MiddleLeft);
                Format(card.school,0,0,368,25,18,GuildPostcard.Jade,TextAnchor.MiddleLeft);
                card.title.fontStyle=card.rule.fontStyle=FontStyle.Bold;
                card.limit.supportRichText=true;
            }
            burst=ComicAcquisitionBurst.Add(cards[0].frame.rectTransform);
            example=new EffectStory(sheet);
            var skip=GuildPostcard.Press(example.panel,"FinishExample",()=>{
                if(transitionAge>=.53f && !game.hud.IsPaused)
                    transitionAge=Mathf.Max(transitionAge,AcquisitionDuration*.9f);
            });
            example.panel.GetComponent<CanvasGroup>().blocksRaycasts=true;
            skip.navigation=new Navigation{mode=Navigation.Mode.None};
            receipt=(RectTransform)new GameObject("AcquiredStamp",typeof(RectTransform)).transform;
            receipt.SetParent(sheet,false);
            ComicAugmentArt.Add(receipt,"StampInk",ComicAugmentArt.Shape.Title);
            confirmLabel.transform.SetParent(receipt,false);
            Format(confirmLabel,-5,2,115,52,34,GuildTheme.White,TextAnchor.MiddleCenter);
            confirmLabel.text="획득";
            receipt.gameObject.SetActive(false);
        }
        static void Place(RectTransform rect,float x,float y,float w,float h)
        {
            rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
            rect.sizeDelta=new Vector2(w,h); rect.anchoredPosition=new Vector2(x,y);
        }
        static void Format(Text text,float x,float y,float w,float h,int size,Color ink,TextAnchor align)
        {
            Place(text.rectTransform,x,y,w,h);
            text.font=UiKit.SemiBold; text.fontStyle=FontStyle.Normal; text.color=ink;
            text.alignment=align; text.fontSize=size; text.resizeTextForBestFit=true;
            text.resizeTextMinSize=Mathf.Max(14,size-5); text.resizeTextMaxSize=size;
            text.horizontalOverflow=HorizontalWrapMode.Wrap; text.verticalOverflow=VerticalWrapMode.Truncate;
            text.lineSpacing=1; text.raycastTarget=false;
        }
        public Sprite IconFor(int id) => WatermillArt.Augment(id);

        internal Sprite EquipmentIcon(int item) => WatermillArt.Gear(item,game.spellIcons,relics);

        void OpenAugments()
        {
            if(!game.CanTouchBoard)return;
            game.hud.CancelBoardInput();
            game.archive.Open(1);
        }

        public void Bind(BellBattle next)
        {
            if(battle!=null)battle.ExperienceGained-=OnExperience;
            StopAllCoroutines();
            spareShards.Clear();
            sweep=null;
            incoming=deliveredXP=0;
            filling=false;
            for(int i=pickupLayer.childCount-1;i>=0;i--)
            {
                var child=pickupLayer.GetChild(i);
                if(child!=pickupTemplate)Destroy(child.gameObject);
            }
            HideCards();
            battle=next;
            meter.gameObject.SetActive(next!=null);
            if(next==null)return;
            battle.ExperienceGained+=OnExperience;
            shownLevel=battle.Level;
            shownXP=battle.Experience;
            RefreshMeter(shownXP,BellBattle.RequiredExperience(shownLevel));
        }

        void OnDestroy()
        {
            if(battle!=null)battle.ExperienceGained-=OnExperience;
        }

        void RefreshMeter(int xp,int target)
        {
            fill.anchorMax=new Vector2((float)xp/target,1);
            experience.text=BattleGaugeArt.Count(xp,target);
        }

        Vector2 FieldPoint(int cell)
        {
            var court=game.court;
            var viewport=court.viewport.rectTransform;
            var point=court.lens.WorldToViewportPoint(court.groundCells[cell].transform.position);
            Vector2 origin=Rect.NormalizedToPoint(viewport.rect,new Vector2(point.x,point.y));
            return pickupLayer.InverseTransformPoint(viewport.TransformPoint(origin));
        }
        void OnExperience(int cell,int amount)
        {
            incoming++;
            StartCoroutine(Collect(FieldPoint(cell),amount));
        }

        IEnumerator Collect(Vector2 origin,int amount)
        {
            var shard=spareShards.Count>0 ? spareShards.Pop() : Instantiate(pickupTemplate,pickupLayer);
            shard.SetAsLastSibling();
            shard.GetComponentInChildren<Text>(true).text="+"+amount;
            shard.gameObject.SetActive(true);
            var track=(RectTransform)fill.parent;
            for(float time=0;time<.62f;time+=Time.deltaTime)
            {
                Vector2 end=pickupLayer.InverseTransformPoint(track.TransformPoint(track.rect.center));
                float t=Mathf.Clamp01((time-.12f)/.5f);
                shard.anchoredPosition=Vector2.Lerp(origin,end,t*t)+Vector2.up*(22f+36f*Mathf.Sin(t*Mathf.PI))*(1f-t);
                shard.localScale=Vector3.one*Mathf.Lerp(1,.5f,t*t);
                yield return null;
            }
            shard.gameObject.SetActive(false);
            spareShards.Push(shard);
            incoming--;
            deliveredXP+=amount;
            if(!filling)StartCoroutine(FillExperience());
        }

        IEnumerator FillExperience()
        {
            filling=true;
            while(deliveredXP>0)
            {
                int target=BellBattle.RequiredExperience(shownLevel);
                int gain=Mathf.Min(deliveredXP,target-shownXP);
                deliveredXP-=gain;
                int start=shownXP;
                for(float time=0;time<.16f;time+=Time.deltaTime)
                {
                    float current=start+gain*Mathf.SmoothStep(0,1,time/.16f);
                    fill.anchorMax=new Vector2(current/target,1);
                    yield return null;
                }
                shownXP+=gain;
                RefreshMeter(shownXP,target);
                if(shownXP==target)
                {
                    yield return new WaitForSeconds(.16f);
                    shownLevel++;
                    MangaImpact.Play((RectTransform)fill.parent,Vector2.zero,98,4,9,.46f,echo:true);
                    shownXP=0;
                    RefreshMeter(0,BellBattle.RequiredExperience(shownLevel));
                }
            }
            filling=false;
        }

        public void ShowCards(int earnedLevel,List<int> offers,int[] previous=null)
        {
            EndDeal();
            game.gemFx.PlayCue(CombatCue.Level);
            GameSfx.Play("Guild/deal",.42f,priority:155);
            firstDraft=battle.FirstDraft;
            draftTitle.text="증강 선택";
            reached.text=(firstDraft?"첫 레벨업":"레벨업")+"  ·  Lv. "+earnedLevel;
            modal.SetActive(true);
            modal.transform.SetAsLastSibling();
            showing=offers;
            acquiredIndex=-1;
            burst.Hide();
            example.Off();
            receipt.gameObject.SetActive(false);
            backdrop.color=BackdropColor;
            mastheadInk.alpha=1;
            selectionHint.gameObject.SetActive(true);
            if(previous==null)expandedRules=false;
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                card.button.ResetPresses();
                card.button.gameObject.SetActive(i<offers.Count);
                if(i>=offers.Count)continue;
                int id=offers[i];
                card.frame.rectTransform.localRotation=Quaternion.identity;
                card.frame.rectTransform.localScale=Vector3.one;
                card.relic.rectTransform.localRotation=Quaternion.identity;
                card.relic.sprite=IconFor(id);
                card.title.text=BellCodex.Names[id];
                card.rule.text=DraftCondition(id);
                if(battle.CountsAcrossRooms(id))
                    card.rule.text="원정 누적 3턴마다"+(BellCodex.Augments[id].Once?" · 매치 1회":"");
                card.limit.text=DraftEffect(id);
                card.school.text=firstDraft?"":SelectionDetails(id);
                if(earnedLevel==2 && battle.AugmentProgress>0 && AugmentUnlocks.RequiredChapter(id)==battle.AugmentProgress)
                {
                    string chapter=battle.AugmentProgress+"장 해금";
                    card.school.text=card.school.text.Length==0?chapter:chapter+"  ·  "+card.school.text;
                }
                originalEffects[i]=Emphasize(card.limit.text);
                shortEffects[i]=Emphasize(BriefEffect(id,card.limit.text));
                string tag=firstDraft?"":battle.BuildNote(id);
                card.comic.RewardTint(tag.Length>0);
                if(tag.Length>0)card.school.text=card.school.text.Length==0?tag:card.school.text+"\n"+tag;

                card.opacity.alpha=1;
                card.opacity.blocksRaycasts=true;
                card.button.interactable=true;
            }
            accepting=true;
            selectionHint.text="";
            ArrangeOffers();
            if(previous==null)GuildMotion.Enter(masthead,Vector2.up*18,.92f,0,.23f,true);
            for(int i=0;i<offers.Count;i++){
                if(previous!=null && previous[i]==offers[i])continue;
                GuildMotion.Enter(cards[i].frame.rectTransform,Vector2.right*25,.962f,.045f+i*.048f,.23f,true);
                GuildMotion.Enter(cards[i].relic.rectTransform,Vector2.zero,.69f,.105f+i*.048f,.27f);
            }
            if(draftTools)GuildMotion.Row(draftTools,3,.065f);
        }

        // Fast picks and rerolls must give the acquisition animator the authored resting pose.
        void EndDeal()
        {
            GuildMotion.Stop(masthead);
            foreach(var card in cards){
                GuildMotion.Stop(card.frame.rectTransform);
                GuildMotion.Stop(card.relic.rectTransform);
                GuildMotion.Stop(card.limit.rectTransform);
            }
        }

        void ArrangeOffers()
        {
            var offers=showing;
            detailsCaption.text=expandedRules?"접기  ▲":"상세  ▼";
            float stackHeight=(offers.Count-1)*Gutter;
            for(int i=0;i<offers.Count;i++){
                var card=cards[i];
                card.limit.text=expandedRules?originalEffects[i]:shortEffects[i];
                card.school.gameObject.SetActive(expandedRules && card.school.text.Length>0);
                stackHeight+=RestHeight(card);
            }
            bool tools=!game.RankedRun && battle.CanReplace(offers);
            sheet.sizeDelta=new Vector2(688,stackHeight+ExtraHeight+(tools?318:172));
            FitSheet();
            float halfStack=(stackHeight+ExtraHeight)*.5f;
            Place(masthead,0,halfStack+32,635,105);
            Place(selectionHint.rectTransform,0,-halfStack-29,630,36);
            float y=stackHeight*.5f-25;
            for(int i=0;i<offers.Count;i++)
            {
                var card=cards[i];
                float height=RestHeight(card);
                LayoutCard(card,y-height*.5f,0,tools && ShowDraftLocks);
                y-=height+Gutter;
            }
            DraftActions(tools,-halfStack-98);
        }

        static string Emphasize(string effect)
        {
            // All descriptions here are local, plain-text combat rules. Keep units with their values.
            if(string.IsNullOrEmpty(effect) || effect.IndexOf('<')>=0)return effect;
            var result=new System.Text.StringBuilder(effect.Length+48);
            for(int i=0;i<effect.Length;){
                if(!char.IsDigit(effect[i])){result.Append(effect[i++]);continue;}
                result.Append("<b><color=#8A3046>");
                while(i<effect.Length && (char.IsDigit(effect[i]) || effect[i]=='.'))result.Append(effect[i++]);
                if(i<effect.Length && "%발턴개회칸".Contains(effect[i]))result.Append(effect[i++]);
                result.Append("</color></b>");
            }
            return result.ToString();
        }

        static float RestHeight(Card card) => CardHeight+(card.school.gameObject.activeSelf?NoteHeight:0);

        static void LayoutCard(Card card,float centerY,float expansion,bool reserveLock=false)
        {
            float height=RestHeight(card)+ExtraHeight*expansion;
            Place(card.frame.rectTransform,0,centerY,635+36*expansion,height);
            card.comic.SetSelection(expansion);
            float iconSize=135+35*expansion;
            Place(card.relic.rectTransform,-209-5*expansion,1,iconSize,iconSize);
            float x=99+6*expansion, width=400+14*expansion, top=height*.5f-12;
            float inset=reserveLock?88:68;
            Place(card.title.rectTransform,x-inset*.5f,top-26,width-inset,52);
            Place(card.rule.rectTransform,x-inset*.5f,top-69,width-inset,33);
            Place(card.limit.rectTransform,x,top-120,width,69);
            if(card.school.gameObject.activeSelf)
                Place(card.school.rectTransform,x,top-177,width,45);
        }

        internal static void CardCopy(int id,out string effect,out string restriction){
            var a=BellCodex.Augments[id];effect=a.Effect;restriction=a.Condition;
        }

        string SelectionDetails(int id)
        {
            int evolution=BellCodex.EvolutionFor(id);
            if(evolution<0)return "";
            if(id==evolution)return "재료 2/2  ·  "+BellCodex.IngredientNames(id)+" 효과 유지";
            int partner=BellCodex.PartnerOf(id);
            string name=BellCodex.Names[evolution];
            if(battle.Banned.Contains(partner))return BellCodex.Names[partner]+" 제외 · 이번 원정 진화 불가";
            return battle.cards.Contains(partner)
                ? name+" 2/2  ·  진화 후보 개방"
                : name+" 1/2  ·  필요  "+BellCodex.Names[partner];
        }

        internal void CancelDraftPresses()
        {
            if(!accepting)return;
            foreach(var card in cards)card.button.ResetPresses();
        }

        public bool SelectCard(int index)
        {
            if(!accepting || showing==null || index<0 || index>=showing.Count)return false;
            accepting=false;
            EndDeal();
            acquiredIndex=index;
            transitionAge=0;
            var choice=showing[index];
            example.Choice(battle,choice,cards[index].relic.sprite);
            attackBeforePick=choice==BellCodex.Sharpen?battle.AttackPower:-1;
            selectionHint.gameObject.SetActive(false);
            ClearTools();
            for(int i=0;i<showing.Count;i++)
            {
                cards[i].button.interactable=false;
                cards[i].button.ResetPresses();
                cards[i].opacity.blocksRaycasts=false;
            }
            var picked=cards[index].frame.rectTransform;
            picked.SetAsLastSibling();
            pickedOrigin=picked.anchoredPosition;
            burst.rectTransform.SetParent(picked,false);
            burst.rectTransform.SetAsLastSibling();
            receipt.SetParent(picked,false);
            receipt.SetAsLastSibling();
            example.panel.SetAsLastSibling();
            if(BellCodex.Augments[choice].Trigger==AugmentTrigger.Passive)
                ExpeditionSkillSounds.AcquireStat(choice);
            else game.gemFx.PlayCue(CombatCue.Discover);
            PlayAcquisitionFrame(0);
            return true;
        }

        static float Ease(float from,float to,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));

        void PlayAcquisitionFrame(float t)
        {
            if(!GuildSettings.Motion && t<1)t=.72f;
            var picked=cards[acquiredIndex];
            float others=1-Ease(.025f,.36f,t);
            for(int i=0;i<showing.Count;i++)
                if(i!=acquiredIndex)cards[i].opacity.alpha=others;
            mastheadInk.alpha=others;

            // Compress at contact, overshoot, then let the paper settle at reading size.
            float punch=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.055f,.36f,t));
            float expansion=Ease(.045f,.25f,t)+.24f*punch;
            float travel=Ease(.10f,.49f,t);
            float exit=Ease(.84f,1f,t);
            float center=Mathf.Lerp(pickedOrigin.y,72f,travel)+22f*exit;
            LayoutCard(picked,center,expansion);
            float press=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.09f));
            var face=picked.frame.rectTransform;
            face.localScale=Vector3.one*(1-.032f*press+.019f*punch);
            face.localRotation=Quaternion.Euler(0,0,-2.4f*punch);
            picked.relic.rectTransform.localRotation=Quaternion.Euler(0,0,6f*punch);
            picked.opacity.alpha=1-exit;
            if(GuildSettings.Motion)burst.Show(t);else burst.Hide();
            Place(example.panel,0,center-face.rect.height*.5f-89-10f*(1-travel),624,158);
            example.Pose(Mathf.InverseLerp(.29f,.90f,t));
            example.panel.GetComponent<CanvasGroup>().alpha*=1-exit;

            // The ticket follows the chosen strip and stamps down after the first burst.
            if(t>=.34f)
            {
                if(!receipt.gameObject.activeSelf)receipt.gameObject.SetActive(true);
                float stamp=Ease(.34f,.46f,t);
                Place(receipt,-159,face.rect.height*.5f+25+12*(1-stamp),144,59);
                receipt.localScale=Vector3.one*(stamp+.18f*Mathf.Sin(Mathf.PI*stamp));
                receipt.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(10,4,stamp));
            }
            var shade=(Color)BackdropColor;
            shade.a=Mathf.Lerp(shade.a,.81f,travel)*(1-exit);
            backdrop.color=shade;
        }

        internal string AttackGainText(int attack)
        {
            string text=attackBeforePick>=0?$"공격력  {attackBeforePick} → {attack}":"공격력  "+attack;
            attackBeforePick=-1;
            return text;
        }

        public void HideCards(){accepting=false;showing=null;modal.SetActive(false);}

        void FitSheet()
        {
            var bounds=((RectTransform)modal.transform).rect;
            float scale=Mathf.Min(1f,(bounds.width-32)/sheet.rect.width,(bounds.height-36)/sheet.rect.height);
            sheet.localScale=Vector3.one*Mathf.Max(.01f,scale);
        }

        void LateUpdate()
        {
            if(!modal.activeSelf)return;
            FitSheet();
            if(showing==null || acquiredIndex<0 || game.hud.IsPaused || transitionAge>=AcquisitionDuration)return;
            transitionAge=Mathf.Min(AcquisitionDuration,transitionAge+Time.unscaledDeltaTime);
            PlayAcquisitionFrame(transitionAge/AcquisitionDuration);
        }
    }
}
