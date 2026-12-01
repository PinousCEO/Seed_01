using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed class ExpeditionHud : MonoBehaviour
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
        float previousScale,pauseAge;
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
        float attackGainTime;
        const float AttackNoticeDuration=1.15f;
        internal float HeaderDepth => header.rect.height - header.anchoredPosition.y;

        internal float FitBoards(float projectedTileAspect)
        {
            var size = safeContent.rect.size;
            float topInset = Mathf.Max(0f, -safeContent.offsetMax.y);
            if ((size == boardLayoutSize && Mathf.Approximately(topInset,lastTopInset)) || size.x < 1 || size.y < 1) return columnPitch;
            boardLayoutSize = size;
            lastTopInset = topInset;

            const float puzzleInset = 12f, fieldMargin = 32f;
            var rail = (RectTransform)battleRail.transform;
            const float controlHeight=58f, bankLip=40f;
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
        internal void ReservePinSpace(bool reserve)
        {
            var log=game.message.rectTransform;
            float left=reserve?95f:6f;
            if(Mathf.Approximately(log.offsetMin.x,left))return;
            log.offsetMin=new Vector2(left,log.offsetMin.y);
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
            traySeam.gameObject.SetActive(false);
            menu.SetActive(false);
            ledger.Initialize(owner);
            pause.onClick.AddListener(Pause);
            resume.onClick.AddListener(Resume);
            sound.onClick.AddListener(ToggleSound);
            var sample = game.gemFx.chime;
            sample.mute = GuildSettings.EffectsMuted;
            sample.ignoreListenerPause = true;
            sample.clip = Resources.Load<AudioClip>("Audio/SFX/Interface/tap");
            RefreshSound();
            FitSafeArea();
        }

        public void BattleStatus(BellBattle battle,int turn,bool canPause)
        {
            battleControls.gameObject.SetActive(!game.Finished);
            chapter.text=$"라운드 {battle.room} / {battle.RoundLimit}  ·  "+battle.EncounterName;
            game.roomTitle.text=battle.Location;
            turnBadge.SetActive(true);
            game.gate.text=turn+"턴";
            pause.gameObject.SetActive(canPause);
            battleRail.SetActive(!game.Finished);
        }

        internal void CancelBoardInput()
        {
            game.CancelBoardGesture();
            InputVersion++;
        }

        public void Pause()
        {
            if(paused || !game.CanPause || game.archive.IsOpen)return;
            CancelBoardInput();
            paused=true;pauseAge=0;ledger.Hide();
            previousScale=Time.timeScale;
            previousAudioPause=AudioListener.pause;
            Time.timeScale=0;
            AudioListener.pause=true;
            var b=game.Battle;
            menuLocation.text=game.roomTitle.text+"   /   "+game.gate.text;
            story.text=b.RoundStory;
            menuObjective.text=chapter.text+"\n"+b.Objective;
            foreach(var face in squadFaces)face.enabled=false;
            for(int i=0;i<b.Party.Length;i++)
            {
                int itemId=game.Profile.BattleWeapon(b.Party[i])?.id ?? b.Party[i];
                squadFaces[i].enabled=true;
                squadFaces[i].sprite=game.progression.EquipmentIcon(itemId);
            }
            heroWeave.text="공격력 "+b.AttackPower+"   ·   HP "+b.hp+" / "+b.HealthLimit+"   ·   증강 "+b.cards.Count;
            menu.transform.SetAsLastSibling();
            menu.SetActive(true);
        }

        public void Resume()
        {
            if(!paused || game.archive.IsOpen)return;
            RestoreClock();
            menu.SetActive(false);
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
        void RefreshSound(){soundLabel.text=game.gemFx.chime.mute?"효과음  꺼짐":"효과음  켜짐";}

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
        void Update()
        {
            FitSafeArea();
            UpdateAttackGain();
            if(paused && menu.transform.childCount>0){
                pauseAge=Mathf.Min(1,pauseAge+Time.unscaledDeltaTime/.20f);
                float scale=Mathf.Min(1f,Mathf.Min((safeContent.rect.width-16)/580f,(safeContent.rect.height-20)/740f));
                var page=ledger.sheet.activeSelf?ledger.sheet.transform:menu.transform.GetChild(0);
                page.localScale=Vector3.one*scale*Mathf.Lerp(.93f,1,Mathf.SmoothStep(0,1,pauseAge));
            }
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if(paused && ledger.sheet.activeSelf)ledger.Hide();
            else if(game.archive.IsOpen)game.archive.Close();
            else if(paused)Resume();
            else Pause();
        }
        void OnApplicationPause(bool background){if(background && game)Pause();}
        void OnDisable()
        {
            if(attackGain){attackGain.enabled=false;attackGainTime=0;game.message.canvasRenderer.SetAlpha(1);}
            if(paused){RestoreClock();menu.SetActive(false);}
        }
    }
}
