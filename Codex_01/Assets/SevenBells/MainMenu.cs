using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu : MonoBehaviour
    {
        public Font font;
        public Sprite[] relics, weaveRelics, spellIcons;
        public Texture2D[] destinations;
        public Material[] encounterArt;

        ExpeditionProfile profile;
        RectTransform root, safe, pages;
        Rect lastSafe;
        Vector2 lastCanvas;
        internal enum Page { Gear, Accessories, Pets, Expedition, Dungeon, Summon, Shop }
        static readonly (string label, string location, MenuTileWipe.Motif transition)[] Navigation = {
            ("장비", "장비", MenuTileWipe.Motif.Forge),
            ("장신구", "장신구", MenuTileWipe.Motif.Compass),
            ("펫", "펫", MenuTileWipe.Motif.Watermill),
            ("원정", "원정 광장", MenuTileWipe.Motif.Chart),
            ("던전", "성장 던전", MenuTileWipe.Motif.Sluice),
            ("소환", "소환", MenuTileWipe.Motif.Summon),
            ("상점", "조합 상점", MenuTileWipe.Motif.Market)
        };
        readonly GuildNavigationEmblem[] tabIcons = new GuildNavigationEmblem[Navigation.Length];
        readonly Text[] tabLabels = new Text[Navigation.Length];
        readonly RectTransform[] tabMarks = new RectTransform[Navigation.Length];
        CanvasGroup menuContent;
        Text currentLocation;
        Page tab;
        int selectedSocket;
        string receipt;
        GearItem focus;
        Image startButton;
        RectTransform overlay;
        bool leaving;

        static readonly Color Ink = GuildTheme.Ink, Panel = GuildTheme.Slate, PanelLight = GuildTheme.Tile,
            Gold = GuildTheme.Rose, Cream = GuildTheme.White, Muted = GuildTheme.Muted;

        void Awake()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            profile = GuestSession.TakeProfile() ?? ExpeditionProfile.Load();
            PlayJournal.Visit();
            PlayJournal.Orders(profile.TodayOrders);
            accessoryFilter = AllCategories;
            focus = profile.InSlot(selectedSocket);
            Build();
            StartGuildAudio();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-shopPreview")>=0){
                shopSection=4;
                ShowPage(Page.Shop);
                return;
            }
