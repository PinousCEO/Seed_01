using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using UnityEngine;

namespace SevenBells
{
    // Opt-in, on-device totals only. No user/device identifiers or network calls.
    internal static partial class PlayJournal
    {
        const int ModeCount=13;
        const string Key="SevenBells.LocalSummary.v1";
        [Serializable] internal sealed class Day
        {
            public int date,starts,wins,losses,abandoned,attempts,third,fastRetries,hints,followed,shortages,upgrades,ready,claimed;
            public long goldIn,goldOut,stonesIn,stonesOut,keysIn,keysOut;
            public int campaignChapter,campaignRoom,lessons,lockedOpens,gearUpgrades,builds;
            public int weaponDraws,accessoryDraws,petDraws,bundles,adSummons,adDoubles;
            public int[] visits=new int[ModeCount],clears=new int[ModeCount];
            public int freshRuns,resumedRuns,freshThird,turns,chain3,invalidSwaps;
            public int gearEquips,jewelryEquips,unequips,autoEquips,merges,skillViews,rateViews;
            public int goldRoutes,stoneRoutes,routeEntries,routeUpgrades;
            public int firstStep,storySkipped,entryFailures;
            public int orderTracked,orderGoals,orderViewed,orderBlocked;
            public int lackGold,lackStones,lockedMaterials,compared,replaced,lackSingle,lackBundle;
            public int[] pages=new int[7];
            public List<Area> areas=new();
        }
        [Serializable] sealed class Book { public List<Day> days=new(); }
        static Book book;
        static bool initialized;
        static readonly Activity activity=new();
        static string ExportPath=>Path.Combine(Application.persistentDataPath,"SevenBells-Play.csv");
        static string RoomsPath=>Path.Combine(Application.persistentDataPath,"SevenBells-Rooms.csv");
        internal static string ReportPath=>Path.Combine(Application.persistentDataPath,"SevenBells-Play.html");
        internal static bool Enabled
        {
            get
            {
                if(!initialized){
                    initialized=true;
                    string raw=PlayerPrefs.GetString(Key,"");
                    if(raw.Length>0){
                        try{book=JsonUtility.FromJson<Book>(raw);}
                        catch(ArgumentException){book=null;}
                        if(book?.days==null || book.days.Any(d=>d==null || d.visits==null || d.clears==null))book=null;
                        else foreach(var day in book.days){
                            Array.Resize(ref day.visits,ModeCount);
                            Array.Resize(ref day.clears,ModeCount);
                            Array.Resize(ref day.pages,7);
                            day.areas??=new List<Area>();
                            day.areas.RemoveAll(a=>a==null || a.mode<0 || a.mode>=ModeCount || a.room<1);
                        }
                    }
                }
                return book!=null;
            }
        }
        internal static void Enable()
        {
            if(Enabled)return;
            book=new Book();
            Visit();
        }
        internal static bool Erase()
        {
            book=null;initialized=true;activity.Reset();
            PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();
            bool removed=true;
            foreach(string path in new[]{ExportPath,RoomsPath,ReportPath})
                try{File.Delete(path);}
                catch(IOException){removed=false;}
                catch(UnauthorizedAccessException){removed=false;}
            return removed;
        }
        static int Today=>(int)(DateTime.Today.Ticks/TimeSpan.TicksPerDay);
        internal static Day Current
        {
            get
            {
                if(!Enabled)return null;
                int now=Today;
                book.days.RemoveAll(d=>d.date<now-27 || d.date>now);
                if(book.days.Count==0 || book.days[book.days.Count-1].date!=now)book.days.Add(new Day{date=now});
                return book.days[book.days.Count-1];
            }
        }
        internal static Day[] Recent(int days)
        {
            if(Current==null)return Array.Empty<Day>();
            int since=Today-days+1;
            return book.days.Where(d=>d.date>=since).ToArray();
        }
        internal static void Visit(){if(Current!=null)Flush();}

