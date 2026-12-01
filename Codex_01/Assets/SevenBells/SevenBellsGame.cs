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
        public bool CanPause => Battle!=null && phase!=Phase.End;
        public bool CanTouchBoard => phase==Phase.Play && !court.IntroducingBoss && !skillPanel.Busy && !hud.IsPaused && !archive.IsOpen;
        public bool ReadyForMove => CanTouchBoard && !pinNext;
        internal string PhaseName => phase.ToString();
        public RaidArchiveView archive;
        public GemBoardFX gemFx;
        public HeroSkillPanel skillPanel;
        public GateHealthView gateHealth;
        public ExpeditionProgressView progression;
        int dragA=-1,dragB=-1;
        int? boardPointer;
        int originalOrder;
        int rewardedRoom;
        internal bool BelfryPaid {get;private set;}
        Image[] sealMarks;
        static Sprite sealArt;
        // What this expedition has paid out so far, for the doubled-haul offer on the result screen.
        int runSilver, runSeals, runKeys;
        bool revived, doubled;
        internal bool CanDoubleHaul => !doubled && runSilver+runSeals+runKeys>0 && RewardedAds.Available(AdPlacement.DoubleReward);
        internal string HaulText => (runSilver>0?"은화 +"+runSilver+"  ":"")+(runSeals>0?"각인석 +"+runSeals+"  ":"")+(runKeys>0?"열쇠 +"+runKeys:"");
        internal void ClaimDoubleHaul(){if(doubled)return;doubled=true;profile.GrantAdBonus(runSilver,runSeals,runKeys);}
        ExpeditionProfile profile;
        public Button returnToTown;
        internal bool Finished => phase==Phase.End;
        internal ExpeditionProfile Profile => profile;
        ScreenOrientation previousOrientation;
        public BellBattle Battle {get;private set;}
        enum Phase { Loading, Play, Resolving, Draft, End }
        Phase phase;
        List<int> offers;
        int selected=-1;
        bool pinNext;

        internal WatermillBoard watermill;
        void Awake()
        {
            if(Application.isMobilePlatform){
                previousOrientation=Screen.orientation;
                Screen.orientation=ScreenOrientation.Portrait;
            }
            threadButton.onClick.AddListener(()=>{if(CanTouchBoard){pinNext=!pinNext;selected=-1;Render();}});
            bookButton.onClick.AddListener(OpenBook);
            profile=ExpeditionProfile.Load();
            archive.Initialize(this);
            hud.Initialize(this);
            progression.Initialize(this);
            returnToTown.onClick.AddListener(ReturnToTown);
        }
        void Start()
        {
            court.chapterArt.SetRoster(profile.Region);
            court.chapterArt.Select(profile.Equipped);
            int dungeon=ExpeditionEntry.Consume();
            Battle=new BellBattle(profile.Equipped,System.Environment.TickCount,startRoute:profile.Region,party:profile.Party,profile:profile,dungeon:dungeon);
            Battle.PresentSpell=PresentSpell;
            Battle.PresentAugmentMissiles=(element,cells)=>court.PlayWorldSpell(element,-1,cells,cells[0],.86f,destroyCancellationToken);
            Battle.PresentAugmentWithContact=(element,cell,shape,radius,contact)=>court.PlayAugmentWithContact(element,cell,shape,radius,destroyCancellationToken,contact);
            Battle.PresentStarterAttack=(id,element,cells,detail)=>court.PlayStarterAttack(id,element,cells,detail,destroyCancellationToken);
            Battle.PresentStarterSupport=hud.PlayStarterSupport;
            Battle.ConfirmStarterDrain=court.ConfirmStarterDrain;
            Battle.PresentCue=(cue,look,cells)=>court.PlayCue(cue,look,cells,destroyCancellationToken);
            new ExpeditionSkillSounds().Bind(Battle);
            Battle.PresentTransmutation=ShowTransmutation;
            progression.Bind(Battle);
            court.Deploy(Battle);phase=Phase.Play;Render();
            archive.Record(Battle);archive.Present();
        }
        public void ReturnToTown()
        {
            hud.Resume();
            Time.timeScale=1;
            UnityEngine.SceneManagement.SceneManager.LoadScene("Main");
        }
        void OnDestroy()
        {
            if(Application.isMobilePlatform && previousOrientation!=default)
                Screen.orientation=previousOrientation;
        }
        public void Choose(int index)
        {
            if(phase!=Phase.Draft || archive.IsOpen || hud.IsPaused || offers==null || index<0 || index>=offers.Count || !progression.SelectCard(index))return;
            int id=offers[index];Battle.AcquireAugment(id);PlayerPrefs.SetInt("SevenBells.Seen."+id,1);PlayerPrefs.Save();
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
                    offers=Battle.Offer(introduceUnlock:earnedLevel==2);
                    if(offers.Count==0){Battle.rewards=0;break;}
                    progression.ShowCards(earnedLevel,offers);
                    while(offers!=null)yield return null;
                    float displayed=0f;
                    while(displayed<ExpeditionProgressView.AcquisitionDuration)
                    {
                        yield return null;
                        if(!hud.IsPaused)displayed+=Time.unscaledDeltaTime;
                    }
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
        void AfterTurn()
        {
            bool firstClear=false;
            if(Battle.hp>0 && Battle.cleared && Battle.room>rewardedRoom)
            {
                rewardedRoom=Battle.room;
                int silver=profile.Gold,seals=profile.Stones,keys=profile.Keys;
                if(Battle.Dungeon==0)firstClear=profile.CompleteGate(Battle.room,Battle.victory);
                else if(Battle.victory && Battle.InBelfry)BelfryPaid=Belfry.Claim(profile,Battle.BelfryStage,Battle.BelfryOaths);
                else if(Battle.victory)profile.DungeonReward(Battle.Dungeon, Battle.VaultBonus);
                runSilver+=profile.Gold-silver;runSeals+=profile.Stones-seals;runKeys+=profile.Keys-keys;
            }
            if(Battle.hp<=0 && !revived && RewardedAds.Available(AdPlacement.Revive))
            {
                // One rewarded revive per expedition; declining goes to the normal result.
                phase=Phase.End;
                BattleSkin.ReviveOffer(this,()=>{revived=true;Battle.Revive();phase=Phase.Play;Render();archive.Present();},()=>BattleSkin.Result(this,false));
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
                if(Battle.cleared){Battle.NextRoom();court.Deploy(Battle);archive.Record(Battle);}
                phase=Phase.Play;
            }
            Render();
            archive.Present();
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
            boardPointer=pointer;
            return true;
        }
        public void EndBoardGesture(int pointer) { if(boardPointer==pointer)boardPointer=null; }
        public void CancelBoardGesture()
        {
            boardPointer=null;
            if(phase==Phase.Play)ResetDrag();
        }
        void OnApplicationFocus(bool focused) { if(!focused && hud)hud.CancelBoardInput(); }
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
            if(!RuneBoard.Adjacent(a,b) || Battle.board.runes[a].coin || Battle.board.runes[b].coin)return;
            if(dragA<0){dragA=a;dragB=b;originalOrder=Socket(a).GetSiblingIndex();Socket(a).SetAsLastSibling();}
            var from=tiles[a].rectTransform.anchoredPosition;
            var to=tiles[b].rectTransform.anchoredPosition;
            Socket(a).anchoredPosition=Vector2.Lerp(from,to,fraction);
            Socket(b).anchoredPosition=Vector2.Lerp(to,from,fraction);
        }
        public void Release(int index,int destination)
        {
            if(!CanTouchBoard || index<0 || index>=RuneBoard.Count)return;
            if(pinNext){pinNext=false;selected=-1;StartCoroutine(PinRune(index));return;}
            if(RuneBoard.Adjacent(index,destination)){TryMove(index,destination);return;}
            ResetDrag();
            if(selected>=0 && RuneBoard.Adjacent(selected,index)){TryMove(selected,index);return;}
            selected=selected==index?-1:index;Render();
        }
        public bool TryMove(int a,int b)
        {
            if(!ReadyForMove || !RuneBoard.Adjacent(a,b))return false;
            if (Battle.board.runes[a].coin || Battle.board.runes[b].coin)
            {
                ResetDrag(); selected=-1;
                Battle.message="금화 아래의 보석을 지워 떨어뜨리세요"; Render(); return false;
            }
            selected=-1;var board=Battle.board;
            // A rune in a monster's shadow cannot be picked up; the swap bounces back.
            bool held=Battle.RuneSealed(a) || Battle.RuneSealed(b);
            if(!held)board.Swap(a,b);
            var matches=held?new List<RuneMatch>():board.Matches(b,a);
            bool valid=matches.Count>0;
            if(!valid && !held)board.Swap(a,b);
            if(held)Battle.message="그림자에 봉인된 보석입니다 · 사슬의 상하좌우에서 매치하세요";
            phase=Phase.Resolving;
            gemFx.PlayCue(valid?CombatCue.Swap:CombatCue.Return);
            
            StartCoroutine(SwapPieces(a,b,matches));return valid;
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
        IEnumerator SwapPieces(int a,int b,List<RuneMatch> matches)
        {
            var first=Socket(a);var second=Socket(b);
            Vector2 home=tiles[a].rectTransform.anchoredPosition,end=tiles[b].rectTransform.anchoredPosition;
            Vector2 from=first.anchoredPosition;
            bool valid=matches.Count>0;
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
            if(!valid){phase=Phase.Play;if(!Battle.RuneSealed(a) && !Battle.RuneSealed(b))Battle.message="같은 보석 3개 연결";Render();yield break;}
            Render();Battle.StartTurn();StartSpells(matches);
            yield return ResolveMove(matches);
        }
        void StartSpells(List<RuneMatch> matches)
        {
            Battle.LocateSealHits(matches);
            Battle.BeginCascade();
            Battle.message=BellCodex.Colors[matches[0].color]+" 주문";
            court.Cast(matches);
            gemFx.Announce(Battle.combo,matches.Max(m=>m.cells.Count),matches[0].color,matches.Any(m=>m.wildcard));
        }
        IEnumerator ResolveMove(List<RuneMatch> matches)
        {
            while(matches.Count>0)
            {
                while(hud.IsPaused)yield return null;
                Render();
                foreach(var m in matches){
                    gemFx.Shatter(m,Battle.combo);
                    foreach(int i in m.cells)SetRuneVisible(i,false);
                }
                while(court.ActiveCasts>0 || hud.IsPaused)yield return null;
                foreach(var m in matches)foreach(int i in m.cells)SetRuneVisible(i,true);
                int coinStart = Battle.VaultCoinCell;
                yield return WaitForRule(Battle.Resolve(matches));Render();
                bool collected = coinStart >= 0 && Battle.VaultCoinCell < 0;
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
                    Battle.message="금화 회수 · 승리 시 은화 +15";
                    GameSfx.Play("Interface/purchase", .55f);
                    Render();
                }
                matches=Battle.board.Matches();
                if(matches.Count>0)StartSpells(matches);
            }
            while(hud.IsPaused)yield return null;
            yield return ChooseLevelUps();
            yield return WaitForRule(Battle.EndTurn());archive.Record(Battle);yield return court.Advance();
            while(skillPanel.IsPlaying || hud.IsPaused)yield return null;
            if(Battle.hp>0)yield return ChooseLevelUps();
            AfterTurn();
        }
        public void Render()
        {
            if(Battle==null)return;
            hud.BattleStatus(Battle,Mathf.Max(1,Battle.turn+(phase==Phase.Play?1:0)),CanPause);
            gateHealth.Sync(Battle.hp,Battle.shield);
            string forecast=phase==Phase.Play ? Battle.Forecast : "";
            message.text=forecast.Length>0 ? forecast : (Battle.combo>1?$"{Battle.combo}연쇄   ·   ":"")+Battle.message;
            archive.Threat(Battle);threadButton.gameObject.SetActive(Battle.pinUses>0 && phase==Phase.Play);
            threadButton.GetComponentInChildren<Text>().text=pinNext?"고정할 룬 선택":"실 고정";
            hud.ReservePinSpace(threadButton.gameObject.activeSelf);
            for(int i=0;i<RuneBoard.Count;i++)
            {
                Rune r=Battle.board.runes[i];
                runeIcons[i].sprite=r.star?wildStar:r.essence?essenceArt[r.color]:runeArt[r.color];
                if(watermill)watermill.SetRune(i,r,selected==i);
                SetRuneVisible(i,runeIcons[i].enabled);
                marks[i].text=Battle.pin==i?"고정":"";
                ShowSeal(i,Battle.RuneSealed(i));
            }
            if(Battle.InBelfry)ShowBells(Battle.Bells);


        }
        Image[] bellPips;
        static Sprite[] bellArt;
        // Seven bells under the round title: one lights for every seal broken.
        void ShowBells(int lit)
        {
            if(bellPips==null)
            {
                Sprite Load(string name)
                {
                    var texture=new Texture2D(2,2,TextureFormat.RGBA32,false){name=name,wrapMode=TextureWrapMode.Clamp};
                    texture.LoadImage(Resources.Load<TextAsset>("Expedition/"+name).bytes,true);
                    return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100);
                }
                bellArt??=new[]{Load("BellDim"),Load("BellLit")};
                var row=UiKit.Rect("BelfryBells",hud.safeContent);
                row.anchorMin=row.anchorMax=new Vector2(.5f,1);row.pivot=new Vector2(.5f,1);
                row.sizeDelta=new Vector2(Belfry.BellCount*46,44);row.anchoredPosition=new Vector2(0,-82);
                bellPips=new Image[Belfry.BellCount];
                for(int i=0;i<bellPips.Length;i++)
                {
                    var pip=UiKit.Rect("Bell"+i,row).gameObject.AddComponent<Image>();
                    pip.raycastTarget=false;pip.preserveAspect=true;
                    pip.rectTransform.sizeDelta=new Vector2(42,40);
                    pip.rectTransform.anchoredPosition=new Vector2((i-(bellPips.Length-1)*.5f)*46,0);
                    bellPips[i]=pip;
                }
            }
            for(int i=0;i<bellPips.Length;i++)bellPips[i].sprite=bellArt[i<lit?1:0];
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
                    texture.LoadImage(Resources.Load<TextAsset>("Expedition/RuneSeal").bytes,true);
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
            mark.enabled=on && runeIcons[cell].enabled;
            runeIcons[cell].color=on?new Color(.74f,.74f,.84f,1):Color.white;
        }
        void SetRuneVisible(int cell,bool visible)
        {
            var piece=Battle.board.runes[cell];
            runeIcons[cell].enabled=visible;
            engravingMarks[cell].enabled=visible && !piece.coin && piece.engraved;
            threadMarks[cell].enabled=visible && !piece.coin && piece.thread;
            marks[cell].enabled=visible;
        }
        async Task ShowTransmutation(IReadOnlyList<int> changed,HashSet<int> matched)
        {
            Render();
            foreach(int i in matched)SetRuneVisible(i,false);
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
        void OpenBook()
        {
            if(!hud.IsPaused && phase!=Phase.Play)return;
            archive.Open(0);
        }
    }
}
