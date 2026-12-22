using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;
using Print=SevenBells.GuildPostcardGraphic.Print;

namespace SevenBells
{
    public sealed partial class ExpeditionHud
    {
        GuildPostcard pauseCard, page;
        Button previousFocus;

        GuildPostcard Card(string id,string title)
        {
            var card=GuildPostcard.Open(menu.transform,UiKit.SemiBold,id,"Journal");
            card.Replacing=pauseCard!=null;
            card.Header(ExpeditionResultView.Destination(game),game.roomTitle.text+"   ·   "+game.gate.text,
                title,Edition.Route,game.Battle.Dungeon>0,"MenuLocation","Heading");
            var location=card.Sheet.Find("ResultBanner/MenuLocation").gameObject.AddComponent<Outline>();
            location.effectColor=new Color32(13,24,37,155);
            location.effectDistance=new Vector2(1.35f,-1.35f);
            return card;
        }

        void ShowPauseCard()
        {
            var b=game.Battle;
            var c=pauseCard=Card("PauseCard","일시정지");
            menuLocation=c.Sheet.Find("ResultBanner/MenuLocation").GetComponent<Text>();
            c.Space(20);
            var objective=c.Row("Mission",91);
            var seal=Plate(objective,"MissionSeal",43,0,73,73,Jade);
            Badge(seal,WatermillArt.Get("GuildUI/Compass"),0,0,53,.5f).color=Warm;
            c.Line(objective,"Progress",(b.Timed || b.TripMode==Trip.Tower?"":"라운드  ")+chapter.text+
                (b.Timed || b.TripMode==Trip.Tower || b.Dungeon>0?"":b.FinalRound?"   ·   보스 처치":$"   ·   남은 적 {b.foes.Count+b.Remaining}"),324,26,447,34,22,Jade);
            menuObjective=c.Line(objective,"Objective",b.Objective,324,-19,447,48,28,Night);
            if(!game.Excursion && !game.Festival.Active)
                ExpeditionResultView.ShowLoot(c,game);
            c.Space(12);
            var row=c.Row("Party",106);
            Plate(row,"Backing",0,0,560,106,Night,.5f);
            int count=b.Party.Length;
            squadFaces=new Image[count];
            float step=Mathf.Min(106f,530f/Mathf.Max(1,count));
            for(int i=0;i<count;i++)
            {
                int member=b.Party[i], id=game.Profile.BattleWeapon(member)?.id ?? member;
                float side=Mathf.Min(84,step-10);
                var slot=Plate(row,"Slot"+i,(i-(count-1)*.5f)*step,0,side,side,
                    b.HasWeapon(member)?Warm:new Color32(56,78,94,255),.5f);
                squadFaces[i]=Badge(slot,WatermillArt.ItemIcon(id),0,0,side-8,.5f);
                GuildMotion.Row(slot,i,.055f);
            }
            var stats=c.Row("Stats",68);
            Badge(stats,WatermillArt.Get("GuildUI/Gear"),27,0,39).color=Wine;
            c.Line(stats,"Power",b.AttackPower.ToString("N0"),90,0,74,40,24,Ink);
            Badge(stats,WatermillArt.Get("GuildUI/Gate"),152,0,39).color=Jade;
            c.Line(stats,"Health",$"{b.hp:N0} / {b.HealthLimit:N0}",267,0,178,40,24,Ink);
            var effects=Plate(stats,"Abilities",461,0,190,51,Jade);
            heroWeave=c.Line(effects,"Caption","전투 효과  ›",0,0,176,41,23,Color.white,TextAnchor.MiddleCenter,.5f);
            Button details=null;
            details=Press(effects,"LearnedEffects",()=>ShowEffects(details));
            var progress=c.Row("ProgressDetails",38);
            c.Line(progress,"Shield",$"보호막  {b.shield:N0}",102,0,198,34,22,Jade);
            c.Line(progress,"Experience",$"Lv. {b.Level}    경험치  {b.Experience:N0} / {BellBattle.RequiredExperience(b.Level):N0}",377,0,360,34,22,Ink);

            c.TearLine();
            c.Space(18);
            Button Action(RectTransform host,int slot,string id,string caption,Print picture)
            {
                var panel=Plate(host,id+"Face",slot*286+137,0,274,76,new Color32(228,221,202,255));
                var icon=GuildPostcardGraphic.Make("Icon",panel,picture,Jade);
                Pin(icon.rectTransform,48,0,48,48);
                var label=c.Line(panel,"Label",caption,169,0,179,45,24,Night,TextAnchor.MiddleCenter);
                if(picture==Print.Sound)soundLabel=label;
                var button=panel.gameObject.AddComponent<Button>();
                panel.name=id;
                button.targetGraphic=panel.GetComponent<Image>();
                button.targetGraphic.raycastTarget=true;
                GuildPress.Bind(button);
                return button;
            }
            var first=c.Row("Records",76);
            ledger.open=Action(first,0,"DamageButton","피해 기록",Print.Cup);
            ledger.Initialize(game);
            game.bookButton=Action(first,1,"BookButton","원정 도감",Print.Guide);
            game.bookButton.onClick.AddListener(game.OpenBook);
            c.Space(12);
            var second=c.Row("Options",76);
            var rules=Action(second,0,"BattleRules","전투 안내",Print.RouteFlag);
            rules.onClick.AddListener(()=>ShowRules(rules));
            sound=Action(second,1,"SoundButton","",Print.Sound);
            sound.onClick.AddListener(ToggleSound);
            RefreshSound();
            c.Space(25);
            var actions=c.Row("Actions",84);
            var home=UiKit.Rect("Home",actions);
            Pin(home,100,0,200,84);
            game.returnToTown=c.Button(home,"ReturnToTown","본부로",false);
            game.returnToTown.onClick.AddListener(game.ReturnToTown);
            var play=UiKit.Rect("Play",actions);
            Pin(play,388,0,344,84);
            resume=c.Button(play,"ResumeButton","전투 계속",true);
            resume.onClick.AddListener(Resume);
            c.Finish(resume);
        }