        internal enum First { Guest=1,Files,Login,Story,StoryDone,Plaza,Battle,Move,Room1,Room2,Room3 }
        internal static readonly string[] FirstLabels={"","시작 선택","필수 파일 준비","게스트 로그인","웹툰 열기","웹툰 종료","광장 도착","첫 원정","첫 매치","1라운드 돌파","2라운드 돌파","3라운드 돌파"};
        // One opted-in first journey, attached to its original date even after a restart.
        // A later opt-in cannot create a missing first login or backfill earlier steps.
        internal static void Reach(First step,bool skipped=false)
        {
            if(!Enabled)return;
            var today=Current;
            var original=book.days.Find(d=>d.firstStep>0);
            if(original==null && step==First.Guest)original=today;
            if(original==null || (int)step!=original.firstStep+1)return;
            original.firstStep=(int)step;
            if(step==First.StoryDone && skipped)original.storySkipped=1;
            Flush();
        }
        internal static void EntryFailed()
        {
            if(Current==null)return;
            var first=book.days.Find(d=>d.firstStep>0 && d.firstStep<(int)First.Plaza);
            if(first!=null){first.entryFailures++;Flush();}
        }
        internal static void Orders(GuildOrders orders,bool viewed=false,bool blocked=false)
        {
            if(!Enabled || orders.DateMismatch)return;
            var d=Current;
            d.orderTracked=1;d.orderGoals=orders.Completed;
            d.ready=orders.Earned;d.claimed=orders.Paid;
            if(viewed && orders.Ready)d.orderViewed=orders.Earned;
            if(blocked)d.orderBlocked=orders.Earned;
            Flush();
        }
        internal static void Flush()
        {
            if(book==null)return;
            try{
                PlayerPrefs.SetString(Key,JsonUtility.ToJson(book));
                PlayerPrefs.Save();
            }catch(PlayerPrefsException){Debug.LogWarning("플레이 통계를 기기에 저장할 수 없습니다.");}
        }
        internal static void Update(Action<Day> change)
        {
            var day=Current;
            if(day==null)return;
            change(day);Flush();
        }
        internal static void Start(int mode,int stage,bool resumed,int route=0)
        {
            if(mode<0 || mode>=ModeCount || !Enabled)return;
            activity.Start(Current,mode,stage,resumed,Time.realtimeSinceStartupAsDouble,route);
            Flush();
        }
        internal static void End(int room,bool won,bool abandoned)
        {
            if(!Enabled)return;
            activity.End(Current,room,won,abandoned,Time.realtimeSinceStartupAsDouble);
            Flush();
        }
        internal static void RoomCleared(int room)
        {
            if(Enabled)activity.Clear(Current,room);
        }
        internal static void Shortage(int uid,int mode)
        {
            if(uid<=0 || !Enabled)return;
            activity.Shortage(Current,uid,mode);
            Flush();
        }
        internal static void Upgrade(int uid)
        {
            if(uid<=0 || !Enabled)return;
            activity.Upgrade(Current,uid);
            Flush();
        }
        internal static void Advance(int chapter,int room)
        {
            var d=Current;
            if(d==null || chapter<d.campaignChapter || chapter==d.campaignChapter && room<=d.campaignRoom)return;
            d.campaignChapter=chapter;
            d.campaignRoom=room;
            Flush();
        }
        internal static void Wallet(SupplyAmounts before,SupplyAmounts after)
        {
            if(!Enabled)return;
            var diff=after-before;
            if(diff.Gold==0 && diff.Stones==0 && diff.Keys==0)return;
            Update(d=>{
                d.goldIn+=Math.Max(0,diff.Gold);d.goldOut+=Math.Max(0,-diff.Gold);
                d.stonesIn+=Math.Max(0,diff.Stones);d.stonesOut+=Math.Max(0,-diff.Stones);
                d.keysIn+=Math.Max(0,diff.Keys);d.keysOut+=Math.Max(0,-diff.Keys);
            });
        }
        internal static string Export()
        {
            if(Current==null)return "";
            var template=Resources.Load<TextAsset>("PlayReport");
            if(!template || !template.text.Contains("/*PLAY_DATA*/[]"))throw new InvalidDataException("Missing PlayReport template");
            var rooms=new StringBuilder("day,mode,stage,room,passes,losses,leaves,retries,recovered,route");
            var csv=new StringBuilder("day,starts,wins,losses,abandoned,campaign,round3,retry60,hints,followed,shortages,upgrades,ordersReady,ordersClaimed,goldIn,goldOut,stonesIn,stonesOut,keysIn,keysOut");
            for(int i=0;i<ModeCount;i++)csv.Append($",start{i},win{i}");
            csv.Append(",campaignChapter,campaignRoom,lessons,lockedOpens,gearUpgrades,builds,weaponDraws,accessoryDraws,petDraws,bundles,adSummons,adDoubles");
            csv.Append(",freshRuns,resumedRuns,freshThird,turns,chain3,invalidSwaps,gearEquips,jewelryEquips,unequips,autoEquips,merges,skillViews,rateViews,goldRoutes,stoneRoutes,routeEntries,routeUpgrades");
            csv.Append(",gearViews,accessoryViews,petViews,plazaViews,dungeonViews,summonViews,shopViews");
            csv.Append(",firstStep,storySkipped,entryFailures,orderTracked,orderGoals,orderViewed,orderBlocked,lackGold,lackStones,lockedMaterials,compared,replaced,lackSingle,lackBundle");
            foreach(var d in book.days){
                csv.AppendLine();
                string date=new DateTime(d.date*TimeSpan.TicksPerDay).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
                csv.Append(date);
                csv.Append($",{d.starts},{d.wins},{d.losses},{d.abandoned},{d.attempts},{d.third},{d.fastRetries},{d.hints},{d.followed},{d.shortages},{d.upgrades},{d.ready},{d.claimed},{d.goldIn},{d.goldOut},{d.stonesIn},{d.stonesOut},{d.keysIn},{d.keysOut}");
                for(int i=0;i<ModeCount;i++)csv.Append($",{d.visits[i]},{d.clears[i]}");
                csv.Append($",{d.campaignChapter},{d.campaignRoom},{d.lessons},{d.lockedOpens},{d.gearUpgrades},{d.builds},{d.weaponDraws},{d.accessoryDraws},{d.petDraws},{d.bundles},{d.adSummons},{d.adDoubles}");
                csv.Append($",{d.freshRuns},{d.resumedRuns},{d.freshThird},{d.turns},{d.chain3},{d.invalidSwaps},{d.gearEquips},{d.jewelryEquips},{d.unequips},{d.autoEquips},{d.merges},{d.skillViews},{d.rateViews},{d.goldRoutes},{d.stoneRoutes},{d.routeEntries},{d.routeUpgrades}");
                foreach(int views in d.pages)csv.Append(',').Append(views);
                csv.Append($",{d.firstStep},{d.storySkipped},{d.entryFailures},{d.orderTracked},{d.orderGoals},{d.orderViewed},{d.orderBlocked},{d.lackGold},{d.lackStones},{d.lockedMaterials},{d.compared},{d.replaced},{d.lackSingle},{d.lackBundle}");
                foreach(var a in d.areas){
                    rooms.AppendLine();
                    rooms.Append($"{date},{a.mode},{a.stage},{a.room},{a.passes},{a.losses},{a.leaves},{a.retries},{a.recovered},{a.route}");
                }
            }
            File.WriteAllText(ExportPath,csv.ToString(),Encoding.UTF8);
            File.WriteAllText(RoomsPath,rooms.ToString(),Encoding.UTF8);
            string data=JsonUtility.ToJson(book).Replace("<","\\u003c");
            File.WriteAllText(ReportPath,template.text.Replace("/*PLAY_DATA*/[]",data+".days"),Encoding.UTF8);
            return ReportPath;
        }
    }

