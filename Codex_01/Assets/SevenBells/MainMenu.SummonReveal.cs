using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Print=SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static float Beat(float time,float start,float length)=>SummonStageArt.Ease(time,start,start+length);

        void BeginSummonReveal(List<Loot> rewards)
        {
            var dim=Block(root,"SummonReveal",0,0,720,1280,Color.clear);
            overlay=dim.rectTransform;
            UiKit.Fill(overlay);
            dim.raycastTarget=true;
            // Preserve the tray's exact viewport at launch. The canvas is fitted to the safe area.
            var min=(Vector2)root.InverseTransformPoint(dispatchWindow.TransformPoint(dispatchWindow.rect.min))-root.rect.min;
            var max=(Vector2)root.InverseTransformPoint(dispatchWindow.TransformPoint(dispatchWindow.rect.max))-root.rect.max;
            dispatchWindow.SetParent(overlay,false);
            UiKit.Place(dispatchWindow,Vector2.zero,Vector2.one,min,max);
            menuContent.interactable=false;
            menuContent.blocksRaycasts=false;
            StartCoroutine(RevealSequence(rewards,min,max));
        }

        Text SummonLabel(Transform parent,string id,string value,float x,float y,float width,int size,Color ink)
        {
            var text=UiKit.Label(id,parent,font,size,ink,TextAnchor.MiddleCenter);
            Anchor(text.rectTransform,Middle,new Vector2(x,y),new Vector2(width,1.6f*size));
            text.resizeTextForBestFit=true;
            text.resizeTextMaxSize=size;
            text.resizeTextMinSize=Mathf.Max(14,size-5);
            text.verticalOverflow=VerticalWrapMode.Truncate;
            text.alignByGeometry=true;
            GuildIcons.Set(text,value);
            return text;
        }

        static void RewardShadow(Graphic art,float distance)
        {
            var shadow=art.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(23,17,40,99);
            shadow.effectDistance=new Vector2(0,-distance);
        }

        RectTransform PrizeHero(RectTransform parent,Loot item,out SummonStageArt crest)
        {
            var hero=UiKit.Rect("Spotlight",parent);
            Anchor(hero,Middle,Vector2.up*60,Vector2.one*260);
            crest=SummonStageArt.Mount(hero,item.tier,false);
            if(!crest)
            {
                var light=UiKit.Rect("Aura",hero).gameObject.AddComponent<SummonItemLight>();
                light.color=new Color32(242,247,255,151);
                light.raycastTarget=false;
                Anchor(light.rectTransform,Middle,Vector2.zero,Vector2.one*383);
            }
            var art=Exhibit(hero,"SpotlightIcon",item.icon,0,0,256);
            RewardShadow(art,6);
            return hero;
        }

        RectTransform GalleryHeader(Transform parent,float y,int count)
        {
            var head=UiKit.Rect("Headline",parent);
            Anchor(head,Middle,Vector2.up*y,new Vector2(626,121));
            float limit=count==1?157:199;
            for(int i=-1;i<=1;i+=2)
            {
                float w=279-limit;
                Block(head,"Rule",i*(limit+w*.5f),-19,w,2,GuildPostcard.Warm);
                var stud=Block(head,"Inlay",i*(limit+1),-19,12,12,GuildPostcard.Warm);
                stud.transform.localRotation=Quaternion.Euler(0,0,45);
            }
            var crest=GuildNavigationEmblem.Make(head,summonPool==0?Page.Gear:summonPool==1?Page.Accessories:Page.Pets);
            Anchor(crest.rectTransform,Middle,Vector2.up*39,Vector2.one*69);
            var title=SummonLabel(head,"ResultTitle",PoolNames[summonPool]+(count==1?" 획득":"  "+count+"회 소환"),0,-23,limit*2-8,43,Color.white);
            RewardShadow(title,3);
            return head;
        }

        void Inscription(RectTransform card,Loot item)
        {
            var nameplate=GuildPostcardGraphic.Make("Inscription",card,Print.Paper);
            Anchor(nameplate.rectTransform,Middle,new Vector2(0,-177),new Vector2(474,142));
            RewardShadow(nameplate,5);
            string detail=EquipmentCodex.TierNames[item.tier];
            bool hasDetail=!string.IsNullOrEmpty(item.detail);
            if(hasDetail)detail+="   ·   "+item.detail;
            var badge=Block(card,"Rarity",0,-117,hasDetail?275:130,48,
                Color.Lerp(GuildPostcard.Night,EquipmentCodex.TierColors[item.tier],.31f),16);
            SummonLabel(badge.transform,"Grade",detail,0,1,badge.rectTransform.sizeDelta.x-24,23,Color.white);
            SummonLabel(card,"Name",item.name,0,-184,430,36,GuildPostcard.Night);
            for(int j=0;j<=item.tier;j++)
            {
                var tick=Block(card,"Tier",(j-item.tier*.5f)*23,-221,11,11,EquipmentCodex.TierColors[item.tier]);
                tick.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
        }

        static Vector2 PrizePosition(int i,int count)
        {
            int row=i/4;
            int columns=Mathf.Min(4,count-row*4);
            return new Vector2((i%4-(columns-1)*.5f)*165,213-row*215);
        }

        Image PrizeCard(RectTransform panel,Loot item)
        {
            Color tier=item.tier==EquipmentCodex.MaxTier?new Color32(111,122,243,255):EquipmentCodex.TierColors[item.tier];
            var edge=Block(panel,"Edge",0,0,154,201,Color.Lerp(tier,Color.white,.44f),14);
            RewardShadow(edge,5);
            var enamel=Block(panel,"Enamel",0,0,148,195,Color.Lerp(GuildPostcard.Night,tier,.22f),12);
            var face=Block(enamel.transform,"Face",0,19,140,149,Color.Lerp(tier,Color.white,.63f),10);
            var shine=UiKit.Rect("Glow",face.transform).gameObject.AddComponent<SummonItemLight>();
            Anchor(shine.rectTransform,Middle,Vector2.zero,Vector2.one*140);
            shine.color=Color.white;shine.raycastTarget=false;
            var grade=Block(panel,"Grade",0,83,74,30,Color.Lerp(GuildPostcard.Night,tier,.34f),9);
            SummonLabel(grade.transform,"Rank",EquipmentCodex.TierNames[item.tier],0,1,67,18,Color.white);
            float y=string.IsNullOrEmpty(item.detail)?8:18;
            var icon=Exhibit(panel,"RewardIcon",item.icon,0,y,105);
            RewardShadow(icon,2);
            if(!string.IsNullOrEmpty(item.detail))
                SummonLabel(panel,"Detail",item.detail,0,-40,132,18,item.detail=="신규"?GuildPostcard.Wine:GuildPostcard.Night);
            var name=SummonLabel(panel,"Name",item.name,0,-76,139,20,Color.white);
            if(name.preferredWidth>145)
            {
                // Keep Korean compound names legible by breaking at a word boundary.
                int split=item.name.LastIndexOf(' ');
                if(split>0)
                {
                    name.text=item.name.Substring(0,split)+"\n"+item.name.Substring(split+1);
                    name.fontSize=name.resizeTextMaxSize=17;
                    name.lineSpacing=.88f;
                    name.rectTransform.sizeDelta=new Vector2(138,41);
                    name.rectTransform.anchoredPosition=Vector2.down*75;
                }
            }
            if(item.tier>=EquipmentCodex.RareTier)
            {
                var spark=GuildPostcardGraphic.Make("Spark",panel,Print.Spark,Color.Lerp(tier,Color.white,.8f));
                Anchor(spark.rectTransform,Middle,new Vector2(61,78),Vector2.one*30);
                RewardShadow(spark,2);
            }
            return icon;
        }

        IEnumerator RevealSequence(List<Loot> rewards,Vector2 min,Vector2 max)
        {
            int best=0;
            for(int i=1;i<rewards.Count;i++)if(rewards[i].tier>rewards[best].tier)best=i;
            var prize=rewards[best];
            bool single=rewards.Count==1;
            bool skip=!GuildSettings.Motion;
            float originalAlpha=menuContent.alpha;
            var shade=UiKit.Rect("ResultShade",summonFilm.transform).gameObject.AddComponent<SummonResultShade>();
            shade.transform.SetSiblingIndex(summonFilm.transform.childCount-2);
            UiKit.Fill(shade.rectTransform);
            shade.raycastTarget=false;
            shade.canvasRenderer.SetAlpha(0);
            bool forge=summonPool==0;
            var hero=PrizeHero(overlay,prize,out var crest);
            hero.gameObject.SetActive(false);
            var skipFace=Block(overlay,"SkipReveal",0,0,172,64,new Color32(19,32,45,220),16);
            Anchor(skipFace.rectTransform,Vector2.one,new Vector2(-115,-59),new Vector2(172,64));
            SummonLabel(skipFace.transform,"Skip","건너뛰기",0,0,146,24,PaperInk);
            var skipButton=Click(skipFace,()=>skip=true);
            if(!skip && EventSystem.current)EventSystem.current.SetSelectedGameObject(skipButton.gameObject);

            float reveal=SummonStageArt.RevealTime(summonPool,prize.tier);
            if(!skip)GuildMusic.Duck(reveal+.62f);
            float travel=reveal+(single?.72f:.93f);
            if(prize.tier>=EquipmentCodex.RareTier)
                travel+=.105f*(prize.tier-EquipmentCodex.RareTier+1);
            for(float age=0;!skip && age<travel;age+=Time.unscaledDeltaTime)
            {
                float open=Beat(age,0,.40f);
                dispatchWindow.offsetMin=min*(1-open);
                dispatchWindow.offsetMax=max*(1-open);
                menuContent.alpha=originalAlpha*(1-Beat(age,0,.18f));
                summonFilm.Advance(age,prize.tier);
                float dim=forge?SummonCast.StrikeTime+.08f:1.25f;
                shade.canvasRenderer.SetAlpha(.16f*Beat(age,.1f,.84f)+.84f*Beat(age,dim,forge?.73f:.93f));
                if(age>=reveal)
                {
                    if(!hero.gameObject.activeSelf)hero.gameObject.SetActive(true);
                    float u=Mathf.Clamp01((age-reveal)/.61f);
                    float launch=1-Mathf.Pow(1-u,3);
                    if(crest)crest.Open(u);
                    var point=summonFilm.Origin;
                    hero.anchoredPosition=point+Vector2.up*(Mathf.Sin(u*Mathf.PI)*(forge?19:39));
                    hero.localScale=Vector3.one*(launch+.18f*Mathf.Sin(Mathf.PI*u));
                    hero.localRotation=Quaternion.Euler(0,0,-23*(1-launch));
                }
                yield return null;
            }
            skipFace.gameObject.SetActive(false);
            if(skip)GuildMusic.Duck(0);
            if(crest)crest.Open(1);
            menuContent.alpha=0;
            UiKit.Fill(dispatchWindow);
            summonFilm.ToGallery(skip);
            shade.canvasRenderer.SetAlpha(1);

            var front=UiKit.Rect("ResultForeground",overlay);
            UiKit.Fill(front);
            var ink=front.gameObject.AddComponent<CanvasGroup>();
            ink.interactable=false;
            var page=UiKit.Rect("RewardGallery",front);
            Anchor(page,Middle,Vector2.zero,new Vector2(688,1050));
            var header=GalleryHeader(page,single?322:413,rewards.Count);
            var confirm=Block(front,"ConfirmButton",0,single?-348:-414,368,88,Color.clear);
            var button=Click(confirm,()=>{
                if(ink.interactable)StartCoroutine(DismissSummonResults(ink,originalAlpha,shade,min,max));
            },tap:false);
            button.targetGraphic=GuildTheme.Inlay(confirm.transform,Print.Primary);
            SummonLabel(confirm.transform,"Confirm","확인",0,2,318,32,GuildTheme.BrassInk);
            var buttons=confirm.gameObject.AddComponent<CanvasGroup>();
            var cards=new CanvasGroup[rewards.Count];
            var inlays=single?null:new SummonStageArt[rewards.Count];
            var target=Vector2.zero;
            Image featured=null;
            for(int i=0;i<rewards.Count;i++)
            {
                var item=UiKit.Rect("LootItem"+i,page);
                Anchor(item,Middle,Vector2.zero,single?new Vector2(480,550):new Vector2(154,201));
                cards[i]=item.gameObject.AddComponent<CanvasGroup>();
                if(single)
                {
                    hero.SetParent(item,false);
                    hero.anchoredPosition=Vector2.up*60;
                    hero.localScale=Vector3.one;
                    hero.localRotation=Quaternion.identity;
                    hero.Find("SpotlightIcon").name="RewardIcon";
                    hero.gameObject.SetActive(true);
                    var inscription=UiKit.Rect("Receipt",item);
                    UiKit.Fill(inscription);
                    Inscription(inscription,prize);
                    if(!skip)GuildMotion.Enter(inscription,Vector2.down*34,.975f,0,.26f,true);
                }
                else
                {
                    var icon=PrizeCard(item,rewards[i]);
                    inlays[i]=SummonStageArt.Mount(item,rewards[i].tier,true);
                    if(best!=i || skip)continue;
                    featured=icon;
                    icon.enabled=false;
                    target=PrizePosition(i,rewards.Count)+icon.rectTransform.anchoredPosition;
                }
            }
            if(!single)
            {
                if(skip)hero.gameObject.SetActive(false);
                else hero.SetAsLastSibling();
            }
            GameSfx.Play(single?"Interface/receipt_single":"Interface/receipt_bundle",.63f,priority:140);
            if(!skip)GuildMotion.Enter(header,Vector2.up*22,.96f,.04f,.29f,true);
            float duration=skip?0:single?.27f:.70f;
            for(float age=0;;age+=Time.unscaledDeltaTime)
            {
                float elapsed=skip?1:age;
                buttons.alpha=Beat(elapsed,duration*.42f,.15f);
                for(int i=0;!single && i<cards.Length;i++)
                {
                    var card=(RectTransform)cards[i].transform;
                    float u=Mathf.Clamp01((elapsed-(i==best?0:.028f*i))/.368f);
                    float p=1-Mathf.Pow(1-u,3);
                    cards[i].alpha=Beat(u,0,.42f);
                    if(inlays[i])inlays[i].Open((elapsed-.26f-.018f*i)/.25f);
                    var end=PrizePosition(i,cards.Length);
                    card.anchoredPosition=Vector2.Lerp(Vector2.up*60,end,p)+Vector2.up*(Mathf.Sin(u*Mathf.PI)*31);
                    card.localScale=Vector3.one*(.43f+.57f*p+.067f*Mathf.Sin(u*Mathf.PI));
                    card.localRotation=Quaternion.Euler(0,0,-end.x*.075f*(1-p));
                }
                if(featured)
                {
                    float u=Beat(elapsed,0,.39f);
                    if(crest)crest.canvasRenderer.SetAlpha(1-Beat(u,.07f,.58f));
                    hero.anchoredPosition=Vector2.Lerp(Vector2.up*60,target,u)+Vector2.up*(Mathf.Sin(u*Mathf.PI)*77);
                    hero.localRotation=Quaternion.identity;
                    hero.localScale=Vector3.one*Mathf.Lerp(1,105f/256,u);
                    if(u>=1)
                    {
                        featured.enabled=true;
                        hero.gameObject.SetActive(false);
                        featured=null;
                    }
                }
                if(age>=duration)break;
                yield return null;
            }
            ink.interactable=true;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(button.gameObject);
            GuildGlint.Polish(button.targetGraphic.rectTransform,.19f);

            // Only the visible result ornaments keep moving. Stop on dismissal,
            // skip or reduced motion without an Update on every workshop layer.
            if(skip || !crest)yield break;
            float start=Time.unscaledTime,next=start;
            while(ink && ink.interactable && GuildSettings.Motion)
            {
                if(Time.unscaledTime>=next)
                {
                    float seconds=Time.unscaledTime-start;
                    if(single)crest.Open(1,seconds);
                    else for(int i=0;i<inlays.Length;i++)
                        if(inlays[i])inlays[i].Open(1,seconds+i*.13f);
                    next=Time.unscaledTime+1f/30;
                }
                yield return null;
            }
        }

        IEnumerator DismissSummonResults(CanvasGroup ink,float hudAlpha,SummonResultShade shade,Vector2 min,Vector2 max)
        {
            ink.interactable=false;
            GameSfx.Play("Interface/close",.53f,priority:169);
            var view=dispatchWindow;
            var film=summonFilm;
            var stage=view.gameObject.AddComponent<CanvasGroup>();
            // Refresh installs a new live desk behind this view. Match the crop and the
            // viewport before fading between paintings so the scenery never doubles.
            Refresh();
            if(GuildSettings.Motion)
                for(float t=0;t<.45f;t+=Time.unscaledDeltaTime)
                {
                    ink.alpha=1-Beat(t,0,.14f);
                    float pullback=Beat(t,.045f,.285f);
                    view.offsetMin=min*pullback;
                    view.offsetMax=max*pullback;
                    film.Settle(pullback);
                    shade.canvasRenderer.SetAlpha(1-pullback);
                    menuContent.alpha=hudAlpha*Beat(t,.06f,.22f);
                    stage.alpha=1-Beat(t,.33f,.12f);
                    yield return null;
                }
            menuContent.alpha=hudAlpha;
            ClosePlazaDialog();
        }
    }
}
