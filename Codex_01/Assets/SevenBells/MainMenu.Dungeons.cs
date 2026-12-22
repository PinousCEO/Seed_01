using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly Color32 MapInk = GuildTheme.Ink, MapRule = new(129,133,133,100);
        static readonly Color32 MapShade = GuildTheme.Slate;

        RectTransform PartyReadout(Transform parent, Vector2 anchor, Vector2 position, Color? foreground = null)
        {
            var strip = UiKit.Panel("PartyReadout", parent, Color.clear, 0).rectTransform;
            const float inset = 4;
            Color ink = foreground ?? Cream;
            float next = PartyStat(strip, inset, "Attack", "GuildUI/Gear", profile.Attack(profile.Equipped), ink);
            float end = PartyStat(strip, next + 22, "Health", "GuildUI/Gate", profile.StartingGateHealth, ink);
            Anchor(strip, anchor, position, new Vector2(end + inset, 48));
            return strip;
        }

        float PartyStat(Transform parent, float left, string id, string sprite, int value, Color ink)
        {
            var edge = new Vector2(0, .5f);
            var icon = Picture(id + "Icon", parent, sprite);
            icon.color = ink;
            Anchor(icon.rectTransform, edge, new Vector2(left + 17, 0), Vector2.one * 34);
            icon.preserveAspect = true;
            var number = UiKit.Label(id + "Value", parent, font, 27, ink, TextAnchor.MiddleLeft);
            number.text = value.ToString("N0");
            float width = Mathf.Ceil(number.preferredWidth) + 2;
            Anchor(number.rectTransform, edge, new Vector2(left + 39 + width * .5f, 0), new Vector2(width, 42));
            return left + 39 + width;
        }

        enum DungeonFilter { All, Gold, Stone, Key }
        static readonly string[] FilterNames = { "전체", "금화", "각인석", "열쇠" };
        // Save IDs predate the campaign unlock order.
        static readonly int[] DungeonOrder = Enumerable.Range(1,DungeonChallenge.Count)
            .OrderBy(mode=>System.Array.FindIndex(JourneyGuide.Route,step=>step.Feature==JourneyGuide.Dungeon(mode))).ToArray();
        static readonly Color32 HallGreen = GuildTheme.Slate, HallEdge = GuildTheme.Rule,
            HallPaper = GuildTheme.Ivory, HallMuted = GuildTheme.SecondaryInk;
        const int CardHeight = 172, CardGap = 16;
        int lastDestination = 1;
        int mapSelection, selectedStage, belfryOaths, returnFocus;
        bool focusStagePicker;
        int changedOath;
        DungeonFilter dungeonFilter;
        float dungeonScroll = 1, dungeonClock;
        System.DateTime lastDungeonDay;

        static void FromTop(RectTransform target, float left, float right, float top, float height) =>
            UiKit.Place(target, Vector2.up, Vector2.one, new Vector2(left, -top-height), new Vector2(-right, -top));

        Text HallLabel(string name, Transform parent, string copy, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = true)
        {
            var label=UiKit.Label(name,parent,font,size,color,alignment,bold ? FontStyle.Bold : FontStyle.Normal);
            GuildIcons.Set(label,copy);
            return label;
        }

        void Dungeons()
        {
            lastDungeonDay=System.DateTime.Today;
            var edge=UiKit.Panel("DungeonHall",pages,HallGreen,0);
            UiKit.Fill(edge.rectTransform);
            var surface=UiKit.Panel("GuildBoard",edge.transform,HallGreen,0).rectTransform;
            UiKit.Fill(surface);
            var header=UiKit.Rect("DungeonHeader",surface);
            FromTop(header,SideMargin,SideMargin,4,90);
            var stats=PartyReadout(header,new Vector2(1,.5f),new Vector2(-3,0));
            stats.pivot=new Vector2(1,.5f);
            if(!profile.HasDungeon(mapSelection))mapSelection=0;
            if(mapSelection==0)DungeonDirectory(surface,header,stats.rect.width);
            else DungeonDetails(surface,header);
        }

        bool Included(int mode) => dungeonFilter switch {
            DungeonFilter.Gold => mode==Belfry.Mode || ExpeditionProfile.PaysSilver(mode),
            DungeonFilter.Stone => mode!=Belfry.Mode && !ExpeditionProfile.PaysSilver(mode),
            DungeonFilter.Key => mode==Belfry.Mode,
            _ => true
        };

        int shownDungeon,shownStage;
        void DungeonDirectory(RectTransform surface,RectTransform header,float statsWidth)
        {
            shownDungeon=0;
            var filters=UiKit.Rect("RewardFilters",header);
            UiKit.Place(filters,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-statsWidth-18,0));
            for(int i=0;i<FilterNames.Length;i++)
            {
                var filter=(DungeonFilter)i;
                bool selected=filter==dungeonFilter;
                var tabFace=UiKit.Panel("Filter"+filter,filters,Color.clear,0);
                UiKit.Place(tabFace.rectTransform,new Vector2(i*.25f,0),new Vector2((i+1)*.25f,1),Vector2.zero,Vector2.zero);
                var face=UiKit.Panel("Face",tabFace.transform,Color.clear,0);
                UiKit.Place(face.rectTransform,Vector2.zero,Vector2.one,new Vector2(2,15),new Vector2(-2,-15));
                if(selected)GuildTheme.Inlay(face.transform,GuildPostcardGraphic.Print.Selected);
                var label=HallLabel("Label",face.transform,FilterNames[i],22,selected?GuildTheme.Amber:Muted,TextAnchor.MiddleCenter);
                UiKit.Fill(label.rectTransform);label.alignByGeometry=true;
                if(i>0 && statsWidth<229){
                    var resource=i==1?"CoinStack":i==2?"SealStones":"ShopKey";
                    var currency=Picture("Resource",face.transform,"GuildUI/"+resource);
                    currency.preserveAspect=true;
                    var width=Mathf.Min(32,99-label.preferredWidth-4);
                    Anchor(currency.rectTransform,Middle,new Vector2(-(label.preferredWidth+4)*.5f,0),Vector2.one*width);
                    label.rectTransform.anchoredPosition=Vector2.right*((width+4)*.5f);
                }
                var button=Click(tabFace,()=>{if(dungeonFilter==filter)return;dungeonFilter=filter;dungeonScroll=1;returnFocus=0;Refresh();});
                button.targetGraphic=face;
                if(selected)GuildMotion.Enter(face.rectTransform,Vector2.zero,.83f,PageDelay,.19f);
            }
            var viewport=UiKit.Panel("DungeonViewport",surface,Color.clear,0).rectTransform;
            UiKit.Place(viewport,Vector2.zero,Vector2.one,new Vector2(24,14),new Vector2(-24,-97));
            viewport.GetComponent<Image>().raycastTarget=true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var sites=UiKit.Rect("Destinations",viewport);
            sites.anchorMin=Vector2.up;sites.anchorMax=Vector2.one;sites.pivot=new Vector2(.5f,1);
            sites.anchoredPosition=Vector2.zero;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content=sites;scroll.viewport=viewport;scroll.horizontal=false;scroll.vertical=true;
            scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=44;
            int count=0, focusRow=-1;
            Button focusButton=null;
            int focus=returnFocus>0?returnFocus:lastDestination;
            if(!profile.HasDungeon(focus) || !Included(focus))
                focus=System.Array.Find(DungeonOrder,m=>Included(m) && profile.HasDungeon(m));
            foreach(int mode in DungeonOrder)
            {
                if(!Included(mode))continue;
                var button=DungeonCard(sites,mode,count,mode==focus);
                if(mode==returnFocus){focusRow=count;focusButton=button;}
                count++;
            }
            if(dungeonFilter==DungeonFilter.Key)KeyRoutes(sites,ref count);
            sites.sizeDelta=new Vector2(0,count*(CardHeight+CardGap)-CardGap);
            // Put the scroll indicator in the gutter so it never covers a destination.
            var track=UiKit.Panel("DungeonScrollTrack",surface,GuildTheme.Tile,3);
            UiKit.Place(track.rectTransform,Vector2.right,Vector2.one,new Vector2(-15,14),new Vector2(-9,-97));
            var thumb=UiKit.Panel("Thumb",track.transform,GuildTheme.Amber,3);
            UiKit.Fill(thumb.rectTransform);
            var bar=track.gameObject.AddComponent<Scrollbar>();
            bar.direction=Scrollbar.Direction.BottomToTop;
            bar.handleRect=thumb.rectTransform;
            bar.targetGraphic=thumb;
            bar.navigation=new Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
            scroll.verticalScrollbar=bar;
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            Canvas.ForceUpdateCanvases();
            float overflow=sites.rect.height-viewport.rect.height;
            if(focusRow>=0 && overflow>0)dungeonScroll=1-Mathf.Clamp01(focusRow*(CardHeight+CardGap)/overflow);
            scroll.verticalNormalizedPosition=overflow>0?dungeonScroll:1;
            scroll.onValueChanged.AddListener(p=>dungeonScroll=p.y);
            if(focusButton && EventSystem.current)EventSystem.current.SetSelectedGameObject(focusButton.gameObject);
            returnFocus=0;
        }

        Button DungeonCard(RectTransform list,int mode,int row,bool selected)
        {
            int stage = profile.DungeonOpen(mode);
            bool locked=stage==0;
            string id=mode switch {1=>"SilverVault",2=>"EngravingTrial",Belfry.Mode=>"SilentBelfry",_=>"Workshop"+mode};
            var border=DungeonFrame(list,id,row,selected,out var card,out var art,out var footer);
            PaintDestination(art,mode,false);
            bool spent=!locked && mode==Belfry.Mode && !Belfry.CanEnter;
            if(!locked){
                var name=HallLabel("DestinationName",art,DungeonChallenge.Name(mode),37,Cream);
                int best=profile.DungeonBest(mode);
                bool showStatus=best>0 || spent;
                UiKit.Place(name.rectTransform,Vector2.zero,new Vector2(.7f,1),new Vector2(22,showStatus?32:0),Vector2.zero);
                if(showStatus){
                    string status=spent?"입장권 소진":$"최고 {best}단계  ·  소탕 {profile.SweepsLeft(mode)}회 남음";
                    var progress=HallLabel("DungeonRecord",art,status,20,Cream);
                    UiKit.Place(progress.rectTransform,Vector2.zero,new Vector2(.7f,.5f),new Vector2(23,0),new Vector2(0,-8));
                }
                var rank=HallLabel("OpenStage",footer,stage+"단계",25,MapInk);
                UiKit.Place(rank.rectTransform,Vector2.zero,Vector2.up,new Vector2(22,0),new Vector2(112,0));
            }
            var task=HallLabel("PuzzleGoal",footer,DungeonChallenge.Task(mode),23,HallMuted,TextAnchor.MiddleLeft,false);
            UiKit.Place(task.rectTransform,Vector2.zero,Vector2.one,new Vector2(locked?22:122,0),new Vector2(selected?-157:-70,0));
            if(selected)DungeonTag(footer,spent?"입장 정보":"도전");
            else
            {
                string reward=mode==Belfry.Mode?"ShopKey":ExpeditionProfile.PaysSilver(mode)?"CoinStack":"SealStones";
                var symbol=Picture("RewardIcon",footer,"GuildUI/"+reward);symbol.preserveAspect=true;
                Anchor(symbol.rectTransform,new Vector2(1,.5f),new Vector2(-40,0),new Vector2(38,42));
            }
            if(locked)CoverLocked(card,JourneyGuide.Dungeon(mode));
            return Click(border,()=>{
                if(leaving || overlay)return;
                if(!profile.HasDungeon(mode)){ShowJourney(JourneyGuide.Dungeon(mode));return;}
                GameSfx.Play("Guild/chart",.45f);
                lastDestination=mapSelection=mode;selectedStage=profile.DungeonOpen(mode);Refresh();
            });
        }

        static void PaintDestination(RectTransform parent,int mode,bool exterior)
        {
            var clip=parent.gameObject.AddComponent<RectMask2D>();
            clip.padding=Vector4.zero;
            var print=UiKit.Rect("Print",parent).gameObject.AddComponent<RawImage>();
            print.raycastTarget=false;
            var texture=WatermillArt.DungeonPainting(mode,exterior);
            print.texture=texture;
            print.rectTransform.pivot=new Vector2(exterior?.53f:.73f,.51f);
            var fill=print.gameObject.AddComponent<AspectRatioFitter>();
            fill.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            fill.aspectRatio=(float)texture.width/texture.height;
            if(!exterior)return;
            var shade=UiKit.Rect("TitleShade",parent).gameObject.AddComponent<CatalogGradient>();
            UiKit.Fill(shade.rectTransform);shade.raycastTarget=false;
        }

        void DungeonRewards(RectTransform row,int mode,int stage,int oaths)
        {
            var materials=TownSupplies.Dungeon(mode,stage);
            var layout=row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment=TextAnchor.MiddleRight;layout.spacing=5;
            layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            void Item(RectTransform art,string copy)
            {
                var item=art.gameObject.AddComponent<LayoutElement>();
                item.minWidth=item.preferredWidth=item.minHeight=item.preferredHeight=34;
                var number=HallLabel("Amount",row,copy,24,MapInk);
                var amount=number.gameObject.AddComponent<LayoutElement>();
                amount.preferredWidth=Mathf.Ceil(number.preferredWidth)+14;
            }
            void Currency(string art,string copy)
            {
                var icon=Picture(art,row,"GuildUI/"+art);icon.preserveAspect=true;
                Item(icon.rectTransform,copy);
            }
            if(mode==Belfry.Mode)
            {
                Currency("ShopKey",Belfry.Keys(stage).ToString());
                Currency("CoinStack",Belfry.Silver(stage,oaths).ToString("N0"));
            }
            else Currency(ExpeditionProfile.PaysSilver(mode)?"CoinStack":"SealStones",
                profile.DungeonYield(mode,stage).ToString("N0")+(mode==1?"+":""));
            Item(GuildPostcard.Goods(row,GuildPostcard.Supply.Wood,0,0,34),materials.Wood.ToString());
            Item(GuildPostcard.Goods(row,GuildPostcard.Supply.Stone,0,0,34),materials.Stone.ToString());
            if(materials.Crystal>0)Item(GuildPostcard.Goods(row,GuildPostcard.Supply.Star,0,0,34),materials.Crystal.ToString());
        }

        Button HallAction(string id,RectTransform parent,string caption,UnityEngine.Events.UnityAction action,bool primary=false)
        {
            var hit=UiKit.Panel(id,parent,Color.clear,0);
            var surface=GuildTheme.Inlay(hit.transform,primary?GuildPostcardGraphic.Print.Primary:GuildPostcardGraphic.Print.Secondary);
            UiKit.Place(surface.rectTransform,Vector2.zero,Vector2.one,new Vector2(2,5),new Vector2(-2,-5));
            var words=HallLabel("Caption",hit.transform,caption,29,primary?GuildTheme.BrassInk:MapInk,TextAnchor.MiddleCenter);
            words.alignByGeometry=true;
            UiKit.Fill(words.rectTransform,3);
            var button=Click(hit,action);button.targetGraphic=surface;
            return button;
        }

        void DungeonDetails(RectTransform surface,RectTransform header)
        {
            int mode=mapSelection,stage=selectedStage,best=profile.DungeonBest(mode),open=profile.DungeonOpen(mode);
            profile.ReadLesson(JourneyGuide.Dungeon(mode));
            bool tower=mode==Belfry.Mode;
            var back=HallAction("BackToDungeons",header,"‹  던전 목록",CloseDungeonDetails);
            Anchor((RectTransform)back.transform,new Vector2(0,.5f),new Vector2(98,0),new Vector2(190,88));
            if(ExpeditionEntry.UpgradeItem>0){
                var gear=HallAction("BackToUpgrade",header,"강화로",ShowUpgradeItem);
                Anchor((RectTransform)gear.transform,new Vector2(0,.5f),new Vector2(282,0),new Vector2(147,88));
            }
            var paper=UiKit.Panel("ChallengeSheet",surface,HallPaper,14);
            UiKit.Place(paper.rectTransform,Vector2.zero,Vector2.one,new Vector2(SideMargin,169),new Vector2(-SideMargin,-101));
            paper.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var banner=UiKit.Rect("DestinationView",paper.transform);
            var target=ExpeditionEntry.UpgradeItem>0 && (mode==1 || mode==2)?
                profile.Gear.FirstOrDefault(g=>g.uid==ExpeditionEntry.UpgradeItem):null;
            float bodyHeight=tower?550:target!=null?417:360;
            UiKit.Place(banner,Vector2.zero,Vector2.one,new Vector2(0,bodyHeight),Vector2.zero);
            PaintDestination(banner,mode,true);
            var title=HallLabel("SelectedDestination",banner,DungeonChallenge.Name(mode),51,Cream);
            UiKit.Place(title.rectTransform,Vector2.zero,Vector2.right,new Vector2(26,60),new Vector2(-18,143));
            var goal=HallLabel("PuzzleGoal",banner,DungeonChallenge.Task(mode),27,Cream);
            UiKit.Place(goal.rectTransform,Vector2.zero,Vector2.right,new Vector2(28,15),new Vector2(-20,62));

            var body=UiKit.Rect("StageInfo",paper.transform);
            UiKit.Place(body,Vector2.zero,Vector2.right,new Vector2(22,0),new Vector2(-22,bodyHeight));
            var picker=UiKit.Rect("StageSelect",body);FromTop(picker,0,0,8,98);
            var down=HallAction("StageDown",picker,"‹",()=>{selectedStage=Mathf.Max(1,selectedStage-1);GameSfx.Play("Guild/stage",.43f,.91f);Refresh();});
            Anchor((RectTransform)down.transform,new Vector2(0,.5f),new Vector2(47,0),new Vector2(92,88));down.interactable=stage>1;
            var up=HallAction("StageUp",picker,"›",()=>{selectedStage=Mathf.Min(DungeonChallenge.Limit(mode),selectedStage+1);GameSfx.Play("Guild/stage",.43f,1.09f);Refresh();});
            Anchor((RectTransform)up.transform,new Vector2(1,.5f),new Vector2(-47,0),new Vector2(92,88));up.interactable=stage<DungeonChallenge.Limit(mode);
            var choose=UiKit.Panel("ChooseStage",picker,Color.clear,0);
            FromTop(choose.rectTransform,100,100,0,98);
            Click(choose,()=>OpenDungeonStages(mode,choose.gameObject));
            var rank=HallLabel("ChallengeStage",choose.transform,stage+"단계",43,MapInk,TextAnchor.MiddleCenter);
            float halfTitle=Mathf.Ceil(rank.preferredWidth*.5f);
            FromTop(rank.rectTransform,0,0,0,62);
            var arrow=HallLabel("StageMenuArrow",choose.transform,"▼",20,HallMuted,TextAnchor.MiddleCenter,false);
            arrow.alignByGeometry=true;
            Anchor(arrow.rectTransform,new Vector2(.5f,1),new Vector2(halfTitle+18,-31),new Vector2(30,40));
            string record="총 "+DungeonChallenge.Limit(mode)+"단계   ·   "+(stage>open?GuildPostcard.Goal("미개방"):
                best==0?GuildPostcard.Accent("첫 도전"):"최고 "+GuildPostcard.Accent(best+"단계"));
            int recordTurns=profile.Town.bestTurns[mode*31+stage];
            if(recordTurns>0)record+="   ·   최고 "+GuildPostcard.Accent(recordTurns+"턴");
            var bestLabel=HallLabel("ClearRecord",choose.transform,record,22,HallMuted,TextAnchor.MiddleCenter,false);
            FromTop(bestLabel.rectTransform,0,0,61,33);
            var rule=UiKit.Panel("StageRuleLine",body,MapRule,0);FromTop(rule.rectTransform,0,0,111,2);
            int health=DungeonChallenge.HealthBonus(mode,stage);
            int extra=0;
            for(int r=1;r<=WorkshopDungeon.Rooms;r++)extra+=WorkshopDungeon.ExtraReserves(mode,stage,r);
            int threat=DungeonChallenge.Threat(mode,stage);
            string conditions=$"권장 난이도 {threat+1}장  ·  {BellBattle.RoundsFor(mode,profile.Region)}라운드"
                +(health>0?$"  ·  적 체력 +{health}%":"")+(extra>0?$"  ·  지원병 +{extra}":"");
            int warning=BellBattle.WarningAt(mode,stage);
            if(warning>0)conditions+="  ·  "+warning+"턴 경보";
            var meta=HallLabel("Rounds",body,conditions,23,MapInk);
            FitLine(meta,590,37,18);
            FromTop(meta.rectTransform,0,0,121,37);
            string objective=mode==1?$"방별 목표  {GuildIcons.Gold} {DungeonCourses.VaultCounts(stage)}":DungeonChallenge.StageRule(mode,stage);
            var mechanics=HallLabel("StageRule",body,objective,26,MapInk,TextAnchor.UpperLeft,false);
            FromTop(mechanics.rectTransform,0,0,162,mode==1?38:83);
            if(mode==1){
                var hint=HallLabel("VaultHint",mechanics.transform,DungeonCourses.VaultInstruction,25,MapInk,TextAnchor.MiddleLeft,false);
                FromTop(hint.rectTransform,0,0,38,38);
            }
            if(target!=null){
                var progress=HallLabel("UpgradePlan",body,ExpeditionResultView.UpgradePlan(profile,target,mode,stage),24,GuildPostcard.Jade);
                FromTop(progress.rectTransform,0,0,251,57);
            }
            var lootLine=UiKit.Panel("Payout",body,new Color32(224,222,218,255),10).rectTransform;
            if(tower)FromTop(lootLine,0,0,240,60);
            else UiKit.Place(lootLine,Vector2.zero,Vector2.right,new Vector2(0,22),new Vector2(0,91));
            string payTitle=mode==1 && stage<=profile.DungeonBest(1)?(profile.Town.vault>=3?"반복 25%":"전액 "+(3-profile.Town.vault)+"회"):"클리어 보상";
            var rewardTitle=HallLabel("RewardTitle",lootLine,payTitle,24,MapInk);
            UiKit.Place(rewardTitle.rectTransform,Vector2.zero,Vector2.up,new Vector2(15,0),new Vector2(165,0));
            var amounts=UiKit.Rect("Rewards",lootLine);
            UiKit.Place(amounts,Vector2.zero,Vector2.one,new Vector2(146,0),new Vector2(-2,0));
            DungeonRewards(amounts,mode,stage,belfryOaths);
            if(tower)OathOptions(body);
            if(mapSelection!=shownDungeon || enteringPage)
                GuildMotion.Enter(paper.rectTransform,Vector2.right*33,.98f,PageDelay,.25f,true);
            else if(stage!=shownStage){
                GuildMotion.Enter(choose.rectTransform,Vector2.right*Mathf.Sign(stage-shownStage)*15,.965f,0,.17f,true);
                GuildMotion.Row(mechanics.rectTransform,0);
            }
            if(mode!=shownDungeon || stage!=shownStage || enteringPage)GuildMotion.Row(lootLine,1,PageDelay);
            else if(changedOath!=0)GuildMotion.Pulse(lootLine,.045f,.035f,.215f);
            DungeonActions(surface,mode,stage);
            shownDungeon=mode;shownStage=stage;changedOath=0;
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(focusStagePicker?choose.gameObject:back.gameObject);
            focusStagePicker=false;
        }

        void OpenDungeonStages(int mode,GameObject trigger)
        {
            if (overlay || leaving) return;
            var card = OpenMenuPostcard();
            int limit = DungeonChallenge.Limit(mode), open = profile.DungeonOpen(mode);
            card.Header(WatermillArt.DungeonPainting(mode,false),DungeonChallenge.Name(mode),"단계 선택",GuildPostcard.Edition.Route,true);
            card.Space(18);
            card.Section("AvailableStages","총 "+limit+"단계  ·  "+GuildPostcard.Accent(open+"단계")+"까지 도전 가능");
            card.Space(10);
            const int columns = 5;
            RectTransform row = null;
            Button selectedButton = null;
            for (int i=0;i<limit;i++)
            {
                int stage=i+1, column=i%columns;
                if (column==0) { if(i>0)card.Space(12); row=card.Row("StageRow"+(i/columns),86); }
                bool selected=stage==selectedStage, unlocked=stage<=open;
                var face=UiKit.Panel("SelectStage"+stage,row,selected?Color.clear:
                    unlocked?new Color32(207,225,212,255):new Color32(228,217,196,255),5);
                GuildPostcard.Column(face.rectTransform,column,columns,12);
                if(selected)GuildTheme.Inlay(face.transform,GuildPostcardGraphic.Print.Selected);
                card.Words("Number",face.transform,stage.ToString(),32,selected?GuildTheme.Amber:unlocked?GuildPostcard.Ink:GuildPostcard.Muted,TextAnchor.MiddleCenter);
                var button=Click(face,()=>{ClosePlazaDialog();selectedStage=stage;focusStagePicker=true;Refresh();});
                if (selected){selectedButton=button;GuildMotion.Pulse(face.rectTransform,.075f,.16f,.24f);}
            }
            card.Space(20);
            card.TearLine();
            card.Space(18);
            var close=card.Dismiss(card.Row("Actions",84));
            close.onClick.AddListener(()=>{DismissPlaza();if(trigger && EventSystem.current)EventSystem.current.SetSelectedGameObject(trigger);});
            card.Finish(selectedButton?selectedButton:close);
        }

        void OathOptions(RectTransform body)
        {
            var title=HallLabel("OathTitle",body,$"맹세  ·  하나마다 {GuildIcons.Gold} +{Belfry.OathBonusPercent}%",24,MapInk);
            FromTop(title.rectTransform,0,0,302,40);
            for(int i=0;i<Belfry.OathNames.Length;i++)
            {
                int bit=1<<i,column=i%2;bool sworn=(belfryOaths&bit)!=0;
                var oath=UiKit.Panel("Oath"+i,body,sworn?HallGreen:new Color32(222,221,218,255),12);
                float top=346+(i/2)*96;
                UiKit.Place(oath.rectTransform,new Vector2(column*.5f,1),new Vector2((column+1)*.5f,1),
                    new Vector2(column==0?0:6,-top-88),new Vector2(column==0?-6:0,-top));
                var name=HallLabel("Name",oath.transform,(sworn?"◆ ":"◇ ")+Belfry.OathNames[i],25,sworn?Cream:MapInk);
                FromTop(name.rectTransform,12,7,6,37);
                var effect=HallLabel("Effect",oath.transform,Belfry.OathRules[i],21,sworn?Muted:HallMuted,TextAnchor.MiddleLeft,false);
                FromTop(effect.rectTransform,13,6,44,34);
                if(changedOath==bit)GuildMotion.Pulse(oath.rectTransform,.048f,0,.21f);
                Click(oath,()=>{changedOath=bit;belfryOaths^=bit;Refresh();});
            }
        }

        void DungeonActions(RectTransform surface,int mode,int stage)
        {
            int best=profile.DungeonBest(mode),left=profile.SweepsLeft(mode);
            bool tower=mode==Belfry.Mode, canPlay=profile.CanEnterDungeon(mode,stage);
            bool unlocked=profile.DungeonStageOpen(mode,stage);
            var actions=UiKit.Rect("ChallengeActions",surface);
            UiKit.Place(actions,Vector2.zero,Vector2.right,new Vector2(SideMargin,8),new Vector2(-SideMargin,159));
            string availability=tower?"입장 "+Belfry.FreeLeft+"/"+Belfry.FreeEntries+(Belfry.Passes>0?" +"+Belfry.Passes:""):
                "오늘 소탕 "+left+"/"+DungeonChallenge.DailySweeps;
            string detail="첫 클리어 후 소탕 가능";
            if(best>0){
                string payout=tower?$"{GuildIcons.Keys} {Belfry.Keys(best)}  ·  {GuildIcons.Gold} {Belfry.Silver(best,0):N0}":
                    $"{(ExpeditionProfile.PaysSilver(mode)?GuildIcons.Gold:GuildIcons.Stones)} {profile.SweepYield(mode):N0}";
                detail=$"최고 {best}단계 소탕  ·  {payout}";
            }
            var note=HallLabel("SweepTerms",actions,availability+"   ·   "+detail,22,Cream,TextAnchor.MiddleCenter,false);
            FromTop(note.rectTransform,0,0,0,47);
            var sweep=HallAction("SweepDungeon",actions,"소탕",()=>SweepDungeon(mode));
            UiKit.Place((RectTransform)sweep.transform,Vector2.zero,new Vector2(.4f,0),new Vector2(0,1),new Vector2(-7,94));
            sweep.interactable=best>0 && left>0;
            string passLabel=RewardedAds.AdFree?"입장권 받기":"광고 입장권";
            var play=HallAction("EnterDestination",actions,!unlocked?(stage-1)+"단계 돌파 후 입장":canPlay?stage+"단계 도전":RewardedAds.Available(AdPlacement.DungeonEntry)?passLabel:"입장권 소진",()=>{
                if(leaving || overlay || !profile.DungeonStageOpen(mode,stage))return;
                if(canPlay){if(tower && !Belfry.CanEnter){Refresh();return;} Depart(mode,stage,belfryOaths);return;}
                if(tower)RewardedAds.Show(AdPlacement.DungeonEntry,()=>{Belfry.AddPass(profile);Refresh();});
            },true);
            UiKit.Place((RectTransform)play.transform,new Vector2(.4f,0),Vector2.right,new Vector2(7,1),new Vector2(0,94));
            play.interactable=unlocked && (canPlay || RewardedAds.Available(AdPlacement.DungeonEntry));
            if(mode!=shownDungeon || enteringPage)GuildMotion.Row(actions,2,PageDelay);
            if(!play.interactable)MarkBlocked(play);
            if(play.interactable)GuildGlint.Polish(play.targetGraphic.rectTransform,1.32f);
        }

        void SweepDungeon(int mode)
        {
            if(overlay || leaving || mapSelection!=mode)return;
            var before = profile.Wallet;
            var stock=profile.Town.Stock;
            if(!profile.TrySweepDungeon(mode)){Refresh();return;}
            GameSfx.Play("Guild/sweep",.64f);
            var paid = profile.Wallet - before;
            Refresh();
            var card = OpenMenuPostcard();
            string place = DungeonChallenge.Name(mode)+"  ·  "+profile.DungeonBest(mode)+"단계";
            card.Header(WatermillArt.DungeonPainting(mode,false),place,"소탕 완료",GuildPostcard.Edition.Sweep,true,"ClearedStage","Title");
            card.Space(20);
            card.Section("RewardTitle","획득 보상");
            SupplyReceipt.Draw(card,"SweepReward",paid);
            card.Materials(profile.Town.Stock-stock,1.48f);
            card.Space(18);
            card.TearLine();
            card.Space(20);
            var footer = card.Row("Actions",86);
            bool tower = mode == Belfry.Mode;
            int left = profile.SweepsLeft(mode);
            var note = card.Words("AllowanceLabel",footer,tower?"남은 입장":"오늘 남은 소탕",21,GuildPostcard.Muted,TextAnchor.MiddleLeft,false);
            UiKit.Place(note.rectTransform,Vector2.zero,new Vector2(.49f,1),new Vector2(0,44),new Vector2(-8,-4));
            var remaining = card.Words("Remaining",footer,tower?left+"회":left+" / "+DungeonChallenge.DailySweeps+"회",28,GuildPostcard.Ink);
            UiKit.Place(remaining.rectTransform,Vector2.zero,new Vector2(.49f,0),new Vector2(0,4),new Vector2(-8,45));
            var close = card.Button(footer,"CloseButton","확인",true);
            UiKit.Place((RectTransform)close.transform,new Vector2(.50f,0),Vector2.one,Vector2.zero,Vector2.zero);
            close.onClick.AddListener(() =>
            {
                DismissPlaza();
                var controls=pages.GetComponentsInChildren<Button>();
                var next=System.Array.Find(controls,b=>b.name=="SweepDungeon" && b.IsInteractable())
                    ?? System.Array.Find(controls,b=>b.name=="EnterDestination" && b.IsInteractable())
                    ?? System.Array.Find(controls,b=>b.name=="BackToDungeons");
                if(next && EventSystem.current)EventSystem.current.SetSelectedGameObject(next.gameObject);
            });
            card.Finish(close,true);
        }

        GuildPostcard OpenMenuPostcard()
        {
            FinishOrderFlight();
            ClearExit();
            ClearLockNotice();
            var card=GuildPostcard.Open(root,font,"ModalOverlay","Panel");
            card.Replacing=lastCloseFrame==Time.frameCount;
            if(!card.Replacing)GameSfx.Play("Guild/leaf",.31f,priority:190);
            overlay=(RectTransform)card.transform;
            menuContent.interactable=menuContent.blocksRaycasts=false;
            return card;
        }

        void CloseDungeonDetails(){ExpeditionEntry.UpgradeItem=0;mapSelection=0;Refresh();}
        void RefreshMenuDate()
        {
            if((tab!=Page.Dungeon && tab!=Page.Expedition && tab!=Page.Shop && tab!=Page.Summon) || leaving || Time.unscaledTime<dungeonClock)return;
            dungeonClock=Time.unscaledTime+2;
            if(lastDungeonDay==System.DateTime.Today)return;
            if(tab==Page.Expedition && journalPage>=0)
            {
                int page=journalPage;
                ClosePlazaDialog();
                Refresh();
                ShowJournal(page);
                return;
            }
            if(tab==Page.Expedition && ordersOpen)
            {
                ClosePlazaDialog();
                Refresh();
                ShowOrders();
            }
            else if(!overlay)Refresh();
        }
    }
}
