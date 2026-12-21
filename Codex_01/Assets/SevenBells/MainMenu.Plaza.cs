using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        static readonly Vector2 TopLeft = new Vector2(0, 1), Bottom = new Vector2(.5f, 0);
        static readonly Color32 ParchmentInk = GuildTheme.Ink, TealInk = GuildTheme.SecondaryInk;
        const int HeaderHeight = 88, SideMargin = 24;
        const int DockHeight = 100, DockBottom = 30, FooterReserve = DockBottom + DockHeight + 10;
        const float EmblemHeight = 64, SelectedLift = 6;
        const float HeaderInset=18, TitleWidth=202, WalletWidth=404;
        readonly (RectTransform cell, RectTransform icon, Text amount)[] wallet = new (RectTransform, RectTransform, Text)[3];
        GameObject ledgerOpener;

        RawImage skyline;

        // Put the seam behind the wallet. The visible part above it should
        // contain just the canopy and hills, never the garden's stone arch.
        const float BankOverlap=10;
        static Rect PlazaSky(Texture art,float aspect,float exposed)
        {
            float ratio=aspect*art.height/art.width;
            float width=Mathf.Min(1,ratio*.14f/exposed);
            float height=width/ratio;
            return new Rect(Mathf.Clamp(.73f-width*.5f,0,1-width),1-height,width,height);
        }

        // Keep the wallet and navigation inside the safe area. Only the painting runs behind the camera.
        void FitSkyline()
        {
            if(!skyline)return;
            float height=HeaderHeight+Mathf.Max(0,1-lastSafe.yMax/Mathf.Max(1,Screen.height))*lastCanvas.y/root.localScale.y;
            UiKit.Place(skyline.rectTransform,Vector2.up,Vector2.one,Vector2.down*HeaderHeight,Vector2.up*(height-HeaderHeight));
            float aspect=root.rect.width/height;
            skyline.uvRect=tab==Page.Expedition && skyline.texture
                ?PlazaSky(skyline.texture,aspect,(height-HeaderHeight+6)/height)
                :WatermillArt.Cover(skyline.texture,aspect,.5f,1);
        }

        void BuildPlazaChrome()
        {
            var content = UiKit.Rect("MenuContent", root);
            UiKit.Fill(content);
            menuContent = content.gameObject.AddComponent<CanvasGroup>();
            skyline=UiKit.Rect("Skyline",content).gameObject.AddComponent<RawImage>();
            skyline.raycastTarget=false;
            var edge=UiKit.Panel("HeaderEdge",skyline.transform,new Color32(230,177,94,255),0);
            edge.raycastTarget=false;
            UiKit.Place(edge.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up*2);
            pages = UiKit.Rect("PageContent", content);
            UiKit.Place(pages, Vector2.zero, Vector2.one, Vector2.up * FooterReserve, Vector2.down * HeaderHeight);

            var header = GuildPostcardGraphic.Make("Header", content, GuildPostcardGraphic.Print.Header).rectTransform;
            FromTop(header, HeaderInset, HeaderInset, 6, 76);
            currentLocation = PlazaLabel(header, "", 31, GuildPostcardGraphic.Tide, 16, -38, TitleWidth-32);
            currentLocation.name = "Location";
            currentLocation.alignment=TextAnchor.MiddleCenter;
            currentLocation.alignByGeometry=true;
            var purse = UiKit.Rect("Wallet", header);
            Anchor(purse,new Vector2(0,.5f),new Vector2(TitleWidth+WalletWidth/2,0),new Vector2(WalletWidth,64));
            BuildWalletSlot(purse, 0, "Gold", "CoinStack");
            BuildWalletSlot(purse, 1, "Stones", "SealStones");
            BuildWalletSlot(purse, 2, "Keys", "ShopKey");
            BuildSettingsButton(header);

            var fade = GuildPostcardGraphic.Make("NavigationShade", content, GuildPostcardGraphic.Print.FooterFade).rectTransform;
            UiKit.Place(fade, Vector2.zero, Vector2.right, Vector2.zero, Vector2.up * FooterReserve);
            var dock = GuildPostcardGraphic.Make("NavigationDock", content, GuildPostcardGraphic.Print.Dock).rectTransform;
            UiKit.Place(dock, Vector2.zero, Vector2.right, new Vector2(SideMargin, DockBottom),
                new Vector2(-SideMargin, DockBottom + DockHeight));
            for (int i = 0; i < Navigation.Length; i++)
            {
                var page = (Page)i;
                var tile = UiKit.Panel("Nav" + page, dock, Color.clear, 0);
                UiKit.Place(tile.rectTransform, new Vector2((float)i / Navigation.Length, 0),
                    new Vector2((i + 1f) / Navigation.Length, 1), Vector2.zero, Vector2.zero);
                var mark = GuildPostcardGraphic.Make("Selection", tile.transform, GuildPostcardGraphic.Print.Selection).rectTransform;
                UiKit.Fill(mark);
                tabMarks[i] = mark;
                var icon = GuildNavigationEmblem.Make(tile.transform, page);
                Anchor(icon.rectTransform, Bottom, Vector2.up * EmblemHeight, Vector2.one*54);
                tabIcons[i] = icon;
                ShowGateBadge(page,icon.transform);
                var label = Text(tile.transform, Navigation[i].label, 23, Muted, new Vector2(0, 22), TextAnchor.MiddleCenter, 88, Bottom);
                FitLine(label, 88, 30, 20);
                tabLabels[i] = label;
                Click(tile, () => Open(page), tap: false);
            }
        }

        void BuildWalletSlot(Transform parent, int index, string name, string art)
        {
            var cell = UiKit.Rect(name+"Account", parent);
            var rule=GuildPostcardGraphic.Make("Divider",cell,GuildPostcardGraphic.Print.PurseRule);
            Anchor(rule.rectTransform,new Vector2(0,.5f),Vector2.zero,new Vector2(10,36));
            var icon = Picture(name+"Icon", cell, "GuildUI/"+art);
            icon.preserveAspect = true;
            var number = Text(cell, "", 28, GuildPostcardGraphic.WalnutInk, Vector2.zero, TextAnchor.MiddleCenter);
            number.name = name;
            number.alignByGeometry=true;
            number.horizontalOverflow = HorizontalWrapMode.Wrap;
            FitLine(number, 110, 40, 15);
            wallet[index] = (cell, icon.rectTransform, number);
        }

        int lastGold,lastStones,lastKeys;
        bool walletShown;
        void RefreshWallet()=>RepaintWallet(false);
        void RepaintWallet(bool keyInFlight)
        {
            if(walletShown){
                if(lastGold!=profile.Gold)WalletFeedback(0,profile.Gold>lastGold);
                if(lastStones!=profile.Stones)WalletFeedback(1,profile.Stones>lastStones,.055f);
                if(lastKeys!=profile.Keys && !keyInFlight)WalletFeedback(2,profile.Keys>lastKeys);
            }
            walletShown=true;
            lastGold=profile.Gold;lastStones=profile.Stones;lastKeys=profile.Keys;
            wallet[0].amount.text = profile.Gold.ToString("N0");
            wallet[1].amount.text = profile.Stones.ToString("N0");
            wallet[2].amount.text = profile.Keys.ToString("N0");
            // Center each pair between its dividers. Switch to two rows together
            // when all three balances would crowd the icons.
            const float iconSize=39,gap=6,gutter=20;
            float total=0;
            foreach(var slot in wallet){
                slot.amount.resizeTextMaxSize=28;
                total+=Mathf.Ceil(slot.amount.preferredWidth)+4+iconSize+gap;
            }
            float padding=(WalletWidth-total)/wallet.Length;
            bool stacked=padding<gutter;
            float left=0;
            foreach(var slot in wallet){
                float textWidth=Mathf.Ceil(slot.amount.preferredWidth)+4;
                float width=stacked?WalletWidth/wallet.Length:iconSize+gap+textWidth+padding;
                Anchor(slot.cell,new Vector2(0,.5f),new Vector2(left+width/2,0),new Vector2(width,64));
                slot.amount.resizeTextMaxSize=stacked?24:28;
                Anchor(slot.amount.rectTransform,Middle,stacked?new Vector2(0,-16):new Vector2((iconSize+gap)/2,0),
                    new Vector2(stacked?width-15:textWidth,stacked?30:43));
                Anchor(slot.icon,Middle,stacked?new Vector2(0,15):new Vector2(-(textWidth+gap)/2,0),
                    Vector2.one*(stacked?29:iconSize));
                left+=width;
            }
        }

        Text PlazaLabel(Transform parent, string copy, int size, Color color, float x, float y, float width)
        {
            var label = Text(parent, copy, size, color, new Vector2(x,y), TextAnchor.MiddleLeft,
                width, TopLeft, leftPivot:true);
            FitLine(label, width, size*1.55f, Mathf.Max(14, size-12));
            return label;
        }

        static void FitLine(Text text, float width, float height, int minimum)
        {
            text.rectTransform.sizeDelta = new Vector2(width,height);
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = minimum;
        }

        void UpdatePlazaChrome(Page page)
        {
            currentLocation.text = Navigation[(int)page].location;
            FitLine(currentLocation,TitleWidth-32,51,24);
            for (int i = 0; i < tabIcons.Length; i++)
            {
                bool active = i == (int)page;
                GuildMotion.Stop(tabIcons[i].rectTransform);
                tabMarks[i].gameObject.SetActive(active);
                tabIcons[i].SetSelected(active);
                tabIcons[i].rectTransform.anchoredPosition = Vector2.up * EmblemHeight;
                tabLabels[i].color = active ? GuildPostcardGraphic.IvoryType : GuildPostcardGraphic.WalnutInk;
            }
        }

        PlazaVillage plazaVillage;

        void VisitFacility(int id)
        {
            if(overlay || closingSheet || leaving || MenuTileWipe.Playing || tab!=Page.Expedition)return;
            building=id;
            OpenDesk(Desk.Mill);
        }

        void Adventure()
        {
            if(!plazaVillage)
            {
                var view = UiKit.Rect("Riverbank", pages);
                UiKit.Place(view, Vector2.zero, Vector2.one, Vector2.down * FooterReserve, Vector2.up * BankOverlap);
                var painting = GuildTheme.Art("Watermill", view, "Plaza");
                painting.rectTransform.pivot = new Vector2(.12f, .63f);
                AttachRestoration(painting.rectTransform);
                plazaVillage=view.gameObject.AddComponent<PlazaVillage>();
                plazaVillage.Bind(painting,profile,
                    ()=>overlay || closingSheet || leaving || MenuTileWipe.Playing || (plazaTools && plazaTools.gameObject.activeInHierarchy),
                    VisitFacility);
            }
            else
            {
                plazaVillage.SetTown(profile.Town);
                plazaVillage.Compare(true);
                accents.gameObject.SetActive(profile.Town.plazaLevel>0);
                accents.Set(profile.AugmentProgress,profile.Village.Water,Threads[profile.Village.Trim]);
            }
            UpdatePlazaReady();
            lastDungeonDay = System.DateTime.Today;
            BuildDeparture(profile.Region);
            BuildJourneyGuide();
            BuildPlazaShortcuts();
            BuildTools();
        }

        void ShowDestination()
        {
            int region = profile.Region;
            int reward=region>=profile.AugmentProgress?ExpeditionProfile.FirstClearAccessory(region):-1;
            bool previous=region>0, next=region<profile.Unlocked;
            const float infoTop=297;
            float contentBottom=infoTop+40+(reward>=0?50:0)+(previous||next?74:0);
            var panel = PlazaDialog(RaidCodex.Routes[region], contentBottom+122, destinations[region], largeMap:true);
            if (!panel) return;
            var chapter=UiKit.Label("Chapter",panel,font,26,Cream,TextAnchor.MiddleCenter);
            FromTop(chapter.rectTransform,32,32,infoTop,40);
            chapter.text=$"{region+1}장   ·   {RaidCodex.Rounds(region)}라운드";
            if(reward>=0)
            {
                var bounty=UiKit.Rect("FirstClearBounty",panel);
                FromTop(bounty,32,32,infoTop+47,36);
                var name=UiKit.Label("ItemName",bounty,font,22,Muted);
                name.text="첫 클리어 · "+EquipmentCodex.Name(reward);
                float width=Mathf.Min(390,name.preferredWidth+4);
                Anchor(name.rectTransform,Middle,new Vector2(22,0),new Vector2(width,36));
                Exhibit(bounty,"FirstClearItem",EquipmentIcon(reward),-(width+8)*.5f,0,36);
            }
            void Choose(int target){ClosePlazaDialog();profile.SelectRegion(target);Refresh();ShowDestination();}
            var top=new Vector2(.5f,1);
            if(previous)Button(panel,"PreviousRegion","이전 지역",PanelLight,new Vector2(next?-112:0,29-contentBottom),new Vector2(198,58),22,()=>Choose(region-1),top);
            if(next)Button(panel,"NextRegion","다음 지역",PanelLight,new Vector2(previous?112:0,29-contentBottom),new Vector2(198,58),22,()=>Choose(region+1),top);
        }

        void ShowExpeditionRecords()
        {
            var ranked = Enumerable.Range(0,RaidCodex.Routes.Length).Where(i=>profile.Best(i)>0)
                .OrderByDescending(i=>profile.Best(i)).ThenBy(i=>i).Take(5).ToArray();
            int yesterday=profile.Village.Yesterday(System.DateTime.Today);
            float extra=yesterday>0?56:0;
            float height = 234 + Mathf.Max(1,ranked.Length)*61+extra;
            var panel = PlazaDialog("원정 기록",height);
            if (!panel) return;
            if(yesterday>0)
                PlazaLabel(panel,$"어제 최고   {yesterday/100}장 {yesterday%100}라운드",23,GuildPostcard.Warm,38,-109,426);
            if (ranked.Length == 0)
                Text(panel,"아직 돌파 기록이 없습니다.",23,Cream,new Vector2(0,4),TextAnchor.MiddleCenter,480);
            for (int i=0;i<ranked.Length;i++)
            {
                int region = ranked[i];
                float y = -114-extra-i*61;
                PlazaLabel(panel,$"{i+1}",22,Gold,38,y,45);
                PlazaLabel(panel,RaidCodex.Routes[region],24,Cream,90,y,260);
                var score=Text(panel,$"{profile.Best(region)}라운드",22,Muted,new Vector2(403,y),TextAnchor.MiddleRight,126,TopLeft);
                FitLine(score,126,40,17);
            }
        }

        RectTransform PlazaDialog(string title, float height, Texture2D painting = null, bool largeMap = false)
        {
            if (overlay || leaving) return null;
            ClearExit();
            ledgerOpener=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            if ((!ledgerOpener || !ledgerOpener.activeInHierarchy) && tab==Page.Expedition)
                ledgerOpener=plazaMenu.gameObject;
            overlay=GuildPostcard.Overlay(root,"ModalOverlay",new Color32(17,27,36,185));
            menuContent.interactable = false;
            menuContent.blocksRaycasts = false;

            var cover=GuildPostcardGraphic.Make("Panel",overlay,GuildPostcardGraphic.Print.Ledger);
            var panel=cover.rectTransform;
            const float ledgerWidth=510;
            Anchor(panel,Middle,Vector2.zero,new Vector2(ledgerWidth,height));
            panel.localScale=Vector3.one*(GuildPostcard.Width/ledgerWidth);
            var shadow=cover.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(12,22,28,120); shadow.effectDistance=Vector2.down*4;

            int headerHeight=largeMap?270:67;
            var header=UiKit.Rect(largeMap?"RegionArt":"LedgerBanner",panel);
            FromTop(header,12,12,10,headerHeight);
            var art=header.gameObject.AddComponent<RawImage>();
            if (!painting)
            {
                painting=tab switch {
                    Page.Gear=>SummonFilm.Interior(0), Page.Accessories=>SummonFilm.Interior(1),
                    Page.Pets=>SummonFilm.Interior(2), Page.Summon=>SummonFilm.Interior(summonPool),
                    _=>GameContent.Load<Texture2D>("Watermill/GuildUI/Plaza") };
            }
            art.texture=painting; art.raycastTarget=false;
            float src=(float)painting.width/painting.height, dst=(ledgerWidth-24)/headerHeight;
            float w=Mathf.Min(1,dst/src), h=Mathf.Min(1,src/dst);
            art.uvRect=new Rect((1-w)*.5f,(1-h)*(largeMap?.91f:.54f),w,h);
            var shade=UiKit.Rect("TitleShade",header).gameObject.AddComponent<CatalogGradient>();
            shade.postcard=true;shade.raycastTarget=false;UiKit.Fill(shade.rectTransform);
            var titleText=UiKit.Label("LedgerTitle",header,font,largeMap?39:32,Cream,TextAnchor.MiddleLeft,FontStyle.Bold);
            titleText.text=title;titleText.resizeTextForBestFit=true;titleText.resizeTextMinSize=22;titleText.resizeTextMaxSize=titleText.fontSize;
            UiKit.Place(titleText.rectTransform,Vector2.zero,Vector2.right,new Vector2(20,largeMap?14:3),new Vector2(-20,largeMap?71:64));
            var trim=UiKit.Panel("Foil",header,new Color32(211,179,123,255),0);
            UiKit.Place(trim.rectTransform,Vector2.zero,Vector2.right,Vector2.zero,Vector2.up*2);

            var seam=GuildPostcardGraphic.Make("Binding",panel,GuildPostcardGraphic.Print.Perforation);
            UiKit.Place(seam.rectTransform,Vector2.zero,Vector2.right,new Vector2(26,104),new Vector2(-26,106));
            var face=GuildPostcardGraphic.Make("CloseButton",panel,GuildPostcardGraphic.Print.Dismiss);
            UiKit.Place(face.rectTransform,Vector2.zero,Vector2.right,new Vector2(32,24),new Vector2(-32,94));
            face.raycastTarget=true;
            var close=face.gameObject.AddComponent<Button>();close.targetGraphic=face;
            var label=UiKit.Label("Caption",face.transform,font,26,GuildTheme.BrassInk,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Fill(label.rectTransform,4);label.text="닫기";GuildTheme.CloseLettering(label);
            GuildPress.Bind(close);
            GuildMotion.Open(overlay,panel,lastCloseFrame==Time.frameCount);
            close.onClick.AddListener(PlayMenuTap);close.onClick.AddListener(DismissPlaza);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(close.gameObject);
            return panel;
        }

        void ClosePlazaDialog()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            ReleaseDialog();
        }

        void ReleaseDialog()
        {
            ClearLockNotice();
            lastCloseFrame=Time.frameCount;
            ordersOpen=false;
            journalPage=-1;
            overlay = null;
            menuContent.interactable = true;
            menuContent.blocksRaycasts = true;
            if(ledgerOpener && ledgerOpener.activeInHierarchy && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(ledgerOpener);
            ledgerOpener=null;
        }
    }
}
