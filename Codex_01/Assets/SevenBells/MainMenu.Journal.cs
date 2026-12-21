using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        int journalPage=-1;
        VillageAccents accents;
        static readonly string[] Chapters={"복원","도장","수로","주말","기록"};
        static readonly string[] Headings={"물레방앗간 광장","던전 여행첩","조합 수로 복구","주말 퍼즐","내 플레이 기록"};
        static readonly Color32[] Threads={
            new(47,110,132,255),new(185,65,100,255),new(213,147,45,255),
            new(62,149,164,255),new(129,92,170,255),new(219,105,63,255),VillageAccents.SilkBlue
        };
        static GuildPostcardGraphic TrimStamp(string name,Transform parent,int trim)=>
            GuildPostcardGraphic.Make(name,parent,trim==GuildLife.StarrySilk?GuildPostcardGraphic.Print.StarryStamp:
                GuildPostcardGraphic.Print.Stamp,Threads[trim]);

        // Show the same illustration crop and bunting in the journal and the store.
        static void PaintLandmark(RectTransform frame,Texture art,int landmark,int trim,float width,float height)
        {
            var painting=GuildPostcard.Scene(frame,art,width,height,shadow:false);
            var focus=landmark==0?new Vector2(130,453):landmark==1?new Vector2(181,693):new Vector2(534,473);
            float w=landmark==2?358:228,h=w*height/width;
            var origin=focus-new Vector2(w,h)*.5f;
            painting.uvRect=new Rect(origin.x/1086,1-(origin.y+h)/1448,w/1086,h/1448);
            var decoration=UiKit.Rect("Detail",painting.transform).gameObject.AddComponent<VillageAccents>();
            decoration.raycastTarget=false;
            GuildPostcard.Pin(decoration.rectTransform,(543-focus.x)*width/w,(focus.y-724)*height/h,1086*width/w,1448*height/h,.5f);
            decoration.Set(landmark+1,0,Threads[trim]);
        }
        void AttachRestoration(RectTransform painting)
        {
            accents=UiKit.Rect("VillageAccents",painting).gameObject.AddComponent<VillageAccents>();
            UiKit.Fill(accents.rectTransform);
            accents.raycastTarget=false;
            accents.Set(profile.AugmentProgress,profile.Village.Water,Threads[profile.Village.Trim]);
        }
        void ReopenJournal(int page,bool refresh=false)
        {
            if(overlay)ClosePlazaDialog();
            if(refresh)Refresh();
            ShowJournal(page);
        }
        void ShowJournal(int page)
        {
            if(overlay || leaving || tab!=Page.Expedition)return;
            ledgerOpener=pages.Find(page==3?"Weekend":"VillageBook")?.gameObject;
            journalPage=page;
            var card=OpenMenuPostcard();
            var art=page==3?WatermillArt.DungeonPainting(WorkshopDungeon.Ferry,false):
                page==1?WatermillArt.DungeonPainting(1,false):GameContent.Load<Texture2D>("Watermill/GuildUI/Plaza");
            card.Header(art,"원정 조합  ·  "+(page+1)+" / 5",Headings[page],GuildPostcard.Edition.Route,page==1||page==3);
            card.Space(12);
            var tabs=card.Row("Sections",64);
            for(int i=0;i<Chapters.Length;i++)
            {
                int to=i;
                var tabFace=UiKit.Panel("JournalTab"+i,tabs,i==page?Panel:Color.clear,9);
                GuildPostcard.Column(tabFace.rectTransform,i,Chapters.Length,6);
                card.Words("Tab",tabFace.transform,Chapters[i],24,i==page?Cream:Ink,TextAnchor.MiddleCenter);
                if(i!=page)Click(tabFace,()=>ReopenJournal(to));
                else GuildMotion.Enter(tabFace.rectTransform,Vector2.zero,.85f,.02f,.18f);
            }
            card.Space(15);
            switch(page){
                case 0:BookAction(card,"TownCenter","조합 본부",()=>OpenDesk(Desk.Center));card.Space(12);Restoration(card);break;
                case 1:Album(card);break;
                case 2:Canal(card);break;
                case 3:FestivalList(card);break;
                case 4:PlayReport(card);break;
            }
            card.Space(18);
            card.TearLine();
            card.Space(16);
            var close=card.Dismiss(card.Row("Dismiss",78));
            close.onClick.AddListener(DismissPlaza);
            card.Finish(close);
        }
        static void BookNote(GuildPostcard card,string name,string message,int height=46)
        {
            card.Words(name,card.Row(name+"Line",height),message,22,GuildPostcard.Muted,TextAnchor.MiddleCenter,false);
        }
        static Button BookAction(GuildPostcard card,string name,string message,UnityAction callback,bool primary=true)
        {
            card.Space(GuildPostcard.ActionGap);
            var action=card.Button(card.Row(name+"Line",76),name,message,primary);
            action.onClick.AddListener(callback);
            return action;
        }
        void Restoration(GuildPostcard card)
        {
            int opened=profile.AugmentProgress;
            card.Section("VillageGoals","광장 복원   "+GuildPostcard.Progress(Math.Min(opened,3),3));
            var scenes=card.Row("Landmarks",174);
            var plaza=Painting("Plaza");
            for(int i=0;i<3;i++){
                var tile=Half(scenes,"Landmark"+i,i,3);
                bool restored=i<opened;
                var frame=Box(tile,"Window",0,24,174,118,.5f);
                PaintLandmark(frame,plaza,i,profile.Village.Trim,174,118);
                var badge=GuildPostcard.Plate(tile,"Progress",-42,-10,78,36,restored?GuildPostcard.Jade:GuildPostcard.Night,.5f);
                card.Words("State",badge,restored?"복원":(i+1)+"장",21,Cream,TextAnchor.MiddleCenter);
                card.Line(tile,"Name",GuildLife.Landmarks[i],0,-55,168,45,24,Ink,TextAnchor.MiddleCenter,.5f);
            }
            if(opened>0)BookAction(card,"ViewVillage","복원 전후 보기",PreviewVillage,false);
            card.Space(20);
            card.Section("ThreadTitle","광장 장식  ·  "+GuildLife.Trims[profile.Village.Trim]);
            var colors=card.Row("Swatches",98);
            int count=profile.HasSilk?Threads.Length:Threads.Length-1;
            for(int i=0;i<count;i++){
                int choice=i;
                bool owned=profile.Village.Owned(i);
                var tile=UiKit.Panel("Trim"+i,colors,i==profile.Village.Trim?Panel:Color.clear,12);
                Anchor(tile.rectTransform,Middle,new Vector2((i-(count-1)*.5f)*552/count,0),new Vector2(76,80));
                var stamp=TrimStamp("Thread",tile.transform,i);
                Anchor(stamp.rectTransform,Middle,Vector2.zero,new Vector2(51,58));
                if(!owned){
                    Anchor(stamp.rectTransform,Middle,new Vector2(0,14),new Vector2(35,41));
                    var dim=UiKit.Panel("Locked",tile.transform,new Color32(255,245,222,235),6);
                    Anchor(dim.rectTransform,Middle,new Vector2(0,-23),new Vector2(78,29));
                    card.Words("Source",dim.transform,i<3?"도장":i==3?"수로":i==4?"주말":"상점",20,Ink,TextAnchor.MiddleCenter);
                }
                Click(tile,()=>{
                    if(owned){
                        if(WithCue(profile.WearTrim(choice),"Guild/stamp"))ReopenJournal(0,true);
                    }else if(choice==5){ClosePlazaDialog();shopSection=3;Open(Page.Shop);}
                    else ReopenJournal(choice<3?1:choice-1);
                });
            }
        }
        void PreviewVillage()
        {
            ClosePlazaDialog();
            var preview=UiKit.Panel("VillageCompare",root,new Color32(0,0,0,1),0);
            overlay=preview.rectTransform;UiKit.Fill(overlay);preview.raycastTarget=true;
            menuContent.interactable=menuContent.blocksRaycasts=false;
            foreach(Transform child in pages)if(child.name!="Riverbank")child.gameObject.SetActive(false);
            var bar=UiKit.Panel("PreviewBar",preview.transform,Panel,14);
            Anchor(bar.rectTransform,Bottom,new Vector2(0,213),new Vector2(672,102));
            bool after=true;
            var swap=Button(bar.transform,"CompareVillage","복원 전 보기",PanelLight,new Vector2(-146,0),new Vector2(345,74),26,()=>{});
            ClickPreview(swap);
            void ClickPreview(Image image)
            {
                image.GetComponent<Button>().onClick.AddListener(()=>{
                    after=!after;
                    accents.gameObject.SetActive(after);
                    if(plazaVillage)plazaVillage.Compare(after);
                    image.GetComponentInChildren<Text>().text=after?"복원 전 보기":"복원 후 보기";
                });
            }
            Button(bar.transform,"BackToBook","수첩으로",Gold,new Vector2(182,0),new Vector2(272,74),26,()=>ReopenJournal(0,true));
        }
        // All direct links use the same gate before changing the map or the equipment return path.
        void OpenDungeonShortcut(int mode,GearItem upgrade=null)
        {
            if(leaving || MenuTileWipe.Playing)return;
            if(!profile.HasDungeon(mode)){
                ShowLocked(JourneyGuide.Dungeon(mode));
                return;
            }
            if(overlay)ClosePlazaDialog();
            if(upgrade!=null)PlayJournal.Shortage(upgrade.uid);
            ExpeditionEntry.UpgradeItem=upgrade?.uid??0;
            dungeonFilter=DungeonFilter.All;
            dungeonScroll=1;
            lastDestination=mapSelection=mode;
            selectedStage=profile.DungeonOpen(mode);
            Open(Page.Dungeon);
        }
        void Album(GuildPostcard card)
        {
            int count=profile.Stamps;
            card.Section("Collection","첫 돌파 도장  "+GuildPostcard.Progress(count,DungeonChallenge.Count));
            card.Space(12);
            for(int j=0;j<4;j++){
                var row=card.Row("Spread"+j,117);
                GuildMotion.Row(row,j);
                for(int k=0;k<2;k++){
                    int mode=1+2*j+k,best=profile.DungeonBest(mode);
                    var box=UiKit.Panel("Album"+mode,row,Panel,10);
                    UiKit.Place(box.rectTransform,new Vector2(k*.5f,0),new Vector2((k+1)*.5f,1),new Vector2(4,5),new Vector2(-4,-5));
                    box.gameObject.AddComponent<Mask>().showMaskGraphic=true;
                    var image=UiKit.Rect("Postcard",box.transform).gameObject.AddComponent<RawImage>();
                    UiKit.Fill(image.rectTransform);image.raycastTarget=false;
                    image.texture=WatermillArt.DungeonPainting(mode,false);
                    float h=Mathf.Min(1,image.texture.width/(float)image.texture.height/2.54f);
                    image.uvRect=new Rect(0,(1-h)*.5f,1,h);
                    image.color=best>0?Color.white:new Color32(146,157,170,255);
                    var backing=UiKit.Panel("Ink",box.transform,new Color32(25,35,53,186),0);
                    UiKit.Place(backing.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up*40);
                    card.Words("Name",backing.transform,DungeonChallenge.Name(mode),21,Cream,TextAnchor.MiddleCenter);
                    if(!profile.HasDungeon(mode)){
                        image.color=new Color32(95,106,119,255);
                        LockBadge(box.transform,Middle,Vector2.up*19,1.45f);
                    }
                    else if(best>0){
                        var stamp=TrimStamp("Collected",box.transform,profile.Village.Trim);
                        Anchor(stamp.rectTransform,TopLeft,new Vector2(33,-33),new Vector2(44,51));
                        stamp.rectTransform.localRotation=Quaternion.Euler(0,0,-9);
                    }
                    Click(box,()=>OpenDungeonShortcut(mode));
                }
            }
            BookNote(card,"AlbumTip",count==8?"산딸기와 별빛 금실을 복원 탭에서 착용하세요.":"8곳 돌파   ·   광장 장식 2종");
        }
        void TrimReward(GuildPostcard c,int index,string condition,bool earned)
        {
            var band=c.Row("Decoration",84);
            GuildPostcard.Plate(band,"Reward",0,0,558,78,GuildPostcard.Night,.5f);
            var stamp=GuildPostcardGraphic.Make("Thread",band,GuildPostcardGraphic.Print.Stamp,Threads[index]);
            GuildPostcard.Pin(stamp.rectTransform,41,0,43,52);
            c.Line(band,"Name",GuildLife.Trims[index],180,0,209,50,26,GuildPostcard.Warm);
            c.Line(band,"Goal",earned?"획득 완료":condition,407,0,252,50,23,Cream,TextAnchor.MiddleRight);
        }
        void Canal(GuildPostcard card)
        {
            var life=profile.Village;
            if(!life.Current(DateTime.Today)){
                BookNote(card,"Clock","기기 날짜가 기록보다 이릅니다. 날짜를 확인해 주세요.",84);
                return;
            }
            var header=card.Row("Water",64);
            card.Line(header,"ThisWeek","이번 주",77,0,142,57,28,GuildPostcard.Night);
            card.Line(header,"Until","월요일 갱신",-155,0,151,48,23,GuildPostcard.Jade,TextAnchor.MiddleRight,1);
            card.More(Box(header,"How",-34,0,64,63,1),"WaterHelp","수로 복구",
                "원정과 일반 던전에서 직접 돌파한 라운드마다 물이 한 칸 찹니다. 처음 수로를 완성하면 광장 장식을 얻습니다.\n\n누적 완성   "+life.FinishedWeeks+"주");
            card.Space(7);
            var row=card.Row("Progress",176);
            var water=GuildPostcard.Scene(row,Painting("Plaza"),560,176);
            water.uvRect=new Rect(.40f,.713f,.31f,.073f);
            card.Line(row,"Measure",life.Water+" / "+GuildLife.CanalGoal,146,34,233,73,45,Color.white);
            for(int i=0;i<GuildLife.CanalGoal;i++){
                float x=38+44*i;
                GuildPostcard.Plate(row,"Socket",x,-39,41,51,new Color32(18,37,61,206));
                if(i<life.Water){
                    var drop=GuildPostcard.Badge(row,WatermillArt.Rune(1),x,-39,38);
                    GuildMotion.Enter(drop.rectTransform,Vector2.up*8,.52f,.06f+i*.029f,.19f,true);
                }
            }
            bool complete=life.Water>=GuildLife.CanalGoal;
            card.Space(12);
            TrimReward(card,3,GuildLife.CanalGoal+"라운드 돌파",life.Owned(3));
            card.Space(5);
            if(complete){
                BookAction(card,"CanalCard","이번 주 기념 엽서",ShowCanalCard);
                BookAction(card,"CanalWear","광장 장식 보기",()=>ReopenJournal(0),false);
            }
            else BookAction(card,"WorkCanal",profile.Trail==null?"원정 시작":"이어하기",()=>{
                ClosePlazaDialog();
                StartExpedition();
            });
        }
        void FestivalList(GuildPostcard card)
        {
            DateTime now=DateTime.Today;
            if(!profile.Village.Current(now)){
                BookNote(card,"Clock","기기 날짜가 기록보다 이릅니다. 날짜를 확인해 주세요.",84);
                return;
            }
            bool ranked=FestivalRun.Weekend(now);
            var header=card.Row("WeekendHeading",67);
            card.Line(header,"Title","최단 턴 도전",127,0,240,54,29,GuildPostcard.Night);
            card.Line(header,"When",ranked?"일요일 자정까지":"주말 기록 · 평일 연습",-193,0,248,49,23,GuildPostcard.Jade,TextAnchor.MiddleRight,1);
            card.More(Box(header,"How",-34,0,64,64,1),"FestivalHelp","주말 퍼즐",
                "장비와 시작판이 고정됩니다. 부활이나 일반 보상 없이 횟수 제한은 없습니다.\n\n토요일과 일요일에는 가장 적은 턴으로 끝낸 기록이 남습니다. 같은 주말에 세 곳을 완주하면 광장 장식을 얻습니다.");
            card.Space(9);
            FestivalCourses(card,now,true);
            TrimReward(card,4,"한 주말에 3곳 완주",profile.Village.Owned(4));
        }
    }
}
