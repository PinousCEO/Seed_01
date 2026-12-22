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

        int lastGold,lastStones,lastKeys,lastPasses;
        bool walletShown;
        void RefreshWallet()=>RepaintWallet(true);
        void RepaintWallet(bool feedback)
        {
            FinishOrderFlight();
            int passes=Belfry.Passes;
            if(walletShown && feedback){
                if(profile.Gold<lastGold)WalletFeedback(0,false);
                if(profile.Stones<lastStones)WalletFeedback(1,false,.055f);
                if(profile.Keys<lastKeys)WalletFeedback(2,false);
                var before=new SupplyAmounts(lastGold,lastStones,lastKeys);
                if((profile.Wallet-before).Any || passes>lastPasses)
                    QueueGain(before,lastPasses);
            }
            walletShown=true;
            lastPasses=passes;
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

        GuildPostcard BeginDetail()
        {
            ledgerOpener=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
            if ((!ledgerOpener || !ledgerOpener.activeInHierarchy) && tab==Page.Expedition)
                ledgerOpener=plazaMenu.gameObject;
            return OpenMenuPostcard();
        }

        GuildPostcard OpenDetail(string title,string location,Texture2D picture)
        {
            var card=BeginDetail();
            card.Header(picture ? picture : GameContent.Load<Texture2D>("Watermill/GuildUI/Plaza"),
                location,title,GuildPostcard.Edition.Route,false);
            card.Space(20);
            return card;
        }

        void FinishDetail(GuildPostcard card)
        {
            card.Space(16);
            card.TearLine();
            card.Space(16);
            var close=card.Dismiss(card.Row("Bottom",76));
            close.onClick.AddListener(DismissPlaza);
            card.Finish(close);
        }

        void ShowDestination()
        {
            if(overlay || leaving)return;
            int region=profile.Region;
            int reward=region>=profile.AugmentProgress?ExpeditionProfile.FirstClearAccessory(region):-1;
            var c=OpenDetail(RaidCodex.Routes[region],$"원정 지역   ·   {region+1}장",destinations[region]);
            ledgerOpener=destinationShortcut;
            int rounds=RaidCodex.Rounds(region);
            int best=Mathf.Clamp(profile.Best(region),0,rounds);
            var progress=c.Row("RouteProgress",56);
            c.Line(progress,"Rounds",$"총 {rounds}라운드",137,0,270,48,27,GuildPostcard.Ink);
            c.Line(progress,"Best",best==0?"첫 도전":$"최고 {best}라운드",418,0,270,48,25,GuildPostcard.Jade,TextAnchor.MiddleRight);
            if(reward>=0)
            {
                var bounty=c.Row("FirstClearBounty",82);
                var plate=GuildPostcard.Plate(bounty,"Reward",0,0,560,76,GuildPostcard.Night,.5f);
                GuildPostcard.Badge(plate,EquipmentIcon(reward),43,0,58,id:"FirstClearItem");
                c.Line(plate,"FirstClear","첫 돌파 보상",154,0,148,42,22,GuildPostcard.Warm);
                c.Line(plate,"ItemName",EquipmentCodex.Name(reward),379,0,316,48,25,Cream,TextAnchor.MiddleRight);
            }
            bool previous=region>0, next=region<profile.Unlocked;
            if(previous || next)
            {
                c.Space(12);
                var nav=c.Row("ChooseRoute",76);
                void Link(int target,string id,string caption,int slot)
                {
                    var area=previous && next?Half(nav,id+"Slot",slot):nav;
                    var button=c.Button(area,id,caption,false);
                    button.onClick.AddListener(()=>{
                        ClosePlazaDialog();
                        profile.SelectRegion(target);
                        Refresh();
                        ShowDestination();
                    });
                }
                if(previous)Link(region-1,"PreviousRegion","‹  이전 지역",0);
                if(next)Link(region+1,"NextRegion","다음 지역  ›",1);
            }
            FinishDetail(c);
        }

        void ShowExpeditionRecords()
        {
            if(overlay || leaving)return;
            var ranked=Enumerable.Range(0,RaidCodex.Routes.Length).Where(i=>profile.Best(i)>0)
                .OrderByDescending(i=>profile.Best(i)).ThenBy(i=>i).Take(5).ToArray();
            var c=OpenDetail("원정 기록","원정 광장",GameContent.Load<Texture2D>("Watermill/GuildUI/Plaza"));
            int yesterday=profile.Village.Yesterday(System.DateTime.Today);
            if(yesterday>0)
                c.Section("Yesterday",$"어제 최고   {yesterday/100}장 {yesterday%100}라운드");
            if(ranked.Length==0)
            {
                c.Words("Empty",c.Row("NoResults",60),"아직 돌파한 라운드가 없습니다.",26,GuildPostcard.Ink,TextAnchor.MiddleCenter);
                BookNote(c,"Hint","라운드를 돌파하면 지역별 최고 기록이 여기에 표시됩니다.",58);
            }
            for(int i=0;i<ranked.Length;i++)
            {
                int region=ranked[i];
                var row=c.Row("Record"+i,74);
                var plate=GuildPostcard.Plate(row,"Rank",30,0,54,54,i==0?GuildPostcard.Jade:GuildPostcard.Night);
                c.Words("Place",plate,(i+1).ToString(),24,Cream,TextAnchor.MiddleCenter);
                c.Line(row,"Region",RaidCodex.Routes[region],224,0,298,48,25,GuildPostcard.Ink);
                c.Line(row,"Best",$"{profile.Best(region)}라운드",467,0,176,48,25,GuildPostcard.Jade,TextAnchor.MiddleRight);
            }
            BookAction(c,"ViewAnalytics","플레이 통계",()=>ReopenJournal(4),false);
            FinishDetail(c);
        }

        void ClosePlazaDialog()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            ReleaseDialog();
        }

        void ReleaseDialog()
        {
            FinishOrderFlight();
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
