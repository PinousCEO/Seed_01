using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        // One destination and three related tools per tab. Stay on the chosen tab on return.
        int townTab;
        static readonly Desk[][] Shelves={
            new[]{Desk.Trails,Desk.Dispatches,Desk.Almanac,Desk.League},
            new[]{Desk.Mill,Desk.Dock,Desk.Studies,Desk.Collect}
        };
        static Texture Painting(string id)=>GameContent.Load<Texture2D>("Watermill/GuildUI/"+id);
        static RectTransform Box(Transform parent,string id,float x,float y,float w,float h,float u=0){
            var r=UiKit.Rect(id,parent);Pin(r,x,y,w,h,u);return r;
        }
        static void Counter(Transform slot,int count,float x,float y,float size=41)
        {
            if(count<=0)return;
            var dot=GuildPostcardGraphic.Make("Alert",slot,GuildPostcardGraphic.Print.Bubble);
            Pin(dot.rectTransform,x,y,size,size,1);
            float stagger=Mathf.Repeat(Mathf.Abs(slot.localPosition.y)*.004f,1.6f);
            GuildMotion.Attention(dot.rectTransform,.8f+stagger,4.65f);
            var number=UiKit.Label("Ready",dot.transform,UiKit.SemiBold,Mathf.RoundToInt(size*(count>9?.49f:.58f)),Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Fill(number.rectTransform);
            number.alignByGeometry=true;number.text=count.ToString();number.raycastTarget=false;
        }
        JourneyFeature? LockedDesk(Desk d) => DeskGate(d) is JourneyFeature gate && !profile.HasAccess(gate)?gate:null;
        int Pending(TownBook t,Desk d) => LockedDesk(d)!=null ? 0 : d switch {
            Desk.Dispatches=>Enumerable.Range(0,3).Count(i=>(t.weeklyMask&(1<<i))==0 && t.WeekProgress(i)>=TownBook.WeekTargets[i]),
            Desk.Gift=>Enumerable.Range(0,7).Count(i=>(t.seasonMask&(1<<i))==0 && t.seasonXP>=10*(i+1)),
            Desk.Collect=>Enumerable.Range(0,7).Count(i=>(t.medals&(1<<i))==0 && t.history.Sum()>=TownBook.MedalTargets[i]),
            Desk.Dock=>(t.Ready?1:0)+(t.MillGold>0?1:0),
            _=>0
        };
        static void Chevron(GuildPostcard c,RectTransform row)
        {
            var tag=Plate(row,"Go", -36,0,52,60,new Color32(17,37,51,202),1);
            c.Words("Arrow",tag,"›",42,WatermillArt.Cream,TextAnchor.MiddleCenter);
        }
        static RawImage FrameScene(RectTransform row,Texture art,float height,float bias=.82f,float focusY=.49f)
        {
            var rim=UiKit.Panel("Frame",row,new Color32(133,102,63,255),12);
            UiKit.Fill(rim.rectTransform);
            var photo=UiKit.Rect("Painting",rim.transform);UiKit.Fill(photo,3);
            return Scene(photo,art,554,height-6,bias,focusY);
        }
        void Center(GuildPostcard c,TownBook t)
        {
            var tabs=c.Row("Categories",76);
            string[] names={"도전","마을"};
            for(int i=0;i<Shelves.Length;i++){
                int n=i;bool on=townTab==i;
                var slot=Half(tabs,"Tab",i);
                var face=UiKit.Panel("TownTab"+i,slot,on?GuildPostcard.Night:new Color32(231,219,193,255),18);
                UiKit.Fill(face.rectTransform);
                var label=c.Words("Name",face.transform,names[i],29,on?GuildPostcard.Warm:GuildPostcard.Ink,TextAnchor.MiddleCenter);
                label.alignByGeometry=true;
                if(on)foreach(int side in new[]{-1,1}){
                    var shine=GuildPostcardGraphic.Make("Star",face.transform,GuildPostcardGraphic.Print.Spark,Warm);
                    Pin(shine.rectTransform,side*52,0,16,16,.5f);
                }
                else Counter(face.transform,Shelves[i].Sum(d=>Pending(t,d)),-28,10);
                Click(face,()=>{if(townTab!=n){townTab=n;OpenDesk(Desk.Center);}});
            }
            c.Space(17);
            var group=Shelves[townTab];
            var hero=c.Row("Featured",218);
            if(townTab==0)FrameScene(hero,Painting("belfry"),218);
            else
            {
                var ground=FrameScene(hero,PlazaVillage.River,218,.5f,.52f);
                PlazaPortrait(hero,t,180,ground);
            }
            bool blocked=LockedDesk(group[0])!=null;
            var heading=blocked?LockedCaption(hero,10):hero;
            if(blocked)LockBadge(heading,new Vector2(1,.5f),new Vector2(-60,0),1.75f);
            c.Line(heading,"Title",Titles[(int)group[0]],184,31,306,70,42,Color.white);
            string hint=blocked?"이용 불가"
                :townTab==0 && !profile.HasAccess(JourneyFeature.Tower)?"주간 수호자 · 오늘의 보물길"
                :townTab==0?(t.tower>=BellBattle.Summit?"나선탑 완주":"나선탑  "+t.NextFloor+"층")
                :t.Working(TownBook.Plaza)?(t.plazaLevel==0?"광장 건설 중":"광장 증축 중")
                :t.plazaLevel==0?"광장 짓기  ·  무료":"광장 Lv."+t.plazaLevel+"   ·   시설 "+t.BuiltCount+" / "+TownBook.Plaza;
            c.Line(heading,"Level",hint,184,-32,302,50,27,GuildPostcard.Warm);
            if(!blocked)Chevron(c,hero);
            Press(hero,"Desk"+group[0],()=>{
                if(LockedDesk(group[0]) is JourneyFeature gate){ShowLocked(gate,blocked?heading:null);return;}
                OpenDesk(group[0]);
            });
            c.Space(18);
            var row=c.Row("Shortcuts",145);
            for(int i=1;i<4;i++){
                var d=group[i];var slot=Half(row,"Shortcut",i-1,3);
                if(i>1){
                    var edge=UiKit.Panel("Separator",slot,new Color32(185,159,119,108),0);
                    Pin(edge.rectTransform,-7,0,1.5f,93);
                }
                var art=d switch {
                    Desk.Dispatches=>ShopIcon("SupplyPass"),Desk.League=>null,
                    Desk.Dock=>ShopIcon("CoinStack"),Desk.Studies=>WatermillArt.Rune(2),Desk.Collect=>EquipmentIcon(2),
                    _=>null
                };
                if(d==Desk.Almanac){
                    var book=GuildPostcardGraphic.Make("Guide",slot,GuildPostcardGraphic.Print.Guide);
                    Pin(book.rectTransform,0,22,64,68,.5f);
                    book.rectTransform.localRotation=Quaternion.Euler(0,0,9);
                }
                else if(d==Desk.League){
                    var trophy=GuildPostcardGraphic.Make("RecordCup",slot,GuildPostcardGraphic.Print.Cup);
                    Pin(trophy.rectTransform,0,22,70,70,.5f);
                }
                else Badge(slot,art,0,22,67,.5f);
                bool locked=LockedDesk(d)!=null;
                if(locked){
                    var veil=UiKit.Panel("EntryBlocked",slot,GateShade,11);
                    UiKit.Fill(veil.rectTransform);
                    LockBadge(slot,Middle,new Vector2(0,22),1.6f);
                }
                c.Line(slot,"Name",Titles[(int)d],0,-37,163,46,24,locked?Cream:GuildPostcard.Night,TextAnchor.MiddleCenter,.5f);
                Counter(slot,Pending(t,d),-48,43,34);
                Press(slot,"Desk"+d,()=>OpenDesk(d));
                GuildMotion.Enter(slot,Vector2.down*13,.88f,.055f+i*.034f,.236f,true);
            }
            if(StoreBridge.Ready && townTab==1 && profile.HasAccess(JourneyFeature.Summon))
                BookAction(c,"ShopPass","장식·편의 상품  ·  구매 복원",()=>OpenDesk(Desk.Pass),false);
        }
        void Trips(GuildPostcard c,TownBook t)
        {
            int floor=t.NextFloor,rule=(floor-1)%5,region=t.week%RaidCodex.Routes.Length;
            bool done=t.tower>=BellBattle.Summit;
            int day=t.day;
            var cache=BellBattle.TreasureRoute(day);
            int routeIndex=0;
            void Entry(Trip trip,string id,Texture illustration,string title,string condition,string amount,string help,string reward)
            {
                var r=c.Row("Route",197);
                GuildMotion.Row(r,routeIndex++,.035f);
                FrameScene(r,illustration,197,.92f,trip==Trip.Guardian?.91f:.49f);
                if(trip==Trip.Guardian)GuardianPicture(r,region,355,-5,187);
                if(profile.TripGate(trip) is JourneyFeature gate && !profile.HasAccess(gate)){
                    var caption=LockedCaption(r,10);
                    c.Line(caption,"Title",title,198,0,346,59,34,Color.white);
                    LockBadge(caption,new Vector2(1,.5f),new Vector2(-150,0),1.35f);
                    c.Line(caption,"Unavailable","입장 불가",-74,0,108,49,23,Warm,TextAnchor.MiddleCenter,1);
                    Press(r,id,()=>{
                        if(trip==Trip.Cache && profile.Town.day!=day){OpenDesk(Desk.Trails);return;}
                        ShowLocked(gate,caption);
                    });
                    return;
                }
                c.Line(r,"Title",title,171,45,292,59,36,Color.white);
                c.Line(r,"Rule",condition,177,-5,303,42,23,WatermillArt.Cream);
                var loot=Plate(r,"Loot",137,-57,228,49,new Color32(13,27,47,213));
                c.Line(loot,"Payout",amount,0,0,208,42,24,GuildPostcard.Warm,TextAnchor.MiddleCenter,.5f);
                Chevron(c,r);
                Press(r,id,()=>{
                    if(trip==Trip.Cache && profile.Town.day!=day){OpenDesk(Desk.Trails);return;}
                    SetOut(trip);
                });
                c.More(Box(r,"Info", -39,63,73,69,1),"Rules"+id,title,help,reward);
            }
            Entry(Trip.Tower,"EnterTower",Painting("belfry"),"나선탑  "+floor+"층",BellBattle.Trials[rule],
                done?"정상 연습":$"{GuildIcons.Gold} +{25+Math.Min(75,floor)}"+(floor%5==0?$"  ·  {GuildIcons.Keys} +1":""),
                BellBattle.Edicts[rule]+"\n\n첫 돌파 보상은 한 번만 지급됩니다.",$"총 {BellBattle.Summit}층   ·   5층마다 {GuildIcons.Keys} +1");
            c.Space(14);
            Entry(Trip.Guardian,"EnterRaid",destinations[region],"주간 수호자","20턴   ·   약점 +75%",
                t.raidPaid>=5?$"{GuildIcons.Stones} 수령 완료":$"최대 {GuildIcons.Stones} +{10-2*t.raidPaid}",
                "같은 장비와 시작판으로 경쟁합니다.\n두 턴마다 옮겨 가는 빛나는 열에서 기본탄을 쏘세요.\n\n최고 피해 "+t.raidBest.ToString("N0"),GuardianRewards);
            c.Space(14);
            Entry(Trip.Cache,"EnterCache",WatermillArt.DungeonPainting(cache.mode,false),"오늘의 보물길",
                DungeonChallenge.Name(cache.mode)+"  "+cache.stage+"단계",
                t.treasure==0?$"{GuildIcons.Keys} +1  ·  {GuildIcons.Star} +3":"연습","오늘의 보물길은 매일 바뀝니다. 첫 완주 후에는 연습할 수 있습니다.",
                $"하루 첫 완주   {GuildIcons.Keys} +1   ·   {GuildIcons.Star} +3");
        }
        void GuardianPicture(RectTransform p,int region,float x,float y,float size)
        {
            int id=5*region+3;
            var portrait=UiKit.Rect("Guardian",p).gameObject.AddComponent<RawImage>();
            portrait.texture=WatermillArt.Specimen(id,encounterArt[id].mainTexture);
            portrait.raycastTarget=false;
            float ratio=(float)portrait.texture.width/portrait.texture.height;
            Pin(portrait.rectTransform,x,y,Mathf.Min(size,size*ratio),Mathf.Min(size,size/ratio));
        }
    }
}
