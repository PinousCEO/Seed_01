using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class ExpeditionHud : MonoBehaviour
    {
        public RectTransform safeContent;
        [SerializeField] RectTransform header, battleControls, puzzleTray, traySeam, runeBoard;
        public MonsterDamageLedger ledger;
        public Image[] squadFaces;
        public Text chapter, story, menuLocation, menuObjective, soundLabel, heroWeave;
        public GameObject menu, battleRail, turnBadge;
        public Button pause, resume, sound;
        SevenBellsGame game;
        Canvas canvas;
        bool paused, previousAudioPause;
        float previousScale;
        bool combatHeld;
        float scaleBeforeHold;
        Rect lastSafeArea;
        Vector2Int lastScreen;
        Vector2 lastCanvasSize;
        float lastCanvasScale;
        Vector2 boardLayoutSize;
        float lastTopInset;
        float columnPitch;
        Text attackGain;
        RectTransform weakLane;
        // Align the bonus with the puzzle column that earns it, even after a safe area change.
        void UpdateLaneBonus()
        {
            var b=game.Battle;
            bool active=b!=null && b.MovingHeart && b.HeartLane>=0 && game.ReadyForMove
                && !paused && !combatHeld && game.message.enabled && string.IsNullOrEmpty(game.message.text) && attackGainTime<=0;
            if(!active){
                if(weakLane && weakLane.gameObject.activeSelf)weakLane.gameObject.SetActive(false);
                return;
            }
            if(!weakLane){
                weakLane=GuildPostcard.Plate(battleControls,"WeakLane",0,0,80,37,GuildPostcard.Warm,.5f);
                weakLane.anchorMin=weakLane.anchorMax=new Vector2(.5f,0);
                var text=UiKit.Label("Bonus",weakLane,UiKit.SemiBold,22,GuildPostcard.Night,TextAnchor.MiddleCenter,FontStyle.Bold);
                text.text="+75%";UiKit.Fill(text.rectTransform);
            }
            if(!weakLane.gameObject.activeSelf)weakLane.gameObject.SetActive(true);
            float x=(b.HeartLane-(BellBattle.Columns-1)*.5f)*columnPitch;
            float width=Mathf.Min(78,columnPitch*.91f);
            weakLane.sizeDelta=new Vector2(width,36);
            weakLane.anchoredPosition=new Vector2(x,-15);
        }
        float attackGainTime;
        const float AttackNoticeDuration=1.15f;
        internal float HeaderDepth => header.rect.height - header.anchoredPosition.y;
        internal RectTransform PuzzleTray => puzzleTray;

        internal float FitBoards(float projectedTileAspect)
        {
            var size = safeContent.rect.size;
            float topInset = Mathf.Max(0f, -safeContent.offsetMax.y);
            if ((size == boardLayoutSize && Mathf.Approximately(topInset,lastTopInset)) || size.x < 1 || size.y < 1) return columnPitch;
            boardLayoutSize = size;
            lastTopInset = topInset;

            const float puzzleInset = 12f, fieldMargin = 32f;
            var rail = (RectTransform)battleRail.transform;
            const float controlHeight=BattleSkin.GaugeStripHeight, bankLip=40f;
            rail.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);
            rail.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,controlHeight);
            battleControls.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,controlHeight);
            float available = size.y - HeaderDepth - 2f * fieldMargin - 2f * puzzleInset - controlHeight - bankLip;
            columnPitch = Mathf.Max(1f, Mathf.Min((size.x - 92f) / BellBattle.Columns,
                available / (RuneBoard.Height + BellBattle.Rows * projectedTileAspect)));
            float gemHeight = RuneBoard.Height * columnPitch;
            float trayHeight = gemHeight + 2f * puzzleInset + bankLip;
            puzzleTray.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, trayHeight);
            rail.anchoredPosition = Vector2.up * trayHeight;
            battleControls.anchoredPosition = rail.anchoredPosition;
            traySeam.anchoredPosition = Vector2.up * (trayHeight - 1f);
            game.court.viewport.rectTransform.offsetMin = Vector2.up * (trayHeight + controlHeight);
            game.court.viewport.rectTransform.offsetMax = Vector2.up * topInset;
            float scale = columnPitch * RuneBoard.Width / runeBoard.rect.width;
            runeBoard.localScale = new Vector3(scale, scale, 1);
            runeBoard.anchoredPosition = Vector2.up * (trayHeight * .5f);
            var stage = (RectTransform)game.skillPanel.transform;
            stage.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, trayHeight);
            return columnPitch;
        }
        bool pinSpaceReserved;
        internal void ReservePinSpace(bool reserve,bool refresh=false)
        {
            // Reading the title's live offset during its entrance bakes the slide into its margin.
            if(!refresh && reserve==pinSpaceReserved)return;
            pinSpaceReserved=reserve;
            var title=game.roomTitle.rectTransform;
            GuildMotion.Stop(title);
            GuildMotion.Stop(chapter.rectTransform);
            float right=PurseMargin(reserve);
            title.offsetMax=new Vector2(right,title.offsetMax.y);
            chapter.rectTransform.offsetMax=new Vector2(right,chapter.rectTransform.offsetMax.y);
        }
        public bool IsPaused => paused;
        internal void PlayStarterSupport(int id)
        {
            if(id!=98){game.gateHealth.ShowSupportGain(id);return;}
            var log=game.message;
            if(!attackGain)
            {
                attackGain=UiKit.Rect("AttackGainReadout",log.rectTransform).gameObject.AddComponent<Text>();
                attackGain.raycastTarget=false;
                UiKit.Fill(attackGain.rectTransform);
                attackGain.font=log.font;attackGain.fontStyle=log.fontStyle;
                attackGain.fontSize=log.fontSize;attackGain.alignment=TextAnchor.MiddleCenter;
                attackGain.resizeTextForBestFit=true;
                attackGain.resizeTextMinSize=log.resizeTextMinSize;attackGain.resizeTextMaxSize=log.resizeTextMaxSize;
                WatermillArt.Lettering(attackGain);
                attackGain.enabled=false;
            }
            attackGain.text=game.progression.AttackGainText(game.Battle.AttackPower);
            attackGainTime=AttackNoticeDuration;
        }

        void UpdateAttackGain()
        {
            if(attackGainTime<=0)return;
            var log=game.message;
            bool visible=log.enabled && !game.progression.modal.activeSelf && !game.Finished;
            if(visible && !paused)attackGainTime=Mathf.Max(0,attackGainTime-Time.deltaTime);
            visible&=attackGainTime>0;
            if(visible!=attackGain.enabled)
            {
                attackGain.enabled=visible;
                log.canvasRenderer.SetAlpha(visible?0:1);
            }
            if(visible)
            {
                float elapsed=AttackNoticeDuration-attackGainTime;
                attackGain.color=Color.Lerp(WatermillArt.Gold,WatermillArt.Cream,Mathf.Clamp01(elapsed/.32f));
            }
        }
        internal void HoldCombat(bool hold)
        {
            if (hold == combatHeld) return;
            combatHeld = hold;
            if (hold) scaleBeforeHold = paused ? previousScale : Time.timeScale;
            float scale = hold ? 0f : scaleBeforeHold;
            if (paused) previousScale = scale;
            else Time.timeScale = scale;
        }
        public int InputVersion { get; private set; }

        public void Initialize(SevenBellsGame owner)
        {
            game=owner;
            canvas=owner.GetComponent<Canvas>();
            BattleSkin.StyleHeader(owner,header);
            traySeam.gameObject.SetActive(false);
            // The shipped scene still serializes the old pause panel and its children.
            menu.SetActive(false);
            menu=UiKit.Rect("PauseMenu",safeContent).gameObject;
            UiKit.Fill((RectTransform)menu.transform);
            menu.SetActive(false);
            GuildPress.Bind(pause);
            GuildPress.Bind(owner.threadButton);
            pause.onClick.AddListener(Pause);
            var sample = game.gemFx.chime;
            sample.mute = GuildSettings.EffectsMuted;
            sample.ignoreListenerPause = true;
            sample.clip = GameContent.Load<AudioClip>("Audio/SFX/Interface/tap");
            FitSafeArea();
        }

        int lastHudTurn=-1,lastHudRoom=-1;
        public void BattleStatus(BellBattle battle,int turn,bool canPause)
        {
            battleControls.gameObject.SetActive(!game.Finished);
            chapter.color=WatermillArt.Gold;
            chapter.text=battle.Timed?$"{Mathf.Max(0,20-battle.ExpeditionTurn)}턴 남음   ·   {battle.Points:N0} 피해":
                battle.TripMode==Trip.Tower?BellBattle.Trials[battle.Rule]:
                $"{battle.room}/{battle.RoundLimit}"+(battle.Dungeon>0?"  ·  "+battle.RoomProgress:"")+
                (battle.Warning>0?"   ! "+battle.NextPressure+"턴":"");
            game.roomTitle.text=game.Excursion?game.TripTitle:game.Festival.Active
                ? (game.Festival.Ranked?"주말 도전":"연습")+"  ·  누적 "+battle.ExpeditionTurn+"턴"
                : battle.Location;
            turnBadge.SetActive(true);
            game.gate.text=turn+"턴";
            if(lastHudRoom!=battle.room){
                lastHudRoom=battle.room;
                GuildMotion.Enter(chapter.rectTransform,Vector2.down*7,1,0,.22f,true);
                GuildMotion.Enter(game.roomTitle.rectTransform,Vector2.left*10,1,0,.21f,true);
            }
            if(lastHudTurn!=turn){
                lastHudTurn=turn;
                GuildMotion.Pulse(game.gate.rectTransform,.085f,0,.22f);
            }
            pause.gameObject.SetActive(canPause);
            battleRail.SetActive(!game.Finished);
        }

        internal void CancelBoardInput()
        {
            game.CancelBoardGesture();
            game.progression.CancelDraftPresses();
            InputVersion++;
        }

        public void Pause()
        {
            if(paused || !game.CanPause || game.archive.IsOpen)return;
            CancelBoardInput();
            paused=true;
            previousScale=Time.timeScale;
            previousAudioPause=AudioListener.pause;
            Time.timeScale=0;
            AudioListener.pause=true;
            var source=game.gemFx.chime;
            float gain=GuildSettings.Gain(SoundChannel.Effects);
            if(gain>0 && !previousAudioPause)
            {
                var cue=GameSfx.Clip("Guild/pause");
                source.volume=.48f*gain;
                if(cue)source.PlayOneShot(cue);
            }
            menu.transform.SetAsLastSibling();
            menu.SetActive(true);
            ShowPauseCard();
        }

        public void Resume()
        {
            if(!paused || game.archive.IsOpen)return;
            RestoreClock();
            GameSfx.Play("Guild/resume",.45f,priority:150);
            menu.SetActive(false);
            ClearPauseCards();
        }

        void RestoreClock()
        {
            if(!paused)return;
            paused=false;
            Time.timeScale=previousScale;
            AudioListener.pause=previousAudioPause;
        }
        void ToggleSound()
        {
            var source=game.gemFx.chime;
            source.Stop();
            source.mute=!source.mute;
            GuildSettings.EffectsMuted=source.mute;
            if (!source.mute && source.clip)
            {
                source.volume = .58f * GuildSettings.Gain(SoundChannel.Effects);
                source.Play();
            }
            RefreshSound();
        }
        void RefreshSound()
        {
            bool mute=game.gemFx.chime.mute;
            soundLabel.text=mute?"효과음 꺼짐":"효과음 켜짐";
            soundLabel.color=mute?GuildPostcard.Wine:GuildPostcard.Jade;
            sound.GetComponentInChildren<GuildPostcardGraphic>().Mark(mute?0:1);
        }

        void FitSafeArea()
        {
            if(!canvas)return;
            Rect safe=Screen.safeArea;
            var screen=new Vector2Int(Screen.width,Screen.height);
            var canvasSize=((RectTransform)canvas.rootCanvas.transform).rect.size;
            float scale=canvas.scaleFactor;
            if(safe.width<=0 || safe.height<=0 || canvasSize.x<=0 || canvasSize.y<=0)return;
            if(safe==lastSafeArea && screen==lastScreen && canvasSize==lastCanvasSize && Mathf.Approximately(scale,lastCanvasScale))return;
            lastSafeArea=safe;lastScreen=screen;lastCanvasSize=canvasSize;lastCanvasScale=scale;
            // The canvas scaler can settle a frame after the battle scene opens.
            if(safe.xMin<=0 && safe.yMin<=0 && safe.xMax>=screen.x && safe.yMax>=screen.y)
            {
                safeContent.offsetMin=Vector2.zero;
                safeContent.offsetMax=Vector2.zero;
                return;
            }
            var parent=(RectTransform)safeContent.parent;
            Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,safe.min,cam,out var lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,safe.max,cam,out var upper);
            safeContent.offsetMin=Vector2.Max(Vector2.zero,lower-parent.rect.min);
            safeContent.offsetMax=Vector2.Min(Vector2.zero,upper-parent.rect.max);
        }
        internal Button ReportClose { get; set; }

        void Update()
        {
            FitSafeArea();
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if(ContentTransfer.Showing)return;
            if(game.archive.IsOpen)game.archive.Close();
            else if(ReportClose && ReportClose.isActiveAndEnabled && ReportClose.IsInteractable())ReportClose.onClick.Invoke();
            else if(paused && page)BackToPause();
            else if(paused)Resume();
            else Pause();
        }
        // The board chooses its chain / transmutation caption during Update.
        // Settle the shared HUD space afterwards, irrespective of script order.
        void LateUpdate()
        {
            if(!game)return;
            UpdateAttackGain();
            UpdateLaneBonus();
            UpdateEffects();
        }
        void OnApplicationPause(bool background){if(background && game)Pause();}
        // A scene can unload during a pick, a fork or an essence cast before
        // its coroutine releases the combat clock. Time.timeScale spans scenes.
        void OnDestroy()=>HoldCombat(false);

        void OnDisable()
        {
            if(attackGain){attackGain.enabled=false;attackGainTime=0;game.message.canvasRenderer.SetAlpha(1);}
            if(paused){RestoreClock();menu.SetActive(false);ClearPauseCards();}
        }
    }
}
