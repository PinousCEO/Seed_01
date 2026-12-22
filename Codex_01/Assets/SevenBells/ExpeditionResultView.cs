using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    internal static class ExpeditionResultView
    {
        internal static string UpgradePlan(ExpeditionProfile save,GearItem g,int mode,int stage)
        {
            if(g==null || g.level>=EquipmentCodex.LevelCap(g.tier))return "";
            if(save.CanUpgrade(g))return "재료 준비 완료  ·  강화할 수 있어요";
            int material=save.Shortfall(g,mode)>0?mode:save.MaterialRoute(g);
            string amount=(material==1?GuildIcons.LowGold:GuildIcons.LowStones)+" "+save.Shortfall(g,material)+" 부족";
            if(!save.HasDungeon(material))return amount+"  ·  "+JourneyGuide.Condition(JourneyGuide.Dungeon(material));
            if(material!=mode)return amount+"  ·  "+DungeonChallenge.Name(material)+"에서 획득";
            if(!save.DungeonStageOpen(mode,stage))return amount+"  ·  이전 단계 돌파 필요";
            return amount+"  ·  "+stage+"단계 "+save.UpgradeRuns(g,mode,stage)+"회"+(mode==1?" 이내":"")+"  (기본 보상)";
        }
        internal static Texture Destination(SevenBellsGame game) => game.Battle.Dungeon > 0
            ? WatermillArt.DungeonPainting(game.Battle.Dungeon, false)
            : game.court.regionalFields[game.Battle.Region];

        static string Place(BellBattle b) => b.Dungeon > 0
            ? DungeonChallenge.Name(b.Dungeon) + "  ·  총 " + DungeonChallenge.Limit(b.Dungeon) + "단계"
            : b.Location;

        internal static void Show(SevenBellsGame game, bool firstClear)
        {
            game.ReportOutcome(false);
            var b = game.Battle;
            var card = GuildPostcard.Open(game.hud.safeContent, game.roomTitle.font, "ExpeditionResult", "Return");
            var edition = firstClear ? GuildPostcard.Edition.FirstClear :
                b.victory ? GuildPostcard.Edition.Victory : GuildPostcard.Edition.Defeat;
            string title = firstClear ? $"{b.Region+1}장 첫 돌파" : b.victory ? "원정 돌파" : "성문 함락";
            if (b.Dungeon > 0) title = b.DungeonStage + (b.victory ? "단계 돌파" : "단계 · 성문 함락");
            if(game.Festival.Active)title=(game.Festival.Ranked?"주말 도전":"주중 연습")+"  ·  "+b.ExpeditionTurn+"턴";
            if(game.Excursion)title=game.TripTitle+(b.victory?" 완주":" 종료");
            card.Header(Destination(game), game.Excursion || game.Festival.Active?b.Location:Place(b), title, edition, b.Dungeon > 0);
            card.Space(12);
            if (b.Dungeon > 0)
            {
                card.Space(10);
                var goal = card.Row("RoomObjective", 50);
                var band = UiKit.Panel("Tint", goal, b.victory ? new Color32(220,229,210,255) : new Color32(227,219,214,255), 5);
                UiKit.Fill(band.rectTransform);
                var caption = card.Words("Label", goal, "라운드 목표", 21, GuildPostcard.Muted);
                UiKit.Place(caption.rectTransform, Vector2.zero, Vector2.up, new Vector2(16,0), new Vector2(149,0));
                var progress = card.Words("Progress", goal, b.RoomProgress, 24, GuildPostcard.Ink, TextAnchor.MiddleRight);
                UiKit.Place(progress.rectTransform, Vector2.zero, Vector2.one, new Vector2(153,0), new Vector2(-16,0));
            }
            if (!b.victory)
            {
                string tip = b.Dungeon switch
                {
                    1 => "금화 바로 아래의 보석부터 지워 보세요.",
                    2 => "각인이 새겨진 보석을 다시 맞춰 보세요.",
                    Belfry.Mode when b.FinalRound => "보스 방에서도 종을 한 번 울려야 해요.",
                    Belfry.Mode => "사슬 바로 옆에서 보석을 맞춰 보세요.",
                    WorkshopDungeon.Lockyard when b.DungeonStage<3 => "두 겹 바위 옆에서 두 번 맞춰 보세요.",
                    WorkshopDungeon.Lockyard => "금빛 홈이 있는 쪽에서 먼저 바위를 깨세요.",
                    WorkshopDungeon.Glasshouse => "두꺼운 얼음 옆에선 4개를 맞춰 보세요.",
                    WorkshopDungeon.Lampworks when b.Workshop.NeedsLargeLamp => "구슬 넷이 어렵다면 셋씩 합쳐 불씨를 모으세요.",
                    WorkshopDungeon.Lampworks => "유리구슬 셋을 합치면 보호막이 생겨요.",
                    WorkshopDungeon.Garden => "젖은 칸을 포함해 맞추면 물길이 길어져요.",
                    WorkshopDungeon.Ferry => "회전 직후 맞추면 선두 적을 밀어내요.",
                    _ => "성문에 가까운 적과 같은 열에서 맞춰 보세요."
                };
                if(b.Dungeon==0){
                    var hit=b.enemyActions.FindLast(a=>a.action==BellBattle.ActionKind.Attack && a.hpLost>0);
                    if(hit.hpLost>0)tip=$"{hit.from%BellBattle.Columns+1}열을 먼저 지켜 보세요.";
                }
                card.Words("RetryTip", card.Row("Advice", 52), tip, 22, GuildPostcard.Ink, TextAnchor.MiddleCenter);
                if(game.RetryFromCamp)
                    card.Words("SavedCamp",card.Row("Checkpoint",46),
                        $"장비와 증강을 유지하고 {b.Region+1}장 {b.room}라운드부터 다시 시작합니다.",
                        22,GuildPostcard.Jade,TextAnchor.MiddleCenter);
            }
            card.Space(14);
            var paid = game.PaidSupplies;
            SupplyReceipt receipt = null;
            if (game.Festival.Active)
            {
                string result = !game.Festival.Ranked ? "연습전  ·  토요일부터 기록에 도전하세요" :
                    !b.victory ? "성문 함락  ·  횟수 제한 없이 재도전할 수 있어요" :
                    game.NewRecord ? game.PreviousRecord>0 ? $"개인 기록 경신  ·  {game.PreviousRecord-b.ExpeditionTurn}턴 단축" : "이번 주 첫 완주" :
                    game.PreviousRecord>0 ? $"개인 최고 {game.PreviousRecord}턴" : "이번 주 기록 기간이 끝났어요";
                card.Words("FestivalScore",card.Row("Score",58),result,24,GuildPostcard.Ink,TextAnchor.MiddleCenter);
            }
            else if (paid.Any)
            {
                if(game.RetryFromCamp)
                    card.Words("AlreadyPaid",card.Row("PaidSummary",38),"이번 원정에서 이미 받은 보상",
                        21,GuildPostcard.Muted,TextAnchor.MiddleCenter);
                // The reward art is the focus of the receipt.
                receipt = SupplyReceipt.Draw(card, "EarnedSupplies", paid);
                if(b.victory)receipt.Celebrate(default,paid);
            }
            else if (b.InBelfry && b.victory && !game.BelfryPaid)
                card.Words("EmptyReward",card.Row("Rewards",42),"오늘의 종탑 보상 수령 완료",23,GuildPostcard.Muted,TextAnchor.MiddleCenter);
            if(game.Loot.Any)ShowLoot(card,game);
            card.Materials(game.ConstructionHaul);
            if(game.Excursion){
                string note=b.TripMode switch {
                    Trip.Guardian when game.CurrentSave.Town.week==game.RunPeriod =>
                        (b.Points>game.PreviousRecord?"개인 기록 경신":"이번 주 최고 "+game.CurrentSave.Town.raidBest.ToString("N0"))+
                        (game.CurrentSave.Town.raidPaid==5?"  ·  주간 보상 모두 획득":"  ·  다음 보상까지 피해 "+((game.CurrentSave.Town.raidPaid+1)*200-game.CurrentSave.Town.raidBest)),
                    Trip.Guardian => "이번 주 기록 기간이 끝났습니다",
                    Trip.Tower when b.victory && b.Floor==BellBattle.Summit=>"나선탑 정상 도달!",
                    Trip.Tower when b.victory=>$"{b.Floor+1}층   ·   {BellBattle.Trials[b.Floor%5]}",
                    Trip.Cache when b.victory && !paid.Any =>"연습 종료  ·  내일 새 보물길이 열립니다",
                    _=>""
                };
                if(note.Length>0)card.Words("JourneyNote",card.Row("Summary",50),note,22,GuildTheme.Berry,TextAnchor.MiddleCenter);
            }
            card.Space(12);
            var ribbon=card.Row("RunStats",76);
            var plate=GuildPostcard.Plate(ribbon,"Score",0,0,560,76,GuildPostcard.Night,.5f);
            card.Line(plate,"DamageTitle","총 피해",63,1,90,42,24,Color.white);
            card.Line(plate,"Damage",b.Points.ToString("N0"),197,1,162,54,35,GuildPostcard.Warm);
            card.Line(plate,"Best",b.PeakChain+"연쇄",338,1,100,44,25,Color.white,TextAnchor.MiddleCenter);
            GuildPostcard.Plate(plate,"Cut",399,0,2,36,new Color32(225,231,224,90));
            card.Line(plate,"See","상세  ›",-81,1,130,52,26,GuildPostcard.Warm,TextAnchor.MiddleCenter,1);
            // Keep every receipt action behind the report or a pending rewarded ad inert.
            var controls = card.Sheet.gameObject.AddComponent<CanvasGroup>();
            GuildPostcard.Press(ribbon,"DetailStats",()=>Report(card,b,game.hud,controls));
            card.Space(10);
            if (firstClear) Unlocks(card, game);
            void Notice(string id,string message) => card.Words(id,card.Row(id+"Row",42),message,22,GuildTheme.Berry,TextAnchor.MiddleCenter);
            if(firstClear && b.Region<3) Notice("Restored",GuildLife.Landmarks[b.Region]+" 복원  ·  광장에서 확인하세요");
            if(game.NewStamp)Notice("NewStamp",$"{DungeonChallenge.Name(b.Dungeon)} 도장 획득  ·  {game.Profile.Stamps}/{DungeonChallenge.Count}");
            if(game.FinishedCanal)Notice("CanalDone","수로 복구 완료  ·  물빛 은실 장식 개방");
            if (!game.Festival.Active && !game.Excursion && game.CurrentSave.TodayOrders.Ready)
            {
                var notice=card.Row("OrderNotice",52);
                GuildPostcard.Badge(notice,WatermillArt.Get("GuildUI/SupplyPass"),-88,0,47,.5f);
                card.Line(notice,"OrderReady","일일 의뢰 달성",25,0,178,48,24,GuildPostcard.Jade,TextAnchor.MiddleCenter,.5f);
            }
            Button watch = null;
            if (game.CanDoubleHaul)
            {
                card.Space(4);
                watch = card.RewardCoupon(card.Row("BonusAction", 82),
                    RewardedAds.AdFree ? "기본 보상 2배 받기" : "광고 보고 기본 보상 2배 받기");
            }
            card.Space(12);
            card.TearLine();
            card.Space(20);
            var actions = card.Row("Actions", 86);
            bool canPlay = game.CanChallengeAgain;
            var leave = card.Button(actions, "ReturnToTown", game.Excursion?"도전 목록":game.Festival.Active?"주말 기록":b.Dungeon > 0 ? "던전 목록" : "원정 본부로", !canPlay);
            leave.onClick.AddListener(game.ReturnToTown);
            Button focus = leave;
            if (canPlay)
            {
                int next = game.NextDungeonStage;
                string caption = b.Dungeon > 0 ? next + (next > b.DungeonStage ? "단계 도전" : "단계 재도전")
                    : game.NextChapter ? (b.Region + 2) + "장 출발"
                    : game.RetryFromCamp ? b.room+"라운드 재도전" : "다시 도전";
                if(game.Excursion)caption=b.TripMode switch {
                    Trip.Tower when b.victory=>b.Floor<BellBattle.Summit?$"{b.Floor+1}층 도전":"정상에서 연습",
                    Trip.Cache when game.CurrentSave.Town.treasure>0=>"다시 연습",
                    _=>"다시 도전"
                };
                var play = card.Button(actions, "ChallengeNext", game.Festival.Active?"다시 도전":caption, true);
                Split(leave, play);
                play.onClick.AddListener(()=>game.ChallengeAgain(play));
                focus = play;
            }
            Action refreshPlan=null;
            var upgrade=game.SuggestGear?game.CurrentSave.UpgradeTarget:null;
            bool returning=!game.Excursion && b.Dungeon>0 && !game.Festival.Active && ExpeditionEntry.UpgradeItem>0;
            if(upgrade!=null || returning){
                card.Space(10);
                if(upgrade!=null){
                    string note=game.RetryFromCamp?"이어하기는 출발 장비 유지  ·  강화는 새 출발부터 적용":"강화 후 새 원정에서 다시 도전해 보세요.";
                    card.Words("UpgradeTiming",card.Row("Apply",44),note,21,GuildPostcard.Wine,TextAnchor.MiddleCenter);
                }else if(b.Dungeon==1 || b.Dungeon==2){
                    var target=game.CurrentSave.Gear.FirstOrDefault(g=>g.uid==ExpeditionEntry.UpgradeItem);
                    var plan=card.Words("Remaining",card.Row("MaterialsLeft",45),"",22,GuildPostcard.Jade,TextAnchor.MiddleCenter);
                    refreshPlan=()=>GuildIcons.Set(plan,UpgradePlan(game.CurrentSave,target,b.Dungeon,b.DungeonStage));
                    refreshPlan();
                }
                string titleGear=upgrade==null?"강화하던 장비로":EquipmentCodex.Name(upgrade.id)+" +"+(upgrade.level+1)+" 강화 추천  ›";
                var gear=card.Button(card.Row("GearRoute",74),"ReturnForUpgrade",titleGear,false);
                gear.onClick.AddListener(()=>game.ReturnForUpgrade(gear));
            }
            if (watch)
            {
                watch.onClick.AddListener(() =>
                {
                    watch.interactable = controls.interactable = false;
                    RewardedAds.Show(AdPlacement.DoubleReward, () =>
                    {
                        var prior=game.PaidSupplies;
                        game.ClaimDoubleHaul();
                        refreshPlan?.Invoke();
                        receipt.Celebrate(prior,game.PaidSupplies,(RectTransform)watch.transform);
                        watch.GetComponentInChildren<Text>().text = "추가 보상 수령 완료";
                        controls.interactable = true;
                        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(focus.gameObject);
                        GameSfx.Play("Interface/purchase", .68f, priority: 139);
                    }, () => { controls.interactable = true; watch.interactable = game.CanDoubleHaul; });
                });
            }
            card.Finish(focus, b.victory);
        }

        internal static void ShowLoot(GuildPostcard card,SevenBellsGame game)
        {
            var loot=game.Loot;
            card.Space(6);
            var row=card.Row("MonsterLootSummary",loot.Items.Count==0?62:124);
            var band=GuildPostcard.Plate(row,"Spoils",0,0,560,row.sizeDelta.y,GuildPostcard.Night,.5f);
            float y=loot.Items.Count==0?0:31;
            card.Line(band,"Source","처치 보상",87,y,152,46,25,GuildPostcard.Warm);
            string total=(loot.Gold>0?$"{GuildIcons.Gold} +{loot.Gold:N0}  ":"")+
                (loot.Stones>0?$"{GuildIcons.Stones} +{loot.Stones:N0}":"");
            card.Line(band,"Total",total.Length==0?(loot.Any?"장비 획득":"아직 없음"):total,266,y,201,46,24,Color.white);
            bool pending=game.court.HasTreasure || game.progression.CollectingDrops;
            card.Line(band,"Status",pending?"회수 대기":loot.Any?"수령 완료":"드롭 확률",434,y,119,46,21,new Color32(142,230,210,255));
            var details=UiKit.Rect("List",band);
            GuildPostcard.Pin(details,-35,y,64,56,1);
            string items=string.Join("\n",loot.Items.GroupBy(id=>id).Select(group=>EquipmentCodex.Name(group.Key)+"  × "+group.Count()));
            card.More(details,"LootDetails","처치 보상",
                (items.Length>0?items+"\n\n":"")+
                $"일반 적은 금화와 각인석을 각각 {ExpeditionProfile.GoldPercent}%, {ExpeditionProfile.StonePercent}% 확률로 한 개씩 떨어뜨립니다.\n\n"+
                $"장비 확률은 일반 적 {ExpeditionProfile.GearPerThousand/10f:0.#}%, 최종 보스 {ExpeditionProfile.BossGearPerThousand/10f:0.#}%입니다. "+
                "무기와 장신구는 각 메뉴가 열리면 나옵니다.\n\n처치 보상은 즉시 저장하고 라운드가 끝날 때 자동으로 담습니다. 추가 소환된 적과 광고 2배 보상에는 적용되지 않습니다.",
                $"최종 보스 확정   {GuildIcons.Gold} +{ExpeditionProfile.BossGold}    {GuildIcons.Stones} +{ExpeditionProfile.BossStones}");
            if(loot.Items.Count==0)return;
            int last=loot.Items.Last();
            var icon=GuildPostcard.Badge(band,WatermillArt.ItemIcon(last)??game.progression.EquipmentIcon(last),56,-28,56);
            if(GuildSettings.Motion)GuildGlint.Scatter(icon.rectTransform,.38f);
            string suffix=loot.Items.Count>1?" 외 "+(loot.Items.Count-1)+"개":"";
            card.Line(band,"Item",EquipmentCodex.Name(last)+suffix,305,-28,430,49,25,Color.white,TextAnchor.MiddleLeft);
        }

        static void Report(GuildPostcard receipt,BellBattle battle,ExpeditionHud hud,CanvasGroup controls)
        {
            if(!controls.interactable || hud.ReportClose)return;
            controls.interactable=false;
            var card=GuildPostcard.Open(receipt.transform,receipt.Font,"CombatReport","DamageDetails");
            var head=card.Row("Caption",90);
            card.Line(head,"Title","전투 기록",130,0,260,66,36,GuildPostcard.Night);
            card.Line(head,"Round",battle.room+" / "+battle.RoundLimit+" 라운드",-134,0,268,56,25,GuildPostcard.Jade,TextAnchor.MiddleRight,1);
            card.TearLine();card.Space(20);
            var stats=card.Row("RunStats",72);
            Stat(card,stats,0,4,"사용 턴",battle.ExpeditionTurn.ToString());
            Stat(card,stats,1,4,"처치",battle.kills.ToString());
            Stat(card,stats,2,4,"레벨",battle.Level.ToString());
            Stat(card,stats,3,4,"증강",battle.cards.Count.ToString());
            card.Space(16);
            var score=card.Row("Totals",86);
            GuildPostcard.Plate(score,"Score",0,0,560,86,GuildPostcard.Night,.5f);
            card.Line(score,"Total","총 피해",72,0,96,45,24,Color.white);
            card.Line(score,"Damage",battle.Points.ToString("N0"),216,0,174,54,35,GuildPostcard.Warm);
            card.Line(score,"Chain","최고 "+battle.PeakChain+"연쇄",-139,19,218,34,22,Color.white,TextAnchor.MiddleRight,1);
            card.Line(score,"Deflect","차단 "+battle.Deflections+"회",-139,-19,218,34,22,Color.white,TextAnchor.MiddleRight,1);
            string[] names={"기본탄","특수","무기","증강","펫","기타"};
            Color32[] shades={new(42,118,126,255),new(196,121,38,255),new(181,83,90,255),new(115,91,165,255),new(72,139,86,255),new(102,107,122,255)};
            int[] order={0,1,2,3,4,5};
            Array.Sort(order,(a,b)=>battle.Sources[b]!=battle.Sources[a]?battle.Sources[b].CompareTo(battle.Sources[a]):a.CompareTo(b));
            card.Space(16);
            int place=0;
            foreach(int i in order){
                var row=card.Row("Source"+i,58);
                int amount=battle.Sources[i];
                card.Line(row,"Type",names[i],51,0,94,44,24,GuildPostcard.Ink);
                GuildPostcard.Plate(row,"Track",257,0,300,16,new Color32(220,207,180,255));
                if(amount>0){
                    float width=Mathf.Max(6,300f*amount/battle.Sources[order[0]]);
                    var bar=GuildPostcard.Plate(row,"Share",107+width*.5f,0,width,16,shades[i]);
                    GuildMotion.Fill(bar,.085f+place++*.035f);
                }
                card.Line(row,"Value",amount.ToString("N0"),-71,0,139,44,26,amount>0?GuildPostcard.Wine:GuildPostcard.Muted,TextAnchor.MiddleRight,1);
            }
            card.Space(14);card.TearLine();card.Space(20);
            var close=card.Button(card.Row("Dismiss",82),"CloseReport","확인",true);
            hud.ReportClose=close;
            close.onClick.AddListener(()=>{
                if(hud.ReportClose!=close)return;
                hud.ReportClose=null;
                GuildMotion.Dismiss((RectTransform)card.transform);
                controls.interactable=true;
                if(EventSystem.current)EventSystem.current.SetSelectedGameObject(receipt.Sheet.Find("RunStats/DetailStats").gameObject);
            });
            card.Finish(close);
        }

        static void Stat(GuildPostcard card, RectTransform row, int index, int count, string label, string value)
        {
            var cell = UiKit.Rect("Stat" + index, row);
            UiKit.Place(cell, new Vector2((float)index/count,0), new Vector2((float)(index+1)/count,1), Vector2.zero, Vector2.zero);
            if (index > 0)
            {
                var rule = UiKit.Panel("Rule",cell,new Color32(184,164,138,155),0);
                UiKit.Place(rule.rectTransform, Vector2.zero, Vector2.up, new Vector2(0,12), new Vector2(1.5f,-12));
            }
            var name = card.Words("Label",cell,label,20,GuildPostcard.Muted,TextAnchor.MiddleCenter,false);
            UiKit.Place(name.rectTransform,Vector2.zero,Vector2.one,new Vector2(3,40),new Vector2(-3,0));
            var number = card.Words("Value",cell,value,28,GuildPostcard.Ink,TextAnchor.MiddleCenter);
            UiKit.Place(number.rectTransform,Vector2.zero,Vector2.right,new Vector2(3,0),new Vector2(-3,36));
        }

        static void Split(Button left, Button right)
        {
            UiKit.Place((RectTransform)left.transform, Vector2.zero, new Vector2(.43f,1), Vector2.zero, new Vector2(-8,0));
            UiKit.Place((RectTransform)right.transform, new Vector2(.43f,0), Vector2.one, new Vector2(8,0), Vector2.zero);
        }

        static void Unlocks(GuildPostcard card, SevenBellsGame game)
        {
            int region = game.Battle.Region;
            var cards = AugmentUnlocks.AtChapter(region+1);
            card.Space(12);
            card.Section("UnlockHeading", $"새 증강 {cards.Count}종  ·  다음 원정부터 등장");
            var row = card.Row("UnlockedAugments", 101);
            for (int i=0;i<cards.Count;i++)
            {
                var cell = UiKit.Rect("Card"+cards[i], row);
                UiKit.Place(cell, new Vector2((float)i/cards.Count,0), new Vector2((float)(i+1)/cards.Count,1), new Vector2(2,0), new Vector2(-2,0));
                var art = UiKit.Rect("Icon",cell).gameObject.AddComponent<Image>();
                art.sprite = game.progression.IconFor(cards[i]);
                art.preserveAspect = true;
                art.raycastTarget = false;
                UiKit.Place(art.rectTransform,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-30,-62),new Vector2(30,-2));
                var caption = card.Words("CardName",cell,BellCodex.Names[cards[i]],18,GuildPostcard.Ink,TextAnchor.UpperCenter);
                UiKit.Place(caption.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(0,-63));
            }
            int accessory = ExpeditionProfile.FirstClearAccessory(region);
            if (accessory < 0) return;
            var gear = card.Row("FirstClearGear", 72);
            var band = UiKit.Panel("Tint", gear, new Color32(231,219,193,255), 5);
            UiKit.Fill(band.rectTransform);
            var icon = UiKit.Rect("FirstClearGearIcon",gear).gameObject.AddComponent<Image>();
            icon.sprite = WatermillArt.ItemIcon(accessory);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            UiKit.Place(icon.rectTransform,Vector2.zero,Vector2.up,new Vector2(10,4),new Vector2(55,-4));
            var save=game.CurrentSave;
            var item=save.LastAccessoryReward;
            if(item==null || item.id!=accessory)return;
            if(GuildSettings.Motion)
                PickupFlight.Make(gear).Send(3,icon.sprite,Vector2.up*108,icon.rectTransform,.48f,new Vector2(-42,30),
                    ()=>GuildGlint.Scatter(icon.rectTransform));
            bool worn=save.IsEquipped(item);
            string name=EquipmentCodex.Name(accessory);
            var text=card.Words("GearName",gear,name+" 획득",23,GuildPostcard.Ink);
            UiKit.Place(text.rectTransform,Vector2.zero,Vector2.one,new Vector2(66,0),new Vector2(-170,0));
            var action=card.Line(gear,"CompareLabel",worn?"자동 착용":"세 칸 비교  ›",475,0,155,55,23,GuildPostcard.Jade,TextAnchor.MiddleCenter);
            if(!worn){
                Button compare=null;
                compare=GuildPostcard.Press(gear,"CompareReward",()=>CompareAccessory(card,save,item,compare,action));
            }
        }

        static void CompareAccessory(GuildPostcard result,ExpeditionProfile save,GearItem reward,Button opener,Text caption)
        {
            if(!opener.interactable || save.IsEquipped(reward))return;
            opener.interactable=false;
            PlayJournal.Update(d=>d.compared++);
            var c=GuildPostcard.Open(result.transform,result.Font,"AccessoryCompare","SwapSheet");
            var item=c.Row("NewItem",120);
            GuildPostcard.Badge(item,WatermillArt.ItemIcon(reward.id),56,0,101);
            c.Line(item,"New","첫 돌파 보상  ·  "+TownBook.Sets[TownBook.Set(reward.id)]+" 세트",336,30,430,46,22,GuildPostcard.Jade);
            c.Line(item,"Name",EquipmentCodex.Name(reward.id),336,-18,430,64,32,GuildPostcard.Night);
            int attack=save.Attack(save.Equipped),hp=save.StartingGateHealth;
            var strip=GuildPostcard.Plate(c.Row("Before",76),"Stats",0,0,560,76,GuildPostcard.Night,.5f);
            c.Words("Current",strip,$"현재    공격력 {attack}      성문 체력 {hp}",26,GuildPostcard.Warm,TextAnchor.MiddleCenter);
            c.Space(12);
            c.Section("Guide","교체할 칸을 선택하세요");
            int selected=-1;
            var tiles=new Image[EquipmentCodex.AccessorySlots];
            Button confirm=null;
            Text summary=null;
            string Change(int value,int before)=>value+" ("+(value-before).ToString("+0;-0;0")+")";
            for(int i=0;i<tiles.Length;i++){
                int index=i,slot=EquipmentCodex.WeaponSlots+i;
                var old=save.InSlot(slot);
                var row=c.Row("Slot"+i,139);
                bool available=save.TargetSlot(reward,slot)==slot;
                var tile=tiles[i]=UiKit.Panel("Surface",row,new Color32(238,227,205,255),12);
                UiKit.Fill(tile.rectTransform,3);
                if(old!=null)GuildPostcard.Badge(row,WatermillArt.ItemIcon(old.id),57,0,86);
                var projected=save.PreviewEquip(reward,slot);
                string label=old==null?"빈칸":EquipmentCodex.Name(old.id)+" +"+old.level;
                c.Line(row,"Old",label,325,34,432,47,25,GuildPostcard.Ink);
                string details=available?$"공격 {Change(projected.attack,attack)}    체력 {Change(projected.health,hp)}":"같은 종류를 착용한 칸에서만 교체 가능";
                c.Line(row,"Change",details,325,-6,432,40,22,available?GuildPostcard.Jade:GuildPostcard.Muted);
                int family=TownBook.Set(reward.id);
                string sets=TownBook.Sets[family]+" "+save.InSet(family)+" → "+projected.pieces;
                if(old!=null && TownBook.Set(old.id)!=family){
                    int former=TownBook.Set(old.id);
                    sets+="   ·   "+TownBook.Sets[former]+" "+save.InSet(former)+" → "+(save.InSet(former)-1);
                }
                if(!available)continue;
                c.Line(row,"Sets",sets,325,-42,432,38,20,GuildPostcard.Muted);
                GuildPostcard.Press(row,"PickSlot"+i,()=>{
                    selected=slot;
                    for(int k=0;k<tiles.Length;k++)tiles[k].color=k==index?new Color32(186,222,197,255):new Color32(238,227,205,255);
                    summary.text=label+"  →  "+EquipmentCodex.Name(reward.id);
                    confirm.interactable=true;
                });
            }
            summary=c.Words("Selection",c.Row("SwapSummary",70),"장착을 누르기 전까지 현재 장비가 유지됩니다.",22,GuildPostcard.Ink,TextAnchor.MiddleCenter);
            var actions=c.Row("Actions",84);
            var back=c.Button(actions,"KeepReward","보관하기",false);
            confirm=c.Button(actions,"WearReward","선택한 칸에 장착",true);
            Split(back,confirm);confirm.interactable=false;
            void Close(){
                bool worn=save.IsEquipped(reward);
                opener.interactable=!worn;
                if(worn)caption.text="장착 완료";
                c.gameObject.SetActive(false);UnityEngine.Object.Destroy(c.gameObject);
                if(!worn && EventSystem.current)EventSystem.current.SetSelectedGameObject(opener.gameObject);
            }
            back.onClick.AddListener(Close);
            confirm.onClick.AddListener(()=>{
                if(selected<0 || save.IsEquipped(reward) || save.TargetSlot(reward,selected)!=selected || !save.Equip(reward,selected))return;
                PlayJournal.Update(d=>{d.replaced++;d.jewelryEquips++;});
                GameSfx.Play("Interface/upgrade",.7f);
                Close();
            });
            c.Finish(back);
        }

        internal static void OfferRevive(SevenBellsGame game, Action revive, Action giveUp)
        {
            var b = game.Battle;
            var card = GuildPostcard.Open(game.hud.safeContent, game.roomTitle.font, "ReviveOffer", "Offer");
            card.Header(Destination(game), b.Location, "성문 복구", GuildPostcard.Edition.Defeat, b.Dungeon>0);
            card.Space(20);
            card.Section("Recovery", "부활 후 성문 상태");
            var row = card.Row("RecoveryStats", 76);
            Stat(card,row,0,2,"체력 회복",RewardedAds.ReviveHealthPercent+"%");
            Stat(card,row,1,2,"보호막",RewardedAds.ReviveWardPercent+"%");
            card.Space(10);
            card.Words("Limit",card.Row("Allowance",40),"원정당 1회  ·  "+RewardedAds.TodayLabel(AdPlacement.Revive),
                21,GuildPostcard.Muted,TextAnchor.MiddleCenter,false);
            card.Space(14);
            card.TearLine();
            card.Space(20);
            var actions = card.Row("Actions",86);
            var leave = card.Button(actions,"DeclineRevive","결과 보기",false);
            var watch = card.Button(actions,"WatchAdRevive",RewardedAds.AdFree?"부활하기":"광고 보고 부활",true);
            Split(leave,watch);
            void Close()
            {
                card.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(card.gameObject);
            }
            watch.onClick.AddListener(() =>
            {
                watch.interactable = leave.interactable = false;
                RewardedAds.Show(AdPlacement.Revive, () => { Close(); revive(); },
                    () => { leave.interactable = true; watch.interactable = RewardedAds.Available(AdPlacement.Revive); });
            });
            leave.onClick.AddListener(() => { Close(); giveUp(); });
            card.Finish(leave);
        }
    }
}
