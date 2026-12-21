using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using Print = SevenBells.GuildPostcardGraphic.Print;
using UnityEngine.UI;

namespace SevenBells
{
    public sealed partial class MainMenu
    {
        const float GearPixels = 2f;
        const float InventoryInset = 21, InventoryWidth = 390 - 2 * InventoryInset, InventoryTop = 320;
        const int InventoryColumns = 4, InventoryRowHeight = 75, InventoryTileHeight = 70;
        const int InventoryRowGap = InventoryRowHeight - InventoryTileHeight;
        const float UpgradeHeight = 46;
        // Keep at least two complete rows on short screens. Keep the button clear of the list and navigation.
        float InventoryHeight => Mathf.Clamp(184 - (1440 - root.rect.height) * .25f, 2 * InventoryRowHeight - InventoryRowGap, 184);
        float UpgradeTop => InventoryTop + InventoryHeight + 8;
        float GearHeight => UpgradeTop + UpgradeHeight + 7;
        static readonly Color32 LightInk = GuildTheme.White;
        static readonly string[] GearSorts = { "기본순", "등급순", "레벨순" };
        RectTransform gearStage, gearDetail, sortMenu;
        RectTransform gearDisplay;
        ScrollRect gearScroll;
        const int AllCategories = -1;
        int weaponFilter = AllCategories, accessoryFilter, gearSort;
        int CurrentFilter
        {
            get => tab == Page.Accessories ? accessoryFilter : weaponFilter;
            set { if (tab == Page.Accessories) accessoryFilter = value; else weaponFilter = value; }
        }

        static readonly string[] ElementMarks = {
            "markFire", "markIce", "markStorm", "markLeaf", "markSun"
        };
        static readonly string[] SocketKeys = { "Fire", "Ice", "Storm", "Leaf", "Sun", "Earrings", "Necklace", "Bracelet", "Ring", "Belt" };
        float gearScrollPosition = 1;
        sealed class InventoryTile
        {
            public int index = -1;
            public GearItem item;
            public RectTransform rect;
            public Image backing, rim, icon, equipped;
            public Graphic upgradeMark;
            public GuildPostcardGraphic enamel;
            public Text level;
        }

        readonly List<InventoryTile> gearTiles = new List<InventoryTile>();
        List<GearItem> inventoryItems;
        int firstInventoryRow;
        Button upgradeButton;

        static void GearBox(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = TopLeft;
            rt.anchoredPosition = GearPixels * new Vector2(x, -y);
            rt.sizeDelta = GearPixels * new Vector2(w, h);
        }

        static Image GearImage(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool fit = false)
        {
            var img = UiKit.Rect(name, parent).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = fit;
            img.raycastTarget = false;
            GearBox(img.rectTransform, x, y, w, h);
            return img;
        }

        static Sprite GearSkin(string key) => WatermillArt.Get("GearUI/" + key);

        static Color GradeLettering(int tier) => Color.Lerp(EquipmentCodex.TierColors[tier], Color.white, .36f);

        static Image GearPanel(Transform parent, string name, Color color, float x, float y, float w, float h, int radius = 0)
        {
            var img = UiKit.Panel(name, parent, color, radius * 2);
            GearBox(img.rectTransform, x, y, w, h);
            return img;
        }

