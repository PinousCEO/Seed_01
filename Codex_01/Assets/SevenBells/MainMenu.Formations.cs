using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static SevenBells.GuildPostcard;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        int inheritPage,wishPage;
        void Pager(GuildPostcard c,string id,string title,UnityAction left,UnityAction right)
        {
            var row=c.Row(id,68);
            foreach(int dir in new[]{-1,1}){
                var node=UiKit.Rect("Edge",row);
                Anchor(node,new Vector2(.5f,.5f),new Vector2(dir*230,0),new Vector2(90,60));
                var button=c.Button(node,dir<0?id+"Prev":id+"Next",dir<0?"이전":"다음",false);
                button.onClick.AddListener(dir<0?left:right);
            }
            var name=c.Words("Heading",row,title,23,GuildPostcard.Ink,TextAnchor.MiddleCenter);
            UiKit.Place(name.rectTransform,Vector2.zero,Vector2.one,new Vector2(104,0),new Vector2(-104,0));
        }
        void PetCare(GuildPostcard c,TownBook t)
        {
            if(!profile.Pets.Contains(petChoice))return;
            int mode=petRoute;
            void Route(int step){
                const int routes=DungeonChallenge.Count+1;
                do petRoute=(petRoute+routes+step)%routes;
                while(petRoute!=0 && !profile.HasDungeon(petRoute));
                OpenDesk(Desk.Pets);
            }
            Pager(c,"PetRoute",mode==0?"기본 원정":DungeonChallenge.Name(mode),()=>Route(-1),()=>Route(1));
            bool follows=mode>0 && t.formation[mode*3]<0;
            var banner=c.Row("Roster",69);
            c.Line(banner,"Lead",follows?"원정과 동일":"출전할 자리 선택",156,0,310,53,26,Night);
            c.More(Box(banner,"Help",-35,0,70,67,1),"PartyHelp","펫 관리",
                "빈자리는 앞에서부터 채웁니다. 지원 펫은 첫 발동이 각각 1턴, 2턴 늦습니다. 5단계로 진화하면 발동 주기가 짧아집니다.\n\n펫을 5종 모을 때마다 성문 체력이 1 늘어납니다.");
            var row=c.Row("Team",134);
            for(int i=0;i<3;i++){
                int slot=i,id=t.formation[(follows?0:mode)*3+i]-1;
                var face=UiKit.Panel("PartyPet"+i,Half(row,"Slot",i,3),id==petChoice?GuildTheme.Slate:new Color32(233,225,207,255),10);
                UiKit.Fill(face.rectTransform);
                if(id>=0 && profile.Pets.Contains(id))Exhibit(face.transform,"Portrait",GuildCollection.Portrait(id),0,20,74);
                else c.Line(face.transform,"Plus","+",0,18,60,72,46,GuildPostcard.Jade,TextAnchor.MiddleCenter,.5f);
                var text=c.Words("Assign",face.transform,(i==0?"리더":"지원 "+i)+(id<0?"":id==petChoice?"  해제":"  교체"),22,id==petChoice?Warm:GuildPostcard.Ink,TextAnchor.MiddleCenter);
                UiKit.Place(text.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up*44);
                Click(face,()=>{if(profile.AssignPet(mode,id==petChoice?-1:petChoice,slot))OpenDesk(Desk.Pets,"출전 펫을 저장했습니다");});
            }
            c.Space(15);c.TearLine();
            var choice=profile.Companion(petChoice,t.formation[(follows?0:mode)*3]==petChoice+1);
            int rank=t.Rank(petChoice);
            var pet=c.Row("Training",84);
            c.Line(pet,"Name",choice.name,143,6,276,54,28,Night);
            c.Line(pet,"Period",choice.period+"턴",341,5,115,49,26,Jade);
            c.Line(pet,"Rank",rank==5?"진화 완료":"훈련 "+rank+"/5",474,5,159,47,24,Wine,TextAnchor.MiddleRight);
            c.Words("Active",c.Row("Effect",56),choice.AssistCaption,24,GuildPostcard.Jade,TextAnchor.MiddleCenter);
            if(rank<5){
                int cost=profile.TrainingCost(petChoice);
                BookAction(c,"TrainPet",(rank==4?"진화":"훈련")+$"   ·   {GuildIcons.StoneCost(cost,profile.Stones)}",
                    ()=>OpenDesk(Desk.Pets,WithCue(profile.TrainPet(petChoice),rank==4?"Guild/evolve":"Guild/train")?"훈련을 마쳤습니다":profile.Stones<cost?
                        $"{GuildIcons.LowStones} {cost-profile.Stones:N0} 부족":"훈련 조건을 확인하세요"),profile.Stones>=cost);
            }
            if(mode>0 && !follows)BookAction(c,"DefaultTeam","원정과 같은 펫 사용",()=>{profile.UseDefaultPets(mode);OpenDesk(Desk.Pets);},false);
        }
        void GearHeading(GuildPostcard c,GearItem g)
        {
            var title=c.Row("Heading",85);
            c.Line(title,"Title","장비 관리",166,0,316,67,38,Night);
            c.Line(title,"School",TownBook.Sets[TownBook.Set(g.id)]+" 세트",442,0,216,55,25,Jade,TextAnchor.MiddleRight);
            var row=c.Row("SelectedItem",151);
            Plate(row,"Case",0,0,556,143,Night,.5f);
            var face=GuildPostcardGraphic.Make("Fitting",row,GuildPostcardGraphic.Print.Setting,EquipmentCodex.TierColors[g.tier]);
            Pin(face.rectTransform,74,0,108,108);
            Badge(row,EquipmentIcon(g.id),74,0,86);
            c.Line(row,"Name",EquipmentCodex.Name(g.id),342,26,383,59,30,Color.white);
            c.Line(row,"Tier",EquipmentCodex.TierNames[g.tier]+"   +"+g.level,251,-28,204,47,25,GradeLettering(g.tier));
            c.Line(row,"State",g.locked?"잠김":profile.IsEquipped(g)?"착용 중":"보관 중",441,-28,174,47,24,Cream,TextAnchor.MiddleRight);
        }
        void ManageItem(GuildPostcard c)
        {
            var g=focus;
            if(g==null)return;
            BookNote(c,"LockRule","잠그면 합성과 강화 계승에서 제외됩니다");
            var actions=c.Row("GearActions",76);
            c.Button(Half(actions,"Hold",0),"GearLock",g.locked?"잠금 풀기":"잠그기",true).onClick.AddListener(()=>{profile.ToggleLock(g);GameSfx.Play("Guild/latch",.54f,g.locked?1f:1.14f);OpenDesk(Desk.Equipment,g.locked?"장비를 잠갔습니다":"잠금을 풀었습니다");});
            c.Button(Half(actions,"Lore",1),"SeeStory","장비 이야기",false).onClick.AddListener(()=>{ClosePlazaDialog();ShowItemStory(g);});
            c.Space(14);c.Section("Transfer","강화 계승");
            var targets=profile.Gear.Where(x=>profile.CanPass(g,x)).OrderByDescending(x=>x.tier).ThenBy(x=>x.uid).ToArray();
            if(targets.Length==0)BookNote(c,"NoHeir",g.locked?"잠금을 풀면 계승할 수 있습니다":"같은 부위에 계승할 수 있는 장비가 없습니다",64);
            else {
                int pages=(targets.Length+3)/4;
                inheritPage=Math.Min(pages-1,inheritPage);
                void To(int n){inheritPage=(inheritPage+n+pages)%pages;OpenDesk(Desk.Equipment);}
                if(pages>1)Pager(c,"Targets","받을 장비",()=>To(-1),()=>To(1));
                foreach(var target in targets.Skip(inheritPage*4).Take(4))
                    TileLabel(c,Half(c.Row("Candidate",85),"Gear",0,1),"Heir"+target.uid,EquipmentCodex.Name(target.id)+(profile.IsEquipped(target)?"  ·  착용 중":""),
                        EquipmentCodex.TierNames[target.tier]+"  +"+target.level+" → +"+g.level+"   ·   선택 후 확인",EquipmentIcon(target.id),()=>ConfirmPass(g,target));
            }
            BookAction(c,"Presets","장착 세트 저장 · 불러오기",()=>OpenDesk(Desk.Sets),false);
        }
        void ConfirmPass(GearItem g,GearItem to)
        {
            ClosePlazaDialog();
            var c=OpenMenuPostcard();
            c.Header(SummonFilm.Interior(tab==Page.Accessories?1:0),tab==Page.Accessories?"보석 세공소":"대장간","강화 수치 맞바꾸기",GuildPostcard.Edition.Route,false);
            c.Space(18);
            foreach(var item in new[]{g,to}){
                var row=c.Row("Swap",96);
                TileLabel(c,Half(row,"Item",0,1),"Preview"+item.uid,EquipmentCodex.Name(item.id),
                    EquipmentCodex.TierNames[item.tier]+"   +"+item.level+"  →  +"+(item==g?to:g).level,EquipmentIcon(item.id),null);
            }
            BookAction(c,"Transfer","계승하기",()=>OpenDesk(Desk.Equipment,profile.PassLevel(g,to)?"강화 수치를 교환했습니다":"장비 상태를 확인하세요"));
            c.Space(GuildPostcard.ActionGap);
            var cancel=c.Button(c.Row("Cancel",74),"CloseButton","취소",false);
            cancel.onClick.AddListener(()=>OpenDesk(Desk.Equipment));c.Finish(cancel);
        }
        void Sets(GuildPostcard c,TownBook t)
        {
            var setBonus=c.Row("SetBonus",79);
            Plate(setBonus,"Band",0,0,558,75,Night,.5f);
            c.Line(setBonus,"Pair","2개  체력 +2",128,0,225,52,25,Color.white,TextAnchor.MiddleCenter);
            c.Line(setBonus,"Full","4개  같은 색 기본탄 +15%",390,0,310,52,24,Warm,TextAnchor.MiddleCenter);
            var row=c.Row("Families",106);
            for(int i=0;i<5;i++){
                int count=profile.InSet(i);
                var slot=Half(row,"Family",i,5);
                Exhibit(slot,"Rune",WatermillArt.Rune(i),0,20,53);
                var note=c.Words("Worn",slot,TownBook.Sets[i]+" "+count,19,count>=2?GuildTheme.Berry:GuildPostcard.Ink,TextAnchor.MiddleCenter);
                UiKit.Place(note.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up*44);
            }
            c.Section("Presets","착용 장비");
            int slots=profile.AvailableSlots;
            var current=c.Row("Current",70);
            for(int j=0;j<slots;j++){
                var tile=Plate(current,"Socket",(j-(slots-1)*.5f)*55,0,51,53,new Color32(221,204,172,255),.5f);
                var equipped=profile.InSlot(j);
                if(equipped!=null)Badge(tile,EquipmentIcon(equipped.id),0,0,48,.5f);
            }
            c.Space(10);
            for(int i=0;i<3;i++){
                int n=i,offset=n*EquipmentCodex.Slots;
                bool used=t.outfit.Skip(offset).Take(EquipmentCodex.WeaponSlots).Any(v=>v>0);
                c.Space(8);
                var group=c.Row("Outfit",112);
                Plate(group,"Preset",0,0,556,109,new Color32(230,217,190,255),.5f);
                var label=Plate(group,"Number",42,0,55,58,used?Jade:Night);
                c.Words("Index",label,(n+1).ToString(),28,Warm,TextAnchor.MiddleCenter);
                var strip=Box(group,"Equipment",198,0,250,105);
                if(used){
                    for(int j=0;j<slots;j++){
                        var gear=profile.Gear.FirstOrDefault(x=>x.uid==t.outfit[offset+j]);
                        int column=j<EquipmentCodex.WeaponSlots?j:j-EquipmentCodex.WeaponSlots+1;
                        if(gear!=null)Badge(strip,EquipmentIcon(gear.id),24+column*48,slots==EquipmentCodex.WeaponSlots?0:j<EquipmentCodex.WeaponSlots?25:-25,46);
                    }
                }
                else c.Words("Empty",strip,"빈 슬롯",24,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                var save=c.Button(Box(group,"Write",used?380:441,0,used?104:190,76),"SaveSet"+n,"저장",false);
                bool confirm=false;
                save.onClick.AddListener(()=>{
                    if(used && !confirm){confirm=true;save.GetComponentInChildren<Text>().text="덮기";return;}
                    OpenDesk(Desk.Sets,profile.Preset(n,true)?"장착 세트를 저장했습니다":"장비가 필요합니다");
                });
                var read=c.Button(Box(group,"Read",495,0,108,76),"ApplySet"+n,"적용",true);
                read.gameObject.SetActive(used);
                read.interactable=used;read.onClick.AddListener(()=>OpenDesk(Desk.Sets,profile.Preset(n,false)?"저장한 장비를 착용했습니다":"장비를 찾지 못했습니다"));
            }
        }
        void Wishlist(GuildPostcard c,TownBook t)
        {
            int chosen=t.chosen-1,draws=t.draws-t.wishes*50;
            if(!profile.CanWish(chosen))chosen=-1;
            var progress=c.Row("Oath",147);
            Plate(progress,"Target",0,0,554,142,Night,.5f);
            Badge(progress,chosen>=0?EquipmentIcon(chosen):ShopIcon("ShopKey"),57,9,72);
            string quality=chosen>=0?TownBook.Sets[TownBook.Set(chosen)]+"  ·  "+
                EquipmentCodex.TierNames[Math.Max(EquipmentCodex.RareTier,EquipmentCodex.Definition(chosen).grade)]:"희귀 등급 이상";
            c.Line(progress,"WishItem",chosen>=0?EquipmentCodex.Name(chosen):"장비 선택",225,30,238,49,26,Color.white);
            c.Line(progress,"Tier",quality,225,-12,238,40,21,Warm);
            c.Line(progress,"Draws",draws+" / 50",417,10,130,55,30,Warm,TextAnchor.MiddleRight);
            Gauge(progress,draws,50,28,28,19);
            c.More(Box(progress,"How",-36,8,67,70,1),"WishHelp","50회 소환 보상",
                "장비와 장신구를 합쳐 50회 소환할 때마다 선택한 장비 한 점을 희귀 등급 이상으로 받습니다.\n\n기본 소환 확률은 그대로이며, 남은 횟수는 이월됩니다.");
            c.Space(12);
            if(chosen>=0 && draws>=50){
                BookAction(c,"GrantWish","선택한 장비 받기",()=>{
                    var item=profile.ClaimWish();
                    OpenDesk(Desk.Wishes,item!=null?"선택한 장비를 받았습니다":"수령 기록을 확인하세요");
                    if(item==null)return;
                    StartFlight("선택 장비 획득");
                    orderFlight.AddSideCounter(GuildPress.Origin(root),profile.Gear.Count-1,1,currentLocation.rectTransform,
                        EquipmentIcon(item.id),EquipmentCodex.Name(item.id));
                    orderFlight.Play();
                });
                c.Space(13);
            }
            var items=GuildCollection.Data.items.Where(x=>TownBook.Set(x.id)==sortFamily && profile.CanWish(x.id)).ToArray();
            void Family(int step){sortFamily=(sortFamily+step+5)%5;wishPage=0;OpenDesk(Desk.Wishes);}
            Pager(c,"SetFilter",TownBook.Sets[sortFamily]+" 세트",()=>Family(-1),()=>Family(1));
            int pages=(items.Length+7)/8;
            wishPage=Math.Min(pages-1,wishPage);
            RectTransform host=null;
            int index=0;
            foreach(var item in items.Skip(8*wishPage).Take(8)){
                if(index%2==0)host=c.Row("Stock",84);
                TileLabel(c,Half(host,"Slot",index++%2),"Wish"+item.id,item.name,EquipmentCodex.SlotNames[item.slot]+" · "+(t.history[item.id]==0?"미수집":"수집"),EquipmentIcon(item.id),()=>{profile.Wish(item.id);OpenDesk(Desk.Wishes);},chosen==item.id);
            }
            void PageTo(int step){wishPage=(wishPage+pages+step)%pages;OpenDesk(Desk.Wishes);}
            if(pages>1)Pager(c,"StockPage",(wishPage+1)+" / "+pages,()=>PageTo(-1),()=>PageTo(1));
        }
    }
}
