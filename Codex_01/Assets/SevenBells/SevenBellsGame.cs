using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class SevenBellsGame : MonoBehaviour
    {
        public Text roomTitle, gate, message;
        public Button threadButton, bookButton;
        public Sprite[] runeArt, essenceArt;
        public Sprite wildStar;
        public Image[] engravingMarks, threadMarks;
        public Sprite[] spellIcons;
        public Image[] tiles, runeIcons;
        public Text[] marks;
        public GladeBattlefield court;
        public ExpeditionHud hud;
        public bool CanPause => !choosingRoad && Battle!=null && phase!=Phase.End && phase!=Phase.Loading;
        internal bool AwaitingMove => phase==Phase.Play;
        public bool CanTouchBoard => AwaitingMove && !court.IntroducingBoss && !skillPanel.Busy && !hud.IsPaused && !archive.IsOpen;
        public bool ReadyForMove => CanTouchBoard && !pinNext;
        internal string PhaseName => phase.ToString();
        public RaidArchiveView archive;
        public GemBoardFX gemFx;
        public HeroSkillPanel skillPanel;
        public GateHealthView gateHealth;
        public ExpeditionProgressView progression;
        readonly GuildPostcardGraphic[] powerMarks=new GuildPostcardGraphic[RuneBoard.Count];
        int dragA=-1,dragB=-1;
        int? boardPointer;
        float idleSeconds;
        int hintA=-1,hintB=-1;
        int suggestedA=-1,suggestedB=-1;
        bool outcomeRecorded;
        static int lostChapter=-1,lostRoom;
        internal bool SuggestGear { get; private set; }
        int ReportMode => Excursion?9+(int)trip:Festival.Active?9:Battle.Dungeon;
        int ReportStage => trip==Trip.Tower?Battle.Floor:trip==Trip.Guardian?tripPeriod:Battle.Dungeon==0?Battle.Region:Battle.DungeonStage;
        internal void ReportOutcome(bool abandoned)
        {
            if(outcomeRecorded || Battle==null)return;
            outcomeRecorded=true;
            if(!abandoned && !Excursion && Battle.Dungeon==0){
                SuggestGear=profile.HasAccess(JourneyFeature.Gear) && !Battle.victory && lostChapter==Battle.Region && lostRoom==Battle.room;
                lostChapter=Battle.victory?-1:Battle.Region;
                lostRoom=Battle.room;
            }
            PlayJournal.End(Battle.room,Battle.victory,abandoned);
        }
        void Update()
        {
            if(Battle==null || !ReadyForMove || selected>=0 || boardPointer.HasValue || MenuTileWipe.Playing)
            {
                idleSeconds=0;
                hintA=hintB=-1;
                return;
            }
            float before=idleSeconds;
            idleSeconds+=Time.deltaTime;
            if(before<JourneyHintDelay && idleSeconds>=JourneyHintDelay && Battle.TryHint(out hintA,out hintB)){
                suggestedA=hintA;suggestedB=hintB;
                PlayJournal.Update(d=>d.hints++);
            }
        }
        internal int SuggestedHub => hintB<0 && hintA>=0 && (idleSeconds-JourneyHintDelay)%5<1.6f?hintA:-1;
        internal float HintScale(int cell)
        {
            if(hintB<0 || cell!=hintA && cell!=hintB)return 1;
            float t=(idleSeconds-JourneyHintDelay)%5;
            if(t>=1.6f)return 1;
            float pulse=Mathf.Sin(Mathf.PI*t/.8f);
            return 1+.085f*pulse*pulse;
        }
        int originalOrder;
        int rewardedRoom;
        internal bool BelfryPaid {get;private set;}
        Image[] sealMarks;
        static Sprite sealArt;
        // What this expedition has paid out so far, for the doubled-haul offer on the result screen.
        internal SupplyAmounts Haul { get; private set; }
        internal MonsterLoot Loot { get; }=new();
        readonly System.Random lootRandom=new();
        void EnemyLoot(Foe foe)
        {
            var camp=Battle.Dungeon==0?profile.Trail:null;
            if(camp!=null && (camp.room+1!=Battle.room || camp.region!=Battle.Region))return;
            var drop=profile.CollectLoot(Loot,lootRandom,foe.kind==3,foe.dropIndex,camp);
            if(drop.gold>0 || drop.stones>0 || drop.item!=null)
                court.ScatterLoot(foe,drop.gold,drop.stones,drop.item);
        }
        internal TownSupplies ConstructionHaul { get; private set; }
        bool revived, doubled;
        SupplyAmounts bonusPaid;
        internal SupplyAmounts PaidSupplies => Haul + bonusPaid;
        bool DoubleEligible => !Excursion && !Festival.Active && Battle!=null && Battle.Dungeon==0 && Battle.victory
            && profile.HasAccess(JourneyFeature.Summon) && !doubled && Haul.Any;
        internal bool CanDoubleHaul => DoubleEligible && RewardedAds.Available(AdPlacement.DoubleReward);
        internal void ClaimDoubleHaul()
        {
            if (!DoubleEligible) return;
            doubled = true;
            var before=profile.Wallet;
            profile.GrantAdBonus(Haul.Gold, Haul.Stones, Haul.Keys);
            bonusPaid=profile.Wallet-before;
            PlayJournal.Update(d=>d.adDoubles++);
        }
        ExpeditionProfile profile;
        public Button returnToTown;
        internal bool Finished => phase==Phase.End;
        internal ExpeditionProfile Profile => loadout ?? profile;
        internal ExpeditionProfile CurrentSave => profile;
        internal int RunPeriod => tripPeriod;
        ExpeditionProfile loadout;
        internal FestivalRun Festival {get;private set;}
        internal bool NewRecord {get;private set;}
        internal bool NewStamp {get;private set;}
        internal bool FinishedCanal {get;private set;}
        internal int PreviousRecord {get;private set;}
        ScreenOrientation previousOrientation;
        public BellBattle Battle {get;private set;}
        enum Phase { Loading, Play, Resolving, Draft, End }
        Phase phase;
        List<int> offers;
        int selected=-1;
        bool pinNext;
        WorkshopBoardView workshopView;

        internal WatermillBoard watermill;
        void Awake()
        {
            if(Application.isMobilePlatform){
                previousOrientation=Screen.orientation;
                Screen.orientation=ScreenOrientation.Portrait;
            }
            threadButton.onClick.AddListener(()=>{if(CanTouchBoard){pinNext=!pinNext;selected=-1;Render();}});
            profile=ExpeditionProfile.Load();
            Festival=ExpeditionEntry.Festival;
            trip=ExpeditionEntry.Special;
            bool campaign=ExpeditionEntry.Mode==0 && !Excursion && !Festival.Active;
            resumed=campaign && ExpeditionEntry.Continue && profile.Trail!=null;
            // Keep the camp intact if the player declines the download or it fails.
            // Commit the departure only once the expedition scene has actually opened.
            if(resumed)profile.SelectRegion(profile.Trail.region);
            else if(campaign && ExpeditionEntry.ReplaceCamp)profile.WriteTrail(null);
            loadout=ExpeditionEntry.Snapshot(profile);
            if(Festival.Active)
            {
                PreviousRecord=profile.Village.Score(Festival.Mode);
            }
            archive.Initialize(this);
            hud.Initialize(this);
            progression.Initialize(this);
        }
        void Start()
        {
            int dungeon=ExpeditionEntry.Consume(out int stage);
            if(!ExpeditionEntry.CanStart(profile,dungeon,stage,trip,Festival)){ReturnToTown();return;}
            var kit=Profile;
            court.chapterArt.SetRoster(kit.Region);
            court.chapterArt.Select(kit.Equipped);
            int seed=Festival.Active?Festival.Seed:System.Environment.TickCount;
            if(Excursion)PrepareTrip(ref dungeon,ref stage,ref seed);
            if(!Excursion && dungeon==0)originalKit=resumed?profile.Trail.kit:profile.TrailKit();
            int region=ExpeditionEntry.RegionFor(profile,kit,trip);
            Battle=new BellBattle(kit.Equipped,seed,startRoute:region,party:kit.Party,profile:kit,dungeon:dungeon,dungeonStage:stage,festival:Festival.Active);
            if(Excursion)Battle.StartTrip(trip,trip==Trip.Guardian?1:profile.Town.NextFloor);
            if(resumed)Battle.Unpack(profile.Trail);
            // Weekend puzzles and treasure routes can reuse the same stage number in different dungeons.
            PlayJournal.Start(ReportMode,ReportStage,resumed,Festival.Active || trip==Trip.Cache ? Battle.Dungeon : 0);
            if(!Excursion && dungeon==0 && region==0)PlayJournal.Reach(PlayJournal.First.Battle);
            Battle.PresentSpell=PresentSpell;
            Battle.PresentAugmentMissiles=(element,cells)=>court.PlayWorldSpell(element,-1,cells,cells[0],.86f,destroyCancellationToken);
            Battle.PresentAugmentWithContact=(element,cell,shape,radius,contact)=>court.PlayAugmentWithContact(element,cell,shape,radius,destroyCancellationToken,contact);
            Battle.PresentStarterAttack=(id,element,cells,detail)=>court.PlayStarterAttack(id,element,cells,detail,destroyCancellationToken);
            Battle.PresentStarterSupport=hud.PlayStarterSupport;
            Battle.PresentShield=gateHealth.ShowShield;
            Battle.ConfirmStarterDrain=court.ConfirmStarterDrain;
            Battle.PresentCue=(cue,look,cells)=>court.PlayCue(cue,look,cells,destroyCancellationToken);
            new ExpeditionSkillSounds().Bind(Battle);
            Battle.PresentTransmutation=ShowTransmutation;
            progression.Bind(Battle);
            if(!Excursion && !Festival.Active)Battle.EnemyDefeated+=EnemyLoot;
            hud.BindEffects(Battle);
            if(resumed)ContinueRoad(profile.Trail,true);
            else BeginRoom(null);
            if(!Excursion && !Festival.Active)hud.BuildPurse();
        }
        public void ReturnToTown()
        {
            ReportOutcome(true);
            ExpeditionEntry.ReturnTrips=Excursion;
            ExpeditionEntry.ReturnDungeon=Excursion || Festival.Active?0:Battle?.Dungeon ?? 0;
            ExpeditionEntry.ReturnFestival=Festival.Active;
            hud.Resume();
            Time.timeScale=1;
            UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
        }
        async Task<bool> PrepareNextScene(Task content,Button button)
        {
            try
            {
                await content;
                return this;
            }
            catch(System.OperationCanceledException)
            {
                if(this){phase=Phase.End;ExpeditionEntry.Prepare(0,1);}
                return false;
            }
            catch(System.Exception error)
            {
                if(!this)return false;
                Debug.LogWarning("Content load failed: "+error.Message);
                phase=Phase.End;
                ExpeditionEntry.Prepare(0,1);
                if(button)button.GetComponentInChildren<Text>().text=GuildSettings.Copy("불러오기 재시도","Retry loading");
                return false;
            }
        }
        internal async void ReturnForUpgrade(Button button)
        {
            if(phase!=Phase.End)return;
            phase=Phase.Loading;
            if(!await PrepareNextScene(GameContent.PrepareWorkshop(destroyCancellationToken),button))return;
            if(SuggestGear)ExpeditionEntry.UpgradeItem=profile.UpgradeTarget?.uid??0;
            ExpeditionEntry.ReturnGear=true;
            ReturnToTown();
        }
        internal int NextDungeonStage => !Excursion && !Festival.Active && Battle.Dungeon > 0 && Battle.victory
            ? Mathf.Min(Battle.DungeonStage+1, profile.DungeonOpen(Battle.Dungeon)) : Battle.DungeonStage;
        internal bool CanChallengeAgain => ExpeditionEntry.CanStart(profile,Excursion?0:Battle.Dungeon,NextDungeonStage,trip,Festival);
        internal bool RetryFromCamp => !Festival.Active && !Excursion && profile.Trail?.CanRetry(Battle)==true;
        internal bool NextChapter => !Excursion && Battle.Dungeon == 0 && Battle.victory && Battle.Region < profile.Unlocked;
        internal async void ChallengeAgain(Button button)
        {
            if(phase!=Phase.End || !CanChallengeAgain)return;
            phase=Phase.Loading;
            int? nextRegion=NextChapter?Battle.Region+1:(int?)null;
            if(Excursion){ExpeditionEntry.Prepare(0,1);ExpeditionEntry.Special=trip;}
            else if(Festival.Active)ExpeditionEntry.PrepareFestival(new FestivalRun(Festival.Mode,System.DateTime.Today));
            else
            {
                ExpeditionEntry.Prepare(Battle.Dungeon,NextDungeonStage,Battle.BelfryOaths);
                // Select the saved equipment before loading the weapon and terrain assets.
                ExpeditionEntry.Continue=RetryFromCamp;
            }
            if(!await PrepareNextScene(GameContent.PrepareBattle(profile,destroyCancellationToken,nextRegion),button))return;
            if(nextRegion.HasValue)profile.SelectRegion(nextRegion.Value);
            hud.Resume();Time.timeScale=1;
            UnityEngine.SceneManagement.SceneManager.LoadScene("SevenBells");
        }
        void OnDestroy()
        {
            if(Battle!=null)Battle.EnemyDefeated-=EnemyLoot;
            if(Application.isMobilePlatform && previousOrientation!=default)
                Screen.orientation=previousOrientation;
        }
        public void Choose(int index)
        {
            if(phase!=Phase.Draft || archive.IsOpen || hud.IsPaused || offers==null || index<0 || index>=offers.Count || HandleChoice(index) || !progression.SelectCard(index))return;
            var picked=offers[index];
            if(RankedRun)recording.Add(1000+index);
            Battle.AcquireAugment(picked);
            if(!Festival.Active && !Excursion){PlayerPrefs.SetInt("SevenBells.Seen."+picked,1);PlayerPrefs.Save();}
            Battle.rewards--;offers=null;
        }
        IEnumerator ChooseLevelUps()
        {
            if(Battle.rewards==0)yield break;
            while(progression.Collecting || hud.IsPaused)yield return null;
            phase=Phase.Draft;
            hud.HoldCombat(true);
            try
            {
                while(Battle.rewards>0)
                {
                    int earnedLevel=Battle.Level-Battle.rewards+1;
                    offers=Battle.OfferRewards(introduceUnlock:earnedLevel==2);
                    if(offers.Count==0){Battle.rewards=0;break;}
                    editDraft=0;heldCard=-1;
                    progression.ShowCards(earnedLevel,offers);
                    // A pause can arrive between the last acquisition frame and this coroutine.
                    while(offers!=null || progression.ShowingPick || hud.IsPaused)yield return null;
                }
            }
            finally
            {
                offers=null;
                progression.HideCards();
                hud.HoldCombat(false);
            }
            phase=Phase.Resolving;
        }
        bool OfferingRevive=>!Festival.Active && Battle.hp<=0 && !revived && RewardedAds.Available(AdPlacement.Revive);
        IEnumerator FinishRound(int cascade,bool moved,bool giveUp=false)
        {
            threadButton.gameObject.SetActive(false);
            hud.ReservePinSpace(false);
            yield return court.CollectTreasure();
            if(giveUp)BattleSkin.Result(this,false);
            else AfterTurn(cascade,moved);
        }
        void AfterTurn(int cascade = 0,bool moved=true)
        {
            if(court.HasTreasure && !OfferingRevive && (Battle.cleared || Battle.hp<=0 || Battle.victory)){
                phase=Phase.Resolving;
                StartCoroutine(FinishRound(cascade,moved));
                return;
            }
            bool firstClear=false;
            bool cleared = Battle.hp > 0 && Battle.cleared && Battle.room > rewardedRoom;
            if(cleared)PlayJournal.RoomCleared(Battle.room);
            if(cleared && !Excursion && Battle.Dungeon==0 && Battle.Region==0 && Battle.room<=3)
                PlayJournal.Reach(PlayJournal.First.Room1+(Battle.room-1));
            if(Excursion)
            {
                if(cleared)rewardedRoom=Battle.room;
                if(!tripSettled && (Battle.victory || Battle.hp<=0)){
                    tripSettled=true;
                    var wallet=profile.Wallet;
                    if(Battle.Timed && Battle.Points>profile.Town.raidBest && profile.Town.week==tripPeriod)profile.SaveReplay(0,recording);
                    profile.FinishTrip(Battle,tripPeriod);Haul=profile.Wallet-wallet;
                    phase=Phase.End;BattleSkin.Result(this,false);
                }
                else{
                    if(cleared){Battle.NextRoom();court.Deploy(Battle);}
                    phase=Phase.Play;
                }
                Render();return;
            }
            if(!Festival.Active){
                profile.RecordTurnOrders(cascade,Battle,cleared,moved);
                profile.TravelProgress(cleared,cascade,Battle.victory,Battle.Dungeon,Battle.DungeonStage,Battle.ExpeditionTurn);
            }
            if(cleared && Festival.Active)
            {
                rewardedRoom=Battle.room;
                if(Battle.victory){
                    NewRecord=profile.RecordFestival(Festival,Battle.ExpeditionTurn);
                    if(NewRecord && Festival.Ranked)profile.SaveReplay(Festival.Mode,recording);
                }
            }
            else if(cleared)
            {
                rewardedRoom=Battle.room;
                int water=profile.Village.Water;
                profile.ContributeWater();
                FinishedCanal |= water<GuildLife.CanalGoal && profile.Village.Water==GuildLife.CanalGoal;
                bool unstamped=Battle.Dungeon>0 && Battle.victory && profile.DungeonBest(Battle.Dungeon)==0;
                var before = profile.Wallet;
                var stock=profile.Town.Stock;
                if(Battle.Dungeon==0){
                    // Replace the camp only on a clear. A loss keeps the last paid room.
                    RecordRoad();
                    firstClear=profile.CompleteGate(Battle.room,Battle.victory);
                    GuideMilestone(Battle.room);
                    PlayJournal.Advance(Battle.Region+1,Battle.room);
                }
                else if(Battle.victory && Battle.InBelfry)BelfryPaid=Belfry.Claim(profile,Battle.BelfryStage,Battle.BelfryOaths);
                else if(Battle.victory)profile.DungeonReward(Battle.Dungeon,Battle.VaultBonus,Battle.DungeonStage);
                Haul += profile.Wallet - before;
                var gained=profile.Town.Stock-stock;
                if(!Battle.victory && Battle.Dungeon==0)
                    progression.ShowRoomPayout(Battle.room,profile.Wallet-before,gained.Boost);
                if(gained.Any)ConstructionHaul=new TownSupplies(gained.Wood,gained.Stone,gained.Crystal,ConstructionHaul.Boost+gained.Boost);
                if(unstamped && profile.DungeonBest(Battle.Dungeon)>0)
                {
                    NewStamp=true;
                    profile.RestoreCollection();
                }
            }
            if(OfferingRevive)
            {
                // One rewarded revive per expedition; declining goes to the normal result.
                phase=Phase.End;
                BattleSkin.ReviveOffer(this,ResumeAfterRevive,()=>StartCoroutine(FinishRound(0,false,true)));
                Render();archive.Present();
                return;
            }
            if(Battle.hp<=0 || Battle.victory)
            {
                phase=Phase.End;
                BattleSkin.Result(this,firstClear);
            }
            else
            {
                if(cleared && Battle.Dungeon==0){ContinueRoad(profile.Trail,false);return;}
                if(Battle.cleared){Battle.NextRoom();court.Deploy(Battle);archive.Record(Battle);}
                phase=Phase.Play;
            }
            Render();
            archive.Present();
        }
        void ResumeAfterRevive()
        {
            revived=true;
            Battle.Revive();
            GameSfx.Play("Guild/revive",.72f,priority:74);
            if(!Battle.cleared)court.ResumeAfterRevive();
            AfterTurn(moved:false);
        }
        RectTransform Socket(int i) => (RectTransform)runeIcons[i].transform.parent;
        void ResetDrag()
        {
            if(dragA>=0){Socket(dragA).anchoredPosition=tiles[dragA].rectTransform.anchoredPosition;Socket(dragA).SetSiblingIndex(originalOrder);}
            if(dragB>=0)Socket(dragB).anchoredPosition=tiles[dragB].rectTransform.anchoredPosition;
            dragA=dragB=-1;
        }
        public bool BeginBoardGesture(int pointer)
        {
            if (!CanTouchBoard || boardPointer.HasValue) return false;
            idleSeconds=0;
            hintA=hintB=-1;
            boardPointer=pointer;
            return true;
        }
        public void EndBoardGesture(int pointer) { if(boardPointer==pointer)boardPointer=null; }
        public void CancelBoardGesture()
        {
            boardPointer=null;
            if(phase!=Phase.Play)return;
            ResetDrag();
            if(selected<0 && !pinNext)return;
            selected=-1;
            pinNext=false;
            Render();
        }
        void OnApplicationFocus(bool focused) { if(!focused && hud)hud.CancelBoardInput(); }
        void OnApplicationPause(bool paused){if(paused)PlayJournal.Flush();}
        void OnApplicationQuit()=>PlayJournal.Flush();
        public void RetractDrag()
        {
            selected=-1;
            if(dragA<0){Render();return;}
            StartCoroutine(RetractPieces());
        }
        IEnumerator RetractPieces()
        {
            phase=Phase.Resolving;
            var first=Socket(dragA);var second=Socket(dragB);
            Vector2 a=tiles[dragA].rectTransform.anchoredPosition,b=tiles[dragB].rectTransform.anchoredPosition;
            Vector2 offset=first.anchoredPosition-a;
            for(float t=0;t<1;t+=Time.deltaTime/.085f){
                var slide=offset*(1-Mathf.SmoothStep(0,1,t));
                first.anchoredPosition=a+slide;second.anchoredPosition=b-slide;
                yield return null;
            }
            ResetDrag();phase=Phase.Play;Render();
        }
        public void Drag(int a,int b,float fraction)
        {
            if(!ReadyForMove)return;
            if(a!=dragA || b!=dragB)ResetDrag();
            if(!Battle.board.CanSwap(a,b) || Battle.Dungeon==WorkshopDungeon.Ferry)return;
            if(dragA<0){
                var board=Battle.board;
                board.Swap(a,b);
                try{
                    var match=board.Matches(b,a).FirstOrDefault();
                    court.ShowIntents(match==null?null:Battle.VolleyTarget(match),true);
                    if(match!=null)message.text=match.prize==RunePower.None?"×"+match.cells.Count:RuneBoard.PowerNames[(int)match.prize];
                }finally{board.Swap(a,b);}
                dragA=a;dragB=b;originalOrder=Socket(a).GetSiblingIndex();Socket(a).SetAsLastSibling();}
            var from=tiles[a].rectTransform.anchoredPosition;
            var to=tiles[b].rectTransform.anchoredPosition;
            Socket(a).anchoredPosition=Vector2.Lerp(from,to,fraction);
            Socket(b).anchoredPosition=Vector2.Lerp(to,from,fraction);
        }
        public void Release(int index,int destination)
        {
            if(!CanTouchBoard || index<0 || index>=RuneBoard.Count)return;
            if(Battle.board.Rock(index)){TouchRock(index);return;}
            if(Battle.board.Frozen(index)){TouchIce(index);return;}
            if(Battle.RuneSealed(index)){TouchSeal();return;}
            if(pinNext){pinNext=false;selected=-1;StartCoroutine(PinRune(index));return;}
            if(RuneBoard.Adjacent(index,destination)){TryMove(index,destination);return;}
            ResetDrag();
            if(selected>=0 && RuneBoard.Adjacent(selected,index)){TryMove(selected,index);return;}
            selected=selected==index?-1:index;Render();
        }
        public bool TryMove(int a,int b)
        {
            if(!ReadyForMove || Battle.Dungeon==WorkshopDungeon.Ferry || !RuneBoard.Adjacent(a,b))return false;
            var board=Battle.board;
            bool movable=board.CanSwap(a,b);
            if(!movable && (board.Frozen(a) || board.Frozen(b)))
            {
                TouchIce(board.Frozen(a)?a:b);
                return false;
            }
            if(Battle.RuneSealed(a) || Battle.RuneSealed(b)){TouchSeal();return false;}
            if(board.Rock(a) || board.Rock(b)){TouchRock(board.Rock(a)?a:b);return false;}
            if (Battle.board.runes[a].coin || Battle.board.runes[b].coin)
            {
                ResetDrag(); selected=-1;
                Render(); message.text="금화 아래 매치";return false;
            }
            selected=-1;
            if(!movable)return false;
            board.Swap(a,b);
            var matches=board.Matches(b,a);
            bool valid=matches.Count>0 || board.ShiftsBead(a,b);
            // A legal first match happens before any level-up choice can pause the turn.
            if(valid && !Excursion && Battle.Dungeon==0 && Battle.Region==0)
                PlayJournal.Reach(PlayJournal.First.Move);
            if(!valid && PlayJournal.Current is PlayJournal.Day miss)miss.invalidSwaps++;
            if(valid && ((a==suggestedA && b==suggestedB) || (a==suggestedB && b==suggestedA)))PlayJournal.Update(d=>d.followed++);
            suggestedA=suggestedB=-1;
            if(!valid)board.Swap(a,b);
            else if(RankedRun)recording.Add(30*a+b);
            phase=Phase.Resolving;
            gemFx.PlayCue(valid?CombatCue.Swap:CombatCue.Return);

            StartCoroutine(SwapPieces(a,b,matches,valid));return valid;
        }
        void TouchRock(int cell)
        {
            ResetDrag();selected=-1;
            int seam=Battle.Workshop.Seam(cell);
            Render();message.text=seam==1?"좌우 홈 옆 매치":seam==RuneBoard.Width?"위아래 홈 옆 매치":"바위 옆 매치";
            gemFx.PlayCue(CombatCue.Return);
        }
        void TouchIce(int cell)
        {
            ResetDrag();selected=-1;
            Render();message.text=Battle.board.IceLayers(cell)>1?"얼음 옆 4매치":"얼음 옆 3매치";
            if(workshopView)workshopView.HighlightIce(cell);
            gemFx.PlayCue(CombatCue.Return);
        }
        void TouchSeal()
        {
            ResetDrag();selected=-1;
            Render();message.text="사슬 옆 매치";gemFx.PlayCue(CombatCue.Return);
        }
        internal static IEnumerator WaitForRule(Task rule)
        {
            while (!rule.IsCompleted) yield return null;
            rule.GetAwaiter().GetResult();
        }

        IEnumerator PinRune(int index)
        {
            phase=Phase.Resolving;
            yield return WaitForRule(Battle.TryPinRune(index));
            phase=Phase.Play;
            Render();
        }
        IEnumerator SwapPieces(int a,int b,List<RuneMatch> matches,bool valid)
        {
            var first=Socket(a);var second=Socket(b);
            Vector2 home=tiles[a].rectTransform.anchoredPosition,end=tiles[b].rectTransform.anchoredPosition;
            Vector2 from=first.anchoredPosition;
            if(dragA<0){dragA=a;dragB=b;originalOrder=first.GetSiblingIndex();first.SetAsLastSibling();}
            float remaining=Vector2.Distance(from,end)/Vector2.Distance(home,end);
            float arrive=Mathf.Max(.025f,.12f*remaining);
            for(float t=0;t<arrive+(valid?0:.14f);t+=Time.deltaTime)
            {
                first.anchoredPosition=t<=arrive?Vector2.Lerp(from,end,Mathf.SmoothStep(0,1,t/arrive)):
                    Vector2.Lerp(end,home,Mathf.SmoothStep(0,1,(t-arrive)/.14f));
                second.anchoredPosition=home+end-first.anchoredPosition;
                yield return null;
            }
            ResetDrag();
            if(!valid){phase=Phase.Play;Battle.message="같은 보석 3개 연결";Render();yield break;}
            yield return PlayBoardTurn(matches);
        }
        internal bool TryTurnRotor(int anchor)
        {
            if(!ReadyForMove || Battle.Dungeon!=WorkshopDungeon.Ferry || !RuneBoard.RotorFits(anchor))return false;
            if(suggestedA==anchor)PlayJournal.Update(d=>d.followed++);
            suggestedA=suggestedB=-1;
            selected=-1;ResetDrag();phase=Phase.Resolving;
            gemFx.PlayCue(CombatCue.Swap);
            if(RankedRun)recording.Add(900+anchor);
            StartCoroutine(TurnRotor(anchor));return true;
        }
        IEnumerator TurnRotor(int anchor)
        {
            var ring=RuneBoard.RotorCells(anchor);
            var homes=System.Array.ConvertAll(ring,i=>tiles[i].rectTransform.anchoredPosition);
            var center=(homes[0]+homes[2])*.5f;
            for(float t=0;t<1;t+=Time.deltaTime/.19f)
            {
                var rot=Quaternion.Euler(0,0,-90*Mathf.SmoothStep(0,1,t));
                for(int i=0;i<4;i++)Socket(ring[i]).anchoredPosition=center+(Vector2)(rot*(homes[i]-center));
                yield return null;
            }
            for(int i=0;i<4;i++)Socket(ring[i]).anchoredPosition=homes[i];
            yield return PlayBoardTurn(Battle.board.Rotate(anchor));
        }
        IEnumerator PlayBoardTurn(List<RuneMatch> matches)
        {
            Render();Battle.StartTurn();
            if(matches.Count>0)StartMatches(matches);
            else Battle.message=Battle.Dungeon==WorkshopDungeon.Ferry?"돛을 위한 준비 회전":"유리구슬 이동";
            yield return ResolveMove(matches);
        }
        void StartMatches(List<RuneMatch> matches)
        {
            Battle.LocateSealHits(matches);
            Battle.BeginCascade();
            Battle.message=string.Join("  ·  ",matches.Select(m=>(m.glass?"유리구슬":BellCodex.Colors[m.color]+" 보석")+" "+m.cells.Count+"개"));
            if(Battle.Dungeon==0 && Battle.Region==0 && Battle.ExpeditionTurn==1 && Battle.combo==1){
                var lead=matches[0];
                Battle.message=$"{BellBattle.LaneForRune(lead.origin)+1}열에서 기본탄 {lead.cells.Count}발 발사";
                GuideOpeningVolley(lead);
            }
            court.Cast(matches);
            gemFx.Announce(Battle.combo,matches.Max(m=>m.cells.Count),matches[0].color,matches.Any(m=>m.wildcard));
        }
        IEnumerator ResolveMove(List<RuneMatch> matches)
        {
            while(matches.Count>0)
            {
                while(hud.IsPaused)yield return null;
                Render();
                int release=Battle.VaultReleaseCell(matches);
                if(release>=0 && !matches.Any(m=>m.cells.Contains(release)))
                {
                    var chip=new RuneMatch{origin=-1,color=Battle.board.runes[release].color};
                    chip.cells.Add(release);
                    gemFx.Shatter(chip,1);
                    SetRuneVisible(release,false);
                }
                foreach(var m in matches){
                    gemFx.Shatter(m,Battle.combo);
                    foreach(int i in m.cells)
                    {
                        if(Battle.board.IceLayers(i)>1)workshopView.HighlightIce(i);
                        else SetRuneVisible(i,false);
                    }
                }
                while(court.ActiveCasts>0 || hud.IsPaused)yield return null;
                if(release>=0)SetRuneVisible(release,true);
                foreach(var m in matches)foreach(int i in m.cells)SetRuneVisible(i,true);
                int coinStart = Battle.VaultCoinCell;
                int previouslyRecovered=Battle.VaultRecovered;
                var objectiveSound=new DungeonSound(Battle);
                yield return WaitForRule(Battle.Resolve(matches));Render();
                objectiveSound.Play(Battle);
                if(watermill && Battle.Dungeon==WorkshopDungeon.Lockyard && Battle.Workshop.Chipped.Count>0)
                {
                    foreach(int cell in Battle.Workshop.Chipped)watermill.ChipQuarryStone(cell,!Battle.board.Rock(cell));
                }
                bool collected = coinStart >= 0 && Battle.VaultRecovered>previouslyRecovered;
                if (collected && watermill)
                {
                    int exit = coinStart % RuneBoard.Width;
                    var coin = Battle.board.runes[exit]; coin.coin = true;
                    watermill.SetRune(exit, coin, false);
                }
                float rowSpacing=tiles[RuneBoard.Width].rectTransform.anchoredPosition.y-tiles[0].rectTransform.anchoredPosition.y;
                bool soundedLanding=false;
                for(float t=0;t<1;t+=Time.deltaTime/.30f)
                {
                    if (!soundedLanding && t >= .76f)
                    {
                        soundedLanding = true;
                        GameSfx.Play("Board/settle", .36f, priority: 192);
                    }
                    for(int i=0;i<RuneBoard.Count;i++){
                        int fall=Battle.board.fallDistance[i];
                        float height=t<.76f?rowSpacing*fall*(1-(t/.76f)*(t/.76f)):
                            Mathf.Min(8,fall*2)*Mathf.Sin((t-.76f)/.24f*Mathf.PI);
                        Socket(i).anchoredPosition=tiles[i].rectTransform.anchoredPosition+Vector2.up*height;
                    }
                    yield return null;
                }
                for(int i=0;i<RuneBoard.Count;i++)Socket(i).anchoredPosition=tiles[i].rectTransform.anchoredPosition;

                if (collected)
                {
                    Battle.message="금화 회수 · 승리 보상 +"+BellBattle.CoinValue;
                    GameSfx.Play("Guild/coin",.60f,priority:100);
                    Render();
                }
                matches=Battle.board.Matches();
                if(matches.Count>0)StartMatches(matches);
            }
            while(hud.IsPaused)yield return null;
            yield return ChooseLevelUps();
            while(hud.IsPaused)yield return null;
            int cascade = Battle.combo;
            int bulbs=Battle.Workshop?.Bulbs.Count??0;
            yield return WaitForRule(Battle.EndTurn());
            // Count resolved turns once. A revive may re-enter AfterTurn without another move.
            if(PlayJournal.Current is PlayJournal.Day day){
                day.turns++;
                if(cascade>=3)day.chain3++;
            }
            if(Battle.Dungeon==WorkshopDungeon.Glasshouse && Battle.Workshop.Bulbs.Count>bulbs)
                GameSfx.Play("Guild/freeze",.58f,priority:103);
            archive.Record(Battle);yield return court.Advance();
            while(skillPanel.IsPlaying || hud.IsPaused)yield return null;
            if(Battle.hp>0)yield return ChooseLevelUps();
            while(hud.IsPaused)yield return null;
            AfterTurn(cascade);
        }
        string StripValue()
        {
            if(phase!=Phase.Play)return "";
            if(selected>=0){
                var rune=Battle.board.runes[selected];
                if(rune.star)return "별빛  ·  교환한 색을 모두 제거";
                if(rune.essence)return BellCodex.Colors[rune.color]+" 정수  ·  같은 모양 3개를 한 줄로";
                if(rune.Powered)return BellCodex.Colors[rune.color]+"  ·  "+RuneBoard.PowerNames[(int)rune.power];
            }
            if(Battle.Dungeon==0 && Battle.Region==0 && Battle.room==1 && Battle.turn==0)return "같은 색 3개";
            return "";
        }
        public void Render()
        {
            if(Battle==null)return;
            hud.BattleStatus(Battle,Mathf.Max(1,Battle.turn+(phase==Phase.Play?1:0)),CanPause);
            gateHealth.Sync(Battle.hp,Battle.shield);
            message.supportRichText=true;
            message.text=StripValue();
            court.ShowIntents(selected>=0?Battle.GemTarget(selected):null,phase==Phase.Play);
            archive.HideThreatBar();threadButton.gameObject.SetActive(!RankedRun && Battle.pinUses>0 && phase==Phase.Play);
            if(threadButton.gameObject.activeSelf)threadButton.GetComponentInChildren<Text>().text=pinNext?"선택":"실 고정";
            hud.ReservePinSpace(threadButton.gameObject.activeSelf);
            int matchColor=-1;
            if(phase==Phase.Play && selected>=0)
            {
                var focus=Battle.board.runes[selected];
                if(focus.essence || focus.Powered)matchColor=focus.MatchKey;
            }
            for(int i=0;i<RuneBoard.Count;i++)
            {
                Rune r=Battle.board.runes[i];
                runeIcons[i].sprite=r.star?wildStar:r.essence?essenceArt[r.color]:runeArt[r.color];
                if(watermill)watermill.SetRune(i,r,selected==i,matchColor);
                SetRuneVisible(i,runeIcons[i].enabled);
                marks[i].text=Battle.pin==i?"고정":"";
                ShowSeal(i,Battle.RuneSealed(i));
            }
            if(Battle.Workshop!=null)
            {
                if(!workshopView)workshopView=WorkshopBoardView.Create(this);
                workshopView.Refresh();
            }


        }
        // A chain over each rune that lies in a monster's shadow (the Silent Belfry).
        void ShowSeal(int cell,bool on)
        {
            if(sealMarks==null)
            {
                if(!on)return;
                if(!sealArt)
                {
                    var texture=new Texture2D(2,2,TextureFormat.RGBA32,false){name="Rune seal",wrapMode=TextureWrapMode.Clamp};
                    texture.LoadImage(GameContent.Load<TextAsset>("Expedition/RuneSeal").bytes,true);
                    sealArt=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100);
                }
                sealMarks=new Image[RuneBoard.Count];
            }
            var mark=sealMarks[cell];
            if(!mark)
            {
                if(!on)return;
                mark=UiKit.Rect("ShadowSeal",runeIcons[cell].transform).gameObject.AddComponent<Image>();
                mark.sprite=sealArt;mark.raycastTarget=false;mark.preserveAspect=true;
                // Small enough that the rune's colour still reads underneath.
                UiKit.Place(mark.rectTransform,new Vector2(.2f,.16f),new Vector2(.8f,.76f),Vector2.zero,Vector2.zero);
                sealMarks[cell]=mark;
            }
            if(on)mark.color=Battle.ResonantChannel==cell%RuneBoard.Width/2?new Color32(255,215,142,255):Color.white;
            mark.enabled=on && runeIcons[cell].enabled;
            if(!watermill)runeIcons[cell].color=on?new Color(.74f,.74f,.84f,1):Color.white;
        }
        void SetRuneVisible(int cell,bool visible)
        {
            var piece=Battle.board.runes[cell];
            runeIcons[cell].enabled=visible;
            bool showRuneMarks=visible && !piece.coin && !Battle.board.Rock(cell);
            engravingMarks[cell].enabled=showRuneMarks && piece.engraved && !piece.Powered;
            bool show=showRuneMarks && piece.Powered && !piece.star;
            if(show && !powerMarks[cell]){
                var icon=powerMarks[cell]=GuildPostcardGraphic.Make("RunePower",Socket(cell),GuildPostcardGraphic.Print.Tactic);
                icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(.77f,.24f);
                icon.rectTransform.sizeDelta=Vector2.one*33;
            }
            if(powerMarks[cell]){
                powerMarks[cell].enabled=show;
                if(show)powerMarks[cell].Mark((int)piece.power);
            }
            threadMarks[cell].enabled=showRuneMarks && piece.thread;
            marks[cell].enabled=visible;
            if(sealMarks!=null && sealMarks[cell])sealMarks[cell].enabled=visible && Battle.RuneSealed(cell);
        }
        async Task ShowTransmutation(IReadOnlyList<int> changed,HashSet<int> matched)
        {
            Render();
            foreach(int i in matched)if(!Battle.board.Frozen(i))SetRuneVisible(i,false);
            foreach(int i in changed)SetRuneVisible(i,true);
            gemFx.Transmutation(Battle,changed);
            try
            {
                for(float t=0;t<.27f;)
                {
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                    if(hud.IsPaused)continue;
                    t+=Time.deltaTime;
                    float pulse=1+.24f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.27f));
                    foreach(int i in changed)runeIcons[i].rectTransform.localScale=Vector3.one*pulse;
                }
            }
            finally
            {
                if(this)
                {
                    foreach(int i in changed)runeIcons[i].rectTransform.localScale=Vector3.one;
                    foreach(int i in matched)SetRuneVisible(i,true);
                }
            }
        }
        internal void OpenBook()
        {
            if(!hud.IsPaused && phase!=Phase.Play)return;
            archive.Open(0);
        }
    }
}