        Text GearLabel(Transform parent, string copy, float x, float y, float w, float h, float size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = UiKit.Label("Label", parent, font, Mathf.RoundToInt(size * GearPixels), color, align,
                bold ? FontStyle.Bold : FontStyle.Normal);
            GearBox(t.rectTransform, x, y, w, h);
            t.text = copy;
            t.supportRichText = true;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        static Sprite SlotMark(int slot) => slot < EquipmentCodex.WeaponSlots
            ? GearSkin(ElementMarks[slot])
            : EquipmentIcon(EquipmentCodex.AccessoryForSlot(slot));

        static Image CenterMark(Transform parent, int slot, float cx, float cy, float size)
        {
            return GearImage(parent, "CategoryMark", SlotMark(slot), cx - size / 2, cy - size / 2, size, size, true);
        }

        int DefaultSocket(Page page)
        {
            if (page == Page.Gear) return Mathf.Max(0, weaponFilter);
            if (accessoryFilter >= 0 && profile.InSlot(accessoryFilter) != null) return accessoryFilter;
            var worn = profile.EquippedAccessories.FirstOrDefault();
            if (accessoryFilter < 0 && worn != null) return EquipmentCodex.Slot(worn.id);
            // Show an owned candidate in the inspector when its setting is still empty.
            return -1;
        }

        void Equipment()
        {
            bool jewelry = tab == Page.Accessories;
            PrepareGearStage(jewelry ? "JewelryWorkshop" : "WeaponWorkshop");
            BuildGearInventoryAndDetail();
        }

        void PrepareGearStage(string name)
        {
            var surface=UiKit.Panel("Workshop",pages,GuildTheme.Slate,0);
            UiKit.Fill(surface.rectTransform);
            const float scale = 720f / (390 * GearPixels);
            AlbumDesk(surface.transform,(GearHeight-243)*GearPixels*scale+10);
            gearDisplay=UiKit.Rect("WorkshopView",surface.transform);
            UiKit.Place(gearDisplay,Vector2.zero,Vector2.one,Vector2.up*((GearHeight-243)*GearPixels*scale),Vector2.zero);
            AlbumSpread(gearDisplay);
            gearStage=UiKit.Rect(name,surface.transform);
            gearStage.anchorMin=gearStage.anchorMax=gearStage.pivot=Bottom;
            gearStage.sizeDelta=GearPixels*new Vector2(390,GearHeight);
            gearStage.anchoredPosition=Vector2.zero;
            gearStage.localScale=Vector3.one*scale;
            gearDetail=null;upgradeButton=null;sortMenu=null;
        }

        void BuildGearInventoryAndDetail()
        {

            if (selectedSocket >= 0) focus = profile.InSlot(selectedSocket);
            else if (!profile.Gear.Contains(focus)) focus = null;
            var items = profile.Gear.Where(InGearFilter);
            if (gearSort == 1) items = items.OrderByDescending(g => g.tier).ThenBy(g => g.uid);
            if (gearSort == 2) items = items.OrderByDescending(g => g.level).ThenBy(g => g.uid);
            var visible = items.ToList();
            if (selectedSocket < 0 && (focus == null || !InGearFilter(focus)))
                focus = visible.FirstOrDefault();

            BuildInventory(visible);
            ShowGearSelection();
        }

        bool InGearFilter(GearItem g)
        {
            return EquipmentCodex.IsAccessory(g.id) == (tab == Page.Accessories)
                && (CurrentFilter < 0 || EquipmentCodex.Slot(g.id) == CurrentFilter);
        }

        void RebuildGear(bool keepScroll)
        {
            gearScrollPosition = keepScroll && gearScroll ? gearScroll.verticalNormalizedPosition : 1;
            Refresh();
        }

        void SelectSocket(int slot)
        {
            CurrentFilter = slot;
            Open(tab, slot);
        }

        void ShowEquippedSlots()
        {
            var panel=PlazaDialog("착용 슬롯",628);
            if(!panel)return;
            int first=tab==Page.Accessories?EquipmentCodex.WeaponSlots:0;
            for(int i=0;i<5;i++)
            {
                int slot=first+i;
                var item=profile.InSlot(slot);
                var face=UiKit.Panel(SocketKeys[slot]+"Socket",panel,GuildTheme.Tile,8);
                FromTop(face.rectTransform,24,24,92+i*82,72);
                Exhibit(face.transform,"EquippedItem",item!=null?EquipmentIcon(item.id):SlotMark(slot),-188,0,49);
                var label=UiKit.Label("SocketName",face.transform,font,23,Cream);
                UiKit.Place(label.rectTransform,Vector2.zero,Vector2.one,new Vector2(81,0),new Vector2(-15,0));
                label.text=item==null?EquipmentCodex.SlotNames[slot]+" · 미착용":EquipmentCodex.Name(item.id);
                Click(face,()=>{ClosePlazaDialog();SelectSocket(slot);});
            }
        }

        void ShowGearSelection(bool upgraded=false)
        {
            bool rebuild=!gearDetail;
            if(gearDetail){gearDetail.gameObject.SetActive(false);Destroy(gearDetail.gameObject);}
            // A press must end on the same item and price that it started on.
            if(upgradeButton){upgradeButton.gameObject.SetActive(false);Destroy(upgradeButton.gameObject);upgradeButton=null;}
            foreach (var tile in gearTiles)
            {
                if (tile.item == null) continue;
                PaintTileSelection(tile);
                if (!rebuild && tile.item == focus) GuildMotion.Pulse(tile.rect,.046f,0,.19f);
            }
            gearDetail=UiKit.Rect("ItemInspector",gearDisplay);UiKit.Fill(gearDetail);
            GearEntry(upgraded);
        }

        void OpenItemSkill(GearItem g,bool starter)
        {
            bool accessory=EquipmentCodex.IsAccessory(g.id);
            string title=accessory||!starter?EquipmentCodex.SkillName(g.id):EquipmentCodex.SpellName(g.id);
            var panel=PlazaDialog(title,640);
            if(!panel)return;
            int hero=EquipmentCodex.Prototype(g.id);
            var projected=profile.PreviewEquip(g);
            int family=TownBook.Set(g.id);
            var mint=new Color32(150,234,211,255);
            void Label(string id,string value,float y,int size,Color tint,int height,bool bold=false)
            {
                var t=Text(panel,value,size,tint,new Vector2(0,y),TextAnchor.MiddleCenter,446);
                t.name=id;if(bold)t.font=UiKit.SemiBold;
                FitLine(t,446,height,18);
            }
            if(accessory){
                Exhibit(panel,"SkillIcon",WatermillArt.ItemIcon(g.id),0,170,104);
                Label("ItemName",EquipmentCodex.Name(g.id),95,26,Cream,44,true);
                Label("GearRule",$"공격력 +{EquipmentCodex.AttackStat(g)}     성문 체력 +{EquipmentCodex.HealthStat(g)}",50,22,mint,42,true);
                var band=GuildPostcard.Plate(panel,"Comparison",0,-38,450,100,GuildPostcard.Night,.5f);
                string Change(int from,int to)=>from==to?to.ToString():from+" → "+to;
                void Stat(float x,string path,int from,int to){
                    GuildPostcard.Badge(band,WatermillArt.Get("GuildUI/"+path),x,0,37).color=GuildPostcard.Warm;
                    var value=Text(band,Change(from,to),24,to<from?new Color32(255,166,150,255):Cream,
                        new Vector2(x+99,0),TextAnchor.MiddleCenter,154,new Vector2(0,.5f));
                    value.font=UiKit.SemiBold;FitLine(value,154,44,19);
                }
                Stat(35,"Gear",profile.Attack(profile.Equipped),projected.attack);
                Stat(254,"Gate",profile.StartingGateHealth,projected.health);
                Label("SkillCategory",(profile.IsEquipped(g)?"착용 중":"장착 시")+"    ·    "+TownBook.Sets[family]+" 세트 "+projected.pieces+"개",-123,23,GuildPostcard.Warm,42,true);
                Label("SetBonus","2개  체력 +2     ·     4개  "+BellCodex.Colors[family]+" 기본탄 +15%",-169,21,Cream,42);
                return;
            }

            bool support=g.tier>=EquipmentCodex.SupportTier;
            int spell=RaidCodex.Starter(hero),element=spell/10;
            int cast=starter?spell:HeroWeave.Spell(hero);
            int power=starter?StarterPower(g):EquipmentCodex.SpellPower(g,true)+RaidCodex.EssenceBoost;
            var example=new EffectStory(panel);
            GuildPostcard.Pin(example.panel,0,155,624,158,.5f);
            example.panel.localScale=Vector3.one*.725f;
            example.Spell(SpellIllustration.Get(cast),cast,BellBattle.Percent(projected.attack,RaidCodex.HitPercent(cast,power)),!starter);
            if(GuildSettings.Motion)StartCoroutine(RepeatExample(example));
            string category=starter?"장착 시 자동 발동 · " + BellCodex.Colors[element] + " 매치":
                g.tier<EquipmentCodex.SkillTier?"희귀 등급에서 해금":"장착 시 자동 발동 · 정수 생성";
            Label("SkillCategory",category,63,23,mint,42,true);
            string rule=(starter?"":HeroWeave.CreationRule(hero)+"\n")+RaidCodex.SpellLine(cast,power,!starter);
            string rider=RaidCodex.SpellRider(cast,starter && support && hero==21);
            if(rider.Length>0)rule+="\n"+rider;
            string passive=EquipmentCodex.SupportRule(g.id);
            if(support && hero==21)passive="턴당 한 번 최대 체력 2% 회복";
            if(support && hero==18)passive="주문 계수 +20%p 적용됨";
            if(starter && passive.Length>0)rule+="\n"+(support?"영웅 효과 · ":"영웅 등급 해금 · ")+passive;
            Label("GearRule",rule,-37,22,Cream,153);
            Button(panel,"SwitchWeaponSkill",starter?"정수 스킬 보기":"기본 주문 보기",PanelLight,
                new Vector2(0,-163),new Vector2(318,62),24,()=>{ClosePlazaDialog();OpenItemSkill(g,!starter);});
        }

        static System.Collections.IEnumerator RepeatExample(EffectStory example)
        {
            float age=0;
            while(example.panel && example.panel.gameObject.activeInHierarchy){
                if(age<=1)example.Pose(Mathf.Min(1,age+.16f));
                yield return null;
                age=(age+Time.unscaledDeltaTime)%2.4f;
            }
        }

        void ShowItemStory(GearItem gear)
        {
            var item=EquipmentCodex.Definition(gear.id);
            var panel=PlazaDialog(item.name,600);
            if(!panel)return;
            var top=new Vector2(.5f,1);
            var icon=UiKit.Rect("ItemArt",panel).gameObject.AddComponent<Image>();
            icon.sprite=EquipmentIcon(gear.id);icon.preserveAspect=true;icon.raycastTarget=false;
            Anchor(icon.rectTransform,top,new Vector2(0,-138),Vector2.one*108);
            var category=EquipmentCodex.TierNames[gear.tier]+"  ·  "+EquipmentCodex.SlotNames[item.slot];
            Text(panel,category,20,GradeLettering(gear.tier),new Vector2(0,-216),TextAnchor.MiddleCenter,422,top);
            var description=Text(panel,item.description,24,Cream,new Vector2(0,-283),TextAnchor.MiddleCenter,430,top);
            description.name="ItemDescription";FitLine(description,430,96,21);
            var divider=UiKit.Panel("Rule",panel,new Color32(151,151,114,200),0);
            Anchor(divider.rectTransform,top,new Vector2(0,-345),new Vector2(390,2));
            var story=UiKit.Label("ItemLore",panel,font,24,LightInk,TextAnchor.MiddleLeft,FontStyle.Normal);
            Anchor(story.rectTransform,top,new Vector2(0,-422),new Vector2(424,138));
            story.text=item.lore;FitLine(story,424,138,20);
        }

        // One recessed cost area. Each icon and amount can flag its own shortage.
        const float CostHeight = 34, CostWidth = 199;
        sealed class UpgradePrice
        {
            readonly Text number;
            readonly Image icon;
            readonly Graphic warning;

            internal UpgradePrice(MainMenu menu, RectTransform row, bool gold)
            {
                var group=UiKit.Rect(gold?"GoldPrice":"StonePrice",row);
                GearBox(group,gold?18:116,0,75,CostHeight);
                float size=gold?31:28;
                icon=GearImage(group,gold?"Coin":"Stone",ShopIcon(gold?"CoinStack":"SealStones"),
                    0,(CostHeight-size)*.5f,size,size,true);
                float width=gold?34:27;
                number=menu.GearLabel(group,"",size+3,0,width,CostHeight,16,Cream,TextAnchor.MiddleCenter,true);
                number.name=gold?"GoldAmount":"StoneAmount";
                number.raycastTarget=false;
                FitLine(number,width*GearPixels,CostHeight*GearPixels,22);
                warning=GuildPostcardGraphic.Make("Shortage",group,Print.Shortage);
                GearBox(warning.rectTransform,size-8,1.5f,12,12);
            }

            internal void Show(int price, int balance)
            {
                bool low=balance<price;
                warning.gameObject.SetActive(low);
                icon.color=low?new Color32(255,135,119,255):Color.white;
                number.color=low?GuildIcons.ShortLight:GuildPostcardGraphic.IvoryType;
                number.text=price.ToString("N0");
            }
        }

        void BuildUpgradeButton(GearItem item)
        {
            int level=item.level;
            bool max=level>=EquipmentCodex.LevelCap(item.tier);
            bool ready=!max && profile.CanUpgrade(item);
            bool low=!max && !ready;
            int gold=max?0:profile.UpgradePrice(level);
            var face=GearPanel(gearStage,"UpgradeButton",Color.clear,InventoryInset,UpgradeTop,InventoryWidth,UpgradeHeight);
            upgradeButton=Click(face,()=>UpgradeSelected(item,level,gold,ready),tap:false);
            if(enteringPage)GuildMotion.Row(face.rectTransform,3,PageDelay);
            upgradeButton.targetGraphic=GuildTheme.Inlay(face.transform,ready?Print.Primary:Print.Slate);
            upgradeButton.interactable=!max;
            GearLabel(face.transform,max?"최대 강화":ready?"강화":"재화 부족",0,low?2:0,max?InventoryWidth:128,
                low?22:44,low?12:17,ready?GuildTheme.BrassInk:Cream,TextAnchor.MiddleCenter,true);
            if(max)return;
            var costs=GuildPostcardGraphic.Make("UpgradeCost",face.transform,Print.PriceWell).rectTransform;
            GearBox(costs,InventoryWidth-CostWidth-12,5,CostWidth,CostHeight);
            new UpgradePrice(this,costs,true).Show(gold,profile.Gold);
            new UpgradePrice(this,costs,false).Show(EquipmentCodex.StoneCost(level),profile.Stones);
            if(low){
                int mode=profile.Gold<gold?1:2;
                string route=DungeonChallenge.Name(mode)+(profile.HasDungeon(mode)?"  ›":" 잠김");
                FitLine(GearLabel(face.transform,route,5,22,118,19,10,GuildTheme.Amber,TextAnchor.MiddleCenter),236,38,17);
            }
        }

        bool CanActOn(GearItem item) => item!=null && item==focus && !leaving && !overlay && !sortMenu &&
            !MenuTileWipe.Playing && (tab==Page.Gear || tab==Page.Accessories) && InGearFilter(item);

        void UpgradeSelected(GearItem item,int level,int gold,bool ready)
        {
            if (!CanActOn(item) || level!=item.level || level>=EquipmentCodex.LevelCap(item.tier)) return;
            if (ready!=profile.CanUpgrade(item) || gold!=profile.UpgradePrice(level))
            {
                RefreshWallet();
                ShowGearSelection();
                return;
            }
            if (!ready){OpenDungeonShortcut(profile.Gold<gold?1:2,item);return;}
            if (!profile.Upgrade(item)) return;
            PlayJournal.Upgrade(item.uid);
            GameSfx.Play("Interface/upgrade", .77f, priority: 123);
            RefreshWallet();
            if (gearSort == 2)
            {
                inventoryItems.Sort((a, b) => a.level != b.level ? b.level.CompareTo(a.level) : a.uid.CompareTo(b.uid));
                RevealInventoryItem(item);
                RefreshInventoryWindow();
            }
            foreach (var tile in gearTiles)
                if (tile.item != null) UpdateTile(tile);
            ShowGearSelection(true);
        }

        void EquipFocusedItem(GearItem item)
        {
            if (!CanActOn(item) || !profile.Equip(item)) return;
            GameSfx.Play("Interface/equip", .71f, priority: 142);
            RebuildGear(true);
        }

        void RevealInventoryItem(GearItem item)
        {
            int index=inventoryItems.IndexOf(item);
            float view=gearScroll.viewport.rect.height;
            float range=gearScroll.content.rect.height-view;
            if(index<0 || range<=0)return;
            gearScroll.StopMovement();
            gearScroll.verticalNormalizedPosition=InventoryPosition(index,view,range,gearScroll.content.anchoredPosition.y);
        }

        // Move only as far as needed to see the whole tile after sorting.
        static float InventoryPosition(int index,float view,float range,float offset)
        {
            float top=index/InventoryColumns*InventoryRowHeight*GearPixels;
            float bottom=top+InventoryTileHeight*GearPixels;
            return 1-Mathf.Clamp01(Mathf.Clamp(offset,bottom-view,top)/range);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Seven Bells/검증/정렬 후 선택 장비 노출")]
        static void CheckInventoryPosition()
        {
            foreach(float height in new[]{145f,164f,184f})
            {
                float view=height*GearPixels;
                const int count=41; // a partial last row
                float range=((count-1)/InventoryColumns*InventoryRowHeight+InventoryTileHeight)*GearPixels-view;
                for(int i=0;i<count;i++)
                for(int step=0;step<=10;step++)
                {
                    float before=range*step/10;
                    float after=range*(1-InventoryPosition(i,view,range,before));
                    float y=i/InventoryColumns*InventoryRowHeight*GearPixels;
                    float end=y+InventoryTileHeight*GearPixels;
                    if(after>y+.01f || after+view<end-.01f ||
                        (before<=y && before+view>=end && Mathf.Abs(before-after)>.01f))
                        throw new System.InvalidOperationException($"Inventory scroll {height} / item {i} / step {step}");
                }
            }
        }
#endif

        void BuildInventory(List<GearItem> items)
        {
            bool jewelry = tab == Page.Accessories;
            int firstSlot = jewelry ? EquipmentCodex.WeaponSlots : 0;
            int count = jewelry ? EquipmentCodex.AccessorySlots : EquipmentCodex.WeaponSlots;
            GearLabel(gearStage, jewelry ? "장신구 보관함" : "무기 보관함", 21, 251, 107, 27, 15, Cream, TextAnchor.MiddleLeft, true);
            var total = GearLabel(gearStage, "보유 " + items.Count, jewelry ? 115 : 100, 253, jewelry ? 52 : 67, 24, 11, Muted);
            FitLine(total, total.rectTransform.sizeDelta.x, 48, 18);
            GearAction(gearStage, "SortButton", GearSorts[gearSort] + " ▼", 305, 251, 64, 28, ToggleGearSort);
            var auto = GearAction(gearStage, "AutoEquipButton", "빈칸 장착", 169, 251, 66, 28, () => {
                profile.AutoEquip(InGearFilter);
                GameSfx.Play("Interface/equip", .71f, priority: 142);
                RebuildGear(true);
            }, tap: false);
            auto.interactable = Enumerable.Range(firstSlot, count).Any(slot =>
                profile.InSlot(slot) == null && items.Any(g => EquipmentCodex.Slot(g.id) == slot));
            int merge = ExpeditionProfile.CountMerges(items);
            var fuse = GearAction(gearStage, "MergeButton", "합성" + (merge > 0 ? " " + merge : ""), 239, 251, 62, 28, () => {
                var made = profile.MergeAll(InGearFilter);
                if (made.Count > 0)
                {
                    GameSfx.Play("Interface/fuse", .80f, priority: 120);
                    int steps = made.Count;
                    var retained = new HashSet<GearItem>(profile.Gear);
                    made.RemoveAll(item => !retained.Contains(item));
                    ShowMergeResults(steps, made);
                }
            }, tap: false);
            fuse.interactable = merge > 0;
            if (!auto.interactable) auto.GetComponentInChildren<Text>().color = Muted;
            if (!fuse.interactable) fuse.GetComponentInChildren<Text>().color = Muted;

            var rail = GearPanel(gearStage, "CategoryRail", TrayRail, InventoryInset, 284, InventoryWidth, 29, 6);
            BuildCategoryFilter(rail.rectTransform, AllCategories, 0);
            for (int i = 0; i < count; i++) BuildCategoryFilter(rail.rectTransform, firstSlot + i, i + 1);

            var view = UiKit.Rect("InventoryViewport", gearStage);
            GearBox(view, InventoryInset, InventoryTop, InventoryWidth, InventoryHeight);
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            gearScroll = view.gameObject.AddComponent<ScrollRect>();
            gearScroll.horizontal = false;
            gearScroll.movementType = ScrollRect.MovementType.Clamped;
            gearScroll.scrollSensitivity = 35;
            var inner = UiKit.Rect("InventoryContent", view);
            int rows = (items.Count + InventoryColumns - 1) / InventoryColumns;
            float height = Mathf.Max(InventoryHeight, rows * InventoryRowHeight - InventoryRowGap);
            GearBox(inner, 0, 0, InventoryWidth, height);
            gearScroll.viewport = view;
            gearScroll.content = inner;
            if (items.Count == 0)
            {
                string category = CurrentFilter >= 0 ? EquipmentCodex.SlotNames[CurrentFilter] : tab == Page.Accessories ? "장신구" : "무기";
                GearLabel(inner, category + " 보관함이 비어 있습니다", 0, 31, 339, 60, 13, Muted, TextAnchor.MiddleCenter).name = "EmptyInventory";
            }

            if (height > InventoryHeight)
            {
                var track = GearPanel(gearStage, "ScrollTrack", GuildTheme.Tile, 373, InventoryTop, 3, InventoryHeight, 1);
                var thumb = UiKit.Panel("ScrollThumb", track.transform, GuildTheme.Rule, 4);
                UiKit.Fill(thumb.rectTransform);
                track.raycastTarget = thumb.raycastTarget = true;
                var bar = track.gameObject.AddComponent<Scrollbar>();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.handleRect = thumb.rectTransform;
                bar.targetGraphic = thumb;
                gearScroll.verticalScrollbar = bar;
            }
            gearScroll.verticalNormalizedPosition = Mathf.Clamp01(gearScrollPosition);
            inventoryItems = items;
            if(focus!=null && selectedSocket<0)RevealInventoryItem(focus);
            // Allow a partial row and one spare row on each side of the viewport.
            int capacity = (Mathf.CeilToInt(InventoryHeight / InventoryRowHeight) + 3) * InventoryColumns;
            for (int i = 0; i < Mathf.Min(capacity, items.Count); i++) BuildTile(inner);
            RefreshInventoryWindow();
            if (items.Count > capacity)
                gearScroll.onValueChanged.AddListener(ScrollInventory);
        }

        void ClearInventory()
        {
            if (gearScroll) gearScroll.onValueChanged.RemoveListener(ScrollInventory);
            gearScroll = null;
            inventoryItems = null;
            gearTiles.Clear();
        }

        int InventoryStartRow()
        {
            int row = Mathf.FloorToInt(gearScroll.content.anchoredPosition.y / (InventoryRowHeight * GearPixels));
            int extra = inventoryItems.Count - gearTiles.Count;
            return Mathf.Clamp(row - 1, 0, (extra + InventoryColumns - 1) / InventoryColumns);
        }

        void ScrollInventory(Vector2 position)
        {
            if (firstInventoryRow != InventoryStartRow()) RefreshInventoryWindow();
        }

        void RefreshInventoryWindow()
        {
            firstInventoryRow = InventoryStartRow();
            int start = firstInventoryRow * InventoryColumns;
            // Rotate the slots by row, keeping the items that are still on screen in place.
            for (int i = start; i < start + gearTiles.Count; i++)
            {
                var tile = gearTiles[i % gearTiles.Count];
                var item = i < inventoryItems.Count ? inventoryItems[i] : null;
                if (tile.index == i && tile.item == item) continue;
                tile.index = i;
                if (tile.item != null)
                {
                    GuildMotion.Stop(tile.rect);
                    GuildMotion.Stop(tile.icon.rectTransform);
                }
                tile.item = item;
                tile.rect.gameObject.SetActive(item != null);
                if (item == null) continue;
                tile.rect.name = "InventoryItem" + item.uid;
                GearBox(tile.rect, i % InventoryColumns * 88, i / InventoryColumns * InventoryRowHeight, 82, InventoryTileHeight);
                tile.icon.sprite = EquipmentIcon(item.id);
                tile.equipped.enabled = profile.IsEquipped(item);
                UpdateTile(tile);
                PaintTileSelection(tile);
                if (i < 12 && enteringPage)
                    GuildMotion.Enter(tile.icon.rectTransform,Vector2.down*8,.78f,PageDelay+i*.018f,.19f,true);
            }
        }

        void BuildCategoryFilter(RectTransform rail, int slot, int column)
        {
            bool active = CurrentFilter == slot;
            bool all = slot == AllCategories;
            var hit = GearPanel(rail, all ? "AllFilter" : SocketKeys[slot] + "Filter", Color.clear, column * 57 - 2, -2, 57, 30);
            if (column > 0) GearPanel(hit.transform, "Divider", GuildTheme.Rule, 0, 8, 1, 14);
            if (active) GuildTheme.Inlay(hit.transform,Print.Selected,3);
            if (all)
                GearLabel(hit.transform, "전체", 2, 2, 53, 26, 12, active ? GuildTheme.Amber : Muted, TextAnchor.MiddleCenter, true);
            else
                CenterMark(hit.transform, slot, 28.5f, 15, 22);
            Click(hit, () => {
                if (CurrentFilter == slot) return;
                CurrentFilter = slot;
                if (selectedSocket != slot) selectedSocket = -1;
                RebuildGear(false);
            });
        }

        Button GearAction(Transform parent, string name, string label, float x, float y, float w, float h, UnityAction action, bool selected = false, bool tap = true)
        {
            var face = GearPanel(parent, name, selected ? GuildTheme.Sea : TrayTab, x, y, w, h, 5);
            var text = GearLabel(face.transform, label, 2, 0, w-4, h, 12, selected ? GuildTheme.Amber : Cream, TextAnchor.MiddleCenter, true);
            FitLine(text,(w-4)*GearPixels,h*GearPixels,18);
            return Click(face, action, tap);
        }

        void ToggleGearSort()
        {
            if (sortMenu) { sortMenu.gameObject.SetActive(false); Destroy(sortMenu.gameObject); sortMenu = null; return; }
            sortMenu = UiKit.Rect("SortLayer", gearStage.parent);
            UiKit.Fill(sortMenu);
            var dismiss = UiKit.Panel("DismissSort", sortMenu, new Color32(10,21,32,112), 0);
            UiKit.Fill(dismiss.rectTransform);
            dismiss.raycastTarget = true;
            dismiss.gameObject.AddComponent<Button>().onClick.AddListener(ToggleGearSort);
            var anchor = UiKit.Rect("SortAnchor", sortMenu);
            anchor.anchorMin = anchor.anchorMax = anchor.pivot = Bottom;
            anchor.sizeDelta = gearStage.sizeDelta;
            anchor.localScale = gearStage.localScale;
            var skin = GearPanel(anchor, "SortMenu", GuildTheme.Ivory, 260, 276, 109, 118, 6);
            skin.raycastTarget = true;
            GearPanel(skin.transform, "Inset", GuildTheme.Slate, 1, 1, 107, 116, 5);
            GuildMotion.Enter(skin.rectTransform,Vector2.up*12,.96f,0,.17f,true);
            for (int i = 0; i < GearSorts.Length; i++)
            {
                int sort = i;
                GearAction(skin.transform, "SortOption" + i, GearSorts[i], 5, 5 + 37 * i, 99, 34, () => {
                    gearSort = sort; RebuildGear(false);
                }, gearSort == sort);
            }
        }

        void BuildTile(RectTransform inner)
        {
            const int size = 82;
            var edge = GearPanel(inner, "InventoryItem", GuildTheme.Tile, 0, 0, size, 70, 6);
            var backing = GearPanel(edge.transform, "TileBacking", Color.clear, 1, 1, size - 2, 68, 5);
            var tile = new InventoryTile { rect = edge.rectTransform, backing = backing, rim = edge };
            tile.enamel=GuildPostcardGraphic.Make("Inlay",backing.transform,Print.TrayCell);
            UiKit.Fill(tile.enamel.rectTransform);
            gearTiles.Add(tile);
            tile.icon = GearImage(edge.transform, "ItemArt", null, 15, 7, 52, 52, true);
            tile.equipped = GearImage(edge.transform, "EquippedMark", GearSkin("equipped"), 1, 1, 14, 14);
            tile.level = GearLabel(edge.transform, "", 40, 51, 38, 16, 11, AlbumInk, TextAnchor.MiddleRight, true);
            tile.level.name = "Level";
            tile.upgradeMark=GuildPostcardGraphic.Make("CanUpgrade",edge.transform,Print.Upgrade);
            GearBox(tile.upgradeMark.rectTransform,5,52,14,13);
            Click(edge, () => {
                if(tile.item==null || overlay || sortMenu || leaving || MenuTileWipe.Playing)return;
                selectedSocket=-1;
                if(focus==tile.item)return;
                focus=tile.item;
                ShowGearSelection();
            });
        }

        void PaintTileSelection(InventoryTile tile)
        {
            bool active = tile.item == focus;
            tile.enamel.SetTrayColor(EquipmentCodex.TierColors[tile.item.tier],active);
            tile.rim.color = active ? GuildTheme.Amber : EquipmentCodex.TierColors[tile.item.tier];
            float pad = active ? 2 : 1;
            GearBox(tile.backing.rectTransform, pad, pad, 82 - pad * 2, 70 - pad * 2);
        }

        void UpdateTile(InventoryTile tile)
        {
            var g=tile.item;
            bool max=g.level>=EquipmentCodex.LevelCap(g.tier);
            tile.level.text=max?"MAX":g.level>0?"+"+g.level:"";
            tile.upgradeMark.enabled=!max && profile.CanUpgrade(g);
        }
    }
}
