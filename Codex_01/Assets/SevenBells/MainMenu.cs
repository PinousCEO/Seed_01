using System.Collections;
using System.Collections.Generic;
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
        RectTransform root, safe, pages, backdrop;
        Image scenery;
        Rect lastSafe;
        Vector2 lastCanvas;
        enum Page { Gear, Accessories, Pets, Expedition, Dungeon, Summon, Shop }
        static readonly (string label, string location, string icon, string backdrop, MenuTileWipe.Motif transition)[] Navigation = {
            ("장비", "장비 공방", "Plaza/gear", "workshop", MenuTileWipe.Motif.Forge),
            ("장신구", "장신구 공방", "Plaza/accessories", "GearUI/jewelryWorkshop", MenuTileWipe.Motif.Compass),
            ("펫", "펫", "Plaza/pets", "home", MenuTileWipe.Motif.Watermill),
            ("원정", "조합 광장", "Plaza/expedition", "Plaza/courtyard", MenuTileWipe.Motif.Chart),
            ("던전", "던전", "Plaza/dungeon", "dungeon", MenuTileWipe.Motif.Sluice),
            ("소환", "소환", "Plaza/summon", "treasury", MenuTileWipe.Motif.Summon),
            ("상점", "상점", "Plaza/shop", "market", MenuTileWipe.Motif.Market)
        };
        readonly List<Image> tabIcons = new List<Image>();
        readonly List<Text> tabLabels = new List<Text>();
        readonly Image[] tabMarks = new Image[Navigation.Length];
        CanvasGroup menuContent;
        Text currentLocation, gold, stones, keys;
        Page tab;
        int selectedSocket;
        string receipt;
        GearItem focus;
        Image startButton;
        RectTransform overlay;
        bool leaving;

        static readonly Color Ink = new Color32(31, 40, 40, 255), Panel = new Color32(26, 54, 59, 248), PanelLight = new Color32(38, 117, 118, 255),
            Gold = new Color32(255, 200, 74, 255), Cream = new Color32(250, 240, 214, 255), Muted = new Color32(212, 229, 218, 255);

        void Awake()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            profile = ExpeditionProfile.Load();
            var firstAccessory = profile.EquippedAccessories.FirstOrDefault()
                ?? profile.Gear.FirstOrDefault(g => EquipmentCodex.IsAccessory(g.id));
            accessoryFilter = firstAccessory == null ? EquipmentCodex.WeaponSlots : EquipmentCodex.Slot(firstAccessory.id);
            focus = profile.InSlot(selectedSocket);
            Build();
            StartGuildAudio();
            ShowPage(Page.Expedition);
        }

        // ---------- 뼈대 ----------
        void Build()
        {
            var canvasGo = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280); scaler.matchWidthOrHeight = .5f;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var canvasRect = (RectTransform)canvasGo.transform;
            if (!FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>())
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var matte = UiKit.Panel("Letterbox", canvasRect, new Color32(24, 44, 53, 255), 0);
            UiKit.Fill(matte.rectTransform);
            backdrop = UiKit.Rect("SceneryViewport", canvasRect);
            backdrop.gameObject.AddComponent<RectMask2D>();
            scenery = UiKit.Rect("Backdrop", backdrop).gameObject.AddComponent<Image>();
            scenery.raycastTarget = false;
            BuildMenuMotion();
            var crop = scenery.gameObject.AddComponent<AspectRatioFitter>();
            crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            crop.aspectRatio = 9f / 16f;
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
            float halfWidth = Mathf.Min(size.x, size.y * 9f / 16f) * .5f;
            UiKit.Place(backdrop, new Vector2(.5f,0), new Vector2(.5f,1),
                new Vector2(-halfWidth,0), new Vector2(halfWidth,0));
            var screen = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            UiKit.Place(safe, area.min / screen, area.max / screen, Vector2.zero, Vector2.zero);
            var safeSize = Vector2.Scale(size, area.size / screen);
            float scale = Mathf.Max(.01f, Mathf.Min(safeSize.x / 720f, safeSize.y / 1280f));
            root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
            root.sizeDelta = new Vector2(720, safeSize.y / scale);
            root.localScale = Vector3.one * scale;
        }

        void Open(Page page, int? socket = null)
        {
            if (leaving || overlay || MenuTileWipe.Playing) return;
            if (page == tab)
            {
                if (socket.HasValue) ShowPage(page, socket);
                return;
            }
            MenuTileWipe.Play(Navigation[(int)page].transition, menuContent, () => ShowPage(page, socket));
        }

        void ShowPage(Page page, int? socket = null)
        {
            if (socket.HasValue || (page != tab && (page == Page.Gear || page == Page.Accessories)))
            {
                selectedSocket = socket ?? DefaultSocket(page);
                gearScrollPosition = 1;
            }
            tab=page;receipt=null;
            scenery.sprite=WatermillArt.Get(Navigation[(int)tab].backdrop);
            SetPageMotion(page);
            UpdatePlazaChrome(page);
            Refresh();
        }

        void RefreshWallet()
        {
            gold.text = profile.Gold.ToString("N0");
            stones.text = profile.Stones.ToString("N0");
            keys.text = profile.Keys.ToString("N0");
        }

        void Refresh()
        {
            RefreshWallet();
            for(int i=pages.childCount-1;i>=0;i--)
            {
                var child=pages.GetChild(i).gameObject;child.SetActive(false);Destroy(child);
            }
            startButton=null;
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
            AnimateMenuLight();
        }

        void Header(string title,string detail)
        {
            var flag=Picture("LocationBanner",pages,"pennant");
            Anchor(flag.rectTransform,new Vector2(.5f,1),new Vector2(0,-65),new Vector2(442,120));
            var small=Text(flag.transform,detail,19,WatermillArt.Gold,new Vector2(0,17),TextAnchor.MiddleCenter,385);
            var large=Text(flag.transform,title,39,Cream,new Vector2(0,-14),TextAnchor.MiddleCenter,391);
            WatermillArt.Lettering(small);WatermillArt.Lettering(large);
        }

        void Depart(int mode)
        {
            if(leaving || MenuTileWipe.Playing)return;
            leaving=true;
            StartCoroutine(Leave(mode));
        }

        IEnumerator Leave(int mode)
        {
            if(startButton)
                for(float t=0;t<.16f;t+=Time.unscaledDeltaTime)
                {
                    startButton.rectTransform.localScale=Vector3.one*(1-.045f*Mathf.Sin(Mathf.PI*t/.16f));
                    yield return null;
                }
            MenuTileWipe.Play(Navigation[(int)tab].transition, menuContent, () => ExpeditionEntry.Mode = mode, enterBattle:true);
        }

        void OpenGuide()
        {
            if (overlay || leaving) return;
            var rooms=new int[RaidCodex.Species.Length];
            try { using(var journal=EnemyJournal.Open())rooms=journal.FirstRooms(); }
            catch(System.Exception e){Debug.LogError("도감 읽기 실패: "+e.Message);}
            var cards=Enumerable.Range(0,BellCodex.Names.Length).Where(i=>PlayerPrefs.GetInt("SevenBells.Seen."+i)>0).ToArray();
            var book = FieldGuide.Show(root,font,rooms,id=>encounterArt[id].mainTexture,cards,WatermillArt.Augment,profile.Region,0,-1,ClosePlazaDialog,augmentProgress:profile.AugmentProgress);
            overlay = (RectTransform)book.transform;
            menuContent.interactable = false;
            menuContent.blocksRaycasts = false;
            var close = book.GetComponentsInChildren<Button>().First(b => b.name == "CloseButton");
            if (UnityEngine.EventSystems.EventSystem.current)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        void Dungeons()
        {
            Header("수문 지하 던전",RaidCodex.Routes[profile.Region]);
            for(int i=0;i<2;i++)
            {
                int mode=i+1;bool vault=mode==1;
                var place=new Vector2(vault?-.245f:.245f,0);
                string title=vault?"금화금고":"각인의 시련";
                var button=Button(pages,vault?"SilverVault":"EngravingTrial",title,Gold,new Vector2(place.x*700,0),new Vector2(284,80),31,
                    ()=>Depart(mode),new Vector2(.5f,.38f));
                var ribbon=Picture("DungeonReward",button.transform,"pennant");
                Anchor(ribbon.rectTransform,new Vector2(.5f,0),new Vector2(0,-39),new Vector2(286,60));
                Text(ribbon.transform,(vault?"3라운드":"5라운드")+"   ·   "+ExpeditionProfile.DungeonLoot(mode,profile.Region),19,Cream,Vector2.zero,TextAnchor.MiddleCenter,257);
            }
            // The Silent Belfry: shadow seals on the board, oaths for a better reward, daily entries.
            var belfry=Button(pages,"SilentBelfry","침묵의 종탑",Gold,new Vector2(0,0),new Vector2(330,84),32,OpenBelfry,new Vector2(.5f,.22f));
            var banner=Picture("DungeonReward",belfry.transform,"pennant");
            Anchor(banner.rectTransform,new Vector2(.5f,0),new Vector2(0,-39),new Vector2(420,60));
            Text(banner.transform,Belfry.Open+"단계   ·   오늘 보상 "+Belfry.FreeLeft+"/"+Belfry.FreeEntries+(Belfry.Passes>0?"  +"+Belfry.Passes:""),19,Cream,Vector2.zero,TextAnchor.MiddleCenter,400);
        }

        int belfryStage, belfryOaths;
        void OpenBelfry()
        {
            if(belfryStage<1 || belfryStage>Belfry.Open)belfryStage=Belfry.Open;
            var p=PlazaDialog("침묵의 종탑",860);if(!p)return;
            void Reopen(){ClosePlazaDialog();OpenBelfry();}
            Text(p,"몬스터가 성문에 가까워질수록 그 열의 보석이\n위에서부터 봉인됩니다. 사슬의 상하좌우에서\n매치하면 그 칸이 열리고 종이 하나 켜집니다.\n종 일곱 개가 켜지면 타종: 전체 피해 + 한 칸 밀어내기",19,Cream,new Vector2(0,-136),TextAnchor.MiddleCenter,470,new Vector2(.5f,1));
            // stage
            var prev=DialogButton(p,"BelfryStageDown","◀",196,()=>{belfryStage--;Reopen();});
            Anchor((RectTransform)prev.transform,Vector2.one*.5f,new Vector2(-170,196),new Vector2(70,60));prev.interactable=belfryStage>1;
            var next=DialogButton(p,"BelfryStageUp","▶",196,()=>{belfryStage++;Reopen();});
            Anchor((RectTransform)next.transform,Vector2.one*.5f,new Vector2(170,196),new Vector2(70,60));next.interactable=belfryStage<Belfry.Open;
            Text(p,belfryStage+"단계",34,Gold,new Vector2(0,196),TextAnchor.MiddleCenter,240,Vector2.one*.5f);
            Text(p,"5라운드  ·  몬스터 체력 +"+Belfry.StageHealthPercent*(belfryStage-1)+"%",18,Muted,new Vector2(0,150),TextAnchor.MiddleCenter,440,Vector2.one*.5f);
            // oaths
            Text(p,"맹세  ·  하나마다 은화 보상 +"+Belfry.OathBonusPercent+"%",21,Cream,new Vector2(0,104),TextAnchor.MiddleCenter,440,Vector2.one*.5f);
            for(int i=0;i<Belfry.OathNames.Length;i++)
            {
                int bit=1<<i;bool sworn=(belfryOaths&bit)!=0;
                var face=UiKit.Panel("Oath"+i,p,sworn?new Color32(150,104,44,255):new Color32(45,74,79,255),14);
                Anchor(face.rectTransform,Vector2.one*.5f,new Vector2(0,50-i*62),new Vector2(440,54));
                Text(face.transform,(sworn?"◆ ":"◇ ")+Belfry.OathNames[i],22,sworn?Cream:Muted,new Vector2(-206,0),TextAnchor.MiddleLeft,190,Vector2.one*.5f,default,true);
                Text(face.transform,Belfry.OathRules[i],17,sworn?Cream:Muted,new Vector2(82,0),TextAnchor.MiddleRight,250,Vector2.one*.5f);
                Click(face,()=>{belfryOaths^=bit;Reopen();});
            }
            // reward and entry
            Text(p,"보상  ·  "+Belfry.Loot(belfryStage,belfryOaths),23,Gold,new Vector2(0,-212),TextAnchor.MiddleCenter,460,Vector2.one*.5f);
            Text(p,"오늘 보상 "+Belfry.FreeLeft+"/"+Belfry.FreeEntries+(Belfry.Passes>0?"  ·  광고 입장권 "+Belfry.Passes:"")+"  ·  패배하면 횟수를 쓰지 않습니다",17,Muted,new Vector2(0,-246),TextAnchor.MiddleCenter,470,Vector2.one*.5f);
            if(Belfry.CanEnter)
                DialogButton(p,"EnterBelfry","입장",-306,()=>{
                    BelfryEntry.Stage=belfryStage;BelfryEntry.Oaths=belfryOaths;
                    ClosePlazaDialog();Depart(Belfry.Mode);
                });
            else
            {
                bool open=RewardedAds.Available(AdPlacement.DungeonEntry);
                var watch=DialogButton(p,"WatchAdBelfry","광고 보고 입장권 받기",-306,()=>RewardedAds.Show(AdPlacement.DungeonEntry,()=>{Belfry.AddPass();Reopen();}));
                Anchor((RectTransform)watch.transform,Vector2.one*.5f,new Vector2(0,-306),new Vector2(340,66));watch.interactable=open;
                Text(p,RewardedAds.Status(AdPlacement.DungeonEntry),16,Muted,new Vector2(0,-350),TextAnchor.MiddleCenter,440,Vector2.one*.5f);
            }
        }

        void ShowResults(string title, List<GearItem> items)
        {
            ShowLoot(title,items.Select(GearLoot).ToList());
        }
        void ShowLoot(string title,List<Loot> items)
        {
            Refresh();
            if (overlay) Destroy(overlay.gameObject);
            var dim = UiKit.Panel("Result", root, new Color(0, 0, 0, .78f), 0); overlay = dim.rectTransform; UiKit.Fill(overlay); dim.raycastTarget = true;
            bool single=items.Count==1;
            int rows=(items.Count+4)/5;
            var paper=Picture("LootJournal",overlay,"journal");
            Anchor(paper.rectTransform,Vector2.one*.5f,Vector2.zero,single?new Vector2(518,628):new Vector2(664,295+Mathf.Min(rows,2)*155));
            Text(paper.transform,title,34,Ink,new Vector2(0,-78),TextAnchor.MiddleCenter,single?390:510,new Vector2(.5f,1));
            var entries=paper.rectTransform;
            float offsetY=0;
            if(rows>2)
            {
                var view=UiKit.Panel("MergeResults",entries,Color.clear,0);
                view.raycastTarget=true;
                Anchor(view.rectTransform,new Vector2(.5f,1),new Vector2(0,-126),new Vector2(584,340));
                view.rectTransform.pivot=new Vector2(.5f,1);
                view.gameObject.AddComponent<RectMask2D>();
                entries=UiKit.Rect("ItemList",view.transform);
                Anchor(entries,new Vector2(.5f,1),Vector2.zero,new Vector2(584,rows*155+24));
                entries.pivot=new Vector2(.5f,1);
                var scroll=view.gameObject.AddComponent<ScrollRect>();
                scroll.viewport=view.rectTransform;scroll.content=entries;scroll.horizontal=false;
                scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
                offsetY=126;
            }
            for(int i=0;i<items.Count;i++)
            {
                var item=items[i];int row=i/5,cols=Mathf.Min(5,items.Count-row*5);
                float x=(i%5-(cols-1)*.5f)*114;
                var image=UiKit.Rect("LootItem" + i,entries).gameObject.AddComponent<Image>();
                image.sprite=item.icon;image.raycastTarget=false;image.preserveAspect=true;
                Anchor(image.rectTransform,new Vector2(.5f,1),new Vector2(x,single?-260:offsetY-188-row*155),Vector2.one*(single?204:84));
                var name=Text(entries,item.name,single?35:18,Ink,
                    new Vector2(x,single?-399:offsetY-247-row*155),TextAnchor.MiddleCenter,single?415:109,new Vector2(.5f,1));
                name.resizeTextForBestFit=true;name.resizeTextMinSize=single?27:13;name.resizeTextMaxSize=single?35:18;
                var ribbon=Picture("Rarity",entries,"pennant");
                Anchor(ribbon.rectTransform,new Vector2(.5f,1),new Vector2(x,single?-453:offsetY-281-row*155),single?new Vector2(211,46):new Vector2(99,31));
                string rank=EquipmentCodex.TierNames[item.tier];
                var lootLabel=Text(ribbon.transform,item.detail.Length==0?rank:rank+" · "+item.detail,
                    single?23:16,Cream,Vector2.zero,TextAnchor.MiddleCenter,single?180:103);
                lootLabel.rectTransform.sizeDelta=new Vector2(single?180:94,single?34:22);
                lootLabel.verticalOverflow=VerticalWrapMode.Truncate;
                lootLabel.resizeTextForBestFit=true;lootLabel.resizeTextMinSize=single?15:10;lootLabel.resizeTextMaxSize=single?23:16;
            }
            Button(paper.transform,"ConfirmButton","확인",Gold,new Vector2(0,77),new Vector2(250,67),29,()=>
            {
                overlay.gameObject.SetActive(false);Destroy(overlay.gameObject);overlay=null;Refresh();
            },new Vector2(.5f,0));
        }

        // ---------- 도구 ----------
        static Image Skin(Image img, string name, Color? tint = null)
        {
            WatermillArt.Plate(img,name);
            if (tint.HasValue) img.color = tint.Value;
            return img;
        }
        Sprite EquipmentIcon(int item) => WatermillArt.Gear(item,spellIcons,relics);
        Text Text(Transform parent, string text, int size, Color color, Vector2 pos, TextAnchor align, float width = 520, Vector2? anchor = null, Vector2 offset = default, bool leftPivot = false)
        {
            var t = UiKit.Label("Label", parent, font, size, color, align);
            var a = anchor ?? new Vector2(.5f, .5f);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = a;
            t.rectTransform.pivot = leftPivot ? new Vector2(0, .5f) : new Vector2(.5f, .5f);
            t.rectTransform.sizeDelta = new Vector2(width, size * 2.6f);
            t.rectTransform.anchoredPosition = pos + offset;
            t.text = text; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        Image Button(Transform parent, string name, string label, Color color, Vector2 pos, Vector2 size, int fontSize, UnityEngine.Events.UnityAction action, Vector2? anchor = null, Color? ink = null, Vector2 offset = default)
        {
            var face = UiKit.Panel(name, parent, color, (int)Mathf.Min(28, size.y * .4f));
            Anchor(face.rectTransform, anchor ?? new Vector2(.5f, .5f), pos + offset, size);
            bool goldFace = color == Gold, live = color == Gold || color == PanelLight || color.r > .4f;
            Skin(face, goldFace ? "brass" : live ? "enamel" : "slate", live ? Color.white : new Color(.75f, .75f, .75f));
            var t = UiKit.Label("Label", face.transform, font, fontSize, goldFace ? new Color32(70, 38, 10, 255) : live ? Cream : Muted, TextAnchor.MiddleCenter); UiKit.Fill(t.rectTransform); t.text = label; t.lineSpacing = .9f;
            if (!goldFace) { var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .45f); o.effectDistance = new Vector2(1.5f, -1.5f); }
            Click(face, action).interactable = live;
            return face;
        }
        static Button Click(Image face, UnityEngine.Events.UnityAction action, bool tap = true)
        {
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            if (tap) button.onClick.AddListener(PlayMenuTap);
            button.onClick.AddListener(action);
            return button;
        }
        static void PlayMenuTap() => GameSfx.Play("Interface/tap", .48f, priority: 184);

        static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(.5f, .5f); rt.sizeDelta = size; rt.anchoredPosition = pos;
        }
    }
}
