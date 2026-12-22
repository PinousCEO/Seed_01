using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class SevenBellsGame
    {
        Trip trip;
        bool resumed,choosingRoad,tripSettled;
        internal bool RankedRun=>Festival.Active || trip==Trip.Guardian;
        readonly System.Collections.Generic.List<int> recording=new();
        string originalKit;
        int tripPeriod;
        internal bool Excursion=>trip!=Trip.Ordinary;
        internal string TripTitle=>trip==Trip.Tower?"나선탑 "+Battle.Floor+"층":trip==Trip.Guardian?"주간 수호자":"오늘의 보물길";
        internal void PrepareTrip(ref int mode,ref int stage,ref int seed)
        {
            var t=profile.Town;
            tripPeriod=trip==Trip.Cache?t.day:t.week;
            if(trip==Trip.Cache)(mode,stage,seed)=BellBattle.TreasureRoute(t.day);
            if(trip==Trip.Guardian){seed=t.week*121;PreviousRecord=t.raidBest;}
            if(trip==Trip.Tower)seed=7817*t.NextFloor;
        }
        void RecordRoad()
        {
            if(Battle.Elite){Battle.EliteWins++;Battle.Forge+=10;}
            if(Battle.victory){profile.WriteTrail(null,false);return;}
            var next=Battle.Pack(originalKit,Haul,revived);
            Loot.Record(next);
            next.boosts=ConstructionHaul.Boost+(profile.Town.BoostNext?1:0);
            var prize=RegionalEncounter.Get(Battle.Region,Battle.room);
            next.gold+=System.Math.Min(prize.silver,int.MaxValue-profile.Gold);
            next.stones+=System.Math.Min(prize.stones,int.MaxValue-profile.Stones);
            next.keys+=System.Math.Min(prize.keys,int.MaxValue-profile.Keys);
            profile.WriteTrail(next,false);
        }
        void ContinueRoad(Camp c,bool reload)
        {
            if(reload)
            {
                Haul=new SupplyAmounts(c.gold,c.stones,c.keys);
                Loot.Restore(c);
                ConstructionHaul=new TownSupplies(boost:c.boosts);
                rewardedRoom=c.room;revived=c.revived;
            }
            if(!c.Fork || c.choice>0){BeginRoom(c);return;}
            choosingRoad=true;
            phase=Phase.Draft;
            hud.HoldCombat(true);
            var sheet=GuildPostcard.Open(hud.safeContent,roomTitle.font,"RoadChoice","Waystation");
            sheet.Header(court.regionalFields[Battle.Region],$"{Battle.Location}   ·   {c.room}라운드 돌파",c.Crossroads?"두 갈래 길":"수호자 앞 쉼터",GuildPostcard.Edition.Route,false);
            sheet.Space(16);
            var stats=sheet.Row("Gate",65);
            GuildPostcard.Plate(stats,"Track",131,0,246,14,new Color32(213,195,160,255));
            float health=246f*Battle.hp/Battle.HealthLimit;
            GuildPostcard.Plate(stats,"Current",8+health*.5f,0,health,14,GuildPostcard.Jade);
            sheet.Line(stats,"Health",Battle.hp+" / "+Battle.HealthLimit,345,0,155,52,26,GuildPostcard.Jade);
            sheet.Line(stats,"Wins","정예  "+Battle.EliteWins,-65,0,130,52,24,GuildPostcard.Wine,TextAnchor.MiddleRight,1);
            bool used=false;
            void Pick(int option){
                if(used)return;
                used=true;c.choice=option;profile.WriteTrail(c);
                sheet.gameObject.SetActive(false);Destroy(sheet.gameObject);
                choosingRoad=false;hud.HoldCombat(false);BeginRoom(c);
            }
            Button Option(string id,string art,string name,string benefit,string cost,int option){
                sheet.Space(14);
                var road=sheet.Row("Path"+option,192);
                var edge=GuildPostcard.Plate(road,"Frame",0,0,560,192,GuildPostcard.Night,.5f);
                var frame=UiKit.Rect("Background",edge);UiKit.Fill(frame,3);
                GuildPostcard.Scene(frame,GameContent.Load<Texture2D>("Watermill/GuildUI/"+art),554,186,.80f,.42f);
                var strip=GuildPostcard.Plate(road,"Preview",0,-59,553,65,new Color32(14,34,49,229),.5f);
                sheet.Line(road,"Route",name,192,cost.Length>0?56:40,340,60,38,Color.white);
                sheet.Line(strip,"Reward",benefit,256,0,468,57,27,GuildPostcard.Warm);
                sheet.Line(strip,"Arrow","›",-31,4,45,55,39,Color.white,TextAnchor.MiddleCenter,1);
                if(cost.Length>0){
                    var risk=GuildPostcard.Plate(road,"Risk",169,-1,300,42,new Color32(108,35,58,240));
                    sheet.Words("Enemies",risk,cost,21,Color.white,TextAnchor.MiddleCenter);
                }
                return GuildPostcard.Press(road,id,()=>Pick(option));
            }
            var safe=Option("SafeRoad",new[]{"Market","PetGarden","vault","Forge"}[c.Market],c.Site,c.Offer,"",1);
            if(c.Crossroads)Option("EliteRoad","belfry","정예의 길","승리 시 이번 원정 공격력 +10%","다음 방   적 체력 +35%   방어 +2",2);
            sheet.Finish(safe);
        }
        void BeginRoom(Camp c)
        {
            if(c!=null)Battle.LeaveCamp(c);
            court.Deploy(Battle);phase=Phase.Play;Render();archive.Record(Battle);archive.Present();
        }
    }
}