    public sealed partial class MainMenu
    {
        string exportNotice;
        int reportDays=7;

        void PlayReport(GuildPostcard card)
        {
            if(!PlayJournal.Enabled){
                card.Section("About","이 기기에만 보관하는 플레이 통계");
                BookNote(card,"Explain","동의하면 메뉴 방문, 전투·라운드 결과, 힌트,\n장비·소환·건설, 오늘 의뢰 현황과 재화 변동,\n광고 보상을 날짜별로 합산합니다.",118);
                BookNote(card,"Privacy","최근 28일만 보관하며 외부로 보내지 않습니다.\n기록을 중지하면 통계와 내보낸 파일을 삭제합니다.",88);
                BookAction(card,"EnableRecords","동의하고 기록 시작",()=>{PlayJournal.Enable();PlayJournal.Orders(profile.TodayOrders);exportNotice=null;ReopenJournal(4);});
                if(!string.IsNullOrEmpty(exportNotice)){
                    BookNote(card,"Notice",exportNotice,80);
                    BookAction(card,"RetryErase","파일 삭제 재시도",ClearReport,false);
                }
                return;
            }
            var days=PlayJournal.Recent(reportDays);
            var span=card.Row("Period",66);
            int[] periods={1,7,28};
            for(int i=0;i<periods.Length;i++){
                int period=periods[i];
                var area=UiKit.Rect("Period"+period,span);
                GuildPostcard.Column(area,i,periods.Length,10);
                var button=card.Button(area,"Days"+period,period==1?"오늘":"최근 "+period+"일",period==reportDays);
                button.onClick.AddListener(()=>{reportDays=period;ReopenJournal(4);});
            }
            card.Space(16);
            var band=GuildPostcard.Plate(card.Row("Results",108),"Totals",0,0,560,108,GuildPostcard.Night,.5f);
            void Count(int i,string title,int total){
                float x=i*140+70;
                card.Line(band,"Caption"+i,title,x,24,132,37,21,Cream,TextAnchor.MiddleCenter);
                card.Line(band,"Value"+i,total.ToString("N0"),x,-19,132,53,32,GuildPostcard.Warm,TextAnchor.MiddleCenter);
            }
            Count(0,"시작",days.Sum(d=>d.starts));Count(1,"승리",days.Sum(d=>d.wins));
            Count(2,"패배",days.Sum(d=>d.losses));Count(3,"중단",days.Sum(d=>d.abandoned));
            card.Space(10);
            var rooms=days.SelectMany(d=>d.areas).ToArray();
            void Ratio(string id,string label,int n,int total){
                var line=card.Row(id,66);
                card.Line(line,"Title",label,150,9,298,46,24,GuildPostcard.Ink);
                string value=total==0?"기록 없음":$"{n} / {total}    {100.0*n/total:0.#}%";
                card.Line(line,"Ratio",value,428,9,260,46,24,GuildPostcard.Jade,TextAnchor.MiddleRight);
                var track=UiKit.Panel("Track",line,new Color32(224,207,174,255),4);
                UiKit.Place(track.rectTransform,Vector2.zero,Vector2.right,Vector2.up*4,Vector2.up*12);
                if(n>0 && total>0){
                    var fill=UiKit.Panel("Progress",track.transform,GuildPostcard.Jade,4);
                    UiKit.Place(fill.rectTransform,Vector2.zero,new Vector2(Mathf.Clamp01((float)n/total),1),Vector2.zero,Vector2.zero);
                }
            }
            Ratio("Third","새 원정 3라운드 돌파",days.Sum(d=>d.freshThird),days.Sum(d=>d.freshRuns));
            Ratio("Retry","패배 후 60초 내 재도전",rooms.Sum(a=>a.retries),rooms.Sum(a=>a.losses));
            Ratio("Recovery","재도전한 라운드 돌파",rooms.Sum(a=>a.recovered),rooms.Sum(a=>a.retries));
            var hardest=rooms.Where(a=>a.mode==0 && a.losses>0).GroupBy(a=>(a.stage,a.room))
                .OrderByDescending(group=>group.Sum(a=>a.losses)).FirstOrDefault();
            card.Space(10);
            BookNote(card,"MostLosses",hardest==null?$"활동 {days.Length}일    ·    야영지 이어하기 {days.Sum(d=>d.resumedRuns)}회":
                $"원정 최다 패배    {hardest.Key.stage}장 {hardest.Key.room}라운드    ·    {hardest.Sum(a=>a.losses)}회",44);
            var initial=days.FirstOrDefault(d=>d.firstStep>0 && d.firstStep<PlayJournal.FirstLabels.Length);
            if(initial!=null)
                BookNote(card,"FirstVisit","첫 플레이  ·  "+PlayJournal.FirstLabels[initial.firstStep]+
                    (initial.firstStep<11?"까지 진행":" 완료")+(initial.storySkipped==1?"  ·  웹툰 건너뜀":""),43);
            BookNote(card,"OrderProgress",$"일일 보상  {days.Sum(d=>d.claimed)} / {days.Sum(d=>d.ready)}단계 수령    ·    강화 재료 부족 {days.Sum(d=>d.lackGold+d.lackStones)}건",42);
            BookNote(card,"Growth",$"힌트 활용 {days.Sum(d=>d.followed)}회     강화 {days.Sum(d=>d.gearUpgrades)}회     건설 {days.Sum(d=>d.builds)}회     소환 {days.Sum(d=>d.weaponDraws+d.accessoryDraws+d.petDraws)}회",42);
            string Change(long net)=>net>0?GuildPostcard.Accent("+"+net):net<0?GuildPostcard.Goal(net):"0";
            BookNote(card,"Money",$"{GuildIcons.Gold} {Change(days.Sum(d=>d.goldIn-d.goldOut))}     {GuildIcons.Stones} {Change(days.Sum(d=>d.stonesIn-d.stonesOut))}     {GuildIcons.Keys} {Change(days.Sum(d=>d.keysIn-d.keysOut))}");
            BookAction(card,"ExportRecords","28일 분석 보고서 저장  ·  HTML과 CSV",()=>{
                try{exportNotice=PlayJournal.Export();}
                catch(Exception){exportNotice="저장 공간이나 파일 사용 여부를 확인해 주세요.";}
                ReopenJournal(4);
            });
            if(exportNotice==PlayJournal.ReportPath){
#if UNITY_STANDALONE || UNITY_EDITOR
                BookAction(card,"OpenReport","저장한 보고서 열기",()=>Application.OpenURL(new Uri(PlayJournal.ReportPath).AbsoluteUri),false);
#else
                BookNote(card,"Notice",exportNotice,98);
#endif
            }
            else if(!string.IsNullOrEmpty(exportNotice))BookNote(card,"Notice",exportNotice,56);
            BookAction(card,"DisableRecords","기록 중지 및 통계 삭제",()=>{
                ClosePlazaDialog();
                var confirm=OpenMenuPostcard();
                confirm.Space(15);confirm.Section("Confirm","기록을 중지할까요?");
                BookNote(confirm,"Keep","플레이 통계와 이 기기에 내보낸 보고서를 삭제합니다.\n원정 진도와 획득한 보상은 유지됩니다.",86);
                BookAction(confirm,"EraseData","중지하고 삭제",ClearReport);
                var back=confirm.Button(confirm.Row("Cancel",74),"CloseButton","취소",false);
                back.onClick.AddListener(()=>ReopenJournal(4));
                confirm.Finish(back);
            },false);
        }

        void ClearReport()
        {
            exportNotice=PlayJournal.Erase()?null:"일부 파일을 삭제하지 못했습니다. 파일을 닫고 다시 시도하세요.";
            ReopenJournal(4);
        }
    }
}
