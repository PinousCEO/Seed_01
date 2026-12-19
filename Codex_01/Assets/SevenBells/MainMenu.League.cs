using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;
using static SevenBells.GuildPostcard;
using UnityEngine.Networking;

namespace SevenBells
{
    [Serializable] internal sealed class LeagueRequest
    {
        public string token,team;
        public string[] records;
        public int week,pet;
        public bool gift;
    }
    public sealed partial class MainMenu
    {
        LeagueReply rankings;
        bool fetching;
        static string Argument(string key)
        {
            var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,key);
            return i<0 || i+1>=a.Length?"":a[i+1];
        }
        static string GuardianRewards=>$"피해 200마다 {GuildIcons.Stones} +2   ·   주간 최대 {GuildIcons.Stones} 10";
        void League(GuildPostcard c,TownBook t)
        {
            string url=Argument("-bellLeague"),team=Argument("-bellTeam");
            bool linked=Uri.TryCreate(url,UriKind.Absolute,out var uri) && (uri.Scheme=="https" || uri.Scheme=="http" && uri.IsLoopback)
                && team.Length>=4 && team.Length<=24;
            var top=c.Row("GuardianRecord",194);
            FrameScene(top,destinations[t.week%RaidCodex.Routes.Length],194,focusY:.91f);
            GuardianPicture(top,t.week%RaidCodex.Routes.Length,356,-4,185);
            c.Line(top,"Label","수호자 최고 피해",176,54,296,49,26,Color.white);
            c.Line(top,"Rating",t.raidBest>0?t.raidBest.ToString("N0"):"첫 도전",176,0,296,66,t.raidBest>0?48:37,Warm);
            for(int i=0;i<5;i++){
                var socket=Plate(top,"Milestone",49+i*48,-56,43,39,new Color32(15,29,49,201));
                var stone=Badge(socket,ShopIcon("SealStones"),0,0,37,.5f);
                if(i>=t.raidPaid)stone.color=new Color(.77f,.74f,.72f,.56f);
            }
            Chevron(c,top);
            Press(top,"GuardianPage",()=>OpenDesk(Desk.Trails));
            c.Space(17);
            var now=DateTime.Today;
            bool ranked=FestivalRun.Weekend(now);
            var head=c.Row("Courses",69);
            c.Line(head,"Title","주말 최단 기록",165,0,318,54,29,Night);
            c.Line(head,"When",ranked?"기록 도전":"평일 연습",-152,0,147,47,24,Jade,TextAnchor.MiddleRight,1);
            c.More(Box(head,"How",-32,0,64,64,1),"RecordHelp","도전 기록",
                "토요일과 일요일에는 각 던전을 가장 빨리 완주한 턴 수가 남습니다. 평일은 연습입니다.\n\n장비와 시작판이 고정됩니다. 부활이나 일반 보상이 없으며 도전 횟수에 제한은 없습니다.", "수호자전   ·   "+GuardianRewards);
            c.Space(9);
            FestivalCourses(c,now,false);
            if(rankings!=null && rankings.week==t.week){
                var r=rankings;
                c.Section("Canal","공동 수로 "+GuildPostcard.Progress(Math.Min(12,r.progress),12)+"   ·   조합원 "+GuildPostcard.Accent(r.users+"명"));
                BookNote(c,"Contributors","공동 토벌 피해 "+r.raid.ToString("N0")+"   ·   "+(r.rank>0?"내 순위 "+r.rank+"위":"기록 대기"));
                if(r.leaders?.Length>0)BookNote(c,"Rankings",string.Join("    ",r.leaders.Take(3).Select((score,i)=>(i+1)+"위 "+score.ToString("N0"))));
                if(r.weekend?.Length==3)BookNote(c,"Best","주말 최단 기록   "+string.Join("   ·   ",r.weekend.Select(n=>n>0?n+"턴":"―")));
                if(profile.HasAccess(JourneyFeature.Pets) && t.guestDay==t.day && t.guest>0)
                    BookNote(c,"Guest",GuildCollection.Data.pets[t.guest-1].name+" 지원 · 기본 원정의 빈자리에 오늘만 합류");
                if(!r.sent && r.users>1)BookAction(c,"Gift",$"조합원에게 보내기   ·   {GuildIcons.Stones} 1",()=>StartCoroutine(SendRecords(c,url,team,true)),false);
            }
            if(linked){
                BookNote(c,"Policy","동기화할 때만 임의 식별자, 조합 코드, 대표 펫과\n이번 주 도전 입력 기록을 서버에 보냅니다.",78);
                BookNote(c,"Reward",$"검증한 도전마다 수로 +1 · 함께 12회 달성 시 {GuildIcons.Keys} +1");
                BookAction(c,"Sync","이번 주 기록 동기화",()=>StartCoroutine(SendRecords(c,url,team,false)));
            }

            BookAction(c,"Raid","특별 도전",()=>OpenDesk(Desk.Trails));
        }
        void FestivalCourses(GuildPostcard c,DateTime now,bool journal)
        {
            bool ranked=FestivalRun.Weekend(now);
            var routes=c.Row("Times",248);
            for(int i=0;i<FestivalRun.Modes.Length;i++){
                int mode=FestivalRun.Modes[i],best=profile.Village.Score(mode);
                var box=Half(routes,(journal?"WeekendCourse":"TicketSlot")+mode,i,3);
                var run=new FestivalRun(mode,now);
                var rim=Plate(box,"Ticket",0,0,175,238,new Color32(215,195,161,255),.5f);
                var art=Box(rim,"Area",0,55,169,122,.5f);
                Scene(art,WatermillArt.DungeonPainting(mode,false),169,122,mode==8?.72f:.89f,.5f,false);
                var stage=Plate(art,"Stage",-40,39,81,37,new Color32(13,29,47,224),.5f);
                c.Words("Level",stage,run.Stage+"단계",22,Warm,TextAnchor.MiddleCenter);
                c.Line(box,"Name",DungeonChallenge.Name(mode),0,-32,170,52,23,GuildPostcard.Ink,TextAnchor.MiddleCenter,.5f);
                var mark=Plate(box,"Record",0,-85,169,62,best>0?Wine:Night,.5f);
                c.Line(mark,"Score",best>0?best+"턴":ranked?"도전  ›":"연습  ›",0,1,158,53,best>0?30:25,Warm,TextAnchor.MiddleCenter,.5f);
                Press(box,(journal?"Course":"RunWeekend")+mode,()=>{
                    if(leaving || !overlay || MenuTileWipe.Playing)return;
                    if(now!=DateTime.Today || !profile.Village.Current(now)){
                        if(journal)ReopenJournal(3,true);
                        else OpenDesk(Desk.League,"기기 날짜를 확인해 주세요");
                        return;
                    }
                    ClosePlazaDialog();leaving=true;
                    GameSfx.Play("Guild/depart",.53f);
                    StartCoroutine(Leave(mode,run.Stage,0,run));
                });
            }
            c.Space(14);
        }
        IEnumerator SendRecords(GuildPostcard card,string url,string team,bool gift)
        {
            if(fetching)yield break;
            fetching=true;
            var t=profile.Town;
            const string key="SevenBells.LocalLeague";
            string token=PlayerPrefs.GetString(key,"");
            if(token.Length!=32){token=Guid.NewGuid().ToString("N");PlayerPrefs.SetString(key,token);PlayerPrefs.Save();}
            var data=new LeagueRequest{token=token,team=team,gift=gift,pet=profile.PartyPets(0).Select(x=>x+1).FirstOrDefault(),week=t.week,records=t.records};
            using var req=new UnityWebRequest(url,"POST");
            req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(data)));
            req.downloadHandler=new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type","application/json");req.timeout=12;req.redirectLimit=0;
            try{yield return req.SendWebRequest();}
            finally{fetching=false;}
            if(!card)yield break;
            LeagueReply reply=null;
            if(req.result==UnityWebRequest.Result.Success)
                try{reply=JsonUtility.FromJson<LeagueReply>(req.downloadHandler.text);}catch(ArgumentException){}
            if(reply==null || reply.week!=profile.Town.week){OpenDesk(Desk.League,"동기화 실패 · 개인 기록은 유지됩니다");yield break;}
            rankings=reply;int before=profile.Stones;
            profile.ReceivePost(reply);
            OpenDesk(Desk.League,profile.Stones>before?$"선물 수령   {GuildIcons.Stones} +{profile.Stones-before:N0}":"이번 주 기록을 동기화했습니다");
        }
    }
}