        internal GuildPostcard Page(Button focus,string id,string title)
        {
            previousFocus=focus;
            pauseCard.gameObject.SetActive(false);
            return page=Card(id,title);
        }

        internal void BackToPause()
        {
            if(!page)return;
            page.gameObject.SetActive(false);
            Destroy(page.gameObject);
            page=null;
            pauseCard.gameObject.SetActive(true);
            GuildMotion.Open((RectTransform)pauseCard.transform,pauseCard.Sheet,true);
            if(previousFocus && EventSystem.current)EventSystem.current.SetSelectedGameObject(previousFocus.gameObject);
        }

        void ClearPauseCards()
        {
            if(page)Destroy(page.gameObject);
            if(pauseCard)Destroy(pauseCard.gameObject);
            page=pauseCard=null;
            previousFocus=null;
        }

        void ShowRules(Button from)
        {
            var c=Page(from,"RoundGuide","전투 안내");
            var b=game.Battle;
            c.Space(22);
            string note=b.RoundStory;
            if(b.TripMode==Trip.Tower)note=BellBattle.Edicts[b.Rule]+"\n"+note;
            if(b.Forecast.Length>0)note=b.Forecast+"\n"+note;
            if(b.Warning>0)note+=$"\n누적 {b.Warning}턴부터 3턴마다 성문 피해가 커집니다.";
            const int ruleHeight=270;
            var area=c.Row("RuleText",ruleHeight,44);
            story=c.Words("Story",area,note,22,Ink,TextAnchor.UpperLeft,false);
            var scroll=BattleSkin.ScrollRules(story);
            // Before Finish the paper has no final width yet. Measure with the actual
            // text column, leaving 16 units for the scrollbar even when it is hidden.
            var settings=story.GetGenerationSettings(new Vector2(Width-88-16,0));
            float measured=story.cachedTextGeneratorForLayout.GetPreferredHeight(note,settings)/story.pixelsPerUnit;
            float cut=ruleHeight-Mathf.Clamp(Mathf.Ceil(measured)+8,60,ruleHeight);
            area.offsetMin+=Vector2.up*cut;
            c.Space(16-cut);
            c.Section("Shapes","특수 보석");
            c.Space(6);
            for(int i=1;i<RuneBoard.PowerNames.Length;i++)
            {
                var line=c.Row("Pattern"+i,74);
                var icon=GuildPostcardGraphic.Make("Power",line,GuildPostcardGraphic.Print.Tactic);
                icon.Mark(i);
                Pin(icon.rectTransform,166,0,52,52);
                var sample=Plate(line,"Sample",63,0,126,64,Night);
                string[] form=RuneBoard.PowerShapes[i-1].Split('/');
                float pitch=Mathf.Min(25,Mathf.Min(54f/form.Length,115f/form[0].Length));
                for(int y=0;y<form.Length;y++)
                    for(int x=0;x<form[y].Length;x++)
                        if(form[y][x]=='1')Badge(sample,WatermillArt.Rune((i-1)%5),
                            (x-(form[y].Length-1)*.5f)*pitch,((form.Length-1)*.5f-y)*pitch,pitch,.5f);
                c.Line(line,"Name",RuneBoard.PowerNames[i],277,0,140,42,24,Night);
                c.Line(line,"Effect",RuneBoard.PowerEffects[i-1],453,0,201,42,22,Jade,TextAnchor.MiddleRight);
            }
            c.Space(10);
            c.Words("Hint",c.Row("Combine",48),"특수 보석끼리 교환하면 함께 터져요.",22,Muted,TextAnchor.MiddleCenter);
            c.Space(16);
            var back=c.Button(c.Row("Close",75),"BackToPause","돌아가기",true);
            back.onClick.AddListener(BackToPause);
            c.Finish(back);
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition=1;
        }
    }
}
