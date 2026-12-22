using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static JourneyFeature? PageGate(Page page)=>page switch {
            Page.Gear=>JourneyFeature.Gear,Page.Accessories=>JourneyFeature.Accessories,
            Page.Summon=>JourneyFeature.Summon,Page.Pets=>JourneyFeature.Pets,_=>null
        };

        // Only the empty room lives in the guild pack. Never bind a working film or its controls here.
        void ClosedWorkshop(RectTransform parent,JourneyFeature feature)
        {
            int room=feature switch { JourneyFeature.Accessories=>1,JourneyFeature.Pets=>2,_=>0 };
            var view=UiKit.Rect("ClosedWorkshop",parent);
            UiKit.Fill(view);
            view.gameObject.AddComponent<RectMask2D>();
            var art=UiKit.Rect("AfterHours",view).gameObject.AddComponent<RawImage>();
            art.raycastTarget=false;
            art.texture=SummonFilm.Interior(room);
            art.color=new Color32(137,161,202,255);
            var fit=art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio=1114f/1412;
            // On tall phones crop more of the shelving so the mouth of the furnace stays in view.
            float overflow=view.rect.height*fit.aspectRatio-view.rect.width;
            if(overflow>0)art.rectTransform.pivot=new Vector2(Mathf.Clamp(1-60/overflow,.5f,.92f),.5f);
            // The fire and molten metal are painted into the room. Anchor the doors to the original art.
            if(room!=2){
                var hearth=room==0?new Rect(694,387,324,297):new Rect(776,455,218,204);
                var doors=GuildPostcardGraphic.Make("ColdHearth",art.transform,GuildPostcardGraphic.Print.FurnaceDoors);
                UiKit.Place(doors.rectTransform,new Vector2(hearth.xMin/1114,1-hearth.yMax/1412),
                    new Vector2(hearth.xMax/1114,1-hearth.yMin/1412),Vector2.zero,Vector2.zero);
            }
            var dusk=UiKit.Panel("Dusk",view,new Color32(12,23,49,76),0);
            UiKit.Fill(dusk.rectTransform);
            var sign=GuildPostcardGraphic.Make("RestSign",view,GuildPostcardGraphic.Print.RestSign).rectTransform;
            Anchor(sign,new Vector2(.5f,.37f),Vector2.zero,new Vector2(720,360));
            var title=HallLabel("ClosedTitle",sign,SummonPlaces[room]+" 휴업 중",41,GuildTheme.White,TextAnchor.MiddleCenter);
            Anchor(title.rectTransform,Middle,Vector2.up*5,new Vector2(476,62));
            var step=JourneyGuide.At(feature);
            string service=tab==Page.Summon?PoolNames[room]+" 소환":step.Name;
            string goal=$"<color=#FFD77A>{step.Chapter}장 {step.Room}라운드</color> 돌파 후 {service} 개방";
            var label=HallLabel("UnlockCondition",sign,goal,26,new Color32(255,243,211,255),TextAnchor.MiddleCenter);
            Anchor(label.rectTransform,Middle,Vector2.down*49,new Vector2(486,44));
            FitLine(label,486,44,22);
            var guide=UiKit.Panel("OpenUnlockGuide",view,Color.clear,0);
            Anchor(guide.rectTransform,new Vector2(.5f,.37f),Vector2.down*152,new Vector2(342,84));
            GuildTheme.Inlay(guide.transform,GuildPostcardGraphic.Print.Primary);
            var caption=HallLabel("Caption",guide.transform,"개방 방법 보기",27,GuildTheme.BrassInk,TextAnchor.MiddleCenter);
            UiKit.Fill(caption.rectTransform);caption.alignByGeometry=true;
            Click(guide,()=>ShowJourney(feature));
            GuildMotion.Enter(sign,Vector2.up*12,1,PageDelay,.25f,true);
        }

        void ShowGateBadge(Page page,Transform icon)
        {
            if(PageGate(page) is not JourneyFeature f || profile.HasAccess(f))return;
            icon.gameObject.AddComponent<CanvasGroup>().alpha=.65f;
            LockBadge(icon.parent,Bottom,new Vector2(20,EmblemHeight-13),1);
        }

        static void LockBadge(Transform parent,Vector2 pivot,Vector2 position,float scale)
        {
            var mark=UiKit.Panel("Locked",parent,new Color32(68,49,39,255),13);
            Anchor(mark.rectTransform,pivot,position,Vector2.one*27);
            mark.rectTransform.localScale=Vector3.one*scale;
            mark.raycastTarget=false;
            var brass=GuildTheme.Amber;
            var loop=UiKit.Panel("Loop",mark.transform,brass,6);
            Anchor(loop.rectTransform,Middle,Vector2.up*4,new Vector2(12,13));
            var hole=UiKit.Panel("Cut",loop.transform,mark.color,3);
            UiKit.Fill(hole.rectTransform,3);
            var clasp=UiKit.Panel("Clasp",mark.transform,brass,2);
            Anchor(clasp.rectTransform,Middle,Vector2.down*4,new Vector2(17,11));
            var key=UiKit.Panel("Keyhole",clasp.transform,mark.color,2);
            Anchor(key.rectTransform,Middle,Vector2.zero,new Vector2(3,5));
            loop.raycastTarget=hole.raycastTarget=clasp.raycastTarget=key.raycastTarget=false;
        }

        Text journeyCaption;
        const float GuideCenter=182, GuideHeight=60;
        internal const float GuideDepth=FooterReserve+GuideCenter+GuideHeight*.5f;
        void BuildJourneyGuide()
        {
            var hit=UiKit.Panel("JourneyGuideButton",pages,Color.clear,0);
            Anchor(hit.rectTransform,Bottom,Vector2.up*GuideCenter,new Vector2(444,GuideHeight));
            UiKit.Fill(GuildPostcardGraphic.Make("Paper",hit.transform,GuildPostcardGraphic.Print.RouteCard).rectTransform);
            journeyCaption=LandscapeLabel(hit.transform,"Milestone","",0,0,409,23,GuildPostcardGraphic.Tide,TextAnchor.MiddleCenter,false);
            UpdateJourneyCaption();
            Click(hit,()=>ShowJourney((profile.NextLesson(true)??profile.NextLesson(false)??JourneyGuide.Route[0]).Feature));
        }
        void UpdateJourneyCaption()
        {
            if(!journeyCaption)return;
            var pending=profile.NextLesson(true);
            var next=pending??profile.NextLesson(false);
            journeyCaption.text=next.HasValue?(pending.HasValue?"개방  ":("다음  "+GuildPostcard.Goal(JourneyGuide.RoundLabel(next.Value.Feature))+"   "))+next.Value.Name+"   ›":"원정 길잡이   ›";
        }

        // Compact shortcuts use a temporary notice. Dungeon cards open the full guide.
        static readonly Color32 GateShade=new(13,28,40,199);
        CanvasGroup lockNotice,restingCaption;

        // Fade the text separately, keeping the illustration shaded throughout the transition.
        static RectTransform LockedCaption(RectTransform parent,int radius,int inset=0)
        {
            var veil=UiKit.Panel("EntryBlocked",parent,GateShade,radius);
            UiKit.Fill(veil.rectTransform,inset);
            var caption=UiKit.Rect("LockCaption",veil.transform);
            UiKit.Fill(caption);
            return caption;
        }

        void CoverLocked(RectTransform card,JourneyFeature feature,string title=null)
        {
            var caption=LockedCaption((RectTransform)card.Find("Banner"),2);
            var name=HallLabel("DestinationName",caption,title??JourneyGuide.Title(feature),34,Cream);
            UiKit.Place(name.rectTransform,Vector2.zero,Vector2.one,Vector2.right*23,Vector2.left*298);
            name.resizeTextForBestFit=true;name.resizeTextMinSize=23;name.resizeTextMaxSize=34;
            LockBadge(caption,new Vector2(1,.5f),new Vector2(-264,0),1.3f);
            var stop=HallLabel("Unavailable",caption,JourneyGuide.Condition(feature),23,GuildTheme.Amber,TextAnchor.MiddleRight);
            Anchor(stop.rectTransform,new Vector2(1,.5f),new Vector2(-130,0),new Vector2(216,52));
            FitLine(stop,216,52,19);
            var dim=UiKit.Panel("Dim",card.Find("CardFoot"),new Color32(19,32,46,83),2);
            UiKit.Fill(dim.rectTransform);
        }

        static void MarkBlocked(Button action)
        {
            var veil=UiKit.Panel("EntryBlocked",action.transform,new Color32(20,39,52,248),16);
            UiKit.Fill(veil.rectTransform,1);
            veil.raycastTarget=false;
            var text=action.GetComponentInChildren<Text>();
            text.transform.SetAsLastSibling();
            text.color=GuildTheme.Amber;
            if(text.TryGetComponent<Shadow>(out var shadow))shadow.enabled=false;
            LockBadge(veil.transform,new Vector2(0,.5f),new Vector2(41,0),1.2f);
            UiKit.Place(text.rectTransform,Vector2.zero,Vector2.one,new Vector2(58,3),new Vector2(-16,-2));
        }

        void ClearLockNotice()
        {
            if(restingCaption)restingCaption.alpha=1;
            restingCaption=null;
            if(!lockNotice)return;
            lockNotice.gameObject.SetActive(false);
            Destroy(lockNotice.gameObject);
            lockNotice=null;
        }

        void ShowLocked(JourneyFeature feature,RectTransform caption=null)
        {
            if(leaving || profile.HasAccess(feature))return;
            ClearLockNotice();
            PlayJournal.Update(d=>d.lockedOpens++);
            var face=UiKit.Panel("LockNotice",caption?caption.parent:root,new Color32(15,32,45,caption?(byte)98:(byte)250),caption?2:22);
            if(caption){
                UiKit.Fill(face.rectTransform);
                if(!caption.TryGetComponent(out restingCaption))restingCaption=caption.gameObject.AddComponent<CanvasGroup>();
            }
            else Anchor(face.rectTransform,Middle,Vector2.down*160,new Vector2(464,88));
            lockNotice=face.gameObject.AddComponent<CanvasGroup>();
            lockNotice.interactable=lockNotice.blocksRaycasts=false;
            var label=HallLabel("UnlockCondition",face.transform,JourneyGuide.Condition(feature),27,GuildTheme.Amber,TextAnchor.MiddleCenter);
            float width=Mathf.Ceil(label.preferredWidth);
            Anchor(label.rectTransform,Middle,Vector2.right*28,new Vector2(width+8,52));
            LockBadge(face.transform,Middle,Vector2.left*(width*.5f+9),1.5f);
            StartCoroutine(FadeLock(lockNotice,feature));
        }

        System.Collections.IEnumerator FadeLock(CanvasGroup notice,JourneyFeature feature)
        {
            const float rise=.14f, hold=1.15f, fall=.28f;
            for(float age=0;age<rise+hold+fall;age+=Time.unscaledDeltaTime){
                if(!notice || notice!=lockNotice)yield break;
                if(leaving || MenuTileWipe.Playing || profile.HasAccess(feature))break;
                float phase=Mathf.Min(age/rise,(rise+hold+fall-age)/fall);
                if(restingCaption)restingCaption.alpha=Mathf.SmoothStep(1,0,phase*2);
                notice.alpha=Mathf.SmoothStep(0,1,restingCaption?phase*2-1:phase);
                yield return null;
            }
            if(notice==lockNotice)ClearLockNotice();
        }

        void JourneyRecord(GuildPostcard card,JourneyGuide.Step step)
        {
            int region=step.Chapter-1;
            if(region>profile.Unlocked){
                BookNote(card,"JourneyBest","이전 장을 먼저 완료하세요.",52);
                return;
            }
            int best=profile.Best(region);
            var row=card.Row("JourneyBestLine",60);
            var record=card.Words("JourneyBest",row,step.Chapter+"장 최고 기록   "+
                GuildPostcard.Progress(best,step.Room),25,GuildPostcard.Muted,TextAnchor.MiddleCenter);
            UiKit.Place(record.rectTransform,Vector2.zero,Vector2.one,Vector2.up*17,Vector2.zero);
            var track=UiKit.Panel("Track",row,new Color32(223,203,168,255),5);
            Anchor(track.rectTransform,Bottom,Vector2.up*8,new Vector2(316,9));
            track.raycastTarget=false;
            if(best<=0)return;
            var fill=UiKit.Panel("Completed",track.transform,GuildPostcard.Jade,5);
            UiKit.Place(fill.rectTransform,Vector2.zero,new Vector2(Mathf.Clamp01((float)best/step.Room),1),Vector2.zero,Vector2.zero);
            fill.raycastTarget=false;
        }

        void ShowJourney(JourneyFeature feature)
        {
            if(leaving)return;
            if(overlay)ClosePlazaDialog();
            var step=JourneyGuide.At(feature);
            bool available=profile.HasAccess(feature);
            var card=OpenMenuPostcard();
            string address=available?"원정 길잡이":JourneyGuide.Condition(feature);
            card.Header(destinations[step.Chapter-1],address,step.Name,GuildPostcard.Edition.Route,false);
            if(!available){
                var header=card.Sheet.Find("ResultBanner");
                var shade=UiKit.Panel("EntryBlocked",header.Find("Mask"),GateShade,2);
                UiKit.Fill(shade.rectTransform);
                shade.raycastTarget=false;
                header.Find("Region").GetComponent<Text>().color=GuildTheme.Amber;
            }
            card.Space(16);
            var lesson=step.Lesson.Replace(". ",".\n");
            if(feature==JourneyFeature.Gear)
                lesson=lesson.Replace(JourneyGuide.GearBonus,"<b>"+GuildPostcard.Accent(JourneyGuide.GearBonus)+"</b>");
            if(feature==JourneyFeature.Summon){
                BookNote(card,"JourneyLesson",lesson,38);
                BookNote(card,"SummonCost",$"{GuildIcons.Keys} {ExpeditionProfile.SummonCost(1)} → 1회 소환   ·   {GuildIcons.Keys} {ExpeditionProfile.SummonCost(ExpeditionProfile.BundleDraws)} → {ExpeditionProfile.BundleDraws}회 소환",42);
            }else BookNote(card,"JourneyLesson",lesson,80);
            if(!available)JourneyRecord(card,step);
            card.Space(6);
            int route=Mathf.Min(profile.Unlocked,step.Chapter-1);
            string depart=route==profile.Region?"원정 시작":(route+1)+"장 원정 시작";
            BookAction(card,"JourneyGo",available?step.Name+" 보기":depart,()=>{
                ClosePlazaDialog();
                if(available){VisitJourney(feature);return;}
                if(profile.Region!=route){
                    profile.SelectRegion(route);
                    if(tab==Page.Expedition)Refresh();
                }
                StartExpedition();
            });
            int index=System.Array.FindIndex(JourneyGuide.Route,s=>s.Feature==feature);
            card.Space(GuildPostcard.ActionGap);
            var row=card.Row("BrowseLessons",70);
            for(int i=0;i<2;i++){
                int to=index+(i==0?-1:1);
                var slot=UiKit.Rect("Link"+i,row);
                GuildPostcard.Column(slot,i,2,GuildPostcard.ActionGap);
                var link=card.Button(slot,"Lesson"+i,i==0?"이전":"다음",false);
                link.interactable=to>=0 && to<JourneyGuide.Route.Length;
                if(!link.interactable)link.GetComponentInChildren<Text>().color=new Color32(94,82,69,255);
                if(link.interactable)link.onClick.AddListener(()=>ShowJourney(JourneyGuide.Route[to].Feature));
            }
            card.Space(GuildPostcard.ActionGap);
            var close=card.Dismiss(card.Row("Dismiss",70));
            close.onClick.AddListener(DismissPlaza);
            card.Finish(close,true);
            if(available){
                if(profile.NeedsLesson(feature))PlayJournal.Update(d=>d.lessons++);
                profile.ReadLesson(feature);
                UpdateJourneyCaption();
            }else PlayJournal.Update(d=>d.lockedOpens++);
        }

        void VisitJourney(JourneyFeature f)
        {
            switch(f){
                case JourneyFeature.Gear:Open(Page.Gear);return;
                case JourneyFeature.Construction:building=TownBook.Plaza;OpenDesk(Desk.Mill);return;
                case JourneyFeature.Summon:Open(Page.Summon);return;
                case JourneyFeature.Accessories:Open(Page.Accessories);return;
                case JourneyFeature.Pets:Open(Page.Pets);return;
                case JourneyFeature.Tower:OpenDesk(Desk.Trails);return;
            }
            for(int mode=1;mode<=DungeonChallenge.Count;mode++){
                if(JourneyGuide.Dungeon(mode)!=f)continue;
                mapSelection=lastDestination=mode;
                selectedStage=profile.DungeonOpen(mode);
                if(tab==Page.Dungeon)Refresh();else Open(Page.Dungeon);
                return;
            }
        }
    }
}