#endif
            bool openDungeons = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dungeonMenu") >= 0;
            returnFocus=ExpeditionEntry.ReturnDungeon;
            ExpeditionEntry.ReturnDungeon=0;
            bool gear=ExpeditionEntry.ReturnGear;
            ExpeditionEntry.ReturnGear=false;
            if(ExpeditionEntry.ReturnTrips && fromKeyRoutes && !gear){
                ExpeditionEntry.ReturnTrips=false;
                dungeonFilter=DungeonFilter.Key;
                openDungeons=true;
            }
            fromKeyRoutes=false;
            if(gear)ShowUpgradeItem();
            else ShowPage(openDungeons || returnFocus>0 ? Page.Dungeon : Page.Expedition);
            if(ExpeditionEntry.ReturnTrips){ExpeditionEntry.ReturnTrips=false;OpenDesk(Desk.Trails);}
            if(ExpeditionEntry.ReturnFestival)
            {
                ExpeditionEntry.ReturnFestival=false;
                if(tab==Page.Expedition)ShowJournal(3);
            }
        }

        // ---------- 뼈대 ----------
        void Build()
        {
            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280); scaler.matchWidthOrHeight = .5f;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Apply the configured scale before FitMenu measures the canvas on the first frame.
            Canvas.ForceUpdateCanvases();
            var canvasRect = (RectTransform)canvasGo.transform;
            if (!FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>())
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var matte = UiKit.Rect("Letterbox",canvasRect).gameObject.AddComponent<Image>();
            matte.color=new Color32(24,65,70,255);matte.raycastTarget=false;
            UiKit.Fill(matte.rectTransform);
            safe = UiKit.Rect("SafeArea", canvasRect);
            root = UiKit.Rect("Headquarters", safe);
            FitMenu();
            BuildPlazaChrome();
        }

        static Image Picture(string name,Transform parent,string resource)
        {
            var picture=UiKit.Rect(name,parent).gameObject.AddComponent<Image>();
            picture.sprite=WatermillArt.Get(resource);picture.raycastTarget=false;return picture;
        }

        void FitMenu()
        {
            var parent = (RectTransform)safe.parent;
            var area = Screen.safeArea;
            var size = parent.rect.size;
            if (size == lastCanvas && area == lastSafe) return;
            lastCanvas = size; lastSafe = area;
            var screen = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            UiKit.Place(safe, area.min / screen, area.max / screen, Vector2.zero, Vector2.zero);
            var safeSize = Vector2.Scale(size, area.size / screen);
            float scale = Mathf.Max(.01f, Mathf.Min(safeSize.x / 720f, safeSize.y / 1280f));
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.sizeDelta = new Vector2(720, safeSize.y / scale);
            root.localScale = Vector3.one * scale;
            if(gearWheel && gearWheel.gameObject.activeInHierarchy)DrawEquipmentWheel();
        }

        void Open(Page page, int? socket = null)
        {
            if (leaving || overlay || MenuTileWipe.Playing) return;
            ClearExit();
            if (page == tab)
            {
                if (socket.HasValue) ShowPage(page, socket);
                else if(page==Page.Dungeon && mapSelection>0)CloseDungeonDetails();
                return;
            }
            var prepare = PageGate(page) is JourneyFeature feature && profile.HasAccess(feature) ? GameContent.PrepareWorkshop(destroyCancellationToken)
                : System.Threading.Tasks.Task.CompletedTask;
            MenuTileWipe.Play(Navigation[(int)page].transition, menuContent, prepare, ContentUnavailable, () => ShowPage(page, socket));
        }

        void EnterBattle()
        {
            var prepare=GameContent.PrepareBattle(profile,destroyCancellationToken);
            MenuTileWipe.Play(Navigation[(int)tab].transition,menuContent,prepare,ContentUnavailable);
        }

        void ContentUnavailable(bool cancelled)
        {
            fromKeyRoutes=false;
            if(leaving)ExpeditionEntry.Prepare(0,1);
            leaving=false;
            if(cancelled)return;
            var card=OpenMenuPostcard();
            card.Section("ContentError",GuildSettings.Copy("게임 자료를 불러오지 못했어요","Unable to load game files"));
            BookNote(card,"Help",GuildSettings.Copy("네트워크와 저장 공간을 확인한 후 다시 시도해 주세요.","Check your connection and free space, then try again."));
            var close=card.Button(card.Row("Actions",86),"CloseButton",GuildSettings.Copy("확인","OK"),true);
            close.onClick.AddListener(DismissPlaza);
            card.Finish(close,true);
        }

        void ShowPage(Page page, int? socket = null)
        {
            var gate=PageGate(page);
            bool working=gate.HasValue && profile.HasAccess(gate.Value);
            if(working)profile.ReadLesson(gate.Value);
            else if(gate.HasValue)PlayJournal.Update(d=>d.lockedOpens++);
            // Keep a closed pool selected through a refresh, but start a new visit at an available desk.
            if(page==Page.Summon && !profile.HasAccess(SummonGate(summonPool)))summonPool=0;
            if(page!=Page.Dungeon)ExpeditionEntry.UpgradeItem=0;
            if (working && (socket.HasValue || (page != tab && (page == Page.Gear || page == Page.Accessories))))
            {
                selectedSocket = socket ?? DefaultSocket(page);
                gearScrollPosition = 1;
            }
            if(page!=Page.Dungeon)mapSelection=0;
            if(!socket.HasValue || tab!=page)PlayJournal.Update(d=>{
                d.pages[(int)page]++;
                if(page==Page.Summon && working){
                    if(!profile.CanOpen(1))d.lackSingle++;
                    if(!profile.CanOpen(ExpeditionProfile.BundleDraws))d.lackBundle++;
                }
            });
            tab=page;receipt=null;
            if(page==Page.Expedition)PlayJournal.Reach(PlayJournal.First.Plaza);
            GuildMusic.Menu(page);
            UpdatePlazaChrome(page);
            enteringPage=true;
            BeginTabTransition();
            Refresh();
            if(!working)GameContent.ClearWorkshop();
            enteringPage=false;
        }

        void ShowUpgradeItem()
        {
            int uid=ExpeditionEntry.UpgradeItem;
            var item=profile.Gear.FirstOrDefault(g=>g.uid==uid);
            if(item==null){
                ShowPage(Page.Gear);
                return;
            }
            bool accessory=EquipmentCodex.IsAccessory(item.id);
            if(accessory)accessoryFilter=AllCategories;else weaponFilter=AllCategories;
            focus=item;
            ShowPage(accessory?Page.Accessories:Page.Gear,-1);
        }

        void Refresh()
        {
            ClearLockNotice();
            ClearInventory();
            refreshOnClose=false;
            RefreshWallet();
            for(int i=pages.childCount-1;i>=0;i--)
            {
                var child=pages.GetChild(i).gameObject;
                if(tab==Page.Expedition && plazaVillage && child==plazaVillage.gameObject)continue;
                child.SetActive(false);Destroy(child);
            }
            if(tab!=Page.Expedition)plazaVillage=null;
            startButton=null;
            dispatchWindow=null;
            summonFilm=null;
            if(tab==Page.Summon)lastDungeonDay=System.DateTime.Today;
            if(PageGate(tab) is JourneyFeature gate && !profile.HasAccess(gate)){
                ClosedWorkshop(pages,gate);
                return;
            }
            switch(tab)
            {
                case Page.Gear:
                case Page.Accessories: Equipment();break;
                case Page.Pets: Pets();break;
                case Page.Expedition: Adventure();break;
                case Page.Dungeon: Dungeons();break;
                case Page.Summon: Summon();break;
                case Page.Shop: Shop();break;
            }
        }

        void Update()
        {
            FitMenu();
            RefreshMenuDate();
            TickConstruction();
        }

        void Depart(int mode,int stage=1,int oaths=0)
        {
            if(leaving || MenuTileWipe.Playing || mode!=0 && !profile.CanEnterDungeon(mode,stage))return;
            leaving=true;
            GameSfx.Play("Guild/depart",.53f);
            StartCoroutine(Leave(mode,stage,oaths));
        }

        IEnumerator Leave(int mode,int stage,int oaths,FestivalRun festival=default)
        {
            if(startButton && GuildSettings.Motion)
            {
                GuildMotion.Stop(startButton.rectTransform);
                for(float t=0;t<.16f;t+=Time.unscaledDeltaTime)
                {
                    startButton.rectTransform.localScale=Vector3.one*(1-.045f*Mathf.Sin(Mathf.PI*t/.16f));
                    yield return null;
                }
                startButton.rectTransform.localScale=Vector3.one;
            }
            if(festival.Active)ExpeditionEntry.PrepareFestival(festival);
            else ExpeditionEntry.Prepare(mode,stage,oaths);
            EnterBattle();
        }

        void OpenGuide()
        {
            if (overlay || leaving) return;
            ClearExit();
            var rooms=new int[RaidCodex.Species.Length];
            try { using(var journal=EnemyJournal.Open())rooms=journal.FirstRooms(); }
            catch(System.Exception e){Debug.LogError("도감 읽기 실패: "+e.Message);}
            var cards=Enumerable.Range(0,BellCodex.Names.Length).Where(i=>PlayerPrefs.GetInt("SevenBells.Seen."+i)>0).ToArray();
            var book = FieldGuide.Show(root,font,rooms,id=>encounterArt[id].mainTexture,cards,WatermillArt.Augment,profile.Region,0,-1,DismissPlaza,augmentProgress:profile.AugmentProgress);
            overlay = (RectTransform)book.transform;
            menuContent.interactable = false;
            menuContent.blocksRaycasts = false;
            var close = book.GetComponentsInChildren<Button>().First(b => b.name == "CloseButton");
            if (UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        // ---------- 도구 ----------
        static Sprite EquipmentIcon(int item) => WatermillArt.ItemIcon(item);
        Text Text(Transform parent, string text, int size, Color color, Vector2 pos, TextAnchor align, float width = 520, Vector2? anchor = null, Vector2 offset = default, bool leftPivot = false)
        {
            var t = UiKit.Label("Label", parent, font, size, color, align);
            var a = anchor ?? new Vector2(.5f, .5f);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = a;
            t.rectTransform.pivot = leftPivot ? new Vector2(0, .5f) : new Vector2(.5f, .5f);
            t.rectTransform.sizeDelta = new Vector2(width, size * 2.6f);
            t.rectTransform.anchoredPosition = pos + offset;
            GuildIcons.Set(t,text); t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        Image Button(Transform parent, string name, string label, Color color, Vector2 pos, Vector2 size, int fontSize, UnityEngine.Events.UnityAction action, Vector2? anchor = null, Color? ink = null, Vector2 offset = default)
        {
            bool primary = color == Gold, live = primary || color == PanelLight || color.r > .4f;
            var face = UiKit.Panel(name, parent, primary ? Color.clear : live ? color : GuildTheme.Tile, 9);
            Anchor(face.rectTransform, anchor ?? Middle, pos + offset, size);
            var t = UiKit.Label("Label", face.transform, font, fontSize, ink ?? (primary ? GuildTheme.BrassInk : live ? Cream : Muted), TextAnchor.MiddleCenter);
            UiKit.Fill(t.rectTransform,3); GuildIcons.Set(t,label);
            var button=Click(face,action);
            if(primary)button.targetGraphic=GuildTheme.Inlay(face.transform,GuildPostcardGraphic.Print.Primary);
            button.interactable=live;
            return face;
        }
        static Button Click(Image face, UnityEngine.Events.UnityAction action, bool tap = true)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            if(face.name!="DismissActions")GuildPress.Bind(button);
            if (tap) button.onClick.AddListener(PlayMenuTap);
            button.onClick.AddListener(action);
            return button;
        }
        static bool WithCue(bool success,string key)
        {
            if(success)GameSfx.Play(key,.60f,priority:133);
            return success;
        }

        static void PlayMenuTap() => GameSfx.Play("Interface/tap", .48f, priority: 184);

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = size; rt.anchoredPosition = pos;
        }
    }
}
