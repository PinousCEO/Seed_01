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
        const float GearPixels = 2f, GearHeight = 565, InventoryHeight = 184;
        const int InventoryColumns = 4, InventoryRowHeight = 75;
        static readonly Color32 Paper = GuildTheme.Ivory, SelectedPaper = GuildTheme.Sea;
        static readonly Color32 LightInk = GuildTheme.White;
        static readonly string[] GearSorts = { "기본순", "등급순", "레벨순" };
        RectTransform gearStage, gearDetail, sortMenu;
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
            public Text level;
        }

        readonly List<InventoryTile> gearTiles = new List<InventoryTile>();
        List<GearItem> inventoryItems;
        int firstInventoryRow;
        Button upgradeButton;
        Text upgradeCaption, upgradeGold, upgradeStone;
        RectTransform upgradeCosts;
        Graphic upgradeReady, upgradeRoute;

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

        Image GearArt(Transform parent, string name, GearItem item, float cx, float cy, float size)
        {
            return GearImage(parent, name, EquipmentIcon(item.id), cx - size * .5f, cy - size * .5f, size, size, true);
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
            var art=UiKit.Rect("WorkshopView",surface.transform);
            UiKit.Place(art,Vector2.zero,Vector2.one,Vector2.up*((GearHeight-133)*GearPixels*scale),Vector2.zero);
            SummonFilm.Workshop(art,tab==Page.Accessories?1:0);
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

        void GearShortcut(string id,int column,string label,Print emblem,UnityAction action,Page? nav=null)
        {
            var face=UiKit.Panel(id,gearDetail,Color.clear,0);
            Anchor(face.rectTransform,TopLeft,new Vector2(92+column*147,-199),new Vector2(136,108));
            DrawShortcut(face.rectTransform,label,0,action,face,null,emblem,nav);
            if(enteringPage)GuildMotion.Enter(face.rectTransform,Vector2.down*20,.85f,PageDelay+column*.045f,.245f,true);
        }

        void ShowGearSelection(bool upgraded=false)
        {
            bool rebuild=!gearDetail;
            if(gearDetail){gearDetail.gameObject.SetActive(false);Destroy(gearDetail.gameObject);}
            foreach (var tile in gearTiles)
            {
                if (tile.item == null) continue;
                PaintTileSelection(tile);
                if (!rebuild && tile.item == focus) GuildMotion.Pulse(tile.rect,.046f,0,.19f);
            }
            gearDetail=UiKit.Rect("ItemInspector",gearStage);UiKit.Fill(gearDetail);
            var card=GearPanel(gearDetail,"ItemSummary",Paper,12,140,366,96,7);
            if(enteringPage)GuildMotion.Row(card.rectTransform,1,PageDelay);
            GearShortcut("EquippedSlots",0,"착용 슬롯",Print.Setting,ShowEquippedSlots,tab);
            if(focus==null)
            {
                if(upgradeButton)upgradeButton.gameObject.SetActive(false);
                GearLabel(card.transform,tab==Page.Accessories?"착용한 장신구가 없습니다":"선택한 무기가 없습니다",
                    14,17,337,28,16,Ink,TextAnchor.MiddleLeft,true).name="EmptySetting";
                string hint=tab==Page.Accessories && !profile.Gear.Any(g=>EquipmentCodex.IsAccessory(g.id))?
                    "1~5장을 클리어하면 장신구를 얻습니다":"보관함에서 장착할 장비를 선택하세요";
                GearLabel(card.transform,hint,14,48,337,29,13,TealInk);
                return;
            }

            var g=focus;
            var frame=GuildPostcardGraphic.Make("ItemGrade",card.transform,Print.Setting,EquipmentCodex.TierColors[g.tier]);
            GearBox(frame.rectTransform,10,10,74,74);
            var art=GearArt(card.transform,"SelectedItem",g,47,47,59);
            GuildMotion.Enter(art.rectTransform,Vector2.up*7,.73f,PageDelay,.23f);
            if(upgraded){
                GuildGlint.Scatter(art.rectTransform,.06f);
                GuildMotion.Pulse(frame.rectTransform,.115f);
            }
            var itemName=GearLabel(card.transform,EquipmentCodex.Name(g.id)+(g.level>0?" +"+g.level:""),96,12,254,31,18,Ink,TextAnchor.MiddleLeft,true);
            itemName.name="ItemName";FitLine(itemName,508,62,26);
            GearPanel(card.transform,"Divider",MapRule,96,46,254,1);
            if(EquipmentCodex.IsAccessory(g.id)){
                var stats=UiKit.Rect("ItemStats",card.transform);
                Anchor(stats,TopLeft,new Vector2(192,-134),new Vector2(310,48));
                stats.pivot=new Vector2(0,.5f);
                float end=PartyStat(stats,0,"Attack","GuildUI/Gear",EquipmentCodex.AttackStat(g),Ink);
                PartyStat(stats,end+24,"Health","GuildUI/Gate",EquipmentCodex.HealthStat(g),Ink);
            }
            else {
                int spell=RaidCodex.Starter(EquipmentCodex.Prototype(g.id));
                var order=GearPanel(card.transform,"EquippedSpell",Color.clear,96,50,162,36);
                GearImage(order.transform,"SpellIcon",SpellIllustration.Get(spell),0,4,27,27,true);
                var label=GearLabel(order.transform,RaidCodex.SpellNames[spell],31,2,130,31,14,TealInk,TextAnchor.MiddleLeft,true);
                FitLine(label,260,60,21);
                Click(order,()=>OpenItemSkill(g,true));
            }
            GearShortcut("SkillDetails",1,"스킬 정보",Print.Guide,()=>OpenItemSkill(g,true));
            GearShortcut("ItemStoryButton",2,g.locked?"잠금 관리":"장비 관리",Print.Cog,()=>OpenDesk(Desk.Equipment));
            if(!profile.IsEquipped(g)){
                var equip=GearPanel(card.transform,"EquipButton",Color.clear,266,53,85,31);
                Click(equip,EquipFocusedItem).targetGraphic=GuildTheme.Inlay(equip.transform,Print.Selected);
                GearLabel(equip.transform,"장착",0,0,85,31,13,GuildTheme.Amber,TextAnchor.MiddleCenter,true);
            }
            else GearLabel(card.transform,"착용 중",268,52,80,30,12,TealInk,TextAnchor.MiddleRight,true);
            if(!rebuild)GuildMotion.Enter(itemName.rectTransform,Vector2.right*14,1,0,.17f,true);
            UpdateUpgradeButton();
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
            int power=EquipmentCodex.SpellPower(g,!starter)+(starter?(support && hero==18?20:0):RaidCodex.EssenceBoost);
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

        void UpdateUpgradeButton()
        {
            if(!upgradeButton)
            {
                var face=GearPanel(gearStage,"UpgradeButton",Color.clear,52,512,286,46);
                upgradeButton=Click(face,UpgradeSelected,tap:false);
                if(enteringPage)GuildMotion.Row(face.rectTransform,3,PageDelay);
                upgradeReady=GuildTheme.Inlay(face.transform,Print.Primary);
                upgradeRoute=GuildTheme.Inlay(face.transform,Print.Slate);
                upgradeCaption=GearLabel(face.transform,"",0,0,286,42,15,Cream,TextAnchor.MiddleCenter,true);
                upgradeCosts=UiKit.Rect("UpgradeCost",face.transform);
                UiKit.Fill(upgradeCosts);
                GearImage(upgradeCosts,"Coin",ShopIcon("CoinStack"),116,10,22,22,true);
                GearImage(upgradeCosts,"Stone",ShopIcon("SealStones"),194,10,22,22,true);
                upgradeGold=GearLabel(upgradeCosts,"",142,0,49,42,14,GuildTheme.BrassInk,TextAnchor.MiddleLeft,true);
                upgradeStone=GearLabel(upgradeCosts,"",220,0,44,42,14,GuildTheme.BrassInk,TextAnchor.MiddleLeft,true);
            }
            bool max=focus.level>=EquipmentCodex.LevelCap(focus.tier);
            bool ready=!max && profile.CanUpgrade(focus);
            upgradeButton.gameObject.SetActive(true);upgradeButton.interactable=!max;
            upgradeButton.transform.SetAsLastSibling();
            upgradeReady.gameObject.SetActive(ready);upgradeRoute.gameObject.SetActive(!ready);
            upgradeButton.targetGraphic=ready?upgradeReady:upgradeRoute;
            upgradeCosts.gameObject.SetActive(ready);
            GearBox(upgradeCaption.rectTransform,ready?14:0,0,ready?98:286,42);
            upgradeCaption.color=ready?GuildTheme.BrassInk:Cream;
            int gold=profile.UpgradePrice(focus.level),stones=EquipmentCodex.StoneCost(focus.level);
            if (max) GuildIcons.Set(upgradeCaption,"최대 강화");
            else if (ready){
                GuildIcons.Set(upgradeCaption,"강화");
                upgradeGold.text=gold.ToString();upgradeStone.text=stones.ToString();
                FitLine(upgradeGold,98,84,20);FitLine(upgradeStone,88,84,20);
            }
            else {
                int mode=profile.Gold<gold?1:2;
                string need=mode==1?$"{GuildIcons.LowGold} {gold-profile.Gold:N0}":$"{GuildIcons.LowStones} {stones-profile.Stones:N0}";
                string source=profile.HasDungeon(mode)?DungeonChallenge.Name(mode)+"  ›":DungeonChallenge.Name(mode)+" 잠김";
                GuildIcons.Set(upgradeCaption,need+" 부족  ·  "+source);
            }
        }

        void UpgradeSelected()
        {
            if (focus == null || focus.level >= EquipmentCodex.LevelCap(focus.tier)) return;
            if (!profile.CanUpgrade(focus))
            {
                if (leaving || overlay || MenuTileWipe.Playing) return;
                int mode = profile.Gold < profile.UpgradePrice(focus.level) ? 1 : 2;
                OpenDungeonShortcut(mode,focus);
                return;
            }
            if (!profile.Upgrade(focus)) return;
            PlayJournal.Upgrade(focus.uid);
            GameSfx.Play("Interface/upgrade", .77f, priority: 123);
            RefreshWallet();
            if (gearSort == 2)
            {
                inventoryItems.Sort((a, b) => a.level != b.level ? b.level.CompareTo(a.level) : a.uid.CompareTo(b.uid));
                RefreshInventoryWindow();
            }
            foreach (var tile in gearTiles)
                if (tile.item != null) UpdateTile(tile);
            ShowGearSelection(true);
        }

        void EquipFocusedItem()
        {
            if (!profile.Equip(focus)) return;
            GameSfx.Play("Interface/equip", .71f, priority: 142);
            RebuildGear(true);
        }

        void BuildInventory(List<GearItem> items)
        {
            bool jewelry = tab == Page.Accessories;
            int firstSlot = jewelry ? EquipmentCodex.WeaponSlots : 0;
            int count = jewelry ? EquipmentCodex.AccessorySlots : EquipmentCodex.WeaponSlots;
            GearLabel(gearStage, jewelry ? "장신구 보관함" : "무기 보관함", 16, 248, 107, 27, 15, Cream, TextAnchor.MiddleLeft, true);
            var total = GearLabel(gearStage, "보유 " + items.Count, jewelry ? 113 : 98, 250, jewelry ? 52 : 67, 24, 11, Muted);
            FitLine(total, total.rectTransform.sizeDelta.x, 48, 18);
            GearAction(gearStage, "SortButton", GearSorts[gearSort] + " ▼", 305, 247, 64, 28, ToggleGearSort);
            var auto = GearAction(gearStage, "AutoEquipButton", "빈칸 장착", 169, 247, 66, 28, () => {
                profile.AutoEquip(InGearFilter);
                GameSfx.Play("Interface/equip", .71f, priority: 142);
                RebuildGear(true);
            }, tap: false);
            auto.interactable = Enumerable.Range(firstSlot, count).Any(slot =>
                profile.InSlot(slot) == null && items.Any(g => EquipmentCodex.Slot(g.id) == slot));
            int merge = ExpeditionProfile.CountMerges(items);
            var fuse = GearAction(gearStage, "MergeButton", "합성" + (merge > 0 ? " " + merge : ""), 239, 247, 62, 28, () => {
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

            var rail = GearPanel(gearStage, "CategoryRail", GuildTheme.Tile, 24, 280, 342, 29, 5);
            BuildCategoryFilter(rail.rectTransform, AllCategories, 0);
            for (int i = 0; i < count; i++) BuildCategoryFilter(rail.rectTransform, firstSlot + i, i + 1);

            var view = UiKit.Rect("InventoryViewport", gearStage);
            GearBox(view, 21, 320, 348, InventoryHeight);
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            gearScroll = view.gameObject.AddComponent<ScrollRect>();
            gearScroll.horizontal = false;
            gearScroll.movementType = ScrollRect.MovementType.Clamped;
            gearScroll.scrollSensitivity = 35;
            var inner = UiKit.Rect("InventoryContent", view);
            int rows = (items.Count + InventoryColumns - 1) / InventoryColumns;
            float height = Mathf.Max(InventoryHeight, rows * InventoryRowHeight - 5);
            GearBox(inner, 0, 0, 348, height);
            gearScroll.viewport = view;
            gearScroll.content = inner;
            if (items.Count == 0)
            {
                string category = CurrentFilter >= 0 ? EquipmentCodex.SlotNames[CurrentFilter] : tab == Page.Accessories ? "장신구" : "무기";
                GearLabel(inner, category + " 보관함이 비어 있습니다", 0, 31, 339, 60, 13, Muted, TextAnchor.MiddleCenter).name = "EmptyInventory";
            }

            if (height > InventoryHeight)
            {
                var track = GearPanel(gearStage, "ScrollTrack", GuildTheme.Tile, 373, 320, 3, InventoryHeight, 1);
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
                GearBox(tile.rect, i % InventoryColumns * 88, i / InventoryColumns * InventoryRowHeight, 82, 70);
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
            var face = GearPanel(parent, name, selected ? GuildTheme.Sea : GuildTheme.Tile, x, y, w, h, 5);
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
            var backing = GearPanel(edge.transform, "TileBacking", GuildTheme.Tile, 1, 1, size - 2, 68, 5);
            var tile = new InventoryTile { rect = edge.rectTransform, backing = backing, rim = edge };
            gearTiles.Add(tile);
            tile.icon = GearImage(edge.transform, "ItemArt", null, 15, 7, 52, 52, true);
            tile.equipped = GearImage(edge.transform, "EquippedMark", GearSkin("equipped"), 1, 1, 14, 14);
            tile.level = GearLabel(edge.transform, "", 40, 51, 38, 16, 11, Cream, TextAnchor.MiddleRight, true);
            tile.level.name = "Level";
            tile.upgradeMark=GuildPostcardGraphic.Make("CanUpgrade",edge.transform,Print.Upgrade);
            GearBox(tile.upgradeMark.rectTransform,5,52,14,13);
            Click(edge, () => { focus = tile.item; selectedSocket = -1; ShowGearSelection(); });
        }

        void PaintTileSelection(InventoryTile tile)
        {
            bool active = tile.item == focus;
            tile.backing.color = active ? SelectedPaper : GuildTheme.Tile;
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
