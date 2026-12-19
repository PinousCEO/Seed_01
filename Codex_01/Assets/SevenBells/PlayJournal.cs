using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using UnityEngine;

namespace SevenBells
{
    // Opt-in, on-device totals only. No user/device identifiers or network calls.
    internal static class PlayJournal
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
        }
        [Serializable] sealed class Book { public List<Day> days=new(); }
        static Book book;
        static bool initialized;
        static int shortageUid,previousMode=-1,previousStage;
        static double lostAt;
        static string ExportPath=>Path.Combine(Application.persistentDataPath,"SevenBells-Play.csv");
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
            book=null;initialized=true;shortageUid=0;previousMode=-1;
            PlayerPrefs.DeleteKey(Key);PlayerPrefs.Save();
            try{if(File.Exists(ExportPath))File.Delete(ExportPath);return true;}
            catch(Exception){return false;}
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
        internal static int ActiveDays=>Enabled?book.days.Count:0;
        internal static void Visit(){if(Current!=null)Flush();}
        static void Flush()
        {
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(book));
            PlayerPrefs.Save();
        }
        internal static void Update(Action<Day> change)
        {
            var day=Current;
            if(day==null)return;
            change(day);Flush();
        }
        internal static void Start(int mode,int stage)
        {
            if(mode<0 || mode>=ModeCount || !Enabled)return;
            Update(d=>{
                d.starts++;d.visits[mode]++;
                if(mode==0)d.attempts++;
                if(mode==previousMode && stage==previousStage && Time.realtimeSinceStartupAsDouble-lostAt<=60)d.fastRetries++;
            });
            previousMode=-1;
        }
        internal static void End(int mode,int stage,bool won,bool abandoned)
        {
            if(mode<0 || mode>=ModeCount || !Enabled)return;
            if(!won && !abandoned){lostAt=Time.realtimeSinceStartupAsDouble;previousMode=mode;previousStage=stage;}
            Update(d=>{if(won){d.wins++;d.clears[mode]++;}else if(abandoned)d.abandoned++;else d.losses++;});
        }
        internal static void Shortage(int uid){if(!Enabled)return;shortageUid=uid;Update(d=>d.shortages++);}
        internal static void Upgrade(int uid)
        {
            if(uid<=0 || !Enabled)return;
            bool afterHint=uid==shortageUid;
            if(afterHint)shortageUid=0;
            Update(d=>{d.gearUpgrades++;if(afterHint)d.upgrades++;});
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
            var csv=new StringBuilder("day,starts,wins,losses,abandoned,campaign,round3,retry60,hints,followed,shortages,upgrades,ordersReady,ordersClaimed,goldIn,goldOut,stonesIn,stonesOut,keysIn,keysOut");
            for(int i=0;i<ModeCount;i++)csv.Append($",start{i},win{i}");
            csv.Append(",campaignChapter,campaignRoom,lessons,lockedOpens,gearUpgrades,builds,weaponDraws,accessoryDraws,petDraws,bundles,adSummons,adDoubles");
            foreach(var d in book.days){
                csv.AppendLine();
                csv.Append(new DateTime(d.date*TimeSpan.TicksPerDay).ToString("yyyy-MM-dd"));
                csv.Append($",{d.starts},{d.wins},{d.losses},{d.abandoned},{d.attempts},{d.third},{d.fastRetries},{d.hints},{d.followed},{d.shortages},{d.upgrades},{d.ready},{d.claimed},{d.goldIn},{d.goldOut},{d.stonesIn},{d.stonesOut},{d.keysIn},{d.keysOut}");
                for(int i=0;i<ModeCount;i++)csv.Append($",{d.visits[i]},{d.clears[i]}");
                csv.Append($",{d.campaignChapter},{d.campaignRoom},{d.lessons},{d.lockedOpens},{d.gearUpgrades},{d.builds},{d.weaponDraws},{d.accessoryDraws},{d.petDraws},{d.bundles},{d.adSummons},{d.adDoubles}");
            }
            File.WriteAllText(ExportPath,csv.ToString(),Encoding.UTF8);
            return ExportPath;
        }
    }

    public sealed partial class MainMenu
    {
        string exportNotice;
        void PlayReport(GuildPostcard card)
        {
            var d=PlayJournal.Current;
            if(d==null){
                card.Section("About","이 기기에만 보관하는 플레이 통계");
                BookNote(card,"Explain","동의 후 전투·진도·재도전·힌트·길잡이 이용과\n재화·의뢰·강화·건설·소환·광고 보상 횟수를\n날짜별로 기록합니다.",112);
                BookNote(card,"Privacy","최근 28일만 보관하며 외부로 전송하지 않습니다.\n기록을 중지하면 통계와 내보낸 파일을 삭제합니다.",88);
                BookAction(card,"EnableRecords","동의하고 기록 시작",()=>{PlayJournal.Enable();exportNotice=null;ReopenJournal(4);});
            }else{
                card.Section("Today","오늘의 기록  ·  최근 28일 중 "+GuildPostcard.Accent(PlayJournal.ActiveDays+"일")+" 활동");
                BookNote(card,"TodayRuns",$"시작 {GuildPostcard.Accent(d.starts)}회     승리 {GuildPostcard.Accent(d.wins)}회     패배 {GuildPostcard.Accent(d.losses)}회     중단 {GuildPostcard.Accent(d.abandoned)}회");
                BookNote(card,"Retries",$"원정 3라운드 돌파 {GuildPostcard.Accent(d.third)}회   ·   {GuildIcons.Clock} {TownBook.Timer(60)} 내 재도전 {GuildPostcard.Accent(d.fastRetries)}회");
                BookNote(card,"Hints",$"힌트 활용 {GuildPostcard.Accent(d.followed)}회   ·   재료 안내 후 강화 {GuildPostcard.Accent(d.upgrades)}회");
                BookNote(card,"Growth",$"장비 강화 {GuildPostcard.Accent(d.gearUpgrades)}회   ·   건설 {GuildPostcard.Accent(d.builds)}회   ·   소환 {GuildPostcard.Accent(d.weaponDraws+d.accessoryDraws+d.petDraws)}회");
                string Change(long net)=>net>0?GuildPostcard.Accent("+"+net):net<0?GuildPostcard.Goal(net):"0";
                BookNote(card,"Money",$"{GuildIcons.Gold} {Change(d.goldIn-d.goldOut)}     {GuildIcons.Stones} {Change(d.stonesIn-d.stonesOut)}     {GuildIcons.Keys} {Change(d.keysIn-d.keysOut)}");
                BookAction(card,"ExportRecords","기기에 통계 저장  ·  CSV",()=>{
                    try{exportNotice=PlayJournal.Export();}
                    catch(Exception){exportNotice="저장할 공간이나 권한이 부족합니다.";}
                    ReopenJournal(4);
                });
                BookAction(card,"DisableRecords","기록 중지 및 통계 삭제",()=>{
                    ClosePlazaDialog();
                    var confirm=OpenMenuPostcard();
                    confirm.Space(15);confirm.Section("Confirm","기록을 중지할까요?");
                    BookNote(confirm,"Keep","플레이 통계와 CSV만 삭제합니다.\n원정 진도와 획득한 보상은 유지됩니다.",86);
                    BookAction(confirm,"EraseData","중지하고 삭제",()=>{
                        exportNotice=PlayJournal.Erase()?null:"CSV 파일이 열려 있어 삭제하지 못했습니다.";
                        ReopenJournal(4);
                    });
                    var back=confirm.Button(confirm.Row("Cancel",76),"CloseButton","취소",false);
                    back.onClick.AddListener(()=>ReopenJournal(4));
                    confirm.Finish(back);
                },false);
            }
            if(!string.IsNullOrEmpty(exportNotice))BookNote(card,"Notice",exportNotice,105);
        }
    }
}
